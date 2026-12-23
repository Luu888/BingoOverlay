# Zakładki w panelu bingo (zaakceptowane 2026-12-23)

## Cel
Panel bingo (`/Admin`) ma działać jak dotąd, ale mieć zakładki jak Koło fortuny i Losowanie.

## Zakładki
- **Plansza** (domyślna): siatka 5×5 (klik, edycja tekstu, zapis).
- **Wygląd**: pola z `/Appearance` (kolory, kolor linii, zaokrąglenie, rozmiar kafelka), podgląd kafelka, „Zapisz wygląd”.
- **Ustawienia**: uprawnienia i ukrywanie overlaya.

Po zapisie ustawień lub wyglądu panel wraca na tę samą zakładkę.
Link „Dostosowanie wyglądu” znika z menu, a `/Appearance` przekierowuje na zakładkę Wygląd.

## Odświeżanie panelu
- `TileUpdated` (już działa), `BoardReset` i `BoardShuffled` zmieniają planszę w miejscu, bez przeładowania, także gdy otwarta jest inna zakładka.
- Po zerwaniu połączenia panel łączy się ponownie (bez limitu prób) i pobiera aktualny stan.

## Poza zakresem
Komendy czatu, logika `BingoService`, nakładka OBS, baza danych.

## Podejścia
- **Zakładki Bootstrapa i style z koła/losowania (wybrane):** spójny wygląd, mało nowego kodu.
- **Własne zakładki lub osobne strony:** trzeci, niepasujący wygląd albo przeładowania przy każdym przejściu.
