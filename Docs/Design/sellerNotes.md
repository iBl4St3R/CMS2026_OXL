# Opisy sprzedawców aut (przebudowa 2026-12-01)

Użytkownik dał wolną rękę ("zaprojektuj po swojemu"), zostają kolory w tekście (czyta się przyjemnie, nie ściana tekstu). Kod: `SellerNotes.cs`; stary `SellerNoteBuilder.cs` usunięty 2026-12-01.

## Cel

1. **Opis to główna wskazówka**, kto sprzedaje. Ceny zachodzą na siebie, gwiazdki też, więc gracz uczy się czytać ogłoszenia. Każdy archetyp ma stałe "znaki" (tells), poziom zmienia tylko to, jak dobrze są ukryte.
2. **Objawy, nie diagnozy.** Usterki opisane objawami ("piszczy przy hamowaniu"), które zawsze znaczą ten sam układ. Gracz uczy się słownika objawów (tabela debug pomaga). Uczciwy L1 zna tylko objaw, L2 zgaduje przyczynę, L3 podaje część.
3. **Krótko i w sekcjach**, nie trzy akapity przypadkowych zdań: nagłówek, historia, stan, warunki.
4. Teksty spójne ze stanem auta (zasada 5: kłamstwa tylko w opisie, i to tylko u Dealera i Scammera).

## Budowa opisu

| Sekcja | Co | Wygląd |
|---|---|---|
| Nagłówek | jedno zdanie sprzedawcy o aucie | pogrubione |
| Historia | dlaczego sprzedaje, skąd ma auto (1–2 zdania) | zwykły tekst, dygresje kursywą |
| Stan | co wie o aucie: dobre rzeczy, objawy usterek, niepewności | kolory wg znaczenia |
| Warunki | cena, oględziny, negocjacje (1 zdanie) | zwykły tekst |

## Kolory (znaczenie stałe w całym serwisie)

| Kolor | Znaczy |
|---|---|
| zielony | konkretna dobra rzecz (wymienione opony, serwis) |
| pomarańczowy | przyznany problem albo objaw |
| złoty | reklama, przymiotniki sprzedażowe (Dealer, Scammer) |
| czerwony | presja, pośpiech (Scammer) |
| kursywa | dygresja, niepewność, komentarz sprzedawcy |

## Znaki archetypów

- **Honest:** konkret (liczby, rachunki, kto serwisował), zawsze choć jedna wada albo "nic więcej nie wiem", żadnych słów reklamowych.
  - L1 (nowicjusz): język laika, objawy bez przyczyn, "nie wiem, ile to warte" (to jest okazja), czasem coś niejasnego (ukryta wada), czasem "wujek coś wymieniał" (dobre niespodzianki).
  - L2 (praktyk): objaw i prawdopodobna przyczyna, daty i przebiegi serwisów.
  - L3 (pasjonat): nazwy części, koszt naprawy, segregator z rachunkami, cena twarda.
- **Dealer:** wygląd i reklama (złoty), mechanika ogólnikami i absolutami ("zero problemów"), historia serwisowa "zgubiona", presja. L3 udaje pasjonata, ale nigdy nie poda ani jednej konkretnej wady.
- **Wrecker:** krótko, niepewność ("nie wiem", "stało od lat", "jak stawiałem, to jeździło"), "przyjedź z lawetą", bez zwrotów. L3 handlarz: zdawkowo, "dobre części poszły".
- **Scammer** (użytkownik 2026-12-01): L1 to żart, oczywisty scam, który ma rozśmieszyć (tajemne technologie, absurd, parodie; wybrane teksty z dawnego buildera, bez stereotypów i szantażu). L2 czasem dalej głupi i zarozumiały, pośpiech i płatność poza OXL; w opisie "prawdziwy" przebieg dużo niższy niż w parametrach, do tego moc 5x. L3 poważny i realny opis, nie zgadzają się parametry (moc, kolor, wersja, silnik).

## Słownik objawów (FaultFlags)

| Usterka | Objaw (L1) | Układ |
|---|---|---|
| TimingBelt | cykanie z silnika na zimnym | rozrząd |
| HeadGasket | biały dym z wydechu, ubywa płynu | głowica |
| SuspensionWorn | stuka na progach zwalniających | zawieszenie |
| BrakesGone | piszczy przy hamowaniu, miękki pedał | hamulce |
| ExhaustRusted | coraz głośniej, "jak traktor" | wydech |
| ElectricalFault | kontrolki mrugają | elektryka |
| GlassDamage | pęknięta szyba | szyby |

## Etapy

1. ✔ Projekt, silnik, Honest (wszystkie poziomy). Przy okazji: usterki Honest są teraz naprawdę w aucie (wcześniej obniżały tylko cenę).
2. ✔ Dealer (usterki "przykryte" zaletą, `Spin`), Wrecker (zgaduje usterki, `WreckerGuess`), Scammer (wg `scammer.md`), usunięcie `SellerNoteBuilder.cs`. Przebieg w opisie jako znacznik `{odo}`, liczba w jednostce gracza przy wyświetlaniu (`SellerNotes.Render`).

## Zdanie z parametrami (2026-12-01)

Na końcu opisu czasem zdanie z danymi auta ("Full specification: …", "Specs: …", "Details: …", "For the record: …", "It is …"): wersja, silnik, moc, kolor tak jak na stronie (`ScammerLies.SpecsSentence`). Piszą je wszyscy (Honest L1 25%, Honest L2/L3 i Dealer 65%, Wrecker 25%, Scammer L2/L3 75%, Scammer L1 nigdy), bo samo "Full specification" zdradzało scammera (użytkownik). U scammera dane kłamią, u reszty są prawdziwe: gracz sprawdza, czy się zgadzają (pigułki, zdjęcia, wiki).

## Tytuły (2026-12-01, `ItemStoryBuilder.CarTitle`)

Tytuł nie zdradza archetypu wprost (wcześniej "honest car, see description"). Część tytułów każdego sprzedawcy losuje się ze wspólnej neutralnej puli ("{auto}, {kolor}", "{rok} {auto} for sale"), reszta w jego stylu:

| Sprzedawca | Neutralne | Styl |
|---|---|---|
| Honest | 45% | L1 "Selling my…", "Mum's old…"; L2 serwis, historia; L3 "long term owner", "receipts" |
| Wrecker | 45% | "not running", "barn find", "spares or repair" |
| Dealer L1 | 15% | hasła wielkimi literami: `* PERFECT * WARRANTY *`, `* IMPORTED *`, `* FINANCE *` |
| Dealer L2 | 45% | elegancka reklama, hasło wielkimi literami w 20% |
| Dealer L3 | 45% | jak pasjonat ("cherished example", "collector owned"), bez haseł |
| Scammer L1 | 0% | zawsze krzyk i "!!!" |
| Scammer L2 | 30% | "must go today", "urgent sale" |
| Scammer L3 | 45% | zwyczajnie ("careful owner, full history") |

Hasła Dealera w opisie (warunki) według tej samej zasady: L1 często, L2 rzadko, L3 wcale.

## Różnorodność

Ok. 200 wariantów zdań na archetyp (użytkownik 2026-12-01): Honest 213, Dealer 200, Wrecker 200, Scammer 204 (liczone jako argumenty `Pick` w metodach archetypu, z objawami i wymówkami). Na jedno połączenie archetypu i poziomu od kilku do kilkuset tysięcy kombinacji opisu. Objawy usterek mają po 2 warianty na poziom: oba znaczą ten sam układ.
