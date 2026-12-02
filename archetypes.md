# OXL — Archetype System
## Technical Reference v0.3.0
### Checkpoint

---

## Przegląd

System archetypów kontroluje jak generowane jest ogłoszenie i
w jakim stanie trafia auto do gracza po zakupie.
Każde ogłoszenie ma przypisany `SellerArchetype` i `ArchetypeLevel` (1–3).
Te dwie wartości determinują: apparent, actual, honesty, body,
cenę, rating, TTL, opis i stan mechaniczny po spawnie.

---

## Enum SellerArchetype

```
public enum SellerArchetype { Honest, Wrecker, Dealer, Scammer }
```

### Prawdopodobieństwo losowania (RollArchetype)
| Archetype | Szansa |
|---|---|
| Honest | 20% |
| Wrecker | 35% |
| Dealer | 30% |
| Scammer | 15% |

---

## Kluczowe zmienne per listing

| Zmienna | Opis |
|---|---|
| `ApparentCondition` | Co gracz widzi w ogłoszeniu (0–1) |
| `ActualCondition` | Prawdziwy stan mechaniki (0–1) |
| `BodyCondition` | Stan karoserii po spawnie (0–1) |
| `Honesty` | Stosunek actual/apparent — nie przechowywany, używany przy generowaniu |
| `FairValue` | Uczciwa cena rynkowa dla danego actual (z JSON) |
| `Price` | Cena ogłoszenia (może być > lub < FairValue) |
| `Faults` | FaultFlags — ukryte usterki |

---

## HONEST

### Filozofia
Nie kłamie. L1 nie wie wszystkiego, L3 wie wszystko.
Cena = stan faktyczny. Usterki ujawniane w opisie.
**Od 2026-12-01 (decyzja użytkownika): Honest to "strzał" dla gracza.** Auta zadbane, średnio ok. 65% (od podbicia 2026-12-01), gdy reszta rynku to ok. 30%. Honest L1 to najlepsza okazja na rynku: dobre auto tanio, bo sprzedawca nie zna jego wartości. Gracz ma chcieć trafić Honest L1 i bać się scammera L3.

### Apparent (RollApparent)
| Level | Rozkład | Zakres | Średnio |
|---|---|---|---|
| L1 Novice | Beta(4.0, 2.2) | 0.40–0.90 | ~65% |
| L2 Experienced | Beta(4.2, 2.2) | 0.42–0.90 | ~66% |
| L3 Veteran | Beta(4.5, 2.2) | 0.45–0.92 | ~67% |

Podbite 2026-12-01 po podglądzie 4 aut (~45–50%): użytkownik chce średnio o ok. 10 pkt lepiej, wszystkie poziomy podobnej jakości. Poziomy różnią się ceną, wiedzą (honesty) i niespodziankami przy dostawie (L1 lepsze części, L2/L3 jeden słabszy układ), te zasady bez zmian.

### Honesty (RollHonesty)
| Level | Zakres | Sens |
|---|---|---|
| L1 | 0.88–0.98 | uczciwy ale może nie wiedzieć wszystkiego |
| L2 | 0.92–0.99 | dobrze zna auto |
| L3 | 0.96–1.00 | zna auto w 100% |

### Body (RollBodyCondition)
actual × (0.92–1.04) — karoseria odzwierciedla stan faktyczny

### Cena
base = AsIsValue(actual), czyli wycena gry dla auta w tym stanie (`Docs/Design/carPrices.md`)
mult = L1: 0.55–0.85×  L2: 0.72–1.00×  L3: 0.88–1.10× (od 2026-12-01)
rabat za FaultFlags: L1 11%, L2 8%, L3 6% za usterkę (razem 7–48%)

### Rating / TTL
| Level | Rating | TTL |
|---|---|---|
| L1 | 3★ lub 4★ | 200–500s |
| L2 | 4★ lub 5★ | 250–600s |
| L3 | 5★ (80%) | 300–700s |

### ApplyWear — ApplyHonestWear()
Osobna ścieżka (nie normalny ApplyWear).
- Karoseria i rama: actual × 0.85–1.0.
- Części mechaniczne wokół actual (od 2026-12-01; wcześniej actual × 0.35–0.75, czyli ogłoszenie 50% dawało auto ok. 25%): L1 × 0.75–1.10, L2 × 0.85–1.05, L3 × 0.92–1.04.
- Świece i filtry 10–40%. Opony i felgi `TryWheelWear`, wnętrze actual × 0.85–1.05.
- L1: 3–5 części na 70–85% (niespodzianka). L2/L3: jeden układ (amortyzatory, sprzęgło, rozrząd, hamulce, alternator, pompa wody) gorszy o 20–35% (L3 do 3 części).
- Części do odpalenia minimum 22% (auto odpala).
- Usterki z opisu są w aucie (od 2026-12-01, `GameBridge.FaultHits`): części układu z usterką dostają zużycie usterki z `WearForPart` (wcześniej usterka Honest obniżała tylko cenę).

---

## Wrecker

### Filozofia
Auta to de facto wraki — stojące latami na posesjach, nieużywane.
Wszystkie części mechaniczne, karoseria i rama zawsze w zakresie 0–0.3.
Właściciel zamiast oddać na złom wystawia na aukcji.
Każdy level to inny typ sprzedawcy z inną wiedzą i strategią cenową.

**L1 — Właściciel złomu (nieświadomy)**
Wystawia auto, nie wie co jest w środku. Wie tylko że nie odpala
i stoi od lat. Ceny niskie bo się nie zna. Nie kłamie — po prostu
nie ma pojęcia co sprzedaje.
Mechanic surprise: szansa 15–20% że 3–4 losowe indexedParts
dostają kondycję 0.50–0.80 zamiast wyliczonej — właściciel
nie wiedział że je ma, gracz odkrywa przy demontażu.

**L2 — Właściciel złomu (świadomy)**
Wie dokładnie co ma i ile to jest warte. Sprawdził, zinwentaryzował.
Brak szansy na lepsze części jak u L1 — wycenił wszystko.
Ceny realne za wrak, negocjuje twardo.

**L3 — Handlarz Wrecker**
Skupuje auta od L1 i L2, zabiera lepsze części, wystawia resztę
drożej. IndexedParts zawsze 0.02 — dobre już zabrał.
Ceny lekko wyższe niż L2 mimo gorszego stanu mechaniki.
Nie kłamie wprost ale sprzedaje celowo ogołocone auto.

### Apparent (RollApparent)
| Level | Rozkład | Zakres |
|---|---|---|
| L1 | Beta(1.5, 3.0) | 0.10–0.75 |
| L2 | Beta(1.2, 3.5) | 0.08–0.70 |
| L3 | Beta(1.0, 4.0) | 0.05–0.65 |

### Honesty (RollHonesty)
| Level | Zakres | Sens |
|---|---|---|
| L1 | 0.75–0.95 | nie kłamie, po prostu nie wie |
| L2 | 0.65–0.90 | wie co ma, nie ukrywa |
| L3 | 0.50–0.80 | wie więcej niż mówi (zabrał dobre części) |

### Body (RollBodyCondition)
Wszystkie levele — zawsze wrak:
| Level | Zakres |
|---|---|
| L1 | 0.00–0.30 |
| L2 | 0.00–0.30 |
| L3 | 0.00–0.30 |

### Cena
base = AsIsValue(actual) (`Docs/Design/carPrices.md`, od 2026-12-01)
mult = L1: 0.85–1.25×  L2: 0.95–1.35×  L3: 1.05–1.45× (wrak lekko ponad wycenę; naprawa się opłaca, ale słabiej niż u Honest)

### Rating / TTL
| Level | Rating | TTL |
|---|---|---|
| L1 | 3★ lub 4★ | 90–300s |
| L2 | 2★ lub 3★ | 60–200s |
| L3 | 2★ lub 3★ | 40–150s |

### ApplyWear
Wszystkie levele: **auto nie odpala, brak StartFloor.**

**L1 — ApplyWear() + mechanic surprise:**
Wszystkie indexedParts → 0.00–0.30 (wrak)
Wszystkie carParts     → 0.00–0.30 (wrak)
POST-PASS: wylosuj 10 indeksy z indexedParts,
szansa 30–50% → nadpisz kondycję na 0.50–0.80
(niespodzianki dla gracza, właściciel nie wiedział)

**L2 — ApplyWear():**
Wszystkie indexedParts → 0.00–0.30 (wrak)
Wszystkie carParts     → 0.00–0.30 (wrak)
Brak niespodzianek.

**L3 — ApplyWear():**
indexedParts → 0.02 (handlarz zabrał wszystko co dobre)
carParts     → 0.00–0.30 (karoseria nienaruszona — tylko mechanika ogołocona)

---

## DEALER

### Filozofia
Naprawia karoserię, ukrywa mechanikę. Cena bazuje na
apparent (wyglądzie), nie actual. Im wyższy level tym
lepiej ukryta katastrofa mechaniczna.

### Apparent (RollApparent)
| Level | Rozkład | Zakres |
|---|---|---|
| L1 Backyard | Beta(3.0, 1.5) | 0.50–0.88 |
| L2 Pro | Beta(3.5, 1.2) | 0.65–0.95 |
| L3 Criminal | Beta(5.0, 1.0) | 0.80–1.00 |

### Honesty (RollHonesty)
| Level | Zakres | Sens |
|---|---|---|
| L1 | 0.35–0.55 | polakierował i tyle |
| L2 | 0.20–0.40 | głęboki scam |
| L3 | 0.05–0.20 | auto to atrapa |

### Body (RollBodyCondition)
| Level | Zakres | Sens |
|---|---|---|
| L1 | 0.60–0.75 | umył, podmalował |
| L2 | 0.75–0.90 | profesjonalny detailing |
| L3 | 0.90–0.99 | perfekcyjne, nie do odróżnienia |

### Cena
base = AsIsValue(apparent)  ← wycena od wyglądu, nie mechaniki! (`Docs/Design/carPrices.md`, od 2026-12-01)
mult = L1: 0.85–1.05×  L2: 0.88–1.08×  L3: 0.75–0.92× ("okazja")

### Rating / TTL
| Level | Rating | TTL |
|---|---|---|
| L1 | 3★ lub 4★ | 300–600s |
| L2 | 4★ lub 5★ | 400–700s |
| L3 | 5★ (80%, sfałszowany) | 500–900s |

### ApplyWear
Normalny ApplyWear() — StartFloor = 0.20 (auto odpala).

---

## SCAMER

> Przebudowa wyglądu ogłoszeń scammera (poziomy, niezgodności L3, ocena 3–3,5): `Docs/Design/scammer.md` (projekt 2026-11-26).

### Filozofia
Totalne kłamstwo. Zdjęcia i opis wiarygodne — auto które
gracz dostaje to złom. Wszystkie części na 0.02, fluidy spuszczone.
SalvageCar() wewnętrznie przez silnik gry:
rama zniszczona, brak kluczowych elementow np maski, drzwi, pól silnika etc.
(BRAK KONTROLI NAD FUNKCJA SALVAGECAR())
[FLOW: SpawnCar()-> SalvageCar() >mod: narzut czesci 2%]

### Apparent (RollApparent)
| Level | Rozkład | Zakres |
|---|---|---|
| L1 Amateur | Beta(1.5, 2.5) | 0.15–0.65 |
| L2 Intermediate | Beta(2.5, 2.0) | 0.35–0.80 |
| L3 Expert | Beta(4.0, 1.5) | 0.65–0.98 |

### Honesty (RollHonesty)
| Level | Zakres | Sens |
|---|---|---|
| L1 | 0.25–0.50 | nie umie zbudować dobrego kłamstwa |
| L2 | 0.12–0.30 | lepszy storytelling |
| L3 | 0.03–0.13 | totalna fikcja |

### Body (RollBodyCondition) (TO NIE MA ZNACZENIA - SCAMER ZAWSZE WYBIERA ZDJECIA DO AUTA NAJLEPSZEJ JAKOSCI A ZAKUPIONE AUTO TO SMIEĆ)
| Level | Zakres | Sens |
|---|---|---|
| L1 | actual × 0.90–1.10 (cap 0.75) | łatwy do wykrycia |
| L2 | 0.40–0.65 | trudniejszy do wykrycia |
| L3 | 0.62–0.87 | posprzątany, odmalowany |

### Cena
base = AsIsValue(apparent)  ← kłamstwo na poziomie wyceny (`Docs/Design/carPrices.md`, od 2026-12-01)
mult = L1: 0.95–1.25× (przepłata = czerwona flaga)
L2: 0.80–1.05× (rynkowa, brak sygnału)
L3: 0.65–0.85× ("lekko taniej od Honest")

### Rating / TTL
| Level | Rating | TTL |
|---|---|---|
| L1 | 1★ lub 2★ | 120–350s |
| L2 | 2★ lub 3★ (+ moc 5x w ogłoszeniu, `scammer.md` 2.2) | 200–500s |
| L3 | 3★ lub 3.5★ (od 2026-11-26, `scammer.md` 2.3) | 300–650s |

### ApplyWear — ApplyWreckerWear()
**Osobna ścieżka — nie używa normalnego ApplyWear().**

SalvageCar()          — bazowa destrukcja przez silnik gry
indexedParts → 0.02   — wszystkie części mechaniczne
carParts → 0.02       — karoseria
SetConditionOnBody(0.02) + SetConditionOnDetails(0.02)
SetFrameCondition(0.02)  + SetDetailsCondtition(0.02)
DrainFluids(true)     — olej, chłodnica, paliwo
Historia: mileage, year, tablica rejestracyjna


---

## AsIsValue — wycena gry (od 2026-12-01, zastępuje CalcFairValue)

Podstawa ceny: `wartość nowego × (0.04 + 0.52 × stan)`, czyli tyle, ile gra daje za auto w tym stanie bez naprawy (pomiar `Docs/Research/Market.md`, G94). Rocznik nie wpływa na cenę. `FairValue` w ogłoszeniu = AsIsValue(actual). Cały model i przykłady zysku: `Docs/Design/carPrices.md`.

---

## FaultFlags — ukryte usterki (TO NIE MA ZNACZENIA AUTO TO ZLOM)

```
[Flags] public enum FaultFlags
{
    TimingBelt     = 1 << 0,  // rozrząd — zabije silnik
    HeadGasket     = 1 << 1,  // głowica — najpoważniejsza
    SuspensionWorn = 1 << 2,  // zawieszenie
    BrakesGone     = 1 << 3,  // hamulce
    ExhaustRusted  = 1 << 4,  // wydech
    ElectricalFault= 1 << 5,  // elektryka
    GlassDamage    = 1 << 6,  // szyby
}
```

FaultFlags wpływają na:
- `WearForPart()` — odpowiednie kategorie dostają 0–0.12 zamiast normal
- `RollFaults()` — szansa per archetype+level+actual
- `SelectNote()` — Honest ujawnia usterki w opisie
- `RollPrice()` — Honest obniża cenę za każdą usterkę

**Scammer ignoruje FaultFlags** — wszystko i tak idzie na 0.02.

---

## Difficulty — mnożnik cen

| Difficulty | PriceMultiplier | Efekt |
|---|---|---|
| Easy | 0.85 | ceny 15% niższe |
| Normal | 1.00 | ceny bazowe |
| Hard | 1.20 | ceny 20% wyższe |

Stosowany jako ostatni krok w RollPrice(), przed zaokrągleniem.
Dotyczy wszystkich archetypów. Nie zmienia FairValue.

---

## PhotoCondition — zdjęcia w ogłoszeniu

| Archetype | Folder zdjęć | Sens |
|---|---|---|
| Dealer | `60100` (Good) | wypolerowane niezależnie od actual |
| Scammer | `60100` (Good) | ładne zdjęcia, przyjeżdża wrak; wyjątek od zasady 5 (decyzja użytkownika 2026-11-26, przebudowa scammera: `Docs/Design/scammer.md`) |
| Wrecker | `030` (Bad) | zapuszczone, brudne |
| Honest | zależnie od karoserii | 030 / 3060 / 60100 |

Od 2026-11-26 (paczka 2027, `CarPhotoPack.ConditionFolder`) folder wynika z `BodyCondition` (< 0.30 → 030, < 0.60 → 3060, reszta 60100), co daje te same foldery dla Dealera (karoseria 0.60+) i Wreckera (< 0.30). `PhotoCondition.cs` obsługuje już tylko stare paczki 2026.

---

## Pliki źródłowe

| Plik | Odpowiedzialność |
|---|---|
| `ListingSystem.cs` | generowanie listingów, RollArchetype/Level/Apparent/Honesty/Body/Price/TTL/Rating/Faults/Note |
| `GameBridge.cs` | ApplyWear(), ApplyScammerWear(), WearForPart() |
| `PartCatalog.cs` | klasyfikacja części → WearCat |
| `CarListing.cs` | model danych listingu |
| `PhotoCondition.cs` | mapowanie archetype → folder zdjęć |
| `OXLSettings.cs` | Difficulty + PriceMultiplier |

---

## Ukryte wady (od 2026-12-01, decyzja użytkownika)

Odwrotność dobrych niespodzianek: przy dostawie 1–4 losowe części mechaniczne w stanie 40%+ dostają 21–25% (poniżej ok. 20% część nie działa i auto by nie jechało). Gracz ma je znaleźć przy przeglądzie. Liczba losowana przy generowaniu ogłoszenia (`CarListing.HiddenFlaws`, `listings.dat` `hidden_flaws`; stare ogłoszenia bez pola: losowanie przy dostawie). Pomijane: śruby i osłony, świece i filtry, koła.

| Sprzedawca | Ukryte wady |
|---|---|
| Honest L1 | 0–1 (nie wie wszystkiego) |
| Honest L2, L3 | 0 (mają swój "jeden słabszy układ") |
| Dealer L1 / L2 / L3 | 1–2 / 2–3 / 3–4 |
| Wrecker, Scammer | 0 (i tak przyjeżdża zniszczone) |

Kod: `GameBridge.RollHiddenFlaws`, `GameBridge.ApplyHiddenFlaws` (po progach odpalania).

## Debug (oxl.com/settings, od 2026-12-01)

- **Show archetypes:** przy "PRIVATE PERSON" archetyp i poziom (auta i przedmioty).
- **Show car details:** pod opisem auta przybliżony stan układów po dostawie (`CarDebugReport.cs`, te same współczynniki co ścieżki zużycia, środek widełek), usterki, ukryte wady i wycena gry (bez naprawy, po naprawie, koszt naprawy, zysk). Zmiana wzorów zużycia w `GameBridge` = zmiana w `CarDebugReport`.
