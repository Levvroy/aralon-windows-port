// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Minimap dan penunjuk tugas. Area luar memakai peta perkamen asli game (maps/low), interior digambar langsung dari geometrinya oleh kamera atas.
// Hanya membaca keadaan game: tidak ada yang ditulis ke save.
using System; using System.Collections; using System.Collections.Generic; using UnityEngine;

public static class PortMap
{
    public static int Size = 1, Range = 1; public static bool Guide = true, Marker = true;      // Size 0 mati, 1 kecil, 2 besar; Range 0 dekat, 1 sedang, 2 jauh
    const int IconArrow = 170, IconPin = 385, IconGive = 182, IconDone = 184;    // panah, penanda tempat, dan tanda tugas di atlas game
    const float Tex = 512f;

    // ---- keadaan zona ----
    class Mark { public Vector3 pos; public int icon; }
    static ZoneInfo zone; static Texture2D map; static bool drawn; static readonly List<Mark> doors = new List<Mark>(), folk = new List<Mark>(); static float nextFolk, nextGoal, scan; static PortMapCam cam;

    static void Enter(ZoneInfo z)
    {
        zone = z; map = null; drawn = false; doors.Clear(); folk.Clear(); nextFolk = nextGoal = 0; cam = null; scan = Time.realtimeSinceStartup + 0.5f;
        if (!z.hasWorldMap() || !z.findMapInfo()) return; Vector2 v = z.getMapCoordinates(Vector3.zero); if (float.IsNaN(v.x) || float.IsInfinity(v.x)) return;
        map = PortLang.Tex("maps/low/" + z.getWorldMapName()) as Texture2D; drawn = map != null;
    }
    static bool Usable(ZoneEntrance e) { return e != null && e.gameObject.active; }
    static void ScanDoors() { doors.Clear(); foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ZoneEntrance))) if (Usable((ZoneEntrance)o)) Add(doors, ((ZoneEntrance)o).transform.position, IconPin); }
    static void Add(List<Mark> l, Vector3 p, int icon) { Mark m = new Mark(); m.pos = p; m.icon = icon; l.Add(m); }

    public static void Tick()
    {
        StateMgr s = StateMgr.instance; ActorPlayer p = s != null ? s.player : null; ZoneInfo z = p != null ? s.getZoneInfo() : null; if (z == null) { zone = null; return; }
        if (z != zone) Enter(z); if (cam != null) cam.Show(false); if (s.cutSceneActive || p.isDead) return; float now = Time.realtimeSinceStartup;
        if (Guide && now > nextGoal) { nextGoal = now + 1f; try { PortNav.Tick(s, p, z); } catch (Exception e) { Guide = false; PortNav.All.Clear(); PortNav.Cur = null; Debug.LogWarning("PortNav: penunjuk tugas dimatikan, " + e); } }
        if (Size == 0 || !PortWin.Hud || PortMenu.Open) return;
        if (scan > 0 && now > scan) { scan = 0; ScanDoors(); }
        if (now > nextFolk)
        {
            nextFolk = now + 1f; folk.Clear();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ActorNPC)))
            { ActorNPC n = (ActorNPC)o; if (n.npc == null || n.isDead || n.npc.questStartList == null || n.npc.questStartList.Count + n.npc.questEndList.Count == 0) continue; int q = n.getQuestForPlayerStatus(); if (q == ActorNPC.QUEST_STATUS_PLAYER_GIVE) Add(folk, n.transform.position, IconGive); else if (q == ActorNPC.QUEST_STATUS_PLAYER_COMPLETE) Add(folk, n.transform.position, IconDone); }
        }
        if (!drawn) { if (cam == null) cam = PortMapCam.Make(); cam.Place(p.transform.position, Span, Box); cam.Show(true); }
    }

    // ---- gambar ----
    static float KX { get { return (float)Screen.width / PortView.VW(); } } static float KY { get { return (float)Screen.height / PortView.VH(); } }
    static float Z { get { return PortView.Classic ? 1.6f : 1f; } }
    static Rect Box { get { float w = (Size == 2 ? 270f : 160f) * Mathf.Min(KX, KY) * (PortView.Classic ? 1.25f : 1f); return new Rect(Screen.width - w - 12f * KX, 50f * Z * KY, w, w); } }
    // Lebar pandang: meter untuk interior, piksel peta untuk area luar.
    static float Span { get { float k = Range == 0 ? 0.65f : Range == 2 ? 1.6f : 1f; return (drawn ? 170f : 60f) * k * (Size == 2 ? 1.5f : 1f); } }
    static GUIStyle st; static Font stFont;

    public static void Draw()
    {
        StateMgr s = StateMgr.instance; ActorPlayer p = s != null ? s.player : null; if (p == null || zone == null || PortMenu.Open || s.cutSceneActive || p.isDead || PortSkin.Gui == null) return; if (Guide) try { MapScreen(s, p); } catch (Exception e) { Guide = false; Debug.LogWarning("PortMap: layar peta, " + e); }
        if (!PortWin.Hud || Event.current.type != EventType.Repaint) return;
        GameObject g = GuiMgr.instance != null ? GuiMgr.instance.getTextPrefab(GuiMgr.TEXT_PREFAB_UPPER_LEFT_SMALL) : null; if (g == null || g.guiText == null || g.guiText.font == null) return; if (st == null || stFont != g.guiText.font) { stFont = g.guiText.font; st = PortSkin.Style(stFont); }
        Matrix4x4 m = GUI.matrix; GUI.matrix = Matrix4x4.identity; GUI.depth = -900; PortNav.Goal cur = Guide ? PortNav.Cur : null; if (cur != null && cur.has && Marker) Beacon(cur, p.transform.position); if (Size == 0) { GUI.matrix = m; return; } Rect r = Box; float u = Mathf.Min(KX, KY), span = Span, dir; Vector3 at = p.transform.position; Vector2 mid = Vector2.zero, me = Vector2.zero;
        if (drawn)
        {
            me = zone.getMapCoordinates(at); float h = span / 2; mid = new Vector2(Mathf.Clamp(me.x, h, Tex - h), Mathf.Clamp(me.y, h, Tex - h)); dir = zone.getMapDirection(p.transform.eulerAngles);
            GUI.DrawTextureWithTexCoords(r, map, new Rect((mid.x - h) / Tex, (mid.y - h) / Tex, span / Tex, span / Tex), false);
        }
        else dir = 90f - p.transform.eulerAngles.y;
        PortSkin.Frame(new Rect(r.x - 5f * u, r.y - 5f * u, r.width + 10f * u, r.height + 10f * u), u);
        float ic = 19f * u * Z; foreach (Mark d in doors) Put(r, d.pos, d.icon, ic * 0.75f, at, mid, span, false); foreach (Mark d in folk) Put(r, d.pos, d.icon, ic * 1.15f, at, mid, span, false);
        if (Guide)
        {
            Color o = GUI.color; float t = Time.realtimeSinceStartup; Enemies(r, cur, ic * 0.7f, at, mid, span);
            GUI.color = new Color(1f, 1f, 1f, 0.45f); foreach (PortNav.Goal g2 in PortNav.All) if (g2 != cur && g2.has) Put(r, g2.pos, 347, ic, at, mid, span, false);
            if (cur != null && cur.has) { GUI.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(t * 4f)); Put(r, cur.pos, 347, ic * 1.5f, at, mid, span, true); } GUI.color = o;
        }
        Vector2 c = To(r, at, at, mid, span); float aw = 30f * u * Z; Matrix4x4 im = GUI.matrix; GUIUtility.RotateAroundPivot(-dir, c); Color w = GUI.color;
        GUI.color = new Color(0, 0, 0, 0.9f); PortSkin.Icon(new Rect(c.x - aw * 0.62f, c.y - aw * 0.62f, aw * 1.24f, aw * 1.24f), IconArrow); GUI.color = new Color(1f, 0.95f, 0.55f); PortSkin.Icon(new Rect(c.x - aw / 2, c.y - aw / 2, aw, aw), IconArrow); GUI.color = w; GUI.matrix = im;
        float row = PortSkin.CapH(st) * 2f, y = r.yMax + 5f * u + row * 0.62f; string name = PortLang.T(zone.zoneName); string time = PortLang.T(StateMgr.getTimeDesc(s.gameTick)); int cm = time.IndexOf(", "); if (cm > 0) time = time.Substring(cm + 2); if (time.StartsWith("pukul ")) time = time.Substring(6);
        y = Caption(r, y, row, string.IsNullOrEmpty(name) ? time : name + ", " + time, PortSkin.Gold);
        if (cur != null)
        {
            float cw = Mathf.Max(r.width, 215f * u); Rect b = new Rect(Screen.width - 12f * KX - cw, r.y, cw, r.height); y += row * 0.15f; int n = PortNav.All.Count;
            y = Caption(b, y, row, cur.name + (n > 1 ? "  " + (PortNav.All.IndexOf(cur) + 1) + "/" + n : ""), PortSkin.Gold); bool one = cur.here && cur.step != ""; if (cur.step != "" && (one || cur.step != cur.name)) y = Caption(b, y, row, cur.step + (one ? ", " + Way(cur, at) : ""), Color.white);
            if (!one) y = Caption(b, y, row, Way(cur, at), Color.white); if (cur.note != "") Caption(b, y, row, cur.note, PortSkin.Soft);
        }
        GUI.matrix = m;
    }
    // Musuh tugas yang dilacak merah penuh, musuh tugas lain lebih samar.
    static void Enemies(Rect r, PortNav.Goal cur, float w, Vector3 at, Vector2 mid, float span) { foreach (PortNav.Goal g in PortNav.All) { GUI.color = new Color(1f, 0.25f, 0.15f, g == cur ? 1f : 0.4f); foreach (Vector3 v in g.foes) Put(r, v, 347, w, at, mid, span, false); } }
    static string Way(PortNav.Goal g, Vector3 at) { if (!g.has) return PortLang.P("No direction available", "Arahnya belum diketahui"); string m = Mathf.RoundToInt(Vector3.Distance(g.pos, at)) + " m"; if (g.here || g.via == "") return m; if (PortLang.Id && g.via.StartsWith("Keluar")) return (g.via == "Keluar" ? "Lewat pintu keluar" : g.via) + ", " + m; return PortLang.P("Via ", "Lewat ") + g.via + ", " + m; }
    // Penanda di dunia: cincin di atas sasaran, atau panah di tepi layar bila sasarannya di luar pandangan.
    static void Beacon(PortNav.Goal g, Vector3 at)
    {
        Camera c = Camera.main; float far = Vector3.Distance(g.pos, at); if (c == null || far < 3f) return; Vector3 v = c.WorldToScreenPoint(g.pos + Vector3.up * 2.2f); float u = Mathf.Min(KX, KY) * Z, w = 38f * u; Vector2 mid = new Vector2(Screen.width / 2f, Screen.height / 2f), q = new Vector2(v.x, Screen.height - v.y);
        Rect ok = new Rect(Screen.width * 0.12f, Screen.height * 0.16f, Screen.width * 0.62f, Screen.height * 0.6f); bool seen = v.z > 0 && v.x > 0 && v.x < Screen.width && v.y > 0 && v.y < Screen.height && !(Size > 0 && new Rect(Box.x - w, 0, Screen.width, Box.yMax + w * 3).Contains(q)); Color o = GUI.color;
        if (!seen)
        {
            Vector2 e = q - mid; if (v.z < 0) { e = -e; if (e.y < 0) e.y = -e.y; } if (e.sqrMagnitude < 1f) e = new Vector2(0, 1f); float k = Mathf.Min((e.x < 0 ? mid.x - ok.x : ok.xMax - mid.x) / Mathf.Max(0.01f, Mathf.Abs(e.x)), (e.y < 0 ? mid.y - ok.y : ok.yMax - mid.y) / Mathf.Max(0.01f, Mathf.Abs(e.y))); q = mid + e * k;
            Matrix4x4 m = GUI.matrix; GUIUtility.RotateAroundPivot(Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg, q); GUI.color = new Color(0, 0, 0, 0.7f); PortSkin.Icon(new Rect(q.x - w * 0.62f, q.y - w * 0.62f, w * 1.24f, w * 1.24f), IconArrow); GUI.color = new Color(1f, 0.95f, 0.55f, 0.95f); PortSkin.Icon(new Rect(q.x - w / 2, q.y - w / 2, w, w), IconArrow); GUI.matrix = m;
        }
        else { GUI.color = new Color(1f, 1f, 1f, 0.85f); PortSkin.Icon(new Rect(q.x - w / 2, q.y - w / 2, w, w), 347); }
        GUI.color = o; string t = Mathf.RoundToInt(far) + " m"; PortSkin.Text(st, q.x - PortSkin.Width(st, t) / 2, q.y + w * 0.85f, t, PortSkin.Gold, Mathf.Max(1f, KY));
    }
    // Layar Peta milik game: penanda di peta besar serta petunjuk tertulis, dengan tombol untuk berganti tugas.
    static readonly System.Reflection.FieldInfo WorldMap = typeof(GuiOverlayMap).GetField("elemWorldMap", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    static void MapScreen(StateMgr s, ActorPlayer p)
    {
        GuiMgr gm = GuiMgr.instance; GuiElementGroup g = gm != null ? gm.getGroup(GuiOverlayMap.GROUP_ID) : null; if (g == null || g.isHidden || !PortSkin.Begin()) return; GuiElement2D el = WorldMap.GetValue(g.handler) as GuiElement2D; if (el == null) return;
        PortNav.Goal c = PortNav.Cur; Matrix4x4 m = GUI.matrix; GUI.matrix = Matrix4x4.identity; float px = GuiMgr.getPixelSpacing(1f), x0 = el.m_ScreenPos.x, y0 = el.m_ScreenPos.y, side = Tex * px; Vector3 at = p.transform.position; Rect r = new Rect(x0 * KX, Screen.height - (y0 + side) * KY, side * KX, side * KY);
        if (drawn && Event.current.type == EventType.Repaint)
        {
            float w = 24f * px * Mathf.Min(KX, KY); Color o = GUI.color; Vector2 mid = new Vector2(Tex / 2, Tex / 2); foreach (Mark d in doors) Put(r, d.pos, d.icon, w * 0.6f, at, mid, Tex, false); Enemies(r, c, w * 0.5f, at, mid, Tex);
            GUI.color = new Color(1f, 1f, 1f, 0.5f); foreach (PortNav.Goal q in PortNav.All) if (q != c && q.has) Put(r, q.pos, 347, w * 0.8f, at, mid, Tex, false); if (c != null && c.has) { GUI.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(Time.realtimeSinceStartup * 4f)); Put(r, c.pos, 347, w * 1.3f, at, mid, Tex, true); } GUI.color = o;
        }
        float k = Mathf.Min(KX, KY); GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(KX, KY, 1f)); float x = x0 + 4f, y = 78f, wide = side - 8f; int n = PortNav.All.Count;
        if (n == 0) PortSkin.Note(x, y, wide, PortLang.P("No active quests.", "Belum ada tugas aktif."));
        else if (c != null)
        {
            if (n > 1) { if (PortSkin.Button(new Rect(x, y - 13f, 34f, 26f), "<")) PortNav.Step(-1); if (PortSkin.Button(new Rect(x + 38f, y - 13f, 34f, 26f), ">")) PortNav.Step(1); }
            PortSkin.Text(PortSkin.M, x + (n > 1 ? 82f : 0f), y, c.name + (n > 1 ? "  " + (PortNav.All.IndexOf(c) + 1) + "/" + n : ""), PortSkin.Gold, 1f); y += 24f;
            foreach (string l in PortSkin.Wrap(PortSkin.S, (c.step != "" && c.step != c.name ? c.step + ". " : "") + Way(c, at) + ".", wide)) { PortSkin.Text(PortSkin.S, x, y, l, Color.white, 1f); y += 17f; }
            bool low = y0 >= 100f; if (low) y = PortView.VH() - y0 + 14f; if (c.route != "") foreach (string l in PortSkin.Wrap(PortSkin.S, PortLang.P("Route: ", "Rute: ") + c.route, wide)) { PortSkin.Text(PortSkin.S, x, y, l, Color.white, 1f); y += 17f; }
            if (c.note != "") PortSkin.Note(x, y, wide, c.note);
        }
        GUI.matrix = m;
    }
    static float Caption(Rect r, float y, float row, string t, Color c)
    {
        List<string> rows = PortSkin.Wrap(st, t, r.width + 4f); foreach (string l in rows) { float w = PortSkin.Width(st, l), x = Mathf.Min(r.x + (r.width - w) / 2, Screen.width - w - 6f); PortSkin.Plate(new Rect(x - 6f, y - row * 0.5f, w + 12f, row), 0.5f * Mathf.Min(KX, KY), 0.75f); PortSkin.Text(st, x, y, l, c, Mathf.Max(1f, KY)); y += row; } return y;
    }
    static Vector2 To(Rect r, Vector3 v, Vector3 at, Vector2 mid, float span)
    {
        Vector2 d; if (drawn) { Vector2 q = zone.getMapCoordinates(v); d = (q - mid) / span; } else d = new Vector2(v.x - at.x, v.z - at.z) / span; return new Vector2(r.x + r.width * (0.5f + d.x), r.y + r.height * (0.5f - d.y));
    }
    static void Put(Rect r, Vector3 v, int icon, float w, Vector3 at, Vector2 mid, float span, bool edge)
    {
        Vector2 c = To(r, v, at, mid, span); float e = w * 0.4f; Rect q = new Rect(r.x + e, r.y + e, r.width - 2 * e, r.height - 2 * e);
        if (!q.Contains(c)) { if (!edge) return; Vector2 o = new Vector2(r.x + r.width / 2, r.y + r.height / 2), d = c - o; float k = Mathf.Min(q.width / 2 / Mathf.Max(0.01f, Mathf.Abs(d.x)), q.height / 2 / Mathf.Max(0.01f, Mathf.Abs(d.y))); c = o + d * Mathf.Min(1f, k); }
        PortSkin.Icon(new Rect(c.x - w / 2, c.y - w / 2, w, w), icon);
    }
    public static void Cycle() { Size = (Size + 1) % 3; PortMenu.Toast(PortLang.P("Minimap: ", "Minimap: ") + new string[] { PortLang.P("off", "mati"), PortLang.P("small", "kecil"), PortLang.P("large", "besar") }[Size]); PortWin.Save(); }
}

// Kamera atas untuk interior: memotong langit-langit sedikit di atas kepala pemain, sehingga yang terlihat denah ruangannya.
public class PortMapCam : MonoBehaviour
{
    Camera c; Color ambient; bool fog;
    public static PortMapCam Make()
    {
        GameObject g = new GameObject("PortMapCam"); PortMapCam m = (PortMapCam)g.AddComponent(typeof(PortMapCam)); Camera c = (Camera)g.AddComponent(typeof(Camera)); m.c = c; Camera main = Camera.main;
        c.orthographic = true; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.06f, 0.05f, 0.04f); c.nearClipPlane = 0.05f; c.farClipPlane = 40f; c.renderingPath = RenderingPath.VertexLit; c.useOcclusionCulling = false; c.depth = 90; if (main != null) c.cullingMask = main.cullingMask; g.transform.eulerAngles = new Vector3(90f, 0f, 0f); return m;
    }
    public void Show(bool on) { if (c.enabled != on) c.enabled = on; }
    public void Place(Vector3 p, float span, Rect r) { transform.position = p + Vector3.up * 2.4f; c.orthographicSize = span / 2; c.rect = new Rect(r.x / Screen.width, 1f - r.yMax / Screen.height, r.width / Screen.width, r.height / Screen.height); }
    void OnPreRender() { ambient = RenderSettings.ambientLight; fog = RenderSettings.fog; RenderSettings.fog = false; RenderSettings.ambientLight = new Color(0.75f, 0.72f, 0.66f); }
    void OnPostRender() { RenderSettings.ambientLight = ambient; RenderSettings.fog = fog; }
}
