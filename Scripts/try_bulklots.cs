// try_bulklots (G102): losuje ogłoszenia części, aż trafią się 3 aukcje hurtowe (reszta wylosowanych usuwana), wypisuje je,
// a z argumentem buy = true kupuje pierwszą z natychmiastową dostawą i sprawdza liczbę sztuk w paczce gry.
// Zmienia stan gry (ogłoszenia, bank, paczka). Zapis testowy.
bool buy = true;
var t = typeof(CMS2026_OXL.ItemListingSystem);
var listField = t.GetField("_listings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var all = (System.Collections.Generic.List<CMS2026_OXL.ItemListing>)listField.GetValue(null);
double now = CMS2026_OXL.GameTimeProvider.TotalGameSeconds;
var lots = new System.Collections.Generic.List<CMS2026_OXL.ItemListing>();
int tries = 0;
while (lots.Count < 3 && tries < 400)
{
    tries++;
    var l = CMS2026_OXL.ItemListingSystem.Generate(CMS2026_OXL.MarketCategory.EnginesParts, now);
    if (l == null) continue;
    if (l.Quantity > 1) lots.Add(l); else all.Remove(l);
}
CMS2026_OXL.ItemListingSystem.SaveNow();
Print($"tries={tries} lots={lots.Count}");
foreach (var l in lots) Print($"LOT {l.Title} | {l.Archetype} | qty={l.Quantity} price=${l.Price} each=${l.Price / l.Quantity} new=${l.NewPrice} cond={l.ActualCondition:F2}\n  {l.Story}");
if (buy && lots.Count > 0)
{
    var l = lots[0];
    bool wasInstant = CMS2026_OXL.OXLSettings.InstantDelivery;
    CMS2026_OXL.OXLSettings.SetInstantDelivery(true);
    bool ok = CMS2026_OXL.ItemListingSystem.Buy(l, out string msg);
    CMS2026_OXL.OXLSettings.SetInstantDelivery(wasInstant);
    Print($"BUY ok={ok} msg={msg}");
}
