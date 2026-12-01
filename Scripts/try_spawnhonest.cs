// try_spawnhonest (G92): stawia na parkingu auta jak z ogłoszenia Honest L1 (losowanie stanu i usterek tymi samymi metodami co generator), bez płacenia.
// Zmienia stan gry (parking). Lista aut niżej: CarId z MarketCatalog, po kolei, każde po zakończeniu poprzedniego.
var cars = new[] { "car_katagiritamagobp", "car_katagiritamagobp", "car_mayenm5", "car_mayenm5" };
var arch = CMS2026_OXL.SellerArchetype.Honest;
int level = 1;
CMS2026_OXL.MarketCatalog.EnsureBuilt();
var rng = new System.Random();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var t = typeof(CMS2026_OXL.ListingSystem);
Func<string, object[], object> call = (name, args) => t.GetMethod(name, flags).Invoke(null, args);
var queue = new System.Collections.Generic.Queue<string>(cars);
Action next = null;
next = () =>
{
    if (queue.Count == 0) { MelonLoader.MelonLogger.Msg("[spawn] all done"); return; }
    string carId = queue.Dequeue();
    var e = System.Linq.Enumerable.FirstOrDefault(CMS2026_OXL.MarketCatalog.In(CMS2026_OXL.MarketCategory.Cars), x => x.CarId == carId);
    if (e == null) { MelonLoader.MelonLogger.Msg($"[spawn] {carId} not in catalog"); next(); return; }
    float apparent = (float)call("RollApparent", new object[] { arch, level, rng });
    float honesty = (float)call("RollHonesty", new object[] { arch, level, rng });
    float actual = UnityEngine.Mathf.Clamp(apparent * honesty + (float)(rng.NextDouble() * 0.06 - 0.03), 0.02f, 0.97f);
    var faults = (CMS2026_OXL.FaultFlags)call("RollFaults", new object[] { arch, level, actual, rng });
    float body = (float)call("RollBodyCondition", new object[] { arch, level, actual, rng });
    int year = rng.Next(e.YearMin, e.YearMax + 1);
    var l = new CMS2026_OXL.CarListing { Make = e.Make, Model = e.Model, Year = year, InternalId = carId + "_" + rng.Next(1000, 9999), CarConfig = e.Version, Archetype = arch, ArchetypeLevel = level, ApparentCondition = apparent, ActualCondition = actual, BodyCondition = body, Faults = faults, Mileage = UnityEngine.Mathf.Max(500, UnityEngine.Mathf.RoundToInt(UnityEngine.Mathf.Lerp(180000, 4000, actual))), Registration = "OXL " + rng.Next(1000, 9999), Color = e.Colors.Length > 0 ? e.Colors[rng.Next(e.Colors.Length)] : "white" };
    MelonLoader.MelonLogger.Msg($"[spawn] {e.Make} {e.Model} {year} {arch} L{level} apparent={apparent:P0} actual={actual:P0} body={body:P0} faults={faults}");
    CMS2026_OXL.GameBridge.SpawnCar(l, r => { MelonLoader.MelonLogger.Msg($"[spawn] {carId} -> {r}"); next(); });
};
next();
Print($"[spawn] started {cars.Length} cars");
