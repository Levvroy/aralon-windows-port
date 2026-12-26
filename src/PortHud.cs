// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// HUD versi PC: petunjuk tombol, label hotbar, catatan loot, tooltip, dan klik kanan. Digambar dengan font dan atlas asli game lewat PortSkin.
using System; using System.Collections.Generic; using System.Reflection; using UnityEngine;
public static class PortHud
{
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    public static bool Pc = true; static GUIStyle st, sm; static Font stFont, smFont;
    static readonly FieldInfo fSprite = typeof(GuiElement2D).GetField("m_Sprite", BF);
    class Line { public string t; public Color c; public float at; public int icon; } static readonly List<Line> feed = new List<Line>();
    public const int IconGold = 353, IconBag = 153;      // kantong emas dan tas di atlas game
    public static void Feed(string t, Color c) { Feed(t, c, -1); }
    public static void Feed(string t, Color c, int icon) { Line l = new Line(); l.t = t; l.c = c; l.icon = icon; l.at = Time.realtimeSinceStartup; feed.Add(l); if (feed.Count > 7) feed.RemoveAt(0); }
    static float KX { get { return (float)Screen.width / PortView.VW(); } } static float KY { get { return (float)Screen.height / PortView.VH(); } }

    static Font FontOf(int prefab) { GameObject g = GuiMgr.instance.getTextPrefab(prefab); return g != null && g.guiText != null ? g.guiText.font : null; }
    static bool Ready()
    {
        if (GuiMgr.instance == null) return false; Font a = FontOf(GuiMgr.TEXT_PREFAB_UPPER_LEFT), b = FontOf(GuiMgr.TEXT_PREFAB_UPPER_LEFT_SMALL); if (a == null || PortSkin.Gui == null) return false;
        if (st == null || stFont != a) { stFont = a; st = PortSkin.Style(a); } if (sm == null || smFont != b) { smFont = b; sm = PortSkin.Style(b != null ? b : a); } return true;
    }
    static float K1 { get { return Mathf.Min(KX, KY); } } 
    // Satuan ukuran mengikuti tinggi huruf (14 piksel virtual di HUD ringkas), karena font HUD ponsel jauh lebih besar pada resolusi yang sama.
    static float U { get { return PortSkin.CapH(st) / 14f; } } static float Row { get { return 21f * U; } }
    static float W(GUIStyle s, string t) { return PortSkin.Width(s, t); }
    static void Text(GUIStyle s, float x, float mid, string t, Color c) { PortSkin.Text(s, x, mid, t, c, Mathf.Max(1f, KY)); }

    // ---- tombol sentuh ----
    static void Away(GuiElement2D e) { if (e != null && (e.m_Rect == null || e.m_Rect.left > -400f)) e.SetPosition2D(-500f, -500f); }
    static void Blank(GuiElement2D e) { Sprite s = e != null ? (Sprite)fSprite.GetValue(e) : null; if (s != null && !s.hidden) s.hidden = true; }
    public static void Tick()
    {
        StateMgr s = StateMgr.instance; GuiOverlayGame ui = s != null && s.player != null ? s.getGuiOverlayGame() : null; if (ui == null || !Pc || PortWin.TouchPad) return;
        if (PortWin.Hud) { Away(ui.elemDefaultAction); Away(ui.elemDefend); Away(ui.elemToggleActionBar); Away(ui.elemCameraUp); Away(ui.elemCameraDown); if (!ui.elemAscend.hidden) { Blank(ui.elemAscend); Blank(ui.elemDescend); } }
        if (s.isPaused && Input.GetMouseButtonDown(1) && !PortMenu.Open && !GuiMgr.instance.isModalActive) RightClick(ui);
    }
    static string K(int a) { return PortWin.KeyName(PortWin.Key[a]); }

    // ---- gambar ----
    public static void Draw()
    {
        StateMgr s = StateMgr.instance; if (s == null || s.player == null || !Ready()) return; Matrix4x4 m = GUI.matrix; GUI.matrix = Matrix4x4.identity; GUI.depth = -900; GuiOverlayGame ui = s.getGuiOverlayGame();
        if (ui != null && PortWin.Hud && !PortMenu.Open) { if (Pc) { Prompt(s, ui); Slots(ui); } Streak(); }
        if (!s.cutSceneActive && !PortMenu.Open) DrawFeed(); if (ui != null && s.isPaused && !s.cutSceneActive && !PortMenu.Open && !GuiMgr.instance.isModalActive) Bags(ui); GUI.matrix = m;
    }
    // "Masuk ke Rumah", tetapi "Lewati Gerbang Utara" dan cukup "Keluar ke Halaman".
    static string Way(string n) { if (n.StartsWith("Keluar")) return ""; foreach (string k in new string[] { "Pintu", "Gerbang", "Jalan ", "Celah", "Terowongan", "Jurang" }) if (n.StartsWith(k)) return "Lewati "; return "Masuk ke "; }
    static void Prompt(StateMgr s, GuiOverlayGame ui)
    {
        ActorPlayer p = s.player; List<string> l = new List<string>(); bool pad = PortPad.Active; string use = pad ? "A" : K(10); int a = ui.elemDefaultAction != null && ui.elemDefaultAction.playerAction != null ? ui.elemDefaultAction.playerAction.actionType : 0; TargetInfo t = p.targetInfo; string n = t != null && t.targetName != null ? PortLang.T(t.targetName) : "";
        if (p.isDead) return; bool id = PortLang.Id;
        if (a == PlayerAction.PLAYER_ACTION_DISMOUNT) { l.Add(use); l.Add(id ? "Turun" : "Dismount"); }
        else if (a == PlayerAction.PLAYER_ACTION_TALK) { l.Add(use); l.Add((id ? "Bicara dengan " : "Talk to ") + n); }
        else if (a == PlayerAction.PLAYER_ACTION_LOOT) { l.Add(use); l.Add((id ? "Geledah " : "Search ") + n); }
        else if (a == PlayerAction.PLAYER_ACTION_ATTACK) { l.Add(pad ? "RT" : id ? "Klik kiri" : "Left click"); l.Add(id ? "Serang" : "Attack"); l.Add(pad ? "LT" : K(29)); l.Add(id ? "Tangkis" : "Block"); }
        else if (a == PlayerAction.PLAYER_ACTION_ACTIVATE && t != null)
        {
            string v = t.isLootableChest() ? id ? "Periksa " : "Search " : t.isZoneEntrance() ? id ? "Masuk ke " : "Enter " : t.isRidable() ? id ? "Tunggangi " : "Ride " : t.fishingSpot != null ? id ? "Memancing" : "Fish" : id ? "Gunakan " : "Use "; l.Add(use); if (id && t.isZoneEntrance()) v = Way(n); l.Add(t.fishingSpot != null ? v : v + n + (t.isLocked() ? id ? " (terkunci)" : " (locked)" : ""));
        }
        if (ui.elemAscend != null && !ui.elemAscend.hidden) { l.Add(pad ? "D-pad" : K(8) + "/" + K(9)); l.Add(id ? "Naik/turun" : "Up/down"); }
        if (l.Count == 0) return; float pd = 7f * U, h = 26f * U, w = pd * 2, gap = 6f * U; float[] q = new float[l.Count]; for (int i = 0; i < l.Count; i++) { q[i] = W(st, l[i]); if (i % 2 == 0) q[i] = Mathf.Max(q[i] + pd * 2.4f, h * 1.1f); w += q[i] + (i == l.Count - 1 ? 0 : i % 2 == 0 ? gap : gap * 2.5f); }
        float top = 85f * KY; GuiElement2D s0 = ui.elemActionLink != null && ui.elemActionLink.Length > 0 ? ui.elemActionLink[0] : null; if (s0 != null && s0.m_Rect != null) top = Mathf.Max(top, (s0.m_Rect.bottom + s0.m_Rect.height + (PortView.Classic ? 34f : 22f)) * KY);
        float x = (Screen.width - w) / 2, y = Screen.height - top - h - 5f * U, mid = y + h / 2; PortSkin.Plate(new Rect(x - 3f * KX, y - 5f * U, w + 6f * KX, h + 10f * KY), 0.8f * U, 0.92f); x += pd;
        for (int i = 0; i < l.Count; i++)
        {
            if (i % 2 == 0) { PortSkin.Key(new Rect(x, y, q[i], h), 0.6f * U); Text(st, x + (q[i] - W(st, l[i])) / 2, mid, l[i], PortSkin.Gold); x += q[i] + gap; } else { Text(st, x, mid, l[i], Color.white); x += q[i] + gap * 2.5f; }
        }
    }
    static Rect Scr(GuiElement2D e) { RectLL r = e.m_Rect; return new Rect(r.left * KX, Screen.height - (r.bottom + r.height) * KY, r.width * KX, r.height * KY); }
    static readonly string[] PadSlot = { "X", "Y", "RB", "LB+X", "LB+Y", "LB+A", "LB+B", "LB+RB", "", "" };
    static void Slots(GuiOverlayGame ui)
    {
        if (ui.elemActionLink == null) return; int n = Mathf.Min(ui.elemActionLink.Length, PortView.Classic ? 5 : 10);
        for (int i = 0; i < n; i++) { GuiElement2D e = ui.elemActionLink[i]; if (e == null || e.hidden || e.m_Rect == null) continue; string k = PortPad.Active ? PadSlot[i] : i < 5 ? K(12 + i) : ((i + 1) % 10).ToString(); if (k == "") continue; Rect r = Scr(e); bool on = e.playerAction != null && e.playerAction.actionType != PlayerAction.PLAYER_ACTION_NONE; Text(sm, r.x + 5f * KX, r.y + 5f * KY + PortSkin.CapH(sm) / 2, k, on ? PortSkin.Gold : new Color(1f, 1f, 1f, 0.4f)); }
    }
    static void Streak()
    {
        if (PortLoot.Streak < 2 || Time.time >= PortLoot.StreakEnd) return; float left = Mathf.Clamp01((PortLoot.StreakEnd - Time.time) / 45f), z = PortView.Classic ? 2f : 1f;
        // Satu kolom dengan bar nyawa pemain, di bawah baris ikon efek aktif.
        float x = 51f * z * KX, y = 66f * z * KY; PortSkin.Bar(new Rect(x, y, 100f * z * KX, 12f * z * KY), left, PortSkin.Hp, z * K1); int more = Mathf.RoundToInt(PortLoot.Luck * 150f);
        Text(sm, x + 2f * KX, y + 12f * z * KY + 9f * KY, PortLang.P("Streak ", "Beruntun ") + PortLoot.Streak + (more > 0 ? PortLang.P("   bonus loot +", "   peluang jarahan +") + more + "%" : ""), PortSkin.Gold);
    }
    // Di atas joystick bila tombol sentuh ditampilkan, di atas petunjuk tombol pada HUD ponsel.
    static float FeedBase()
    {
        float b = PortView.Classic ? 196f : 150f; StateMgr s = StateMgr.instance; GuiOverlayGame ui = s != null ? s.getGuiOverlayGame() : null; if (PortWin.TouchPad && ui != null) b = Mathf.Max(b, ui.navCenter.y * 2f - ui.navDefaultPos.y + 34f); return b * KY;
    }
    static void DrawFeed()
    {
        float now = Time.realtimeSinceStartup; feed.RemoveAll(delegate(Line l) { return now - l.at > 7f; }); float h = 28f * U, y = Screen.height - FeedBase(); Color o = GUI.color;
        for (int i = feed.Count - 1; i >= 0; i--)
        {
            Line l = feed[i]; GUI.color = new Color(1, 1, 1, Mathf.Clamp01((7f - (now - l.at)) / 1.5f)); float ic = 22f * U, x = 8f * U, tx = x + 10f * U + (l.icon >= 0 ? ic + 6f * U : 0);
            PortSkin.Plate(new Rect(x, y, tx - x + W(st, l.t) + 12f * U, h - 1f), 0.7f * U, 0.88f); if (l.icon >= 0) PortSkin.Icon(new Rect(x + 6f * U, y + (h - ic) / 2, ic, ic), l.icon); Text(st, tx, y + h / 2, l.t, l.c); y -= h;
        }
        GUI.color = o;
    }

    // ---- tas, loot, dagang: bingkai kelangkaan, tooltip, klik kanan ----
    static FieldInfo Fd(object o, string n) { return o.GetType().GetField(n, BF); }
    static object[] Panels(GuiOverlayGame ui) { return new object[] { ui.guiInventoryNew, ui.guiLoot, ui.guiTrade }; }
    static Inventory InvOf(object p, GuiOverlayGame ui) { if (p == (object)ui.guiInventoryNew) return StateMgr.instance.player.inventory; FieldInfo f = Fd(p, "inventory"); return f != null ? f.GetValue(p) as Inventory : null; }
    static ItemInstance At(Inventory inv, GuiElement2D e) { int i = e.m_UserDataInt; return inv != null && i >= 0 && i < inv.slot.Length && !inv.slot[i].isEmpty ? inv.slot[i].itemInstance : null; }
    static bool Shown(GuiElement2D e) { return e != null && !e.hidden && e.m_Rect != null && e.group != null && !e.group.isHidden; }
    static ItemSlotDetailInfo info; static FieldInfo fActions = typeof(GuiOverlayItemDetailPopup).GetField("elemActions", BF);
    static void Bags(GuiOverlayGame ui)
    {
        GuiElementGroup a = ui.guiItemDetailPopup != null ? ui.guiItemDetailPopup.group : null, b = ui.guiItemDetailPopup2 != null ? ui.guiItemDetailPopup2.group : null; bool pop = (a != null && !a.isHidden) || (b != null && !b.isHidden); if (pop) return;     // popup menutupi slot
        Vector3 mp = PortView.Mouse(); ItemInstance hover = null; Rect hr = new Rect();
        foreach (object p in Panels(ui))
        {
            if (p == null) continue; FieldInfo f = Fd(p, "slotElem"); GuiElement2D[] el = f != null ? f.GetValue(p) as GuiElement2D[] : null; Inventory inv = InvOf(p, ui); if (el == null || inv == null) continue;
            foreach (GuiElement2D e in el)
            {
                if (!Shown(e)) continue; ItemInstance it = At(inv, e); if (it == null || it.item == null) continue; int r = PortLoot.RarityOf(it.item); if (r > 0 && Event.current.type == EventType.Repaint) PortSkin.SlotFrame(Scr(e), PortLoot.Col[r]); if (e.m_Rect.Contains(mp.x, mp.y)) { hover = it; hr = Scr(e); }
            }
        }
        if (hover != null && !Input.GetMouseButton(0)) Tip(hover, hr);
    }
    public static int Diff(Item i)
    {
        if (i == null || i.slot < 0 || i.slot >= 10 || i.power <= 0) return 0; ItemSlot s = StateMgr.instance.player.inventory.slot[i.slot]; if (s.isEmpty) return i.power; return s.itemInstance.item == i ? 0 : i.power - s.itemInstance.item.power;
    }
    static void Tip(ItemInstance it, Rect r)
    {
        if (info == null) info = new ItemSlotDetailInfo(StateMgr.instance.gameData); info.fillInfo(it, false); List<string> t = new List<string>(); List<Color> c = new List<Color>(); int ra = PortLoot.RarityOf(it.item); t.Add(it.item.name); c.Add(PortLoot.Col[ra]); if (ra > 0) { t.Add(PortLoot.Rarity(ra)); c.Add(PortLoot.Col[ra] * 0.8f); }
        for (int i = 1; i < info.info.Length; i++) if (info.info[i] != null) foreach (string x in info.info[i].Split('\n')) { string y = x.Trim(); if (y != "") foreach (string z in PortSkin.Wrap(st, PortLang.T(y), 340f * U)) { t.Add(z); c.Add(new Color(0.9f, 0.88f, 0.8f)); } }
        string arc = PortBuild.Arcane(it.item); if (arc != null) foreach (string z in PortSkin.Wrap(st, arc, 340f * U)) { t.Add(z); c.Add(PortLoot.Col[3]); }
        PortBuild.Node lg = PortBuild.LegendOf(it.item); if (lg != null) foreach (string z in PortSkin.Wrap(st, PortBuild.Describe(lg), 340f * U)) { t.Add(z); c.Add(PortLoot.Col[4]); }
        ActorPlayer p = StateMgr.instance.player; if (it.item.slot >= 0 && it.item.slot < 10) { if (!p.canUseItem(it.item)) { t.Add(PortLang.P("Your class can't use this", "Kelasmu tak dapat memakai ini")); c.Add(new Color(1f, 0.45f, 0.4f)); } else { int d = Diff(it.item); if (d != 0) { t.Add((d > 0 ? "+" : "") + d + PortLang.P(" vs equipped", " dari yang dipakai")); c.Add(d > 0 ? new Color(0.5f, 1f, 0.45f) : new Color(1f, 0.55f, 0.45f)); } } }
        float w = 0, ic = 38f * U, pad = 12f * U, head = ic + 8f * U; for (int i = 0; i < t.Count; i++) w = Mathf.Max(w, W(st, t[i]) + (i < 2 ? head : 0)); w += pad * 2; int hn = ra > 0 ? 2 : 1; float hh = Mathf.Max(ic, hn * Row) + 6f * U, h = hh + (t.Count - hn) * Row + 22f * U;
        float px0 = r.x - w - 6f * KX, py = Mathf.Clamp(r.y, 4, Mathf.Max(4, Screen.height - h - 4)); if (px0 < 4) px0 = Mathf.Min(r.xMax + 6f * KX, Screen.width - w - 4);
        PortSkin.Popup(new Rect(px0, py, w, h), U); Rect ir = new Rect(px0 + pad, py + 10f * U, ic, ic); PortSkin.Icon(ir, it.item.iconId); if (ra > 0) PortSkin.SlotFrame(ir, PortLoot.Col[ra]);
        for (int i = 0; i < t.Count; i++) { Color q = c[i]; q.a = 1f; bool up = i < hn; Text(st, px0 + pad + (up ? head : 0), up ? ir.y + ic * (hn == 1 ? 0.5f : 0.25f + 0.5f * i) : py + 10f * U + hh + (i - hn + 0.5f) * Row, t[i], q); }
    }
    static readonly string[] Auto = { "Equip", "Unequip", "Read", "Take" };
    static void RightClick(GuiOverlayGame ui)
    {
        Vector3 mp = PortView.Mouse();
        foreach (object p in Panels(ui))
        {
            FieldInfo f = p != null ? Fd(p, "slotElem") : null; GuiElement2D[] el = f != null ? f.GetValue(p) as GuiElement2D[] : null; Inventory inv = p != null ? InvOf(p, ui) : null; if (el == null || inv == null) continue;
            foreach (GuiElement2D e in el)
            {
                if (!Shown(e) || !e.m_Rect.Contains(mp.x, mp.y) || At(inv, e) == null) continue; ((GuiHandler)p).onTouch(e);
                foreach (GuiOverlayItemDetailPopup w in new GuiOverlayItemDetailPopup[] { ui.guiItemDetailPopup, ui.guiItemDetailPopup2 })
                    if (w != null && w.group != null && !w.group.isHidden) foreach (string want in Auto) foreach (GuiElement2D b in (GuiElement2D[])fActions.GetValue(w)) if (b != null && !b.hidden && b.m_UserData == want) { w.onTouch(b); return; }
                return;
            }
        }
    }
}
