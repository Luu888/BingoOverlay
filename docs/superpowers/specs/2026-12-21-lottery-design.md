# Moduł Losowanie – projekt

## Po co

Streamer chce losować nagrody wśród widzów bezpośrednio z BingoOverlay, bez zewnętrznych narzędzi. Widzowie zapisują się komendą na czacie, subskrybenci mają większą szansę, a wynik widać na osobnej nakładce w OBS i na czacie. Moduł ma działać tak jak reszta aplikacji (Odliczanie, Aktywatory wiadomości): panel admina, SignalR, EventSub, baza SQLite.

## Cele

- Streamer tworzy losowania (nazwa, komenda zapisu, mnożnik suba, liczba zwycięzców, opcjonalny timer) i uruchamia je z panelu albo z czatu.
- Widzowie zapisują się komendą (domyślnie `!ticket`), jeden zapis na osobę.
- Zakończenie: po upływie timera albo komendą `!loteria losuj` (natychmiast, niezależnie od timera) albo przyciskiem w panelu.
- Zwycięzcy są różnymi osobami, domyślnie 1.
- Po losowaniu bot pisze na czacie z konta streamera, kto wygrał i z jaką szansą.
- Osobna strona nakładki `/Lottery` w OBS.
- Panel admina z zakładkami **Tworzenie** i **Wyniki**.
- Stan trwającego losowania przetrwa restart aplikacji (wariant A wybrany przez użytkownika).

## Poza zakresem

- Kilka losowań jednocześnie.
- Wielokrotne bilety jednej osoby, wymóg followa lub czasu oglądania, filtrowanie botów.
- Edycja i usuwanie historii wyników, eksport.
- Tworzenie losowań komendami z czatu.
- Osobna konfiguracja wyglądu nakładki (kolory ustawiane w panelu) – wygląd jest wspólny z resztą aplikacji.

## Czego nie wolno zepsuć

- Podwójne losowanie tego samego losowania (timer i `!loteria losuj` w tym samym momencie).
- Ten sam widz dwa razy na liście zwycięzców lub dwa razy w zapisach.
- Zablokowanie pętli odbioru czatu Twitch przez losowanie lub wysyłkę wiadomości.
- Wzrost zużycia RAM: żadnego ciężkiego odpytywania, żadnych list rosnących bez końca w pamięci.
- Wiadomość bota wzięta za komendę (patrz „Zapisy").

## Ograniczenia

- .NET 10, Razor Pages, EF Core SQLite, SignalR, jak reszta projektu.
- Brak komentarzy w kodzie (polecenie użytkownika).
- UI i wiadomości na czacie po polsku.
- Interfejs panelu i nakładki projektować ze skillem frontend-design, w spójnej stylistyce z istniejącym `admin.css` i `countdown.css`.
- Autoryzacja Twitch ma już uprawnienie `user:write:chat`, więc nie wymaga ponownego logowania.

## Podejścia

1. **Wszystko w bazie, także trwające losowanie (wybrane).** Zapisy i godzina końca timera leżą w tabelach. Restart nie gubi stanu. Kosztem jest więcej tabel i zapis do bazy przy każdym `!ticket`.
2. **Trwające losowanie w pamięci, w bazie tylko ustawienia i wyniki.** Prostsze i szybsze, ale restart w trakcie losowania gubi zapisy. Odrzucone przez użytkownika.

Timer liczony jest po stronie serwera, więc zamknięcie panelu lub OBS niczego nie psuje.

## Projekt

### Model danych (migracja `AddLottery`)

- `Lottery`: `Id`, `Name`, `Command` (domyślnie `!ticket`), `SubscriberMultiplier` (domyślnie 5), `WinnerCount` (domyślnie 1), `TimerSeconds` (0 = bez timera), `IsDefault`.
- `LotteryRun` (jedno uruchomienie): `Id`, `LotteryId` (może być null po usunięciu losowania), kopie `Name`, `Command`, `SubscriberMultiplier`, `WinnerCount`, `TimerSeconds`, `StartedAt`, `EndsAt` (null bez timera), `Status` (`Open`, `Finished`, `Cancelled`), `FinishedAt`, `TotalEntries`, `TotalWeight`. Historia nie zmienia się po edycji lub usunięciu definicji losowania.
- `LotteryEntry`: `Id`, `RunId`, `UserId`, `UserName`, `IsSubscriber`, `Weight`. Unikalny indeks `(RunId, UserId)`.
- `LotteryWinner`: `Id`, `RunId`, `UserId`, `UserName`, `Weight`, `ChancePercent`, `Position`.
- Domyślne losowanie („Losowanie", `!ticket`, x5, 1 zwycięzca, bez timera, `IsDefault`) tworzone przy starcie, tak jak inne dane domyślne w `Program.cs`, jeśli nie ma żadnego.
- Co najwyżej jedno `LotteryRun` ze statusem `Open` (wymuszone w serwisie i filtrowanym unikalnym indeksem, jeśli SQLite na to pozwala).

### Serwisy

- `LotteryService` (scoped): CRUD losowań (walidacja: komenda zaczyna się od `!`, bez spacji, unikalna między losowaniami, nie koliduje z `!bingo*` i `!loteria`; `WinnerCount >= 1`; `TimerSeconds >= 0`; dokładnie jedno domyślne), `StartAsync`, `EnterAsync`, `DrawAsync`, `CancelAsync`, pobieranie stanu i historii.
- Hostowany serwis timera: pilnuje trwającego losowania z `EndsAt` i woła `DrawAsync` po czasie. Mechanizm (budzenie sygnałem zamiast stałego odpytywania lub lekkie odpytywanie) zostawiony wykonawcy, o ile nie obciąża pamięci i procesora. Po starcie aplikacji trwające losowanie z minionym `EndsAt` jest losowane od razu.
- Wysyłka na czat: mała usługa wysyłająca wiadomości przez Helix `POST /chat/messages` z `sender_id` = id streamera, używająca istniejącego odświeżania tokenu (logikę z `TwitchEventSubService` wynieść do wspólnego miejsca). Błąd wysyłki jest logowany i nie cofa wyniku. Wiadomości dłuższe niż limit Twitcha dzielone na kilka.
- `DrawAsync` jest serializowany (blokada) i przechodzi `Open → Finished` tylko raz.

### Zapisy

- `TwitchEventSubService` po sprawdzeniu aktywatorów wiadomości sprawdza: czy wiadomość (po przycięciu, bez rozróżniania wielkości liter) jest dokładnie równa komendzie trwającego losowania. Jeśli tak, zapisuje widza.
- Tylko dokładne dopasowanie całej wiadomości, więc wiadomości bota (zawierające komendę w środku zdania) nie są traktowane jako zapisy.
- Dane widza z zdarzenia czatu: `chatter_user_id`, `chatter_user_name`, odznaki. Subskrybent = odznaka `subscriber` lub `founder` → `Weight = SubscriberMultiplier`, inaczej 1.
- Streamer (odznaka `broadcaster`) nie bierze udziału w losowaniu.
- Drugi zapis tej samej osoby jest ignorowany bez komunikatu.

### Komendy czatu (tylko streamer)

- `!loteria start` – uruchamia domyślne losowanie; `!loteria start <nazwa>` – losowanie o podanej nazwie (reszta wiadomości, bez rozróżniania wielkości liter). Gdy trwa inne losowanie lub nazwa nie istnieje, bot odpisuje krótkim komunikatem.
- `!loteria losuj` – natychmiast losuje trwające losowanie i je kończy.
- Pozostałym rolom komendy są ignorowane (jak `!bingoreset`).

### Losowanie

- Losowanie ważone bez zwracania: `WinnerCount` razy wybierana jest osoba z puli proporcjonalnie do wagi, po czym jest usuwana z puli. Źródło losowości: `Random.Shared` jest dopuszczalne; kryptograficzne nie jest wymagane.
- Gdy zapisanych jest mniej niż `WinnerCount`, wygrywają wszyscy zapisani.
- `ChancePercent` = waga widza / suma wag wszystkich zapisanych na starcie losowania × 100, zaokrąglone do jednego miejsca po przecinku.
- Brak zapisanych: status `Finished`, zero zwycięzców, bot pisze, że nikt się nie zapisał.

### Wiadomości bota (propozycja treści, do dopracowania)

- Start: „🎟️ Losowanie „{nazwa}" wystartowało! Wpisz {komenda}, żeby wziąć udział (suby mają x{mnożnik} szans). Czas: {sekundy} s." (bez zdania o czasie, gdy brak timera).
- Wynik jednej osoby: „🎉 Wygrywa @{nick}! Szansa na wygraną: {procent}%." (forma bez rodzaju gramatycznego, żeby nie zgadywać płci).
- Wynik wielu osób: „🎉 Wygrali: @a (12,5%), @b (3,1%)."
- Brak zapisanych: „Nikt się nie zapisał do losowania."

### Nakładka `/Lottery`

- Strona w `_OverlayLayout`, jak Odliczanie, z klientem SignalR (z automatycznym ponawianiem połączenia i przeładowaniem po powrocie, jak `overlay.js`).
- Zdarzenie `LotteryUpdated` ze stanem: `status` (`idle`, `open`, `finished`), nazwa, komenda, `endsAt`, liczba zapisanych, lista zwycięzców (`name`, `chance`). Zdarzenie na każdy zapis może być ograniczone (np. nie częściej niż co 500 ms).
- Stany: brak losowania – nakładka pusta (przezroczysta); trwa – nazwa, komenda, odliczanie do `endsAt` (jeśli jest) i licznik zapisanych; zakończone – zwycięzcy z procentami, widoczni przez 30 s, potem nakładka znika.
- Odliczanie liczone po stronie przeglądarki z `endsAt`, jak w `countdown.js`.

### Panel admina `/Admin/Lottery`

- Dwie zakładki:
  - **Tworzenie:** u góry karta statusu trwającego losowania (nazwa, licznik zapisanych, pozostały czas) z przyciskami **Start** (dla wybranego losowania), **Losuj teraz** i **Anuluj**; pod nią lista zdefiniowanych losowań z edycją, usuwaniem i oznaczeniem domyślnego oraz formularz tworzenia (nazwa, komenda, mnożnik suba, liczba zwycięzców, timer w sekundach).
  - **Wyniki:** historia uruchomień od najnowszego (data, nazwa, liczba zapisanych, zwycięzcy z szansami; ostatnie 50).
- Akcje przez POST z JSON jak w panelu Odliczania; stan karty statusu odświeżany przez SignalR.
- Menu główne dostaje pozycję „Losowanie" z linkami do nakładki i panelu.

### Dokumentacja

Po wdrożeniu zaktualizować `README.md` i `Instrukcja.txt` (komendy `!ticket`, `!loteria start`, `!loteria losuj`, adres nakładki `/Lottery`, opis zakładek).

## Decyzje wykonawcy (do sprawdzenia przez użytkownika)

Wszystko poza pozycjami wymienionymi wprost przez użytkownika to propozycja:

- Streamer nie bierze udziału we własnym losowaniu.
- `!loteria start <nazwa>` wybiera losowanie po nazwie, bez nazwy startuje domyślne.
- Przycisk **Anuluj** w panelu (kończy bez losowania, status `Cancelled`) – nie ma go w komendach czatu.
- Zwycięzcy na nakładce widoczni 30 s po losowaniu.
- Szansa pokazywana jako udział wagi w puli (zgodnie z ustaleniem), nie jako dokładne prawdopodobieństwo wygranej przy wielu zwycięzcach.
- Po restarcie aplikacji losowanie z minionym timerem losuje się od razu.
- Historia: ostatnie 50 uruchomień.

## Do ustalenia przez wykonawcę

- Mechanizm timera i budzenia.
- Dokładne nazwy handlerów, klas CSS i układ wizualny (według skilla frontend-design i istniejącej stylistyki).
- Limit i podział długich wiadomości na czacie.
