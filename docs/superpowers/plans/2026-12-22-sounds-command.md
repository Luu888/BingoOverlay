# `!sounds` Implementation Plan

**Goal:** `!sounds` na czacie wypisuje dostępne dźwięki.

**Spec:** `docs/superpowers/specs/2026-12-22-sounds-command-design.md`

**Execution:** w tej sesji, bez subagentów.

## Task 1: komenda `!sounds`

**Files:**
- Create: `Services/SoundsCommand.cs`: `static IReadOnlyList<string> BuildMessages(IEnumerable<string> names)`
- Modify: `Services/TwitchEventSubService.cs` (`HandleMessageTriggerAsync`)
- Modify: `README.md` (opis komendy)

- [ ] Test jednorazowy poza repo (projekt nie ma testów): pusta lista daje 0 wiadomości; `a, b` daje `Dostępne dźwięki: a, b`; 200 nazw daje kilka wiadomości <= 500 znaków, każda nazwa dokładnie raz.
- [ ] Implementacja `BuildMessages`, test przechodzi.
- [ ] Obsługa komendy po sprawdzeniu uprawnień, przerwa 30 s, błąd wysyłki tylko logowany.
- [ ] `dotnet build` bez błędów.
