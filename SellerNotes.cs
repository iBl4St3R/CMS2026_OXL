// SellerNotes.cs: opisy sprzedawców aut, przebudowa 2026-12-01 (Docs/Design/sellerNotes.md).
// Opis to główna wskazówka, kto sprzedaje: każdy archetyp ma stałe "znaki", poziom zmienia tylko to, jak dobrze są ukryte.
// Budowa: nagłówek (pogrubiony), historia, stan (kolory wg znaczenia), warunki. Teksty dla gracza po angielsku, bez myślników i symboli Unicode.
// Pule: ok. 200 wariantów zdań na archetyp (użytkownik 2026-12-01), żeby ogłoszenia się nie powtarzały.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace CMS2026_OXL
{
    internal static class SellerNotes
    {
        /// <summary>Opis ogłoszenia auta. Kolor z danych gry ("#7A745F") i kłamstwo scammera o kolorze zamienione na nazwę na czas pisania opisu.</summary>
        internal static string Build(CarListing l, Random rng)
        {
            string saved = l.Color;
            if (!string.IsNullOrEmpty(l.FakeColor) || (saved != null && saved.StartsWith("#"))) l.Color = ScammerLies.ShownColor(l).ToLowerInvariant();
            try
            {
                return l.Archetype switch
                {
                    SellerArchetype.Wrecker => Wrecker(l, rng),
                    SellerArchetype.Dealer => Dealer(l, rng),
                    SellerArchetype.Scammer => Scammer(l, rng),
                    _ => Honest(l, rng),
                };
            }
            finally { l.Color = saved; }
        }

        // ── Przebieg w opisie w jednostce gracza (użytkownik 2026-12-01: opis "103,942" a etykieta "167k km") ──
        // Opis powstaje raz przy generowaniu, a jednostkę gracz zmienia w ustawieniach, więc w tekście jest znacznik,
        // a liczbę podstawia strona przy wyświetlaniu (Render). {odo} = przebieg auta, {odo:N} = N mil (np. "serwis 2,500 miles temu").
        private static string Odo() => "{odo}";
        private static string Odo(int miles) => "{odo:" + miles.ToString(CultureInfo.InvariantCulture) + "}";

        internal static string Render(string note, CarListing l)
        {
            if (string.IsNullOrEmpty(note) || note.IndexOf("{odo", StringComparison.Ordinal) < 0) return note ?? "";
            return Regex.Replace(note, @"\{odo(?::(\d+))?\}", m =>
            {
                int miles = m.Groups[1].Success && int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : l.Mileage;
                return OXLSettings.UseMiles ? miles.ToString("N0", CultureInfo.InvariantCulture) + " miles" : (miles * 1609L / 1000L).ToString("N0", CultureInfo.InvariantCulture) + " km";
            });
        }

        // ── Kolory: znaczenie stałe w całym serwisie (sellerNotes.md). Na białej stronie OXLUi.ReadableOnWhite je przyciemnia. ──
        private const string CGood = "#99ff99";   // konkretna dobra rzecz
        private const string CBad = "#ff9944";    // przyznany problem albo objaw
        private const string CHype = "#ffdd88";   // reklama (Dealer, Scammer)
        private const string CRush = "#ff4444";   // presja, pośpiech (Scammer)

        private static string Good(string s) => $"<color={CGood}>{s}</color>";
        private static string Bad(string s) => $"<color={CBad}>{s}</color>";
        private static string Hype(string s) => $"<color={CHype}>{s}</color>";
        private static string Rush(string s) => $"<color={CRush}>{s}</color>";
        private static string Aside(string s) => $"<i>{s}</i>";
        private static string Bold(string s) => $"<b>{s}</b>";

        private static string Pick(Random rng, params string[] pool) => pool[rng.Next(pool.Length)];

        /// <summary>Sekcje rozdzielone pustą linią, puste pomijane (stary builder zostawiał puste akapity i podwójne kropki).</summary>
        private static string Sections(params string[] parts) => string.Join("\n\n", parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()));

        private static string Sentences(IEnumerable<string> parts) => string.Join(" ", parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()));

        // Kolejność usterek w opisie: od najpoważniejszej.
        private static readonly FaultFlags[] FaultOrder = { FaultFlags.HeadGasket, FaultFlags.TimingBelt, FaultFlags.BrakesGone, FaultFlags.SuspensionWorn, FaultFlags.ElectricalFault, FaultFlags.ExhaustRusted, FaultFlags.GlassDamage };

        // ════════════════════════════════════════════════════════════════════
        //  HONEST: konkret, zawsze choć jedna wada albo "nic więcej nie wiem", zero słów reklamowych.
        //  L1 laik (objaw bez przyczyny, "nie wiem, ile to warte" = okazja), L2 praktyk (objaw i przyczyna, serwisy), L3 pasjonat (części, koszty, twarda cena).
        // ════════════════════════════════════════════════════════════════════
        private static string Honest(CarListing l, Random rng)
        {
            int lv = Math.Max(1, Math.Min(3, l.ArchetypeLevel));
            string car = $"{l.Make} {l.Model}", model = l.Model, col = l.Color ?? "", city = l.Location ?? "town";
            int miles = l.Mileage;
            float c = l.ApparentCondition;
            bool good = c >= 0.65f, rough = c < 0.40f;

            string head = lv switch
            {
                1 => good ? Pick(rng, $"Selling my {col} {model}, it has been a lovely car to own.", $"My {l.Year} {car} needs a new home, it has never let me down.", $"Up for sale: my {model}. Clean, comfy and it just works.", $"Selling our family {car}. It has been really good to us.", $"Saying goodbye to my {model}, it deserves a good home.", $"My little {col} {model} is looking for someone new.", $"Selling the {model} we have had for years, still lovely to drive.", $"Our {car} has to go, it has been a gem.")
                   : rough ? Pick(rng, $"Selling my old {car}, it is getting a bit tired.", $"My {model} has had a hard life, selling it as it is.", $"Time to let my {l.Year} {model} go, it needs some love.", $"Old {model} for sale, it has seen better days.", $"Selling my tired {col} {model}, someone handy could sort it.", $"My {car} needs more than I can give it.")
                   : Pick(rng, $"Selling my {col} {model}, it still drives fine.", $"My {l.Year} {car} is looking for a new owner.", $"Up for sale: my trusty {model}.", $"Selling my {car}. Nothing fancy, but it gets me everywhere.", $"My everyday {model}, time to move it on.", $"Selling the {col} {model}, does what it says on the tin.", $"Good old {model} for sale, never been a worry.", $"My {model} is ready for its next owner."),
                2 => good ? Pick(rng, $"{l.Year} {car}, well looked after and ready to drive.", $"Tidy {model}, serviced on time, selling because I changed jobs.", $"{car}, cared for, everything I know is written below.", $"Well kept {l.Year} {model}, regular servicing.", $"{col} {car}, no surprises, ready for its next owner.", $"Clean {model} with a known history.", $"{car} in good order, maintained as it should be.")
                   : rough ? Pick(rng, $"{l.Year} {car}, runs and drives but needs work.", $"Tired {model}, priced for the jobs it needs.", $"{car} that needs a few jobs, details below.", $"Workhorse {model}, rough around the edges.", $"{l.Year} {model}, cheap runner with known faults.")
                   : Pick(rng, $"{l.Year} {car}, solid daily driver with a few known issues.", $"Usable {model}, fairly priced, full story below.", $"{car} in fair condition, nothing hidden.", $"Reliable {l.Year} {model}, the usual wear for the age.", $"{car}, decent runner, read before you ask.", $"Practical {col} {model}, sensible money.", $"{car}, used but looked after."),
                _ => good ? Pick(rng, $"{l.Year} {car}, enthusiast owned, every receipt kept.", $"One of the better {model}s left. Known history, no stories.", $"My {car}. Maintained properly, not just washed.", $"{l.Year} {model}, long term ownership, documented.", $"Sorted {car} from a long time owner.", $"{car}, maintained by the book and then some.", $"{l.Year} {model} with a thick history file.")
                   : rough ? Pick(rng, $"{l.Year} {car}, project with a complete fault list.", $"{model} for a fellow enthusiast. Needs work, all of it listed.", $"{car} restoration base, every fault documented.", $"Known {model} needing the jobs listed below.", $"{car}, solid base, mechanical work needed.")
                   : Pick(rng, $"{l.Year} {car}, mechanically sorted where it matters, rest listed below.", $"Well known {model}, fairly described, fairly priced.", $"{car}, long term owner, the good and the bad listed.", $"{l.Year} {model}, documented, realistic condition.", $"{car} from a club member, described as it is.", $"{model} with history, a few jobs to do."),
            };

            string story = lv switch
            {
                1 => Pick(rng,
                    $"I bought it from a neighbour years ago and used it for work and shopping around {city}. {Aside("I am not a car person at all, so please forgive me if I get the words wrong.")}",
                    $"It was my mum's car and I have been driving it since she stopped. {Aside("We are moving abroad, so it has to go.")}",
                    $"We just had a baby and need something bigger. {Aside("Honestly I will miss it, it never gave me any drama.")}",
                    $"I got a company car, so this one is just sitting on the drive in {city}. {Aside("Shame to let it rot.")}",
                    $"It has been my first car and taught me to drive. {Aside("Now I need something newer for the long commute.")}",
                    $"My grandad gave it to me when he stopped driving. {Aside("I mostly used it to visit him, so it has not done much.")}",
                    $"I am going back to university and cannot keep a car there. {Aside("Parking in the city costs more than the car.")}",
                    $"We have two cars and only need one now that I work from home. {Aside("My partner gets to keep theirs, I lost the coin toss.")}",
                    $"Bought it second hand a few years ago to get to work in {city}. {Aside("It has been fine, I just want something with a bigger boot.")}",
                    $"It was my late aunt's car, she only drove it to church and the shops. {Aside("I do not drive much, so it should go to someone who will.")}",
                    $"My doctor told me to cycle more, so I am actually doing it. {Aside("The car just sits there now, judging me.")}",
                    $"We are moving closer to the city centre and will not need a car. {Aside("The bus stop is right outside, finally.")}"),
                2 => Pick(rng,
                    $"Owned it for {3 + rng.Next(6)} years as my daily, about {Odo()} on the clock now. Selling because I need a bigger car for work.",
                    $"Bought it {2 + rng.Next(5)} years ago with some history, kept up with oil and filters since. Moving out of {city} and need something bigger.",
                    $"Second owner. It has done mostly highway driving, {Odo()} in total. I fix what I can myself and use a local garage for the rest.",
                    $"Used it for commuting for {2 + rng.Next(6)} years. {Odo()} now, serviced every year at the same garage in {city}.",
                    $"I do my own servicing, nothing fancy, just on time. {Odo()} and still pulls fine. Selling because the family grew.",
                    $"Bought it from a work colleague who looked after it. I kept the same routine: oil every year, brakes when needed. {Odo()} total.",
                    $"My daily for the last {2 + rng.Next(5)} years, mostly town driving around {city}. Changing to an electric company car.",
                    $"I keep every invoice in the glovebox, {Odo()} on it now. Selling because I got a van for work.",
                    $"Third owner, {Odo()}. I used it for a {10 + rng.Next(40)} mile commute and kept it serviced.",
                    $"It was my wife's car, I did the maintenance. {Odo()} now, she wants something automatic."),
                _ => Pick(rng,
                    $"Owned for {6 + rng.Next(10)} years and {Odo()}. Everything I did to it is in a folder with receipts. {Aside("Making room for a project, otherwise it would stay.")}",
                    $"This is my third {model}, so I know where they go wrong and what I looked at first. {Aside("Garage space is the only reason it is for sale.")}",
                    $"Club member, bought it from another member who kept the same standard. {Odo()}, all documented.",
                    $"I have worked on these for twenty years and this one has had the jobs done properly, not cheaply. {Odo()} on the clock.",
                    $"Bought it as a tidy car and kept it that way, with genuine parts where it matters. {Aside("Selling to fund the next restoration.")}",
                    $"Long term owner, {6 + rng.Next(12)} years. I keep a notebook with every job and the mileage it was done at. {Odo()} now.",
                    $"It has been my weekend car, serviced before every season. {Aside("Moving house and the new place has no garage.")}",
                    $"Retired mechanic, this was my own car, so it got the jobs I would do on a customer car and more. {Odo()}.",
                    $"I bought it from the original owner's family with the full paper trail. {Aside("Too many cars, not enough weekends.")}",
                    $"I race a different car and this was the tow vehicle and daily. {Odo()}, maintained in my own workshop."),
            };

            var cond = new List<string>();
            // Dobra rzecz: L1 ogólnie, L2 z datą, L3 z częścią i przebiegiem. Tylko gdy auto faktycznie w niezłym stanie.
            if (!rough)
                cond.Add(lv switch
                {
                    1 => Good(Pick(rng, "It always starts in the morning, even in winter.", "The heater and the radio both work.", "It went through the last inspection without fuss.", "Inside it is clean, nobody ever smoked in it.", "The air con still blows cold, which I love in summer.", "It is cheap on fuel, I fill it once every two weeks.", "All the windows go up and down, which is more than my old car did.", "Seats are comfy and there are no rips.")),
                    2 => Good(Pick(rng, $"Oil and filters changed {Odo(1000 + rng.Next(6) * 500)} ago.", "Battery is about a year old.", "Passed inspection last spring with only small advisories.", "Brake fluid and coolant done at the last service.", "Tyres have plenty of tread left, the rears were replaced last year.", "Spark plugs and air filter done at the last service.", "No warning lights on the dash.", "Clutch feels fine, no slipping.")),
                    _ => Good(Pick(rng, $"Water pump and thermostat done at {Odo(Math.Max(1000, miles - 8000 - rng.Next(8) * 1000))}.", "Gearbox oil changed, shifts clean in every gear.", "Compression tested last year, all cylinders even.", "No rust in the sills, I checked with a screwdriver, not a torch.", "Genuine timing belt kit fitted with the tensioner and idlers.", "Rebuilt the front calipers myself, new seals and pistons.", "Underside cleaned and waxed every winter.", "Cooling system flushed, radiator is a new OEM part.")),
                });

            int faults = 0;
            foreach (var f in FaultOrder)
            {
                if (!l.Faults.HasFlag(f)) continue;
                cond.Add(Bad(Symptom(f, lv, rng)));
                faults++;
            }

            if (lv == 1)
            {
                // Znaki L1: ukryta wada jako coś niejasnego, dobre niespodzianki jako "ktoś coś wymieniał".
                if (l.HiddenFlaws > 0) cond.Add(Aside(Pick(rng, "There is one more thing I cannot explain, sometimes it feels different when I drive it, but my friend said it is nothing.", "Once or twice it made a noise I had never heard before, then it went away.", "Something smells a bit funny after a long drive, no idea what.", "Sometimes it hesitates a little when I pull away, then it is fine.", "Every now and then there is a faint rattle I cannot find.", "A light on the dash came on once last month and then went off by itself.")));
                if (rng.NextDouble() < 0.6) cond.Add(Good(Pick(rng, "My uncle replaced some parts last year, I do not remember which ones.", "A friend who is a mechanic did some work on it, he said the important bits are good.", "I think some parts are quite new, there were receipts in the glovebox.", "The garage put some new bits in at the last service, they said it was in good shape.", "My dad fitted a few new parts before he gave it to me.", "Someone at the garage said a few things on it look almost new.")));
                if (faults == 0) cond.Add(Aside(Pick(rng, "Nothing wrong that I know of, but I would not know anyway.", "As far as I can tell it is fine, but I am no expert.", "I have not noticed anything wrong, for what that is worth.", "It seems fine to me, but please bring someone who knows cars.")));
            }
            else if (lv == 2)
                cond.Add(faults == 0 ? Aside(Pick(rng, "Nothing else wrong that I know of. It is a used car, so expect normal wear.", "No known faults, just age related wear.", "Nothing major that I am aware of.", "No faults I know of. Bodywork has the odd mark.")) : Aside(Pick(rng, "That is everything I know about. The price already takes it into account.", "Those are the known issues, priced in.", "Nothing else that I know of, the jobs above are reflected in the price.", "That is the list. I would rather you know before you come.")));
            else
                cond.Add(faults == 0 ? Aside(Pick(rng, "No known faults. At this age something will always need doing, but nothing is due right now.", "Nothing outstanding. I would rather tell you that than find out later.", "Nothing due. Normal age wear on trim and seats.", "Nothing outstanding mechanically. Cosmetics are age appropriate.")) : Aside(Pick(rng, "Those are the only faults. I priced them in with the cost of parts, not guesswork.", "That is the full list. I would fix them myself if I had the time.", "Faults above are the complete list, priced at parts cost.", "Complete list, nothing left out. Parts costs are already off the price.")));

            string terms = lv switch
            {
                1 => Pick(rng, "I honestly do not know what it is worth, so I priced it to sell quickly.", "Not sure about the price, I just want it to go to someone nice.", "I asked a friend what to ask for it and went a bit lower.", "I have no idea about car prices, so I made it cheap to keep it simple.", "If the price seems low, it is because I would rather sell it this week.", "Priced so it goes quickly, I do not have time for haggling.", "My brother says I am asking too little, but I just want it sorted.", "I looked online for a price and could not make sense of it, so this felt fair."),
                2 => Pick(rng, "Price is fair for what it is, small offers considered.", "Priced against similar cars, fair to both of us.", "Happy to answer questions, no silly offers please.", "Reasonable offers considered, the price is already realistic.", "Fair price for a fair car. Questions welcome.", "Not in a rush, but the price is right for what it is.", "Priced to sell, not to sit. Sensible offers only.", "Happy to send more photos if you want to see something."),
                _ => Pick(rng, "Price is firm, I know what these are worth.", "No offers, the price reflects the work and the faults listed.", "Firm price. If you know these cars, you know why.", "Price is firm. Happy to talk about the car, not about discounts.", "No offers. It will sell to someone who knows what they are looking at.", "Firm. The paperwork alone explains the price.", "Price is fixed, I am in no hurry to sell.", "No offers. Inspection welcome, bring your own mechanic."),
            };

            return Sections(Bold(head), story, Sentences(cond), terms);
        }

        /// <summary>Objaw usterki wg wiedzy sprzedawcy: L1 sam objaw, L2 objaw i przyczyna, L3 część i koszt. Ten sam objaw zawsze znaczy ten sam układ.</summary>
        private static string Symptom(FaultFlags f, int lv, Random rng) => (f, lv) switch
        {
            (FaultFlags.HeadGasket, 1) => Pick(rng, "On cold mornings white smoke comes out of the back, and I keep topping up the water.", "It drinks coolant and puffs white smoke when it is cold."),
            (FaultFlags.HeadGasket, 2) => Pick(rng, "It loses coolant and smokes white when cold, most likely the head gasket.", "White smoke on startup and the coolant level drops, I suspect the head gasket."),
            (FaultFlags.HeadGasket, _) => Pick(rng, "Head gasket is weeping: coolant loss and mayo under the cap. The head has to come off.", "Head gasket has failed between a cylinder and a water jacket. Head off, skim and new gasket."),
            (FaultFlags.TimingBelt, 1) => Pick(rng, "The engine ticks when it is cold, louder than it used to.", "There is a ticking from the engine that I do not like."),
            (FaultFlags.TimingBelt, 2) => Pick(rng, "Ticking from the top of the engine and no record of the timing belt, so budget for it.", "Timing belt change is overdue and it ticks at idle, needs doing soon."),
            (FaultFlags.TimingBelt, _) => Pick(rng, "Timing belt is past its interval with no record of a change. Do belt, tensioner and idlers before you drive it far.", "Tensioner is noisy and the belt is cracked. Full timing kit needed."),
            (FaultFlags.BrakesGone, 1) => Pick(rng, "The brakes squeal and the pedal feels soft.", "It squeals when I stop and I have to press harder than before."),
            (FaultFlags.BrakesGone, 2) => Pick(rng, "Brakes squeal and the pedal is soft, pads and probably discs need doing.", "Brakes are worn, it squeals and pulls a little, pads and discs due."),
            (FaultFlags.BrakesGone, _) => Pick(rng, "Pads are down to the metal, discs are lipped and a caliper sticks. Full brake job needed.", "Discs under minimum thickness, a caliper seized, flexi hoses perished. Brakes need a full overhaul."),
            (FaultFlags.SuspensionWorn, 1) => Pick(rng, "It knocks over speed bumps.", "Something clunks at the front over bumps."),
            (FaultFlags.SuspensionWorn, 2) => Pick(rng, "Clunks over speed bumps, shocks or drop links most likely.", "Knocks over bumps and wanders a bit, suspension needs a refresh."),
            (FaultFlags.SuspensionWorn, _) => Pick(rng, "Dampers are tired and the bushes are perished, it wanders on the highway.", "Lower arm bushes split, top mounts knocking, dampers leaking. Suspension rebuild needed."),
            (FaultFlags.ElectricalFault, 1) => Pick(rng, "The lights on the dashboard flicker sometimes.", "Now and then the dash lights do a little disco."),
            (FaultFlags.ElectricalFault, 2) => Pick(rng, "Battery light flickers, I think the alternator or a relay.", "Electrical gremlin, the battery light comes on now and then, probably charging."),
            (FaultFlags.ElectricalFault, _) => Pick(rng, "Charging fault: alternator output is low and the fuse box needs going through.", "Alternator brushes worn and a relay is sticking. Charging circuit needs sorting."),
            (FaultFlags.ExhaustRusted, 1) => Pick(rng, "It got louder lately, it sounds a bit like a tractor.", "It is louder than it used to be, especially from the back."),
            (FaultFlags.ExhaustRusted, 2) => Pick(rng, "Exhaust is blowing, it is rusty under the back.", "Exhaust leaks and the back box is rotten, needs replacing."),
            (FaultFlags.ExhaustRusted, _) => Pick(rng, "Exhaust is rotten from the manifold back and blows at every joint.", "Manifold gasket blowing, centre and rear sections rusted through. Full exhaust needed."),
            (FaultFlags.GlassDamage, 1) => Pick(rng, "There is a crack in the windscreen.", "The windscreen has a crack that is slowly getting longer."),
            (FaultFlags.GlassDamage, 2) => Pick(rng, "Windscreen is chipped and cracked, it needs replacing.", "Crack across the windscreen, new glass needed."),
            (FaultFlags.GlassDamage, _) => Pick(rng, "Windscreen is cracked in the driver's view, it will not pass inspection like that.", "Windscreen cracked from a stone chip, replacement needed before inspection."),
            _ => "",
        };

        // ════════════════════════════════════════════════════════════════════
        //  DEALER: wygląd i reklama (złoty), mechanika ogólnikami i absolutami, historia serwisowa "gdzieś jest", presja.
        //  Znak główny: usterka "przykryta" ładnym słowem (Spin), ten sam układ co w słowniku objawów. L1 często, L2 czasem, L3 rzadko.
        //  Nigdy nie poda konkretnej wady. L3 udaje pasjonata i "okazję poniżej rynku" (taka jest jego cena, carPrices.md).
        // ════════════════════════════════════════════════════════════════════
        private static string Dealer(CarListing l, Random rng)
        {
            int lv = Math.Max(1, Math.Min(3, l.ArchetypeLevel));
            string car = $"{l.Make} {l.Model}", model = l.Model, col = l.Color ?? "";

            string head = lv switch
            {
                1 => Pick(rng, $"Clean {col} {model}, drives lovely, first to see will buy!", $"{l.Year} {car}, cracking little car, must be seen!", $"Lovely {model}, ready to go, bargain!", $"Mint {col} {model}, you will not find better!", $"Beautiful {car}, priced to sell, be quick!", $"Gorgeous {model}, absolute steal at this money!", $"Top spec {car}, fresh in, will not last!", $"Stunner of a {model}, has to be seen!", $"Proper little {car}, cheap motoring!", $"{col} {model}, best in the area, no joke!", $"{car}, real head turner, must go!"),
                2 => Pick(rng, $"Stunning {l.Year} {car}, fully detailed and ready to drive away.", $"Exceptional {col} {model}, prepared to the highest standard.", $"Immaculate {car}, a credit to its previous owner.", $"Outstanding {l.Year} {model}, presented in superb condition.", $"Beautifully presented {col} {car}.", $"Superb {model}, inspected and ready for its next owner.", $"Pristine {l.Year} {car}, a rare find.", $"First class {model}, prepared without compromise.", $"Showroom fresh {car}, viewing recommended.", $"Exemplary {col} {model}, finished to a high standard.", $"Remarkable {l.Year} {car}, ready today."),
                _ => Pick(rng, $"{l.Year} {car}, cherished example, nothing to spend.", $"Rare chance to own a properly kept {model}.", $"Collector grade {car}, priced for a quick sale.", $"{l.Year} {model}, private sale, exceptional throughout.", $"Original {col} {car}, as good as they come.", $"Garaged {model}, unrepeatable at this price.", $"{car}, lifetime of care, ready to enjoy.", $"Unmolested {l.Year} {model}, a proper time capsule.", $"{col} {car}, owned by people who cared.", $"Low use {model}, kept as it should be.", $"{car}, the kind you rarely see for sale."),
            };

            string story = lv switch
            {
                1 => Pick(rng, "Took it in part exchange, too nice to send to the auction.", "Bought it to do up for my brother, then he changed his mind.", "Picked it up last week, just had a valet and it came up mint.", "Came from an old lady, low miles, she only went to the shops.", "Got it from a mate in the trade, it is a proper little cracker.", "Bought it at auction and it turned out even better than I hoped.", "Taken in against a van, too good to scrap.", "Picked it up from a doctor, always serviced, always garaged.", "Came in as a trade in, I would drive it myself.", "Had loads of interest already, so be quick."),
                2 => Pick(rng, "Sourced from a long term owner and prepared in our own workshop.", "Hand picked for our forecourt, we only sell the best ones.", "One of the nicest examples we have had through the door this year.", "Fresh to our stock after a full preparation.", "Supplied by us new and now back for its next chapter.", "Selected from a private collection, prepared in house.", "Acquired from a local enthusiast and prepared to our standard.", "Part of our premium stock, every car fully checked.", "We bought this one because it was too good to pass on.", "Arrived last week and already a favourite with our team."),
                _ => Pick(rng, $"Owned by a retired engineer, garaged all its life. {Aside("I am moving abroad for work, otherwise this would be a keeper.")}", $"Bought it as a weekend car and barely used it. {Aside("New job, no time, it deserves better.")}", $"Second owner, everything done when it was due. {Aside("Selling only because a family car came along.")}", $"Kept it as a second car, it mostly sat under a cover. {Aside("The garage is needed for something else now.")}", $"Bought it from a collector two years ago. {Aside("Selling to fund a house deposit, a shame really.")}", $"Inherited it from my father in law, he was very particular. {Aside("We do not have room for three cars.")}", $"Used it for car shows more than for driving. {Aside("Time to let someone else enjoy it.")}", $"Owned it for years as my pride and joy. {Aside("Health reasons, I cannot drive it any more.")}", $"Bought it to restore but it was already too good to touch. {Aside("Moving on to a real project.")}", $"My partner's car, babied from day one. {Aside("We are starting a family and need a bigger car.")}"),
            };

            var cond = new List<string>
            {
                Hype(lv switch
                {
                    1 => Pick(rng, "Fresh valet, shines like new.", "New mats and a fresh air freshener, smells lovely inside.", "Tyres look good and the paint really pops in the sun.", "Tyre shine, dash polish, the works. Looks the business.", "Inside is spotless, you could eat off the seats.", "Washed, waxed and ready, photos do not do it justice.", "Paint is mint, not a mark on it.", "Seats like new, no wear at all.", "Wheels polished up lovely.", "Looks a million dollars, honestly."),
                    2 => Pick(rng, "Machine polished, interior deep cleaned, engine bay detailed.", "Paint corrected and sealed, it looks better than new.", "Showroom presentation inside and out.", "Ceramic coated paint, the gloss is unreal.", "Interior steam cleaned, every surface treated.", "Engine bay detailed, you could put it in a showroom.", "Leather fed and conditioned, carpets shampooed.", "Alloys refurbished, tyres dressed.", "Paint depth readings excellent all round.", "Every panel polished by hand."),
                    _ => Pick(rng, "Paintwork is original and flawless, the interior looks like the day it left the factory.", "Panel gaps perfect, no swirls, no stone chips.", "Concours level presentation, it turns heads everywhere.", "Underside as clean as the top, it has never seen salt.", "Original paint throughout, measured with a gauge.", "Interior is unmarked, even the pedal rubbers are crisp.", "Never been polished hard, so the paint is still original.", "Chrome and trim are perfect, no fading.", "Factory stickers still on the inner panels.", "Glass is original, all date codes match."),
                }),
                Hype(lv switch
                {
                    1 => Pick(rng, "Engine runs sweet, gearbox is smooth, nothing to worry about.", "Drives like a dream, no problems.", "Mechanically spot on.", "Pulls like a train, goes like stink.", "Starts first time every time, no smoke, no noises.", "Drives perfect, nothing to do, just get in and go.", "Engine is lovely and quiet.", "No knocks, no rattles, nothing.", "Gearbox is like butter.", "Runs better than most new cars."),
                    2 => Pick(rng, "Mechanically A1, drives perfect, no issues whatsoever.", "Fully checked over, everything works as it should.", "Drives beautifully, tight and quiet.", "Full multi point inspection passed with flying colours.", "Engine and gearbox faultless on our road test.", "No issues at all, it drives as new.", "Diagnostic scan clear, no codes stored.", "Brakes, steering and suspension all checked and perfect.", "Engine is smooth through the whole rev range.", "Road tested by our technician, no faults found."),
                    _ => Pick(rng, "Zero fault codes, all systems checked. Nothing needs doing.", "Every system inspected, no advisories, nothing due.", "Mechanically perfect, as you would expect from a car like this.", "Nothing to spend, everything has been done.", "Drives exactly as it should, quiet and tight.", "Engine pulls cleanly, no smoke, no leaks.", "Every service done early, never late.", "Not a single fault, I would drive it anywhere.", "Mechanically as good as the day it was built.", "Every component checked, nothing outstanding."),
                }),
                Aside(lv switch
                {
                    1 => Pick(rng, "Service book is somewhere, I will have a look for it.", "Had a service not long ago I think.", "History is in the car somewhere.", "Previous owner said it was serviced regular.", "Some paperwork comes with it.", "Owner before me looked after it, so I was told.", "Plenty of history, I think."),
                    2 => Pick(rng, "Service history is with the previous owner.", "Recently serviced, paperwork to follow.", "History check clear.", "Comes with a fresh service, stamped.", "Service records available on request.", "Partial history, all recent work done by us.", "Fresh inspection included."),
                    _ => Pick(rng, "All documents in order.", "History file available on viewing.", "Paperwork as you would expect.", "Records available to serious buyers.", "History speaks for itself.", "Comes with everything a car like this should have.", "Documents to be seen in person."),
                }),
            };

            // Usterki przykryte ładnym słowem: najczęściej u L1, rzadko u L3 (ten jest ostrożny). Najwyżej dwie, żeby nie zdradzić się za bardzo.
            double spinChance = lv == 1 ? 0.65 : lv == 2 ? 0.35 : 0.15;
            int spun = 0;
            foreach (var f in FaultOrder)
            {
                if (spun >= 2 || !l.Faults.HasFlag(f) || rng.NextDouble() > spinChance) continue;
                cond.Add(Hype(Spin(f, rng)));
                spun++;
            }
            // Ukryta wada przemycona jako "normalne": L1 często, L2 czasem, L3 nigdy.
            if (l.HiddenFlaws > 0 && rng.NextDouble() < (lv == 1 ? 0.5 : lv == 2 ? 0.2 : 0.0))
                cond.Add(Aside(Pick(rng, "Tiny noise when cold, completely normal for these.", "A small light comes on now and then, it is just a sensor.", "Bit of a vibration at speed, all of them do that.", "Slight smell on startup, it goes away once warm.", "Very occasional knock, nothing to worry about, they all do it.", "Idle is a touch lumpy when cold, normal for this engine.", "Small whine at speed, every one of these has it.", "Gear change can be a bit notchy, it frees up when warm.")));

            // Hasła typu WARRANTY, IMPORTED, PERFECT (użytkownik 2026-12-01): L1 w warunkach często, L2 rzadko, L3 wcale.
            string terms = lv switch
            {
                1 => Pick(rng, "No time wasters, cash on collection, first to see will buy.", "Quick sale wanted, cash talks.", "Do not miss out, these go fast!", "PERFECT inside and out, WARRANTY included, swaps considered.", "IMPORTED, first owner in the country, finance can be arranged!", "Cash or swap, part exchange welcome, be quick!", "WARRANTY, MOT, FULL TANK, drive it away today!", "No tyre kickers, cash buyer gets a deal.", "PERFECT car, IMPORTED from abroad, first to see buys."),
                2 => Pick(rng, "Viewing by appointment, finance available, no silly offers.", "Part exchange welcome, warranty available on request.", "Strictly no low offers, the car speaks for itself.", "Finance options available, ask for details.", "Delivery can be arranged, viewing strongly recommended.", "Price includes a fresh service and a full valet.", "Extended warranty available for peace of mind.", "Trade enquiries welcome, competitive part exchange.", "Reserve it today with a small holding deposit."),
                _ => Pick(rng, "Priced below market for a quick sale. Serious buyers only.", "Open to sensible offers for a fast deal.", "At this price it will not be here long.", "Realistic offers considered, I would like it gone this week.", "Priced to sell, not to sit. Serious enquiries only.", "I would rather sell it quickly than wait for top money.", "Below what these fetch, but I need the space.", "Fair price for a quick sale, enthusiasts welcome.", "First serious buyer will be happy with it."),
            };

            return Sections(Bold(head), story, Sentences(cond), terms);
        }

        /// <summary>Usterka opisana jak zaleta (Dealer). Ten sam układ co objaw w słowniku: gracz uczy się, że "piękny dźwięk wydechu" znaczy wydech.</summary>
        private static string Spin(FaultFlags f, Random rng) => f switch
        {
            FaultFlags.TimingBelt => Pick(rng, "Engine has that lovely mechanical tick these are known for.", "Bit of top end tick, character, they all do it.", "Engine has a sewing machine sound, very characterful."),
            FaultFlags.HeadGasket => Pick(rng, "Bit of steam from the exhaust on cold mornings, just condensation.", "Uses a drop of coolant like every engine this age.", "Bit of white vapour on startup in winter, totally normal."),
            FaultFlags.SuspensionWorn => Pick(rng, "Firm, sporty ride, you really feel the road.", "Handles like a go kart, nice and firm.", "Bit of a knock over bumps, that is just the sporty setup."),
            FaultFlags.BrakesGone => Pick(rng, "Brakes have a bit of character, they bed in after a few miles.", "Brakes are progressive, you get used to them.", "Brakes make a little noise, that is just performance pads."),
            FaultFlags.ExhaustRusted => Pick(rng, "Lovely deep exhaust note, sounds like a much bigger car.", "Nice throaty sound, proper old school.", "Exhaust has a sporty rumble, people turn around."),
            FaultFlags.ElectricalFault => Pick(rng, "Dash lights can be a little moody, easy fix.", "Small electrical quirk, nothing serious.", "Battery light flickers now and then, it is just the bulb."),
            FaultFlags.GlassDamage => Pick(rng, "Tiny mark on the screen, purely cosmetic.", "Small chip on the windscreen, you will not even notice it.", "Little line on the glass, does not affect anything."),
            _ => "",
        };

        // ════════════════════════════════════════════════════════════════════
        //  WRECKER: krótko, niepewność ("nie wiem", "stało od lat", "jak stawiałem, to jeździło"), "przyjedź z lawetą", bez zwrotów.
        //  L1 właściciel z garażu dziadka (dobre niespodzianki: "dziadek dbał o silnik"), L2 wie, co ma, L3 handlarz: zdawkowo, "dobre części poszły".
        //  Auto przy dostawie zawsze nie odpala (GameBridge.ApplyWreckerWear), więc każdy poziom to mówi.
        // ════════════════════════════════════════════════════════════════════
        private static string Wrecker(CarListing l, Random rng)
        {
            int lv = Math.Max(1, Math.Min(3, l.ArchetypeLevel));
            string car = $"{l.Make} {l.Model}", model = l.Model, col = l.Color ?? "";
            int parked = Math.Min(DateTime.Now.Year - 1, Math.Max(l.Year + 3, 2008 + rng.Next(12)));

            string head = lv switch
            {
                1 => Pick(rng, $"Grandad's old {model}, been sitting in the barn for years.", $"{l.Year} {car}, not running, needs to go.", $"Old {col} {model}, garage find.", $"Dad's old {model}, has not moved in years.", $"{car} found in the shed, free to a good home almost.", $"Old {model} sitting in the yard, someone please save it.", $"{col} {car} that has been parked forever.", $"My uncle's old {model}, needs collecting.", $"{l.Year} {model} from the back of the garage.", $"Forgotten {car}, looking for a rescuer."),
                2 => Pick(rng, $"{l.Year} {car}, non runner, parts or project.", $"{model} for restoration, does not run.", $"Non running {car}, good donor car.", $"{car}, needs everything, priced to match.", $"Project {model}, off the road for years.", $"{l.Year} {model}, spares or full restoration.", $"{car}, failed inspection, never fixed.", $"Donor {model}, plenty of usable parts.", $"{car} shell and running gear, non runner.", $"Tired {l.Year} {model}, restoration needed."),
                _ => Pick(rng, $"{car} {l.Year}. Non runner. Sold as seen.", $"{model}. Spares or repair.", $"{car}. Trade sale, no runner.", $"{model} {l.Year}. As is.", $"{car}. Shell plus bits.", $"{model}. Export or scrap.", $"{car}. Stripped, priced accordingly.", $"{model} {l.Year}. Yard clearance.", $"{car}. Breaking or whole.", $"{model}. Collection only."),
            };

            string story = lv switch
            {
                1 => Pick(rng, $"It belonged to my grandad, he parked it in {parked} and never drove it again. {Aside("We are clearing his house now.")}", $"Was my project car, then life got in the way. Sitting since {parked}.", $"Found it under a sheet when we bought the house. {Aside("The old owner said it ran when he parked it.")}", $"My dad bought it new and loved it, then he got ill and it stayed in the garage since {parked}.", $"Neighbour left it on our land when he moved in {parked}. {Aside("He said I can keep whatever I get for it.")}", $"I meant to fix it every summer since {parked}. {Aside("My wife says this summer is not happening either.")}", $"It was my first car, I parked it in {parked} when I got a newer one. {Aside("Could not bring myself to scrap it.")}", $"Uncle used it for fishing trips until {parked}. {Aside("He moved to a care home last month.")}", $"Came with the farm we bought, it has been in the barn since about {parked}.", $"My late husband's car, he was going to restore it. {Aside("I would like it to go to someone who will.")}", $"Stopped using it in {parked} when the clutch felt odd. {Aside("Never got round to looking at it.")}"),
                2 => Pick(rng, $"Took it off the road in {parked} when the repairs cost more than the car.", $"Bought it to fix, ran out of time. Stored outside since {parked}.", "Kept it for spares, never needed them.", $"Failed inspection in {parked} and I never got round to the work.", $"Second car that slowly became a garden ornament after {parked}.", "Bought it as a donor for my other one, then sold the other one.", $"Started a restoration in {parked}, stopped when I saw the floor.", $"It was my work car until {parked}, then the company gave me a new one.", $"Insurance would not cover the repairs in {parked}, so it went on blocks.", "Bought it at a farm sale, it needs more than I thought.", $"Parked it in {parked} after a long winter, it never moved again."),
                _ => Pick(rng, "Bought in a job lot.", "Came in with a batch of trade ins.", "Clearing the yard.", "Auction buy, more than I need.", "Insurance write off, bought cheap.", "Part of a deceased estate clearance.", "Trade in, not worth retailing.", "Bought for parts, kept the good bits.", "Came from a garage closing down.", "Left on site by a customer, paperwork done.", "One of several from a fleet disposal."),
            };

            var cond = new List<string> { Bad(Pick(rng, "It does not start.", "Non runner, battery long dead.", "Will not start, have not tried in years.", "Engine does not turn over.", "Dead. Not running.", "Not running, never tried to start it.", "Does not start, the key barely turns.", "Battery is flat and the engine is stuck, I think.", "No life in it at all.", "It will need a tow, it does not run.")) };
            if (lv == 1)
            {
                cond.Add(Aside(Pick(rng, "It was running when it was parked, that is all I know.", "No idea what is wrong with it, I am not into cars.", "Never looked under the bonnet.", "I do not know anything about cars, sorry.", "My brother tried to start it once, it made a click.", "I could not tell you what is under there.", "Nobody has touched it since it was parked.", "I am told it just needs a battery, but who knows.", "I think something was being fixed when it stopped.", "No clue about the mechanics, I just want it gone.")));
                cond.Add(Bad(Pick(rng, "Tyres are flat and there is rust, how much I could not say.", "Mice may have been living in it.", "Dusty and the paint is tired.", "Leaves and moss everywhere, it has been outside.", "There is a bird nest in the engine bay, the birds have moved out.", "The roof lining is falling down.", "It smells like an old shed inside.", "There is a dent on one side from the garage door.", "Spiders have claimed the interior.", "Windows are green with moss.")));
                // Znak L1: dobre niespodzianki (GameBridge: 3–5 dużych podzespołów na 55–80%).
                cond.Add(Good(Pick(rng, "Grandad was a mechanic, he always kept the engine in good shape.", "The engine was rebuilt not long before it was parked.", "A new gearbox went in just before it stopped being used.", "Dad always said the engine was the best part of this car.", "It had a lot of new parts fitted the year before it was parked, the receipts are in a shoebox.", "Uncle replaced the suspension the summer before it was parked.", "There is a receipt for a new clutch and gearbox oil in the glovebox.", "My husband spent a fortune on the engine just before he stopped.", "A garage did big work on it not long before it was parked, I have the bill.", "It was always kept dry, the barn has a good roof.")));
            }
            else if (lv == 2)
            {
                cond.Add(Aside(Pick(rng, "I know what it is: a donor car with a usable shell.", "Nothing hidden, nothing special either.", "It needs everything, priced like it.", "I am not going to pretend it is a gem.", "It is what it looks like, a tired car.", "Every system needs work, I will not lie.", "A good base if you have time and a welder.", "I already know the list of jobs, it is long.", "Worth it for parts at least.", "Honest donor, nothing more.")));
                cond.Add(Bad(Pick(rng, "Body has rust in the usual places.", "Interior is damp and smells.", "Tyres will not hold air.", "Floor has a few holes.", "Seats are torn and the headliner is falling.", "Sills need welding.", "Boot floor has rot.", "Glass is scratched and one window does not close.", "Wiring was cut in a few places.", "Lights are cracked and full of water.")));
            }
            else
            {
                cond.Add(Aside(Pick(rng, "Some parts may have been removed.", "Useful bits already sold separately.", "Engine condition unknown, not tested.", "Not checked, not cleaned.", "Missing bits possible.", "Battery and radio removed.", "Spare wheel gone.", "Some trim missing.", "Not inspected. What you see is what you get.", "Interior partly stripped.", "Keys present. Nothing else guaranteed.", "Ran when it arrived, apparently.")));
                cond.Add(Bad(Pick(rng, "Fluids drained for storage.", "Stood outside for months.", "Body damage on one corner.", "Engine bay is dirty, oil everywhere.", "Brakes seized from standing.", "Dash lit up like a tree when last checked.", "Exhaust hanging.", "Tyres perished.")));
            }

            if (lv < 3)
            {
                int said = 0;
                foreach (var f in FaultOrder)
                {
                    if (said >= 2 || !l.Faults.HasFlag(f)) continue;
                    cond.Add(Bad(WreckerGuess(f, rng)));
                    said++;
                }
            }

            string terms = lv switch
            {
                1 => Pick(rng, "Bring a trailer, it will not drive. Make me an offer, I just want the space back.", "Cheap to clear, collection only.", "Needs to go this month, bring a trailer.", "First to collect takes it, I just want the space.", "Bring friends to push, it rolls at least.", "Please take it away, the price is just so it goes to someone serious.", "Cash on collection, you will need a trailer.", "It has to be gone before we sell the house.", "Bring a trailer and some strong arms.", "No rush, but I would love the garage back.", "Collection only, it has not moved in years.", "Any reasonable offer, I am not a dealer."),
                2 => Pick(rng, "Price is scrap value plus a bit, I know what it is worth. No offers.", "Collection on a trailer, no returns.", "Sold as seen, viewing welcome.", "Price is fair for a donor. Trailer needed.", "No offers, scrap man already offered close to this.", "Trailer required, I can help load it.", "Viewing welcome, bring a torch.", "Sold as is, no comebacks.", "Fair price for the parts alone.", "Cash only, collection within a week.", "Will not split, the whole car goes.", "Price is set, it is worth it for the engine alone."),
                _ => Pick(rng, "Collection only, trailer needed. No questions, no returns.", "Trade price. As is, where is.", "No warranty, no returns, no time wasters.", "Cash on collection. Forklift available.", "Sold as seen. Removal within three days.", "Trade sale, no paperwork beyond the logbook.", "Price is firm, plenty more in the yard.", "Removal at buyer's cost.", "No viewings, photos are accurate.", "Payment before loading.", "As is. Do not ask what is missing.", "Collection weekdays only."),
            };

            return Sections(Bold(head), story, Sentences(cond), terms);
        }

        /// <summary>Wrecker zgaduje usterki ("pewnie"): ten sam układ co w słowniku objawów, ale bez pewności.</summary>
        private static string WreckerGuess(FaultFlags f, Random rng) => f switch
        {
            FaultFlags.HeadGasket => Pick(rng, "There was white smoke before it was parked, probably the head gasket.", "It used to drink water and smoke white, so maybe the head.", "Coolant kept disappearing back then, probably the gasket."),
            FaultFlags.TimingBelt => Pick(rng, "Timing belt is probably original, I would not try to start it.", "It ticked like mad the last time it ran, probably the timing belt.", "No idea when the timing belt was done, if ever."),
            FaultFlags.BrakesGone => Pick(rng, "Brakes are probably seized after all this time.", "Brakes squealed badly before it was parked.", "The brake pedal goes to the floor."),
            FaultFlags.SuspensionWorn => Pick(rng, "Suspension knocked even back then.", "It clunked over every bump the last time it moved.", "One corner sits lower than the others."),
            FaultFlags.ExhaustRusted => Pick(rng, "Exhaust is probably rotten.", "The exhaust was blowing before it was parked.", "Exhaust is hanging by a wire."),
            FaultFlags.ElectricalFault => Pick(rng, "Wiring might have been chewed.", "Dash lights used to flicker before it stopped.", "Something electrical was always wrong with it."),
            FaultFlags.GlassDamage => Pick(rng, "Windscreen is cracked.", "There is a crack in the windscreen.", "Windscreen has a big chip and a crack."),
            _ => "",
        };

        // ════════════════════════════════════════════════════════════════════
        //  SCAMMER (scammer.md, użytkownik 2026-12-01):
        //  L1 = żart. Oczywisty scam, który ma gracza rozśmieszyć: naiwne "tajemne technologie", absurd, parodie (teksty z dawnego SellerNoteBuilder, wybrane, i nowe).
        //  L2 = czasem dalej głupi i zarozumiały, pośpiech i płatność poza OXL; niezgodności: przebieg w opisie (fałszywy) inny niż w parametrach, moc 5x (ScammerLies).
        //  L3 = poważny i realny opis; nie zgadzają się parametry (moc, kolor, wersja, silnik) w ScammerLies.SpecsSentence i pigułkach na stronie.
        //  Usterek nie zna i nie opisuje (auto i tak przyjedzie wrakiem).
        // ════════════════════════════════════════════════════════════════════
        private static string Scammer(CarListing l, Random rng)
        {
            int lv = Math.Max(1, Math.Min(3, l.ArchetypeLevel));
            string car = $"{l.Make} {l.Model}", model = l.Model, col = l.Color ?? "", city = l.Location ?? "your city";

            if (lv == 1)
            {
                var jokes = new List<string>
                {
                    Hype(Pick(rng,
                        "Previous owner was NASA scientist. Drove only on weekends. Both weekends. In space. No gravity wear.",
                        $"Car is invisible to radar. Tested by my uncle who is general. {Odo()} but feels like zero.",
                        "Warranty provided by Ghost of Mechanic. If engine breaks, he will haunt you for free. Very premium service.",
                        "Engine is so clean you can eat soup from it. Please do not eat engine. It is for driving, not for soup.",
                        $"Mileage {Odo()} is just a number. Like age. It means nothing.",
                        $"Car has AI computer inside. It only speaks Ancient Greek. Very sophisticated {l.Make}.",
                        "Car was parked in zone of strong cosmic energy. It brings very much luck to driver. Tested on neighbours.",
                        "Engine runs on pure hope and occasional vegetable oil. Very eco friendly.",
                        "Found gold bar hidden in seat foam. I cannot remove it because I have soft hands. You keep it!",
                        "Radio is stuck on Heavy Metal at max volume. It is haunted by spirit of rock. No extra charge for concert.",
                        "Interior is made from recycled space suit material. Smells like moon dust and success.",
                        "Car has underwater mode but I never tested it because I cannot swim. Good for fish lovers.",
                        "Steering wheel is made of hardened chocolate. Do not drive on sunny days. Or if you are hungry.",
                        $"This {l.Make} was blessed by top level Shaman. It can drive through red lights without tickets. 99% success rate.",
                        "Engine has quantum crystal inside. I do not know what it does but it glows at night. Very premium.",
                        "Car is waterproof, fireproof and mother in law proof. Tested all three.",
                        "Seats have built in massage. It is me. I sit in back and massage you. Free for first week.",
                        "Car was used by secret agent. Some buttons still do things. Please do not press the red one.",
                        "Air conditioning blows real mountain air from Switzerland. I fill it myself every month.",
                        "Car is 100% vegan. No leather, no animals, only one small mouse living in the boot. He is friendly.",
                        $"Engine is from airplane. It is a bit loud, but you arrive in {city} before you leave home.",
                        "Glovebox is bigger inside than outside. Do not ask how. Very scientific.",
                        "Tyres are filled with premium helium. Car is lighter and sometimes floats on bumps.",
                        "Car comes with personal horoscope. Today it says you buy car. Universe agrees.")),
                };
                // Druga porcja absurdu (70%), jak w dawnych opisach.
                if (rng.NextDouble() < 0.7)
                    jokes.Add(Aside(Pick(rng,
                        "Car currently located in High Security Zone. Send $200 Oxygen Fee before viewing.",
                        $"I ship car via Secret Submarine. Very fast delivery to {city}. Just need fuel money first.",
                        "Accepting only PaiPal. Not PayPal. PaiPal. It is more safe because name is shorter.",
                        $"No test drive because tires are allergic to ground in {city}. Trust me, it moves very good.",
                        "Car was used in Famous Movie but all scenes were deleted. Still counts as celebrity car!",
                        "There is something heavy and valuable in trunk. I did not check. Surprise for you.",
                        "I include Invisibility Cloak for parking. It looks like a gray tarp, but it is high technology.",
                        "Car can predict weather. If it gets wet, it means rain is coming. 100% accuracy rate.",
                        $"Warning: Car is jealous. If you look at other {l.Make}s, it might refuse to start. Very loyal machine.",
                        "The horn plays La Cucaracha but only when you drive past a bank. Very festive!",
                        "Included in price: Ghost Detector, built into the cigarette lighter. Currently beeping. Probably just a glitch.",
                        "Comes with free sunglasses and a secret turbo button. Do not press turbo button.",
                        "Car has one previous owner. He was a horse. Very careful driver.",
                        "Car is registered as boat in three countries. Very flexible for taxes.",
                        "Spare tyre is a pizza. It is still good. Probably.",
                        "Satnav only knows the way to my house. Very useful if you want to visit me.",
                        "Car GPS speaks in my mother's voice. She is disappointed in your driving.",
                        "Small dent on door is autograph from famous wrestler. Very valuable dent.",
                        "Fuel gauge always shows full. Very optimistic car.",
                        "Car came with a parrot. Parrot is not included. Parrot is family.")));

                return Sections(
                    Bold(Rush(Pick(rng, $"{model.ToUpperInvariant()} LIKE NEW!!! MUST GO TODAY!!!", $"BEST {l.Make.ToUpperInvariant()} ON OXL!!! CHEAP!!!", $"{car.ToUpperInvariant()} PERFECT CONDITION 100%!!!", $"!!! {model.ToUpperInvariant()} !!! NO SCAM !!!", $"{model.ToUpperInvariant()} 1000% GOOD CAR!!! BUY NOW!!!", $"WOW {car.ToUpperInvariant()} VERY CHEAP VERY FAST!!!", $"LEGIT {model.ToUpperInvariant()} NOT STOLEN!!!", $"{car.ToUpperInvariant()} FOR YOU MY FRIEND!!!"))),
                    Pick(rng,
                        $"GREETINGS. I am Official Prince of small oil nation. Must sell personal {l.Make} to fund royal wedding.",
                        $"ATENTION: this {model} belong to Elon Musk personal. He sign windscreen with invisible ink. Very rare!",
                        "Genuine sale! I am simple oil rig worker currently at sea. My cousin will give you car after you pay me. 100% safe.",
                        "I do not want to sell. This car is my best friend. But best friend needs new home with more money.",
                        $"Car was found in secret bunker. Previous owner was time traveler. Year {l.Year} is actually from future.",
                        "SYSTEM ERROR! This price is glitch. I do not know how long it will be active. Buy very fast!",
                        $"CONGRATULATIONS! Your IP address was randomly chosen to have the supreme honor of buying my {l.Make}.",
                        $"Greetings! My grandfather was famous pirate. He left me this {l.Year} {l.Make}. Treasure map not included in price.",
                        "Hello kind sir. I must sell this auto today to buy food for my 400 stray cats. They are very hungry.",
                        $"BEEP BOOP. I mean, hello fellow human. I am real flesh person selling this very normal {l.Make}.",
                        "Hi, I am famous Hollywood actor John Drad Pitt. I am selling my disguise car. Do not tell paparazzi.",
                        $"A blind fortune teller told me I must sell this {model} to you today, or my hair will fall out. Please save my hair.",
                        "Hello. I am selling this car because it is too fast for my eyes. Everything is blurry when I drive.",
                        "Dear Beneficiary, I have been instructed by the World Car Bank to release this vehicle to you immediately.",
                        "Hello friend. I win this car in poker game. Other man was very sad. Now you can be happy.",
                        "I am selling because my goldfish does not like the colour. Goldfish is the boss in my house.",
                        $"This {model} was gift from alien visitors. They said keep it safe. I decided to keep money safe instead.",
                        "I am astronaut and leaving for Mars on Tuesday. Car cannot come, no parking on Mars.",
                        "My dog learned to drive and now he wants a sports car. This one is too slow for him.",
                        "Selling because I am now a professional influencer and only walk. Walking is very trending.",
                        "I bought this car in a dream and woke up with the keys. Very spiritual car.",
                        "My grandmother said sell car or she will not make dumplings anymore. I cannot live without dumplings."),
                    Sentences(jokes),
                    Rush(Pick(rng,
                        "I leave country in 5 minutes. Buy now or I give car to hungry dog. Dog cannot drive but he is very hungry.",
                        "God bless your wallet. This is 100% no scam. I am too honest for my own good.",
                        "Price is firm like frozen cabbage. No lowballers. I know what I have. (A car.)",
                        "Send message via carrier pigeon or deposit money. Deposit is faster.",
                        "Hurry! Many people from FBI and CIA want to buy this car. I prefer you because you have nice face.",
                        "If you find fault, it is bonus feature. I do not charge extra for features. You are welcome.",
                        "ATTENTION: Auction is for JPG photos of car. Sent via email. Very high resolution. Read description carefully.",
                        "I only accept payment in rare trading cards or digital photos of your neighbor's cat.",
                        "Trust is my middle name. My first name is Not A Scammer. My last name is Smith. Please send money now.",
                        "If car does not start, try singing to it. It only likes 90s pop music. No refunds for bad singing.",
                        "This is 100% genuine fake car. Wait, I mean genuine real car. Language is hard, but selling is easy!",
                        "Pay with 3 gift cards and 1 hug. Hug can be sent by email.",
                        "Offer valid until I change my mind, which is very soon. Maybe now. Hurry!!!",
                        "Send money and your best selfie. I need it for paperwork. Very official.",
                        "No viewing, no questions, no refunds, no problem!!! Only happy customers!!!",
                        "I accept payment in cash, crypto, or chickens. Minimum 40 chickens.",
                        "Price is negotiable, but only upwards. Thank you for understanding.",
                        "Call me never, write me now, pay me yesterday!!!")));
            }

            if (lv == 2)
            {
                // Niezgodność do wyłapania: "prawdziwy" przebieg w opisie dużo niższy niż w parametrach ogłoszenia.
                int fakeMiles = Math.Max(1500, (l.Mileage / (5 + rng.Next(6)) / 500) * 500);
                bool silly = rng.NextDouble() < 0.4;
                var cond = new List<string>
                {
                    Hype(Pick(rng,
                        $"The odometer shows {Odo()}, but that is a glitch. Real mileage is only {Odo(fakeMiles)}.",
                        $"Genuine {Odo(fakeMiles)} from new, the clock was replaced, that is why it shows more.",
                        $"Only {Odo(fakeMiles)}, mostly highway, garage kept.",
                        $"Very low mileage, {Odo(fakeMiles)}, I have the papers somewhere.",
                        $"Real mileage {Odo(fakeMiles)}, the listing number is a typo by OXL.",
                        $"Barely used, {Odo(fakeMiles)} total, my aunt only drove to church.")),
                    silly ? Aside(Pick(rng,
                        $"This {l.Make} has never touched rain. It was kept in a vacuum sealed chamber for the last 10 years.",
                        "Condition is 100% factory perfect. If your screen shows different numbers, you need a new monitor.",
                        "This is the Lightweight edition. Weighs 500 kg less than standard. Very fast, very exclusive.",
                        "Includes a Lifetime Warranty. (Lifetime means until I hang up the phone.)",
                        "The car is completely invisible to speed cameras. I paid extra for this stealth coating. You are welcome.",
                        "If you find a scratch, it is a designer feature by a famous Italian artist. Do not clean it.",
                        "Engine was tuned by a Formula 1 mechanic who lives next door. He does not like to be named.",
                        "Car has racing pedigree. My cousin once raced a bus with it and almost won.",
                        "Paint is special edition, changes colour depending on your mood.",
                        "Radio was signed by a famous DJ. Signature is inside, you cannot see it, but it is there."))
                        : Hype(Pick(rng, "Very reliable, never any problems.", "Drives great, very fast for this kind of car.", "Everything works, nothing to fix.", "Very economical, smooth engine, new tyres.", "No rust, no accidents, perfect papers.", "Interior like new, no smoking, no pets.", "New battery, new brakes, new everything.", "Engine is silent, gearbox perfect.")),
                    Rush(Pick(rng, "Many people are asking, you can reserve it with a small deposit today.", "Other buyers are waiting, I can hold it only with a deposit.", $"I have a guy coming from {city} with cash. Decide now or lose out.", "Two people already want it, the first deposit wins.", "I can keep it for you until tomorrow if you send a deposit.", "Price goes up next week, buy now.", "Reply fast, I will sell to the first who pays.")),
                };

                return Sections(
                    Bold(Pick(rng, $"{l.Year} {car}, very good condition, urgent sale.", $"Beautiful {col} {model}, must sell this week.", $"{car} in great shape, quick sale.", $"Best {model} on the market right now.", $"{l.Year} {model}, top condition, cheap.", $"{col} {car}, like new, leaving the country.", $"Excellent {model}, low miles, fast sale.", $"{car}, perfect car, priced to go.")),
                    silly ? Pick(rng,
                        $"I have been a professional dealer for 20 years. My reputation speaks for itself. Do not check the listing stats.",
                        "I am the CEO of Car King International. My time costs more than this car. You should feel lucky I responded.",
                        $"This {l.Year} {l.Make} was custom built for a famous Sultan. You are lucky I even let you look at it.",
                        $"I am only selling this {model} because I bought a spaceship. I need the garage space urgently.",
                        "I am a certified master car expert, certificate printed at home but still very official.",
                        "My car collection is too big, my yacht does not have more parking. This one must go.",
                        "I am a famous car reviewer on the internet. You probably saw me. This was my test car.",
                        "This car won a beauty contest in my village. Second place went to a tractor.")
                        : Pick(rng, "I am working abroad now and my cousin keeps the car for me.", "Moving to another country next week, so the car has to go fast.", "I got the car as payment for a debt, I do not need it.", "The car is at my brother's place, I am away for work.", "I inherited it and I live too far away to use it.", "Divorce, everything must be sold quickly.", "I am on a long contract at sea, my friend will hand over the car.", "Company is moving me abroad, no time for a proper sale."),
                    Sentences(cond),
                    Rush(Pick(rng, "Delivery by courier only, payment by bank transfer before shipping.", "I cannot meet in person, I send the car after payment.", "Payment outside OXL is faster, write to me and I give you details.", "If you ask for a discount, I will block you. The price is the price.", "Stop thinking. Click buy. Thinking is for people who cannot afford this car.", "Payment first, then my cousin brings the car.", "Write to me on my private email, OXL messages do not work for me.", "No viewings because I am abroad, but photos are real.", "Send the money today and the car will be with you this weekend.")));
            }

            return Sections(
                Bold(Pick(rng, $"{l.Year} {car}, careful owner, full history.", $"Well kept {col} {model}, ready to drive.", $"Genuine {car}, one of the nicest you will find.", $"{l.Year} {model}, low mileage, garaged.", $"Clean {col} {car}, no issues.", $"{car} in lovely condition, quick sale.", $"Excellent {model}, sensible owner, everything works.", $"{l.Year} {car}, looked after, nothing to do.", $"Tidy {col} {model}, priced to sell.", $"{car}, very good condition throughout.")),
                Pick(rng,
                    $"Selling my late father's car, he looked after it like a child. {Aside("It is hard for me to see it every day.")}",
                    $"Bought it new and kept it in a heated garage. {Aside("I am emigrating, so everything has to be sold.")}",
                    $"My wife's car, mostly short trips to the shops. {Aside("We need the money for the new house quickly.")}",
                    $"Company car that I bought out at the end of the lease. {Aside("My new job comes with a car, so this one has to go.")}",
                    $"Second car in the family, used mainly on weekends. {Aside("We are moving into a flat without parking.")}",
                    $"My grandmother's car, she drove it very gently until last year. {Aside("The family agreed to sell it fast.")}",
                    $"I am a nurse working nights, the car mostly sat in the hospital car park. {Aside("I am changing jobs and moving away.")}",
                    $"Owned it for six years, never let me down. {Aside("Starting a new job abroad next month.")}",
                    $"My son's car, he is studying overseas now. {Aside("No point keeping it on the drive.")}",
                    $"Bought it as a gift for my wife, she prefers to cycle. {Aside("So it barely moved.")}"),
                Sentences(new[]
                {
                    Good(Pick(rng, "Recently serviced, new tyres and a new battery.", "Timing belt, brakes and clutch all done last year.", "Full service history, every stamp in the book.", "Never been in an accident, no rust anywhere.", "Air con regassed, all electrics work.", "Inspection passed with no advisories this spring.", "Always serviced at the main dealer.", "New exhaust and new suspension last year.", "Oil changed every six months, never missed.", "Both keys, all manuals, every receipt.")),
                    Aside(Pick(rng, "Small scratch on the rear bumper, otherwise perfect.", "One tiny stone chip on the bonnet, that is all.", "Only fault: the clock in the radio is slow.", "Driver's seat shows a little wear, normal for the age.", "One alloy has a light kerb mark.", "Spare key is missing, only one key.", "Small mark on the dashboard from a phone holder.", "Rear wiper is a bit tired.", "Boot carpet has a small stain.")),
                }),
                Pick(rng, "Price is low because I need a quick sale, the first serious buyer gets it.", "I prefer a fast deal over a high price, so it is priced to go today.", "Below market price for a fast sale, the car will be gone by the weekend.", "I know it is worth more, but I need it sold this week.", "First to see it will buy it, I am realistic about the price.", "Quick sale preferred, I can deliver it to you if needed.", "I can bring the car to you, payment on the day.", "Happy to hold it with a deposit if you cannot come this week.", "No time wasters please, I am only selling because I have to."));
        }
    }
}
