# Goale do sprawdzenia w grze

## Zasady

- Goal = co zrobić w grze i co ma się stać. Numeracja ciągła od G1, numerów nie używamy ponownie.
- Agent sam sprawdza przez Agent Bridge i logi wszystko, czego nie trzeba widzieć. Na resztę są **pytania na dole pliku**: użytkownik odpowiada tylko tam (po `Odp:`).
- Goal działa: agent go usuwa, wniosek idzie do `Docs/Design/` albo `Docs/Research/`, notatka do `Docs/History/log.md`. Nie działa: poprawka z nowym goalem albo `Docs/BACKLOG.md`.
- Przed testem po zmianie kodu: zamknij grę, zbuduj w VS, uruchom grę przez Steam, włącz Agent Bridge.

Następny numer: **G94**

Stan 2026-11-28: wszystkie starsze goale zaliczone (lista w `Docs/History/log.md`). Otwarte tylko te poniżej.

## Otwarte goale

| Goal | Co ma działać | Kto sprawdza |
|---|---|---|
| G91 | Po buildzie kup auta Honest, Wrecker i Dealer (`Scripts/try_buycar.cs`, archetyp w pętli), potem `Scripts/probe_tireinterior.cs`: opony i felgi poniżej 100% i zbliżone do stanu auta (wrak 3–40%), wnętrze wg archetypu (log `[OXL:WEAR] interior=`). Po zapisie i wczytaniu gry te same wartości. W grze opona i fotel wraku wyglądają na zużyte. | agent + użytkownik (wygląd, P1) |
| G92 | Honest jako "strzał" (2026-12-01): `oxl_generate` 40+ ogłoszeń, w logu `[OXL:GEN]` Honest ma Apparent średnio ok. 65% (wszystkie poziomy) (L1 najtańszy względem stanu). Kup Honest (`Scripts/try_buycar.cs`): części w `probe_tireinterior.cs` i w grze blisko stanu z ogłoszenia (L1 ±25%, L3 ±8%), nie połowa jak wcześniej. Auto odpala. | agent + użytkownik (czy czuć okazję) |
| G93 | Lista aut i lista części na oxl.com: przewiń w dół, kliknij ogłoszenie, przycisk "< Back" na stronie ogłoszenia (nie Back przeglądarki): lista w tym samym miejscu. Ogłoszenie otwarte z innego miejsca (np. Geargle): "< Back" wraca tam. | użytkownik |

## Pytania (odpowiadaj tutaj, po "Odp:")

P1 (G91): po buildzie obejrzyj w garażu wrak kupiony na OXL: czy w menu stanu auta wnętrze i opony nie pokazują już 100%? (Wcześniej pisałeś, że wnętrze zawsze 100%; skrypt pokazał u wraku 86%, więc podaj, gdzie widzisz te 100%.)
Odp:
