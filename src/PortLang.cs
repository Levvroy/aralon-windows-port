// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Terjemahan dari file teks Lang/id.txt di samping exe. Aset asli tidak diubah; baris yang tidak ada tetap bahasa Inggris.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Reflection; using UnityEngine;
public static class PortLang
{
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    public static bool Id = true; static bool read; static readonly Dictionary<string, string> data = new Dictionary<string, string>(), ui = new Dictionary<string, string>(), mid = new Dictionary<string, string>(); static readonly List<KeyValuePair<string, string>> pre = new List<KeyValuePair<string, string>>();
    public static string P(string en, string id) { return Id ? id : en; }
    static void Read()
    {
        if (read) return; read = true; string f = Path.Combine(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Application.dataPath)), "Lang"), "id.txt"); if (!File.Exists(f)) { Debug.LogWarning("Tidak ada " + f); return; }
        foreach (string raw in File.ReadAllLines(f, System.Text.Encoding.UTF8))
        {
            if (raw.Length == 0 || raw[0] == ';') continue; int q = raw.IndexOf('='); if (q < 1) continue; string k = raw.Substring(0, q), v = raw.Substring(q + 1).Replace("\\n", "\n");
            if (k.StartsWith("ui/")) ui[k.Substring(3)] = v; else if (k.StartsWith("pre/")) pre.Add(new KeyValuePair<string, string>(k.Substring(4), v)); else if (k.StartsWith("mid/")) mid[k.Substring(4)] = v; else data[k] = v;
        }
    }
    // Dipanggil setelah GameDataLoader selesai membaca data.
    public static void Apply(GameDataLoader d)
    {
        try { PortLoot.Index(d); } catch (Exception e) { Debug.LogWarning("PortLoot.Index: " + e); }
        PortWin.Early1(); if (!Id) return; Read(); int n = 0; Hashtable h = (Hashtable)typeof(GameDataLoader).GetField("htData", BF).GetValue(d);
        MethodInfo split = typeof(GameDataLoader).GetMethod("splitText", BF);
        foreach (KeyValuePair<string, string> p in data)
        {
            string[] k = p.Key.Split('/'); object o = k.Length == 3 ? h[k[1]] : null; FieldInfo f = o != null && o.GetType().Name == k[0] ? o.GetType().GetField(k[2], BF) : null; if (f == null) { Debug.LogWarning("Lang: kunci tidak dikenal " + p.Key); continue; }
            if (f.FieldType == typeof(string)) f.SetValue(o, p.Value);
            else { TextData t = new TextData(); object[] a = { 60, p.Value, 0 }; t.txt = (string)split.Invoke(d, a); t.numLines = (int)a[2]; f.SetValue(o, t); }
            n++;
        }
        Debug.Log("Lang: " + n + " dari " + data.Count + " teks data diterapkan");
    }
    // Pengganti GUIText.text = s di seluruh game.
    public static void SetText(GUIText t, string s) { t.text = Id && s != null && s.Length > 1 ? Ui(s) : s; }
    public static string T(string s) { return Id && s != null && s.Length > 1 ? Ui(s) : s; }
    static string Ui(string s)
    {
        Read(); if (ui.Count == 0) return s; string v; if (ui.TryGetValue(s, out v)) return v; if (s.IndexOf('\n') < 0) return Line(s);
        string[] l = s.Split('\n'); for (int i = 0; i < l.Length; i++) l[i] = Line(l[i]); return string.Join("\n", l);
    }
    static string Line(string s)
    {
        string t = s.TrimStart(' '); if (t.Length > 0 && t.Length < s.Length) return s.Substring(0, s.Length - t.Length) + Line(t); string c = s.TrimEnd('\r', ' '), v; if (c == "") return s; if (ui.TryGetValue(c, out v)) return v + s.Substring(c.Length);
        foreach (KeyValuePair<string, string> p in pre) if (s.StartsWith(p.Key)) { if (ui.TryGetValue(c.Substring(Math.Min(c.Length, p.Key.Length)), out v)) return p.Value + v; v = s.Substring(p.Key.Length); foreach (KeyValuePair<string, string> m in mid) v = v.Replace(m.Key, m.Value); return p.Value + v; } return s;
    }
}
