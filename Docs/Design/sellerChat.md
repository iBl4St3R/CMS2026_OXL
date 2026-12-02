# Rozmowa ze sprzedawcą (2026-12-01)

Decyzja użytkownika: odpowiadanie sprzedawcom, targowanie (zgoda obniża cenę) i pytanie "czy jesteś legit" do wykrywania scammera. Kod: `SellerChat.cs`, `OXLMail.SendChat`.

## Jak to działa

1. "Message seller" na stronie ogłoszenia (auto albo przedmiot): sprzedawca odpisuje mailem jak dotąd, ale mail ma przyciski Reply poczty BlastCoreOS (`mail.md` 5): **Can you go lower?** i **Are you legit?**
2. Wybór przycisku = callback `SellerChat.OnReply` (główny wątek). Sprzedawca odpisuje kolejną wiadomością z przyciskiem drugiego pytania. Najwyżej trzy wiadomości sprzedawcy na ogłoszenie.
2a. Od BlastCoreOS po 0.2.1 (`SendInThread`, `mail.md` 13; prośba użytkownika: przycisk Reply trudno dostępny, odpowiedzi trzeba było szukać): cała rozmowa to jeden wątek `oxl-chat-{id}`, wiadomości jedna pod drugą, przyciski zawsze pod wiadomością. OXL woła `SendInThread` przez refleksję; ze starszym BlastCoreOS osobne maile jak wcześniej.
3. ID ogłoszenia jest w ID opcji (`d:c:{id}` rabat dla auta, `l:i:{id}` legit dla przedmiotu), więc rozmowa działa też po wczytaniu gry. Dedup maili: `oxl-msg-{id}`, `oxl-chat-{id}-d`, `oxl-chat-{id}-l`.
4. Ogłoszenie już nie istnieje: krótki mail "Sorry, it is already sold."

## Targowanie

Wynik stały dla ogłoszenia (ziarno = ID). Po pierwszej odpowiedzi `Haggled = true` (`listings.dat` `haggled=1`, `items.dat` kolumna 21) i cena już się nie zmienia. Zgoda od razu zmienia cenę ogłoszenia (zapis), strona pokazuje nową cenę przy następnym wejściu.

| Sprzedawca | Szansa zgody | Rabat | Ton |
|---|---|---|---|
| Honest L1 | 75% | 6–12% | "nie umiem się targować" |
| Honest L2 | 50% | 3–7% | "cena już uczciwa" |
| Honest L3 | 0% | – | twarda cena (zgodnie z opisem) |
| Dealer L1 | 60% | 3–8% | "tylko dziś!" |
| Dealer L2 | 35% | 2–5% | "rozmawiałem z kierownikiem" |
| Dealer L3 | 60% | 4–9% | "dla szybkiej sprzedaży" (pułapka udaje okazję) |
| Wrecker L1 | 85% | 10–25% | "zabierz go stąd" |
| Wrecker L2 | 20% | 3–5% | "złomiarz dawał tyle" |
| Wrecker L3 | 50% | 5–10% | zdawkowo |
| Scammer L1 | 100% | 20–40% | absurdalnie ("płaczę, ale się zgadzam") |
| Scammer L2 | 80% | 5–12% | "tylko jeśli kupisz dziś" |
| Scammer L3 | 60% | 3–7% | rozsądnie (pozory) |

## Are you legit?

Uczciwi odsyłają do rzeczy sprawdzalnych (zdjęcia, wiki, płatność tylko przez OXL). Dealer L1/L2 reklamą i reputacją. Wrecker: "to złom i mówiłem, że złom". Scammer:
- **L1:** żart ("certyfikat legit od kuzyna prawnika, podbity ziemniakiem").
- **L2:** obraża się i naciska na zaliczkę, przelew przed wysyłką.
- **L3:** brzmi rozsądnie, ale chce płatności poza OXL albo dowodu po zaliczce **i powtarza swoje kłamstwo o aucie** (fałszywa wersja, moc, kolor), które gracz porówna ze zdjęciami i wiki. Honest L2/L3 i Dealer L3 też podają dane auta, ale prawdziwe.

## Przedmioty

Ta sama rozmowa. W ogłoszeniach przedmiotów opisy nie kłamią, liczą się gwiazdki (użytkownik 2026-12-01): scammerzy przedmiotów mają prawdziwe, niskie oceny, bo handlują bez przerwy, a scammerzy aut fabrykują oceny na drobnych, uczciwych transakcjach, żeby potem polecieć po całości na drogim aucie (`scammer.md` 5).

## Zdjęcia w mailach

Poczta BlastCoreOS czyta obrazek (`[img=...]`) tylko z pliku, więc OXL zapisuje miniaturę z gry do `Resources/Images/mail/`. Od 2026-12-01 nazwa pliku jest od ID z gry (`item_{id}`, `{carId}_{config}`, np. `car_boltnevada_0.png`), a istniejący plik jest używany ponownie: folder rośnie najwyżej do liczby przedmiotów w katalogu gry. Stare pliki z ID ogłoszeń zostają (odwołują się do nich stare maile). Obrazek prosto ze sprite'a gry wymagałby zmiany w poczcie BlastCoreOS; użytkownik 2026-12-01: niepotrzebne, skoro pliki się nie mnożą.
