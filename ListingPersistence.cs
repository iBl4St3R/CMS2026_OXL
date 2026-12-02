// ListingPersistence.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CMS2026_OXL
{
    public static class ListingPersistence
    {
        // Plik bieżącego zapisu gry (OXLSaveSlot, site.md 17); null, gdy slot jeszcze nieznany.
        private static string SavePath => OXLSaveSlot.PathOf("listings.dat");

        // ═════════════════════════════════════════════════════════════════════
        //  SAVE
        // ═════════════════════════════════════════════════════════════════════

        public static void Save(List<CarListing> listings, float gameTime, double gameTimeOrigin)
        {
            if (SavePath == null) return;   // slot zapisu jeszcze nieznany: nie pisać do cudzego zapisu
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("# OXL listings snapshot — do not edit manually");
                sb.AppendLine($"# game_time = {gameTime:F1}");
                sb.AppendLine($"# count = {listings.Count}");
                sb.AppendLine();

                int saved = 0;
                foreach (var l in listings)
                {
                    float remaining = l.ExpiresAt - gameTime;
                    if (remaining <= 0f) continue;

                    sb.AppendLine("[listing]");
                    sb.AppendLine($"make={l.Make}");
                    sb.AppendLine($"model={l.Model}");
                    sb.AppendLine($"year={l.Year}");
                    sb.AppendLine($"color={l.Color}");
                    sb.AppendLine($"color_index={l.ColorIndex}");
                    sb.AppendLine($"registration={l.Registration}");
                    sb.AppendLine($"internal_id={l.InternalId}");
                    sb.AppendLine($"car_config={l.CarConfig}");
                    sb.AppendLine($"price={l.Price}");
                    sb.AppendLine($"fair_value={l.FairValue}");
                    // float z InvariantCulture — bezpieczne na każdej lokalizacji
                    sb.AppendLine($"apparent={l.ApparentCondition.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)}");
                    sb.AppendLine($"actual={l.ActualCondition.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)}");
                    sb.AppendLine($"body={l.BodyCondition.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)}");
                    sb.AppendLine($"archetype={l.Archetype}");
                    sb.AppendLine($"archetype_level={l.ArchetypeLevel}");
                    sb.AppendLine($"faults={(int)l.Faults}");
                    sb.AppendLine($"hidden_flaws={l.HiddenFlaws}");
                    if (l.Haggled) sb.AppendLine("haggled=1");
                    sb.AppendLine($"mileage={l.Mileage}");
                    sb.AppendLine($"location={l.Location}");
                    sb.AppendLine($"delivery_hours={l.DeliveryHours}");
                    sb.AppendLine($"seller_rating={l.SellerRating.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}");
                    sb.AppendLine($"fake_color={l.FakeColor}");
                    sb.AppendLine($"fake_engine={l.FakeEngine}");
                    sb.AppendLine($"fake_version={l.FakeVersion}");
                    sb.AppendLine($"fake_hp_mult={l.FakeHpMult.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}");
                    double absoluteExpiry = gameTimeOrigin + l.ExpiresAt;
                    sb.AppendLine($"expires_abs={absoluteExpiry.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}");

                    sb.AppendLine($"seller_nick={l.SellerNick ?? ""}");
                    sb.AppendLine($"avatar_path={l.AvatarPath ?? ""}");

                    // Nota Base64 — unika problemów ze znakami specjalnymi i nowymi liniami
                    sb.AppendLine($"seller_note_b64={Convert.ToBase64String(Encoding.UTF8.GetBytes(l.SellerNote ?? ""))}");
                    // PhotoFiles — każdy na osobnej linii, bez trim przy odczycie
                    sb.AppendLine($"photo_count={l.PhotoFiles.Count}");
                    for (int i = 0; i < l.PhotoFiles.Count; i++)
                        sb.AppendLine($"photo_{i}={l.PhotoFiles[i]}");

                    sb.AppendLine();
                    saved++;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                File.WriteAllText(SavePath, sb.ToString(), Encoding.UTF8);
                OXLPlugin.Log.Msg($"[OXL:PERSIST] Saved {saved} listings.");
            }
            catch (Exception ex)
            {
                OXLPlugin.Log.Msg($"[OXL:PERSIST] Save error: {ex.Message}");
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  LOAD
        // ═════════════════════════════════════════════════════════════════════

        public static List<(CarListing listing, double remaining)> LoadRaw()
        {
            var result = new List<(CarListing, double)>();
            if (!File.Exists(SavePath)) return result;

            try
            {
                ParseFile(out var pairs);
                result = pairs;
                OXLPlugin.Log.Msg($"[OXL:PERSIST] LoadRaw: {result.Count} listings queued.");
            }
            catch (Exception ex)
            {
                OXLPlugin.Log.Msg($"[OXL:PERSIST] LoadRaw error: {ex.Message}");
            }
            return result;
        }





        //public static List<CarListing> Load(float currentGameTime)
        //{
        //    var result = new List<CarListing>();
        //    if (!File.Exists(SavePath))
        //    {
        //        OXLPlugin.Log.Msg("[OXL:PERSIST] No listings.dat — starting fresh.");
        //        return result;
        //    }
        //    try
        //    {
        //        ParseFile(out var pairs);
        //        foreach (var (l, rem) in pairs)
        //        {
        //            l.ExpiresAt = currentGameTime + rem;
        //            result.Add(l);
        //        }
        //        OXLPlugin.Log.Msg($"[OXL:PERSIST] Loaded {result.Count} listings from previous session.");
        //    }
        //    catch (Exception ex)
        //    {
        //        OXLPlugin.Log.Msg($"[OXL:PERSIST] Load error: {ex.Message}");
        //    }
        //    return result;
        //}

        private static void ParseFile(out List<(CarListing listing, double remaining)> result)
        {
            result = new List<(CarListing, double)>();
            var lines = File.ReadAllLines(SavePath, Encoding.UTF8);
            CarListing current = null;
            int photoCount = 0, photosRead = 0;
            double remaining = 0.0;

            foreach (var rawLine in lines)
            {
                string line = rawLine.TrimEnd();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (line == "[listing]")
                {
                    CommitRaw(result, current, remaining);
                    current = new CarListing();
                    photoCount = 0; photosRead = 0; remaining = 0f;
                    continue;
                }
                if (current == null) continue;

                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1);

                switch (key)
                {
                    case "make": current.Make = val.Trim(); break;
                    case "model": current.Model = val.Trim(); break;
                    case "year": TrySetInt(val, v => current.Year = v); break;
                    case "color": current.Color = val.Trim(); break;
                    case "color_index": TrySetInt(val, v => current.ColorIndex = v); break;
                    case "registration": current.Registration = val.Trim(); break;
                    case "image_folder": break;   // stare ogłoszenia (paczki 2026): pole pomijane
                    case "internal_id": current.InternalId = val.Trim(); break;
                    case "car_config": TrySetInt(val, v => current.CarConfig = v); break;
                    case "price": TrySetInt(val, v => current.Price = v); break;
                    case "fair_value": TrySetInt(val, v => current.FairValue = v); break;
                    case "apparent": TrySetFloat(val, v => current.ApparentCondition = v); break;
                    case "actual": TrySetFloat(val, v => current.ActualCondition = v); break;
                    case "body": TrySetFloat(val, v => current.BodyCondition = v); break;
                    case "archetype":
                        if (Enum.TryParse(val.Trim(), out SellerArchetype arch))
                            current.Archetype = arch;
                        break;
                    case "archetype_level": TrySetInt(val, v => current.ArchetypeLevel = v); break;
                    case "faults": TrySetInt(val, v => current.Faults = (FaultFlags)v); break;
                    case "hidden_flaws": TrySetInt(val, v => current.HiddenFlaws = v); break;
                    case "haggled": current.Haggled = val.Trim() == "1"; break;
                    case "mileage": TrySetInt(val, v => current.Mileage = v); break;
                    case "location": current.Location = val.Trim(); break;
                    case "delivery_hours": TrySetInt(val, v => current.DeliveryHours = v); break;
                    case "seller_rating": TrySetFloat(val, v => current.SellerRating = v); break;
                    case "fake_color": current.FakeColor = val.Trim(); break;
                    case "fake_engine": current.FakeEngine = val.Trim(); break;
                    case "fake_version": current.FakeVersion = val.Trim(); break;
                    case "fake_hp_mult": TrySetFloat(val, v => current.FakeHpMult = v); break;
                    case "expires_abs": TrySetDouble(val, v => remaining = v); break;
                    case "seller_nick": current.SellerNick = val.Trim(); break;
                    case "avatar_path": current.AvatarPath = val; break;
                    case "seller_note_b64":
                        try { current.SellerNote = Encoding.UTF8.GetString(Convert.FromBase64String(val.Trim())); }
                        catch { current.SellerNote = ""; }
                        break;
                    case "photo_count":
                        TrySetInt(val, v => { photoCount = v; current.PhotoFiles = new List<string>(v); });
                        break;
                    default:
                        if (key.StartsWith("photo_") && photosRead < photoCount)
                        { current.PhotoFiles.Add(val); photosRead++; }
                        break;
                }
            }
            CommitRaw(result, current, remaining);
        }


        private static void TrySetDouble(string val, Action<double> set)
        {
            if (double.TryParse(val.Trim(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out double v)) set(v);
        }

        private static void CommitRaw(List<(CarListing, double)> list, CarListing l, double remaining)
        {
            // Odrzuć uszkodzone rekordy — listing musi mieć przynajmniej make i remaining > 0
            if (l == null || remaining <= 0f) return;
            if (string.IsNullOrEmpty(l.Make)) return;   // ← ochrona przed pustymi rekordami
            if (l.PhotoFiles == null) l.PhotoFiles = new List<string>();
            list.Add((l, remaining));
        }


        public static void Delete()
        {
            try { if (File.Exists(SavePath)) File.Delete(SavePath); }
            catch { }
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static void CommitListing(List<CarListing> list, CarListing l,
                                          float remaining, float gameTime)
        {
            if (l == null || remaining <= 0f) return;
            l.ExpiresAt = gameTime + remaining;
            list.Add(l);
        }

        private static void TrySetInt(string val, Action<int> set)
        {
            if (int.TryParse(val.Trim(), out int v)) set(v);
        }

        private static void TrySetFloat(string val, Action<float> set)
        {
            if (float.TryParse(val.Trim(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out float v)) set(v);
        }
    }
}