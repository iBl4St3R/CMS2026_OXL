// try_spawnarch (G92, G96): stawia auta jak z ogłoszenia danego sprzedawcy (stan, usterki i ukryte wady tymi samymi metodami co generator), bez płacenia.
// Zmienia stan gry (parking). Po dostawie porównuje tabelę debug (CarDebugReport) ze stanem auta. Lista (CarId, archetyp, poziom) niżej.
var cars = new (string id, CMS2026_OXL.SellerArchetype arch, int level)[] {
    ("car_boltnevada", CMS2026_OXL.SellerArchetype.Dealer, 3), ("car_mayenm5", CMS2026_OXL.SellerArchetype.Dealer, 2),
    ("car_katagiritamagobp", CMS2026_OXL.SellerArchetype.Honest, 1), ("car_mayenm5", CMS2026_OXL.SellerArchetype.Honest, 1),
    ("car_boltnevada", CMS2026_OXL.SellerArchetype.Wrecker, 2) };
CMS2026_OXL.MarketCatalog.EnsureBuilt();
var rng = new System.Random();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var t = typeof(CMS2026_OXL.ListingSystem);
Func<string, object[], object> call = (name, args) => t.GetMethod(name, flags).Invoke(null, args);
var rep = typeof(CMS2026_OXL.ListingSystem).Assembly.GetType("CMS2026_OXL.CarDebugReport");
Func<System.Collections.Generic.HashSet<string>> used = () => { var s = new System.Collections.Generic.HashSet<string>(); foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<CarLoader>())) { var c = o.TryCast<CarLoader>(); if (!string.IsNullOrEmpty(c.CarID)) s.Add(c.gameObject.name); } return s; };
Action<CMS2026_OXL.CarListing, System.Collections.Generic.HashSet<string>> compare = (l, before) =>
{
    foreach (var o in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<CarLoader>()))
    {
        var cl = o.TryCast<CarLoader>(); if (string.IsNullOrEmpty(cl.CarID) || before.Contains(cl.gameObject.name)) continue;
        var ps = cl.GetAllPartScriptsCopy(); float sum = 0; int n = 0, flaws = 0; string tires = "";
        for (int i = 0; i < ps.Count; i++) { var p = ps[i]; if (p == null) continue; string pid = p.id ?? ""; if (pid.StartsWith("tire_")) { tires += $"{p.Condition:P0} "; continue; } if (pid.StartsWith("rim_")) continue; var cat = CMS2026_OXL.PartCatalog.Classify(pid); if (cat == CMS2026_OXL.WearCat.Structural || cat == CMS2026_OXL.WearCat.Hardware) continue; sum += p.Condition; n++; if (p.Condition >= 0.21f && p.Condition <= 0.25f) flaws++; }
        float body = 0; var bp = CMS2026_OXL.GameCarAccess.GetBodyParts(cl, out string src); foreach (var b in bp) body += b.Condition;
        var r = rep.GetMethod("Build", flags).Invoke(null, new object[] { l });
        float est = (float)r.GetType().GetField("Overall").GetValue(r);
        int asIs = (int)r.GetType().GetField("AsIs").GetValue(r);
        var d = Il2CppCMS.Core.Car.CarLoaderExtension.GetCarValueData(cl, -1f);
        MelonLoader.MelonLogger.Msg($"[cmp] {cl.gameObject.name} {l.Archetype} L{l.ArchetypeLevel} actual={l.ActualCondition:P0} | REAL mech={sum / Math.Max(1, n):P0} body={body / Math.Max(1, bp.Count):P0} interior={Il2CppCMS.Core.Car.CarLoaderExtension.GetInteriorAverageCondition(cl):P0} tires={tires}parts21-25%={flaws} hidden={l.HiddenFlaws} | EST overall={est:P0} asIs=${asIs} | GAME value=${d.CarValue}");
    }
};
var queue = new System.Collections.Generic.Queue<(string id, CMS2026_OXL.SellerArchetype arch, int level)>(cars);
Action next = null;
next = () =>
{
    if (queue.Count == 0) { MelonLoader.MelonLogger.Msg("[spawn] all done"); return; }
    var c = queue.Dequeue();
    var e = System.Linq.Enumerable.FirstOrDefault(CMS2026_OXL.MarketCatalog.In(CMS2026_OXL.MarketCategory.Cars), x => x.CarId == c.id);
    if (e == null) { MelonLoader.MelonLogger.Msg($"[spawn] {c.id} not in catalog"); next(); return; }
    float apparent = (float)call("RollApparent", new object[] { c.arch, c.level, rng });
    float honesty = (float)call("RollHonesty", new object[] { c.arch, c.level, rng });
    float actual = UnityEngine.Mathf.Clamp(apparent * honesty + (float)(rng.NextDouble() * 0.06 - 0.03), 0.02f, 0.97f);
    var faults = (CMS2026_OXL.FaultFlags)call("RollFaults", new object[] { c.arch, c.level, actual, rng });
    float body = (float)call("RollBodyCondition", new object[] { c.arch, c.level, actual, rng });
    int year = rng.Next(e.YearMin, e.YearMax + 1);
    var l = new CMS2026_OXL.CarListing { Make = e.Make, Model = e.Model, Year = year, InternalId = c.id + "_" + rng.Next(1000, 9999), CarConfig = e.Version, Archetype = c.arch, ArchetypeLevel = c.level, ApparentCondition = apparent, ActualCondition = actual, BodyCondition = body, Faults = faults, HiddenFlaws = CMS2026_OXL.GameBridge.RollHiddenFlaws(c.arch, c.level, rng), Mileage = UnityEngine.Mathf.Max(500, UnityEngine.Mathf.RoundToInt(UnityEngine.Mathf.Lerp(180000, 4000, actual))), Registration = "OXL " + rng.Next(1000, 9999), Color = e.Colors.Length > 0 ? e.Colors[rng.Next(e.Colors.Length)] : "white", Price = 10000 };
    MelonLoader.MelonLogger.Msg($"[spawn] {e.Make} {e.Model} {year} {c.arch} L{c.level} apparent={apparent:P0} actual={actual:P0} body={body:P0} faults={faults} hidden={l.HiddenFlaws}");
    var before = used();
    CMS2026_OXL.GameBridge.SpawnCar(l, r => { MelonLoader.MelonLogger.Msg($"[spawn] {c.id} -> {r}"); if (r == CMS2026_OXL.GameBridge.SpawnResult.Success) compare(l, before); next(); });
};
next();
Print($"[spawn] started {cars.Length} cars");
