// try_buycar (G90): kupuje przez OXLCarMarket.TryBuyCar najtańsze ogłoszenie danego archetypu (zmienia stan gry: bank, parking). Archetyp w pętli niżej; po nim probe_tireinterior.cs.
var m = CMS2026_OXL.OXLWebPage.Backend;
var list = m?.GetActiveListings();
Print($"[buy] listings={list?.Count} bank={CMS2026_OXL.GameBridge.GetBankAvailable()}");
if (list == null) return;
foreach (var arch in new[] { CMS2026_OXL.SellerArchetype.Wrecker })
{
    CMS2026_OXL.CarListing best = null;
    foreach (var l in list) if (l.Archetype == arch && CMS2026_OXL.GameBridge.IsVersionSpawnable(l.InternalId, l.CarConfig) && (best == null || l.Price < best.Price)) best = l;
    if (best == null) { Print($"[buy] no {arch}"); continue; }
    Print($"[buy] {arch} L{best.ArchetypeLevel} {best.Make} {best.Model} ${best.Price} actual={best.ActualCondition:F2}");
    bool started = m.TryBuyCar(best, (ok, msg) => MelonLoader.MelonLogger.Msg($"[buy] done {ok}: {msg}"), out string why);
    Print($"[buy] started={started} {why}");
}
