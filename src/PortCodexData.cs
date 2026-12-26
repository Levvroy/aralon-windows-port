// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Isi Panduan: role, alur bertarung, urutan belajar, dan glosarium. Tampilannya ada di PortCodex.cs.
// Angka keahlian tidak ditulis di sini; dibaca dari data game saat ditampilkan. Rumus diambil dari ActorBase, ActorPlayer, dan GameEventMgr.
using System.Collections.Generic;

public class Txt
{
    readonly string en, id;
    public Txt(string english, string indonesian) { en = english; id = indonesian; }
    public override string ToString() { return PortLang.P(en, id); }
}

public class CodexPhase
{
    public Txt Title, Text; public string[] Skills;      // awalan "|" = pilihan lain, bukan langkah berikutnya
    public CodexPhase(Txt title, Txt text, params string[] skills) { Title = title; Text = text; Skills = skills; }
}

public class CodexRole
{
    public string ClassId, ClassName; public int Icon;
    public Txt Name, Tagline, How, Gear, Races; public Txt[] Good, Care, Stats;
    public int[] GearIcons; public CodexPhase[] Flow;
    public string[] Plan;                       // "idKeahlian:tingkat", urut
    public string[][] Traits;                   // satu daftar keahlian per baris CodexData.TraitName
}

public static class CodexData
{
    static Txt T(string en, string id) { return new Txt(en, id); }

    public static readonly Txt[] TraitName =
    {
        T("Stun", "Membuat pingsan"), T("Attack from range", "Serang dari jauh"), T("Hit a group", "Kena banyak musuh"), T("Heal", "Memulihkan nyawa"),
        T("Prevent damage", "Menahan kerusakan"), T("Stronger attacks", "Memperkuat serangan"), T("Companion", "Pendamping"), T("Stealth", "Mengendap"), T("Open locks", "Membuka kunci")
    };

    public static readonly CodexRole[] Roles = { Warrior(), Paladin(), Rogue(), Ranger(), Mage() };

    static CodexRole Warrior()
    {
        CodexRole r = new CodexRole(); r.ClassId = "CC0_warrior"; r.ClassName = "Warrior"; r.Icon = 84; r.Name = T("Warrior", "Kesatria (Warrior)");
        r.Tagline = T("Front line. Parry, stun, punish.", "Garis depan. Tangkis, buat pingsan, lalu hukum.");
        r.How = T("Damage comes from weapon hits. Most skills charge your next hit: press the skill, then land a hit within a few seconds. Vicious Strike needs a stunned enemy, so the best chain starts with a parry or a block.",
            "Kerusakan berasal dari pukulan senjata. Sebagian besar keahlian mengisi pukulan berikutnya: tekan keahlian, lalu kenai musuh dalam beberapa detik. Hantaman Ganas butuh musuh yang pingsan, jadi rangkaian terbaik dimulai dari tangkisan atau blok.");
        r.Good = new Txt[] { T("Wears heavy armor and shields", "Memakai zirah berat dan perisai"), T("Power Attack has four tiers, up to level 30", "Serangan Dahsyat punya empat tahap, sampai level 30"), T("Whirling Blades stuns a whole group", "Pusaran Bilah membuat satu kelompok pingsan") };
        r.Care = new Txt[] { T("No healing skill: bring potions", "Tidak punya keahlian penyembuh: bawa ramuan"), T("Fury and Berserk lower your defense", "Fury dan Mengamuk menurunkan pertahananmu"), T("No attack from range", "Tidak punya serangan jarak jauh") };
        r.Stats = new Txt[] { T("Strength: weapon damage", "Kekuatan: kerusakan senjata"), T("Endurance: health for the front line", "Ketahanan: nyawa untuk garis depan"), T("Agility: critical hits and dodging", "Kelincahan: kritis dan menghindar") };
        r.Gear = T("Short and long blades, axes, hammers. All armor, and shields.", "Bilah pendek dan panjang, kapak, palu. Semua zirah dan perisai."); r.GearIcons = new int[] { 93, 84, 61, 103, 63 };
        r.Races = T("Troll: starts with 13 Strength", "Troll: mulai dengan Kekuatan 13");
        r.Flow = new CodexPhase[]
        {
            new CodexPhase(T("Before the hit", "Sebelum memukul"), T("Raise your Strength and attack power. Skip this when you are taking heavy damage: both lower your defense, and they do not add up.", "Naikkan Kekuatan dan daya serang. Lewati bila kamu sedang banyak menerima kerusakan: keduanya menurunkan pertahanan dan tidak menumpuk."), "A161", "|A5_berserk"),
            new CodexPhase(T("Open", "Pembuka"), T("One enemy: Power Attack. Several enemies: Whirling Blades to stun them all.", "Satu musuh: Serangan Dahsyat. Banyak musuh: Pusaran Bilah supaya semuanya pingsan."), "A8_power_attack", "|A116"),
            new CodexPhase(T("Defend and answer", "Tangkis dan balas"), T("Press Defend as the enemy swings. After a parry use Riposte. After a block with a shield use Shield Bash.", "Tekan Tangkis saat musuh mengayun. Setelah menangkis pakai Tangkis Balas. Setelah memblok dengan perisai pakai Hantaman Perisai."), "A126", "|A162"),
            new CodexPhase(T("Punish the stun", "Hukum yang pingsan"), T("A stunned enemy cannot dodge, parry or block. Spend your strongest hits now, then start again.", "Musuh yang pingsan tidak bisa menghindar, menangkis, atau memblok. Keluarkan pukulan terkuat, lalu ulangi."), "A105", "A79")
        };
        r.Plan = new string[] { "A8_power_attack:3", "A26:5", "A126:1", "A105:1", "A79:4", "A116:3", "A80:4", "A113:1", "A164:3", "A81:4", "A161:3", "A165:1" };
        r.Traits = new string[][] { S("A126", "A162", "A116"), S(), S("A116"), S(), S(), S("A161", "A5_berserk"), S(), S(), S("A49") };
        return r;
    }

    static CodexRole Paladin()
    {
        CodexRole r = new CodexRole(); r.ClassId = "CC4_paladin"; r.ClassName = "Paladin"; r.Icon = 258; r.Name = T("Paladin", "Paladin (Kesatria Suci)");
        r.Tagline = T("Holy knight. Stun first, outlast the rest.", "Kesatria suci. Pingsankan dulu, bertahan paling lama.");
        r.How = T("Judgement stuns with your next hit, and Retribution only works on a stunned enemy, so the two belong together. You are the only role with a healing skill, and Sacrifice of Blood turns health into damage at range.",
            "Penghakiman membuat pingsan lewat pukulan berikutnya, dan Pembalasan hanya bekerja pada musuh yang pingsan, jadi keduanya satu paket. Kamu satu-satunya role dengan keahlian penyembuh, dan Pengorbanan Darah menukar nyawa menjadi kerusakan jarak jauh.");
        r.Good = new Txt[] { T("The only role that can heal itself with a skill", "Satu-satunya role yang bisa menyembuhkan diri lewat keahlian"), T("Can stun without parrying first", "Bisa membuat pingsan tanpa menangkis dulu"), T("Heavy armor and shields", "Zirah berat dan perisai") };
        r.Care = new Txt[] { T("Sacrifice of Blood costs health, not energy", "Pengorbanan Darah memakan nyawa, bukan energi"), T("Aura of Protection needs 20 minutes to recover", "Aura Perlindungan butuh 20 menit untuk pulih"), T("No skill that hits a group", "Tidak punya keahlian untuk banyak musuh") };
        r.Stats = new Txt[] { T("Strength: weapon damage", "Kekuatan: kerusakan senjata"), T("Endurance: health, also fuel for Sacrifice", "Ketahanan: nyawa, juga bahan bakar Sacrifice"), T("Spirit: faster recovery", "Kebatinan: pulih lebih cepat") };
        r.Gear = T("Short and long blades, hammers. All armor, and shields.", "Bilah pendek dan panjang, palu. Semua zirah dan perisai."); r.GearIcons = new int[] { 93, 61, 103, 63 };
        r.Races = T("Troll for Strength, Human for Endurance and Spirit", "Troll untuk Kekuatan, Manusia untuk Ketahanan dan Kebatinan");
        r.Flow = new CodexPhase[]
        {
            new CodexPhase(T("Prepare", "Persiapan"), T("Shield of Faith stuns the next enemy that hits you. Aura of Wrath raises Strength and attack speed.", "Perisai Iman membuat pingsan musuh berikutnya yang memukulmu. Aura Murka menaikkan Kekuatan dan kecepatan serang."), "A191", "A181"),
            new CodexPhase(T("Open from range", "Pembuka dari jauh"), T("Use Sacrifice of Blood while the enemy walks up to you and your health is full.", "Pakai Pengorbanan Darah saat musuh berjalan mendekat dan nyawamu penuh."), "A182"),
            new CodexPhase(T("Main loop", "Putaran utama"), T("Judgement, hit, then Retribution while the enemy is stunned. Repeat when Judgement is ready.", "Penghakiman, pukul, lalu Pembalasan selagi musuh pingsan. Ulangi saat Penghakiman siap."), "A183", "A186"),
            new CodexPhase(T("When it goes wrong", "Saat terdesak"), T("Heal early, it works over time. Block and use Shield Bash. Keep Aura of Protection for boss fights.", "Sembuhkan diri lebih awal karena efeknya bertahap. Blok lalu Hantaman Perisai. Simpan Aura Perlindungan untuk bos."), "A189", "|A162", "|A180")
        };
        r.Plan = new string[] { "A183:2", "A186:3", "A189:5", "A180:1", "A184:3", "A187:3", "A190:5", "A185:3", "A188:3", "A191:5", "A181:5" };
        r.Traits = new string[][] { S("A183", "A162", "A191"), S("A182"), S(), S("A189"), S("A180"), S("A181", "A190"), S(), S(), S("A49") };
        return r;
    }

    static CodexRole Rogue()
    {
        CodexRole r = new CodexRole(); r.ClassId = "CC1_rogue"; r.ClassName = "Rogue"; r.Icon = 87; r.Name = T("Rogue", "Rogue (Pencuri)");
        r.Tagline = T("Strike from the shadows, from behind.", "Menyerang dari bayangan, dari belakang.");
        r.How = T("The fight is decided before it starts. Poison your weapon and hide while out of combat, walk behind the enemy, then Backstab. The hit is multiplied and the enemy is stunned, which opens Vicious Strike.",
            "Pertarungan ditentukan sebelum dimulai. Lumuri senjata dengan racun dan bersembunyi selagi di luar pertarungan, berjalan ke belakang musuh, lalu Tikam Punggung. Pukulannya berlipat dan musuh pingsan, sehingga Hantaman Ganas terbuka.");
        r.Good = new Txt[] { T("Strongest opening hit: up to four times a normal hit", "Pukulan pembuka terkuat: sampai empat kali pukulan biasa"), T("Can fight with two weapons", "Bisa bertarung dengan dua senjata"), T("Poison and bleeding keep working on their own", "Racun dan luka terus bekerja sendiri") };
        r.Care = new Txt[] { T("Backstab needs stealth and the enemy's back", "Tikam Punggung butuh mengendap dan posisi di belakang musuh"), T("Stealth and poison only work out of combat", "Mengendap dan racun hanya bisa di luar pertarungan"), T("No shield, medium armor at most", "Tanpa perisai, paling berat zirah sedang") };
        r.Stats = new Txt[] { T("Agility: critical hits and dodging", "Kelincahan: kritis dan menghindar"), T("Strength: makes Backstab hit harder", "Kekuatan: membuat Tikam Punggung lebih keras"), T("Endurance: survive a failed opening", "Ketahanan: selamat bila pembuka gagal") };
        r.Gear = T("Short blades and poisons. Light and medium armor.", "Bilah pendek dan racun. Zirah ringan dan sedang."); r.GearIcons = new int[] { 87, 95, 208, 67, 10 };
        r.Races = T("Elf: starts with 12 Agility", "Elf: mulai dengan Kelincahan 12");
        r.Flow = new CodexPhase[]
        {
            new CodexPhase(T("Out of combat", "Di luar pertarungan"), T("Poison your weapon first (it uses up a poison item), then hide. You walk 30% slower while hidden.", "Lumuri senjata dulu (menghabiskan satu racun), lalu mengendap. Jalanmu 30% lebih lambat."), "A84", "A12_stealth"),
            new CodexPhase(T("Open", "Pembuka"), T("Walk behind the enemy, press Backstab, and hit. The enemy is stunned for 4 seconds.", "Berjalan ke belakang musuh, tekan Tikam Punggung, lalu pukul. Musuh pingsan 4 detik."), "A14_backstab"),
            new CodexPhase(T("Punish the stun", "Hukum yang pingsan"), T("Vicious Strike needs the stun. Add Thigh Cut so the enemy keeps losing health.", "Hantaman Ganas butuh musuh yang pingsan. Tambahkan Sayatan Paha supaya nyawanya terus berkurang."), "A105", "A108"),
            new CodexPhase(T("When it wakes up", "Setelah musuh sadar"), T("Defend, and answer a parry with Counterattack. That stuns again, so Vicious Strike opens once more.", "Tangkis, lalu balas dengan Serangan Balik. Musuh pingsan lagi dan Hantaman Ganas terbuka kembali."), "A82", "A105")
        };
        r.Plan = new string[] { "A108:3", "A12_stealth:1", "A14_backstab:1", "A105:1", "A84:1", "A97:3", "A103:1", "A166:5", "A82:1", "A111:3", "A104:1", "A113:1", "A85:1", "A97:5", "A110:1", "A112:3", "A86:1", "A9_apply_strong:1", "A50:5" };
        r.Traits = new string[][] { S("A14_backstab", "A82"), S(), S(), S(), S(), S("A84", "A97", "A50"), S(), S("A12_stealth"), S("A6_pick_lock") };
        return r;
    }

    static CodexRole Ranger()
    {
        CodexRole r = new CodexRole(); r.ClassId = "CC3_ranger"; r.ClassName = "Ranger"; r.Icon = 110; r.Name = T("Ranger", "Ranger (Pemanah)");
        r.Tagline = T("Keep the distance, and let the wolf hold them.", "Jaga jarak, biarkan serigala menahan musuh.");
        r.How = T("Fight with a bow and spend your skills on keeping enemies away. Arrow of Fire costs no energy, so use it before every shot. When something reaches you, root it, stun it, or let the brambles hurt it.",
            "Bertarung dengan busur dan pakai keahlian untuk menjauhkan musuh. Panah Api tidak memakan energi, jadi pakai sebelum setiap tembakan. Bila ada yang mendekat, akar, sambar, atau biarkan duri melukainya.");
        r.Good = new Txt[] { T("The only role that uses bows", "Satu-satunya role yang memakai busur"), T("Arrow of Fire costs no energy", "Panah Api tidak memakan energi"), T("Spirit Wolf from level 6", "Kebatinan Wolf mulai level 6") };
        r.Care = new Txt[] { T("Arrow of Fire needs Power Attack 1 at full rank first", "Panah Api butuh Serangan Dahsyat 1 tingkat penuh dulu"), T("Lightning Strike only reaches 6 meters", "Sambaran Petir hanya menjangkau 6 meter"), T("The Parry skill only helps with a melee weapon", "Keahlian Tangkis hanya berguna dengan senjata jarak dekat") };
        r.Stats = new Txt[] { T("Strength: also raises bow damage", "Kekuatan: juga menaikkan kerusakan busur"), T("Agility: critical hits and dodging", "Kelincahan: kritis dan menghindar"), T("Intellect: energy for roots and lightning", "Kecerdasan: energi untuk akar dan petir") };
        r.Gear = T("Bows, short and long blades. Light and medium armor.", "Busur, bilah pendek dan panjang. Zirah ringan dan sedang."); r.GearIcons = new int[] { 110, 93, 106, 67, 10 };
        r.Races = T("Troll for damage, Elf for critical hits and energy", "Troll untuk kerusakan, Elf untuk kritis dan energi");
        r.Flow = new CodexPhase[]
        {
            new CodexPhase(T("Prepare", "Persiapan"), T("Summon the wolf. Out of combat you can also place a poison trap between you and the enemy.", "Panggil serigala. Di luar pertarungan kamu juga bisa memasang jebakan racun di antara kamu dan musuh."), "A177", "A17_poison_spike"),
            new CodexPhase(T("Open", "Pembuka"), T("From stealth, Ambush stuns the target for 4 seconds. Without stealth, start with Arrow of Fire.", "Dari posisi mengendap, Penyergapan membuat sasaran pingsan 4 detik. Tanpa mengendap, mulai dengan Panah Api."), "A12_stealth", "A66"),
            new CodexPhase(T("Main loop", "Putaran utama"), T("Arrow of Fire, shoot, repeat. Root the enemy with Tangleroot, step back, and keep shooting.", "Panah Api, tembak, ulangi. Akar musuh dengan Akar Pembelit, mundur, lalu tembak lagi."), "A38", "A59", "A38"),
            new CodexPhase(T("When they reach you", "Saat musuh mendekat"), T("Lightning Strike stuns for 4 seconds: use the time to walk away. Skin of Brambles hurts everyone who hits you.", "Sambaran Petir membuat pingsan 4 detik: pakai waktunya untuk menjauh. Kulit Berduri melukai setiap yang memukulmu."), "A56", "|A47")
        };
        r.Plan = new string[] { "A8_power_attack:3", "A38:3", "A177:1", "A59:1", "A56:3", "A132:3", "A12_stealth:1", "A66:1", "A131:3", "A156:3", "A47:3", "A168:3", "A2_surge_of_str:5", "A26:5" };
        r.Traits = new string[][] { S("A66", "A56"), S("A38", "A56"), S(), S(), S(), S("A38", "A2_surge_of_str"), S("A177"), S("A12_stealth"), S("A49") };
        return r;
    }

    static CodexRole Mage()
    {
        CodexRole r = new CodexRole(); r.ClassId = "CC2_wizard"; r.ClassName = "Mage"; r.Icon = 124; r.Name = T("Mage", "Mage (Penyihir)");
        r.Tagline = T("Fire from afar, ice to stay alive.", "Api dari jauh, es untuk bertahan hidup.");
        r.How = T("Your damage comes from skill ranks, not from your weapon or attributes. A spell of the same rank hits equally hard for everyone, so put points into the newest Fire Blast and treat energy as your real limit. Magic gear adds a little: 1.5% for each rarity step you wear.",
            "Kerusakanmu berasal dari tingkat keahlian, bukan dari senjata atau atribut. Mantra dengan tingkat sama selalu sama kuat, jadi isi Semburan Api terbaru lebih dulu dan anggap energi sebagai batas yang sebenarnya. Benda ajaib menambah sedikit: 1,5% untuk tiap tingkat kelangkaan yang kaupakai.");
        r.Good = new Txt[] { T("Attacks from 20 to 25 meters", "Menyerang dari jarak 20 sampai 25 meter"), T("Firestorm and Shockwave hit whole groups", "Badai Api dan Gelombang Kejut mengenai satu kelompok"), T("Fire Elemental from level 5", "Elemental Api mulai level 5") };
        r.Care = new Txt[] { T("Light armor only", "Hanya zirah ringan"), T("Firestorm lands around you, within 8 meters", "Badai Api jatuh di sekitarmu, dalam 8 meter"), T("Out of energy means almost no damage", "Energi habis berarti hampir tanpa kerusakan") };
        r.Stats = new Txt[] { T("Intellect: more energy, so more spells", "Kecerdasan: energi lebih banyak, mantra lebih banyak"), T("Spirit: energy returns, even in combat", "Kebatinan: energi pulih, juga saat bertarung"), T("Endurance: light armor needs the health", "Ketahanan: zirah ringan butuh nyawa tambahan") };
        r.Gear = T("Staves. Light armor.", "Tongkat. Zirah ringan."); r.GearIcons = new int[] { 124, 121, 67, 27 };
        r.Races = T("Elf: starts with 12 Intellect. Human: 12 Spirit", "Elf: mulai dengan Kecerdasan 12. Manusia: Kebatinan 12");
        r.Flow = new CodexPhase[]
        {
            new CodexPhase(T("Prepare", "Persiapan"), T("Raise Ice Shield and Armor of Air, and summon the elemental. Then wait until your energy is full again.", "Pasang Perisai Es dan Zirah Udara, lalu panggil elemental. Setelah itu tunggu energi penuh lagi."), "A30", "A48", "A10_summon_lesse"),
            new CodexPhase(T("Open", "Pembuka"), T("Start with Ice Bolt from 25 meters, then Fire Blast while the enemy runs to you.", "Mulai dengan Lesatan Es dari 25 meter, lalu Semburan Api selagi musuh berlari ke arahmu."), "A54", "A1_fire_blast"),
            new CodexPhase(T("Main loop", "Putaran utama"), T("Fire Blast has the shortest wait. Use Ice Bolt whenever it is ready. Dazzle weakens a strong enemy.", "Semburan Api paling cepat siap. Pakai Lesatan Es setiap kali siap. Silaukan melemahkan musuh yang kuat."), "A1_fire_blast", "A54", "|A124"),
            new CodexPhase(T("When they reach you", "Saat musuh mendekat"), T("One enemy: Fist of Ice pushes it away. A group: Shockwave stuns them, then Firestorm.", "Satu musuh: Tinju Es mendorongnya. Satu kelompok: Gelombang Kejut membuat pingsan, lalu Badai Api."), "A33", "|A172", "A7_firestorm")
        };
        r.Plan = new string[] { "A1_fire_blast:3", "A54:3", "A10_summon_lesse:1", "A72:4", "A75:1", "A30:3", "A73:4", "A76:1", "A33:3", "A77:1", "A74:4", "A99:3", "A78:1", "A48:5", "A172:3", "A7_firestorm:4" };
        r.Traits = new string[][] { S("A172"), S("A1_fire_blast", "A54"), S("A7_firestorm", "A172"), S(), S("A30", "A48"), S(), S("A10_summon_lesse"), S(), S("A67") };
        return r;
    }

    static string[] S(params string[] a) { return a; }

    // ---- uraian keahlian: satu per keluarga, {n} = angka ke-n dari data game pada tingkat itu ----
    public static readonly Dictionary<string, Txt> Skill = Skills();
    static Dictionary<string, Txt> Skills()
    {
        Dictionary<string, Txt> d = new Dictionary<string, Txt>();
        d["Summon Fire Elemental"] = T("Calls a fire elemental that fights beside you. Each tier calls a stronger one.", "Memanggil elemental api yang bertarung di sisimu. Tiap tahap memanggil yang lebih kuat.");
        d["Open Lock"] = d["Pick Lock"] = d["Bash Lock"] = T("Opens locks up to level {0}.", "Membuka kunci sampai level {0}.");
        d["Wizard Armor"] = T("Lets you wear light armor.", "Bisa memakai zirah ringan.");
        d["Rogue Armor"] = d["Ranger Armor"] = T("Lets you wear light and medium armor.", "Bisa memakai zirah ringan dan sedang.");
        d["Paladin Armor"] = d["Warrior Armor"] = T("Lets you wear all armor and use a shield.", "Bisa memakai semua zirah dan perisai.");
        d["Wizard Weaponry"] = T("Lets you use staves.", "Bisa memakai tongkat.");
        d["Rogue Weaponry"] = T("Lets you use short blades and poisons.", "Bisa memakai bilah pendek dan racun.");
        d["Ranger Weaponry"] = T("Lets you use short blades, long blades and bows.", "Bisa memakai bilah pendek, bilah panjang, dan busur.");
        d["Paladin Weaponry"] = T("Lets you use short blades, long blades and hammers.", "Bisa memakai bilah pendek, bilah panjang, dan palu.");
        d["Warrior Weaponry"] = T("Lets you use short blades, long blades, axes and hammers.", "Bisa memakai bilah pendek, bilah panjang, kapak, dan palu.");
        d["Armor of Air"] = T("+{0} defense.", "+{0} pertahanan.");
        d["Dazzle"] = T("The enemy's attack power drops by {0}% and its defense by {1}.", "Daya serang musuh turun {0}% dan pertahanannya turun {1}.");
        d["Shockwave"] = T("Throws back and stuns nearby enemies for {0} to {1} damage.", "Melempar dan membuat pingsan musuh di dekatmu, {0} sampai {1} kerusakan.");
        d["Firestorm"] = T("Fire rains on every enemy within {0} meters: {1} to {2} damage.", "Hujan api mengenai semua musuh dalam {0} meter: {1} sampai {2} kerusakan.");
        d["Fire Blast"] = T("A ball of fire: {0} to {1} damage.", "Bola api: {0} sampai {1} kerusakan.");
        d["Ice Bolt"] = T("A bolt of ice: {0} to {1} damage.", "Panah es: {0} sampai {1} kerusakan.");
        d["Fist of Ice"] = T("Pushes the enemy {0} to {1} meters away and deals {2} to {3} damage.", "Mendorong musuh {0} sampai {1} meter dan memberi {2} sampai {3} kerusakan.");
        d["Ice Shield"] = T("Absorbs {0} to {1} physical damage, then breaks.", "Menyerap {0} sampai {1} kerusakan fisik, lalu pecah.");
        d["Dual Wield"] = T("Lets you hold a second weapon. It strikes {0}% more often.", "Bisa memegang senjata kedua. Peluang serangannya +{0}%.");
        d["Deadly Accurate"] = T("+{0}% critical chance in melee.", "+{0}% peluang kritis jarak dekat.");
        d["Parry Mastery"] = d["Parry"] = T("+{0}% chance to parry while you defend.", "+{0}% peluang menangkis saat bertahan.");
        d["Pickpocket"] = T("Steal an item or gold. Base chance {0}%.", "Mencopet benda atau emas. Peluang dasar {0}%.");
        d["Counterattack"] = d["Riposte"] = T("Your next hit stuns for {0} seconds.", "Pukulan berikutnya membuat pingsan {0} detik.");
        d["Backstab"] = T("Your next hit deals {0} times the damage and stuns for {1} seconds.", "Pukulan berikutnya {0} kali lebih kuat dan membuat pingsan {1} detik.");
        d["Stealth"] = T("Enemies notice you much later. You move {0}% slower.", "Musuh jauh lebih lambat menyadarimu. Jalanmu {0}% lebih lambat.");
        d["Thigh Cut"] = T("Your next hit causes bleeding: {0} to {1} damage every {2} seconds.", "Pukulan berikutnya membuat luka: {0} sampai {1} kerusakan tiap {2} detik.");
        d["Poison"] = T("Coats your weapon: {0} to {1} damage per round.", "Melumuri senjata: {0} sampai {1} kerusakan per putaran.");
        d["Toxin"] = T("Coats your weapon: the enemy's attack power drops by {0}.", "Melumuri senjata: daya serang musuh turun {0}.");
        d["Vicious Strike"] = d["Power Attack"] = T("Your next hit deals {0} to {1} extra damage.", "Pukulan berikutnya mendapat {0} sampai {1} kerusakan tambahan.");
        d["Battle Cry"] = T("+{0} Strength and Agility.", "+{0} Kekuatan dan Kelincahan.");
        d["Poison Spike Trap"] = T("Places a trap with poisoned spikes.", "Memasang jebakan duri beracun.");
        d["Ambush"] = T("Your next shot stuns for {0} seconds.", "Tembakan berikutnya membuat pingsan {0} detik.");
        d["Summon Spirit Wolf"] = T("Calls a spirit wolf that fights beside you.", "Memanggil serigala roh yang bertarung di sisimu.");
        d["Arrow of Fire"] = T("Your next shot deals {0} to {1} extra fire damage.", "Tembakan berikutnya mendapat {0} sampai {1} kerusakan api tambahan.");
        d["Tangleroot"] = T("Roots hold the enemy in place.", "Akar menahan musuh di tempatnya.");
        d["Lightning Strike"] = T("{0} to {1} damage and a stun of {2} seconds.", "{0} sampai {1} kerusakan dan pingsan {2} detik.");
        d["Skin of Brambles"] = T("Every enemy that hits you takes {0} to {1} damage.", "Setiap musuh yang memukulmu menerima {0} sampai {1} kerusakan.");
        d["Divine Restoration"] = T("Restores {0} to {1} health every {2} seconds.", "Memulihkan {0} sampai {1} nyawa tiap {2} detik.");
        d["Shield Bash"] = T("Stuns the enemy for {0} seconds.", "Membuat musuh pingsan {0} detik.");
        d["Aura of Wrath"] = T("+{0} Strength and +{1}% attack speed.", "+{0} Kekuatan dan +{1}% kecepatan serang.");
        d["Divine Favor"] = T("+{0}% attack power and +{1} defense, always on.", "+{0}% daya serang dan +{1} pertahanan, selalu aktif.");
        d["Aura of Protection"] = T("Immune to physical damage for {0} seconds.", "Kebal kerusakan fisik selama {0} detik.");
        d["Shield of Faith"] = T("The next enemy that hits you takes {0} to {1} damage and is stunned for {2} seconds.", "Musuh berikutnya yang memukulmu menerima {0} sampai {1} kerusakan dan pingsan {2} detik.");
        d["Sacrifice of Blood"] = T("Spend health to deal {0} to {1} damage.", "Mengorbankan nyawa untuk {0} sampai {1} kerusakan.");
        d["Judgement"] = T("Your next hit deals {0} to {1} extra damage and stuns for {2} seconds.", "Pukulan berikutnya mendapat {0} sampai {1} kerusakan tambahan dan membuat pingsan {2} detik.");
        d["Retribution"] = T("Your next hit deals {0} to {1} extra damage and throws the enemy back.", "Pukulan berikutnya mendapat {0} sampai {1} kerusakan tambahan dan melempar musuh.");
        d["Fury"] = d["Berserk"] = T("+{0} Strength, +{1}% attack power, -{2} defense.", "+{0} Kekuatan, +{1}% daya serang, -{2} pertahanan.");
        d["Whirling Blades"] = T("Your next hit throws back every enemy near you: {1} to {2} damage and a stun of {0} seconds.", "Pukulan berikutnya melempar semua musuh di dekatmu: {1} sampai {2} kerusakan dan pingsan {0} detik.");
        return d;
    }

    // ---- tarung ----
    public static readonly Txt[][] Combat =
    {
        R(T("Damage", "Kerusakan"), T("Your attack rating is level x 5, plus 5% for each point of Strength above 10. It is divided by the enemy's defense, and the result multiplies your weapon damage: never below 0.5, never above 1.5.", "Nilai serangmu adalah level x 5, ditambah 5% untuk tiap poin Kekuatan di atas 10. Nilai itu dibagi pertahanan musuh dan hasilnya mengalikan kerusakan senjata: paling kecil 0,5, paling besar 1,5.")),
        R(T("Hit or miss", "Kena atau meleset"), T("90% to hit, minus the target's Agility, minus 5% for each level the target is above the attacker. Never below 15%. A stunned target is always hit.", "Peluang kena 90%, dikurangi Kelincahan sasaran dan 5% untuk tiap level sasaran di atas penyerang. Paling kecil 15%. Sasaran yang pingsan selalu kena.")),
        R(T("Critical hit", "Pukulan kritis"), T("A critical hit deals double damage. You start with 3%, and each point of Agility adds 0.5%.", "Pukulan kritis bernilai dua kali lipat. Kamu mulai dengan 3% dan tiap poin Kelincahan menambah 0,5%.")),
        R(T("Defend", "Bertahan"), T("Parrying and blocking only work while you defend, facing the enemy, and only during the move itself. Press it as the enemy swings. Blocking needs a shield. A parry ends the move.", "Tangkisan dan blok hanya terjadi saat kamu bertahan, menghadap musuh, dan selama gerakannya berlangsung. Tekan saat musuh mengayun. Blok butuh perisai. Setelah menangkis, gerakannya selesai.")),
        R(T("Recovery", "Pemulihan"), T("Every 2 seconds you recover 2%, plus 0.25% for each point of Spirit. Energy also returns in combat. Health only returns outside it.", "Tiap 2 detik kamu pulih 2%, ditambah 0,25% untuk tiap poin Kebatinan. Energi juga pulih saat bertarung. Nyawa hanya pulih di luar pertarungan.")),
        R(T("Skill points", "Poin keahlian"), T("Each level gives one skill point and one attribute point. A skill opens when the one before it is at full rank and you have the level it needs.", "Tiap level memberi satu poin keahlian dan satu poin atribut. Keahlian terbuka bila keahlian sebelumnya sudah penuh dan levelmu cukup."))
    };

    // ---- fitur tambahan ----
    public static readonly Txt[][] World =
    {
        R(T("Magic items", "Benda ajaib"), T("Four rarities. Higher ones carry more properties, and a legendary item adds a power.", "Empat tingkat. Yang lebih tinggi membawa lebih banyak sifat, dan benda legenda menambah satu kekuatan.")),
        R(T("Elite enemies", "Musuh elite"), T("Tougher, hit harder, 50% more experience, and more likely to drop magic items.", "Lebih kuat, pengalaman 50% lebih banyak, dan lebih sering menjatuhkan benda ajaib.")),
        R(T("Mastery", "Penguasaan"), T("One point every 5 levels from level 10, in four branches. It continues after level 50.", "Satu poin tiap 5 level mulai level 10, dalam empat cabang. Tetap berlanjut setelah level 50.")),
        R(T("Workshop", "Bengkel"), T("Break spare gear into shards and essence. Use them to raise the rarity of gear or change one property.", "Bongkar benda sisa menjadi serpihan dan esensi. Pakai untuk menaikkan tingkat benda atau mengganti satu sifat.")),
        R(T("Hunting contracts", "Kontrak berburu"), T("Three small hunts at a time, paid in gold, experience and materials.", "Tiga perburuan kecil sekaligus, dibayar emas, pengalaman, dan bahan.")),
        R(T("Threat level", "Tingkat ancaman"), T("From 0 to 5. Enemies rise to your level and get stronger. 0 leaves enemies as they were.", "Dari 0 sampai 5. Musuh naik ke levelmu dan bertambah kuat. 0 membiarkan musuh seperti aslinya."))
    };
    static Txt[] R(Txt a, Txt b) { return new Txt[] { a, b }; }

    // urut: Strength, Agility, Endurance, Intellect, Spirit (ActorPlayer.initForNewGame)
    public static string AttName(int i) { return PortLang.T(AttEn[i]); }
    public static readonly string[] RaceName = { "Human", "Elf", "Troll" }, AttEn = { "Strength", "Agility", "Endurance", "Intellect", "Spirit" };
    public static readonly int[][] RaceAtt = { new int[] { 10, 10, 12, 10, 12 }, new int[] { 10, 12, 10, 12, 10 }, new int[] { 13, 10, 11, 10, 10 } };

    public static readonly Txt[][] Glossary =
    {
        R(T("Agility", "Kelincahan"), T("Critical chance, and enemies miss you more often.", "Peluang kritis, dan musuh lebih sering meleset.")),
        R(T("Area", "Area"), T("A skill that hits everyone in range at once.", "Keahlian yang mengenai semua musuh dalam jangkauan.")),
        R(T("Attack power", "Daya serang"), T("A percentage on top of your attack rating.", "Persentase tambahan pada nilai serangmu.")),
        R(T("Bestiary", "Bestiari"), T("Kills per kind of enemy. 10, 30 and 80 kills give a damage bonus.", "Jumlah bunuhan per jenis musuh. 10, 30, dan 80 memberi bonus kerusakan.")),
        R(T("Block", "Blok"), T("Stop a hit completely with a shield while defending.", "Menahan satu pukulan sepenuhnya dengan perisai saat bertahan.")),
        R(T("Boss", "Bos"), T("Has three times the health of a normal enemy.", "Nyawanya tiga kali musuh biasa.")),
        R(T("Cooldown", "Jeda"), T("Time before the same skill can be used again.", "Waktu sampai keahlian yang sama bisa dipakai lagi.")),
        R(T("Critical", "Kritis"), T("A hit that deals double damage.", "Pukulan bernilai dua kali lipat.")),
        R(T("Defense", "Pertahanan"), T("Mostly from armor. Lowers damage from weapon hits.", "Sebagian besar dari zirah. Mengurangi kerusakan pukulan senjata.")),
        R(T("Dual wield", "Dua senjata"), T("A weapon in each hand. Warrior and Rogue only.", "Satu senjata di tiap tangan. Hanya Kesatria dan Rogue.")),
        R(T("Elite", "Elite"), T("A stronger version of a normal enemy with a glowing ring.", "Versi kuat dari musuh biasa, ditandai cincin bercahaya.")),
        R(T("Endurance", "Ketahanan"), T("Health is 2 x level x Endurance, plus bonuses.", "Nyawa adalah 2 x level x Ketahanan, ditambah bonus.")),
        R(T("Energy", "Energi"), T("Spent on skills. 2 x level x Intellect, plus bonuses.", "Dipakai untuk keahlian. 2 x level x Kecerdasan, ditambah bonus.")),
        R(T("Essence", "Esensi"), T("Workshop material from better magic items.", "Bahan bengkel dari benda ajaib yang lebih bagus.")),
        R(T("Intellect", "Kecerdasan"), T("More energy. It does not make spells stronger.", "Menambah energi. Tidak membuat mantra lebih kuat.")),
        R(T("Next hit", "Pukulan berikutnya"), T("The skill waits for your next attack. If you do not hit in time, it is lost.", "Keahlian menunggu seranganmu. Bila terlambat, efeknya hilang.")),
        R(T("Out of combat", "Di luar pertarungan"), T("A short while after the last fight. Needed for stealth, poison and traps.", "Beberapa saat setelah pertarungan. Syarat mengendap, racun, dan jebakan.")),
        R(T("Parry", "Tangkis"), T("Stop a hit with your weapon while defending. Base chance 40%.", "Menahan pukulan dengan senjata saat bertahan. Peluang dasar 40%.")),
        R(T("Path", "Jalur"), T("One of three directions per role, chosen at level 10.", "Satu dari tiga arah per role, dipilih di level 10.")),
        R(T("Rank", "Tingkat"), T("How many points a skill has. Numbers grow with each rank.", "Jumlah poin pada satu keahlian. Angkanya naik tiap tingkat.")),
        R(T("Resistance", "Ketahanan"), T("Chance to ignore a fire, nature or ice skill.", "Peluang mengabaikan keahlian api, racun, atau es.")),
        R(T("Rune", "Rune"), T("Placed in gear for a bonus. Three of a kind can be fused.", "Dipasang di perlengkapan. Tiga yang sama bisa digabung.")),
        R(T("Shards", "Serpihan"), T("Workshop material from broken down gear.", "Bahan bengkel dari benda yang dibongkar.")),
        R(T("Spirit", "Kebatinan"), T("Health and energy return faster.", "Nyawa dan energi pulih lebih cepat.")),
        R(T("Stealth", "Mengendap"), T("Hidden and 30% slower. Opens Backstab and Ambush.", "Tersembunyi dan 30% lebih lambat. Membuka Tikam Punggung dan Penyergapan.")),
        R(T("Strength", "Kekuatan"), T("Damage with melee weapons and bows.", "Kerusakan senjata jarak dekat dan busur.")),
        R(T("Stun", "Pingsan"), T("Cannot act, dodge, parry or block. Opens Vicious Strike and Retribution.", "Tidak bisa bergerak, menghindar, atau menangkis. Membuka Hantaman Ganas dan Pembalasan.")),
        R(T("Tier", "Tahap"), T("The number after a skill name, such as Fire Blast 3.", "Angka di belakang nama keahlian, misalnya Semburan Api 3."))
    };
}
