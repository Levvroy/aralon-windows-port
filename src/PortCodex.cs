// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Panduan: ensiklopedia role di menu utama dan di dalam game. Digambar dengan PortSkin dari atlas asli game.
// Pohon keahlian, biaya, jeda, dan syarat dibaca langsung dari GameDataLoader, jadi selalu sama dengan yang dipakai game.
using System; using System.Collections; using System.Collections.Generic; using System.Text.RegularExpressions; using UnityEngine;

public static class PortCodex
{
    const float W = 1080f, H = 652f;                    // ukuran panel pada tinggi layar 720
    const int ArrowRight = 170, ArrowDown = 171, ArrowLeft = 172, EmptySlot = 120;
    public static int Page, Role, Tab, GlossaryPage; public static string Picked;
    static string hover;                                // keahlian di bawah kursor, untuk rincian di kaki panel
    static readonly Color Green = new Color(0.5f, 1f, 0.45f), Red = new Color(1f, 0.6f, 0.5f), Faint = new Color(0.7f, 0.68f, 0.62f);

    static string L(string en, string id) { return PortLang.P(en, id); }
    static GameDataLoader Data { get { return GameDataMgr.instance != null ? GameDataMgr.instance.gameDataLoader : null; } }
    static ActorPlayer Me { get { return StateMgr.instance != null ? StateMgr.instance.player : null; } }
    static CodexRole Now { get { return CodexData.Roles[Role]; } }

    public static void OnOpen()
    {
        ActorPlayer p = Me; if (p == null) return;
        for (int i = 0; i < CodexData.Roles.Length; i++) if (CodexData.Roles[i].ClassId == p.charClass) { if (Role != i) Picked = null; Role = i; }
        level = p.level; for (int i = 0; i < 5; i++) att[i] = Mathf.Clamp(p.getCurrentAttInt(i), 10, 60);
    }
    public static void Step(int d) { if (d != 0) Page = (Page + d + 5) % 5; }

    // ---- kerangka ----
    static void Text(float x, float y, string t, Color c) { PortSkin.Text(PortSkin.M, x, y, t, c, 1f); }
    static void Small(float x, float y, string t, Color c) { PortSkin.Text(PortSkin.S, x, y, t, c, 1f); }
    static float Para(float x, float y, float w, string t) { return Para(x, y, w, t, Color.white); }
    static float Para(float x, float y, float w, string t, Color c) { foreach (string l in PortSkin.Wrap(PortSkin.M, t, w)) { Text(x, y, l, c); y += 21f; } return y; }
    static float SmallPara(float x, float y, float w, string t, Color c) { foreach (string l in PortSkin.Wrap(PortSkin.S, t, w)) { Small(x, y, l, c); y += 17f; } return y; }
    static void SmallMid(float mid, float y, string t, Color c) { Small(mid - PortSkin.Width(PortSkin.S, t) / 2, y, t, c); }

    public static bool Draw(float sw, float k)          // true = tutup
    {
        Matrix4x4 old = GUI.matrix;
        if (sw < W + 10f) { float s = sw / (W + 10f); GUI.matrix = Matrix4x4.TRS(new Vector3(0, (1 - s) * 360f * k, 0), Quaternion.identity, new Vector3(k * s, k * s, 1)); sw = W + 10f; }
        bool close = Panel(sw); GUI.matrix = old; return close;
    }
    static bool Panel(float sw)
    {
        Rect r = new Rect(sw / 2 - W / 2, 34, W, H); PortSkin.Panel(r); hover = null;
        string h = L("Guide", "Panduan"); Text(sw / 2 - PortSkin.Width(PortSkin.M, h) / 2, r.y + 24, h, Color.white);
        if (PortSkin.Close(new Rect(r.xMax - 36, r.y + 12, 24, 24))) return true;
        Page = PortSkin.Tabs(new Rect(r.x + 18, r.y + 42, W - 32, 36), Page, new string[] { L("Roles", "Role"), L("Compare", "Bandingkan"), L("Combat", "Pertarungan"), L("World", "Dunia"), L("Glossary", "Glosarium") });
        PortSkin.Line(new Rect(r.x + 5, r.y + 82, W - 10, 4));
        float x = r.x + 24, y = r.y + 104; GameDataLoader d = Data;
        if (d == null) Text(x, y, L("Game data is still loading.", "Data game masih dimuat."), Color.white);
        else if (Page == 0) RolePage(d, x, y); else if (Page == 1) ComparePage(d, x, y); else if (Page == 2) CombatPage(x, y); else if (Page == 3) WorldPage(x, y); else GlossaryPage_(x, y);
        bool close = PortSkin.Button(new Rect(r.x + 24, r.yMax - 48, 150, 36), L("Close", "Tutup"));
        if (hover != null && d != null) Footer(d, r.x + 190, r.yMax - 42);
        return close;
    }
    static void Footer(GameDataLoader d, float x, float y)
    {
        Ability a = d.getAbility(hover); if (a == null) return;
        Small(x, y, a.name, PortSkin.Gold); SmallPara(x, y + 17, W - 220, Describe(a, 1), Color.white);
    }

    // ---- keahlian ----
    static readonly Regex number = new Regex(@"\d+"), tail = new Regex(@"\s\d+$");
    public static string Family(string name)
    {
        if (name.StartsWith("Apply ")) return name.EndsWith("Toxin") ? "Toxin" : "Poison";
        return tail.Replace(name, "");
    }
    static Effect EffectOf(Ability a, int type, int att)
    {
        foreach (object o in a.effectList) { Effect e = Data.getEffect(o as string); if (e != null && e.type == type && (att < 0 || e.effectDataInt == att)) return e; }
        return null;
    }
    // Angka diambil dari deskripsi asli, kecuali tiga keahlian yang deskripsinya tidak cocok dengan efeknya.
    public static string[] Numbers(Ability a, int rank)
    {
        string t = a.getTextDesc(rank); int cut = t.IndexOf("*Req"); if (cut >= 0) t = t.Substring(0, cut);
        List<string> n = new List<string>(); foreach (Match m in number.Matches(t)) n.Add(m.Value);
        string f = Family(PortLang.En(a)); Effect e;
        if (f == "Fury" || f == "Berserk")          // Fury asli menukar angka Strength dan pertahanan
        {
            n.Clear(); n.Add("" + EffectOf(a, Effect.EFFECT_INCREASE_ATTRIBUTE, ActorBase.ATT_STRENGTH).minPower * rank); n.Add("" + EffectOf(a, Effect.EFFECT_INCREASE_ATTRIBUTE, ActorBase.ATT_MELEE_POWER_BONUS).minPower * rank); n.Add("" + EffectOf(a, 2, ActorBase.ATT_DEFENSE).minPower * rank);
        }
        else if (f == "Backstab") n.Insert(0, "" + EffectOf(a, 10, -1).minPower);
        else if (n.Count > 1 && n[0] == "0" && n[1] == "0" && (e = EffectOf(a, 4, -1)) != null) { n[0] = "" + e.minPower * rank; n[1] = "" + e.maxPower * rank; }      // Judgement 2 tertulis "0 to 0"
        return n.ToArray();
    }
    public static string Describe(Ability a, int rank)
    {
        Txt t; if (!CodexData.Skill.TryGetValue(Family(PortLang.En(a)), out t)) return a.getTextDesc(rank).Replace("\n", " ");
        try { return string.Format(t.ToString(), Numbers(a, rank)); } catch (FormatException) { return a.getTextDesc(rank).Replace("\n", " "); }
    }
    static AbilityGroup Group(GameDataLoader d, CodexRole r) { CharClass c = d.getCharClass(r.ClassId); return c == null ? null : d.getAbilityGroup((string)c.abilityGroupList[0]); }
    static bool Starts(GameDataLoader d, CodexRole r, string id) { return d.getCharClass(r.ClassId).startingAbilityList.Contains(id); }
    static int Rank(string id) { ActorPlayer p = Me; return p != null && p.charClass == Now.ClassId && p.abilityMgr.hasAbility(id) ? p.abilityMgr.getAbilitySkillLevel(id) : 0; }
    static bool Over(Rect r) { return r.Contains(Event.current.mousePosition); }
    static string Seconds(int ticks) { int s = ticks * 2; return s >= 120 ? s / 60 + L(" min", " menit") : s + L(" s", " dtk"); }      // satu tick game = 2 detik

    static bool SkillIcon(GameDataLoader d, Rect r, string id, bool frame)      // true = diklik
    {
        Ability a = d.getAbility(id); if (a == null) return false;
        PortSkin.Icon(r, EmptySlot); PortSkin.Icon(r, a.iconId); if (Over(r)) { hover = id; PortSkin.SlotFrame(r, Color.white); } else if (frame) PortSkin.SlotFrame(r, Color.yellow);
        return PortSkin.Hit(r);
    }
    static void Jump(string id) { Page = 0; Tab = 1; Picked = id; }

    // ---- halaman role ----
    static void RolePage(GameDataLoader d, float x, float y)
    {
        for (int i = 0; i < CodexData.Roles.Length; i++)
        {
            Rect b = new Rect(x - 6, y - 6 + i * 62, 158, 54); if (PortSkin.Button(b, "", i == Role)) { Role = i; Picked = null; }
            PortSkin.Icon(new Rect(b.x + 9, b.y + 9, 36, 36), CodexData.Roles[i].Icon); Text(b.x + 54, b.y + 27, PortLang.T(CodexData.Roles[i].ClassName), i == Role ? Color.yellow : Color.white);
        }
        ActorPlayer p = Me; if (p != null && p.charClass == Now.ClassId) SmallPara(x, y + 324, 146, L("This is your role. Your ranks are shown in the skill tree.", "Ini role-mu. Tingkat keahlianmu tampil di pohon keahlian."), Green);
        x += 172; CodexRole r = Now;
        Text(x, y + 4, r.Name.ToString(), PortSkin.Gold); Small(x, y + 26, r.Tagline.ToString(), PortSkin.Soft);
        Tab = PortSkin.Tabs(new Rect(x, y + 42, 862, 32), Tab, new string[] { L("Overview", "Ringkasan"), L("Skill tree", "Pohon keahlian"), L("How to fight", "Cara bertarung"), L("Level plan", "Urutan belajar"), L("Paths", "Jalur") }); y += 96;
        if (Tab == 0) Overview(r, x, y); else if (Tab == 1) Tree(d, r, x, y); else if (Tab == 2) Flow(d, r, x, y); else if (Tab == 3) Plan(d, r, x, y); else Paths(r, x, y);
    }
    static void Overview(CodexRole r, float x, float y)
    {
        float top = y; Text(x, y, L("How it works", "Cara kerja"), PortSkin.Gold); y = Para(x, y + 26, 440, r.How.ToString()) + 12;
        Text(x, y, L("Strengths", "Kelebihan"), PortSkin.Gold); y += 25; foreach (Txt t in r.Good) y = Bullet(x, y, 440, "+", Green, t); y += 10;
        Text(x, y, L("Watch out", "Perhatikan"), PortSkin.Gold); y += 25; foreach (Txt t in r.Care) y = Bullet(x, y, 440, "!", Red, t);
        x += 480; y = top; float w = 380;
        Text(x, y, L("Gear", "Perlengkapan"), PortSkin.Gold); for (int i = 0; i < r.GearIcons.Length; i++) { Rect c = new Rect(x + i * 52, y + 18, 46, 46); PortSkin.Icon(c, EmptySlot); PortSkin.Icon(c, r.GearIcons[i]); } y = Para(x, y + 82, w, r.Gear.ToString()) + 12;
        Text(x, y, L("Attribute points, in this order", "Poin atribut, urut dari yang utama"), PortSkin.Gold); y += 26;
        for (int i = 0; i < r.Stats.Length; i++) { PortSkin.Bar(new Rect(x, y - 6, 70, 12), 1f - i * 0.3f, PortSkin.Xp, 1f); y = Para(x + 82, y, w - 82, r.Stats[i].ToString()) + 4; } y += 10;
        Text(x, y, L("Fitting race", "Ras yang cocok"), PortSkin.Gold); y = Para(x, y + 25, w, r.Races.ToString()) + 4;
        SmallPara(x, y, w, L("A role gives no hidden bonus. It only decides your skills and what you can wear.", "Role tidak memberi bonus tersembunyi. Role hanya menentukan keahlian dan apa yang bisa kaupakai."), PortSkin.Soft);
    }
    static float Bullet(float x, float y, float w, string sign, Color c, Txt t) { Text(x, y, sign, c); return Para(x + 18, y, w - 18, t.ToString()) + 2; }

    static void Tree(GameDataLoader d, CodexRole r, float x, float y)
    {
        AbilityGroup g = Group(d, r); if (g == null) return; const float cw = 78f, ch = 56f, s = 40f; if (Picked == null) Picked = r.Plan[0].Split(':')[0];
        for (int i = 0; i < g.abilityList.Count; i++)
        {
            string id = g.abilityList[i] as string; bool bridge = id == AbilityGroup.DEPENDENCY_BRIDGE; if (string.IsNullOrEmpty(id)) continue;
            float cx = x + 6 + i % 5 * cw, cy = y - 8 + i / 5 * ch; string dep = g.dependencyList[i] as string;
            if (dep == "V") PortSkin.Icon(new Rect(cx + s / 2 - 9, cy - 17, 18, 18), ArrowDown); else if (dep == ">") PortSkin.Icon(new Rect(cx - cw + s + 10, cy + s / 2 - 9, 18, 18), ArrowRight); else if (dep == "<") PortSkin.Icon(new Rect(cx + s + 10, cy + s / 2 - 9, 18, 18), ArrowLeft);
            if (bridge) continue;
            if (SkillIcon(d, new Rect(cx, cy, s, s), id, id == Picked)) Picked = id;
            Ability a = d.getAbility(id); int have = Rank(id); if (have > 0 || Starts(d, r, id)) Small(cx + s - 8, cy + s - 7, "" + Mathf.Max(1, have), have >= a.maxSkill || a.maxSkill == 1 ? Green : PortSkin.Gold);
        }
        Detail(d, r, g, x + 410, y);
        SmallPara(x + 410, y + 366, 450, L("Number on an icon: ranks you have, or the rank this role starts with. An arrow means the skill before it must be at full rank.", "Angka di ikon: tingkat yang kaupunya atau tingkat awal role ini. Panah berarti keahlian sebelumnya harus penuh dulu."), PortSkin.Soft);
    }
    static void Detail(GameDataLoader d, CodexRole r, AbilityGroup g, float x, float y)
    {
        Ability a = d.getAbility(Picked); if (a == null) return; const float w = 450f; float top = y;
        PortSkin.Icon(new Rect(x, y - 10, 50, 50), EmptySlot); PortSkin.Icon(new Rect(x, y - 10, 50, 50), a.iconId); Text(x + 62, y + 2, a.name, PortSkin.Gold);
        Small(x + 62, y + 24, a.isPassive() ? L("Always on", "Selalu aktif") : L("You press it", "Ditekan"), PortSkin.Soft); y += 62;
        y = Para(x, y, w, Describe(a, 1)); if (a.maxSkill > 1) { y = Para(x, y + 5, w, L("At rank ", "Di tingkat ") + a.maxSkill + ": " + Describe(a, a.maxSkill), Green); } y += 10;
        y = Row(x, y, L("Ranks", "Tingkat"), "" + a.maxSkill); if (a.minTrainLevel > 1) y = Row(x, y, L("From level", "Mulai level"), "" + a.minTrainLevel);
        if (!a.isPassive())
        {
            y = Row(x, y, L("Cost", "Biaya"), a.healthCost > 0 ? a.healthCost + L(" health", " nyawa") : a.manaCost > 0 ? a.manaCost + L(" energy", " energi") : L("Free", "Gratis"));
            if (a.cooldown > 0) y = Row(x, y, L("Cooldown", "Jeda"), Seconds(a.cooldown)); if (a.duration > 0 && a.duration < 5000) y = Row(x, y, a.applyEvent == Ability.APPLY_ON_ATTACK_TARGET_ONCE ? L("Hit within", "Pukul dalam") : L("Lasts", "Bertahan"), Seconds(a.duration));
        }
        string need = Needs(d, a); if (need != "") y = Row(x, y, L("Needs", "Syarat"), need);
        string dep = g.getDependencyAbilityId(g.getAbilityIndex(a.id)); Ability b = string.IsNullOrEmpty(dep) ? null : d.getAbility(dep); if (b != null) y = Row(x, y, L("After", "Setelah"), b.name + (b.maxSkill > 1 ? L(" at rank ", " tingkat ") + b.maxSkill : ""));
    }
    static float Row(float x, float y, string a, string b) { Text(x, y, a, Faint); return Para(x + 130, y, 320, b); }
    static string Needs(GameDataLoader d, Ability a)
    {
        List<string> n = new List<string>(); if (a.reqWeapon == Ability.WEAPON_REQ_MELEE) n.Add(L("melee weapon", "senjata jarak dekat")); if (a.reqWeapon == Ability.WEAPON_REQ_RANGE) n.Add(L("bow", "busur")); if (a.reqWeapon == Ability.WEAPON_REQ_SHIELD) n.Add(L("shield", "perisai")); if (a.reqWeapon == Ability.WEAPON_REQ_DUAL) n.Add(L("two weapons", "dua senjata"));
        if (a.reqStunned) n.Add(L("stunned enemy", "musuh pingsan")); if (a.reqBehind) n.Add(L("stand behind the enemy", "berdiri di belakang musuh")); if (a.reqStealth) n.Add(L("stealth", "sedang mengendap")); if (a.reqBlocked) n.Add(L("a block first", "memblok dulu")); if (a.reqParried) n.Add(L("a parry first", "menangkis dulu")); if (a.reqNoCombat) n.Add(L("out of combat", "di luar pertarungan"));
        if (!string.IsNullOrEmpty(a.consumeItem)) { Item i = d.getItem(a.consumeItem); if (i != null) n.Add(L("uses up 1 ", "menghabiskan 1 ") + i.name); }
        return string.Join(", ", n.ToArray());
    }

    static void Flow(GameDataLoader d, CodexRole r, float x, float y)
    {
        const float rh = 92f; y -= 10;
        for (int i = 0; i < r.Flow.Length; i++)
        {
            CodexPhase f = r.Flow[i]; Rect b = new Rect(x, y + i * (rh + 6), 862, rh); PortSkin.Plate(b, 0.8f, 0.85f); float ty = b.y + 19;
            Text(b.x + 14, ty, (i + 1) + ". " + f.Title, PortSkin.Gold); SmallPara(b.x + 14, ty + 21, 400, f.Text.ToString(), Color.white);
            float cx = b.x + 440;
            for (int n = 0; n < f.Skills.Length; n++)
            {
                string id = f.Skills[n].TrimStart('|'); if (SkillIcon(d, new Rect(cx + 34, b.y + 10, 46, 46), id, false)) Jump(id);
                Ability a = d.getAbility(id); if (a != null) SmallMid(cx + 57, b.y + 70, Family(PortLang.En(a)) == "Poison" ? L("Poison", "Racun") : (PortLang.Id ? PortLang.Short(a) : Family(a.name).Replace("Summon ", "")), Color.white);
                if (n + 1 < f.Skills.Length) { if (f.Skills[n + 1][0] == '|') SmallMid(cx + 124, b.y + 33, L("or", "atau"), PortSkin.Gold); else PortSkin.Icon(new Rect(cx + 112, b.y + 21, 24, 24), ArrowRight); } cx += 136;
            }
            if (i + 1 < r.Flow.Length) PortSkin.Icon(new Rect(b.x + 422, b.yMax - 9, 24, 24), ArrowDown);
        }
        Small(x + 4, y + 4 * (rh + 6) + 8, L("Click an icon to open it in the skill tree.", "Klik ikon untuk membukanya di pohon keahlian."), PortSkin.Soft);
    }

    // Level tiap langkah dihitung dengan aturan game: satu poin per level, level minimal, dan keahlian sebelumnya harus penuh.
    public class PlanStep { public string Id; public int From, To, At, Done; public string Error; }
    public static List<PlanStep> Schedule(GameDataLoader d, CodexRole r)
    {
        AbilityGroup g = Group(d, r); Dictionary<string, int> have = new Dictionary<string, int>(); foreach (object o in d.getCharClass(r.ClassId).startingAbilityList) have[(string)o] = 1;
        List<PlanStep> l = new List<PlanStep>(); int spent = 0;
        foreach (string q in r.Plan)
        {
            string[] c = q.Split(':'); PlanStep s = new PlanStep(); s.Id = c[0]; s.To = int.Parse(c[1]); int rank; have.TryGetValue(s.Id, out rank); s.From = rank; Ability a = d.getAbility(s.Id); int at = g.getAbilityIndex(s.Id);
            if (a == null || at < 0) { s.Error = "bukan keahlian role ini"; l.Add(s); continue; }
            string dep = g.getDependencyAbilityId(at); int depRank; if (!string.IsNullOrEmpty(dep) && (!have.TryGetValue(dep, out depRank) || depRank < d.getAbility(dep).maxSkill)) s.Error = "syarat " + dep + " belum penuh"; if (s.To > a.maxSkill || s.To <= rank) s.Error = "tingkat " + s.To + " tidak sah";
            s.At = Mathf.Max(spent + 2, a.minTrainLevel); spent += s.To - rank; s.Done = Mathf.Max(spent + 1, a.minTrainLevel); if (s.Done > 50) s.Error = "lewat level 50"; have[s.Id] = s.To; l.Add(s);
        }
        return l;
    }
    static void Plan(GameDataLoader d, CodexRole r, float x, float y)
    {
        y = SmallPara(x, y - 6, 862, L("One order that works. Each step shows the level at which you can finish it with one skill point per level. Change it as you like, or reset your points in the Adventurer's Book.", "Salah satu urutan yang berhasil. Tiap langkah menampilkan level saat langkah itu selesai dengan satu poin keahlian per level. Ubah sesukamu, atau atur ulang poinnya di Buku Petualang."), PortSkin.Soft) + 6;
        List<PlanStep> l = Schedule(d, r); const float cw = 172f, ch = 78f; int n = 0;
        foreach (PlanStep s in l)
        {
            Ability a = d.getAbility(s.Id); if (a == null) continue; Rect b = new Rect(x + n % 5 * cw, y + n / 5 * ch, cw - 8, ch - 8); bool done = Rank(s.Id) >= s.To; PortSkin.Plate(b, 0.7f, 0.85f);
            if (SkillIcon(d, new Rect(b.x + 9, b.y + 9, 40, 40), s.Id, false)) Jump(s.Id);
            Text(b.x + 57, b.y + 19, "Lv " + s.Done, done ? Green : PortSkin.Gold); Small(b.x + 57, b.y + 39, a.maxSkill == 1 ? L("learn", "pelajari") : L("rank ", "tingkat ") + s.To, Color.white);
            string t = PortLang.Id ? PortLang.Short(a) : a.name.Replace("Summon Fire Elemental", "Fire Elemental").Replace("Summon ", "").Replace("Apply ", ""); SmallMid(b.x + b.width / 2, b.y + 58, t, PortSkin.Soft); n++;
        }
    }
    static void Paths(CodexRole r, float x, float y)
    {
        PortBuild.Path[] a = PortBuild.PathsFor(r.ClassName); if (a == null) return;
        y = SmallPara(x, y - 6, 862, L("Added in this version. Choose one path at level 10 in the Adventurer's Book. It grows at levels 20, 30 and 40.", "Tambahan di versi ini. Pilih satu jalur di level 10 lewat Buku Petualang. Jalur itu tumbuh di level 20, 30, dan 40."), PortSkin.Soft) + 6;
        for (int i = 0; i < a.Length; i++)
        {
            Rect b = new Rect(x + i * 289, y, 282, 320); PortSkin.Plate(b, 0.8f, 0.85f); float ty = b.y + 22; Text(b.x + 14, ty, a[i].Name, PortSkin.Gold); ty = SmallPara(b.x + 14, ty + 22, 254, a[i].Desc, PortSkin.Soft) + 12;
            foreach (PortBuild.Node n in a[i].n) { Text(b.x + 14, ty, "Lv " + n.lv, PortSkin.Gold); ty = Para(b.x + 68, ty, 202, PortBuild.Describe(n)) + 8; }
        }
    }

    // ---- bandingkan ----
    static void ComparePage(GameDataLoader d, float x, float y)
    {
        const float lw = 220f, cw = 162f, rh = 41f;
        for (int c = 0; c < CodexData.Roles.Length; c++) { CodexRole r = CodexData.Roles[c]; float cx = x + lw + c * cw; PortSkin.Icon(new Rect(cx, y - 14, 34, 34), r.Icon); Text(cx + 42, y + 3, PortLang.T(r.ClassName), PortSkin.Gold); }
        y += 32; Text(x, y + 6, L("Heaviest armor", "Zirah terberat"), Color.white); string[] ar = { L("Heavy", "Berat"), L("Heavy", "Berat"), L("Medium", "Sedang"), L("Medium", "Sedang"), L("Light", "Ringan") }; for (int c = 0; c < 5; c++) Text(x + lw + c * cw, y + 6, ar[c], Color.white); y += 32;
        for (int i = 0; i < CodexData.TraitName.Length; i++)
        {
            PortSkin.Line(new Rect(x, y - 8, W - 48, 2)); Text(x, y + 13, CodexData.TraitName[i].ToString(), Color.white);
            for (int c = 0; c < CodexData.Roles.Length; c++) { string[] s = CodexData.Roles[c].Traits[i]; float cx = x + lw + c * cw; if (s.Length == 0) Text(cx + 12, y + 13, "-", Faint); for (int n = 0; n < s.Length; n++) if (SkillIcon(d, new Rect(cx + n * 40, y - 3, 34, 34), s[n], false)) { Role = c; Jump(s[n]); } }
            y += rh;
        }
        Small(x, y + 6, L("Each icon is a skill. Point at it to read what it does, click to open it.", "Tiap ikon adalah keahlian. Arahkan kursor untuk membaca, klik untuk membuka."), PortSkin.Soft);
    }

    // ---- pertarungan ----
    static float level = 10; static readonly float[] att = { 15, 12, 15, 10, 10 };
    static void CombatPage(float x, float y)
    {
        float top = y; foreach (Txt[] t in CodexData.Combat) { Text(x, y, t[0].ToString(), PortSkin.Gold); y = SmallPara(x, y + 22, 520, t[1].ToString(), Color.white) + 10; }
        x += 565; y = top; const float w = 465f; Rect b = new Rect(x - 12, y - 14, w + 24, 486); PortSkin.Plate(b, 0.8f, 0.85f);
        Text(x, y + 6, L("Try it: move the sliders", "Coba: geser nilainya"), PortSkin.Gold); y += 38; level = Slide(x, y, L("Level", "Tingkat"), level, 1, 50); y += 31;
        for (int i = 0; i < 5; i++) { att[i] = Slide(x, y, CodexData.AttName(i), att[i], 10, 60); y += 31; } y += 4; PortSkin.Line(new Rect(x, y - 8, w, 3)); y += 14;
        int lv = (int)level; float hp = 2 * lv * att[2], mp = 2 * lv * att[3], rating = lv * 5 * (1 + 0.05f * (att[0] - 10)), crit = 3 + att[1] * 0.5f, hit = Mathf.Max(15, 90 - att[1]), regen = 2 + att[4] * 0.25f;
        y = Result(x, y, L("Health", "Nyawa"), hp.ToString("0"), att[2] / 60f, PortSkin.Hp); y = Result(x, y, L("Energy", "Energi"), mp.ToString("0"), att[3] / 60f, PortSkin.Energy); y = Result(x, y, L("Attack rating", "Nilai serang"), rating.ToString("0"), (1 + 0.05f * (att[0] - 10)) / 3.5f, PortSkin.Xp);
        y = Result(x, y, L("Critical chance", "Peluang kritis"), Mathf.Floor(crit) + "%", crit / 100f, PortSkin.Xp); y = Result(x, y, L("Enemy hits you", "Kena pukul"), hit.ToString("0") + "%", hit / 100f, PortSkin.Hp); y = Result(x, y, L("Recovery per 2 s", "Pulih per 2 detik"), regen.ToString("0.#") + "%", regen / 20f, PortSkin.Energy);
        SmallPara(x, y + 2, w, L("Without gear, against an enemy of your own level. The first three bars compare with 60 points in that attribute.", "Tanpa perlengkapan, melawan musuh selevel. Tiga bar pertama dibandingkan dengan 60 poin di atribut itu."), PortSkin.Soft);
    }
    static float Slide(float x, float y, string t, float v, float a, float b) { Text(x, y, t, Color.white); v = Mathf.Round(PortSkin.Slider(x + 120, y, 290, v, a, b)); Text(x + 424, y, v.ToString("0"), PortSkin.Gold); return v; }
    static float Result(float x, float y, string t, string v, float part, int fill) { Text(x, y, t, Color.white); PortSkin.Bar(new Rect(x + 170, y - 6, 210, 12), part, fill, 1f); Text(x + 394, y, v, PortSkin.Gold); return y + 27; }

    // ---- dunia ----
    static void WorldPage(float x, float y)
    {
        Text(x, y, L("Races: starting attributes", "Ras: atribut awal"), PortSkin.Gold); y += 18;
        for (int i = 0; i < 3; i++)
        {
            Rect b = new Rect(x + i * 346, y, 338, 154); PortSkin.Plate(b, 0.8f, 0.85f); Text(b.x + 14, b.y + 20, PortLang.T(CodexData.RaceName[i]), PortSkin.Gold);
            for (int a = 0; a < 5; a++) { int v = CodexData.RaceAtt[i][a]; float ry = b.y + 45 + a * 21; Text(b.x + 14, ry, CodexData.AttName(a), v > 10 ? Color.white : Faint); PortSkin.Bar(new Rect(b.x + 120, ry - 6, 160, 12), (v - 7) / 7f, v > 10 ? PortSkin.Xp : PortSkin.Energy, 1f); Text(b.x + 294, ry, "" + v, v > 10 ? Green : Faint); }
        }
        y += 180; Text(x, y, L("Difficulty, chosen with a new character", "Kesulitan, dipilih saat membuat karakter"), PortSkin.Gold); y += 26;
        string[] nm = { L("Casual", "Santai"), "Normal", L("Hard", "Sulit") }, ds = { L("faster leveling", "naik level lebih cepat"), L("normal leveling", "naik level normal"), L("slower leveling", "naik level lebih lambat") }; int[] hp = { 70, 100, 150 };
        for (int i = 0; i < 3; i++) { float cx = x + i * 346; Text(cx, y, nm[i], Color.white); PortSkin.Bar(new Rect(cx + 70, y - 6, 120, 12), hp[i] / 150f, PortSkin.Hp, 1f); Small(cx + 200, y, hp[i] + L("% health", "% nyawa"), PortSkin.Gold); Small(cx + 70, y + 18, L("enemies, ", "musuh, ") + ds[i], PortSkin.Soft); }
        y += 50; Text(x, y, L("Added in this version", "Tambahan di versi ini"), PortSkin.Gold); y += 14;
        for (int i = 0; i < CodexData.World.Length; i++) { Rect b = new Rect(x + i % 3 * 346, y + i / 3 * 96, 338, 90); PortSkin.Plate(b, 0.8f, 0.85f); Text(b.x + 12, b.y + 18, CodexData.World[i][0].ToString(), PortSkin.Gold); if (i == 0) for (int q = 1; q < 5; q++) PortSkin.SlotFrame(new Rect(b.xMax - 118 + q * 22, b.y + 8, 20, 20), PortLoot.Col[q]); SmallPara(b.x + 12, b.y + 38, 316, CodexData.World[i][1].ToString(), Color.white); }
    }

    // ---- glosarium ----
    static void GlossaryPage_(float x, float y)
    {
        List<Txt[]> l = new List<Txt[]>(CodexData.Glossary); l.Sort(delegate(Txt[] a, Txt[] b) { return string.Compare(a[0].ToString(), b[0].ToString(), StringComparison.OrdinalIgnoreCase); });
        const int rows = 7, per = rows * 2; int pages = (l.Count + per - 1) / per; GlossaryPage = Mathf.Clamp(GlossaryPage, 0, pages - 1);
        for (int i = GlossaryPage * per; i < Mathf.Min(l.Count, (GlossaryPage + 1) * per); i++) { int n = i - GlossaryPage * per; float cx = x + n / rows * 520, cy = y + n % rows * 62; Text(cx, cy, l[i][0].ToString(), PortSkin.Gold); SmallPara(cx, cy + 21, 490, l[i][1].ToString(), Color.white); }
        y += rows * 62 + 8; if (PortSkin.Button(new Rect(x, y, 90, 30), "<")) GlossaryPage--; if (PortSkin.Button(new Rect(x + 100, y, 90, 30), ">")) GlossaryPage++; Small(x + 206, y + 15, (GlossaryPage + 1) + " / " + pages, PortSkin.Soft);
    }
}
