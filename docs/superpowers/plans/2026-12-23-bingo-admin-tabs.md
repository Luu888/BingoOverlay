# Zakładki w panelu bingo — plan wdrożenia

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Panel `/Admin` z zakładkami Plansza, Wygląd, Ustawienia, odświeżający się po komendach z czatu.

**Architecture:** Zakładki Bootstrapa w `Pages/Admin/Index.cshtml`, aktywna wybierana parametrem `?tab=`. Zapis wyglądu przechodzi z kontrolera MVC do handlera strony. `admin.js` obsługuje brakujące zdarzenia SignalR.

**Tech Stack:** ASP.NET Core 10 Razor Pages, SignalR, Bootstrap 5, czysty JS.

**Spec:** `docs/superpowers/specs/2026-12-23-bingo-admin-tabs-design.md`

## Global Constraints

- Teksty interfejsu po polsku.
- Bez zmian w komendach czatu, `BingoService`, nakładce OBS i bazie danych.
- Bez nowych paczek. Repo nie ma projektu testów, więc weryfikacja to build i ręczne sprawdzenie (`dotnet run`, `http://localhost:8888`; zamknij wcześniej działającą aplikację).
- Commit tylko na prośbę właściciela repo.

## Review Focus

- Losowanie planszy przy niezapisanym tekście w polu: tekst zostaje przy swoim kafelku (Task 2).
- Zapis ustawień lub wyglądu: powrót na tę samą zakładkę (Task 1).
- Puste pole zaokrąglenia lub rozmiaru: przeglądarka blokuje zapis (Task 1).
- Nieznane `?tab=abc`: otwiera się Plansza (Task 1).
- Restart aplikacji przy otwartym panelu: panel wraca sam na tej samej zakładce (Task 2).

---

### Task 1: Zakładki i przeniesienie wyglądu

**Files:**
- Modify: `Pages/Admin/Index.cshtml`, `Pages/Admin/Index.cshtml.cs`
- Modify: `Controllers/AppearanceController.cs`, `Pages/Shared/_Layout.cshtml:31`
- Modify: `wwwroot/css/admin.css`, `wwwroot/js/admin.js`
- Delete: `Views/Appearance/Index.cshtml`

**Interfaces (Produces):**
- `IndexModel.Tab : string` — `[BindProperty(SupportsGet = true)]`; wartości `board` (domyślna i dla nieznanych), `look`, `settings`.
- `IndexModel.Appearance : BingoAppearance` — ładowany w `OnGetAsync`.
- `Task<IActionResult> OnPostSaveAppearanceAsync([Bind(Prefix = "Appearance")] BingoAppearance appearance)`
- Identyfikatory DOM: `#tab-{board|look|settings}`, `#pane-{board|look|settings}`; przyciski zakładek mają `data-tab="{wartość}"`.

- [ ] **Step 1:** W `IndexModel` dodaj powyższe. Nowy handler przepisuje te same 8 pól co dzisiejsze `AppearanceController.Save`, wysyła `AppearanceUpdated` z encją i zwraca `RedirectToPage(new { tab = "look" })`. `OnPostSaveSettingsAsync` zwraca `RedirectToPage(new { tab = "settings" })`.
- [ ] **Step 2:** W `AppearanceController` usuń `Save` i nieużywane zależności; `Index` to `Redirect("/Admin?tab=look")`. Usuń widok i link w menu.
- [ ] **Step 3:** Przebuduj `Index.cshtml` według układu z `Pages/Admin/Wheel.cshtml` (`.admin-container.lottery-admin`, `ul.nav.nav-tabs.lottery-tabs`, `.tab-content`, dołącz `admin-lottery.css`). Klasy `show active` wynikają z `Model.Tab`.
  - Plansza: obecne `.bingo` z `.tile-wrapper` bez zmian.
  - Wygląd: `.appearance-layout`; po lewej formularz (`asp-page-handler="SaveAppearance"`) z `.color-field` dla: Kolor kafelka, Drugi kolor kafelka, Kolor ukończonego, Drugi kolor ukończonego, Kolor tekstu, Kolor linii bingo; pola `number` z `required`: Zaokrąglenie, Rozmiar kafelka; przycisk „Zapisz wygląd”. Po prawej `.appearance-preview`.
  - Ustawienia: obecny formularz, karta z klasami `settings-card lottery-form`.
- [ ] **Step 4:** Podgląd: dwa elementy `.tile-preview` (zwykły i `.done`) oraz pasek linii bingo, style w `admin.css` na zmiennych `--tile-start`, `--tile-end`, `--done-start`, `--done-end`, `--tile-text`, `--line-color`, `--radius`, `--size`. Nie używaj klasy `.tile`, bo `admin.js` podpina pod nią kliknięcie. `admin.js` ustawia te zmienne na `.appearance-preview` przy starcie i na `input`.
- [ ] **Step 5:** `admin.js`: na `shown.bs.tab` ustaw `?tab=` przez `history.replaceState`.
- [ ] **Step 6:** `dotnet build` — oczekiwane 0 błędów.
- [ ] **Step 7:** Ręcznie: klik i 💾 na Planszy działają; zapis wyglądu zmienia `/Overlay` bez odświeżania i wraca na Wygląd; zapis ustawień wraca na Ustawienia; `/Appearance` prowadzi na Wygląd; `?tab=abc` otwiera Planszę; puste pole rozmiaru blokuje zapis.

### Task 2: Odświeżanie panelu

**Files:**
- Modify: `wwwroot/js/admin.js`

**Interfaces (Consumes):** zdarzenia huba `BoardReset()` i `BoardShuffled(tiles: {id, position, text, completed}[])`; `?tab=` z Task 1.

- [ ] **Step 1:** `BoardReset`: zdejmij `done` ze wszystkich `.tile`.
- [ ] **Step 2:** `BoardShuffled`: dla każdego elementu w kolejności z tablicy znajdź jego `.tile-wrapper` po `data-id`, ustaw `.tile-number` i `done`, przenieś przez `appendChild` do `.bingo`. Przenoszenie węzłów zachowuje nasłuchy i niezapisany tekst.
- [ ] **Step 3:** Połączenie jak w `wwwroot/js/overlay.js`: `withAutomaticReconnect` bez limitu prób (opóźnienie do 30 s), `onreconnected(() => location.reload())`, ponawianie nieudanego startu co 5 s.
- [ ] **Step 4:** `dotnet build` — 0 błędów.
- [ ] **Step 5:** Ręcznie, z czatu: `!bingo 5`, reset i losowanie planszy zmieniają panel bez przeładowania, także przy otwartej innej zakładce; niezapisany tekst jedzie z kafelkiem; po restarcie aplikacji panel sam wraca. Bez połączenia z Twitchem: kliknięcie kafelka w drugim oknie panelu sprawdza tylko `TileUpdated`, resztę trzeba sprawdzić na żywym czacie.
