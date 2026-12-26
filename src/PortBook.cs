// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Tahap 4: Buku Petualang. Empat halaman (Jalur, Penguasaan, Bengkel, Perburuan) digambar dengan PortSkin dari atlas asli game.
using System; using System.Collections.Generic; using UnityEngine;

public static class PortBook
{
    public static int Page; public static bool WantGuide; static int slot = -1, arm; static float armEnd; static string note = ""; static float noteEnd;
    static string L(string en, string id) { return PortLang.P(en, id); }
    static ActorPlayer Me { get { return StateMgr.instance.player; } }
    static readonly Color Red = new Color(1f, 0.55f, 0.45f), Green = new Color(0.5f, 1f, 0.45f), Dim = new Color(0.7f, 0.68f, 0.62f);
    public static bool Can { get { StateMgr s = StateMgr.instance; return s != null && s.player != null && !s.player.isDead && !s.cutSceneActive && s.getGuiOverlayGame() != null && (GuiMgr.instance == null || !GuiMgr.instance.isModalActive); } }
    public static void OnOpen() { slot = -1; arm = 0; note = ""; PortForge.Locate(); PortBuild.Refresh(); }
    public static void OnClose()
    {
        PortForge.Decide(false); StateMgr s = StateMgr.instance; if (s == null || s.player == null) return; PortBuild.Refresh(); GuiOverlayGame ui = s.getGuiOverlayGame(); if (ui == null) return;
        try { if (s.isPaused && ui.guiInventoryNew != null) ui.guiInventoryNew.refreshItemIcons(); ui.updateVisiblePlayerActionQuantityText(); ui.updatePlayerStatus(); } catch (Exception e) { Debug.LogWarning("PortBook.OnClose: " + e.Message); }
    }
    static void Say(string t) { note = t; noteEnd = Time.realtimeSinceStartup + 4f; }
    // Tindakan yang tidak bisa dibatalkan butuh klik kedua dalam 3 detik.
    static bool Sure(int id, Rect r, string t) { bool on = arm == id && Time.realtimeSinceStartup < armEnd; if (!PortSkin.Button(r, on ? L("Click again to confirm", "Klik lagi untuk yakin") : t, on)) return false; if (on) { arm = 0; return true; } arm = id; armEnd = Time.realtimeSinceStartup + 3f; return false; }
    static void T(float x, float y, string t, Color c) { PortSkin.Text(PortSkin.M, x, y, t, c, 1f); }
    static float Para(float x, float y, float w, string t, Color c) { foreach (string l in PortSkin.Wrap(PortSkin.M, t, w)) { T(x, y, l, c); y += 21f; } return y; }

    public static bool Draw(float sw)      // true = tutup
    {
        ActorPlayer p = Me; Rect r = new Rect(sw / 2 - 430, 34, 860, 652); PortSkin.Panel(r); string h = L("Adventurer's Book", "Buku Petualang"); PortSkin.Label(sw / 2 - PortSkin.Width(PortSkin.M, h) / 2, r.y + 24, h); if (PortSkin.Close(new Rect(r.xMax - 36, r.y + 12, 24, 24))) return true;
        int was = Page; Page = PortSkin.Tabs(new Rect(r.x + 18, r.y + 42, 828, 36), Page, new string[] { L("Path", "Jalur"), L("Mastery", "Penguasaan"), L("Workshop", "Bengkel"), L("Hunting", "Perburuan") }); if (was != Page) { arm = 0; note = ""; PortForge.Decide(false); }
        PortSkin.Line(new Rect(r.x + 5, r.y + 82, 850, 4)); float x = r.x + 28, y = r.y + 108; if (Page == 0) Paths(p, x, y); else if (Page == 1) Mastery(p, x, y); else if (Page == 2) Forge(p, x, y); else Hunts(p, x, y); PortSkin.On = true;
        if (note != "" && Time.realtimeSinceStartup < noteEnd) T(x, r.yMax - 66, note, PortSkin.Gold); bool close = PortSkin.Button(new Rect(r.x + 24, r.yMax - 52, 160, 38), L("Close", "Tutup")); if (PortSkin.Button(new Rect(r.x + 194, r.yMax - 52, 160, 38), L("Guide", "Panduan"))) WantGuide = true;
        string g = p.inventory.gold + L(" gold", " emas"); float gx = r.xMax - 30; gx -= PortSkin.Width(PortSkin.M, g); T(gx, r.yMax - 33, g, PortSkin.Gold); PortSkin.Icon(new Rect(gx - 30, r.yMax - 46, 26, 26), PortHud.IconGold); gx -= 44;
        string e = PortForge.Essence + L(" essence", " esensi"); gx -= PortSkin.Width(PortSkin.M, e); T(gx, r.yMax - 33, e, PortLoot.Col[3]); PortSkin.Icon(new Rect(gx - 30, r.yMax - 46, 26, 26), PortForge.IconEssence); gx -= 44;
        string s = PortForge.Shards + L(" shards", " serpihan"); gx -= PortSkin.Width(PortSkin.M, s); T(gx, r.yMax - 33, s, PortLoot.Col[2]); PortSkin.Icon(new Rect(gx - 30, r.yMax - 46, 26, 26), PortForge.IconShard); return close;
    }

    // ---- jalur ----
    static void Paths(ActorPlayer p, float x, float y)
    {
        PortBuild.Path[] a = PortBuild.PathsOf(p); if (a == null) { PortSkin.Label(x, y, L("No path is available for this class.", "Belum ada jalur untuk kelas ini.")); return; } int cur = PortBuild.Get("path"); float w = 260f;
        PortSkin.Note(x, y - 4, 800, cur == 0 ? L("Choose one path at level 10. It grows at levels 20, 30 and 40. The first choice is free.", "Pilih satu jalur di level 10. Jalur itu tumbuh di level 20, 30, dan 40. Pilihan pertama gratis.") : L("Only one path is active. Changing it costs gold and takes effect at once.", "Hanya satu jalur yang aktif. Menggantinya butuh emas dan langsung berlaku.")); y += 26;
        for (int i = 0; i < a.Length; i++)
        {
            float cx = x + i * (w + 14f); bool on = cur == i + 1; Rect c = new Rect(cx - 6, y - 6, w + 6, 400); PortSkin.Plate(c, 0.8f, on ? 1f : 0.7f); float ty = y + 16; T(cx + 8, ty, a[i].Name, on ? PortSkin.Gold : Color.white); if (on) { string q = L("active", "aktif"); T(c.xMax - 14 - PortSkin.Width(PortSkin.M, q), ty, q, Green); } ty += 24; ty = PortSkin.Note(cx + 8, ty, w - 20, a[i].Desc) + 12;
            foreach (PortBuild.Node n in a[i].n) { bool open = p.level >= n.lv; T(cx + 8, ty, "Lv " + n.lv, open ? PortSkin.Gold : Dim); ty = Para(cx + 62, ty, w - 74, PortBuild.Describe(n), open ? Color.white : Dim) + 6; }
            if (on) continue; int cost = PortBuild.PathCost(p); PortSkin.On = p.level >= 10 && p.inventory.gold >= cost; string t = p.level < 10 ? L("Needs level 10", "Perlu level 10") : cost == 0 ? L("Choose", "Pilih") : L("Change: ", "Ganti: ") + cost + L(" gold", " emas"); if (Sure(10 + i, new Rect(cx + 8, y + 350, w - 22, 36), t) && PortBuild.Choose(i + 1)) Say(L("You now walk the path of the ", "Jalurmu sekarang: ") + a[i].Name + "."); PortSkin.On = true;
        }
        y += 412; T(x, y, L("Start over", "Atur ulang"), PortSkin.Gold); int sc = PortBuild.SkillCost(p), ac = PortBuild.AttCost(p); PortSkin.On = p.level > 1 && p.inventory.gold >= sc; if (Sure(20, new Rect(x + 130, y - 17, 320, 34), L("Skill points: ", "Poin keahlian: ") + sc + L(" gold", " emas")) && PortBuild.ResetSkills()) Say(L("All skill points returned. Spend them in the Skills tab.", "Semua poin keahlian kembali. Bagikan di tab Keahlian."));
        PortSkin.On = p.level > 1 && p.inventory.gold >= ac; if (Sure(21, new Rect(x + 464, y - 17, 320, 34), L("Attribute points: ", "Poin atribut: ") + ac + L(" gold", " emas")) && PortBuild.ResetAtts()) Say(L("All attribute points returned. Spend them in the Stats tab.", "Semua poin atribut kembali. Bagikan di tab Status.")); PortSkin.On = true;
        y += 28; string lg = ""; foreach (Item i in PortBuild.Active) lg += (lg == "" ? "" : ", ") + PortBuild.Describe(PortBuild.LegendOf(i)); PortSkin.Note(x, y, 800, L("Legendary powers (up to 3, in slot order): ", "Kekuatan legenda (paling banyak 3, urut slot): ") + (lg == "" ? L("none worn", "belum ada yang dipakai") : lg));
    }

    // ---- penguasaan dan bestiari ----
    static void Mastery(ActorPlayer p, float x, float y)
    {
        int total = PortBuild.MTotal(p), left = total - PortBuild.MSpent(), have, need; PortBuild.Paragon(p, out have, out need); float y0 = y; T(x, y, L("Points: ", "Poin: ") + left, left > 0 ? Green : Color.white); y = PortSkin.Note(x, y + 24, 380, p.level < 50 ? L("One point every 5 levels from level 10. After level 50, experience keeps earning points.", "Satu poin tiap 5 level mulai level 10. Setelah level 50, pengalaman tetap menghasilkan poin.") : L("Next point: ", "Poin berikutnya: ") + have + " / " + need + " XP") + 6;
        if (p.level >= 50) { PortSkin.Bar(new Rect(x, y - 4, 370, 12), (float)have / need, PortSkin.Xp, 1f); y += 16; } y += 12;
        string[] nm = { L("Might", "Daya"), L("Vitality", "Ketahanan"), L("Focus", "Pemusatan"), L("Fortune", "Peruntungan") }, ds = { L("+0.4% all damage per point", "+0,4% semua kerusakan per poin"), L("+0.6% health per point", "+0,6% nyawa per poin"), L("+1% energy, -1% energy cost per point", "+1% energi, -1% biaya energi per poin"), L("+2% gold and extra drops per point", "+2% emas dan jarahan tambahan per poin") };
        for (int i = 0; i < 4; i++) { int v = PortBuild.Get(PortBuild.MKey[i]); T(x, y, nm[i] + "  " + v + "/" + PortBuild.MMax, PortSkin.Gold); PortSkin.On = left > 0 && v < PortBuild.MMax; if (PortSkin.Button(new Rect(x + 300, y - 14, 70, 28), "+1")) PortBuild.Train(i); PortSkin.On = true; PortSkin.Bar(new Rect(x, y + 13, 285, 12), v / (float)PortBuild.MMax, PortSkin.Energy, 1f); y = PortSkin.Note(x, y + 36, 370, ds[i]) + 14; }
        if (PortBuild.MSpent() > 0) { int c = 40 * p.level; PortSkin.On = p.inventory.gold >= c; if (Sure(30, new Rect(x, y - 8, 370, 32), L("Return all points: ", "Kembalikan semua poin: ") + c + L(" gold", " emas")) && PortBuild.Pay(p, c)) foreach (string k in PortBuild.MKey) PortBuild.Set(k, 0); PortSkin.On = true; }
        x += 420f; y = y0; T(x, y, L("Bestiary", "Bestiari"), PortSkin.Gold); y = PortSkin.Note(x, y + 24, 380, L("10, 30 and 80 kills of one kind give +1%, +2% and +4% damage against it.", "10, 30, dan 80 bunuhan satu jenis memberi +1%, +2%, dan +4% kerusakan terhadapnya.")) + 8;
        List<KeyValuePair<int, Npc>> l = Beasts(p); if (l.Count == 0) PortSkin.Label(x, y, L("Nothing hunted yet.", "Belum ada buruan.")); int per = 14; page = Mathf.Clamp(page, 0, Mathf.Max(0, (l.Count - 1) / per));
        for (int i = page * per; i < Mathf.Min(l.Count, page * per + per); i++) { int k = l[i].Key, r = PortBuild.BeastRank(k), nx = PortBuild.BeastNext(k); T(x, y, PortLang.T(l[i].Value.name), r > 0 ? Color.white : Dim); T(x + 220, y, k + (nx > 0 ? " / " + nx : ""), Dim); if (r > 0) T(x + 315, y, "+" + PortBuild.BeastBonus(r) + "%", Green); y += 23; }
        if (l.Count > per) { if (PortSkin.Button(new Rect(x, y0 + 408, 90, 30), "<")) page--; if (PortSkin.Button(new Rect(x + 100, y0 + 408, 90, 30), ">")) page++; }
    }
    static int page; static List<KeyValuePair<int, Npc>> beasts = new List<KeyValuePair<int, Npc>>(); static float beastAt = -9f;
    static List<KeyValuePair<int, Npc>> Beasts(ActorPlayer p)
    {
        if (Time.realtimeSinceStartup - beastAt < 1f) return beasts; beastAt = Time.realtimeSinceStartup; beasts.Clear(); foreach (Achievement a in p.achievementMgr.htAchievement.Values) { if (a.quantity < 1 || a.type != Achievement.ACHIEVEMENT_TYPE_NPC) continue; Npc n = p.gameData.getNpc(a.id); if (n != null && !n.isUnique && !n.isMerchant) beasts.Add(new KeyValuePair<int, Npc>(a.quantity, n)); }
        beasts.Sort(delegate(KeyValuePair<int, Npc> a, KeyValuePair<int, Npc> b) { return b.Key != a.Key ? b.Key - a.Key : string.CompareOrdinal(a.Value.id, b.Value.id); }); return beasts;
    }

    // ---- bengkel ----
    const float Cell = 40f;
    static void Cells(ActorPlayer p, float x, float y, int from, int to, int cols, float Cell)
    {
        for (int s = from; s < to; s++)
        {
            Rect r = new Rect(x + (s - from) % cols * (Cell + 3), y + (s - from) / cols * (Cell + 3), Cell, Cell); PortSkin.Icon(r, 120); ItemSlot q = p.inventory.slot[s]; if (q.isEmpty) continue; Item i = q.itemInstance.item; bool use = PortForge.Works(i) || PortForge.NextRune(i) != null; Color o = GUI.color; if (!use) GUI.color = new Color(o.r, o.g, o.b, 0.35f); PortSkin.Icon(r, i.iconId); GUI.color = o;
            int ra = PortLoot.RarityOf(i); if (ra > 0) PortSkin.SlotFrame(r, PortLoot.Col[ra]); if (slot == s) PortSkin.SlotFrame(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Color.yellow); if (use && PortForge.Pending == null && PortSkin.Hit(r)) { slot = s; arm = 0; }
        }
    }
    static void Forge(ActorPlayer p, float x, float y)
    {
        float y0 = y; T(x, y, L("Worn", "Dipakai"), PortSkin.Gold); Cells(p, x, y + 16, 0, 10, 10, 35.6f); y += 16 + 38 + 20; T(x, y, L("Bags", "Tas"), PortSkin.Gold); Cells(p, x, y + 16, 10, p.inventory.slot.Length, 9, Cell); y += 16 + 4 * (Cell + 3) + 14;
        List<int> junk = PortForge.Junk(); int js = 0; foreach (int s in junk) js += PortForge.Yield(p.inventory.slot[s].itemInstance.item).sh; PortSkin.On = junk.Count > 0 && PortForge.Pending == null; if (Sure(40, new Rect(x, y, 384, 34), L("Salvage ", "Bongkar ") + junk.Count + L(" spare items (+", " benda sisa (+") + js + L(" shards)", " serpihan)"))) { foreach (int s in junk) PortForge.Salvage(s); slot = -1; Say("+" + js + L(" shards", " serpihan")); } PortSkin.On = true;
        PortSkin.Note(x, y + 48, 384, L("Common and uncommon gear in your bags. Skips items that are socketed, linked, or stronger than what you wear.", "Perlengkapan biasa dan istimewa di tas. Benda yang memuat rune, ditautkan ke tombol, atau lebih kuat dari yang kaupakai dilewati.")); if (PortForge.Near) PortSkin.Note(x, y + 90, 384, L("You are near a workbench: gold costs 25% less.", "Kau di dekat meja kerja: biaya emas 25% lebih murah."));
        x += 420f; y = y0; float w = 380f; if (slot < 0 || slot >= p.inventory.slot.Length || p.inventory.slot[slot].isEmpty) { slot = -1; Para(x, y, w, L("Pick an item or a rune.", "Pilih benda atau rune."), Color.white); PortSkin.Note(x, y + 34, w, L("Temper: raise the rarity and keep its properties.\nReroll: replace one property, the others stay.\nSalvage: break it down into shards and essence.\nRunes: fuse three of a kind into a stronger one.", "Tempa: naikkan tingkat, sifatnya tetap.\nRacik ulang: ganti satu sifat, yang lain tetap.\nBongkar: pecah menjadi serpihan dan esensi.\nRune: gabungkan tiga yang sama menjadi lebih kuat.")); return; }
        ItemInstance it = p.inventory.slot[slot].itemInstance; Item i = it.item; int ra = PortLoot.RarityOf(i); PortSkin.Icon(new Rect(x, y - 10, 44, 44), i.iconId); if (ra > 0) PortSkin.SlotFrame(new Rect(x, y - 10, 44, 44), PortLoot.Col[ra]); float ty = y; foreach (string l in PortSkin.Wrap(PortSkin.M, i.name, w - 54)) { T(x + 54, ty, l, PortLoot.Col[ra]); ty += 21; } if (ra > 0) { T(x + 54, ty, PortLoot.Rarity(ra), PortLoot.Col[ra]); ty += 21; } y = Mathf.Max(ty, y + 46) + 4;
        Item nr = PortForge.NextRune(i); if (nr != null) { Runes(p, x, y, w, i, nr); return; }
        if (i.power > 0) { T(x, y, L("Power: ", "Kekuatan: ") + i.power, Color.white); y += 21; } string pt = PortForge.PropsText(i); if (pt != "") y = Para(x, y, w, pt, Color.white); string arc = PortBuild.Arcane(i); if (arc != null) y = Para(x, y, w, arc, PortLoot.Col[3]); PortBuild.Node ln = PortBuild.LegendOf(i); if (ln != null) y = Para(x, y, w, PortBuild.Describe(ln), PortLoot.Col[4]); if (!string.IsNullOrEmpty(it.runeItemId)) { Item rn = PortLoot.owner.getItem(it.runeItemId); if (rn != null) { T(x, y, rn.name, PortLoot.Col[2]); y += 21; } } y += 12;
        if (PortForge.Pending != null && PortForge.PendingSlot == slot)
        {
            Item n = PortLoot.owner.getItem(PortForge.Pending); PortSkin.Plate(new Rect(x - 6, y - 14, w + 12, 128), 0.8f, 1f); T(x + 6, y + 6, L("New result", "Hasil baru"), PortSkin.Gold); y = Para(x + 6, y + 30, w - 12, PortForge.PropsText(n), Green) + 8;
            if (PortSkin.Button(new Rect(x + 6, y, 178, 34), L("Take the new one", "Ambil yang baru"))) { PortForge.Decide(true); Say(L("Rerolled.", "Sifat diganti.")); } else if (PortSkin.Button(new Rect(x + 194, y, 178, 34), L("Keep the old one", "Simpan yang lama"))) PortForge.Decide(false); return;
        }
        if (ra < 4)
        {
            PortForge.Cost c = PortForge.TemperCost(i); PortSkin.On = c.Ok(p); if (Sure(41, new Rect(x, y, w, 34), L("Temper to ", "Tempa menjadi ") + PortLoot.Rarity(ra + 1)) && PortForge.Temper(slot)) Say(L("Tempered: ", "Berhasil ditempa: ") + p.inventory.slot[slot].itemInstance.item.name); PortSkin.On = true; y += 48; T(x, y, c.Text, c.Ok(p) ? PortSkin.Soft : Red); y += 21; i = p.inventory.slot[slot].itemInstance.item; if (PortLoot.RarityOf(i) != ra) return;
            Item n = PortForge.Preview(i); if (n == null) y = PortSkin.Note(x, y, w, L("A random property will be added.", "Satu sifat acak akan ditambahkan.")); else { y = PortSkin.Note(x, y, w, L("Becomes: ", "Menjadi: ") + n.name + (n.power > 0 ? L(", power ", ", kekuatan ") + n.power : "") + ", " + PortForge.PropsText(n)); PortBuild.Node g = PortBuild.LegendOf(n); if (g != null) y = Para(x, y + 3, w, PortBuild.Describe(g), PortLoot.Col[4]); } y += 14;
        }
        List<string> q = PortForge.Props(i); if (q.Count > 0)
        {
            PortForge.Cost c = PortForge.RerollCost(i); T(x, y, L("Reroll: ", "Racik ulang: ") + c.Text, c.Ok(p) ? PortSkin.Soft : Red); y += 18; PortSkin.On = c.Ok(p); float bw = (w - 8f * (q.Count - 1)) / q.Count; for (int k = 0; k < q.Count; k++) if (PortSkin.Button(new Rect(x + k * (bw + 8), y, bw, 32), L("Replace ", "Ganti ") + PortForge.PropText(q[k])) && !PortForge.Reroll(slot, k)) Say(L("No other result is possible here.", "Tidak ada hasil lain untuk sifat ini.")); PortSkin.On = true; y += 48;
        }
        if (slot >= 10) { PortForge.Cost c = PortForge.Yield(i); if (Sure(42, new Rect(x, y, w, 34), L("Salvage: +", "Bongkar: +") + c.Text) && PortForge.Salvage(slot)) { slot = -1; Say("+" + c.Text); } } else PortSkin.Note(x, y, w, L("Take it off before salvaging.", "Lepaskan dulu sebelum dibongkar."));
    }
    static void Runes(ActorPlayer p, float x, float y, float w, Item i, Item n)
    {
        int have = PortForge.Same(i).Count; PortForge.Cost c = PortForge.FuseCost(i); y = Para(x, y, w, PortForge.PropsText(i), Color.white) + 10; T(x, y, L("In your bags: ", "Di tasmu: ") + have + " / 3", have >= 3 ? Green : Red); y += 20; PortSkin.On = have >= 3 && c.Ok(p); if (Sure(43, new Rect(x, y, w, 34), L("Fuse three into ", "Gabung tiga menjadi ") + n.name) && PortForge.Fuse(i)) Say(n.name + "!"); PortSkin.On = true; y += 48;
        T(x, y, c.Text, c.Ok(p) ? PortSkin.Soft : Red); y = PortSkin.Note(x, y + 24, w, L("Becomes: ", "Menjadi: ") + PortForge.PropsText(n)); PortSkin.Note(x, y + 10, w, L("To use a rune, open your bags, pick the rune and choose Apply.", "Untuk memasang rune, buka tas, pilih rune itu, lalu tekan Terapkan."));
    }

    // ---- perburuan ----
    static void Hunts(ActorPlayer p, float x, float y)
    {
        float y0 = y; T(x, y, L("Contracts", "Kontrak"), PortSkin.Gold); y = PortSkin.Note(x, y + 24, 400, L("All three count at the same time. Rewards arrive by themselves.", "Ketiganya dihitung bersamaan. Imbalan datang sendiri.")) + 8;
        for (int i = 0; i < 3; i++)
        {
            PortHunt.Hunt h = PortHunt.Read(i); PortSkin.Plate(new Rect(x - 6, y - 8, 412, 122), 0.8f, 0.85f); if (h == null) { T(x + 8, y + 12, L("Preparing...", "Menyiapkan..."), Dim); y += 130; continue; } T(x + 8, y + 12, PortHunt.Title(h), Color.white); PortSkin.Note(x + 8, y + 32, 385, PortHunt.Hint(h)); PortSkin.Bar(new Rect(x + 8, y + 56, 300, 12), h.have / (float)h.need, PortSkin.Xp, 1f); T(x + 320, y + 62, h.have + "/" + h.need, PortSkin.Gold);
            PortSkin.Note(x + 8, y + 90, 250, PortHunt.Gold(h) + L(" gold, ", " emas, ") + PortHunt.Shards(h) + L(" shards, ", " serpihan, ") + PortHunt.Essence(h) + L(" essence, XP", " esensi, XP")); int c = PortHunt.SwapCost(p); PortSkin.On = p.inventory.gold >= c; if (Sure(50 + i, new Rect(x + 268, y + 76, 128, 28), L("Swap: ", "Tukar: ") + c)) PortHunt.Swap(i); PortSkin.On = true; y += 130;
        }
        x += 440f; y = y0; int open = PortHunt.Open(p), t = PortHunt.Threat; T(x, y, L("Threat level", "Tingkat ancaman"), PortSkin.Gold); y = PortSkin.Note(x, y + 24, 360, L("From level 1, every enemy matches your level, so old areas are worth visiting again.", "Mulai tingkat 1, semua musuh setara levelmu, jadi wilayah lama layak didatangi lagi.")) + 12;
        for (int i = 0; i <= PortHunt.MaxThreat; i++) { PortSkin.On = i <= open; if (PortSkin.Button(new Rect(x + i * 60, y - 8, 54, 34), i.ToString(), i == t) && i != t) { PortHunt.SetThreat(i); Say(L("Applies to enemies that appear from now on.", "Berlaku untuk musuh yang muncul mulai sekarang.")); } } PortSkin.On = true; y += 46; t = PortHunt.Threat;
        T(x, y, t == 0 ? L("Original game", "Seperti game asli") : L("Enemies: +", "Musuh: +") + Mathf.RoundToInt(PortHunt.HpPer * t * 100) + L("% health, +", "% nyawa, +") + Mathf.RoundToInt(PortHunt.DmgPer * t * 100) + L("% damage", "% serangan"), t == 0 ? Color.white : Red); y += 23; if (t > 0) { T(x, y, L("Rewards: +", "Imbalan: +") + 10 * t + L("% gold, +", "% emas, +") + 15 * t + L("% drops", "% jarahan"), Green); y += 23; } y += 8;
        if (open < PortHunt.MaxThreat) y = PortSkin.Note(x, y, 360, L("Level ", "Tingkat ") + (open + 1) + L(" opens at character level ", " terbuka di level karakter ") + PortHunt.NeedLevel(open + 1) + L(" with ", " dengan ") + PortHunt.NeedHunts(open + 1) + L(" finished contracts.", " kontrak selesai.")) + 6;
        y = PortSkin.Note(x, y, 360, L("With a path, mastery and tempered gear, the highest open level is about as hard as the original game or somewhat harder. Go one lower if fights drag on.", "Dengan jalur, penguasaan, dan perlengkapan tempaan, tingkat tertinggi yang terbuka kira-kira sesulit game asli atau sedikit lebih sulit. Turunkan satu bila pertarungan terasa berat.")) + 16; T(x, y, L("Finished contracts: ", "Kontrak selesai: ") + PortBuild.Get("hd"), Color.white); y += 32;
        PortHunt.Respawn = PortSkin.Toggle(x, y, 360, PortHunt.Respawn, L("Enemies return after 6 minutes", "Musuh muncul lagi setelah 6 menit")); PortSkin.Note(x + 27, y + 22, 330, L("Only where you are not nearby. Bosses and named foes stay dead.", "Hanya di tempat yang kautinggalkan. Bos dan tokoh bernama tetap mati."));
    }
}
