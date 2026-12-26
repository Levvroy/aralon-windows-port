// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Tahap 4: pembentukan karakter. Jalur per kelas, penguasaan, kekuatan legenda, bestiari.
// Semua bonus dihitung saat nilai dibaca (hook getCurrentAtt, getMaxHealth, processHealthChange), jadi tidak ada stat mod yang tertulis ke save.
// Pilihan pemain disimpan di tabel DataMgr "PortMod" milik save itu sendiri; build tanpa mod memuat dan menulisnya kembali tanpa membacanya.
using System; using System.Collections; using System.Collections.Generic; using UnityEngine;

public static class PortBuild
{
    // ---- jenis bonus ----
    public enum P { Stat, Hp, Mana, Dmg, Weapon, Spell, LowHp, Execute, Opener, Guard, GuardHeal, Leech, Thorns, Reduce, LastStand, Cheat, KillHeal, KillMana, Cost, Burn, Weaken, Far, PetDmg, PetHp, Momentum, Boss }
    static readonly int NP = Enum.GetValues(typeof(P)).Length;
    public class Node { public int lv; public P p; public int att; public float v; public Node(int l, P k, float x) { lv = l; p = k; v = x; } public Node(int l, int a, float x) { lv = l; p = P.Stat; att = a; v = x; } }
    public class Path { public string en, id, den, did; public int icon; public Node[] n; public Path(string e, string i, string de, string di, params Node[] q) { en = e; id = i; den = de; did = di; n = q; } public string Name { get { return PortLang.P(en, id); } } public string Desc { get { return PortLang.P(den, did); } } }
    const int Str = 0, Agi = 1, End = 2, Int = 3, Spi = 4, Crit = 25, Block = 28, Parry = 29, Nature = 36;
    public static readonly string[] ClassId = { "CC0_warrior", "CC1_rogue", "CC2_wizard", "CC3_ranger", "CC4_paladin" };
    static readonly Dictionary<string, Path[]> paths = Paths();
    static Dictionary<string, Path[]> Paths()
    {
        Dictionary<string, Path[]> d = new Dictionary<string, Path[]>();
        d["Warrior"] = new Path[] {
            new Path("Juggernaut", "Benteng Hidup", "Outlast everything. Hits hurt less and hurt back.", "Bertahan paling lama. Pukulan terasa ringan dan berbalik ke penyerang.", new Node(10, End, 2), new Node(20, P.Reduce, 4), new Node(30, P.Thorns, 15), new Node(40, P.Cheat, 300)),
            new Path("Berserker", "Pengamuk", "Fight hurt, finish fast.", "Makin terluka makin ganas, lalu habisi dengan cepat.", new Node(10, P.Weapon, 3), new Node(20, P.LowHp, 10), new Node(30, P.Leech, 2), new Node(40, P.Execute, 12)),
            new Path("Duelist", "Pendekar Tangkis", "Every parry opens a counterattack.", "Setiap tangkisan membuka serangan balasan.", new Node(10, Parry, 5), new Node(20, P.Guard, 25), new Node(30, Crit, 3), new Node(40, P.GuardHeal, 3)) };
        d["Paladin"] = new Path[] {
            new Path("Guardian", "Pelindung", "Blocking keeps you alive.", "Bertahan hidup lewat tangkisan perisai.", new Node(10, Block, 5), new Node(20, P.GuardHeal, 3), new Node(30, P.Reduce, 4), new Node(40, P.Cheat, 300)),
            new Path("Crusader", "Kesatria Suci", "Open hard, burn them with holy fire.", "Menggempur di awal, lalu membakar dengan api suci.", new Node(10, P.Weapon, 3), new Node(20, P.Opener, 10), new Node(30, P.Burn, 8), new Node(40, P.Execute, 12)),
            new Path("Lightbringer", "Pembawa Cahaya", "Abilities cost less and victories restore you.", "Keahlian lebih hemat dan kemenangan memulihkanmu.", new Node(10, Spi, 4), new Node(20, P.Cost, 10), new Node(30, P.KillHeal, 5), new Node(40, P.LastStand, 12)) };
        d["Rogue"] = new Path[] {
            new Path("Assassin", "Pembunuh Senyap", "The first and the last blow matter most.", "Pukulan pertama dan terakhir yang menentukan.", new Node(10, P.Opener, 12), new Node(20, Crit, 3), new Node(30, P.Execute, 12), new Node(40, P.Leech, 2)),
            new Path("Shadow Dancer", "Penari Bayang", "Hard to hit, quick to answer.", "Sulit dikenai dan cepat membalas.", new Node(10, Agi, 2), new Node(20, P.Guard, 25), new Node(30, P.KillMana, 8), new Node(40, P.LastStand, 12)),
            new Path("Venomblade", "Bilah Berbisa", "Poison does the work and weakens the prey.", "Racun yang bekerja, mangsa pun melemah.", new Node(10, P.Burn, 6), new Node(20, Agi, 1), new Node(30, P.Weaken, 6), new Node(40, P.Burn, 7)) };
        d["Ranger"] = new Path[] {
            new Path("Marksman", "Pemanah Jitu", "Keep your distance.", "Jaga jarak dan bidik.", new Node(10, P.Far, 5), new Node(20, Crit, 3), new Node(30, P.Opener, 12), new Node(40, P.Far, 6)),
            new Path("Beastmaster", "Kawan Rimba", "Your companions fight like heroes.", "Pendampingmu bertarung seperti pahlawan.", new Node(10, P.PetDmg, 20), new Node(20, P.PetHp, 35), new Node(30, P.KillHeal, 5), new Node(40, P.PetDmg, 30)),
            new Path("Warden", "Penjaga Hutan", "Thorns and wild poison protect you.", "Duri dan racun rimba melindungimu.", new Node(10, Nature, 8), new Node(20, P.Thorns, 12), new Node(30, P.Reduce, 4), new Node(40, P.Burn, 8)) };
        d["Mage"] = new Path[] {
            new Path("Pyromancer", "Penyihir Api", "Burn them all.", "Bakar semuanya.", new Node(10, P.Spell, 4), new Node(20, P.Burn, 8), new Node(30, P.Execute, 10), new Node(40, P.Spell, 5)),
            new Path("Frost Sage", "Resi Es", "Frozen foes hit weakly.", "Musuh yang membeku memukul lemah.", new Node(10, P.Weaken, 6), new Node(20, P.Mana, 10), new Node(30, P.Reduce, 3), new Node(40, P.Weaken, 6)),
            new Path("Summoner", "Pemanggil", "Your elemental is your best weapon.", "Elementalmu adalah senjata terbaikmu.", new Node(10, P.PetDmg, 20), new Node(20, P.PetHp, 35), new Node(30, P.Cost, 10), new Node(40, P.PetDmg, 30)) };
        return d;
    }
    // Urutan sama dengan PortLoot.Leg: nama pertama benda legenda menentukan kekuatannya.
    static readonly Node[] legend = { new Node(0, P.Leech, 2), new Node(0, P.LastStand, 14), new Node(0, P.Spell, 5), new Node(0, P.Burn, 7), new Node(0, P.GuardHeal, 2), new Node(0, P.KillHeal, 4), new Node(0, P.Reduce, 3), new Node(0, P.Boss, 8), new Node(0, P.Cost, 10), new Node(0, P.Thorns, 14), new Node(0, P.Hp, 4), new Node(0, P.Execute, 12) };
    public const int MaxLegend = 3;

    static string N(float v) { return v.ToString("0.#"); }
    public static string Describe(Node n)
    {
        string v = N(n.v); bool d = PortLang.Id;
        switch (n.p)
        {
            case P.Stat: string a = n.att == Str ? PortLang.T("Strength") : n.att == Agi ? PortLang.T("Agility") : n.att == End ? PortLang.T("Endurance") : n.att == Int ? PortLang.T("Intellect") : n.att == Spi ? PortLang.T("Spirit") : n.att == Crit ? d ? "% peluang kritis" : "% critical chance" : n.att == Block ? d ? "% peluang blok" : "% block chance" : n.att == Parry ? d ? "% peluang tangkis" : "% parry chance" : d ? "% tahan racun" : "% nature resist"; return "+" + v + (a[0] == '%' ? "" : " ") + a;
            case P.Hp: return d ? "+" + v + "% nyawa" : "+" + v + "% health";
            case P.Mana: return d ? "+" + v + "% energi" : "+" + v + "% energy";
            case P.Dmg: return d ? "+" + v + "% semua kerusakan" : "+" + v + "% all damage";
            case P.Weapon: return d ? "+" + v + "% kerusakan senjata" : "+" + v + "% weapon damage";
            case P.Spell: return d ? "+" + v + "% kerusakan keahlian" : "+" + v + "% ability damage";
            case P.LowHp: return d ? "+" + v + "% kerusakan saat nyawamu di bawah 50%" : "+" + v + "% damage while below 50% health";
            case P.Execute: return d ? "+" + v + "% kerusakan ke musuh dengan nyawa di bawah 30%" : "+" + v + "% damage to foes below 30% health";
            case P.Opener: return d ? "+" + v + "% kerusakan ke musuh dengan nyawa di atas 80%" : "+" + v + "% damage to foes above 80% health";
            case P.Guard: return d ? "Setelah menangkis: serangan berikutnya +" + v + "%" : "After a block or parry: next hit +" + v + "%";
            case P.GuardHeal: return d ? "Menangkis memulihkan " + v + "% nyawa" : "Block or parry restores " + v + "% health";
            case P.Leech: return d ? v + "% kerusakanmu menjadi nyawa" : v + "% of your damage returns as health";
            case P.Thorns: return d ? "Penyerang jarak dekat menerima " + v + "% pukulannya sendiri" : "Melee attackers take " + v + "% of their own hit";
            case P.Reduce: return d ? "Kerusakan yang kauterima -" + v + "%" : "Damage taken -" + v + "%";
            case P.LastStand: return d ? "Kerusakan yang kauterima -" + v + "% saat nyawa di bawah 35%" : "Damage taken -" + v + "% while below 35% health";
            case P.Cheat: return d ? "Pukulan maut menyisakan 20% nyawa, sekali tiap " + N(n.v / 60f) + " menit" : "A killing blow leaves you at 20% health, once every " + N(n.v / 60f) + " minutes";
            case P.KillHeal: return d ? "Mengalahkan musuh memulihkan " + v + "% nyawa" : "Each kill restores " + v + "% health";
            case P.KillMana: return d ? "Mengalahkan musuh memulihkan " + v + "% energi" : "Each kill restores " + v + "% energy";
            case P.Cost: return d ? "Biaya energi keahlian -" + v + "%" : "Ability energy cost -" + v + "%";
            case P.Burn: return d ? "Seranganmu membakar: +" + v + "% kerusakan selama 6 detik" : "Your hits burn for +" + v + "% damage over 6 seconds";
            case P.Weaken: return d ? "Musuh yang kaukenai memukul " + v + "% lebih lemah (5 detik)" : "Foes you hit deal " + v + "% less damage (5 seconds)";
            case P.Far: return d ? "+" + v + "% kerusakan dari jarak lebih dari 8 m" : "+" + v + "% damage from beyond 8 m";
            case P.PetDmg: return d ? "+" + v + "% kerusakan pendamping" : "+" + v + "% companion damage";
            case P.PetHp: return d ? "+" + v + "% nyawa pendamping" : "+" + v + "% companion health";
            case P.Momentum: return d ? "+1% kerusakan per bunuhan beruntun, maksimal " + v + "%" : "+1% damage per streak kill, up to " + v + "%";
            default: return d ? "+" + v + "% kerusakan ke bos dan elite" : "+" + v + "% damage to bosses and elites";
        }
    }

    // ---- data di save ----
    public static DataTable Tab()
    {
        StateMgr s = StateMgr.instance; if (s == null || s.dataMgr == null) return null; DataTable t = s.dataMgr.getDataTable("PortMod", true); t.persistent = true; return t;
    }
    public static int Get(string k) { DataTable t = Tab(); if (t == null) return 0; string v = t.htData[k] as string; int n; return v != null && int.TryParse(v, out n) ? n : 0; }
    public static void Set(string k, int v) { DataTable t = Tab(); if (t != null) t.htData[k] = v.ToString(); Dirty(); }
    public static string GetS(string k) { DataTable t = Tab(); return t == null ? "" : t.htData[k] as string ?? ""; }
    public static void SetS(string k, string v) { DataTable t = Tab(); if (t != null) t.htData[k] = v; }

    // ---- keadaan terhitung ----
    static float[] stat = new float[64], val = new float[NP]; static float next; static ActorPlayer me; static bool dirty = true; static int lastLevel = -1;
    static float guardUntil, cheatAt = -9999f; static bool basic, inner;
    public static float V(P p) { return val[(int)p]; }
    public static void Dirty() { dirty = true; next = 0f; }
    public static Path[] PathsFor(string className) { Path[] r; return paths.TryGetValue(className, out r) ? r : null; }
    public static Path[] PathsOf(ActorPlayer p) { CharClass c = p.gameData.getCharClass(p.charClass); Path[] r; return c != null && paths.TryGetValue(c.name, out r) ? r : null; }
    public static Path Current(ActorPlayer p) { Path[] a = PathsOf(p); int i = Get("path"); return a != null && i > 0 && i <= a.Length ? a[i - 1] : null; }

    // ---- penguasaan ----
    public static readonly string[] MKey = { "m0", "m1", "m2", "m3" }; public const int MMax = 10;
    static int cap50 = -1;
    public static int Cap50(ActorPlayer p) { if (cap50 < 0 && p.levelTable != null && p.levelTable.Length > 50 && p.levelTable[50] > 0) cap50 = p.levelTable[50]; return cap50; }
    // Sembilan poin dari level (Lv 10, 15, ... 50), sisanya dari XP sesudah Lv 50: 40.000, lalu 2.500 lebih mahal tiap poin.
    public static int Paragon(ActorPlayer p, out int have, out int need)
    {
        have = 0; need = 40000; if (p.level < 50 || Cap50(p) <= 0) return 0; int x = p.xp - cap50, n = 0; while (n < 31 && x >= need) { x -= need; n++; need = 40000 + 2500 * n; } have = Mathf.Max(0, x); return n;
    }
    public static int MTotal(ActorPlayer p) { int a, b; return Mathf.Min(40, Mathf.Max(0, (p.level - 5) / 5) + Paragon(p, out a, out b)); }
    public static int MSpent() { int n = 0; foreach (string k in MKey) n += Mathf.Clamp(Get(k), 0, MMax); return n; }
    public static bool Train(int i) { ActorPlayer p = StateMgr.instance.player; if (Get(MKey[i]) >= MMax || MSpent() >= MTotal(p)) return false; Set(MKey[i], Get(MKey[i]) + 1); return true; }
    public static float MightPer = 0.4f, VitPer = 0.6f, FocusPer = 1f, FortunePer = 2f;

    // ---- bestiari ----
    static readonly int[] beastAt = { 10, 30, 80 }; static readonly float[] beastDmg = { 0f, 1f, 2f, 4f };
    public static int BeastRank(int kills) { int r = 0; while (r < 3 && kills >= beastAt[r]) r++; return r; }
    public static int BeastNext(int kills) { int r = BeastRank(kills); return r < 3 ? beastAt[r] : 0; }
    public static float BeastBonus(int rank) { return beastDmg[rank]; }
    public static int KillsOf(ActorPlayer p, string npc) { Achievement a = p.achievementMgr.getAchievement(npc); return a == null ? 0 : a.quantity; }

    public static Node LegendOf(Item i) { int q = PortLoot.LegendIndex(i); return q < 0 ? null : legend[q]; }
    static void Add(float[] st, float[] vl, Node n) { if (n.p == P.Stat) st[n.att] += n.v; else if (n.p == P.Cheat) vl[(int)n.p] = vl[(int)n.p] > 0 ? Mathf.Min(vl[(int)n.p], n.v) : n.v; else vl[(int)n.p] += n.v; }
    public static readonly List<Item> Active = new List<Item>();
    public static void Refresh()
    {
        StateMgr s = StateMgr.instance; ActorPlayer p = s != null ? s.player : null; if (p == null || p.inventory == null || Tab() == null || string.IsNullOrEmpty(p.charClass)) return;
        float[] st = new float[64], vl = new float[NP]; Path h = Current(p); if (h != null) foreach (Node n in h.n) if (p.level >= n.lv) Add(st, vl, n);
        int over = MSpent() - MTotal(p); int[] m = new int[4]; for (int i = 0; i < 4; i++) m[i] = Mathf.Clamp(Get(MKey[i]), 0, MMax); for (int i = 3; i >= 0 && over > 0; i--) { int c = Mathf.Min(over, m[i]); m[i] -= c; over -= c; }
        vl[(int)P.Dmg] += m[0] * MightPer; vl[(int)P.Hp] += m[1] * VitPer; vl[(int)P.Mana] += m[2] * FocusPer; vl[(int)P.Cost] += m[2] * FocusPer; fortune = m[3];
        Active.Clear(); List<int> had = new List<int>(); for (int i = 0; i < 10 && Active.Count < MaxLegend; i++) { ItemSlot q = p.inventory.slot[i]; if (q.isEmpty) continue; int l = PortLoot.LegendIndex(q.itemInstance.item); if (l < 0 || had.Contains(l)) continue; had.Add(l); Active.Add(q.itemInstance.item); Add(st, vl, legend[l]); }
        if (IsMage(p)) { int step = 0; for (int i = 0; i < 10; i++) if (!p.inventory.slot[i].isEmpty) step += PortLoot.RarityOf(p.inventory.slot[i].itemInstance.item); step = Mathf.Min(step, 30); vl[(int)P.Spell] += step * ArcaneDmg; vl[(int)P.Reduce] += step * ArcaneWard; }
        bool fresh = p != me, diff = fresh; for (int i = 0; i < 64 && !diff; i++) diff = st[i] != stat[i]; for (int i = 0; i < NP && !diff; i++) diff = vl[i] != val[i];
        stat = st; val = vl; if (me != p) { me = p; burns.Clear(); weak.Clear(); lastLevel = p.level; guardUntil = 0f; }
        // Save baru dimuat: nyawa sudah dipotong ke batas tanpa bonus, jadi yang penuh dikembalikan penuh.
        bool fullHp = fresh && p.currentHealth > 0 && p.currentHealth >= p.maxHealth, fullMp = fresh && p.currentMana > 0 && p.currentMana >= p.maxMana;
        if (diff) p.calcDerivedStats(); if (fullHp) p.currentHealth = p.maxHealth; if (fullMp) p.currentMana = p.maxMana; dirty = false;
        if (p.level != lastLevel) { bool up = p.level > lastLevel; lastLevel = p.level; if (up) Remind(p); }
    }
    // Sihir tidak memakai kekuatan senjata, jadi tanpa ini perlengkapan tempaan hampir tidak menguatkan penyihir (terukur di diag/v2/T6.cs: 0,4x versi asli di ancaman 3).
    public static float ArcaneDmg = 1.5f, ArcaneWard = 1f;
    static bool IsMage(ActorPlayer p) { return p.charClass == "CC2_wizard"; }
    public static string Arcane(Item i) { StateMgr s = StateMgr.instance; int r = PortLoot.RarityOf(i); if (r < 1 || s == null || s.player == null || !IsMage(s.player)) return null; return PortLang.P("Attuned: +" + N(r * ArcaneDmg) + "% ability damage, -" + N(r * ArcaneWard) + "% damage taken", "Selaras: +" + N(r * ArcaneDmg) + "% kerusakan keahlian, -" + N(r * ArcaneWard) + "% kerusakan diterima"); }
    static int fortune; public static int Fortune { get { return fortune; } }
    static void Remind(ActorPlayer p)
    {
        string k = PortWin.KeyName(PortWin.Key[31]); if (p.level >= 10 && Current(p) == null) PortHud.Feed(PortLang.P("Choose your path: press ", "Pilih jalurmu: tekan ") + k, PortSkin.Gold); else { Path h = Current(p); if (h != null) foreach (Node n in h.n) if (n.lv == p.level) PortHud.Feed(h.Name + ": " + Describe(n), PortSkin.Gold); }
        if (MTotal(p) > MSpent()) PortHud.Feed(PortLang.P("Mastery point available: press ", "Ada poin penguasaan: tekan ") + k, PortSkin.Gold);
    }

    // ---- hook atribut ----
    public static float AttF(float v, ActorBase a, int att) { if (att >= 64 || stat[att] == 0f || !a.isPlayer()) return v; return Mathf.Clamp(v + stat[att], 0f, 1000f); }
    public static int AttI(int v, ActorBase a, int att) { if (att >= 64 || stat[att] == 0f || !a.isPlayer()) return v; return Mathf.Clamp(v + (int)stat[att], 0, 1000); }
    public static int MaxHp(int v, ActorBase a) { return val[(int)P.Hp] != 0f && a.isPlayer() ? Mathf.RoundToInt(v * (1f + V(P.Hp) / 100f)) : v; }
    public static int MaxMana(int v, ActorBase a) { return val[(int)P.Mana] != 0f && a.isPlayer() ? Mathf.RoundToInt(v * (1f + V(P.Mana) / 100f)) : v; }
    public static int PetHp(int v, ActorNPC n) { return n.isPet && val[(int)P.PetHp] != 0f ? Mathf.RoundToInt(v * (1f + V(P.PetHp) / 100f)) : v; }
    public static int ManaCost(int v, AbilityInstance a)
    { if (v < 2 || val[(int)P.Cost] == 0f || me == null || me.abilityMgr == null || a.ability == null || me.abilityMgr.htAbility[a.ability.id] != (object)a) return v; return Mathf.Max(1, Mathf.RoundToInt(v * (1f - Mathf.Min(40f, V(P.Cost)) / 100f))); }

    // ---- hook pertarungan ----
    class Burn { public ActorNPC n; public float per, at; public int left; } static readonly List<Burn> burns = new List<Burn>(); static readonly Dictionary<ActorNPC, float> weak = new Dictionary<ActorNPC, float>();
    // Pengganti panggilan processHealthChange di onBasicAttack, supaya serangan senjata bisa dibedakan dari keahlian.
    public static void BasicHit(ActorBase t, int amount, ActorBase src, bool bonus) { basic = true; try { t.processHealthChange(amount, src, bonus); } finally { basic = false; } }
    static float carry;
    static int Scale(int amt, float m) { return Mathf.Min(-1, Mathf.RoundToInt(amt * m)); }
    public static int Health(int amt, ActorBase src, ActorBase t)
    {
        if (amt >= 0 || inner || src == null || t == null || src == t || t.isDead || amt <= -50000) return amt; bool b = basic; basic = false;
        try
        {
            if (src.isPlayer()) return t.isPlayer() ? amt : FromPlayer(amt, src, t.asNPC(), b);
            ActorNPC s = src.asNPC(); if (s == null) return amt;
            if (s.isPet) return t.isPlayer() || val[(int)P.PetDmg] == 0f ? amt : Scale(amt, 1f + V(P.PetDmg) / 100f);
            if (t.isPlayer() || (t.asNPC() != null && t.asNPC().isPet)) return ToPlayer(amt, s, t, b);
        }
        catch (Exception e) { Debug.LogWarning("PortBuild.Health: " + e); }
        return amt;
    }
    static int FromPlayer(int amt, ActorBase p, ActorNPC t, bool b)
    {
        if (t == null || t.isPet) return amt; float m = V(P.Dmg) + V(b ? P.Weapon : P.Spell), hp = t.maxHealth > 0 ? (float)t.currentHealth / t.maxHealth : 1f;
        if (p.currentHealth * 2 < p.maxHealth) m += V(P.LowHp); if (hp < 0.3f) m += V(P.Execute); if (hp > 0.8f) m += V(P.Opener);
        if (V(P.Far) > 0f && (t.myTransform.position - p.myTransform.position).sqrMagnitude > 64f) m += V(P.Far); if (V(P.Guard) > 0f && Time.time < guardUntil) { m += V(P.Guard); guardUntil = 0f; }
        if (V(P.Boss) > 0f && (t.npc.isBoss || PortLoot.IsElite(t))) m += V(P.Boss); if (V(P.Momentum) > 0f && Time.time < PortLoot.StreakEnd) m += Mathf.Min(V(P.Momentum), PortLoot.Streak);
        m += BeastBonus(BeastRank(KillsOf((ActorPlayer)p, t.npc.id))); int r = m == 0f ? amt : Scale(amt, 1f + m / 100f), dealt = Mathf.Min(-r, t.currentHealth);
        if (V(P.Leech) > 0f && !p.isDead) { carry += Mathf.Min(dealt * V(P.Leech) / 100f, p.maxHealth * 0.03f); if (carry >= 1f && p.currentHealth < p.maxHealth) { int h = (int)carry; carry -= h; Heal(p, h); } else carry = Mathf.Min(carry, 2f); }
        if (V(P.Weaken) > 0f) weak[t] = Time.time + 5f;
        if (V(P.Burn) > 0f) { float per = -r * V(P.Burn) / 600f; Burn f = burns.Find(delegate(Burn q) { return q.n == t; }); if (f == null) { f = new Burn(); f.n = t; f.at = Time.time + 1f; burns.Add(f); } f.per = Mathf.Max(per, (f.per * f.left + per * 6f) / 6f); f.left = 6; }
        return r;
    }
    static int ToPlayer(int amt, ActorNPC s, ActorBase t, bool b)
    {
        float m = PortHunt.DamageOf(s), w; if (weak.TryGetValue(s, out w) && Time.time < w) m *= 1f - Mathf.Min(30f, V(P.Weaken)) / 100f; if (!t.isPlayer()) return m == 1f ? amt : Scale(amt, m);
        float red = V(P.Reduce); if (t.currentHealth < t.maxHealth * 0.35f) red += V(P.LastStand); m *= 1f - Mathf.Min(50f, red) / 100f; int r = m == 1f ? amt : Scale(amt, m);
        if (b && V(P.Thorns) > 0f && !s.isDead) { int back = Mathf.RoundToInt(-r * V(P.Thorns) / 100f); if (back > 0) { inner = true; try { s.processHealthChange(-back, t); } finally { inner = false; } } }
        if (V(P.Cheat) > 0f && t.currentHealth + r <= 0 && Time.time - cheatAt > V(P.Cheat)) { cheatAt = Time.time; r = Mathf.RoundToInt(t.maxHealth * 0.2f) - t.currentHealth; PortHud.Feed(PortLang.P("Death passes you by!", "Maut melewatimu!"), PortSkin.Gold); }
        return r;
    }
    static void Heal(ActorBase p, int h) { if (h > 0 && !p.isDead) p.processHealthChange(h, null); }
    public static void OnGuard(ActorBase a) { if (!a.isPlayer() || a.isDead) return; if (V(P.Guard) > 0f) guardUntil = Time.time + 4f; if (V(P.GuardHeal) > 0f) Heal(a, Mathf.RoundToInt(a.maxHealth * V(P.GuardHeal) / 100f)); }
    public static void OnKill(ActorPlayer p) { if (V(P.KillHeal) > 0f) Heal(p, Mathf.RoundToInt(p.maxHealth * V(P.KillHeal) / 100f)); if (V(P.KillMana) > 0f) p.processManaChange(Mathf.RoundToInt(p.maxMana * V(P.KillMana) / 100f)); }

    public static void Tick()
    {
        StateMgr s = StateMgr.instance; if (s == null || s.player == null) return; if (dirty || Time.realtimeSinceStartup > next) { next = Time.realtimeSinceStartup + 0.5f; Refresh(); }
        if (s.isPaused || s.cutSceneActive || burns.Count == 0) return;
        for (int i = burns.Count - 1; i >= 0; i--)
        {
            Burn f = burns[i]; if (f.n == null || f.n.isDead || f.left <= 0 || s.player.isDead) { burns.RemoveAt(i); continue; } if (Time.time < f.at) continue; f.at += 1f; f.left--; int d = (int)f.per; if (UnityEngine.Random.value < f.per - d) d++; if (d < 1) continue;
            inner = true; try { f.n.processHealthChange(-d, s.player); } finally { inner = false; }
        }
    }

    // ---- pilih jalur dan atur ulang ----
    public static int PathCost(ActorPlayer p) { return Get("path") == 0 ? 0 : 100 * p.level; }
    public static int SkillCost(ActorPlayer p) { return 100 * p.level; }
    public static int AttCost(ActorPlayer p) { return 60 * p.level; }
    public static bool Pay(ActorPlayer p, int gold) { if (p.inventory.gold < gold) return false; p.inventory.gold -= gold; return true; }
    public static bool Choose(int i) { ActorPlayer p = StateMgr.instance.player; Path[] a = PathsOf(p); if (a == null || i < 1 || i > a.Length || p.level < 10 || Get("path") == i || !Pay(p, PathCost(p))) return false; Set("path", i); Refresh(); return true; }
    // Sama dengan efek EFFECT_RESET_SKILLS dan EFFECT_RESET_ATTS milik game (dulu hanya lewat toko pembelian online).
    public static bool ResetSkills()
    {
        ActorPlayer p = StateMgr.instance.player; if (!Pay(p, SkillCost(p))) return false; p.abilityMgr.pointsToSpend = p.level - 1; p.abilityMgr.clearAll(); CharClass c = p.gameData.getCharClass(p.charClass);
        foreach (string id in c.startingAbilityList) foreach (string gid in c.abilityGroupList) { AbilityGroup g = p.gameData.getAbilityGroup(gid); if (g.getAbilityIndex(id) > -1) { p.abilityMgr.addAbility(g, p.gameData.getAbility(id), 1); break; } }
        p.activatePassiveAbilities(); p.calcDerivedStats(); return true;
    }
    public static bool ResetAtts() { ActorPlayer p = StateMgr.instance.player; if (!Pay(p, AttCost(p))) return false; p.setBaseRaceAtts(); p.attPointsToSpend = p.level - 1; p.calcDerivedStats(); return true; }
}
