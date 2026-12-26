// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Terjemahan dari file teks Lang/id.txt di samping exe. Aset asli tidak diubah; baris yang tidak ada tetap bahasa Inggris.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Reflection; using UnityEngine;
public static class PortLang
{
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    public static bool Id = true; static bool read; static readonly Dictionary<string, string> data = new Dictionary<string, string>(), ui = new Dictionary<string, string>(); 
    public static string P(string en, string id) { return Id ? id : en; }
    static void Read()
    {
        if (read) return; read = true; string f = Path.Combine(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Application.dataPath)), "Lang"), "id.txt"); if (!File.Exists(f)) { Debug.LogWarning("Tidak ada " + f); return; }
        foreach (string raw in File.ReadAllLines(f, System.Text.Encoding.UTF8))
        {
            if (raw.Length == 0 || raw[0] == ';') continue; int q = raw.IndexOf('='); while (q > 0 && raw[q - 1] == '\\') q = raw.IndexOf('=', q + 1); if (q < 1) continue;
            string k = raw.Substring(0, q).Replace("\\=", "="), v = raw.Substring(q + 1).Replace("\\n", "\n");
            if (k.StartsWith("ui/")) ui[k.Substring(3).Replace("\\n", "\n")] = v; else if (k.StartsWith("fmt/")) AddPat(k.Substring(4), v); else data[k] = v;
        }
        pats.Sort(delegate(Pat x, Pat y) { return y.size - x.size; });      // pola paling khas dicoba lebih dulu
    }
    // Dipanggil setelah GameDataLoader selesai membaca data.
    public static void Apply(GameDataLoader d)
    {
        try { PortLoot.Index(d); } catch (Exception e) { Debug.LogWarning("PortLoot.Index: " + e); }
        PortWin.Early1(); en.Clear(); if (!Id) return; Read(); int n = 0; Hashtable h = (Hashtable)typeof(GameDataLoader).GetField("htData", BF).GetValue(d);
        MethodInfo split = typeof(GameDataLoader).GetMethod("splitText", BF);
        foreach (KeyValuePair<string, string> p in data)
        {
            string[] k = p.Key.Split('/'); object o = k.Length == 3 ? h[k[1]] : null; FieldInfo f = o != null && o.GetType().Name == k[0] ? o.GetType().GetField(k[2], BF) : null; if (f == null) { Debug.LogWarning("Lang: kunci tidak dikenal " + p.Key); continue; }
            if (f.FieldType == typeof(string)) { if (k[2] == "name") en[k[1]] = (string)f.GetValue(o); f.SetValue(o, p.Value); }
            else { TextData t = new TextData(); object[] a = { 60, p.Value, 0 }; t.txt = (string)split.Invoke(d, a); t.numLines = (int)a[2]; f.SetValue(o, t); }
            n++;
        }
        Debug.Log("Lang: " + n + " dari " + data.Count + " teks data diterapkan");
    }
    // ---- nama asli untuk logika ----
    // Game dan port mengenali beberapa benda/keahlian dari namanya (obor, alat pancing, rune, keluarga keahlian). Nama asli disimpan supaya terjemahan tidak merusaknya.
    static readonly Dictionary<string, string> en = new Dictionary<string, string>();
    static string EnOf(string id, string now) { int q = id != null ? id.IndexOf('~') : -1; string v; return id != null && en.TryGetValue(q > 0 ? id.Substring(0, q) : id, out v) ? v : now; }
    public static string En(Item i) { return EnOf(i.id, i.name); }
    public static string En(Ability a) { return EnOf(a.id, a.name); }
    // Nama keahlian tanpa kata depannya, untuk kotak sempit di pohon keahlian.
    public static string Short(Ability a) { string n = a.name; foreach (string k in new string[] { "Panggil ", "Memanggil ", "Oleskan " }) if (n.StartsWith(k)) n = n.Substring(k.Length); return n; }
    public static bool IsTorch(Item i) { return En(i).Contains("Torch"); }
    public static bool IsFishingPole(Item i) { return En(i).Contains("Fishing Pole"); }

    // ---- teks antarmuka ----
    // Pengganti GUIText.text = s di seluruh game.
    public static void SetText(GUIText t, string s) { t.text = T(s); }
    // Dipasang di awal GameDataLoader.splitText: kalimat utuh diterjemahkan sebelum dipotong menjadi baris.
    public static string Split(string s) { PortWin.Early1(); return T(s); }
    public static string T(string s) { if (!Id || s == null || s.Length < 2) return s; string v; if (cache.TryGetValue(s, out v)) return v; Read(); v = ui.Count == 0 ? s : Ui(s); if (cache.Count > 4000) cache.Clear(); cache[s] = v; return v; }
    static readonly Dictionary<string, string> cache = new Dictionary<string, string>();
    // Tulisan yang sudah tertanam di scene (mis. "loading...").
    public static void Scene() { if (!Id) return; foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(GUIText))) { GUIText t = (GUIText)o; string v = T(t.text); if (v != t.text) t.text = v; } }
    static bool Letters(string s) { int n = 0; foreach (char c in s) if (char.IsLetter(c) && ++n > 1) return true; return false; }
    static string Ui(string s)
    {
        if (!Letters(s)) return s; string v; if (ui.TryGetValue(s, out v)) return v; if (s.IndexOf('\n') < 0) return Line(s, 0);
        string w = s.Trim(); if (w.Length < s.Length && ui.TryGetValue(w, out v)) return s.Substring(0, s.IndexOf(w)) + v + s.Substring(s.IndexOf(w) + w.Length);
        string[] l = s.Split('\n'); for (int i = 0; i < l.Length; i++) l[i] = Line(l[i], 0); return string.Join("\n", l);
    }
    static string Line(string s, int depth)
    {
        string c = s.Trim(' ', '\r'), v; if (c.Length < 2 || !Letters(c)) return s;
        if (!ui.TryGetValue(c, out v)) { v = Match(c, depth); if (v == null) { if (depth == 0) Miss(c); return s; } }
        int a = s.IndexOf(c); return s.Substring(0, a) + v + s.Substring(a + c.Length);
    }
    // Pola "You receive {0} gold.": bagian tetap dicocokkan berurutan, isi {n} diterjemahkan lagi bila dikenal.
    class Pat { public string[] lit; public int[] at; public string to; public int size; }
    static readonly List<Pat> pats = new List<Pat>();
    static void AddPat(string k, string v)
    {
        Pat p = new Pat(); List<string> l = new List<string>(); List<int> a = new List<int>(); int i = 0, from = 0;
        while ((i = k.IndexOf('{', from)) >= 0 && i + 2 < k.Length && k[i + 2] == '}') { l.Add(k.Substring(from, i - from)); a.Add(k[i + 1] - '0'); from = i + 3; }
        l.Add(k.Substring(from)); p.lit = l.ToArray(); p.at = a.ToArray(); p.to = v; foreach (string x in l) p.size += x.Length; if (a.Count > 0 && p.size > 0) pats.Add(p);
    }
    static string Match(string s, int depth)
    {
        if (depth > 2) return null; string[] got = new string[10];
        foreach (Pat p in pats)
        {
            int n = p.at.Length, pos = p.lit[0].Length; if (s.Length < p.size || string.CompareOrdinal(s, 0, p.lit[0], 0, pos) != 0) continue; bool ok = true;
            for (int i = 0; i < n && ok; i++)
            {
                string next = p.lit[i + 1]; int end = i == n - 1 ? s.Length - next.Length : next == "" ? -1 : s.IndexOf(next, pos, StringComparison.Ordinal);
                if (end < pos || i == n - 1 && string.CompareOrdinal(s, end, next, 0, next.Length) != 0) { ok = false; break; }
                got[p.at[i]] = s.Substring(pos, end - pos); pos = end + next.Length;
            }
            if (!ok) continue; System.Text.StringBuilder b = new System.Text.StringBuilder(); string t = p.to;
            for (int i = 0; i < t.Length; i++) if (t[i] == '{' && i + 2 < t.Length && t[i + 2] == '}' && t[i + 1] >= '0' && t[i + 1] <= '9') { b.Append(Line(got[t[i + 1] - '0'] ?? "", depth + 1)); i += 2; } else b.Append(t[i]);
            return b.ToString();
        }
        return null;
    }
    // Untuk pengujian: bila Lang/catat.txt ada, teks yang tidak punya terjemahan ditulis ke Lang/belum.txt.
    static int note = -1; static readonly Dictionary<string, bool> missed = new Dictionary<string, bool>();
    static void Miss(string s) { if (note < 0) note = File.Exists(Dir("catat.txt")) ? 1 : 0; if (note == 0 || missed.ContainsKey(s)) return; missed[s] = true; File.AppendAllText(Dir("belum.txt"), s + "\n"); }

    // ---- gambar yang memuat tulisan (ikon tab, teks tempur, peta) ----
    static string Dir(string f) { return Path.Combine(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Application.dataPath)), "Lang"), f); }
    static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>();
    public static UnityEngine.Object Tex(string path)
    {
        UnityEngine.Object o = Resources.Load(path); PortWin.Early1(); Texture2D a = o as Texture2D, b; if (!Id || a == null) return o; if (texs.TryGetValue(path, out b) && b != null) return b;
        string f = Dir("tex/" + path.Substring(path.LastIndexOf('/') + 1) + ".png"); if (!File.Exists(f)) return o;
        try { b = new Texture2D(2, 2, TextureFormat.ARGB32, a.mipmapCount > 1); if (!b.LoadImage(File.ReadAllBytes(f)) || b.width != a.width || b.height != a.height) { Debug.LogWarning("Lang: gambar tidak cocok " + f); return o; } }
        catch (Exception e) { Debug.LogWarning("Lang: " + f + ": " + e.Message); return o; }
        b.name = a.name; b.filterMode = a.filterMode; b.wrapMode = a.wrapMode; b.anisoLevel = a.anisoLevel; UnityEngine.Object.DontDestroyOnLoad(b); texs[path] = b; return b;
    }
}
