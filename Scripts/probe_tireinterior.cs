// probe_tireinterior (BACKLOG TODO 2026-12-01 pkt 2-3): skąd opony i wnętrze 100% w kupionych autach. Tylko odczyt. Garaż z autem z OXL, po zbudowaniu OXL.
// Wypisuje: części PartScript z kołami (id, stan, klasa PartCatalog), wszystkie części "Structural" (nieznane, dostają 1.0), średni stan wnętrza.
var loaders = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<CarLoader>());
Print($"[probe] loaders={loaders.Length}");
for (int li = 0; li < loaders.Length; li++)
{
    var cl = loaders[li].TryCast<CarLoader>();
    if (cl == null) continue;
    string id = "";
    try { id = cl.CarID; } catch { }
    if (string.IsNullOrWhiteSpace(id)) continue;
    Print($"[probe] loader#{li} car={id}");
    try { Print($"[probe]   interiorAvg={Il2CppCMS.Core.Car.CarLoaderExtension.GetInteriorAverageCondition(cl):F3}"); } catch (Exception ex) { Print($"[probe]   interiorAvg ERR {ex.Message}"); }
    try
    {
        var ps = cl.GetAllPartScriptsCopy();
        Print($"[probe]   partScripts={ps.Count}");
        var structural = new System.Collections.Generic.List<string>();
        for (int i = 0; i < ps.Count; i++)
        {
            var p = ps[i];
            if (p == null) continue;
            string pid = p.id ?? "";
            string low = pid.ToLower();
            var cat = CMS2026_OXL.PartCatalog.Classify(pid);
            bool wheel = low.Contains("tire") || low.Contains("rim") || low.Contains("opon") || low.Contains("wheel") || low.Contains("kolo");
            if (wheel) Print($"[probe]   WHEEL id='{pid}' go='{p.name}' cond={p.Condition:F3} cat={cat}");
            else if (cat == CMS2026_OXL.WearCat.Structural) structural.Add($"{pid}={p.Condition:F2}");
        }
        Print($"[probe]   structural({structural.Count}): {string.Join(", ", structural)}");
    }
    catch (Exception ex) { Print($"[probe]   partScripts ERR {ex.Message}"); }
}
Print("[probe] done");
