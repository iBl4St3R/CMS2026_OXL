// try_chat (G99): rozmowa ze sprzedawcą bez klikania. Dla jednego ogłoszenia auta każdego archetypu i poziomu: pierwsza odpowiedź
// (OXLMail.SendSellerReply z przyciskami), potem SellerChat.OnReply jak po kliknięciu "Can you go lower?" (dwa razy) i "Are you legit?".
// Zmienia stan gry: ceny ogłoszeń (rabaty) i maile w skrzynce. Wynik: cena przed/po i treść odpowiedzi z poczty.
var list = CMS2026_OXL.OXLWebPage.Backend?.GetActiveListings();
var chat = typeof(CMS2026_OXL.ListingSystem).Assembly.GetType("CMS2026_OXL.SellerChat");
var onReply = chat.GetMethod("OnReply", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var options = chat.GetMethod("Options", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
Print($"listings={list?.Count} mailReady={BlastCoreOS.BlastCoreMailAPI.IsReady}");
var seen = new System.Collections.Generic.HashSet<string>();
foreach (var l in list.ToArray())
{
    string k = l.Archetype + "" + l.ArchetypeLevel;
    if (!seen.Add(k)) continue;
    string id = l.InternalId;
    string opts = (string)options.Invoke(null, new object[] { true, id, !l.Haggled, true });
    bool first = CMS2026_OXL.OXLMail.SendSellerReply(l.SellerNick, l.Make + " " + l.Model, "test", id, opts);
    int before = l.Price;
    onReply.Invoke(null, new object[] { "", $"d:c:{id}" });
    int after = l.Price;
    onReply.Invoke(null, new object[] { "", $"d:c:{id}" });
    int again = l.Price;
    onReply.Invoke(null, new object[] { "", $"l:c:{id}" });
    Print($"=== {l.Archetype} L{l.ArchetypeLevel} first={first} opts='{opts}' price {before} -> {after} -> second ask {again} haggled={l.Haggled}");
}
Print("done");
