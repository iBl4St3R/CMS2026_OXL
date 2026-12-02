// CarDebugReport.cs: tabela "Show car details" (zakładka Debug w oxl.com/settings, użytkownik 2026-12-01).
// Stan każdej części losuje się dopiero przy dostawie (GameBridge.ApplyWear i ścieżki archetypów), a listy części wersji auta
// nie da się wziąć z gry przed spawnem. Dlatego tabela pokazuje PRZYBLIŻONY stan układów: średnie z tych samych wzorów co dostawa.
// Zmiana wzorów zużycia w GameBridge = zmiana tutaj (te same współczynniki, środek widełek).

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CMS2026_OXL
{
    internal static class CarDebugReport
    {
        internal sealed class Report
        {
            public readonly List<(string name, float value)> Rows = new List<(string, float)>();
            public readonly List<string> Notes = new List<string>();
            public float Overall;
            public int NewValue, AsIs, Repaired, RepairCost, Profit;
        }

        internal static Report Build(CarListing l)
        {
            var r = new Report();
            float a = Mathf.Clamp(l.ActualCondition, 0.02f, 1f);
            var f = l.Faults;
            switch (l.Archetype)
            {
                case SellerArchetype.Honest: Honest(r, l, a); break;
                case SellerArchetype.Wrecker: Wrecker(r, l); break;
                case SellerArchetype.Scammer: Scammer(r); break;
                default: Dealer(r, l, a, f); break;
            }

            float sum = 0f;
            foreach (var row in r.Rows) sum += row.value;
            r.Overall = r.Rows.Count > 0 ? sum / r.Rows.Count : a;

            if (f != FaultFlags.None) r.Notes.Add("Faults: " + f + (l.Archetype == SellerArchetype.Honest ? " (stated in the description, priced in)" : " (hidden by the seller)"));
            if (l.HiddenFlaws > 0) r.Notes.Add($"Hidden flaws: {l.HiddenFlaws} random good parts arrive at 21 to 25% (car still drives)");
            else if (l.HiddenFlaws < 0) r.Notes.Add("Hidden flaws: rolled at delivery (listing from an older OXL version)");

            // Wycena gry (pomiar G94, Docs/Design/carPrices.md): bez naprawy AsIsValue, po naprawie ok. 74% wartości nowego,
            // koszt naprawy szacowany 0.45 x wartość nowego x (1 - stan).
            if (MarketCatalog.TryGet(GameBridge.ToGameId(l.InternalId) + "#" + l.CarConfig, out var e)) r.NewValue = Math.Max(1000, e.Price);
            if (r.NewValue > 0)
            {
                r.AsIs = Mathf.RoundToInt(ListingSystem.AsIsValue(r.NewValue, r.Overall));
                r.Repaired = Mathf.RoundToInt(r.NewValue * 0.74f);
                r.RepairCost = Mathf.RoundToInt(r.NewValue * 0.45f * (1f - r.Overall));
                r.Profit = r.Repaired - l.Price - r.RepairCost;
            }
            return r;
        }

        // GameBridge.ApplyHonestWear + HonestWearForCategory: części actual x (L1 0.75–1.10, L2 0.85–1.05, L3 0.92–1.04), świece i filtry 10–40%.
        private static void Honest(Report r, CarListing l, float a)
        {
            float k = l.ArchetypeLevel switch { 1 => 0.925f, 2 => 0.95f, _ => 0.98f };
            float m = Mathf.Min(a * k, 0.95f);
            var f = l.Faults;
            // Usterki z opisu są w aucie (GameBridge.FaultHits, od 2026-12-01): te same wartości co u Dealera; elektryka podniesiona progiem odpalania 22%.
            r.Rows.Add(("Engine", m));
            if (f.HasFlag(FaultFlags.HeadGasket)) r.Rows.Add(("Cylinder head", 0.04f));
            r.Rows.Add(("Timing", f.HasFlag(FaultFlags.TimingBelt) ? 0.06f : m));
            r.Rows.Add(("Ignition and fuel", m));
            r.Rows.Add(("Cooling", m));
            r.Rows.Add(("Electrics", f.HasFlag(FaultFlags.ElectricalFault) ? 0.24f : m));
            r.Rows.Add(("Clutch and gearbox", m));
            r.Rows.Add(("Suspension", f.HasFlag(FaultFlags.SuspensionWorn) ? 0.15f : m));
            r.Rows.Add(("Brakes", f.HasFlag(FaultFlags.BrakesGone) ? 0.10f : m));
            r.Rows.Add(("Exhaust", f.HasFlag(FaultFlags.ExhaustRusted) ? 0.09f : m));
            r.Rows.Add(("Plugs and filters", 0.25f));
            r.Rows.Add(("Tires", a * 0.55f));
            r.Rows.Add(("Rims", a * 0.725f));
            r.Rows.Add(("Body", Mathf.Min(a * 0.86f, 0.95f)));
            r.Rows.Add(("Frame", Mathf.Min(a * 0.925f, 0.95f)));
            r.Rows.Add(("Interior", Mathf.Clamp(a * 0.95f, 0.05f, 0.95f)));
            if (l.ArchetypeLevel == 1) r.Notes.Add("Good surprises: 3 to 5 parts at 70 to 85%");
            else r.Notes.Add(l.ArchetypeLevel == 2 ? "Weak spot: one system 20 to 35% worse" : "Weak spot: up to 3 parts of one system 20 to 35% worse");
        }

        // GameBridge.ApplyWear (ścieżka Dealera): mechBase = actual x 0.9, mnożniki kategorii z WearForPart, próg odpalania 40%.
        private static void Dealer(Report r, CarListing l, float a, FaultFlags f)
        {
            float m = a * 0.9f;
            float body = Mathf.Clamp(l.BodyCondition * 0.965f, 0.01f, 1f);
            r.Rows.Add(("Engine", m * 0.8f));
            if (f.HasFlag(FaultFlags.HeadGasket)) r.Rows.Add(("Cylinder head", 0.04f));
            r.Rows.Add(("Timing", f.HasFlag(FaultFlags.TimingBelt) ? 0.06f : m * 0.65f));
            r.Rows.Add(("Ignition and fuel", Mathf.Max(0.40f, m * 0.8f)));
            r.Rows.Add(("Cooling", m * 0.75f));
            r.Rows.Add(("Electrics", f.HasFlag(FaultFlags.ElectricalFault) ? 0.10f : Mathf.Max(0.40f, m * 0.8f)));
            r.Rows.Add(("Clutch and gearbox", Mathf.Max(0.40f, m * 0.65f)));
            r.Rows.Add(("Suspension", f.HasFlag(FaultFlags.SuspensionWorn) ? 0.15f : m * 0.7f));
            r.Rows.Add(("Brakes", f.HasFlag(FaultFlags.BrakesGone) ? 0.10f : m * 0.7f));
            r.Rows.Add(("Exhaust", f.HasFlag(FaultFlags.ExhaustRusted) ? 0.09f : m * 0.65f));
            r.Rows.Add(("Plugs and filters", 0.25f));
            r.Rows.Add(("Tires", m * 0.55f));
            r.Rows.Add(("Rims", m * 0.725f));
            r.Rows.Add(("Body", body * 0.9f));
            r.Rows.Add(("Frame", Mathf.Clamp(m * 0.70f, 0.10f, 0.65f)));
            r.Rows.Add(("Interior", Mathf.Clamp(body + 0.125f, 0.10f, 0.95f)));
        }

        // GameBridge.ApplyWreckerWear: stan z ogłoszenia nie ma znaczenia, części wg poziomu, karoseria 1–30%.
        private static void Wrecker(Report r, CarListing l)
        {
            float m = l.ArchetypeLevel switch { 1 => 0.375f, 2 => 0.325f, _ => 0.225f };
            foreach (var n in new[] { "Engine", "Timing", "Ignition and fuel", "Cooling", "Electrics", "Clutch and gearbox", "Suspension", "Brakes", "Exhaust", "Plugs and filters" }) r.Rows.Add((n, m));
            r.Rows.Add(("Tires", 0.15f));
            r.Rows.Add(("Rims", 0.20f));
            r.Rows.Add(("Body", 0.155f));
            r.Rows.Add(("Frame", l.ArchetypeLevel == 3 ? 0.19f : 0.15f));
            r.Rows.Add(("Interior", 0.175f));
            r.Notes.Add("Does not start.");
            if (l.ArchetypeLevel == 1) r.Notes.Add("Barn find: 3 to 5 big parts at 55 to 80%");
        }

        // GameBridge.ApplyScammerWear: gra rozbiera auto (SalvageCar, brak części), reszta 2%, płyny spuszczone.
        private static void Scammer(Report r)
        {
            foreach (var n in new[] { "Engine", "Timing", "Ignition and fuel", "Cooling", "Electrics", "Clutch and gearbox", "Suspension", "Brakes", "Exhaust", "Plugs and filters", "Tires", "Rims", "Body", "Frame" }) r.Rows.Add((n, 0.02f));
            r.Rows.Add(("Interior", 0.06f));
            r.Notes.Add("Scam: the game strips the car on delivery (missing parts), fluids drained. Photos and description are lies.");
        }
    }
}
