// try_spawnfixed (G94): stawia auta o zadanym stanie (Honest L3, stan części blisko podanego), bez płacenia. Zmienia stan gry (parking).
// Do pomiaru ekonomii: potem probe_carvalue.cs. Lista (CarId, stan) niżej.
var cars = new (string id, float cond)[] { ("car_boltnevada", 0.25f), ("car_boltnevada", 0.65f), ("car_mayenm5", 0.25f), ("car_mayenm5", 0.65f), ("car_katagiritamagobp", 0.25f), ("car_katagiritamagobp", 0.65f) };
CMS2026_OXL.MarketCatalog.EnsureBuilt();
var rng = new System.Random();
var queue = new System.Collections.Generic.Queue<(string id, float cond)>(cars);
Action next = null;
next = () =>
{
    if (queue.Count == 0) { MelonLoader.MelonLogger.Msg("[spawn] all done"); return; }
    var c = queue.Dequeue();
    var e = System.Linq.Enumerable.FirstOrDefault(CMS2026_OXL.MarketCatalog.In(CMS2026_OXL.MarketCategory.Cars), x => x.CarId == c.id);
    if (e == null) { MelonLoader.MelonLogger.Msg($"[spawn] {c.id} not in catalog"); next(); return; }
    int year = rng.Next(e.YearMin, e.YearMax + 1);
    var l = new CMS2026_OXL.CarListing { Make = e.Make, Model = e.Model, Year = year, InternalId = c.id + "_" + rng.Next(1000, 9999), CarConfig = e.Version, Archetype = CMS2026_OXL.SellerArchetype.Honest, ArchetypeLevel = 3, ApparentCondition = c.cond, ActualCondition = c.cond, BodyCondition = c.cond, Faults = CMS2026_OXL.FaultFlags.None, Mileage = 100000, Registration = "OXL " + rng.Next(1000, 9999), Color = e.Colors.Length > 0 ? e.Colors[0] : "white" };
    MelonLoader.MelonLogger.Msg($"[spawn] {e.Make} {e.Model} {year} cond={c.cond:P0}");
    CMS2026_OXL.GameBridge.SpawnCar(l, r => { MelonLoader.MelonLogger.Msg($"[spawn] {c.id} -> {r}"); next(); });
};
next();
Print($"[spawn] started {cars.Length} cars");
