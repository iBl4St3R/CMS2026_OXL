# Goale do sprawdzenia w grze

## Zasady

- Goal = co zrobić w grze i co ma się stać. Numeracja ciągła od G1, numerów nie używamy ponownie.
- Agent sam sprawdza przez Agent Bridge i logi wszystko, czego nie trzeba widzieć. Na resztę są **pytania na dole pliku**: użytkownik odpowiada tylko tam (po `Odp:`).
- Goal działa: agent go usuwa, wniosek idzie do `Docs/Design/` albo `Docs/Research/`, notatka do `Docs/History/log.md`. Nie działa: poprawka z nowym goalem albo `Docs/BACKLOG.md`.
- Przed testem po zmianie kodu: zamknij grę, zbuduj w VS, uruchom grę przez Steam, włącz Agent Bridge.

Następny numer: **G104**

Stan 2026-11-28: wszystkie starsze goale zaliczone (lista w `Docs/History/log.md`). Otwarte tylko te poniżej.

## Otwarte goale

| Goal | Co ma działać | Kto sprawdza |
|---|---|---|
| G103 | Znaczek NEW (`site.md` 20). (a) Po buildzie pierwsze wejście na oxl.com: brak NEW (stare ogłoszenia uznane za widziane), w `Session/OXL/` powstaje `seen.dat`. (b) Poczekaj godzinę gry, odśwież Cars/Parts: nowe ogłoszenia mają czerwone NEW w prawym górnym rogu zdjęcia (wiersz i karta), nie zasłania STOCK PHOTO ani FEATURED. (c) Przewiń listę w dół i odśwież: przewinięte bez NEW, nieprzewinięte i strona 2 dalej NEW. (d) Otwarcie ogłoszenia = po powrocie bez NEW. (e) Przejście na inny adres w tym samym oknie i przewijanie tam nie zdejmuje NEW z OXL. (f) Zapis gry, wczytanie: stan zostaje. Logi `[OXL:SEEN]` bez `failed`. | agent (a, d, f przez Bridge), użytkownik (wygląd b, c, e) |

## Pytania (odpowiadaj tutaj, po "Odp:")

