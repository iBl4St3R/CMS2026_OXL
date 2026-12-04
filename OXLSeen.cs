using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BlastCoreOS;
using CMS2026UITKFramework;

namespace CMS2026_OXL
{
    /// <summary>
    /// Znaczek "NEW" na ogłoszeniach, których gracz jeszcze nie widział (pomysł użytkownika 2026-12-02, site.md 20).
    /// "Widział" = miniatura albo wiersz listy był na ekranie (wystarczy przewinąć obok), albo gracz otworzył ogłoszenie.
    /// Znaczek zostaje do następnego zbudowania strony, więc gracz zdąży go zauważyć; po odświeżeniu znika z tego, co już przewinął.
    /// Stan per zapis gry: seen.dat w katalogu zapisu (OXLSaveSlot), jedna linia na klucz ("car:ID" / "item:ID"), tylko aktywne ogłoszenia.
    /// Brak pliku (pierwsze uruchomienie tej wersji, stary zapis) = wszystko, co już wisi, liczy się jako widziane: bez zalewu "NEW".
    /// </summary>
    public static class OXLSeen
    {
        private static readonly HashSet<string> _seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static string _loadedPath;
        private static bool _baselinePending, _dirty;
        private static float _saveAt;

        // Co strona narysowała (per okno przeglądarki): klucz i pionowy zakres w treści strony; sprawdzane co klatkę z przewinięciem.
        // Root = tło strony OXL: przeglądarka czyści warstwę treści przy przejściu na inny adres, wtedy tło traci rodzica i okno przestaje się liczyć
        // (przewinięcie jest wspólne dla okna, inna strona nie może "oglądać" ogłoszeń OXL).
        private sealed class Shown { public BlastCoreWebPageContext Ctx; public object Root; public List<(string key, float top, float bottom)> Items = new List<(string, float, float)>(); public float PrevScroll = float.NaN; }
        private static readonly Dictionary<UIPanel, Shown> _shown = new Dictionary<UIPanel, Shown>();
        private static PropertyInfo _parentProp;

        public static string CarKey(string internalId) => "car:" + internalId;
        public static string ItemKey(string id) => "item:" + id;

        /// <summary>Na początku budowania strony OXL: wczytuje stan zapisu i czyści listę narysowanych ogłoszeń tego okna.</summary>
        public static void BeginPage(UIPanel panel, BlastCoreWebPageContext ctx, object root)
        {
            EnsureLoaded();
            _shown[panel] = new Shown { Ctx = ctx, Root = root };
        }

        /// <summary>Wyjście z garażu (przed OXLSaveSlot.Reset): dopisać zaległy stan do bieżącego zapisu i puścić referencje do okien przeglądarki.</summary>
        public static void Leave()
        {
            if (_dirty) Save();
            _shown.Clear();
        }

        /// <summary>Czy pokazać "NEW". Slot zapisu nieznany = bez znaczków (nie ma też ogłoszeń).</summary>
        public static bool IsNew(string key) => _loadedPath != null && !string.IsNullOrEmpty(key) && !_seen.Contains(key);

        /// <summary>Wiersz albo karta narysowana w treści strony (top/bottom w jednostkach ctx.Height, od góry treści).</summary>
        public static void Register(UIPanel panel, string key, float top, float bottom)
        {
            if (_loadedPath == null || string.IsNullOrEmpty(key) || _seen.Contains(key)) return;
            if (_shown.TryGetValue(panel, out var s)) s.Items.Add((key, top, bottom));
        }

        /// <summary>Gracz otworzył ogłoszenie albo przewinął obok niego.</summary>
        public static void Mark(string key)
        {
            if (_loadedPath == null || string.IsNullOrEmpty(key)) return;
            if (_seen.Add(key)) _dirty = true;
        }

        /// <summary>Raz na klatkę z OXLPlugin.OnUpdate: co przejechało przez okno od poprzedniej klatki, jest widziane; zapis co 2 s, gdy coś doszło.</summary>
        public static void Tick()
        {
            if (_shown.Count > 0)
            {
                List<UIPanel> dead = null;
                foreach (var kv in _shown)
                {
                    var s = kv.Value;
                    if (s.Items.Count == 0) continue;
                    float scroll;
                    try
                    {
                        if (!Attached(s.Root)) { (dead ??= new List<UIPanel>()).Add(kv.Key); continue; }   // gracz poszedł na inny adres
                        try { scroll = ReadScroll(s.Ctx); }
                        catch (MissingFieldException) { scroll = 0f; }   // BlastCoreOS 0.2.1: bez GetScroll, liczy się to, co mieści się w oknie od góry
                    }
                    catch (Exception) { (dead ??= new List<UIPanel>()).Add(kv.Key); continue; }   // okno zamknięte albo strona zniszczona
                    // Zakres przejechany od poprzedniej klatki: szybkie przewinięcie też liczy wiersze "po drodze" (użytkownik: przewinął = widział).
                    float from = float.IsNaN(s.PrevScroll) ? scroll : Math.Min(s.PrevScroll, scroll);
                    float to = (float.IsNaN(s.PrevScroll) ? scroll : Math.Max(s.PrevScroll, scroll)) + s.Ctx.Height;
                    s.PrevScroll = scroll;
                    for (int i = s.Items.Count - 1; i >= 0; i--)
                    {
                        var (key, top, bottom) = s.Items[i];
                        // Widoczna co najmniej połowa wiersza/karty: sam brzeg pod krawędzią okna jeszcze nie jest "widziany".
                        float visible = Math.Min(bottom, to) - Math.Max(top, from);
                        if (visible >= (bottom - top) * 0.5f) { Mark(key); s.Items.RemoveAt(i); }
                    }
                }
                if (dead != null) foreach (var p in dead) _shown.Remove(p);
            }
            if (_dirty && UnityEngine.Time.unscaledTime >= _saveAt) { _saveAt = UnityEngine.Time.unscaledTime + 2f; Save(); }
        }

        // Osobna metoda: brak pola GetScroll w starej DLL (BlastCoreOS 0.2.1) rzuca MissingFieldException przy kompilacji JIT tej metody,
        // więc łapie go wołający (Tick), a nie cała pętla.
        private static float ReadScroll(BlastCoreWebPageContext ctx) => ctx.GetScroll != null ? ctx.GetScroll() : 0f;

        // VisualElement.parent przez refleksję (typ UITK zna tylko framework). Bez właściwości zakładamy, że strona nadal jest w oknie.
        private static bool Attached(object root)
        {
            if (root == null) return false;
            _parentProp ??= UIRuntime.VisualElementType?.GetProperty("parent");
            return _parentProp == null || _parentProp.GetValue(root) != null;
        }

        private static void EnsureLoaded()
        {
            string path = OXLSaveSlot.PathOf("seen.dat");
            if (path == _loadedPath) { if (_baselinePending) Baseline(); return; }
            _seen.Clear(); _dirty = false; _baselinePending = false; _shown.Clear();
            _loadedPath = path;
            if (path == null) return;
            try
            {
                if (File.Exists(path)) { foreach (var line in File.ReadAllLines(path, Encoding.UTF8)) { var k = line.Trim(); if (k.Length > 0) _seen.Add(k); } }
                else { _baselinePending = true; Baseline(); }
            }
            catch (Exception ex) { OXLPlugin.Log.Warning($"[OXL:SEEN] load failed ({path}): {ex.Message}"); }
        }

        // Bez pliku: wszystko, co już jest na stronie, uznajemy za widziane. Czeka, aż ogłoszenia zapisu się wczytają (pusta lista = jeszcze raz przy następnej stronie).
        private static void Baseline()
        {
            var keys = ActiveKeys();
            if (keys.Count == 0) return;
            foreach (var k in keys) _seen.Add(k);
            _baselinePending = false; _dirty = true;
            OXLLog.Msg($"[OXL:SEEN] no seen.dat, {keys.Count} current listings marked as seen");
        }

        private static HashSet<string> ActiveKeys()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var cars = OXLWebPage.Backend?.GetActiveListings();
            if (cars != null) foreach (var c in cars) if (c != null) set.Add(CarKey(c.InternalId));
            foreach (var it in ItemListingSystem.Active) if (it != null) set.Add(ItemKey(it.Id));
            return set;
        }

        // Zapis tylko kluczy aktywnych ogłoszeń: zniknięte ogłoszenia nie wracają, plik nie rośnie bez końca.
        private static void Save()
        {
            _dirty = false;
            if (_loadedPath == null || _loadedPath != OXLSaveSlot.PathOf("seen.dat")) return;
            try
            {
                var active = ActiveKeys();
                if (active.Count > 0) _seen.RemoveWhere(k => !active.Contains(k));
                File.WriteAllLines(_loadedPath, _seen.OrderBy(k => k, StringComparer.Ordinal), Encoding.UTF8);
            }
            catch (Exception ex) { OXLPlugin.Log.Warning($"[OXL:SEEN] save failed ({_loadedPath}): {ex.Message}"); }
        }
    }
}
