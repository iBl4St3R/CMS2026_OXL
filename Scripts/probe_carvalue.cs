// probe_carvalue (G94): ile gra płaci za auto (GetCarValueData) teraz i po pełnej naprawie, oraz koszt nowych części. Ekonomia cen OXL (BACKLOG TODO 2026-11-26 pkt 3).
// UWAGA: z repair=true naprawia auta do 100% (zmienia stan gry). Zapis testowy.
bool repair = true;
var loaders = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<CarLoader>());
for (int li = 0; li < loaders.Length; li++)
{
    var cl = loaders[li].TryCast<CarLoader>(); string id = cl.CarID; if (string.IsNullOrEmpty(id)) continue;
    try
    {
        var d = Il2CppCMS.Core.Car.CarLoaderExtension.GetCarValueData(cl, -1f);
        var ps = cl.GetAllPartScriptsCopy(); long full = 0, worn = 0; float condSum = 0; int n = 0;
        for (int i = 0; i < ps.Count; i++) { var p = ps[i]; if (p == null) continue; int pr = 0; try { pr = Il2CppCMS.Core.Car.CarLoaderExtension.GetPartPrice(cl, p, false); } catch { } full += pr; worn += (long)(pr * (1f - p.Condition)); condSum += p.Condition; n++; }
        Print($"{cl.gameObject.name} {id}: NOW value=${d.CarValue} parts=${d.PartsValue} frame=${d.FrameValue} bonus=${d.ConditionBonus} notWorking=-${d.NotWorkingCarPenalty} working={d.CarWorking} | body={d.BodyCondition:P0} frame={d.FrameCondition:P0} parts={d.PartsCondition:P0} interior={d.InteriorCondition:P0} | partsAvg={condSum / Math.Max(1, n):P0} newPartsAll=${full} wornShare=${worn}");
        if (!repair) continue;
        for (int i = 0; i < ps.Count; i++) { try { ps[i]?.SetCondition(1f, false); } catch { } }
        cl.ClearEnginePartsConditionCache();
        cl.RepairAllBodyParts();
        foreach (var b in CMS2026_OXL.GameCarAccess.GetBodyParts(cl, out _)) { try { b.SetCondition(1f); b.Dent = 0f; } catch { } }
        cl.SetConditionOnDetails(1f);
        Il2CppCMS.Core.Car.CarLoaderExtension.SetInteriorCondition(cl, 1f);
        try { cl.gameObject.GetComponent<Il2Cpp.CarDebug>()?.SetFrameCondition(1f); } catch { }
        var d2 = Il2CppCMS.Core.Car.CarLoaderExtension.GetCarValueData(cl, -1f);
        Print($"{cl.gameObject.name} {id}: REPAIRED value=${d2.CarValue} parts=${d2.PartsValue} frame=${d2.FrameValue} bonus=${d2.ConditionBonus} working={d2.CarWorking} | body={d2.BodyCondition:P0} frame={d2.FrameCondition:P0} parts={d2.PartsCondition:P0} interior={d2.InteriorCondition:P0}");
    }
    catch (Exception ex) { Print($"{id} ERR {ex.Message}"); }
}
