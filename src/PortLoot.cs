// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Loot bervariasi: item ajaib dengan stat acak, bonus drop, streak berburu, musuh elite, ambil cepat.
// Save hanya menyimpan ID item. Item ajaib memakai ID "<id asli>~<tingkat><benih hex>", statnya dihitung ulang dari ID itu saat dimuat.
using System; using System.Collections; using System.Collections.Generic; using System.Reflection; using UnityEngine;

public static class PortLoot
{
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    public static bool Variety = true, Elites = true, Quick = true;
    public static readonly Color[] Col = { Color.white, new Color(0.45f, 0.95f, 0.4f), new Color(0.4f, 0.65f, 1f), new Color(0.8f, 0.45f, 1f), new Color(1f, 0.65f, 0.15f) };
    public static string Rarity(int r) { string[] e = { "", "Uncommon", "Rare", "Epic", "Legendary" }, i = { "", "Istimewa", "Langka", "Pusaka", "Legenda" }; return PortLang.Id ? i[r] : e[r]; }

    // ---- item dan efek buatan ----
    public static GameDataLoader owner; static readonly Dictionary<string, Item> items = new Dictionary<string, Item>(); static readonly Dictionary<string, Effect> effects = new Dictionary<string, Effect>();
    static readonly FieldInfo fData = typeof(GameDataLoader).GetField("htData", BF);
    public static bool IsVirtual(string id) { return id != null && (id.IndexOf('~') > 0); }
    public static int RarityOf(Item i) { if (i == null || i.id == null) return 0; int q = i.id.IndexOf('~'); return q > 0 && q + 1 < i.id.Length ? Mathf.Clamp(i.id[q + 1] - '0', 0, 4) : 0; }
    // atribut: 0 Str, 1 Agi, 2 End, 3 Int, 4 Spi, 9 Health, 10 Energy, 25 Critical, 29 Parry, 35 Fire resist, 36 Nature resist, 39 Ice resist
    static readonly int[] Att = { 0, 1, 2, 3, 4, 9, 10, 25, 29, 35, 36, 39 };
    // Atribut yang boleh muncul per slot (nomor urut di Att). Tanpa batas ini Agility, Critical, dan Parry menumpuk dari sepuluh slot sampai musuh nyaris tak bisa mengenai pemain.
    static readonly int[][] SlotAtt = { new int[] { 2, 5, 4, 3, 9, 10, 11 }, new int[] { 0, 3, 7, 1 }, new int[] { 0, 3, 1, 7, 8, 5, 6 }, new int[] { 2, 5, 6, 4 }, new int[] { 4, 3, 6, 5, 9, 10, 11 }, new int[] { 0, 1, 2, 3, 4, 5, 6 }, new int[] { 0, 3, 2, 8, 7, 5, 6 }, new int[] { 1, 2, 4, 6 }, new int[] { 0, 2, 5, 3 }, new int[] { 3, 4, 5, 6, 9, 10, 11 } };
    static readonly string[] Pre = { "Mighty", "Swift", "Stalwart", "Wise", "Serene", "Vital", "Arcane", "Deadly", "Guarding", "Fireproof", "Mossbound", "Frostproof" };
    static readonly string[] Suf = { "of the Bear", "of the Fox", "of the Ox", "of the Owl", "of the Stag", "of Life", "of the Stars", "of Ruin", "of Warding", "of Embers", "of the Grove", "of Winter" };
    static readonly string[] PreId = { "Perkasa", "Gesit", "Tangguh", "Bijak", "Tenteram", "Bugar", "Gaib", "Mematikan", "Penjaga", "Tahan Api", "Berlumut", "Tahan Beku" };
    static readonly string[] SufId = { "Beruang", "Rubah", "Lembu", "Burung Hantu", "Rusa", "Kehidupan", "Bintang", "Kehancuran", "Penangkal", "Bara", "Rimba", "Musim Dingin" };
    static readonly string[] Leg = { "Nightfang", "Dawnkeeper", "Stormcall", "Ashbringer's", "Oathbound", "Wyrmheart", "Duskwarden", "Kingsfall", "Starforged", "Grimward", "Elderoak", "Ravenmark" };

    public static Item GetItem(GameDataLoader d, string id)
    {
        if (owner != d) { owner = d; items.Clear(); }
        Item v; if (items.TryGetValue(id, out v)) return v; v = Compose(d, id); if (v != null) items[id] = v; return v;
    }
    // Menyusun benda ajaib dari ID tanpa menyimpannya (dipakai bengkel untuk mencari hasil racik ulang).
    public static Item Compose(GameDataLoader d, string id)
    {
        Item v;
        int q = id.IndexOf('~'); Item b = d.getItem(id.Substring(0, q)); if (b == null) return null;
        int r = 1; uint s = 1; try { r = Mathf.Clamp(id[q + 1] - '0', 1, 4); s = Convert.ToUInt32(id.Substring(q + 2), 16); } catch (Exception) { }
        s = s * 2654435761u + 12345u; v = (Item)typeof(object).GetMethod("MemberwiseClone", BF).Invoke(b, null);
        int tier = Tier(b);
        List<int> pool = new List<int>(); bool caster = b.itemType == Item.ITEM_TYPE_ROBES || b.itemType == Item.ITEM_TYPE_STAFF; bool martial = b.isWeaponAny() && !caster || b.itemType == Item.ITEM_TYPE_HEAVY_ARMOR || b.itemType == Item.ITEM_TYPE_MEDIUM_ARMOR || b.itemType == Item.ITEM_TYPE_SHIELD;
        foreach (int i in SlotAtt[b.slot]) { if (caster && (i == 0 || i == 1 || i == 7 || i == 8)) continue; if (martial && (i == 3 || i == 6)) continue; pool.Add(i); }
        // Angka hasil simulasi balance/sim.py (kebijakan v3c): pemain 1,1-1,3x lebih kuat dari game asli sampai level 40, bukan 3-4x seperti versi pertama.
        ArrayList l = new ArrayList(b.effectList); int first = -1, count = r < 3 ? 1 : 2, up = (r >= 2 ? 1 : 0) + (r == 4 ? 1 : 0); int[] flat = { 15, 30, 50, 75 }, flatUp = { 8, 12, 18, 25 };
        for (int n = 0; n < count && pool.Count > 0; n++)
        {
            int at = (int)(Next(ref s) % (uint)pool.Count), a = pool[at]; pool.RemoveAt(at); if (first < 0) first = a; int att = Att[a], roll = (int)(Next(ref s) % 3u), val;
            if (att == 9 || att == 10) val = flat[tier - 1] + up * flatUp[tier - 1] + roll * 5; else if (att == 25) val = 1 + (tier > 2 ? 1 : 0) + (r == 4 ? 1 : 0) + (roll == 2 ? 1 : 0); else if (att == 29) val = 2 + (tier > 2 ? 1 : 0) + up + (roll == 2 ? 1 : 0); else if (att >= 35) val = 2 + tier + up + roll; else val = 1 + (tier > 2 && roll > 0 ? 1 : 0) + (r == 4 ? 1 : 0);
            l.Add("px~" + att + "~" + val);
        }
        float[] pw = { 1f, 1.03f, 1.06f, 1.09f, 1.12f }, gd = { 1f, 1.2f, 1.5f, 2f, 3f }; int[] step = { 0, 1, 1, 2, 2 };
        v.id = id; v.effectList = l; if (b.power > 0) v.power = Mathf.Max(b.power + step[r], Mathf.RoundToInt(b.power * pw[r])); v.goldValue = Mathf.RoundToInt(b.goldValue * gd[r]) + 2 * r;
        v.name = PortLang.Id ? NameId(b, r, first, ref s) : NameEn(b, r, first, ref s);
        return v;
    }
    static string NameEn(Item b, int r, int first, ref uint s)
    {
        if (r < 3) return Pre[first] + " " + b.name; if (r == 3) return b.name + " " + Suf[first];
        int of = b.name.IndexOf(" of ", StringComparison.OrdinalIgnoreCase); string[] w = (of > 0 ? b.name.Substring(0, of) : b.name).Split(' '); return Leg[Next(ref s) % (uint)Leg.Length] + " " + w[w.Length - 1];
    }
    // Bahasa Indonesia: benda dulu, baru sifatnya. Jenis dua kata (Sarung Tangan, Pelindung Kaki) tidak dipotong.
    static string NameId(Item b, int r, int first, ref uint s)
    {
        if (r < 3) return b.name + " " + PreId[first]; if (r == 3) return b.name + " " + SufId[first];
        string l = Leg[Next(ref s) % (uint)Leg.Length].Replace("'s", ""); string[] w = b.name.Split(' '); return (w.Length > 1 && (w[0] == "Sarung" || w[0] == "Pelindung" || w[0] == "Anak") ? w[0] + " " + w[1] : w[0]) + " " + l;
    }
    // Nomor kekuatan legenda (urutan nama di Leg), -1 bila bukan benda legenda.
    public static int LegendIndex(Item i) { if (RarityOf(i) != 4) return -1; for (int k = 0; k < Leg.Length; k++) if (i.name.Contains(Leg[k].Replace("'s", ""))) return k; return -1; }
    public static Item BaseOf(Item i) { if (i == null) return null; int q = i.id.IndexOf('~'); return q > 0 ? owner.getItem(i.id.Substring(0, q)) : i; }
    public static int Tier(Item b) { return b.goldValue < 60 ? 1 : b.goldValue < 160 ? 2 : b.goldValue < 420 ? 3 : 4; }
    static uint Next(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s >> 3; }
    public static Effect GetEffect(GameDataLoader d, string id)
    {
        Effect e; if (effects.TryGetValue(id, out e)) return e; string[] p = id.Split('~'); if (p.Length != 3) return null;
        e = new Effect(); e.id = id; e.name = id; e.type = Effect.EFFECT_INCREASE_ATTRIBUTE; e.effectDataInt = int.Parse(p[1]); e.minPower = e.maxPower = int.Parse(p[2]); e.reapply = false; e.revertOnRemove = true; e.effectData = ""; effects[id] = e; return e;
    }

    // ---- tabel "item apa yang wajar untuk level berapa", dibangun dari loot asli ----
    static readonly List<KeyValuePair<int, string>> pool = new List<KeyValuePair<int, string>>(); static readonly Dictionary<string, bool> questItem = new Dictionary<string, bool>();
    public static void Index(GameDataLoader d)
    {
        Hashtable h = (Hashtable)fData.GetValue(d); pool.Clear(); questItem.Clear(); items.Clear(); owner = d; Dictionary<string, int> seen = new Dictionary<string, int>();
        foreach (object o in h.Values) { QuestGoal g = o as QuestGoal; if (g != null && g.targetId != null) questItem[g.targetId] = true; Quest qq = o as Quest; if (qq != null) { foreach (string x in qq.itemList) questItem[x] = true; if (!string.IsNullOrEmpty(qq.itemOnAccept)) questItem[qq.itemOnAccept] = true; } }
        foreach (object o in h.Values)
        {
            Npc n = o as Npc; if (n == null || n.isMerchant || string.IsNullOrEmpty(n.lootId)) continue; Loot l = h[n.lootId] as Loot; if (l == null) continue; int lv = (n.minLevel + n.maxLevel) / 2;
            foreach (string sid in l.lootSlotList) { LootSlot ls = h[sid] as LootSlot; if (ls == null || ls.itemList.Count < 3) continue; foreach (string id in ls.itemList) { Item it = h[id] as Item; int was; if (Fits(it) && (!seen.TryGetValue(id, out was) || lv < was)) seen[id] = lv; } }
        }
        foreach (KeyValuePair<string, int> k in seen) pool.Add(new KeyValuePair<int, string>(k.Value, k.Key));
        // Game tidak punya nama untuk atribut ini, sehingga efeknya tampil sebagai "+6%" saja.
        int[] ai = PortLang.Id ? new int[] { 25, 29, 35, 36, 39, 28, 0, 1, 2, 3, 4, 8, 9, 10, 26, 27 } : new int[] { 25, 29, 35, 36, 39, 28 }; string[] an = PortLang.Id ? new string[] { "Kritis", "Tangkis", "TahanApi", "TahanRacun", "TahanEs", "Perisai", "Kekuatan", "Kelincahan", "Ketahanan", "Kecerdasan", "Kebatinan", "Zirah", "Kesehatan", "Tenaga", "Memancing", "Menyelinap" } : new string[] { "Crit", "Parry", "FireRes", "NatureRes", "IceRes", "Block" };
        for (int i = 0; i < ai.Length; i++) if (ai[i] < Effect.effectAttDesc.Length && (PortLang.Id || string.IsNullOrEmpty(Effect.effectAttDesc[ai[i]]))) Effect.effectAttDesc[ai[i]] = an[i];
        Debug.Log("PortLoot: " + pool.Count + " perlengkapan dalam tabel level");
    }
    public static bool Fits(Item i)
    {
        return i != null && i.slot >= 0 && i.slot < 10 && i.stackSize <= 1 && !i.isArrows() && !i.isTorch() && !i.isFishingPole() && string.IsNullOrEmpty(i.startQuestId) && (i.topicList == null || i.topicList.Count == 0)
            && !IsVirtual(i.id) && !questItem.ContainsKey(i.id) && !PortLang.En(i).StartsWith("OLD");
    }
    public static string Make(string id, int r) { return id + "~" + r + UnityEngine.Random.Range(0, 0xFFFFF).ToString("X"); }
    static int RollRarity(float luck)      // luck 0..1 menggeser peluang ke tingkat tinggi
    {
        float x = UnityEngine.Random.value; float l = 0.01f + 0.03f * luck, e = l + 0.05f + 0.07f * luck, r = e + 0.20f + 0.12f * luck; return x < l ? 4 : x < e ? 3 : x < r ? 2 : 1;
    }

    // ---- sisipan di Loot.generateLootItems ----
    static ActorNPC ctx; public static void Begin(ActorNPC n) { ctx = n; }
    public static ArrayList Roll(ArrayList l)
    {
        ActorNPC n = ctx; ctx = null; if (!Variety || l == null || owner == null) return l; bool shop = n != null && n.npc != null && n.npc.isMerchant; float chance = shop ? 0.10f : 0.15f;
        for (int i = 0; i < l.Count; i++)
        { string id = (string)l[i]; if (UnityEngine.Random.value > chance || !Fits(owner.getItem(id))) continue; l[i] = Make(id, shop ? UnityEngine.Random.value < 0.8f ? 1 : 2 : RollRarity(0f)); }
        return l;
    }

    // ---- musuh mati ----
    public static int Streak; public static float StreakEnd; public static int Kills, Drops;
    public static float Luck { get { return Time.time < StreakEnd ? Mathf.Clamp((Streak - 1) * 0.05f, 0f, 0.5f) : 0f; } }
    public static bool Hostile(ActorNPC n, ActorPlayer p) { return n != null && n.npc != null && !n.isPet && !n.npc.isMerchant && n.npc.questStartList.Count == 0 && n.npc.questEndList.Count == 0 && ((n.isAggro && !n.npc.isHumanoid) || p.factionMgr.isFactionEnemy(n.npc.factionId) || (n.faction != null && p.factionMgr.isAlignmentEnemy(n.faction.alignment))); }     // warga yang diserang pemain ikut "aggro", jadi tidak dihitung
    public static void OnDeath(GameObject o)
    {
        try
        {
            StateMgr s = StateMgr.instance; ActorNPC n = o.GetComponent(typeof(ActorNPC)) as ActorNPC; ActorPlayer p = s.player; if (n == null || p == null || p.isDead || n.inventory == null || !Hostile(n, p) || n.getPlayerDamagePercentage() <= 50 || p.level - n.level > 10) return;
            Kills++; Streak = Time.time < StreakEnd ? Streak + 1 : 1; StreakEnd = Time.time + 45f; bool el = elite.ContainsKey(n), boss = n.npc.isBoss; int thr = PortHunt.ThreatOf(n);
            if (el) { int xp = Mathf.RoundToInt(StateMgr.calcKillXP(p.level, n.level) * 0.5f / StateMgr.GAME_DIFFICULTY); if (xp > 0) p.addXP(xp); }
            PortBuild.OnKill(p); PortHunt.OnKill(n, p, el, boss);
            if (Variety && (boss || UnityEngine.Random.value < (el ? 0.3f : 0.02f + 0.03f * Luck) * (1f + 0.15f * thr) * (1f + PortBuild.Fortune * PortBuild.FortunePer / 100f)))
            {
                string id = Pick(Mathf.Max(1, n.level - (boss ? 0 : 4)), p); if (id != null) { int r = RollRarity((boss ? 0.5f : el ? 0.3f : Luck) + 0.06f * thr); if ((el || boss) && r < 2) r = 2; Item it = owner.getItem(Make(id, r)); if (it != null && n.inventory.addItemInstance(new ItemInstance(it)) >= 0) Drops++; }
            }
            int best = 0; for (int i = 0; i < n.inventory.slot.Length; i++) if (!n.inventory.slot[i].isEmpty) best = Mathf.Max(best, RarityOf(n.inventory.slot[i].itemInstance.item));
            if (best > 0) { PortGlow.Beam(n, best); if (best >= 2) Sound(s.soundTarget); }
        }
        catch (Exception e) { Debug.LogWarning("PortLoot.OnDeath: " + e); }
    }
    static string Pick(int level, ActorPlayer p)
    {
        List<string> c = new List<string>(); for (int w = 2; w <= 40 && c.Count < 6; w += 3) { c.Clear(); foreach (KeyValuePair<int, string> k in pool) if (k.Key <= level + 1 && k.Key >= level - w) c.Add(k.Value); }
        if (c.Count == 0) return null; string id = c[UnityEngine.Random.Range(0, c.Count)]; for (int i = 0; i < 8 && UnityEngine.Random.value < 0.85f && !p.canUseItem(owner.getItem(id)); i++) id = c[UnityEngine.Random.Range(0, c.Count)]; return id;
    }
    static void Sound(AudioClip c) { if (c != null && Camera.main != null) AudioSource.PlayClipAtPoint(c, Camera.main.transform.position); }

    // ---- elite ----
    static readonly Dictionary<ActorNPC, bool> elite = new Dictionary<ActorNPC, bool>(), seenNpc = new Dictionary<ActorNPC, bool>(); static float nextScan; static StateMgr scene;
    public static bool IsElite(ActorNPC n) { return n != null && elite.ContainsKey(n); }
    public static int Boost(int hp, ActorNPC n) { if (elite.Count > 0 && elite.ContainsKey(n)) hp = hp * 3 / 2; return PortBuild.PetHp(PortHunt.Health(hp, n), n); }
    public static void Tick()
    {
        StateMgr s = StateMgr.instance; if (s != scene) { scene = s; elite.Clear(); seenNpc.Clear(); PortHunt.Clear(); } if (s == null || s.player == null || s.isPaused || Time.time < nextScan) return; nextScan = Time.time + 0.5f;
        foreach (ActorNPC n in s.npcListAll)
        {
            if (n == null || n.npc == null || n.model == null) continue; if (n.isPet) { PortHunt.Companion(n, s.player); continue; } if (seenNpc.ContainsKey(n)) continue; seenNpc[n] = true;
            if (!n.isDead && Hostile(n, s.player)) PortHunt.Scale(n, s.player);
            if (!Elites || s.player.level < 3 || n.isDead || n.npc.isBoss || n.npc.isUnique || n.currentHealth < n.maxHealth || n.npc.topicList.Count > 0 || !Hostile(n, s.player)) continue;
            // Tetap sama saat save hari yang sama dimuat ulang, jadi tidak bisa diakali dengan F9.
            int h = n.npc.id.GetHashCode() * 31 + Mathf.RoundToInt(n.homePos.x) * 7919 + Mathf.RoundToInt(n.homePos.z) * 104729 + StateMgr.getGameDay(s.gameTick) * 1299709; uint u = (uint)h; u ^= u >> 15; u *= 0x85ebca6bu; u ^= u >> 13; u *= 0xc2b2ae35u; u ^= u >> 16; if (u % 100u < 10u) MakeElite(n);
        }
    }
    public static void MakeElite(ActorNPC n)
    {
        elite[n] = true; n.calcDerivedStats(); n.currentHealth = n.maxHealth; n.setBaseAtt(ActorBase.ATT_ATTACK_POWER, n.getBaseAtt(ActorBase.ATT_ATTACK_POWER) * 1.15f);
        n.model.transform.localScale = n.model.transform.localScale * 1.15f; TargetInfo t = n.getExternalTargetInfo(); if (t != null) t.targetName = "Elite " + PortLang.T(n.npc.name); PortGlow.Aura(n);
    }

    // ---- ambil cepat: true = selesai, layar loot tidak perlu dibuka ----
    public static bool TryQuick(GuiOverlayGameHandler h, string name, Inventory inv)
    {
        try
        {
            StateMgr s = StateMgr.instance; if (!Quick || inv == null || inv.canPut() || s == null || s.cutSceneActive) return false; ActorBase own = inv.getOwner(); if (own != null && !own.isDead) return false;
            ActorPlayer p = s.player; Inventory me = p.inventory; bool full = false, any = false; Dictionary<string, int> got = new Dictionary<string, int>(); List<Item> order = new List<Item>();
            for (int i = 0; i < inv.slot.Length; i++)
                while (!inv.slot[i].isEmpty)
                {
                    if (me.addItemInstance(inv.slot[i].itemInstance, false) < 0) { full = true; break; }
                    ItemInstance t = inv.takeItem(i); if (t == null) break; me.addItemInstance(t); p.questMgr.findQuestProgressUpdate(t.item); any = true;
                    if (!got.ContainsKey(t.item.id)) { got[t.item.id] = 0; order.Add(t.item); } got[t.item.id]++;
                }
            if (inv.gold > 0) { PortHud.Feed("+" + inv.gold + PortLang.P(" gold", " keping emas"), new Color(1f, 0.85f, 0.35f), PortHud.IconGold); me.addGold(inv.gold); inv.gold = 0; any = true; Sound(s.soundCoins); } else if (any) Sound(s.soundBagRustle);
            foreach (Item it in order)
            {
                int r = RarityOf(it); string x = (got[it.id] > 1 ? got[it.id] + "x " : "") + it.name + (r > 0 ? "  [" + Rarity(r) + "]" : ""); int d = PortHud.Diff(it); if (d > 0 && p.canUseItem(it)) x += "  +" + d + PortLang.P(" better", " lebih kuat"); PortHud.Feed(x, Col[r], it.iconId);
            }
            if (!any && !full) PortHud.Feed(PortLang.P("Nothing here.", "Kosong."), Color.gray);
            if (own != null) { ActorNPC n = own.asNPC(); if (n != null) n.onLoot(); }
            p.questMgr.onDisplayQuestProgress(); s.getGuiOverlayGame().updateVisiblePlayerActionQuantityText();
            if (full) PortHud.Feed(PortLang.P("Your bags are full.", "Tasmu penuh."), new Color(1f, 0.45f, 0.35f), PortHud.IconBag);
            return !full;
        }
        catch (Exception e) { Debug.LogWarning("PortLoot.TryQuick: " + e); return false; }
    }
}

// Cahaya loot dan cincin elite. Tekstur dan shader dari game: berkas cahaya efek naik level (gradient3), kilau flareStar, dan cincin Celtic di atlas gui.
public class PortGlow : MonoBehaviour
{
    static Material ray, star, ring; ActorNPC npc; Color col; bool beam; float born; Mesh mesh; Transform tr, flare; Vector3 normal = Vector3.up;
    static bool Mats()
    {
        if (ray != null && star != null && ring != null) return true; GameObject fx = Resources.Load("particles/low/PSFallingStarsGold") as GameObject; if (fx == null || PortSkin.Gui == null) return false; Renderer spark = fx.GetComponent(typeof(ParticleRenderer)) as Renderer; MeshRenderer column = null; foreach (Transform t in fx.transform) if (column == null) column = t.GetComponent(typeof(MeshRenderer)) as MeshRenderer;
        SpriteManager w = null; GameObject o = GameObject.Find("WorldIconMgr"); if (o != null) w = o.GetComponent(typeof(SpriteManager)) as SpriteManager; if (spark == null || column == null || w == null) return false;
        star = new Material(spark.sharedMaterial); ray = new Material(column.sharedMaterial); ray.mainTextureOffset = Vector2.zero; ray.mainTextureScale = Vector2.one; ring = new Material(w.material); ring.mainTexture = PortSkin.Gui; return true;
    }
    public static PortGlow Beam(ActorNPC n, int r)
    {
        if (!Mats()) return null; Vector3 g; if (!StateMgr.instance.getZoneInfo().getWorldPosition(n.myTransform.position, out g)) g = n.myTransform.position; PortGlow x = New("PortBeam", n, PortLoot.Col[r], true); x.tr.position = g + Vector3.up * 0.06f; x.Column(0.45f + 0.06f * r, 1.9f + 0.6f * r); return x;
    }
    public static void Aura(ActorNPC n) { if (Mats()) New("PortAura", n, new Color(1f, 0.32f, 0.18f, 0.9f), false).Ring(Mathf.Clamp(n.controller != null ? n.controller.radius * 2.2f : 1.1f, 0.9f, 2.6f)); }
    static PortGlow New(string name, ActorNPC n, Color c, bool beam)
    { GameObject o = new GameObject(name); o.layer = TagInfo.LAYER_ACTOR_MODEL; PortGlow g = (PortGlow)o.AddComponent(typeof(PortGlow)); g.tr = o.transform; g.npc = n; g.col = c; g.beam = beam; g.born = Time.time; return g; }
    static void Quad(List<Vector3> v, List<Vector2> u, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect r)
    { int o = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); u.Add(new Vector2(r.x, r.y)); u.Add(new Vector2(r.x, r.yMax)); u.Add(new Vector2(r.xMax, r.yMax)); u.Add(new Vector2(r.xMax, r.y)); t.AddRange(new int[] { o, o + 1, o + 2, o, o + 2, o + 3, o + 2, o + 1, o, o + 3, o + 2, o }); }
    static Mesh Fill(GameObject o, Material m, List<Vector3> v, List<Vector2> u, List<int> t, Color c)
    { Mesh h = new Mesh(); h.vertices = v.ToArray(); h.uv = u.ToArray(); Color[] k = new Color[v.Count]; for (int i = 0; i < k.Length; i++) k[i] = c; h.colors = k; h.triangles = t.ToArray(); h.RecalculateBounds(); ((MeshFilter)o.AddComponent(typeof(MeshFilter))).sharedMesh = h; ((MeshRenderer)o.AddComponent(typeof(MeshRenderer))).sharedMaterial = m; return h; }
    Mesh mesh2; Material own;
    void Column(float w, float h)
    {
        List<Vector3> v = new List<Vector3>(); List<Vector2> u = new List<Vector2>(); List<int> t = new List<int>(); Rect r = new Rect(0.13f, 0.02f, 0.72f, 0.64f); Vector3 up = Vector3.up * h;
        for (int i = 0; i < 2; i++) { Vector3 s = Quaternion.Euler(0, i * 90, 0) * Vector3.right * w; Quad(v, u, t, -s, -s + up, s + up, s, r); } own = new Material(ray); if (own.HasProperty("_Color")) own.color = new Color(col.r, col.g, col.b, 0.8f); mesh = Fill(gameObject, own, v, u, t, new Color(col.r, col.g, col.b, 0.8f));
        GameObject o = new GameObject("star"); o.layer = gameObject.layer; flare = o.transform; flare.parent = tr; flare.localPosition = Vector3.up * 0.45f; v.Clear(); u.Clear(); t.Clear(); float q = w * 0.9f; Quad(v, u, t, new Vector3(-q, -q), new Vector3(-q, q), new Vector3(q, q), new Vector3(q, -q), new Rect(0, 0, 1, 1)); mesh2 = Fill(o, star, v, u, t, new Color(col.r * col.r, col.g * col.g, col.b * col.b, 0.5f));
    }
    void Ring(float w)
    {
        List<Vector3> v = new List<Vector3>(); List<Vector2> u = new List<Vector2>(); List<int> t = new List<int>(); Quad(v, u, t, new Vector3(-w, 0, -w), new Vector3(-w, 0, w), new Vector3(w, 0, w), new Vector3(w, 0, -w), new Rect(760f / 1024f, 1f - 956f / 1024f, 100f / 1024f, 100f / 1024f)); mesh = Fill(gameObject, ring, v, u, t, col);
    }
    static bool Ground(Vector3 p, out Vector3 g) { return StateMgr.instance.getZoneInfo().getWorldPosition(p, out g); }
    void Update()
    {
        bool gone = npc == null || npc.myTransform == null; if (!gone && beam) { gone = Time.time - born > 150f; if (!gone && Time.frameCount % 15 == 0) { bool left = false; Inventory i = npc.inventory; for (int q = 0; i != null && q < i.slot.Length && !left; q++) left = !i.slot[q].isEmpty && PortLoot.RarityOf(i.slot[q].itemInstance.item) > 0; gone = !left; } }
        if (!gone && !beam) gone = npc.isDead; if (gone) { Destroy(gameObject); return; } float w = 0.85f + 0.15f * Mathf.Sin(Time.time * 3f);
        if (beam) { tr.localScale = new Vector3(w, Mathf.Clamp01((Time.time - born) * 2.5f), w); tr.Rotate(0, 25f * Time.deltaTime, 0); if (Camera.main != null) flare.rotation = Camera.main.transform.rotation; return; }
        if (npc.controller == null) return; tr.position = npc.myTransform.position + npc.controller.center - Vector3.up * (npc.controller.height * 0.5f - 0.1f);
        // Ikuti kemiringan tanah supaya cincin tidak terpotong bukit.
        if ((Time.frameCount + (GetInstanceID() & 7)) % 8 == 0) { Vector3 a, b, c, p = tr.position + Vector3.up; if (Ground(p + Vector3.forward * 0.8f, out a) && Ground(p + new Vector3(0.7f, 0, -0.4f), out b) && Ground(p + new Vector3(-0.7f, 0, -0.4f), out c)) { Vector3 n = Vector3.Cross(b - a, c - a).normalized; if (n.y < 0) n = -n; if (n.y > 0.6f) normal = n; } }
        tr.rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, Time.time * -30f % 360f, 0);
    }
    void OnDestroy() { if (mesh != null) Destroy(mesh); if (mesh2 != null) Destroy(mesh2); if (own != null) Destroy(own); }
}
