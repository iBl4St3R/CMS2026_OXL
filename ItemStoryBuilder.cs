// ItemStoryBuilder.cs
// Opisy sprzedawców dla silników, części, narzędzi i dekoracji (site.md 9.4): powód sprzedaży jak w życiu (spirala kredytowa, upgrade,
// rozbity tył, wyprzedaż warsztatu) + styl archetypu. Sprzedawcy kłamią w opisie (stan), zdjęcie jest katalogowe ("Stock photo").
// Teksty dla gracza: angielski, ASCII, bez myślników.

using System;

namespace CMS2026_OXL
{
    public static class ItemStoryBuilder
    {
        private static readonly string[] EngineReasons =
        {
            "Pulled it out of my car after somebody wrecked the rear end. The engine was never touched by the crash.",
            "Went for a bigger engine in my project, so this one has to go.",
            "The bank is breathing down my neck, so I am selling everything I do not need right now.",
            "Clearing out my late uncle's garage. No idea about the history, sold as found.",
            "Bought it for a project that never happened. It has been sitting on a stand since.",
            "Came out of a parts car that I am scrapping. It ran when the car was parked.",
            "Swapped it out during a rebuild. Old unit, still turns over by hand.",
            "Moving abroad at the end of the month, everything must go.",
            "My wife wants the garage back. Make me an offer and take it away.",
        };

        private static readonly string[] PartReasons =
        {
            "Spare from my own build, ended up using a different one.",
            "Took it off a car I was parting out after a crash.",
            "Upgraded to a performance part, so the original is up for grabs.",
            "Leftover from a job, the customer changed their mind.",
            "Need cash for rent this month, so the spare parts shelf is going.",
            "Found it while cleaning the workshop. Not sure which car it came from.",
            "Bought the wrong one for my car and the shop will not take it back.",
        };

        private static readonly string[] ToolReasons =
        {
            "Closing my workshop for good, everything goes.",
            "Got a newer model, this one is surplus.",
            "Moving to a smaller place and there is simply no room for it.",
            "Bought two by mistake, the second one is still unused.",
            "Divorce sale. Do not ask, just take it.",
            "Inherited a whole workshop, I only need half of it.",
            "Retiring after thirty years in the trade.",
            "Redoing the whole workshop in a new style, the old stuff has to go.",
            "Behind on my loan payments, selling what I can live without.",
            "Picked it up at an auction with a pile of other stuff, never used it.",
            "My landlord wants the space back by Friday.",
            "Used it on one project and it has been gathering dust since.",
        };

        public static string Build(ItemListing l, Random rng)
        {
            string reason = l.Kind switch
            {
                OXLItemKind.Engine => EngineReasons[rng.Next(EngineReasons.Length)],
                OXLItemKind.Part => PartReasons[rng.Next(PartReasons.Length)],
                _ => ToolReasons[rng.Next(ToolReasons.Length)],
            };

            string cond = l.HasCondition ? $" Condition: {ConditionWord(l.ApparentCondition)}." : "";
            string style;
            if (l.IsGem)
                style = "Need it gone today, so it is priced to sell. First one to pay takes it.";
            else
                style = l.Archetype switch
                {
                    SellerArchetype.Honest => l.HasCondition ? $"I would say it is honestly around {(int)Math.Round(l.ApparentCondition * 100f)} percent. Happy to answer questions." : "Works as it should. Happy to answer questions.",
                    SellerArchetype.Wrecker => l.HasCondition ? "Has not been looked at in years, but it should be fine. Sold as is." : "A bit dusty and scratched, but it does the job.",
                    SellerArchetype.Dealer => "Professionally checked, top quality, fair price. No time wasters please.",
                    // Scammer L1 krzyczy i pogania; L2 brzmi spokojniej, ale dalej "nówka" bez szczegółów i z pośpiechem (scammer.md 5).
                    _ => l.Level >= 2 ? "Used only a few times, works perfectly. Selling because I am moving next week, so the price is low." : "Perfect condition, barely used. First come first served, payment upfront only.",
                };
            return $"{reason}{cond} {style}";
        }

        // ── Aukcja hurtowa (2026-12-01, Docs/Design/bulkLots.md): historia zapasu, uczciwy stan w procentach, cena za sztukę ──
        // W przedmiotach opisy nie kłamią, więc stan w tekście = stan w paczce. Teksty po angielsku, bez myślników.
        public static string LotStory(ItemListing l, Random rng)
        {
            string P(params string[] p) => p[rng.Next(p.Length)];
            int q = l.Quantity, pct = (int)Math.Round(l.ApparentCondition * 100f), years = 2 + rng.Next(7);
            string n = l.Name, each = "$" + (l.Price / Math.Max(1, q)).ToString("N0");
            string story = l.Archetype switch
            {
                SellerArchetype.Wrecker => P(
                    $"Clearing out an old workshop and found {q} of these ({n}) on a shelf. They have been there for {years} years, dusty but never fitted.",
                    $"Garage clearance. {q}x {n}, bought for a project that never happened. Stored in a damp shed, so the boxes look rough.",
                    $"Found a crate with {q} {n} in the barn. No idea how old, the boxes are faded, the parts look fine."),
                SellerArchetype.Dealer => P(
                    $"Surplus stock from our parts counter: {q}x {n}, new old stock, boxed.",
                    $"Bulk lot of {q}x {n}. Overstock from a closed down garage, sealed boxes.",
                    $"Trade lot: {q}x {n}, never fitted, ideal for a workshop."),
                _ => P(
                    $"My late dad ran a small garage and I found {q} of these ({n}) in his storeroom. Never used, sitting in the box for {years} years, a bit dusty.",
                    $"Ordered too many for a fleet job that got cancelled. {q}x {n}, never fitted, kept indoors for {years} years.",
                    $"Bought {q}x {n} in bulk when they were on offer, then sold the cars. They have been in the box in my garage ever since.",
                    $"Found a whole box: {q}x {n}. They were left over from my uncle's workshop, untouched for {years} years."),
            };
            string cond = l.Archetype switch
            {
                SellerArchetype.Wrecker => $"Some boxes are damaged, I would call them around {pct} percent.",
                SellerArchetype.Dealer => $"Condition {pct} percent, as new.",
                _ => P($"A bit dusty from storage, but I would honestly call them {pct} percent.", $"Boxes are a little worn, the parts themselves are about {pct} percent.", $"I checked a few, they look like {pct} percent to me."),
            };
            string price = l.Archetype switch
            {
                SellerArchetype.Dealer => $"Works out at {each} each. Whole lot only.",
                SellerArchetype.Wrecker => $"That is {each} each. Take them all, I am not splitting.",
                _ => P($"That is only {each} each. I would rather they all go to one person.", $"Works out at {each} each, sold as one lot.", $"Around {each} a piece, all in one box."),
            };
            return $"{story} {cond} {price}";
        }

        public static string LotTitle(ItemListing l, Random rng)
        {
            string P(params string[] p) => p[rng.Next(p.Length)];
            int q = l.Quantity;
            string n = l.Name;
            return l.Archetype switch
            {
                SellerArchetype.Dealer => P($"{q}x {n}, new old stock, bulk lot", $"Bulk {q}x {n}, boxed, trade lot", $"{q}x {n} surplus stock"),
                SellerArchetype.Wrecker => P($"{q}x {n}, workshop clearance", $"Box of {q} {n}, as found", $"{q}x {n} from an old garage"),
                _ => P($"{q}x {n}, unused, still boxed", $"Box of {q} {n}, never fitted", $"{q}x {n}, old stock, all in one lot", $"Job lot: {q}x {n}"),
            };
        }

        public static string ConditionWord(float c) =>
            c >= 0.85f ? "like new" :
            c >= 0.70f ? "very good" :
            c >= 0.50f ? "good, normal wear" :
            c >= 0.30f ? "worn, but works" : "for parts or rebuild";

        // ── Tytuł ogłoszenia pisany przez sprzedawcę (site.md 11.1) ─────────────────
        // Gracz rozpoznaje sprzedawcę po stylu: dealer krzyczy wielkimi literami, scammer obiecuje cuda, wrecker nic nie gwarantuje.
        public static string Title(string name, SellerArchetype a, bool gem, bool hasCondition, int seed, int level = 1)
        {
            var rng = new Random(seed);
            string[] pool;
            if (gem) pool = new[] { "{0}, need it gone today", "{0} cheap, moving next week", "{0}, priced to sell" };
            else pool = a switch
            {
                SellerArchetype.Honest => hasCondition ? new[] { "{0}, honest condition, see description", "{0} used, works", "Selling {0}", "{0}, removed from my project" } : new[] { "{0}, used, works fine", "Selling {0}", "{0} in good shape" },
                SellerArchetype.Wrecker => hasCondition ? new[] { "{0} sold as is", "old {0} from the barn", "{0}, no idea if it works, cheap", "{0} for repair or parts" } : new[] { "{0}, a bit scratched, cheap", "{0} dusty but ok", "{0} must go" },
                SellerArchetype.Dealer => new[] { "{1} * CHECKED * BEST PRICE *", "{1} * PRO QUALITY * FAST SHIPPING", "{1} TOP CONDITION * WARRANTY *", "{1} * LIKE NEW * INVOICE" },
                _ => level >= 2 ? new[] { "{0}, like new, quick sale", "{0} barely used, moving out", "Selling {0}, perfect condition" } : new[] { "{0} LIKE NEW!!! cheap, must go today", "{0} PERFECT CONDITION 100% urgent sale", "{0} barely used!!! first come first served", "NEW {0} only today, bargain!!!" },
            };
            return string.Format(pool[rng.Next(pool.Length)], name, (name ?? "").ToUpperInvariant());
        }

        /// <summary>
        /// Tytuł auta pisany przez sprzedawcę; seed z ID ogłoszenia, więc stały między odświeżeniami (lista i strona auta).
        /// Użytkownik 2026-12-01: tytuł nie może zdradzać archetypu wprost (dawne "honest car"). Część tytułów każdego sprzedawcy
        /// to wspólna neutralna pula, reszta w jego stylu, a styl zależy od poziomu: Dealer L1 krzyczy (* PERFECT * WARRANTY *),
        /// L2 rzadko, L3 prawie nigdy (wygląda jak pasjonat); Scammer L1 zawsze krzyczy, L2 czasem, L3 wygląda zwyczajnie.
        /// </summary>
        public static string CarTitle(CarListing l, int seed)
        {
            var rng = new Random(seed);
            string car = $"{l.Make} {l.Model} {l.Year}", mm = $"{l.Make} {l.Model}", model = l.Model, CAR = car.ToUpperInvariant();
            string col = ScammerLies.ShownColor(l).ToLowerInvariant();
            int lv = Math.Max(1, Math.Min(3, l.ArchetypeLevel));
            string Pick(params string[] p) => p[rng.Next(p.Length)];

            // Neutralne: tak pisze każdy, więc tytuł sam nic nie mówi.
            string Neutral() => Pick(car, $"{mm}, {l.Year}", $"{l.Year} {mm} for sale", $"{car}, {col}", $"{mm} {l.Year}, private sale", $"{col} {mm}", $"{l.Year} {model}");

            double neutralShare = (l.Archetype, lv) switch
            {
                (SellerArchetype.Scammer, 1) => 0.0,
                (SellerArchetype.Dealer, 1) => 0.15,
                (SellerArchetype.Scammer, 2) => 0.3,
                _ => 0.45,
            };
            if (rng.NextDouble() < neutralShare) return Neutral();

            return (l.Archetype, lv) switch
            {
                (SellerArchetype.Honest, 1) => Pick($"Selling my {model}", $"My {col} {mm}", $"Our family {mm}", $"{mm}, first car, well loved", $"Mum's old {model}", $"{model}, reliable little car"),
                (SellerArchetype.Honest, 2) => Pick($"{car}, serviced, known history", $"{car} daily driver", $"{mm}, regular servicing", $"{car}, details inside", $"Tidy {model}, sensible price"),
                (SellerArchetype.Honest, _) => Pick($"{car}, long term owner", $"{car}, documented history", $"{mm}, receipts from new", $"{car}, owner of many {model}s", $"{car}, maintained by the book"),
                (SellerArchetype.Wrecker, 1) => Pick($"{car}, not running", $"Grandad's old {model}", $"{car}, barn find", $"Old {model}, needs to go", $"{mm} garage find"),
                (SellerArchetype.Wrecker, 2) => Pick($"{car} non runner, project", $"{car}, spares or repair", $"{mm} donor car", $"Project {model}, cheap"),
                (SellerArchetype.Wrecker, _) => Pick($"{car}. As is", $"{mm}, trade sale", $"{car}, spares", $"{mm} non runner"),
                // Dealer: L1 krzyczy hasłami, L2 elegancka reklama z rzadkim hasłem, L3 jak pasjonat.
                (SellerArchetype.Dealer, 1) => Pick($"{CAR} * PERFECT * WARRANTY *", $"{CAR} * IMPORTED * FIRST OWNER *", $"{CAR} * FULL SERVICE * LOW MILES * SWAP", $"*** {CAR} *** MINT *** FINANCE", $"{CAR} * LIKE NEW * PX WELCOME *", $"Stunning {car}!!! Must see!!!"),
                (SellerArchetype.Dealer, 2) => rng.NextDouble() < 0.2 ? Pick($"{CAR} * FULL SERVICE HISTORY *", $"{car} * WARRANTY AVAILABLE *") : Pick($"Stunning {car}", $"{car}, immaculate, finance available", $"Exceptional {mm}, fully prepared", $"{car}, superb condition throughout"),
                (SellerArchetype.Dealer, _) => Pick($"{car}, cherished example", $"{car}, garaged, low use", $"{mm}, one of the best", $"{car}, original and unmolested", $"{car}, collector owned"),
                (SellerArchetype.Scammer, 1) => Pick($"{car} PERFECT CONDITION NO RUST urgent!!!", $"{CAR} LIKE NEW!!! CHEAP!!!", $"{car} 100% original, first come first served!!!", $"!!! {CAR} !!! MUST GO TODAY !!!", $"{car} BEST PRICE ON OXL NO SCAM!!!"),
                (SellerArchetype.Scammer, 2) => Pick($"{car} like new, cheap, must go today", $"{car}, urgent sale, very good condition", $"{car} low miles, quick sale", $"{mm}, must sell this week"),
                _ => Pick($"{car}, careful owner, full history", $"{car}, garaged, low miles", $"{mm}, well kept, ready to drive", $"{car}, one owner from new"),
            };
        }

        // ── Odpowiedź sprzedawcy na "Message seller" (mail) ───────────────────────────
        public static string SellerReply(SellerArchetype a, bool gem, bool hasCondition, float apparent, int level = 1)
        {
            if (gem) return "Yes, still here. I am moving next week, that is why the price is low. First one to pay gets it.";
            return a switch
            {
                SellerArchetype.Honest => hasCondition ? $"Hi, yes it is still available. Condition is as I wrote, around {(int)Math.Round(apparent * 100f)} percent. You can buy it right away on OXL." : "Hi, yes it is still available and works fine. You can buy it right away on OXL.",
                SellerArchetype.Wrecker => "yes available. it sat for a while, i dont really know much about it. price is final, sold as is",
                SellerArchetype.Dealer => "Good day. The item is in excellent condition and professionally inspected. The price is firm. Many people are asking, so please decide quickly.",
                _ => level >= 2 ? "Hi, yes it is still available and in great condition. A few people are asking, so if you buy now I can send it today." : "Hello my friend!! Item is perfect, like new 100%. I have 3 other buyers today so buy now please. Payment upfront only, no viewing, I am abroad right now.",
            };
        }
    }
}
