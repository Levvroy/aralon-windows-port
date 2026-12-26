// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Tahap 4: bengkel. Bongkar benda menjadi serpihan dan esensi, tempa ke tingkat lebih tinggi, racik ulang satu sifat, gabung rune.
// Hasilnya tetap memakai ID "<asli>~<tingkat><benih>" dari PortLoot, jadi format save tidak berubah. Biaya dari balance/sim4.py.
using System; using System.Collections; using System.Collections.Generic; using UnityEngine;

public static class PortForge
{
    public const int IconShard = 315, IconEssence = 193;
    public static int Shards { get { return PortBuild.Get("shard"); } set { PortBuild.Set("shard", Mathf.Max(0, value)); } }
    public static int Essence { get { return PortBuild.Get("ess"); } set { PortBuild.Set("ess", Mathf.Max(0, value)); } }
    public class Cost
    {
        public int sh, es, gold; public Cost(int s, int e, int g) { sh = s; es = e; gold = g; }
        public bool Ok(ActorPlayer p) { return Shards >= sh && Essence >= es && p.inventory.gold >= gold; }
        public void Pay(ActorPlayer p) { if (sh > 0) Shards -= sh; if (es > 0) Essence -= es; p.inventory.gold -= gold; }
        public string Text { get { string t = ""; if (sh > 0) t += sh + PortLang.P(" shards", " serpihan"); if (es > 0) t += (t == "" ? "" : ", ") + es + PortLang.P(" essence", " esensi"); if (gold > 0) t += (t == "" ? "" : ", ") + gold + PortLang.P(" gold", " emas"); return t; } }
    }
    static readonly int[] tSh = { 10, 20, 36, 70 }, tEs = { 0, 3, 14, 50 }, tMul = { 1, 2, 4, 8 }, gBase = { 60, 240, 750, 2000 };

    // Bengkel bisa dibuka di mana saja, tetapi di dekat tempat tempa atau meja kerja emasnya lebih murah 25%.
    public static bool Near;
    public static void Locate()
    {
        Near = false; StateMgr s = StateMgr.instance; if (s == null || s.player == null) return;
        foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(CraftStation))) { CraftStation c = (CraftStation)o; if (c.craftStationType != CraftStation.CRAFT_STATION_TYPE.COOKING_FIRE && (c.transform.position - s.player.myTransform.position).sqrMagnitude < 144f) Near = true; }
    }
    static int G(float g) { return Mathf.RoundToInt(g * (Near ? 0.75f : 1f)); }

    public static bool Works(Item i) { return i != null && PortLoot.Fits(PortLoot.BaseOf(i)); }
    public static Cost TemperCost(Item i) { int r = PortLoot.RarityOf(i), t = PortLoot.Tier(PortLoot.BaseOf(i)); return new Cost(tSh[r] * t, tEs[r], G(gBase[t - 1] * tMul[r])); }
    // Benih dipertahankan: sifat yang sudah ada tetap jenisnya dan hanya bertambah kuat, jadi hasilnya bisa dilihat sebelum membayar.
    public static string NextId(Item i) { int r = PortLoot.RarityOf(i); if (r >= 4) return null; if (r == 0) return PortLoot.Make(i.id, 1); int q = i.id.IndexOf('~'); return i.id.Substring(0, q + 1) + (r + 1) + i.id.Substring(q + 2); }
    public static Item Preview(Item i) { return PortLoot.RarityOf(i) < 1 || PortLoot.RarityOf(i) >= 4 ? null : PortLoot.owner.getItem(NextId(i)); }
    public static List<string> Props(Item i) { List<string> l = new List<string>(); if (i != null) foreach (string e in i.effectList) if (e.StartsWith("px~")) l.Add(e); return l; }
    public static string PropText(string e) { return PortLoot.owner.getEffect(e).getDesc(); }
    public static string PropsText(Item i) { string t = ""; foreach (string e in i.effectList) t += (t == "" ? "" : ", ") + PropText(e); return t; }

    static bool SlotOk(ActorPlayer p, int slot) { return slot >= 0 && slot < p.inventory.slot.Length && !p.inventory.slot[slot].isEmpty; }
    // Mengganti benda di tempatnya: rune, racun, isi, tautan tombol, dan nyawa tetap.
    static void Put(ActorPlayer p, int slot, string id)
    {
        ItemInstance o = p.inventory.slot[slot].itemInstance, n = new ItemInstance(PortLoot.owner.getItem(id), o.currentCharges); n.runeItemId = o.runeItemId; if (o.onAttackCharges > 0 && o.abilityOnAttack != null) n.setAbilityOnAttack(o.abilityOnAttack, o.onAttackAbilitySkill, o.onAttackCharges);
        int hp = p.currentHealth, mp = p.currentMana; string was = o.item.id; if (p.inventory.isEquipSlot(slot)) p.inventory.setItemAtSlot(n, slot); else p.inventory.slot[slot].itemInstance = n;      // setItemAtSlot juga melepas senjata yang dipakai bila slot tas berisi senjata
        bool left = p.inventory.hasItem(was);
        if (!left) foreach (PlayerAction a in p.actionLinks) if (a.actionType == PlayerAction.PLAYER_ACTION_ITEM_EQUIP && a.actionId == was) a.SetData(PlayerAction.PLAYER_ACTION_ITEM_EQUIP, id);
        PortBuild.Refresh(); p.currentHealth = Mathf.Min(hp, p.maxHealth); p.currentMana = Mathf.Min(mp, p.maxMana); DataTable t = PortBuild.Tab(); if (t != null && !left) t.htData.Remove("rc~" + was);
    }
    public static bool Temper(int slot)
    {
        ActorPlayer p = StateMgr.instance.player; if (!SlotOk(p, slot)) return false; Item i = p.inventory.slot[slot].itemInstance.item; if (!Works(i) || PortLoot.RarityOf(i) >= 4) return false; Cost c = TemperCost(i); if (!c.Ok(p)) return false;
        string id = NextId(i); if (PortLoot.owner.getItem(id) == null) return false; c.Pay(p); Put(p, slot, id); return true;
    }
    // ---- racik ulang: satu sifat diganti, sifat lain dan kekuatan legenda dikunci ----
    static int Times(Item i) { return PortBuild.Get("rc~" + i.id); }
    public static Cost RerollCost(Item i) { int r = PortLoot.RarityOf(i), t = PortLoot.Tier(PortLoot.BaseOf(i)); return new Cost(6 * t * r, r - 1, G(gBase[t - 1] * 0.5f * (1f + 0.25f * Mathf.Min(8, Times(i))))); }
    public static string Pending; public static int PendingSlot = -1;
    public static string FindReroll(Item i, int change)
    {
        List<string> now = Props(i); int r = PortLoot.RarityOf(i); if (r < 1 || change < 0 || change >= now.Count) return null; string b = i.id.Substring(0, i.id.IndexOf('~')); int leg = PortLoot.LegendIndex(i); string old = now[change]; now.RemoveAt(change);
        for (int n = 0; n < 20000; n++)
        {
            string id = PortLoot.Make(b, r); Item v = PortLoot.Compose(PortLoot.owner, id); if (v == null) return null; List<string> q = Props(v); if (q.Count != now.Count + 1 || leg >= 0 && PortLoot.LegendIndex(v) != leg) continue; bool ok = true; foreach (string k in now) if (!q.Remove(k)) ok = false; if (ok && q[0] != old) return id;
        }
        return null;
    }
    public static bool Reroll(int slot, int change)
    {
        ActorPlayer p = StateMgr.instance.player; if (!SlotOk(p, slot)) return false; Item i = p.inventory.slot[slot].itemInstance.item; if (!Works(i) || PortLoot.RarityOf(i) < 1) return false; Cost c = RerollCost(i); if (!c.Ok(p)) return false;
        string id = FindReroll(i, change); if (id == null) return false; c.Pay(p); int n = Times(i) + 1; PortBuild.Set("rc~" + i.id, n); Pending = id; PendingSlot = slot; return true;
    }
    public static void Decide(bool take)
    {
        if (Pending == null) return; ActorPlayer p = StateMgr.instance.player; if (take && SlotOk(p, PendingSlot)) { int n = Times(p.inventory.slot[PendingSlot].itemInstance.item); Put(p, PendingSlot, Pending); PortBuild.Set("rc~" + Pending, n); } Pending = null; PendingSlot = -1;
    }
    // ---- bongkar ----
    static readonly int[] yEs = { 0, 0, 1, 2, 5 };
    public static Cost Yield(Item i) { int r = PortLoot.RarityOf(i); return new Cost(PortLoot.Tier(PortLoot.BaseOf(i)) + r, yEs[r], 0); }
    public static bool Salvage(int slot)
    {
        ActorPlayer p = StateMgr.instance.player; if (slot < Item.EQUIP_SLOT_NONE || !SlotOk(p, slot)) return false; ItemInstance o = p.inventory.slot[slot].itemInstance; if (!Works(o.item)) return false; Cost y = Yield(o.item);
        if (!string.IsNullOrEmpty(o.runeItemId)) { Item r = PortLoot.owner.getItem(o.runeItemId); p.inventory.slot[slot].clear(); if (r != null) p.inventory.addItemInstance(new ItemInstance(r)); } else p.inventory.slot[slot].clear();     // rune yang terpasang dikembalikan
        Shards += y.sh; Essence += y.es; if (!p.inventory.hasItem(o.item.id)) { foreach (PlayerAction a in p.actionLinks) if (a.actionType == PlayerAction.PLAYER_ACTION_ITEM_EQUIP && a.actionId == o.item.id) a.ClearData(); DataTable t = PortBuild.Tab(); if (t != null) t.htData.Remove("rc~" + o.item.id); } return true;
    }
    static bool Linked(ActorPlayer p, string id) { foreach (PlayerAction a in p.actionLinks) if (a.actionType == PlayerAction.PLAYER_ACTION_ITEM_EQUIP && a.actionId == id) return true; return false; }
    // Hanya benda biasa dan istimewa di tas: tanpa rune, tidak ditautkan ke tombol, dan tidak lebih kuat dari yang dipakai.
    public static List<int> Junk()
    {
        ActorPlayer p = StateMgr.instance.player; List<int> l = new List<int>(); for (int s = Item.EQUIP_SLOT_NONE; s < p.inventory.slot.Length; s++) { if (p.inventory.slot[s].isEmpty) continue; ItemInstance o = p.inventory.slot[s].itemInstance; if (!Works(o.item) || PortLoot.RarityOf(o.item) > 1 || !string.IsNullOrEmpty(o.runeItemId) || Linked(p, o.item.id) || p.canUseItem(o.item) && PortHud.Diff(o.item) > 0) continue; l.Add(s); } return l;
    }

    // ---- rune ----
    static readonly string[] rank = { "Etched", "Minor", "Major", "Greater", "Divine" }, kind = { "Strength", "Agility", "Endurance", "Intellect", "Spirit", "Health", "Energy" }; static readonly int[] rGold = { 40, 120, 400, 1200 };
    static Item[,] runes; static GameDataLoader runesOf;
    static void LoadRunes() { if (runes != null && runesOf == PortLoot.owner) return; runesOf = PortLoot.owner; runes = new Item[5, 7]; foreach (Item i in Item.ListAll) for (int r = 0; r < 5; r++) for (int k = 0; k < 7; k++) if (i.isRune() && PortLang.En(i) == rank[r] + " " + kind[k] + " Rune" && runes[r, k] == null) runes[r, k] = i; }
    public static bool RuneAt(Item i, out int r, out int k) { LoadRunes(); r = k = 0; if (i == null || !i.isRune()) return false; string n0 = PortLang.En(i), n = n0.EndsWith(" Rune 2") ? n0.Substring(0, n0.Length - 2) : n0; for (r = 0; r < 5; r++) for (k = 0; k < 7; k++) if (n == rank[r] + " " + kind[k] + " Rune") return true; return false; }
    public static Item RandomRune(int r) { LoadRunes(); return runes[r, UnityEngine.Random.Range(0, 7)]; }
    public static Item NextRune(Item i) { int r, k; return RuneAt(i, out r, out k) && r < 4 ? runes[r + 1, k] : null; }
    public static List<int> Same(Item i)
    { int r, k, a, b; List<int> l = new List<int>(); if (!RuneAt(i, out r, out k)) return l; ActorPlayer p = StateMgr.instance.player; for (int s = Item.EQUIP_SLOT_NONE; s < p.inventory.slot.Length; s++) if (!p.inventory.slot[s].isEmpty && RuneAt(p.inventory.slot[s].itemInstance.item, out a, out b) && a == r && b == k) l.Add(s); return l; }
    public static Cost FuseCost(Item i) { int r, k; RuneAt(i, out r, out k); return new Cost(0, r == 3 ? 6 : 0, G(rGold[Mathf.Min(r, 3)])); }
    public static bool Fuse(Item i)
    { ActorPlayer p = StateMgr.instance.player; Item n = NextRune(i); List<int> l = Same(i); if (n == null || l.Count < 3) return false; Cost c = FuseCost(i); if (!c.Ok(p)) return false; c.Pay(p); for (int q = 0; q < 3; q++) p.inventory.slot[l[q]].clear(); p.inventory.setItemAtSlot(new ItemInstance(n), l[0]); p.inventory.slot[l[0]].quantity = 1; return true; }
}
