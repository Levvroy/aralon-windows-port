// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Tahap 4: tingkat ancaman, kontrak berburu, kemunculan ulang musuh, dan pendamping yang ikut naik level.
using System; using System.Collections; using System.Collections.Generic; using UnityEngine;

public static class PortHunt
{
    // ---- tingkat ancaman ----
    // Angka dari pertarungan otomatis di dalam game (diag/v2/war.py). Versi pertama (0,12/0,17) dari sim4.py terlalu berat: sim tidak memodelkan keahlian, yang tidak ikut naik bersama perlengkapan.
    public const int MaxThreat = 5; static readonly int[] needLv = { 0, 5, 15, 25, 35, 45 }, needHunt = { 0, 0, 2, 5, 9, 14 };
    public static float HpPer = 0.08f, DmgPer = 0.115f;
    static readonly Dictionary<ActorNPC, int> scaled = new Dictionary<ActorNPC, int>(), wasLevel = new Dictionary<ActorNPC, int>();
    public static void Clear() { scaled.Clear(); wasLevel.Clear(); seenAt.Clear(); }
    public static int Threat { get { return Mathf.Clamp(PortBuild.Get("threat"), 0, MaxThreat); } }
    public static int Open(ActorPlayer p) { int t = 0; while (t < MaxThreat && p.level >= needLv[t + 1] && PortBuild.Get("hd") >= needHunt[t + 1]) t++; return t; }
    public static int NeedLevel(int t) { return needLv[t]; } public static int NeedHunts(int t) { return needHunt[t]; }
    public static void SetThreat(int t) { PortBuild.Set("threat", Mathf.Clamp(t, 0, Open(StateMgr.instance.player))); }
    public static int ThreatOf(ActorNPC n) { int t; return n != null && scaled.TryGetValue(n, out t) ? t : 0; }
    public static float DamageOf(ActorNPC n) { return 1f + DmgPer * ThreatOf(n); }
    public static int Health(int hp, ActorNPC n) { int t = ThreatOf(n); return t == 0 ? hp : Mathf.RoundToInt(hp * (1f + HpPer * t)); }
    static void Raise(ActorNPC n, int lv)
    {
        int old = Mathf.Max(1, n.level); if (lv <= old) return; float at = 10 + lv / 3; foreach (int a in new int[] { ActorBase.ATT_STRENGTH, ActorBase.ATT_AGILITY, ActorBase.ATT_ENDURANCE, ActorBase.ATT_INTELLECT, ActorBase.ATT_SPIRIT }) if (n.getBaseAtt(a) < at) n.setBaseAtt(a, at);
        float d = n.getBaseAtt(ActorBase.ATT_DEFENSE); if (d > 0) n.setBaseAtt(ActorBase.ATT_DEFENSE, Mathf.Max(d, Mathf.Min(d * lv / old, Mathf.Min(4.7f * lv, 200f))));      // jenis perapal mantra tetap lebih lunak
        float p = n.getBaseAtt(ActorBase.ATT_ATTACK_POWER); n.setBaseAtt(ActorBase.ATT_ATTACK_POWER, Mathf.Max(p, lv * 2f + lv / 4)); n.level = lv;
    }
    public static void Scale(ActorNPC n, ActorPlayer p)
    {
        int t = Mathf.Min(Threat, Open(p)); if (t < 1 || scaled.ContainsKey(n)) return; bool full = n.currentHealth >= n.maxHealth; float part = n.maxHealth > 0 ? (float)n.currentHealth / n.maxHealth : 1f;
        scaled[n] = t; wasLevel[n] = n.level; Raise(n, p.level); n.calcDerivedStats(); n.currentHealth = full ? n.maxHealth : Mathf.Max(1, Mathf.RoundToInt(n.maxHealth * part)); n.currentMana = n.maxMana;
    }
    // Pendamping sewaan dulu berhenti di level bawaannya dan tertinggal jauh. Panggilan sihir tidak ikut: tingkatnya ditentukan keahlian.
    public static void Companion(ActorNPC n, ActorPlayer p)
    {
        if (n.isDead || n.isPlayerSummoned || p.level - 5 <= n.level) { if (n.isPet && !n.isDead) Refit(n); return; } int was = n.level; Raise(n, p.level - 5); n.calcDerivedStats(); n.currentHealth = n.maxHealth; if (!n.isPlayerSummoned && was != n.level) Debug.Log("Pendamping " + n.npc.name + " lv " + was + " -> " + n.level);
    }
    static void Refit(ActorNPC n) { int m = n.getMaxHealth(); if (m == n.maxHealth) return; bool full = n.currentHealth >= n.maxHealth; n.calcDerivedStats(); if (full) n.currentHealth = n.maxHealth; }

    // ---- kemunculan ulang ----
    public static bool Respawn = true; public static float RespawnSec = 360f; static float nextSweep; static readonly Dictionary<string, float> seenAt = new Dictionary<string, float>();
    // Game asli: musuh yang mati baru muncul lagi setelah pindah zona. Di sini tandanya dihapus setelah beberapa menit bila pemain jauh; bos dan tokoh unik tetap mati.
    static readonly System.Reflection.FieldInfo fKey = typeof(SpawnPoint).GetField("spawnStatusKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    static void Sweep(StateMgr s)
    {
        DataTable t = s.dataMgr.getDataTable(SpawnPoint.SPAWN_POINT_INFO_TABLE); if (t == null) return; List<string> back = null; Vector3 at = s.player.myTransform.position;
        foreach (DictionaryEntry e in t.htData)
        {
            string k = (string)e.Key; if (e.Value as string != "1") { seenAt.Remove(k); continue; } float w; if (!seenAt.TryGetValue(k, out w)) { seenAt[k] = Time.time; continue; } if (Time.time - w < RespawnSec) continue;
            string[] q = k.Split('_'); float x, z; if (q.Length != 3 || !float.TryParse(q[0], out x) || !float.TryParse(q[2], out z)) continue; x -= at.x; z -= at.z; if (x * x + z * z < 1600f) continue; if (back == null) back = new List<string>(); back.Add(k);
        }
        if (back != null) foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(SpawnPoint)))      // bos yang tidak bertanda unik juga tidak boleh dipanen tiap enam menit
        {
            SpawnPoint q = (SpawnPoint)o; string k = fKey.GetValue(q) as string; if (k == null || !back.Contains(k)) continue; bool boss = false;
            if (s.getZoneInfo().isTemplateZone) { Npc n = s.gameData.getNpc(s.getZoneInfo().getTemplateNpcId(q.npcTemplateTag) ?? ""); boss = n != null && n.isBoss; } else foreach (string id in q.npcIds) { Npc n = s.gameData.getNpc(id ?? ""); if (n != null && n.isBoss) boss = true; }
            if (boss) { back.Remove(k); seenAt[k] = float.MaxValue / 2f; }
        }
        if (back != null) foreach (string k in back) { t.htData[k] = "0"; seenAt.Remove(k); }
    }
    public static void Tick()
    {
        StateMgr s = StateMgr.instance; if (s == null || s.player == null || s.player.inventory == null || s.isPaused || s.cutSceneActive || Time.time < nextSweep && nextSweep - Time.time < 10f) return; nextSweep = Time.time + 5f; if (Respawn) Sweep(s); Ensure(s.player);
    }

    // ---- kontrak ----
    // Musuh, level tertinggi, dan tempat; disaring dari titik muncul di berkas scene (tanpa syarat quest, sedikitnya tiga titik).
    static readonly string[] foes = { "N0_young_wolf|1|ContSouthStart", "N179|2|ContSouth", "N4_bandit|3|ContSouth,caveBandits", "N45|5|ContSouth", "N18|6|ContSouth,caveBandits", "N31|6|caveWaterfall,ContSouth", "N76|7|ContSouth,caveWaterfall", "N77|7|caveWaterfall", "N20|9|GiantsDen", "N46|11|ContNorth", "N55|12|SewersOldTunnels", "N34|14|ContNorth", "N48|14|ContNorth", "N39|15|ContNorth", "N32|15|Tomb", "N184|18|TempleFirstFloor", "N58|21|ContDesert", "N68|21|TempleFirstFloor", "N69|22|TempleFirstFloor", "N149|23|ContNorth", "N35|24|Burrows", "N41|24|ContWest", "N43|25|ContWest,Warrens", "N42|26|Warrens", "N47|29|ContWest", "N60|29|CastleOutdoors,CastleDungeons", "N59|30|CastleOutdoors,CastleDungeons", "N49|32|ContDesert,FortressNew", "N50|34|ContDesert", "N5_young_grawl|34|Outlands,Cave3", "N13|35|Outlands", "N57|35|ContDesert", "N80|35|Outlands", "N8_grawl_warrio|35|Mines,DeepMines", "N12_minor_fire_e|36|Outlands", "N9_grawl_shaman|36|DeepMines,Mines", "N17|37|shadowSpire,MinesChasm", "N116|38|shadowSpire", "N217|42|swamp" };
    static string Place(string z)
    {
        bool d = PortLang.Id;
        switch (z)
        {
            case "ContSouthStart": return d ? "sekitar rumah awal" : "the area around your first home"; case "ContSouth": return d ? "wilayah selatan" : "the southern lands"; case "ContNorth": return d ? "wilayah utara" : "the northern lands"; case "ContWest": return d ? "wilayah barat" : "the western lands"; case "ContDesert": return d ? "gurun" : "the desert"; case "Outlands": return "Outlands"; case "swamp": return d ? "rawa" : "the swamp";
            case "caveBandits": return d ? "gua bandit" : "the bandit cave"; case "caveWaterfall": return d ? "gua air terjun" : "the waterfall cave"; case "GiantsDen": return d ? "sarang raksasa" : "the giants' den"; case "SewersOldTunnels": return d ? "terowongan tua di selokan" : "the old sewer tunnels"; case "Tomb": return d ? "makam" : "the tomb"; case "TempleFirstFloor": return d ? "kuil" : "the temple"; case "Burrows": return d ? "liang gnome" : "the burrows"; case "Warrens": return "Warrens";
            case "CastleOutdoors": return d ? "halaman kastel" : "the castle grounds"; case "CastleDungeons": return d ? "penjara kastel" : "the castle dungeons"; case "FortressNew": return d ? "benteng orc" : "the orc fortress"; case "Cave3": return d ? "gua grawl" : "the grawl cave"; case "Mines": return d ? "tambang" : "the mines"; case "DeepMines": return d ? "tambang dalam" : "the deep mines"; case "MinesChasm": return d ? "jurang tambang" : "the mine chasm"; case "shadowSpire": return "Shadowspire";
        }
        return z;
    }
    public class Hunt { public char type; public string id = "-"; public int need, have, lv; public string Pack() { return type + "|" + id + "|" + need + "|" + have + "|" + lv; } }
    public static Hunt Read(int i) { string[] q = PortBuild.GetS("h" + i).Split('|'); int a, b, c; if (q.Length != 5 || q[0].Length != 1 || !int.TryParse(q[2], out a) || !int.TryParse(q[3], out b) || !int.TryParse(q[4], out c)) return null; Hunt h = new Hunt(); h.type = q[0][0]; h.id = q[1]; h.need = a; h.have = b; h.lv = c; return h; }
    static void Write(int i, Hunt h) { PortBuild.SetS("h" + i, h.Pack()); }
    // Bunuhan yang lebih dari 10 level di bawah pemain tidak dihitung game (tanpa XP), jadi tanpa ancaman buruan seperti itu mustahil selesai.
    static bool Raised(ActorPlayer p) { return Mathf.Min(Threat, Open(p)) > 0; }
    static int FoeLevel(string id) { foreach (string f in foes) { string[] q = f.Split('|'); if (q[0] == id) return int.Parse(q[1]); } return 99; }
    static bool Stuck(ActorPlayer p, Hunt h) { return h.type == 'k' && !Raised(p) && FoeLevel(h.id) < p.level - 10; }
    static Hunt Roll(ActorPlayer p, int slot)
    {
        Hunt h = new Hunt(); h.lv = p.level; int k = slot == 0 ? 0 : UnityEngine.Random.Range(0, 100); if (k >= 55 && k < 70 && (!PortLoot.Elites || p.level < 5)) k = 0; if (k >= 55 && Has(k < 70 ? 'e' : k < 82 ? 's' : 'a', slot)) k = 0;      // dua kontrak sejenis akan dibayar dua kali oleh bunuhan yang sama
        if (k < 55)
        {
            List<string> c = new List<string>(); int lo = Raised(p) ? 1 : p.level - 7, min = Raised(p) ? 1 : p.level - 10; for (int w = 0; w < 50 && c.Count < 2; w += 3) { c.Clear(); foreach (string f in foes) { string[] q = f.Split('|'); int l = int.Parse(q[1]); if (l <= p.level + 3 && l >= Mathf.Max(min, lo - w) && !Taken(q[0], slot)) c.Add(q[0]); } }
            if (c.Count > 0) { h.type = 'k'; h.id = c[UnityEngine.Random.Range(0, c.Count)]; h.need = UnityEngine.Random.Range(6, 11); return h; }
        }
        else if (k < 70) { h.type = 'e'; h.need = UnityEngine.Random.Range(2, 4); return h; } else if (k < 82) { h.type = 's'; h.need = UnityEngine.Random.Range(5, 9); return h; }
        if (Has('a', slot)) { if (PortLoot.Elites && p.level >= 5 && !Has('e', slot)) { h.type = 'e'; h.need = UnityEngine.Random.Range(2, 4); return h; } if (!Has('s', slot)) { h.type = 's'; h.need = UnityEngine.Random.Range(5, 9); return h; } }
        h.type = 'a'; h.need = UnityEngine.Random.Range(12, 19); return h;
    }
    static bool Has(char type, int slot) { for (int i = 0; i < 3; i++) { Hunt h = i == slot ? null : Read(i); if (h != null && h.type == type) return true; } return false; }
    static bool Taken(string id, int slot) { Npc a = StateMgr.instance.gameData.getNpc(id); for (int i = 0; i < 3; i++) { if (i == slot) continue; Hunt h = Read(i); if (h == null || h.type != 'k') continue; Npc b = StateMgr.instance.gameData.getNpc(h.id); if (h.id == id || a != null && b != null && a.name == b.name) return true; } return false; }
    static void Ensure(ActorPlayer p) { if (PortBuild.Tab() == null) return; for (int i = 0; i < 3; i++) { Hunt h = Read(i); if (h == null || h.type == 'k' && p.gameData.getNpc(h.id) == null || h.have == 0 && (h.lv < p.level - 5 || Stuck(p, h))) Write(i, Roll(p, i)); } }
    public static int SwapCost(ActorPlayer p) { return 10 * p.level; }
    public static bool Swap(int i) { ActorPlayer p = StateMgr.instance.player; if (!PortBuild.Pay(p, SwapCost(p))) return false; Write(i, Roll(p, i)); return true; }
    public static string Title(Hunt h)
    {
        bool d = PortLang.Id; if (h.type == 'k') { Npc n = StateMgr.instance.gameData.getNpc(h.id); return (d ? "Buru " : "Hunt ") + h.need + " " + (n != null ? PortLang.T(n.name) : h.id); }
        if (h.type == 'e') return d ? "Kalahkan " + h.need + " musuh elite" : "Defeat " + h.need + " elite enemies"; if (h.type == 's') return d ? "Capai bunuhan beruntun " + h.need : "Reach a streak of " + h.need; return d ? "Kalahkan " + h.need + " musuh sepadan" : "Defeat " + h.need + " worthy foes";
    }
    public static string Hint(Hunt h)
    {
        bool d = PortLang.Id; if (h.type == 'e') return d ? "Cari musuh dengan cincin merah di kakinya." : "Look for foes with a red ring at their feet."; if (h.type == 's') return d ? "Jeda antar bunuhan paling lama 45 detik." : "No more than 45 seconds between kills."; if (h.type == 'a') return d ? "Paling rendah 10 level di bawahmu." : "No more than 10 levels below you."; if (Stuck(StateMgr.instance.player, h)) return d ? "Mereka terlalu lemah untukmu. Naikkan ancaman ke 1." : "They are too weak for you. Raise the threat to 1.";
        foreach (string f in foes) { string[] q = f.Split('|'); if (q[0] != h.id) continue; string t = ""; foreach (string z in q[2].Split(',')) t += (t == "" ? "" : d ? " atau " : " or ") + Place(z); return (d ? "Terlihat di " : "Seen in ") + t + "."; } return "";
    }
    public static int Gold(Hunt h) { return 20 * h.lv; } public static int Shards(Hunt h) { return 4 + h.lv / 4; } public static int Essence(Hunt h) { return 1 + h.lv / 20; }
    public static void OnKill(ActorNPC n, ActorPlayer p, bool el, bool boss)
    {
        int t = ThreatOf(n), was; if (t > 0) { n.inventory.gold = Mathf.RoundToInt(n.inventory.gold * (1f + 0.1f * t)); if (wasLevel.TryGetValue(n, out was) && n.level > was) n.inventory.gold += (n.level - was) * 2; }
        if (PortBuild.Fortune > 0) n.inventory.gold += Mathf.RoundToInt(n.inventory.gold * PortBuild.Fortune * PortBuild.FortunePer / 100f);
        int es = boss ? 3 : el && UnityEngine.Random.value < 0.4f ? 1 : 0; if (es > 0) { PortForge.Essence += es; PortHud.Feed("+" + es + PortLang.P(" essence", " esensi"), PortLoot.Col[3], PortForge.IconEssence); }
        int k = PortBuild.KillsOf(p, n.npc.id); int r = PortBuild.BeastRank(k); if (r > 0 && PortBuild.BeastRank(k - 1) < r) PortHud.Feed(PortLang.P("Bestiary: ", "Bestiari: ") + PortLang.T(n.npc.name) + " " + new string('I', r) + "  +" + PortBuild.BeastBonus(r) + PortLang.P("% damage", "% kerusakan"), PortSkin.Gold);
        for (int i = 0; i < 3; i++)
        {
            Hunt h = Read(i); if (h == null) continue; int before = h.have; Npc want = h.type == 'k' ? p.gameData.getNpc(h.id) : null;
            if (h.type == 'k' && want != null && want.name == n.npc.name) h.have++; else if (h.type == 'e' && el) h.have++; else if (h.type == 's') h.have = Mathf.Max(h.have, Mathf.Min(PortLoot.Streak, h.need)); else if (h.type == 'a') h.have++;
            if (h.have == before) continue; if (h.have < h.need) { Write(i, h); if (h.type != 'a' || h.have % 4 == 0) PortHud.Feed(Title(h) + "  " + h.have + "/" + h.need, PortSkin.Soft); continue; }
            Reward(p, h); Write(i, Roll(p, i));
        }
    }
    static void Reward(ActorPlayer p, Hunt h)
    {
        int open = Open(p); p.inventory.addGold(Gold(h)); PortForge.Shards += Shards(h); PortForge.Essence += Essence(h); int xp = StateMgr.calcKillXP(h.lv, h.lv) * 2; if (xp > 0) p.addXP(xp);
        PortHud.Feed(PortLang.P("Contract done: ", "Kontrak selesai: ") + Title(h), PortSkin.Gold, PortHud.IconGold); PortHud.Feed("+" + Gold(h) + PortLang.P(" gold, +", " emas, +") + Shards(h) + PortLang.P(" shards, +", " serpihan, +") + Essence(h) + PortLang.P(" essence", " esensi"), new Color(1f, 0.85f, 0.35f));
        if (UnityEngine.Random.value < 0.35f)
        {
            Item r = PortForge.RandomRune(h.lv < 15 ? 0 : h.lv < 32 ? 1 : 2); if (r != null) { if (p.inventory.addItemInstance(new ItemInstance(r)) >= 0) PortHud.Feed(r.name, PortLoot.Col[2], r.iconId); else { PortForge.Essence += 2; PortHud.Feed(PortLang.P("Bags full: rune turned into 2 essence", "Tas penuh: rune menjadi 2 esensi"), PortLoot.Col[3]); } }
        }
        PortBuild.Set("hd", PortBuild.Get("hd") + 1); if (Open(p) > open) PortHud.Feed(PortLang.P("Threat level unlocked: ", "Tingkat ancaman terbuka: ") + Open(p), new Color(1f, 0.45f, 0.35f));
    }
}
