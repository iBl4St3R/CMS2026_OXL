// SellerChat.cs: rozmowa ze sprzedawcą przez pocztę BlastCoreOS (użytkownik 2026-12-01, Docs/Design/sellerChat.md).
// "Message seller" na stronie ogłoszenia wysyła pierwszą odpowiedź sprzedawcy z przyciskami Reply poczty:
//   "Can you go lower?" (targowanie: sprzedawca się zgadza albo nie; zgoda od razu obniża cenę ogłoszenia),
//   "Are you legit?" (wykrywanie scammera: odpowiedź w stylu archetypu ze znakami do wyłapania).
// Każda odpowiedź proponuje drugie pytanie, więc powstaje krótka rozmowa. ID ogłoszenia jest zapisane w ID opcji odpowiedzi
// ("d:c:{id}" = rabat dla auta, "l:i:{id}" = legit dla przedmiotu), więc callback działa też po wczytaniu gry.
// Teksty dla gracza po angielsku, bez myślników.

using System;
using System.Linq;

namespace CMS2026_OXL
{
    internal static class SellerChat
    {
        private static string Pick(Random rng, params string[] p) => p[rng.Next(p.Length)];

        /// <summary>Przyciski odpowiedzi: pytania, których gracz jeszcze nie zadał w tej rozmowie.</summary>
        internal static string Options(bool car, string id, bool askDiscount, bool askLegit)
        {
            string k = car ? "c" : "i";
            var o = new System.Collections.Generic.List<string>();
            if (askDiscount) o.Add($"d:{k}:{id}=Can you go lower?");
            if (askLegit) o.Add($"l:{k}:{id}=Are you legit?");
            return string.Join("|", o);
        }

        /// <summary>Callback poczty (główny wątek): gracz wybrał pytanie w mailu od sprzedawcy OXL.</summary>
        internal static void OnReply(string mailId, string optionId)
        {
            try
            {
                var p = (optionId ?? "").Split(new[] { ':' }, 3);
                if (p.Length < 3) return;
                bool discount = p[0] == "d", car = p[1] == "c";
                string id = p[2];
                if (car)
                {
                    var l = OXLWebPage.Backend?.GetActiveListings()?.FirstOrDefault(x => x != null && string.Equals(x.InternalId, id, StringComparison.OrdinalIgnoreCase));
                    if (l == null) { OXLMail.SendChat("OXL seller", "Listing ended", "Sorry, it is already sold.", $"oxl-chat-gone-{id}-{p[0]}", "", OXLMail.ChatThread(id)); return; }
                    MarketCatalog.TryGet(GameBridge.ToGameId(l.InternalId) + "#" + l.CarConfig, out var e);
                    string title = ItemStoryBuilder.CarTitle(l, OXLUi.StableHash(l.InternalId));
                    if (discount)
                    {
                        string text = Haggle(l.Archetype, l.ArchetypeLevel, true, l.InternalId, l.Haggled, l.Price, 300, out int newPrice);
                        if (newPrice != l.Price) { OXLLog.Msg($"[OXL:CHAT] car {l.InternalId} {l.Archetype} L{l.ArchetypeLevel} price {l.Price} -> {newPrice}"); l.Price = newPrice; }
                        l.Haggled = true;
                        OXLWebPage.Backend?.SaveListings();
                        OXLMail.SendChat(l.SellerNick, title, text, $"oxl-chat-{l.InternalId}-d", Options(true, l.InternalId, false, true), OXLMail.ChatThread(l.InternalId));
                    }
                    else
                        OXLMail.SendChat(l.SellerNick, title, Legit(l.Archetype, l.ArchetypeLevel, true, l.InternalId, l.Location, e, l), $"oxl-chat-{l.InternalId}-l", Options(true, l.InternalId, !l.Haggled, false), OXLMail.ChatThread(l.InternalId));
                }
                else
                {
                    var l = ItemListingSystem.Find(id);
                    if (l == null) { OXLMail.SendChat("OXL seller", "Listing ended", "Sorry, it is already sold.", $"oxl-chat-gone-{id}-{p[0]}", "", OXLMail.ChatThread(id)); return; }
                    string title = string.IsNullOrEmpty(l.Title) ? l.Name : l.Title;
                    if (discount)
                    {
                        string text = Haggle(l.Archetype, l.Level, false, l.Id, l.Haggled, l.Price, 1, out int newPrice);
                        if (newPrice != l.Price) { OXLLog.Msg($"[OXL:CHAT] item {l.Id} {l.Archetype} L{l.Level} price {l.Price} -> {newPrice}"); l.Price = newPrice; }
                        l.Haggled = true;
                        ItemListingSystem.SaveNow();
                        OXLMail.SendChat(l.SellerNick, title, text, $"oxl-chat-{l.Id}-d", Options(false, l.Id, false, true), OXLMail.ChatThread(l.Id));
                    }
                    else
                        OXLMail.SendChat(l.SellerNick, title, Legit(l.Archetype, l.Level, false, l.Id, l.Location, null, null), $"oxl-chat-{l.Id}-l", Options(false, l.Id, !l.Haggled, false), OXLMail.ChatThread(l.Id));
                }
            }
            catch (Exception ex) { OXLPlugin.Log.Warning($"[OXL:CHAT] reply '{optionId}' failed: {ex.Message}"); }
        }

        // ════════════════════════════════════════════════════════════════════
        //  TARGOWANIE: szansa i rabat wg archetypu i poziomu (sellerChat.md). Wynik stały dla ogłoszenia (ziarno = ID),
        //  więc ponowne pytanie po wczytaniu gry nie losuje od nowa; po pierwszej odpowiedzi (Haggled) cena już się nie zmienia.
        //  Honest L3 nigdy nie schodzi (twarda cena z opisu), Wrecker L1 schodzi najmocniej, Scammer zgadza się chętnie (pozory).
        // ════════════════════════════════════════════════════════════════════
        private static string Haggle(SellerArchetype a, int lv, bool car, string id, bool already, int price, int floor, out int newPrice)
        {
            newPrice = price;
            var rng = new Random(OXLUi.StableHash(id + "#haggle"));
            string it = car ? "the car" : "it";
            if (already) return Pick(rng, "I already gave you my best price.", "That was my final offer, sorry.", "We already talked about the price.");

            (double chance, float lo, float hi) t = (a, lv) switch
            {
                (SellerArchetype.Honest, 1) => (0.75, 0.06f, 0.12f),
                (SellerArchetype.Honest, 2) => (0.50, 0.03f, 0.07f),
                (SellerArchetype.Honest, _) => (0.00, 0f, 0f),
                (SellerArchetype.Dealer, 1) => (0.60, 0.03f, 0.08f),
                (SellerArchetype.Dealer, 2) => (0.35, 0.02f, 0.05f),
                (SellerArchetype.Dealer, _) => (0.60, 0.04f, 0.09f),
                (SellerArchetype.Wrecker, 1) => (0.85, 0.10f, 0.25f),
                (SellerArchetype.Wrecker, 2) => (0.20, 0.03f, 0.05f),
                (SellerArchetype.Wrecker, _) => (0.50, 0.05f, 0.10f),
                (SellerArchetype.Scammer, 1) => (1.00, 0.20f, 0.40f),
                (SellerArchetype.Scammer, 2) => (0.80, 0.05f, 0.12f),
                _ => (0.60, 0.03f, 0.07f),
            };
            bool yes = rng.NextDouble() < t.chance;
            if (!yes) return No(a, lv, rng, it);

            float cut = t.lo + (float)rng.NextDouble() * (t.hi - t.lo);
            int step = car ? 50 : 1;
            newPrice = Math.Max(floor, (int)Math.Round(price * (1f - cut) / step) * step);
            if (newPrice >= price) { newPrice = price; return No(a, lv, rng, it); }
            string n = "$" + newPrice.ToString("N0");
            return (a, lv) switch
            {
                (SellerArchetype.Honest, 1) => Pick(rng, $"Oh, sure, I am not good at haggling anyway. Let us say {n}, I changed the listing.", $"Okay, {n} then. I just want it to go to someone nice. The listing is updated.", $"My friend said I should not go lower, but fine, {n}. Updated it."),
                (SellerArchetype.Honest, 2) => Pick(rng, $"I can meet you a little: {n}. Updated the listing.", $"Fair enough, {n} and that is as low as I go. Listing changed.", $"Okay, {n}. The price was already fair, but I would like it sold. Updated."),
                (SellerArchetype.Dealer, 1) => Pick(rng, $"Special price only for you, {n}, but only today! Listing updated, be quick!", $"Go on then, {n}, you drive a hard bargain. Updated it, do not tell anyone.", $"For a cash buyer I can do {n}. Changed the listing, first come first served!"),
                (SellerArchetype.Dealer, 2) => Pick(rng, $"As a gesture of goodwill we can offer {n}. The listing has been updated.", $"I have spoken to my manager, {n} is our final price. Updated.", $"We can do {n} if you complete this week. The listing reflects it now."),
                (SellerArchetype.Dealer, _) => Pick(rng, $"I would rather see it go to a good home quickly, so {n}. Listing updated.", $"For a quick, simple sale I can do {n}. I changed the listing.", $"You seem serious, {n} it is. Updated."),
                (SellerArchetype.Wrecker, 1) => Pick(rng, $"Yeah fine, {n}, just come and take it away. Changed it.", $"Honestly {n} is fine, I just want the space back. Updated the price.", $"Take it for {n}. Listing changed, bring a trailer."),
                (SellerArchetype.Wrecker, 2) => Pick(rng, $"Okay, {n}, but that is it. Updated.", $"{n}, last offer, the scrap man is not far off that. Changed it."),
                (SellerArchetype.Wrecker, _) => Pick(rng, $"{n}. Updated. Collection this week.", $"Fine. {n}. Changed.", $"{n} for a quick collection. Done."),
                (SellerArchetype.Scammer, 1) => Pick(rng, $"YES my friend!!! Special discount only for you, {n}!!! Price updated, buy now before my boss sees!!!", $"OK OK, {n}, very big discount, I am crying but I accept!!! Updated!!!", $"Because you are nice person, {n}!!! Also you get free secret gift!!! Price changed, hurry!!!"),
                (SellerArchetype.Scammer, 2) => Pick(rng, $"Okay, {n}, but only if you buy today, I have other buyers. Price updated.", $"I can do {n} for you, please do not tell the others. Updated, be quick.", $"Fine, {n}. Listing updated. Please buy soon, I am leaving the country."),
                _ => Pick(rng, $"I can do {n}, I just want a quick and simple sale. Updated.", $"Okay, {n} is fine for me. I changed the listing.", $"Fair enough, {n}. Updated the price."),
            };
        }

        private static string No(SellerArchetype a, int lv, Random rng, string it) => (a, lv) switch
        {
            (SellerArchetype.Honest, 1) => Pick(rng, "Sorry, I already priced it as low as I can, I need the money for the move.", "I think the price is already low, my brother would kill me if I went lower.", "Sorry, I cannot go lower, but it really is a good car."),
            (SellerArchetype.Honest, 2) => Pick(rng, "Sorry, the price is already fair for what it is.", "I priced it against similar ones, I will not go lower.", "No, sorry. The price already takes the faults into account."),
            (SellerArchetype.Honest, _) => Pick(rng, "No. The price is firm, as I wrote. I know what these are worth.", "Firm price, sorry. Someone who knows these will pay it.", "No offers, the paperwork explains the price."),
            (SellerArchetype.Dealer, 1) => Pick(rng, "Sorry mate, already at rock bottom, I am losing money as it is!", "No can do, it is already a steal, someone will snap it up today.", "Price is price, cash buyers only, no haggling!"),
            (SellerArchetype.Dealer, 2) => Pick(rng, "Unfortunately the price is fixed, it reflects the preparation and the warranty.", "Our prices are already very competitive, we do not negotiate.", "I am afraid we cannot reduce it further, interest has been very strong."),
            (SellerArchetype.Dealer, _) => Pick(rng, "Sorry, it is already below what these fetch.", "I would rather keep it than give it away.", "No, the price is already fair for a car like this."),
            (SellerArchetype.Wrecker, 1) => Pick(rng, "No, sorry, someone else already offered this much.", "My wife says this is the lowest. Sorry."),
            (SellerArchetype.Wrecker, 2) => Pick(rng, "No. Scrap value plus a bit, I said it in the ad.", "No offers, I know what it is worth.", "Price stays. Parts alone are worth it."),
            (SellerArchetype.Wrecker, _) => Pick(rng, "No.", "Price is firm. Plenty more in the yard.", "Trade price already. No."),
            (SellerArchetype.Scammer, 1) => Pick(rng, "NO DISCOUNT!!! Price is already lowest in universe!!! Pay now!!!", "Discount is not possible because my calculator is broken. Pay full price please!!!"),
            (SellerArchetype.Scammer, 2) => Pick(rng, "No discount, many people want it. Send a deposit today if you are serious.", "Price is final. If you send payment today I add free delivery."),
            _ => Pick(rng, "Sorry, I cannot go lower, the price is already below market.", "I would like to, but I really cannot go lower."),
        };

        // ════════════════════════════════════════════════════════════════════
        //  ARE YOU LEGIT: wykrywanie scammera. Uczciwi odsyłają do sprawdzalnych rzeczy (zdjęcia, wiki, odbiór na miejscu),
        //  scammer L1 śmieszy, L2 obraża się i naciska na zaliczkę, L3 brzmi rozsądnie, ale chce płatności poza OXL
        //  i powtarza swoje kłamstwo o aucie (fałszywa wersja, moc, kolor), które gracz może porównać ze zdjęciami i wiki.
        // ════════════════════════════════════════════════════════════════════
        private static string Legit(SellerArchetype a, int lv, bool car, string id, string city, MarketEntry e, CarListing cl)
        {
            var rng = new Random(OXLUi.StableHash(id + "#legit"));
            city = string.IsNullOrEmpty(city) ? "town" : city;
            string spec = "";
            if (car && cl != null && e != null)
            {
                string ver = ScammerLies.ShownVersion(cl, e);
                int hp = ScammerLies.ShownHp(cl, e);
                string eng = ScammerLies.ShownEngine(cl, e);
                spec = (ver.Length > 0 ? $"the {ver}" : "this version") + (eng.Length > 0 ? $" with the {eng} engine" : "") + (hp > 0 ? $", {hp} HP" : "") + $", {ScammerLies.ShownColor(cl).ToLowerInvariant()}";
            }

            return (a, lv) switch
            {
                (SellerArchetype.Honest, 1) => Pick(rng, $"Yes, of course! I am just a normal person selling my own {(car ? "car" : "things")}. You can check the photos, that is really it.", $"Haha yes, I live in {city}. I do not really know how to prove it, but everything I wrote is true.", "Yes. I am not a dealer or anything, I just want it gone. You buy it here on OXL like normal."),
                (SellerArchetype.Honest, 2) => Pick(rng, $"Yes. Everything in the ad is accurate, {(spec.Length > 0 ? "it is " + spec + ", " : "")}buy it through OXL and it is delivered as described.", $"Fair question. I am in {city}, the photos are mine and the faults are listed. Pay on OXL, nowhere else.", "Yes. I only take payment through OXL, so you are covered."),
                (SellerArchetype.Honest, _) => Pick(rng, $"Yes. {(spec.Length > 0 ? "It is " + spec + ", " : "")}you can check every detail on the wiki and in the photos. Payment through OXL only.", "Yes. I have sold cars here for years, check my rating. Everything is written in the listing, good and bad.", "Of course. Ask me anything technical, I will answer. Payment on OXL, nothing outside."),
                (SellerArchetype.Dealer, 1) => Pick(rng, "100% legit mate, been in the trade 20 years, ask anyone! Cracking motor, you will not regret it!", "Legit as they come! Warranty and everything, first to see will buy!", "Course I am legit! Look at the shine on it, would a crook polish a car like that?"),
                (SellerArchetype.Dealer, 2) => Pick(rng, "Absolutely. We are an established business with excellent feedback. Every vehicle is fully prepared.", "Of course. Our reputation is built on satisfied customers. Finance and warranty are available.", "Certainly. Every car we sell passes our multi point inspection."),
                (SellerArchetype.Dealer, _) => Pick(rng, $"Yes, private seller in {city}. {(spec.Length > 0 ? "It is " + spec + ", " : "")}all as described. I just want a smooth sale.", "Yes. Look at my rating. I would not risk my name on a bad car.", "Of course. It has been cared for, you can see it in the photos."),
                (SellerArchetype.Wrecker, 1) => Pick(rng, "Yes? It is my grandad's old car, why would I lie about a wreck?", "Legit, yeah. It does not run, I said that. What else do you want to know?"),
                (SellerArchetype.Wrecker, 2) => Pick(rng, "Legit. It is junk and I told you it is junk. Nothing to hide.", "Yes. Non runner, sold as seen, exactly as the ad says."),
                (SellerArchetype.Wrecker, _) => Pick(rng, "Legit. Trade seller. As is.", "Yes. Check the rating. No refunds though.", "Yes. Collection only."),
                (SellerArchetype.Scammer, 1) => Pick(rng,
                    "YES 100% LEGIT!!! I have certificate of legit from my cousin who is lawyer of legit. Very official, he stamped it with a potato.",
                    "Legit? I am the most legit person on internet! My mother says so and she never lies, except about my age.",
                    "Of course legit!!! Scammers always say they are legit, but I say it louder, so I am more legit!!!",
                    "I am so legit that police sometimes call ME to ask if they are legit. Pay now please.",
                    "Very legit. Here is my ID number: 1 2 3 4 5. Same as my bank PIN. Very trust."),
                (SellerArchetype.Scammer, 2) => Pick(rng,
                    $"Of course! Why you ask this? Many happy buyers. {(spec.Length > 0 ? "It is " + spec + ", very fast. " : "")}Send a small deposit today and it is yours.",
                    "I am offended. I am a serious seller. If you do not trust me, someone else will buy it. Deposit secures it.",
                    "Yes legit. But I am abroad now, so payment first by bank transfer, then my cousin delivers. Very safe."),
                _ => Pick(rng,
                    $"Yes, of course. {(spec.Length > 0 ? "It is " + spec + ", exactly as in the listing. " : "")}I can send you a copy of my ID after you pay the deposit.",
                    $"Absolutely. {(spec.Length > 0 ? "It really is " + spec + ". " : "")}I prefer a bank transfer outside OXL, the fees here are crazy. I can give you a small discount for that.",
                    "Yes, I understand the question, there are many scammers. I am not one of them. I can deliver it to you myself, just pay before I set off."),
            };
        }
    }
}
