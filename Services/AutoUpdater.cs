using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace BingoOverlay.Services;

/// <summary>
/// Sprawdza przy starcie najnowszy release na GitHubie i – za zgodą użytkownika – podmienia pliki aplikacji.
/// Nigdy nie nadpisuje plików bazy danych, istniejącego appsettings*.json.
/// Migracje schematu wykonuje nowa wersja przy pierwszym uruchomieniu, na istniejącym pliku bazy.
/// </summary>
public static class AutoUpdater
{
    private const string LatestReleaseUrl = "https://api.github.com/repos/Luu888/BingoOverlay/releases/latest";
    private const string OldFileSuffix = ".bingoupdate-old";
    public const string AfterUpdateArg = "--after-update";

    private static readonly string[] DatabaseExtensions = [".db", ".db-wal", ".db-shm", ".db-journal", ".sqlite", ".sqlite3"];

    public static Version CurrentVersion => Normalize(Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0));
    public static string CurrentVersionText => CurrentVersion.ToString(3);
    private static string AppDir => AppContext.BaseDirectory;

    /// <summary>Usuwa pliki poprzedniej wersji, które były zablokowane podczas aktualizacji.</summary>
    public static void CleanupOldFilesInBackground() => _ = Task.Run(async () =>
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var remaining = 0;
            foreach (var file in Directory.EnumerateFiles(AppDir, "*" + OldFileSuffix, SearchOption.AllDirectories))
            {
                try { File.Delete(file); } catch { remaining++; }
            }
            if (remaining == 0) return;
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    });

    /// <summary>Zwraca true, jeśli aktualizacja została zainstalowana i bieżący proces powinien się zakończyć.</summary>
    public static async Task<bool> CheckAndUpdateAsync(string[] args, string? connectionString)
    {
        if (args.Contains(AfterUpdateArg)) return false;
        // Aktualizujemy tylko opublikowaną wersję (single-file). Uruchomienie z Visual Studio jest pomijane.
#pragma warning disable IL3000 // celowo: pusty Location oznacza aplikację single-file
        if (!string.IsNullOrEmpty(Assembly.GetEntryAssembly()?.Location)) return false;
#pragma warning restore IL3000

        GitHubRelease? release;
        try
        {
            using var http = CreateHttpClient(TimeSpan.FromSeconds(10));
            release = await http.GetFromJsonAsync<GitHubRelease>(LatestReleaseUrl);
        }
        catch
        {
            return false; // brak internetu / limit API – uruchamiamy normalnie
        }

        if (release is null || release.Draft || release.Prerelease) return false;
        if (!TryParseVersion(release.TagName, out var latest) || latest <= CurrentVersion) return false;
        var asset = release.Assets?.FirstOrDefault(a => a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        if (asset is null) return false;

        var answer = MessageBox.Show(
            $"Dostępna jest nowa wersja BingoOverlay {latest.ToString(3)} (zainstalowana: {CurrentVersionText}).\n\n" +
            "Zaktualizować teraz? Baza danych i appsettings.json zostaną zachowane, " +
            "a przed aktualizacją zostanie zrobiona kopia zapasowa bazy.",
            "Aktualizacja BingoOverlay", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        if (answer != DialogResult.Yes) return false;

        var exePath = Path.Combine(AppDir, Path.GetFileName(Environment.ProcessPath ?? "BingoOverlay.exe"));
        var workDir = Path.Combine(Path.GetTempPath(), "BingoOverlay-update", Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(workDir);
            var zipPath = Path.Combine(workDir, "update.zip");
            var stagingDir = Path.Combine(workDir, "files");

            using (var form = new UpdateProgressForm(latest.ToString(3), (progress, ct) => DownloadAsync(asset, zipPath, progress, ct)))
            {
                Application.Run(form);
                if (form.Error is not null) throw form.Error;
                if (!form.Completed) return false; // anulowano
            }

            ZipFile.ExtractToDirectory(zipPath, stagingDir, overwriteFiles: true);
            var sourceRoot = FindPackageRoot(stagingDir, Path.GetFileName(exePath));

            var dbPath = ResolveDatabasePath(connectionString);
            BackupDatabase(connectionString, dbPath);
            ApplyFiles(sourceRoot, AppDir, dbPath);

            Process.Start(new ProcessStartInfo(exePath, AfterUpdateArg)
            {
                WorkingDirectory = Environment.CurrentDirectory,
                UseShellExecute = false
            });
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Nie udało się zaktualizować aplikacji:\n{ex.Message}\n\nUruchamiam obecną wersję.",
                "Aktualizacja BingoOverlay", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        finally
        {
            try { Directory.Delete(workDir, recursive: true); } catch { /* pliki tymczasowe */ }
        }
    }

    private static async Task DownloadAsync(GitHubAsset asset, string zipPath, IProgress<int> progress, CancellationToken ct)
    {
        using var http = CreateHttpClient(TimeSpan.FromMinutes(30));
        using var response = await http.GetAsync(asset.BrowserDownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength ?? asset.Size;

        await using (var source = await response.Content.ReadAsStreamAsync(ct))
        await using (var target = File.Create(zipPath))
        {
            var buffer = new byte[81920];
            long read = 0;
            int n;
            while ((n = await source.ReadAsync(buffer, ct)) > 0)
            {
                await target.WriteAsync(buffer.AsMemory(0, n), ct);
                read += n;
                if (total > 0) progress.Report((int)(read * 100 / total));
            }
        }

        // GitHub podaje skrót SHA-256 zasobu – weryfikujemy, że pobrany plik jest kompletny.
        if (asset.Digest?.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) == true)
        {
            await using var stream = File.OpenRead(zipPath);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));
            if (!hash.Equals(asset.Digest["sha256:".Length..], StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Suma kontrolna pobranego pliku się nie zgadza.");
        }
    }

    /// <summary>Obsługuje zarówno płaskie archiwum, jak i archiwum z jednym folderem nadrzędnym.</summary>
    private static string FindPackageRoot(string stagingDir, string exeName)
    {
        if (File.Exists(Path.Combine(stagingDir, exeName))) return stagingDir;
        var match = Directory.EnumerateFiles(stagingDir, exeName, SearchOption.AllDirectories).FirstOrDefault()
            ?? throw new InvalidOperationException($"Archiwum aktualizacji nie zawiera pliku {exeName}.");
        return Path.GetDirectoryName(match)!;
    }

    private static void ApplyFiles(string sourceRoot, string targetRoot, string? dbPath)
    {
        // Zapamiętujemy zmiany, żeby w razie błędu przywrócić poprzednią wersję.
        var replaced = new List<(string Target, string? Old)>();
        try
        {
            foreach (var file in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(sourceRoot, file);
                var target = Path.GetFullPath(Path.Combine(targetRoot, relative));
                if (IsProtected(relative, target, dbPath)) continue;

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                string? old = null;
                if (File.Exists(target))
                {
                    // Działający .exe i załadowane biblioteki można przemianować, ale nie nadpisać.
                    old = $"{target}.{Guid.NewGuid():N}{OldFileSuffix}";
                    File.Move(target, old);
                }
                replaced.Add((target, old));
                File.Copy(file, target);
            }
        }
        catch
        {
            for (var i = replaced.Count - 1; i >= 0; i--)
            {
                var (target, old) = replaced[i];
                try
                {
                    if (File.Exists(target)) File.Delete(target);
                    if (old is not null) File.Move(old, target);
                }
                catch { /* najlepsza próba przywrócenia */ }
            }
            throw;
        }
    }

    private static bool IsProtected(string relative, string target, string? dbPath)
    {
        var name = Path.GetFileName(relative);
        if (DatabaseExtensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase)) return true;
        if (dbPath is not null && target.StartsWith(dbPath, StringComparison.OrdinalIgnoreCase)) return true;
        var exists = File.Exists(target);
        if (exists && name.StartsWith("appsettings", StringComparison.OrdinalIgnoreCase)
                   && name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private static string? ResolveDatabasePath(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return null;
        var dataSource = new SqliteConnectionStringBuilder(connectionString).DataSource;
        if (string.IsNullOrWhiteSpace(dataSource) || dataSource == ":memory:") return null;
        return Path.GetFullPath(dataSource); // względem katalogu roboczego, tak jak robi to SQLite
    }

    private static void BackupDatabase(string? connectionString, string? dbPath)
    {
        if (connectionString is null || dbPath is null || !File.Exists(dbPath)) return;
        SqliteConnection.ClearAllPools();
        var backupPath = $"{dbPath}.backup-{CurrentVersionText}-{DateTime.Now:yyyyMMdd-HHmmss}.bak";
        // API kopii SQLite uwzględnia też dane z pliku WAL, w przeciwieństwie do zwykłego File.Copy.
        using var source = new SqliteConnection(connectionString);
        using var backup = new SqliteConnection($"Data Source={backupPath};Pooling=False");
        source.Open();
        backup.Open();
        source.BackupDatabase(backup);
    }

    private static HttpClient CreateHttpClient(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"BingoOverlay-Updater/{CurrentVersionText}");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    private static bool TryParseVersion(string? tag, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(tag)) return false;
        var text = tag.Trim().TrimStart('v', 'V');
        var dash = text.IndexOfAny(['-', '+']);
        if (dash >= 0) text = text[..dash];
        if (!Version.TryParse(text, out var parsed)) return false;
        version = Normalize(parsed);
        return true;
    }

    private static Version Normalize(Version v) =>
        new(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));

    private sealed record GitHubRelease(
        [property: JsonPropertyName("tag_name")] string TagName,
        [property: JsonPropertyName("draft")] bool Draft,
        [property: JsonPropertyName("prerelease")] bool Prerelease,
        [property: JsonPropertyName("assets")] List<GitHubAsset>? Assets);

    private sealed record GitHubAsset(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("browser_download_url")] string BrowserDownloadUrl,
        [property: JsonPropertyName("size")] long Size,
        [property: JsonPropertyName("digest")] string? Digest);

    private sealed class UpdateProgressForm : Form
    {
        private readonly ProgressBar _bar = new() { Dock = DockStyle.Top, Height = 24, Maximum = 100 };
        private readonly CancellationTokenSource _cts = new();
        public Exception? Error { get; private set; }
        public bool Completed { get; private set; }

        public UpdateProgressForm(string version, Func<IProgress<int>, CancellationToken, Task> work)
        {
            Text = "Aktualizacja BingoOverlay";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new System.Drawing.Size(420, 110);
            Padding = new Padding(16);
            TopMost = true;

            var label = new Label { Dock = DockStyle.Top, Height = 32, Text = $"Pobieranie wersji {version}..." };
            var cancel = new Button { Text = "Anuluj", Dock = DockStyle.Bottom, Height = 30 };
            cancel.Click += (_, _) => _cts.Cancel();
            Controls.Add(_bar);
            Controls.Add(label);
            Controls.Add(cancel);

            Shown += async (_, _) =>
            {
                try
                {
                    await work(new Progress<int>(p => _bar.Value = Math.Clamp(p, 0, 100)), _cts.Token);
                    Completed = true;
                }
                catch (OperationCanceledException) when (_cts.IsCancellationRequested) { }
                catch (Exception ex) { Error = ex; }
                Close();
            };
            FormClosing += (_, _) => _cts.Cancel();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _cts.Dispose();
            base.Dispose(disposing);
        }
    }
}
