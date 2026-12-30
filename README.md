# 🎯 BingoOverlay

Widget Bingo 5x5 dla streamerów Twitch, przeznaczony do wyświetlania w OBS. Oprócz bingo zawiera także nakładkę z odliczaniem oraz aktywatory wiadomości (dźwięki odtwarzane po wpisaniu frazy na czacie).

## ✨ Funkcje

- 🎯 Plansza Bingo 5x5 jako nakładka OBS, aktualizowana na żywo (SignalR) bez odświeżania strony
- ✅ Oznaczanie pól z panelu admina lub komendą z czatu, także kilku pól naraz
- 🎲 Losowe układanie kafelków i reset planszy komendami z czatu
- 🎨 Personalizacja wyglądu: kolory kafelków, ukończonych pól, tekstu i linii, zaokrąglenia, rozmiar
- 👁️ Opcjonalne ukrywanie bingo po czasie bez aktywności
- ⏱️ Nakładka z odliczaniem (czas, kolor cyfr, tło lub przezroczystość)
- 🔊 Aktywatory wiadomości: fraza na czacie odtwarza wybrany plik MP3 na nakładce (z cooldownem i wyborem ról)
- 🎟️ Losowanie: widzowie zapisują się komendą (domyślnie `!ticket`), suby mają większą szansę, zwycięzców losuje timer lub `!loteria losuj`, a wynik trafia na czat i na nakładkę
- 🎡 Koło fortuny: kilka kół z własnymi polami, kręcone przyciskiem albo komendą `!kolo`, z historią wyników i własnym wyglądem
- 🍬 Landrynkowy wyścig (tytuł można zmienić): widzowie dołączają z czatu, dopingują swoje cukierki, a wygrane trafiają do rankingu
- 🎁 Nagrody za punkty kanału: lista nagród i przycisk pobierający nicki osób z nieodebranymi wykupieniami (nick powtórzony tyle razy, ile razy wykupiono nagrodę)
- 💬 Integracja z czatem Twitch (EventSub) i konfiguracja danych Twitch z poziomu panelu
- 🖥️ Ikona w zasobniku systemowym (tray) z szybkim dostępem do panelu i adresu nakładki
- 🔄 Automatyczne aktualizacje z GitHub Releases
- 💾 Lokalna baza SQLite, w której zapisywane są plansza, wygląd i ustawienia

## 🛠 Technologie

- ASP.NET Core .NET 10
- Razor Pages
- Entity Framework Core + SQLite
- SignalR
- HTML / CSS / JavaScript

## 📦 Instalacja (dla streamera)

1. Pobierz najnowsze archiwum `.zip` z [Releases](https://github.com/Luu888/BingoOverlay/releases).
2. Rozpakuj je w dowolne miejsce na komputerze.
3. Uruchom `BingoOverlay.exe`. Aplikacja działa w tle, a jej ikona pojawi się w zasobniku systemowym.
4. Otwórz panel w przeglądarce: <http://localhost:8888>

Aplikacja musi być uruchomiona przez cały czas transmisji. Kolejne wersje pobierają się i instalują automatycznie, a baza danych z ustawieniami jest zachowywana.

Ikona w zasobniku (prawy przycisk myszy) pozwala otworzyć panel admina, otworzyć nakładkę, skopiować adres nakładki dla OBS, przejść do strony wydań i zamknąć aplikację.

## 🧑‍💻 Uruchomienie ze źródeł (dla programistów)

Wymagania:

- .NET 10 SDK
- Visual Studio 2026 lub nowsze (opcjonalnie)

```bash
git clone https://github.com/Luu888/BingoOverlay.git
cd BingoOverlay
dotnet run
```

Aplikacja będzie dostępna pod adresem `http://localhost:8888`. Migracje bazy są stosowane przy starcie.

## 🔐 Konfiguracja Twitch

Aby korzystać z integracji z Twitch, utwórz własną aplikację developerską i wpisz jej dane w panelu aplikacji.

### 1. Utworzenie aplikacji Twitch Developer

1. Wejdź na [https://dev.twitch.tv/console/apps](https://dev.twitch.tv/console/apps) i zaloguj się kontem Twitch.
2. Kliknij **Register Your Application**.
3. Uzupełnij formularz:

```
Name: BingoOverlay
OAuth Redirect URLs: http://localhost:8888/twitch/callback
Category: Application Integration
```

4. Kliknij **Create**, a potem **Manage** przy utworzonej aplikacji.
5. Skopiuj **Client ID** i wygeneruj **Client Secret** przyciskiem **New Secret**.

⚠️ Nie udostępniaj Client Secret publicznie.

### 2. Wpisanie danych w aplikacji

1. Uruchom `BingoOverlay.exe` i otwórz <http://localhost:8888/Admin/Twitch> (przycisk ⚙️ w prawym górnym rogu panelu).
2. Wpisz **Client ID** i **Client Secret**, a następnie kliknij **Zapisz**.

Dane są zapisywane w lokalnej bazie. Zapisany Client Secret nie jest wyświetlany ponownie. Jeśli pole zostawisz puste, dotychczasowy sekret nie zostanie zmieniony.

> Starsze wersje wczytywały dane z sekcji `Twitch` w `appsettings.json`. Jeśli masz tam wpisane dane, zostaną zaimportowane do bazy, a plik nie jest już potrzebny do konfiguracji.

### 3. Połączenie z Twitch

1. Na stronie `/Admin/Twitch` kliknij **Połącz Twitch**.
2. Zaloguj się na Twitch i zaakceptuj wymagane uprawnienia.
3. Po autoryzacji status w prawym górnym rogu panelu pokaże połączenie z kontem.

Połączenie służy do odbierania wiadomości z czatu, czyli komend bingo i aktywatorów wiadomości, oraz do odczytu nagród za punkty kanału (uprawnienie `channel:read:redemptions`).

> Jeśli łączyłeś Twitch w starszej wersji, połącz go ponownie (**Połącz Twitch**), aby nadać nowe uprawnienie do nagród za punkty kanału.

## 📺 Dodanie do OBS

1. W OBS dodaj źródło: **Źródła → + → Przeglądarka (Browser Source)**.
2. Ustaw adres nakładki:

| Nakładka | Adres URL | Zalecany rozmiar |
|---|---|---|
| Bingo | `http://localhost:8888/Overlay` | 700 x 700 |
| Odliczanie | `http://localhost:8888/Countdown` | dowolny (dopasuj do układu) |
| Losowanie | `http://localhost:8888/Lottery` | np. 800 x 500 (przezroczyste tło, treść pojawia się tylko podczas losowania) |

Koło fortuny: adres `http://localhost:8888/Wheel`, zalecany rozmiar 620 x 720 (przezroczyste tło).

Rozmiar źródła można później zmieniać w OBS, a plansza bingo skaluje się automatycznie. Aktywatory wiadomości odtwarzają dźwięk przez nakładkę bingo, więc źródło musi być aktywne w OBS.

## 🖥️ Panel admina

Menu na górze strony udostępnia:

| Sekcja | Opis |
|---|---|
| **Bingo → Panel admina** (`/Admin`) | Zakładka **Plansza**: edycja tekstu i oznaczanie kafelków. Zakładka **Wygląd**: kolory, zaokrąglenia, rozmiar kafelków i kolor linii z podglądem. Zakładka **Ustawienia**: uprawnienia moderatorów i VIP-ów oraz ukrywanie nakładki po czasie bez aktywności |
| **Odliczanie → Panel admina** | Ustawienie czasu (w minutach), start, pauza i reset oraz wygląd odliczania |
| **Losowanie → Panel admina** (`/Admin/Lottery`) | Zakładka **Aktywne losowanie**: wybór losowania i Start, Zamknij zapisy, Losuj teraz, Anuluj oraz lista zapisanych odświeżana na żywo. Zakładka **Zarządzanie**: lista losowań i formularz (nazwa, komenda zapisu, mnożnik szans suba, liczba zwycięzców, timer). Zakładka **Wyniki**: historia losowań ze zwycięzcami i ich szansami oraz przycisk **Losuj ponownie**. Zakładka **Wygląd**: kolory biletu losowania i zwycięzcy, kolor czcionki, kolor i krycie odcinka z licznikiem, podgląd na żywo oraz **Przywróć domyślne** |
| **Koło fortuny → Panel admina** (`/Admin/Wheel`) | Zakładka **Koło**: pola (każde w osobnej linii), przycisk **Zakręć kołem** i przełącznik widoczności na nakładce. Zakładka **Historia**: ostatnie 100 wyników. Zakładka **Wygląd**: kolory, szerokość koła i czas kręcenia z podglądem. Zakładka **Ustawienia**: dodawanie nowego koła (od razu staje się wybranym), wybór, zmiana nazwy i usuwanie kół oraz czy wysyłać wylosowaną wartość na czat |
| **Nagrody** (`/Admin/Rewards`) | Lista nagród za punkty kanału. Przycisk **Pobierz listę osób** przy nagrodzie pobiera na żywo nieodebrane wykupienia: nick pojawia się tyle razy, ile razy osoba wykupiła nagrodę (z podsumowaniem i przyciskiem Kopiuj). Aplikacja niczego nie oznacza jako zrealizowane, wykupienia zostają w kolejce Twitcha |
| **Aktywatory wiadomości → Aktywatory** | Dodawanie fraz z plikami MP3 odtwarzanymi po ich wpisaniu na czacie |
| **Aktywatory wiadomości → Ustawienia** | Włączanie aktywatorów, dozwolone role (subskrybent, VIP, moderator, streamer) i cooldown |
| **⚙️** (`/Admin/Twitch`) | Client ID i Client Secret aplikacji Twitch oraz połączenie z kontem |

### 🎁 Ograniczenie nagród za punkty

Twitch pozwala odczytać wykupienia tylko nagród utworzonych przez tę samą aplikację (Client ID). Lista nagród wyświetla się zawsze, ale dla nagród dodanych ręcznie w panelu Twitcha przycisk **Pobierz listę osób** może pokazać błąd 403.

## 💬 Komendy Twitch

Po połączeniu aplikacji z kanałem Twitch dostępne są komendy sterujące planszą.

| Komenda | Opis | Kto może użyć |
|---|---|---|
| `!bingo <numer>` | Oznacza kafelek jako wykonany | Streamer oraz (jeśli włączone w panelu) moderatorzy i VIP-y |
| `!bingoreset` | Resetuje całą planszę | Streamer |
| `!bingolosuj` | Układa kafelki losowo | Streamer |
| `!sounds` | Wypisuje na czacie listę dostępnych dźwięków (co najwyżej raz na 30 s) | Osoby, które mogą wywoływać dźwięki (ustawienia aktywatorów) |
| `!bingostatus` | Pokazuje nakładkę, jeśli była ukryta po czasie bez aktywności | Streamer oraz (jeśli włączone) moderatorzy i VIP-y |

Przykłady:

```
!bingo 1
!bingo 18
!bingoreset
!bingolosuj
```

- Numer spoza zakresu nie zmienia planszy.
- Reset usuwa wszystkie oznaczenia wykonanych kafelków.

### 🔒 Uprawnienia

Uprawnienia są sprawdzane na podstawie odznak użytkownika Twitch wysyłającego wiadomość. Dostęp moderatorów i VIP-ów włączasz w **Panelu admina → Uprawnienia**. Streamer zawsze ma dostęp.

| Rola na kanale | `!bingo` | `!bingoreset` | `!bingolosuj` |
|---|---|---|---|
| Widz | ❌ | ❌ | ❌ |
| VIP | ⚙️ opcjonalnie | ❌ | ❌ |
| Moderator | ⚙️ domyślnie ✅ | ❌ | ❌ |
| Streamer | ✅ | ✅ | ✅ |

Aktywatory wiadomości mają osobne uprawnienia (w tym subskrybenci), ustawiane w **Aktywatory wiadomości → Ustawienia**.

## 🎟️ Losowanie

Streamer tworzy losowania w **Losowanie → Panel admina → Zarządzanie**, a uruchamia je w zakładce **Aktywne losowanie**. Zawsze jedno z nich jest domyślne.

| Komenda | Opis | Kto może użyć |
|---|---|---|
| `!ticket` (komendę każdego losowania ustawiasz w panelu) | Zapisuje widza do trwającego losowania, jeden zapis na osobę | Widzowie i streamer |
| `!loteria start` | Uruchamia domyślne losowanie | Streamer |
| `!loteria start <nazwa>` | Uruchamia losowanie o podanej nazwie | Streamer |
| `!loteria zamknij` | Zamyka zapisy: nowe zapisy są odrzucane, a timer przestaje losować automatycznie. Zwycięzców losujesz potem ręcznie | Streamer |
| `!loteria losuj` | Kończy trwające losowanie od razu, bez względu na timer | Streamer |

- Losowanie kończy się po upływie timera (jeśli ustawiono) albo po `!loteria losuj` lub przycisku **Losuj teraz** w panelu.
- Zapisy możesz zamknąć wcześniej (`!loteria zamknij` lub przycisk **Zamknij zapisy**). Po zamknięciu nikt nowy się nie zapisze, timer przestaje losować samodzielnie, a wynik losujesz ręcznie. Nakładka pokazuje wtedy napis „Zamknięte”.
- Zwycięzcy są różnymi osobami, domyślnie wygrywa jedna. Liczbę zwycięzców ustawiasz w losowaniu.
- Streamer też może się zapisać tą samą komendą co widzowie (bez bonusu suba).
- W zakładce **Wyniki** przycisk **Losuj ponownie** losuje od nowa zwycięzców wybranego rozdania spośród tych samych zapisanych. Nowy wynik trafia na czat i nakładkę, a poprzedni zostaje w historii. Ponowne losowanie jest możliwe, gdy nie trwa żadne losowanie.
- W zakładce **Wygląd** zmieniasz kolory nakładki. Zapisana zmiana pojawia się w OBS od razu, bez odświeżania źródła.
- Subskrybenci mają większą wagę (domyślnie x5). Szansa na wygraną to waga widza podzielona przez sumę wag wszystkich zapisanych.
- Wynik pisze na czacie konto streamera: kto wygrał i jaką miał szansę. Nakładka `/Lottery` pokazuje zwycięzców przez 30 sekund.
- Trwające losowanie jest zapisane w bazie, więc przeżywa restart aplikacji.

## 🎡 Koło fortuny

| Komenda | Opis | Kto może użyć |
|---|---|---|
| `!kolo` lub `!koło` | Kręci wybranym kołem | Streamer |
| `!kolo <nazwa>` | Wybiera koło o tej nazwie i nim kręci | Streamer |

- Koło potrzebuje co najmniej 2 pól (najwyżej 500, po 60 znaków). Powtórzone pole ma większą szansę.
- Tym samym kołem można kręcić dowolnie wiele razy, wylosowane pole na nim zostaje.
- Dodanie lub usunięcie pola widać od razu w OBS i w panelu. Zmiany zrobione w trakcie kręcenia pojawiają się po jego zakończeniu.
- Wynik trafia na czat i do historii dopiero po zatrzymaniu koła. Wysyłanie na czat można wyłączyć w zakładce **Ustawienia**.
- Po zatrzymaniu koła panel admina pyta, co dalej: **Losuj ponownie**, **Usuń z koła** (jedno wylosowane pole, a przy powtórzeniach także wszystkie takie) albo **Zostaw na kole**.
- Koło z nagród: w zakładce **Koło** pobierz nagrody z Twitcha, wybierz jedną, wczytaj nieukończone wykupienia i stwórz koło. Niczego nie oznacza jako zrealizowane. Obowiązuje to samo [ograniczenie nagród](#-ograniczenie-nagród-za-punkty) co na stronie **Nagrody**.
- Powyżej ok. 130 pól koło nie pokazuje napisów na wycinkach, wynik widać na tabliczce.

## 🍬 Landrynkowy wyścig

Nakładka: `http://localhost:8888/Race`, zalecany rozmiar 900 x 650 (przezroczyste tło, widoczna tylko podczas wyścigu i przez 12 sekund po nim).

| Komenda | Opis | Kto może użyć |
|---|---|---|
| `!wyscig` lub `!wyścig` | Otwiera zapisy | Streamer oraz (można wyłączyć) moderatorzy, VIP-y i subskrybenci |
| `!wyscig stop` | Przerywa wyścig | Streamer |
| `!jade` (można zmienić) | Dołącza do wyścigu w czasie zapisów | Wszyscy |
| `!go` (można zmienić) | Doping: efekt na własnym cukierku, nie przyspiesza, domyślnie najwyżej raz na 3 s | Uczestnicy |

- **Wyścig cukierków → Panel admina**: otwarcie zapisów, przerwanie, wyścig próbny z botami (bez czatu i rankingu) i podgląd na żywo.
- **Ranking**: wygrane, miejsca na podium i starty każdego widza, 20 ostatnich wyścigów oraz zerowanie.
- **Ustawienia**: komendy, role mogące otwierać zapisy, odstęp między wyścigami, czas zapisów, długość biegu, liczba torów (2–12), doping, komunikaty na czacie, tytuł, kolory i szerokość nakładki.
- Naraz trwa tylko jeden wyścig. Z czatu można go włączyć co 5 minut (ustawienie, 0 wyłącza). Streamera i panelu odstęp nie dotyczy.
- Wystarczy 1 chętny, ale taki samotny wyścig nie liczy się do rankingu. Gdy jest ich więcej niż torów, zawodnicy są losowani.

## 📄 License

This project is licensed under the Apache License 2.0.

Copyright © 2026 Luu

All rights reserved.
