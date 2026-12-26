// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Navigator tugas: untuk setiap tugas aktif, menentukan langkah berikutnya dan tempatnya. Memperhitungkan musuh, peti, pedagang, bahan racikan, buku,
// pengawalan, jam kejadian, pintu berkunci, dan penerbangan naga. Hanya membaca keadaan game; pilihan tugas memakai fitur lacak milik game yang tidak ikut disimpan.
using System; using System.Collections; using System.Collections.Generic; using UnityEngine;

public static class PortNav
{
    public class Goal
    {
        public QuestInstance inst; public string name = "", step = "", via = "", route = "", note = ""; public bool has, here, fly; public Vector3 pos;      // here = sasarannya sendiri, bukan pintu menuju ke sana
        internal Dictionary<string, bool> npc = new Dictionary<string, bool>(), loot = new Dictionary<string, bool>(), spot = new Dictionary<string, bool>(); internal ZoneEntrance door; internal string item; public readonly List<Vector3> foes = new List<Vector3>(); internal List<string> pass = new List<string>();
        internal void Clear() { npc.Clear(); loot.Clear(); spot.Clear(); door = null; item = null; pass.Clear(); has = here = false; via = route = ""; }
        public string Debug { get { return inst.quest.id + " | " + step + " | " + via + " | " + route + " | " + note + " | " + (has ? (here ? "di sini " : "pintu ") + pos.ToString("0") : "TANPA ARAH"); } }
    }
    public static readonly List<Goal> All = new List<Goal>(); public static Goal Cur;

    // ---- data tetap ----
    class Zone { public string name; public string[] doors, npc, loot; public List<Room> rooms = new List<Room>(); }
    class Room { public string id, name; public string[] npc, loot; }
    class Spot { public string zone, need; public Vector3 pos; }
    static Dictionary<string, Zone> zones; static Dictionary<string, List<Spot>> spots;
    static string[] Cut(string s) { return s == "" ? new string[0] : s.Split(','); }
    static string Norm(string z) { if (string.IsNullOrEmpty(z)) return ""; z = z.ToLower(); if (z.EndsWith("low2")) return z.Substring(0, z.Length - 4); return z.EndsWith("low") ? z.Substring(0, z.Length - 3) : z; }
    static void Load()
    {
        zones = new Dictionary<string, Zone>(); spots = new Dictionary<string, List<Spot>>(); System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
        foreach (string r in PortMapData.Zones) { string[] q = r.Split('|'); Zone z = new Zone(); z.name = q[1]; z.doors = Cut(q[2]); z.npc = Cut(q[3]); z.loot = Cut(q[4]); zones[q[0].ToLower()] = z; }
        foreach (string r in PortMapData.Rooms) { string[] q = r.Split('|'); Room m = new Room(); m.id = q[1].ToLower(); m.name = q[2]; m.npc = Cut(q[3]); m.loot = Cut(q[4]); Zone z; if (zones.TryGetValue(q[0].ToLower(), out z)) z.rooms.Add(m); }
        foreach (string r in PortMapData.Spots) { string[] q = r.Split('|'), v = q[2].Split(','); Spot s = new Spot(); s.zone = q[1].ToLower(); s.need = q[3]; s.pos = new Vector3(float.Parse(v[0], ci), float.Parse(v[1], ci), float.Parse(v[2], ci)); List<Spot> l; if (!spots.TryGetValue(q[0], out l)) spots[q[0]] = l = new List<Spot>(); l.Add(s); }
    }

    // ---- keadaan saat ini ----
    static string last; static StateMgr s; static ActorPlayer p; static GameDataLoader d; static string here; static bool inside; static Vector3 me; static ActorNPC[] actors; static LootableChest[] chests; static SpawnPoint[] spawns; static ZoneEntrance[] doors; static CraftStation[] stations; static Gate[] gates;
    static T[] Find<T>() where T : Component { UnityEngine.Object[] a = UnityEngine.Object.FindObjectsOfType(typeof(T)); T[] o = new T[a.Length]; for (int i = 0; i < a.Length; i++) o[i] = (T)a[i]; return o; }
    static string P(string en, string id) { return PortLang.P(en, id); }
    static bool Did(string a) { return p.achievementMgr.hasAchievement(a); }
    static bool Has(string item) { return p.inventory.getTotalItemQuantity(item) > 0; }
    static string NpcName(string id) { Npc n = d.getNpc(id); return n == null ? id : PortLang.T(n.name); }
    static string ItemName(string id) { Item i = d.getItem(id); return i == null ? id : i.name; }

    public static void Tick(StateMgr sm, ActorPlayer pl, ZoneInfo z)
    {
        if (zones == null) Load(); if (last != pl.charName) { last = pl.charName; Forget(); } s = sm; p = pl; d = sm.gameData; me = p.transform.position; here = Norm(Application.loadedLevelName); inside = z.isTemplateZone; All.Clear(); Cur = null;
        ArrayList l = new ArrayList(); p.questMgr.fillActiveQuests(l); if (l.Count == 0) return;
        actors = Find<ActorNPC>(); chests = Find<LootableChest>(); spawns = Find<SpawnPoint>(); doors = Find<ZoneEntrance>(); stations = Find<CraftStation>();gates = Find<Gate>();
        foreach (ZoneEntrance e in doors) if (!string.IsNullOrEmpty(e.keyItemId)) { string t = Norm(e.targetZoneId); if (e.currentLockLevel > 0) shut[t] = new string[] { e.keyItemId, PortLang.T(e.gameObject.name) + P(" is locked. Key: ", " terkunci. Kuncinya: ") + ItemName(e.keyItemId) + "." }; else shut.Remove(t); }
        int best = int.MinValue;
        foreach (QuestInstance q in l)
        {
            if (q.quest == null) continue; Goal g = new Goal(); g.inst = q; g.name = PortLang.T(q.quest.name); Solve(g); Locate(g, 0); All.Add(g);
            // Dipilih pemain lewat T atau menu tugas; bila belum, yang siap diserahkan, lalu yang terbaru.
            int v = q == p.questMgr.currentQuestToTrack ? int.MaxValue : q.tickStart + (q.isGoalsCompleted() ? 100000000 : 0); if (v > best) { best = v; Cur = g; }
        }
        All.Sort(delegate(Goal a, Goal b) { int c = a.inst.tickStart.CompareTo(b.inst.tickStart); return c != 0 ? c : string.CompareOrdinal(a.inst.quest.id, b.inst.quest.id); });
    }
    public static void Step(int n)
    {
        if (All.Count == 0) { PortMenu.Toast(P("No active quests", "Belum ada tugas aktif")); return; } int i = (Mathf.Max(0, All.IndexOf(Cur)) + n + All.Count) % All.Count; Cur = All[i]; p.questMgr.setCurrentQuestToTrack(Cur.inst.quest.id);
        PortMenu.Toast(P("Quest ", "Tugas ") + (i + 1) + "/" + All.Count + ": " + Cur.name);
    }

    // ---- langkah berikutnya ----
    static string Count(int a, int b) { return b > 1 ? " (" + Mathf.Min(a, b) + "/" + b + ")" : ""; }
    static int Kills(QuestGoal g) { Achievement a = p.achievementMgr.getAchievement(g.targetId, false); return a == null ? 0 : a.quantity; }
    static bool Done(QuestGoal g) { return g.goalType == QuestGoal.GOAL_TYPE_GATHER ? p.inventory.getTotalItemQuantity(g.targetId) >= g.quantity : g.goalType == QuestGoal.GOAL_TYPE_KILL ? Kills(g) >= g.quantity : Did(g.targetId); }
    static void Solve(Goal g)
    {
        Quest q = g.inst.quest; if (g.inst.isGoalsCompleted()) { if (!string.IsNullOrEmpty(q.endQuestNpcId)) Meet(g, q.endQuestNpcId); return; } bool first = true;
        foreach (string id in q.goalList)
        {
            QuestGoal t = d.getQuestGoal(id); if (t == null || Done(t)) continue;
            if (t.goalType == QuestGoal.GOAL_TYPE_KILL) foreach (ActorNPC n in actors) if (n.npc != null && !n.isDead && n.npc.id == t.targetId) g.foes.Add(n.transform.position);
            if (!first) continue; first = false;
            if (t.goalType == QuestGoal.GOAL_TYPE_KILL) { g.npc[t.targetId] = true; g.step = P("Defeat ", "Kalahkan ") + NpcName(t.targetId) + Count(Kills(t), t.quantity); }
            else if (t.goalType == QuestGoal.GOAL_TYPE_GATHER && t.targetId == q.itemOnAccept && !string.IsNullOrEmpty(q.endQuestNpcId)) Meet(g, q.endQuestNpcId);
            else if (t.goalType == QuestGoal.GOAL_TYPE_GATHER) Need(g, t.targetId, t.quantity, 0);
            else if (t.goalType == QuestGoal.GOAL_TYPE_ASK) Ask(g, t.targetId);
            else Event(g, t);
        }
        if (q.maxTicks > 0) { string w = P("Time left: ", "Sisa waktu: ") + PortLang.T(p.questMgr.getQuestTimeRemaining(q)); g.note = g.note == "" ? w : g.note + " " + w; }
    }
    static void Meet(Goal g, string npc) { g.npc[npc] = true; g.step = P("Talk to ", "Temui ") + NpcName(npc); }
    static void Event(Goal g, QuestGoal t)
    {
        string f = t.targetId; int cut = f.IndexOf('_'); List<Spot> l;
        if (cut > 1 && spots.ContainsKey("loc:" + f.Substring(cut + 1)))      // mengawal seseorang sampai ke suatu tempat
        {
            string who = f.Substring(0, cut); g.step = t.name; bool near = false; foreach (ActorNPC n in actors) if (n.npc != null && n.npc.id == who && !n.isDead && (n.transform.position - me).sqrMagnitude < 900f) near = true;
            if (near) { g.spot["loc:" + f.Substring(cut + 1)] = true; g.note = P("Stay close: ", "Jangan terlalu jauh: ") + NpcName(who) + P(" follows you.", " mengikutimu."); } else { g.npc[who] = true; g.note = P("Go to ", "Hampiri dulu ") + NpcName(who) + "."; } return;
        }
        if (spots.TryGetValue(f, out l))
        {
            string need = l[0].need; g.step = t.name; if (need.StartsWith("I") && !Has(need)) { Need(g, need, 1, 0); g.note = t.name; return; } g.spot[f] = true;
            if (need.IndexOf('-') > 0) { string[] h = need.Split('-'); if (!s.isInTimeWindow(int.Parse(h[0]), int.Parse(h[1]))) g.note = P("Only happens between ", "Hanya terjadi pukul ") + h[0] + P(":00 and 0", ".00 sampai 0") + h[1] + P(":00. You can wait on the map screen.", ".00. Kau bisa menunggu lewat layar Peta."); } return;
        }
        if (d.getTopic(f) != null) { Ask(g, f); return; } foreach (DictionaryEntry e in d.htData) { Topic k = e.Value as Topic; if (k != null && k.gameFlag == f) { Ask(g, k.id); return; } } g.step = t.name;
    }
    // Topik bisa dimiliki orang, dimuat di buku atau surat, atau muncul di bawah topik lain.
    static void Ask(Goal g, string topic) { string root = topic; for (int i = 0; i < 5; i++) { if (Owner(g, topic, root)) return; string up = null; foreach (DictionaryEntry e in d.htData) { Topic k = e.Value as Topic; if (k != null && k.topicList != null && k.topicList.Contains(root)) { up = k.id; break; } } if (up == null) break; root = up; } Topic t = d.getTopic(topic); g.step = t == null ? "" : t.name; }
    static bool Owner(Goal g, string topic, string root)
    {
        Topic t = d.getTopic(root), leaf = d.getTopic(topic); if (t == null || leaf == null) return false; if (!string.IsNullOrEmpty(t.npcOwnerId)) { g.npc[t.npcOwnerId] = true; g.step = P("Ask ", "Tanyai ") + NpcName(t.npcOwnerId) + ": " + leaf.name; return true; }
        foreach (Item i in Item.ListAll) if (i.topicList != null && i.topicList.Contains(root)) { if (Has(i.id)) { g.step = P("Read ", "Baca ") + i.name; g.note = P("It is in your bags (", "Ada di dalam tasmu (") + PortWin.KeyName(PortWin.Key[18]) + ")."; if (root != topic) g.note += P(" Choose: ", " Pilih: ") + leaf.name; } else { Need(g, i.id, 1, 0); g.step = P("Find and read ", "Cari lalu baca ") + "\"" + i.name + "\""; } return true; } return false;
    }
    static void Need(Goal g, string id, int qty, int deep)
    {
        int have = p.inventory.getTotalItemQuantity(id); string n = ItemName(id) + Count(have, qty);
        if (spots.ContainsKey("fish:" + id)) { g.spot["fish:" + id] = true; g.step = P("Catch ", "Pancing ") + n; bool pole = false; foreach (ItemSlot q in p.inventory.slot) if (q != null && !q.isEmpty && q.itemInstance.item.isFishingPole()) pole = true; if (!pole) g.note = P("You need a fishing pole.", "Kau butuh alat pancing."); return; }
        Sources(id, g.npc, g.loot); g.item = id; if (g.loot.Count > 20) foreach (string x in new string[] { "L55", "L56", "L57", "L58" }) g.loot.Remove(x);      // rumah berkunci dan peti serikat bukan tempat mencari permata
        if (g.npc.Count + g.loot.Count > 0)
        {
            g.step = P("Find ", "Cari ") + n; List<string> sell = new List<string>(), drop = new List<string>(); foreach (string x in g.npc.Keys) { Npc k = d.getNpc(x); if (k == null) continue; List<string> o = k.isMerchant ? sell : drop; string w = PortLang.T(k.name); if (!o.Contains(w)) o.Add(w); }
            if (sell.Count > 0 && sell.Count < 4) g.note = P("Sold by ", "Dijual ") + string.Join(", ", sell.ToArray()) + "."; else if (drop.Count > 0 && drop.Count < 4) g.note = P("Carried by ", "Dibawa ") + string.Join(", ", drop.ToArray()) + "."; else if (g.loot.Count > 20) g.note = P("Found by chance in many chests.", "Bisa muncul di banyak peti."); return;
        }
        if (deep > 1) return;
        foreach (DictionaryEntry e in d.htData)
        {
            Recipe r = e.Value as Recipe; if (r == null || r.itemId != id) continue;
            if (!p.craftingMgr.hasRecipe(r.id)) foreach (DictionaryEntry f in d.htData) { Topic t = f.Value as Topic; if (t != null && t.recipeId == r.id) { Ask(g, t.id); g.note = P("Teaches you to make ", "Mengajarkan cara membuat ") + ItemName(id) + "."; return; } }
            foreach (string q in r.itemsRequired) { int c = r.getItemReqQuantity(q); if (p.inventory.getTotalItemQuantity(q) >= c) continue; Need(g, q, c, deep + 1); g.note = (P("Ingredient for ", "Bahan untuk ") + ItemName(id) + ". " + g.note).Trim(); return; }
            g.item = null; g.loot["craft" + r.craftStation] = true; g.step = P("Make ", "Racik ") + n; g.note = PortLang.T(r.getCraftStationDesc()); return;
        }
        g.step = P("Find ", "Cari ") + n;
    }
    static readonly Dictionary<string, string[][]> sources = new Dictionary<string, string[][]>(); static GameDataLoader sourcesOf;
    static void Sources(string item, Dictionary<string, bool> npc, Dictionary<string, bool> loot)      // siapa atau peti mana yang memuat sebuah benda
    {
        if (sourcesOf != d) { sourcesOf = d; sources.Clear(); } string[][] r;
        if (!sources.TryGetValue(item, out r))
        {
            List<string> n = new List<string>(), c = new List<string>();
            foreach (DictionaryEntry e in d.htData) { Loot q = e.Value as Loot; if (q == null) continue; foreach (string sl in q.lootSlotList) { LootSlot x = d.getLootSlot(sl); if (x != null && x.itemList.Contains(item)) { c.Add(q.id); break; } } }
            foreach (Npc x in Npc.ListAll) if (c.Contains(x.lootId)) n.Add(x.id); r = new string[][] { n.ToArray(), c.ToArray() }; sources[item] = r;
        }
        foreach (string x in r[0]) npc[x] = true; foreach (string x in r[1]) loot[x] = true;
    }

    // ---- tempatnya ----
    // Tanaman baru berisi saat dipetik; peti lain isinya sudah pasti sejak zona dimuat, jadi dapat diperiksa.
    static readonly System.Reflection.FieldInfo Picked = typeof(LootableChest).GetField("tempChestHasSpawned", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
    static bool Holds(LootableChest c, string item) { if (c.inventory == null) return true; if (c.onZoneResetContents && !(bool)Picked.GetValue(c)) return true; return item == null ? !c.isEmpty() : c.inventory.getTotalItemQuantity(item) > 0; }
    // Diingat selama bermain supaya pemain tidak disuruh bolak-balik: peti yang sudah terbukti kosong dan pintu yang terbukti terkunci.
    static readonly Dictionary<string, bool> spent = new Dictionary<string, bool>(); static readonly Dictionary<string, string[]> shut = new Dictionary<string, string[]>();
    public static void Forget() { spent.Clear(); shut.Clear(); }
    static bool Loots(string zone, string[] a, Goal g) { foreach (string x in a) if (g.loot.ContainsKey(x) && !spent.ContainsKey(zone + "|" + x + "|" + g.item)) return true; return false; }
    static bool Any(string[] a, Dictionary<string, bool> want) { foreach (string x in a) if (!string.IsNullOrEmpty(x) && (want.ContainsKey(x) || x == "N92?" && want.ContainsKey("N92") && Did("gf_won_game"))) return true; return false; }
    static bool SpotIn(Goal g, string zone) { foreach (string k in g.spot.Keys) foreach (Spot x in spots[k]) if (x.zone == zone) return true; return false; }
    static bool Open(string s) { return string.IsNullOrEmpty(s); }
    static bool Spawns(SpawnPoint c)
    {
        QuestMgr q = p.questMgr; return (Open(c.conditionHasQuestId) || q.isActive(c.conditionHasQuestId)) && (Open(c.conditionCompletedQuestId) || q.isCompleted(c.conditionCompletedQuestId)) && (Open(c.conditionNotCompletedQuestId) || !q.isCompleted(c.conditionNotCompletedQuestId))
            && (Open(c.conditionGameFlag) || Did(c.conditionGameFlag)) && (Open(c.conditionNotGameFlag) || !Did(c.conditionNotGameFlag)) && (c.hourStart < 0 || c.hourEnd < 0 || s.isInTimeWindow(c.hourStart, c.hourEnd));
    }
    static void Near(Goal g, Vector3 v, ref float best) { float k = (v - me).sqrMagnitude; if (k < best) { best = k; g.pos = v; g.has = true; } }
    static bool Leads(ZoneEntrance e, Goal g)
    {
        if (e.isTemplateExit) return false; string t = Norm(e.targetZoneId); if (Any(new string[] { e.templateNpcId1, e.templateNpcId2, e.templateNpcId3, e.templateNpcId4 }, g.npc) || Loots(t, new string[] { e.templateChestId1, e.templateChestId2, e.templateChestId3, e.templateChestId4 }, g)) return true;
        if (SpotIn(g, t)) return true; Zone z; if (zones.TryGetValue(here, out z)) foreach (Room m in z.rooms) if (m.id == t && m.name == e.gameObject.name && Loots(t, m.loot, g)) return true; return false;
    }
    static void Locate(Goal g, int deep)
    {
        if (g.npc.Count + g.loot.Count + g.spot.Count == 0) return; float best = float.MaxValue;
        foreach (ActorNPC n in actors) if (n.npc != null && !n.isDead && g.npc.ContainsKey(n.npc.id)) Near(g, n.transform.position, ref best);
        Dictionary<string, bool> full = new Dictionary<string, bool>(); foreach (LootableChest c in chests) if (!string.IsNullOrEmpty(c.lootId) && g.loot.ContainsKey(c.lootId)) { if (Holds(c, g.item)) { full[c.lootId] = true; Near(g, c.transform.position, ref best); } else if (!full.ContainsKey(c.lootId) && !c.onZoneResetContents) full[c.lootId] = false; }
        foreach (KeyValuePair<string, bool> f in full) if (f.Value) spent.Remove(here + "|" + f.Key + "|" + g.item); else spent[here + "|" + f.Key + "|" + g.item] = true;
        foreach (CraftStation c in stations) if (g.loot.ContainsKey("craft" + (int)c.craftStationType)) Near(g, c.transform.position, ref best);
        foreach (string k in g.spot.Keys) foreach (Spot x in spots[k]) if (x.zone == here) Near(g, x.pos, ref best);
        if (!g.has && !inside) foreach (SpawnPoint c in spawns) if (c.npcIds != null && Any(c.npcIds, g.npc) && Spawns(c)) Near(g, c.transform.position, ref best);
        g.here = g.has; if (!g.has) Route(g, ref best); if (!g.has) { Zone z; if (zones.TryGetValue(here, out z) && !inside && (Any(z.npc, g.npc) || Any(z.loot, g.loot)) && g.note == "") g.note = P("Nothing left in this area right now. Leave and come back later.", "Di daerah ini sedang kosong. Coba keluar lalu kembali lagi."); return; }
        if (deep > 1) return; foreach (string z in g.pass) { string[] k; if (shut.TryGetValue(z, out k) && !Has(k[0]) && Key(g, k[0], k[1], deep)) return; }
        Obstacles(g, deep);
    }
    static void Route(Goal g, ref float best)
    {
        foreach (ZoneEntrance e in doors) if (Leads(e, g)) { float o = best; Near(g, e.transform.position, ref best); if (best < o) g.door = e; }
        if (g.has) { g.via = PortLang.T(g.door.gameObject.name); return; }
        string from = here; if (inside) { DataTable t = s.dataMgr.getDataTable(ZoneEntrance.getDataTableId(s.getZoneInfo().getZoneId())); string back = t != null ? t.htData[ZoneEntrance.TEMPLATE_RETURN_ZONE_ID] as string : null; from = back != null ? Norm(back) : ""; }
        string first; List<string> names = Path(from, inside, g, out first); if (names == null) names = new List<string>();
        foreach (ZoneEntrance e in doors) if (inside ? e.isTemplateExit : !e.isTemplateExit && first != null && Norm(e.targetZoneId) == first) { float o = best; Near(g, e.transform.position, ref best); if (best < o) g.door = e; }
        if (!g.has && inside) foreach (ZoneEntrance e in doors) { float o = best; Near(g, e.transform.position, ref best); if (best < o) g.door = e; }
        if (!g.has && !inside) foreach (ZoneEntrance e in doors) if (Norm(e.targetZoneId) == here) { float o = best; Near(g, e.transform.position, ref best); if (best < o) g.door = e; }      // medan rendah: Kerajaan Selatan terbelah dua scene
        if (!g.has) return; g.via = PortLang.T(g.door.gameObject.name); if (names.Count > 0) g.route = string.Join(" > ", names.ToArray());
    }
    // Rute dengan pintu paling sedikit. first = zona di balik pintu pertama; hasilnya nama tempat yang dilewati sampai sasaran, null bila tidak ada jalan.
    static List<string> Path(string from, bool self, Goal g, out string first)
    {
        Dictionary<string, string> prev = new Dictionary<string, string>(); Queue<string> l = new Queue<string>(); prev[from] = null; l.Enqueue(from); first = null;
        while (l.Count > 0)
        {
            string k = l.Dequeue(); Zone z; if (!zones.TryGetValue(k, out z)) continue; string room = null; bool hit = false;
            if (k != from || self) { hit = Any(z.npc, g.npc) || Loots(k, z.loot, g) || SpotIn(g, k); if (!hit) foreach (Room m in z.rooms) if (Any(m.npc, g.npc) || Loots(m.id, m.loot, g) || SpotIn(g, m.id)) { hit = true; room = m.name; g.pass.Add(m.id); break; } }
            if (hit) { List<string> o = new List<string>(); if (room != null) o.Add(PortLang.T(room)); while (k != null && (k != from || self)) { g.pass.Add(k); string n = PortLang.T(zones[k].name); if (o.Count == 0 || o[0] != n) o.Insert(0, n); first = k; k = prev[k]; } return o; }
            foreach (string t in z.doors) { string w = Norm(t); if (!prev.ContainsKey(w)) { prev[w] = k; l.Enqueue(w); } }
        }
        return null;
    }

    // ---- halangan di jalan: gerbang dan pintu berkunci, serta tempat yang hanya bisa dicapai lewat udara ----
    static bool Key(Goal g, string key, string note, int deep)
    {
        if (string.IsNullOrEmpty(key) || Has(key)) return false; Goal k = new Goal(); k.inst = g.inst; Need(k, key, 1, 0); Locate(k, deep + 1); if (!k.has) { g.note = note; return true; }
        g.step = k.step; g.note = note; g.pass = k.pass; g.pos = k.pos; g.here = k.here; g.door = k.door; g.via = k.via; g.route = k.route; if (k.fly) { g.note += " " + k.note; } return true;
    }
    static void Obstacles(Goal g, int deep)
    {
        string to = g.door != null ? Norm(g.door.targetZoneId) : ""; bool up = here.StartsWith("temple") && (to == "templesecondfloor" || to == "templethirdfloor");
        foreach (Gate t in gates) if (!t.isOpen && !string.IsNullOrEmpty(t.keyItemId) && t.lockLevel > 0 && (up || g.here && (t.transform.position - g.pos).magnitude < 15f) && !Has(t.keyItemId)) { if (Key(g, t.keyItemId, P("A locked gate is in the way. Key: ", "Jalannya tertutup gerbang. Kuncinya: ") + ItemName(t.keyItemId) + ".", deep)) return; }
        ZoneEntrance e = g.door;
        if (e != null && e.currentLockLevel > 0)
        {
            if (!string.IsNullOrEmpty(e.keyItemId)) { if (Key(g, e.keyItemId, PortLang.T(e.gameObject.name) + P(" is locked. Key: ", " terkunci. Kuncinya: ") + ItemName(e.keyItemId) + ".", deep)) return; }
            else if (e.hourUnlocked >= 0) g.note = P("Closed until ", "Tutup sampai pukul ") + e.hourUnlocked + P(":00.", ".00."); else g.note = P("The door is locked (level ", "Pintunya terkunci (tingkat ") + e.currentLockLevel + ").";
        }
        if (here == "contdesert" && (to == "templefirstfloor" || g.here && g.loot.ContainsKey("L205"))) Fly(g, "N187", deep); else if (here == "outlands" && to == "shadowspire") Fly(g, "N79", deep);
    }
    static Vector3 Landing(DragonMountSpawner m) { GameObject n = m.trackStartNode; Vector3 v = m.transform.position; for (int i = 0; n != null && i < 200; i++) { v = n.transform.position; TrackNode t = (TrackNode)n.GetComponent(typeof(TrackNode)); n = t != null ? t.objNextNode : null; } return v; }
    static void Fly(Goal g, string dragon, int deep)
    {
        if ((g.pos - me).magnitude < 150f) return; DragonMountSpawner[] a = Find<DragonMountSpawner>(); DragonMountSpawner m = null; float best = float.MaxValue; foreach (DragonMountSpawner x in a) { float k = (Landing(x) - g.pos).magnitude; if (k < best) { best = k; m = x; } } if (m == null) return;
        if (!Open(m.condGameFlag) && !Did(m.condGameFlag)) { string to = g.via; g.Clear(); Meet(g, dragon); Topic t = d.getTopic(m.condGameFlag); Locate(g, 2); g.note = P("Only a dragon can take you there.", "Ke sana hanya bisa naik naga.") + (t != null ? P(" Ask: ", " Pilih percakapan: ") + t.name + "." : ""); g.fly = true; return; }
        if ((m.transform.position - me).magnitude > 250f) foreach (DragonMountSpawner x in a) if (x != m && (Landing(x) - m.transform.position).magnitude < 200f) m = x;
        g.pos = m.transform.position; g.here = false; g.fly = true; g.via = PortLang.T(m.mountName); g.note = P("Fly from here: ride ", "Terbang dari sini: naiki ") + PortLang.T(m.mountName) + ".";
    }
}
