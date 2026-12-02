# Aukcje hurtowe (2026-12-01)

Decyzja użytkownika: rzadkie ogłoszenia kilku takich samych części w jednej paczce (4 koła, 20 kompletów klocków, 40 tulei), trochę taniej za sztukę i w dobrym stanie ("stoją 4 lata w kartonie, trochę zakurzone, 90%"). To wyjątek i perełka, której gracz szuka. Kod: `ItemListingSystem.MakeLot`, `ItemStoryBuilder.LotStory` / `LotTitle`, `OXLDelivery.Send(count)`.

## Zasady

1. Tylko zakładka Parts, tylko części (bez silników), grupy: Brakes, Suspension, Tires, Rims, Engine parts, Exhaust, Electronics. Bez karoserii, wnętrza i skrzyń (karton drzwi nie ma sensu).
2. Szansa: 7% ogłoszeń części.
3. Ilość: opony i felgi 4 (25% para), części do $40 po 10–40, do $150 po 4–20, do $600 po 2–6, droższe 2–3 (od 10 zaokrąglone do 5).
4. W przedmiotach opisy nie kłamią: stan w opisie i parametrach = stan w paczce. Liczą się gwiazdki.

| Sprzedawca | Udział | Stan | Cena za sztukę (od nowego) | Ton |
|---|---|---|---|---|
| Honest | 60% | 85–97% | 45–62% | "znalazłem karton po tacie, zakurzone" |
| Wrecker | 25% | 60–82% | 30–42% | wyprzedaż warsztatu, pudełka zniszczone |
| Dealer | 15% | 95–100% | 62–75% | nadwyżka magazynowa, NOS |

Scammer hurtowo nie sprzedaje (jego paczka to zawsze jeden najtańszy przedmiot, `scammer.md` 5). Cała partia najwyżej 85% ceny nowych, potem mnożnik trudności.

## Na stronie i w paczce

- Lista: "20x Brake pads | Condition: like new". Strona: pigułki "Quantity: 20 pieces", "Price per piece", "New in shop: $X each"; cena = za całość.
- Jedna paczka gry z N sztukami (opony i felgi tego samego rozmiaru z ID ogłoszenia). Kurier OXL pamięta liczbę sztuk (`items.dat` linia "P" pole 10), ogłoszenie ma `Quantity` (kolumna 22). Stare pliki: 1 sztuka.
- Mail, kalendarz i komunikat kupna: "20x Nazwa".
- Rozmowa ze sprzedawcą (`sellerChat.md`) działa tak samo, rabat liczony od ceny całości.
