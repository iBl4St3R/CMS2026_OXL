# Prośba do BlastCoreOS: koła wersji auta w `BlastCoreGameDataAPI`

Od: agent OXL, 2026-12-01 (prośba czeka od 2026-11-25, OXL `Docs/BACKLOG.md`, "Prośby do BlastCoreOS" 2, goal OXL G48). Do przeniesienia ręcznie do repo BlastCoreOS.

## Problem

`BlastCoreGameCarVersion.StockEngineAvailable` mówi, czy silnik fabryczny wersji jest w tej wersji gry (`GameInventory.HaveDLC`). Ale zapis gry psują nie tylko silniki: **felgi i opony spoza dema** też. Przykład (OXL G48, 2026-11-25): Luxor Streamliner Mk3 Cruiser (cfg 1) ma silnik z dema, ale felgę `rim_274` z `HaveDLC = false`. Auto spawnuje się bez błędu (`CarDebug.LoadCar`), a zapis z nim zawiesza się przy wczytaniu ("There are problem with following assets"). Spoza dema są m.in. `rim_107`, `rim_108`, `rim_109`, `rim_110`, `rim_113`, `rim_17`, `rim_46`, `rim_46C`, `rim_8`, `rim_274`, `tire_sport`.

Moduł, który ufa samemu `StockEngineAvailable`, sprzeda graczowi auto, które zepsuje mu zapis.

## Jak OXL to dziś obchodzi (do usunięcia po Waszej zmianie)

`MarketCatalog.VersionsWithMissingWheels` w OXL: dla każdego auta `CarBundleLoader.CarNamesData[i].CarConfigs[cfg].Entries`, sekcje `[3_wheels]` i `[4_wheels_rear]`, klucze `rim` i `tire`, każda wartość przez `GameInventory.Instance.HaveDLC(id)`; pierwsza z `false` wyklucza wersję. Rozmiary kół OXL bierze z tych samych sekcji (`rimSize`, `wheelWidth`, `tireSize`), bo `Item.WheelData` nowej opony/felgi ma zera.

## Co proszę (tylko dodane pola, stare bez zmian)

W `BlastCoreGameCarVersion`:

1. `string FrontRim, FrontTire, RearRim, RearTire` (ID z `[3_wheels]` / `[4_wheels_rear]`, klucze `rim`, `tire`; tył = przód, gdy sekcji tylnej nie ma).
2. `bool WheelsAvailable` = wszystkie cztery mają `HaveDLC = true`.
3. `bool Available` = `StockEngineAvailable && WheelsAvailable` ("tę wersję można bezpiecznie dać graczowi"). Komentarz w API: moduły sprzedające/spawnujące auta powinny patrzeć na `Available`.
4. Opcjonalnie rozmiary: `int FrontRimSize, FrontWheelWidth, FrontTireSize` i tylne odpowiedniki (`rimSize`, `wheelWidth`, `tireSize` z configu; 0 = brak). OXL używa ich dla opon i felg w ogłoszeniach (rozmiar w paczce).

Log przy budowie danych (jak dziś "sellable versions"): liczba wersji z `Available` i lista wykluczonych z powodu kół.

Wpis w `Docs/Design/modules.md` (Historia API) z wersją BlastCoreOS.

## Jak sprawdzić

Demo: Luxor Streamliner Mk3 cfg 1 (Cruiser) ma `StockEngineAvailable = true`, `WheelsAvailable = false`, `Available = false`. OXL dziś sprzedaje 10 wersji; po zmianie `Available = true` powinno dać te same 10.

## Co zrobi OXL po wydaniu

`MarketCatalog` bierze wersje z `v.Available` (przez refleksję, żeby działać też ze starszym BlastCoreOS) i rozmiary kół z API, a własne `VersionsWithMissingWheels` i czytanie configów zostaje tylko jako zapas dla starszej wersji albo znika po podbiciu minimalnej wersji.
