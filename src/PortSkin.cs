// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Tampilan semua GUI buatan port. Semua gambar diambil dari atlas asli game (gui, guiBackground, guiBackground-ipad) dan font asli, tidak ada tekstur baru.
// Koordinat potongan sama dengan yang dipakai game di GuiMgr, GuiOverlayGame, GuiOverlayMessage, dan GuiOverlayItemDetailPopup (piksel, dari kiri atas).
using System; using System.Collections.Generic; using UnityEngine;
public static class PortSkin
{
    static Texture2D gui, bg, paper; static bool tried;
    static readonly Rect BtnL = new Rect(216, 717, 200, 50), BtnS = new Rect(604, 622, 80, 40), PlateR = new Rect(400, 946, 354, 38), PopupR = new Rect(213, 11, 197, 168), KnobR = new Rect(258, 957, 36, 36), DiscR = new Rect(350, 850, 50, 50), CloseR = new Rect(486, 485, 21, 21),
        BarBg = new Rect(100, 657, 100, 12), BarTop = new Rect(0, 657, 100, 12), HLine = new Rect(0, 705, 480, 6), VLine = new Rect(0, 745, 6, 270);
    public const int Hp = 673, Energy = 689, Xp = 641;      // baris isi bar status di atlas
    public static readonly Color Gold = new Color(1f, 0.92f, 0.7f), Soft = new Color(0.86f, 0.82f, 0.72f);

    public static Texture2D Gui { get { Load(); return gui; } }
    static bool Load()
    {
        if (gui == null || bg == null || paper == null)
        {
            gui = Resources.Load("gui/gui", typeof(Texture2D)) as Texture2D; bg = Resources.Load("gui/guiBackground", typeof(Texture2D)) as Texture2D; paper = Resources.Load("gui/guiBackground-ipad", typeof(Texture2D)) as Texture2D;
            if (gui == null || bg == null || paper == null) { if (!tried) Debug.LogWarning("PortSkin: atlas GUI game tidak ditemukan"); tried = true; return false; }
        }
        return true;
    }
    static bool Paint { get { return Event.current.type == EventType.Repaint && Load(); } }
    static void Part(Rect r, Texture2D t, float x, float y, float w, float h)
    { if (r.width > 0 && r.height > 0) GUI.DrawTextureWithTexCoords(r, t, new Rect((x + 0.25f) / t.width, 1f - (y + h - 0.25f) / t.height, (w - 0.5f) / t.width, (h - 0.5f) / t.height), true); }
    // Bingkai (b piksel atlas) tidak ikut melar; k = besar bingkai di layar per piksel atlas.
    static void Slice(Rect r, Texture2D t, Rect s, float b, float k)
    {
        if (!Paint) return; float e = Mathf.Min(b * k, Mathf.Min(r.width, r.height) * 0.5f), mx = s.width - 2 * b, my = s.height - 2 * b, w = r.width - 2 * e, h = r.height - 2 * e;
        float[] X = { r.x, r.x + e, r.xMax - e }, Y = { r.y, r.y + e, r.yMax - e }, W = { e, w, e }, H = { e, h, e }, U = { s.x, s.x + b, s.xMax - b }, V = { s.y, s.y + b, s.yMax - b }, P = { b, mx, b }, Q = { b, my, b };
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) Part(new Rect(X[i], Y[j], W[i], H[j]), t, U[i], V[j], P[i], Q[j]);
    }
    static void Tinted(Color c, Action a) { Color o = GUI.color; GUI.color = new Color(o.r * c.r, o.g * c.g, o.b * c.b, o.a * c.a); a(); GUI.color = o; }

    // ---- potongan ----
    public static void Plate(Rect r, float k, float alpha) { Tinted(new Color(1, 1, 1, alpha), delegate { Slice(r, gui, PlateR, 9, k); }); }      // latar pesan game (GuiOverlayMessage)
    public static void Key(Rect r, float k) { Slice(r, gui, BtnS, 11, k); }                                                                       // tombol kecil game
    public static void Popup(Rect r, float k) { Slice(r, bg, PopupR, 9, k); }                                                                     // latar rincian benda
    public static void Frame(Rect r, float k)      // hanya bingkai Popup, tengahnya kosong
    {
        if (!Paint) return; float b = 9, e = b * k; Rect s = PopupR; float mx = s.width - 2 * b, my = s.height - 2 * b, w = r.width - 2 * e, h = r.height - 2 * e;
        Part(new Rect(r.x, r.y, e, e), bg, s.x, s.y, b, b); Part(new Rect(r.x + e, r.y, w, e), bg, s.x + b, s.y, mx, b); Part(new Rect(r.xMax - e, r.y, e, e), bg, s.xMax - b, s.y, b, b); Part(new Rect(r.x, r.y + e, e, h), bg, s.x, s.y + b, b, my);
        Part(new Rect(r.xMax - e, r.y + e, e, h), bg, s.xMax - b, s.y + b, b, my); Part(new Rect(r.x, r.yMax - e, e, e), bg, s.x, s.yMax - b, b, b); Part(new Rect(r.x + e, r.yMax - e, w, e), bg, s.x + b, s.yMax - b, mx, b); Part(new Rect(r.xMax - e, r.yMax - e, e, e), bg, s.xMax - b, s.yMax - b, b, b);
    }
    public static void Icon(Rect r, int id) { if (Paint) Part(r, gui, id % 20 * 50, id / 20 * 50, 50, 50); }
    public static void SlotFrame(Rect r, Color c) { Tinted(c, delegate { Icon(r, 146); }); }                                                      // bingkai perak yang dipakai game saat slot ditekan
    public static void Dot(Rect r, float alpha) { Tinted(new Color(1, 1, 1, alpha), delegate { if (Paint) Part(r, gui, DiscR.x, DiscR.y, 50, 50); }); }
    static void Bar3(Rect r, Rect s, float k) { float e = 5 * k; Part(new Rect(r.x, r.y, e, r.height), gui, s.x, s.y, 5, 12); Part(new Rect(r.x + e, r.y, r.width - 2 * e, r.height), gui, s.x + 5, s.y, 90, 12); Part(new Rect(r.xMax - e, r.y, e, r.height), gui, s.x + 95, s.y, 5, 12); }
    public static void Bar(Rect r, float v, int fill, float k)      // bar status, urutan lapisan sama dengan bar nyawa pemain
    { if (!Paint) return; v = Mathf.Clamp01(v); Bar3(r, BarBg, k); Part(new Rect(r.x, r.y, r.width * v, r.height), gui, 0, fill, 100 * v, 12); Bar3(r, BarTop, k); }
    public static void Panel(Rect r)      // kertas dan garis emas, sama dengan menu tab
    {
        if (!Paint) return; GUI.DrawTextureWithTexCoords(r, paper, new Rect(0, 0, r.width / 256f, r.height / 256f), true); const float t = 5f;
        Part(new Rect(r.x, r.y, r.width, t), gui, HLine.x, HLine.y, HLine.width, 6); Part(new Rect(r.x, r.yMax - t, r.width, t), gui, HLine.x, HLine.y, HLine.width, 6); Part(new Rect(r.x, r.y, t, r.height), gui, VLine.x, VLine.y, 6, VLine.height); Part(new Rect(r.xMax - t, r.y, t, r.height), gui, VLine.x, VLine.y, 6, VLine.height);
    }
    public static void Line(Rect r) { if (Paint) Part(r, gui, HLine.x, HLine.y, HLine.width, 6); }

    // ---- teks ----
    class Cap { public float top, h; } static readonly Dictionary<Font, Cap> caps = new Dictionary<Font, Cap>();
    static Cap CapOf(Font f)
    { Cap c; if (caps.TryGetValue(f, out c)) return c; c = new Cap(); c.top = 3; c.h = 10; foreach (CharacterInfo i in f.characterInfo) if (i.index == 'H') { c.top = -i.vert.y; c.h = -i.vert.height; } caps[f] = c; return c; }
    public static GUIStyle Style(Font f) { GUIStyle s = new GUIStyle(); s.font = f; s.normal.textColor = Color.white; s.wordWrap = false; s.clipping = TextClipping.Overflow; return s; }
    public static float Width(GUIStyle s, string t) { return s.CalcSize(new GUIContent(t)).x; }
    public static float CapH(GUIStyle s) { return CapOf(s.font).h; }
    // y = tengah huruf besar, supaya teks selalu di tengah bingkai berapa pun ukuran fontnya.
    public static void Text(GUIStyle s, float x, float mid, string t, Color c, float shadow)
    {
        if (Event.current.type != EventType.Repaint) return; Cap p = CapOf(s.font); float y = mid - p.h * 0.5f - p.top; Color o = GUI.color; float a = c.a * o.a;
        GUI.color = new Color(0, 0, 0, a * 0.85f); GUI.Label(new Rect(x + shadow, y + shadow, 2000, 60), t, s); GUI.color = new Color(c.r, c.g, c.b, a); GUI.Label(new Rect(x, y, 2000, 60), t, s); GUI.color = o;
    }
    public static List<string> Wrap(GUIStyle s, string t, float w)
    {
        List<string> o = new List<string>(); foreach (string row in t.Split('\n')) { string l = ""; foreach (string k in row.Split(' ')) { string n = l == "" ? k : l + " " + k; if (l != "" && Width(s, n) > w) { o.Add(l); l = k; } else l = n; } o.Add(l); } return o;
    }

    // ---- kontrol untuk panel setting (koordinat rancangan tinggi 720) ----
    public static GUIStyle M, S; static Font mf, sf;
    public static bool Begin()
    {
        if (!Load()) return false; Font a = PortView.Sized("GuiText/high/GuiTextPrefabUpperLeft", 0.56f), b = PortView.Sized("GuiText/high/GuiTextPrefabUpperLeftSmall", 0.68f); if (a == null || b == null) return false;
        if (M == null || mf != a) { mf = a; M = Style(a); } if (S == null || sf != b) { sf = b; S = Style(b); } return true;
    }
    public static bool On = true;      // pengganti GUI.enabled supaya kontrol mati ikut memudar
    static bool Hover(Rect r) { return On && r.Contains(Event.current.mousePosition); }
    static bool Click(Rect r) { if (!On) return false; bool c = GUI.Button(r, GUIContent.none, GUIStyle.none); if (c && GuiMgr.instance != null && GuiMgr.instance.soundButtonClick != null && Camera.main != null) AudioSource.PlayClipAtPoint(GuiMgr.instance.soundButtonClick, Camera.main.transform.position); return c; }
    public static bool Hit(Rect r) { return Click(r); }
    static Color Dim { get { return On ? Color.white : new Color(1, 1, 1, 0.4f); } }
    public static void Label(float x, float mid, string t) { Tinted(Dim, delegate { Text(M, x, mid, t, Color.white, 1f); }); }
    public static float Note(float x, float mid, float w, string t) { foreach (string l in Wrap(S, t, w)) { Text(S, x, mid, l, Soft, 1f); mid += 17f; } return mid; }
    static string Fit(string t, float w) { if (Width(M, t) <= w) return t; while (t.Length > 1 && Width(M, t + "..") > w) t = t.Substring(0, t.Length - 1); return t + ".."; }
    public static bool Button(Rect r, string t) { return Button(r, t, false); }
    public static bool Button(Rect r, string t, bool sel)
    {
        bool h = Hover(r); Tinted(Dim, delegate { Tinted(sel ? new Color(0.62f, 0.8f, 1f) : h ? Color.white : new Color(0.86f, 0.86f, 0.86f), delegate { Slice(r, gui, BtnL, 13, 0.62f); }); string f = Fit(t, r.width - 14f); Text(M, r.x + (r.width - Width(M, f)) / 2, r.y + r.height / 2 - 0.5f, f, sel || h ? Color.yellow : Color.white, 1f); });      // kuning = warna tombol ditekan di game
        return Click(r);
    }
    public static int Tabs(Rect r, int at, string[] t) { float w = r.width / t.Length; for (int i = 0; i < t.Length; i++) if (Button(new Rect(r.x + i * w, r.y, w - 4f, r.height), t[i], at == i)) at = i; return at; }
    public static bool Toggle(float x, float mid, float w, bool v, string t)
    {
        Rect hit = new Rect(x, mid - 12f, w, 24f), box = new Rect(x, mid - 10f, 20f, 20f); bool h = Hover(hit);
        Tinted(Dim, delegate { Icon(box, 120); if (v) Dot(new Rect(x + 3f, mid - 7f, 14f, 14f), 1f); Text(M, x + 27f, mid, t, h ? Gold : Color.white, 1f); }); return Click(hit) ? !v : v;
    }
    public static float Slider(float x, float mid, float w, float v, float a, float b)
    {
        Rect r = new Rect(x, mid - 11f, w, 22f); if (On) v = GUI.HorizontalSlider(r, v, a, b, GUIStyle.none, Thumb()); float p = Mathf.InverseLerp(a, b, v);
        Tinted(Dim, delegate { float kx = x + p * (w - 22f); Bar(new Rect(x, mid - 6f, w, 12f), (kx + 11f - x) / w, Hp, 1f); if (Paint) Part(new Rect(kx, mid - 11f, 22f, 22f), gui, KnobR.x, KnobR.y, 36, 36); }); return v;
    }
    static GUIStyle thumb; static GUIStyle Thumb() { if (thumb == null) { thumb = new GUIStyle(); thumb.fixedWidth = 22f; thumb.fixedHeight = 22f; } return thumb; }
    public static bool Close(Rect r) { bool h = Hover(r); Tinted(h ? Color.white : new Color(0.8f, 0.8f, 0.8f), delegate { if (Paint) Part(r, bg, CloseR.x, CloseR.y, 21, 21); }); return Click(r); }
    public static string Field(Rect r, string t, int max) { Plate(r, 0.7f, 1f); Cap p = CapOf(M.font); GUIStyle s = new GUIStyle(M); s.clipping = TextClipping.Clip; s.contentOffset = new Vector2(0, r.height / 2 - p.h / 2 - p.top); GUI.BeginGroup(new Rect(r.x + 8, r.y + 5, r.width - 16, r.height - 10)); t = GUI.TextField(new Rect(2, -5, r.width - 20, r.height + 20), t, max, s); GUI.EndGroup(); return t; }
}
