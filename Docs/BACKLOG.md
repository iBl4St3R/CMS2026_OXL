# Backlog

> Otwarte zadania, znaleziska i ryzyka. Zrobione przenoś do `Docs/History/backlog-done.md` (z datą). Źródło początkowe: przegląd kodu, opis Nexusa 0.6.0 i kompilacja względem 2027 (2026-11-20).

## Port na CMS 2027

- Etap 1 (2026-11-25): `GameBridge` na API 2027, `MelonGame` 2027, płatności przez bank, tryb samodzielny i przycisk w sklepie usunięte. Czeka na G6–G11; nieudane zamienniki z `Port2027.md` pkt 2 i 6 poprawić po teście.
- Powiadomienia przez `BlastCoreMailAPI` (`BlastCoreOS/Docs/Design/mail.md`): np. potwierdzenie kupna, koniec aukcji. Do ustalenia przy etapie 4.
- `Docs/PlayerInputFix.md` dotyczy Simple Console (`DevConsoleComponent`): przekazać agentowi konsoli. OXL już nie rusza `PlayerInput`.
- Stare `listings.dat` z 2026: niepotrzebne, wydanie 2027 = czysta instalacja i nowa gra (`rebuild.md` 6).
- **Błąd G12 (wyjaśniony 2026-11-25):** brakujące przy wczytaniu silniki to fabryczne silniki DNB Censor cfg 1 (LIQD-X4) i 2 (5000), które stare OXL sprzedawało. Filtr wersji z danych gry + samoucząca blokada po spawnie (`site.md` 9.8), do zrobienia w etapie generatora.
- **README do przepisania** (`readme.md`): opisuje 2026, klawisz HOME, `oxl_open`, płatność z portfela, emoji. Przy wydaniu: tylko przeglądarka BlastCoreOS, bank Redline, zależności (Framework 0.4.0+, Konsola 1.3.2+, BlastCoreOS 0.2.0+), czysta reinstalacja, nowa paczka zdjęć. To samo w opisie Nexusa.
- Plik `Mods/CMS2026_OXL/Resources/buttons/OXLbutton.png` nie jest już używany (przycisk w sklepie usunięty): nie dołączać do paczki wydania.
- BlastCoreOS (do przekazania, nie edytujemy): przy wyjściu z garażu 3× `[CursorManager] Release() called with count already 0` w trakcie `Left the garage: 3 desktop(s) torn down` (log 2026-11-25 13:31:48). OXL nie woła `Request/Release`.

## Znaleziska z kodu

1. **Bardzo duże pliki** (`ListingSystem.cs` 86 KB; `OXLPanel.cs` usunięty 2026-11-28, `SellerNoteBuilder.cs` 2026-12-01): kandydaci na `partial class` bez zmiany API, osobno od portu.
2. ✔ **Teksty sprzedawców** przepisane od nowa 2026-12-01 (`SellerNotes.cs`, `Docs/Design/sellerNotes.md`): bez myślników, `..` i pustych akapitów.
3. **Ścieżka danych przez `Application.dataPath/../Mods/CMS2026_OXL`** (`ListingPersistence.cs:13`): działa, ale zależy od nazwy folderu moda.
4. **Opis Nexusa 0.5.0 mówi o "MEDRES v3" i zdjęciach z artefaktami**: przy nowych autach regenerować paczki fotografem.

## Rejestr ryzyk

1. **Pieniądze i spawn:** błąd w nowym `GameBridge` = gracz płaci za auto, które się nie pojawiło, albo auto bez zużycia. Kontrakt "zwrot przy błędzie dostawy" ma goal przy każdym wydaniu.
2. **Fusion / multiplayer:** `CarInfoData` jest w 2027 strukturą sieciową; spawn i ustawianie stanu mogą wymagać autorytetu sieciowego.
4. **Wersje aut z elementami spoza dema** (2026-11-25): auto spawnuje się, ale zapis z nim się nie wczytuje (silniki DNB G12, felgi G48). Każda nowa część wersji (silnik, felgi, opony) musi być sprawdzona filtrem z danych gry; przy pełnej grze sprawdzić ponownie.
3. **Koniec wsparcia dema** po wydaniu pełnej gry (zapowiedź w opisie moda).
5. **ImageSharp 3.1.12** (2026-11-26): znane luki (TIFF, ICC, filtry; nie WebP) poprawione dopiero w 3.2.0, które wymaga klucza licencyjnego Six Labors przy buildzie Release. VS pokaże ostrzeżenia NU1902/NU1903. Paczka od osób trzecich z celowo spreparowanym profilem ICC mogłaby wywrócić dekodowanie (łapane w try/catch, zdjęcie z gry). Przejście na 3.2+ = darmowy klucz od Six Labors, jeśli go wydają (do sprawdzenia przez użytkownika).

## Prośby do BlastCoreOS (nie edytujemy tamtego repo)

1. ✔ **Zrobione 2026-11-25: `BlastCoreGameDataAPI`** (auta, wersje ze `StockEngineAvailable`, części, silniki; narzędzi i dekoracji nie ma, OXL czyta je z gry sam). Pierwotna prośba: **Publiczne API danych wiki** (2026-11-25, `site.md` 9.1, treść zadania dla agenta BlastCoreOS: `Docs/Research/Market.md` + raport z 2026-11-25). Klasa tylko do odczytu na danych `BlastCoreWikiData` (dziś `internal`), typy proste, wzór kontraktu `BlastCoreBankAPI`. Potrzebne: znacznik gotowości; auta z wersjami (indeks, nazwa wersji, rocznik, napęd, silnik fabryczny, **czy silnik jest w tej wersji gry (`HaveDLC`)**, waga, wartość, kolory); części (ID, nazwa, cena, grupa i nazwa sklepu, marka, karoseria, `Availability`, auta, do których pasuje); warianty silników (ID, rodzina, nazwa, auta, liczba części, czy kupowalny w demie).
2. **`BlastCoreGameCarVersion` bez kół** (2026-11-25, G48; treść prośby 2026-12-01: `Docs/ForOtherRepos/BlastCoreOS_wheelAvailability.md`, użytkownik przenosi do repo BlastCoreOS): `StockEngineAvailable` sprawdza tylko silnik, a zapis psują też felgi i opony spoza wersji gry. OXL sprawdza je sam (`MarketCatalog.VersionsWithMissingWheels`, czyta config z `CarBundleLoader`). Prośba: pole `Available` (silnik + felgi + opony) albo `Rim`/`Tire` z flagą dostępności w publicznym API; wtedy OXL usunie własne sprawdzenie.
3. ✔ **Kalendarz: dostawy z modów** (2026-11-25): BlastCoreOS dodał `BlastCoreCalendarAPI`, OXL rejestruje dostawcę (`OXLSite.CalendarParcels`), test G51. Pierwotnie: Kalendarz BlastCoreOS czyta tylko `DeliveryManager`, a kurier OXL trzyma paczkę do dnia dostawy. Treść zadania: `Docs/ForOtherRepos/BlastCoreOS_calendarProvider.md`. Po zrobieniu: OXL rejestruje dostawcę z `ItemListingSystem.GetPendingParcels`. Do tego czasu paczkę widać w kalendarzu od północy dnia dostawy, a wcześniej komendą `oxl_parcels`.
4. ✔ (BlastCoreOS 2026-11-28: kontrakt w `modules.md` "Dane modułów per zapis gry", zdarzenie `BlastCoreProfileStorage.Ready(slot)`, import starych komputerów nie rusza folderów modułów, goale BlastCoreOS G256–G257) **Katalog zapisu gry jako API** (2026-11-28, `site.md` 17): OXL używa `BlastCoreProfileStorage.IsReady`, `Slot`, `DataRoot` (publiczne, ale nie w `modules.md`) i polega na rekurencyjnym kopiowaniu `Session` -> `Saved`. OXL dalej odpytuje `IsReady` co klatkę (działa też ze starszym BlastCoreOS); przejście na zdarzenie `Ready` przy podbiciu minimalnej wersji BlastCoreOS.
5. ✔ (BlastCoreOS 2026-12-01: `GoBack`, `CanGoBack`, `GetScroll`, `SetScroll` w `BlastCoreWebPageContext`, `modules.md`) **Przeglądarka pamięta scroll przy Back/Forward**. OXL: "< Back" przez `OXLSite.GoBackOr` (G93), działa też ze starszą przeglądarką (pola null).
6. ✔ (BlastCoreOS po 0.2.1: `BlastCoreMailAPI.SendInThread`, `GetThreadId`, `mail.md` 13) **Poczta: odpowiedzi zawsze widoczne pod mailem i wątki rozmowy** (2026-12-01, prośba użytkownika po G99). OXL: `OXLMail.SendChat` przez refleksję z wątkiem `oxl-chat-{id}`, ze starszym BlastCoreOS osobne maile jak wcześniej (G101).

## Nowa strona: do zrobienia (2026-11-25)

- ✔ **Zdjęcia w mailach** (2026-12-01): plik od ID z gry (`item_{id}`, `{carId}_{config}`, np. `car_boltnevada_0.png`), istniejący używany ponownie (`OXLUi.ExportSprite`), folder nie rośnie z każdym zakupem. Stare pliki z ID ogłoszeń zostają dla starych maili. `Docs/Design/sellerChat.md`.

## Przebudowa scammera (2026-11-26)

1. ✔ Wdrożone 2026-11-26 (`Docs/Design/scammer.md`, goale G62–G66). Zostaje: zestawienie przy teście, czy L3 nie jest za trudny albo za łatwy.

## TODO od użytkownika (2026-11-26, na koniec sesji)

1. ✔ **Silniki rzadko.** Użytkownik 2026-12-01: silniki są dobrze zrobione, bez zmian.
2. ✔ **Części nie tylko silnikowe.** Użytkownik 2026-12-01: zakładka Parts ma już wydech, zawieszenie i karoserię; dopisane aukcje hurtowe (pkt 5 z 2026-12-01).
3. **Ekonomia cen aut.** Zrobione 2026-12-01: cena od wyceny gry (`AsIsValue`), mnożniki archetypów i przykłady zysku w `Docs/Design/carPrices.md`, test G94. Zostaje: zmierzyć rzeczywisty koszt naprawy (model go szacuje).
4. ✔ **Odpowiedź sprzedającym przez maila** zrobione 2026-12-01: przyciski Reply "Can you go lower?" i "Are you legit?" (`SellerChat.cs`, `Docs/Design/sellerChat.md`), test G99–G100.
5. **Pole wyszukiwania** na stronie OXL (`OXLUi.TextField`, `OXLSite.SearchBar`) do poprawy: wygląd i obsługa wpisywania (do ustalenia z użytkownikiem, co dokładnie nie gra; zrzut w `Docs/screens/`).

## TODO od użytkownika (2026-12-01)

1. ✔ **Powrót z aukcji do tej samej pozycji scrolla.** Zrobione 2026-12-01 (G93).
2. ✔ **Opony zawsze 100%.** Zrobione 2026-12-01 (G90, G91).
3. ✔ **Wnętrze zawsze 100%.** Zrobione 2026-12-01 (G91, P1).
4. **Rozkład stanu aut i archetypy.** Honest zrobiony 2026-12-01 (`archetypes.md` HONEST: średnio 50–60%, L1 najtańszy, części przy dostawie wokół stanu z ogłoszenia), test G92. Zostaje: czy gracz rozpozna Honest (ocena 3–4 gwiazdki jak Dealer i Wrecker L1, tylko opis) i czy reszta rynku (Dealer, Wrecker) nie jest za słaba.
5. ✔ **Aukcje hurtowe** zrobione 2026-12-01 (`Docs/Design/bulkLots.md`, `ItemListingSystem.MakeLot`), test G102.
