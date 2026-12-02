# Ceny aut na OXL

Decyzja użytkownika 2026-12-01. Kod: `ListingSystem.RollPrice`, `ListingSystem.AsIsValue`. Pomiar: `Docs/Research/Market.md` (G94).

## Cel

1. Gracz przegląda ogłoszenia, porównuje i uczy się, co kupić. Sama cena nie zdradza sprzedawcy: widełki archetypów zachodzą na siebie.
2. **Honest (każdy poziom) to nagroda.** Auto dobre (średnio ok. 65%) i tańsze niż wycena gry. Honest L1 to najlepsza okazja.
3. **Dealer i Wrecker to słaby wybór**, ale nie kara: Wrecker po naprawie daje zysk, tylko mniejszy i za więcej pracy; Dealer wychodzi mniej więcej na zero, L3 lekko na minus.
4. **Scammer to kara:** płacisz za wygląd, przyjeżdża wrak.
5. Ceny wyższe niż w 0.7.0 (tam ok. 10% wartości nowego, 2–3x poniżej wyceny gry), ale kupno nadal ma się opłacać.

## Model

- **Podstawa = wycena gry dla auta w danym stanie, bez naprawy:** `wartość nowego × (0.04 + 0.52 × stan)`. Stan: prawdziwy u Honest, z ogłoszenia u Dealera i Scammera, u Wreckera najwyżej 30% (przy dostawie zawsze wrak, test 2026-12-01).
- **Rocznik nie wpływa na cenę** (gra go nie liczy; wcześniej kara do 45% za wiek).
- Mnożnik archetypu (losowy z widełek), szum ±3%, mnożnik trudności (Easy 0.85, Normal 1.0, Hard 1.2).
- Honest: rabat za każdą ujawnioną usterkę (L1 11%, L2 8%, L3 6%).
- Granice: 3% do 90% wartości nowego auta.

| Sprzedawca | L1 | L2 | L3 |
|---|---|---|---|
| Honest | 0.55–0.85 | 0.72–1.00 | 0.88–1.10 |
| Wrecker | 0.85–1.25 | 0.95–1.35 | 1.05–1.45 |
| Dealer (od wyglądu) | 0.85–1.05 | 0.88–1.08 | 0.75–0.92 |
| Scammer (od wyglądu) | 0.95–1.25 | 0.80–1.05 | 0.65–0.85 |

## Przykład: Bolt Nevada (nowy ok. $55 000, po naprawie gra daje ok. $39 500)

Koszt naprawy szacowany na ok. 0.45 × wartość nowego × (1 − stan) (części mechaniczne ok. $20 000 komplet, plus karoseria). Szacunek, nie pomiar.

| Ogłoszenie | Cena | Naprawa | Zysk |
|---|---|---|---|
| Honest L1, 65% | ok. $14 600 | ok. $8 700 | ok. +$16 000 |
| Honest L3, 67% | ok. $21 300 | ok. $8 200 | ok. +$10 000 |
| Wrecker L2, 15% | ok. $7 500 | ok. $21 000 | ok. +$11 000 (dużo pracy) |
| Dealer L1, wygląd 70%, naprawdę 31% | ok. $20 000 | ok. $13 000 | ok. +$6 500 |
| Dealer L2, wygląd 80%, naprawdę 25% | ok. $24 700 | ok. $15 000–19 000 | ok. 0 do −$4 000 |
| Scammer L3, wygląd 85% | ok. $20 000 | wrak po `SalvageCar` | duża strata |

## Do sprawdzenia

- G94: czy w playteście ceny "czuć" (okazja vs przepłata) i czy zysk z Honest nie jest za duży.
- Koszt naprawy w modelu to szacunek. Rzeczywisty (ceny części w sklepie, naprawa na stole) zmierzyć, jeśli zysk wyjdzie dziwnie.
