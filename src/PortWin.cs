// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Lapisan kontrol dan setting Windows. Semua aksi memanggil handler asli game; tidak ada stat atau logika yang diubah.
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using UnityEngine;

// Resolusi virtual: game menghitung layout GUI di 1280x720 / 1280x800, sementara gambar 3D memakai piksel asli jendela.
public static class PortView
{
    // Layout ringkas (tablet) dipakai di semua rasio layar; tinggi virtual menentukan ukuran GUI. Layout ponsel (Classic) tetap 1280x720 / 1280x800.
    // Nilai dikunci saat GuiMgr.Awake supaya tidak berubah di tengah scene.
    public static float Gui = 1f; public static bool Classic;
    public static int VH() { return Classic ? (Screen.width < Screen.height * 1.69f ? 800 : 720) : Mathf.RoundToInt(800f / Gui); }
    public static int VW()
    {
        if (Classic) return 1280; int w = Mathf.Max(1024, Mathf.RoundToInt((float)VH() * Screen.width / Screen.height));
        return w == 1280 ? 1281 : w;      // 1280x720 persis akan memaksa layout ponsel
    }
    static float SX { get { return (float)Screen.width / VW(); } }
    static float SY { get { return (float)Screen.height / VH(); } }
    public static float Scale { get { return Mathf.Min(SX, SY); } }
    static Vector3 Real(Vector3 v) { return new Vector3(v.x * SX, v.y * SY, v.z); }
    static Vector3 Virt(Vector3 v) { return new Vector3(v.x / SX, v.y / SY, v.z); }
    static Rect Virt(Rect r) { return new Rect(r.x / SX, r.y / SY, r.width / SX, r.height / SY); }
    public static Vector3 Mouse() { return Virt(Input.mousePosition); }
    public static Ray ScreenPointToRay(Camera c, Vector3 v) { return c.ScreenPointToRay(Real(v)); }
    public static Vector3 WorldToScreenPoint(Camera c, Vector3 v) { return Virt(c.WorldToScreenPoint(v)); }
    public static Vector3 ScreenToWorldPoint(Camera c, Vector3 v) { return c.ScreenToWorldPoint(Real(v)); }
    public static Rect GetScreenRect(GUIElement e) { return Virt(e.GetScreenRect()); }
    public static Rect GetScreenRectCam(GUIElement e, Camera c) { return Virt(e.GetScreenRect(c)); }

    class Scaled { public Font orig; public float k; }
    static readonly Dictionary<Font, Scaled> made = new Dictionary<Font, Scaled>();
    static Font Fit(Font f, float k)
    {
        foreach (KeyValuePair<Font, Scaled> p in made) if (p.Value.orig == f && p.Value.k == k && p.Key != null) return p.Key;
        Font n = (Font)UnityEngine.Object.Instantiate(f); CharacterInfo[] c = f.characterInfo;
        for (int i = 0; i < c.Length; i++) { Rect v = c[i].vert; c[i].vert = new Rect(v.x * k, v.y * k, v.width * k, v.height * k); c[i].width *= k; }
        n.characterInfo = c; Scaled s = new Scaled(); s.orig = f; s.k = k; made[n] = s; return n;
    }
    // Pengganti Resources.Load untuk prefab GUIText: glyph bitmap dibesarkan sesuai skala jendela.
    public static UnityEngine.Object LoadText(string path)
    {
        // Layout ringkas memakai font "large"; bila dibesarkan, pakai aset "high" (bentuk sama, 1,6x / 1,714x lebih besar) supaya tetap tajam.
        float k = Scale, fix = 1f;
        if (path.StartsWith("GuiText/large/") && k > 1.1f) { fix = path.EndsWith("Small") ? 17.276f / 29.616f : 1f / 1.6f; path = path.Replace("/large/", "/high/"); }
        UnityEngine.Object o = Resources.Load(path); Fit(o as GameObject, k * fix); return o;
    }
    // Font asli dengan ukuran tetap, tidak ikut skala HUD (dipakai panel setting).
    public static Font Sized(string path, float k) { GameObject g = Resources.Load(path) as GameObject; if (g == null || g.guiText == null || g.guiText.font == null) return null; Font f = g.guiText.font; Scaled s; if (made.TryGetValue(f, out s)) f = s.orig; return Fit(f, k); }
    // Judul area dibuat dari prefab scene, bukan lewat GuiMgr.
    public static void FitTitle(object self) { Fit(((Component)self).gameObject, Scale * (Classic ? 1f : 0.8f)); }
    static void Fit(GameObject g, float k)
    {
        GUIText t = g != null ? g.guiText : null; if (t == null || t.font == null) return;
        Font f = t.font; float was = 1f; Scaled s; if (made.TryGetValue(f, out s)) { f = s.orig; was = s.k; }
        if (k == was) return;
        t.font = k == 1f ? f : Fit(f, k); t.lineSpacing = t.lineSpacing / was * k;
    }
}

public static class PortWin
{
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    public static readonly string[] Act = { "Forward","Backward","Left","Right","CamUp","CamDown","CamLeft","CamRight","ClimbUp","ClimbDown",
        "Interact","NextTarget","Slot1","Slot2","Slot3","Slot4","Slot5","NextSlotPage","Inventory","Stats","Skills","Quests","Map","Craft","GameMenu","Settings","ShowCursor","QuickSave","QuickLoad","Defend","Unstick","Book","Minimap","NextQuest" };
    static readonly KeyCode[] Def = { KeyCode.W,KeyCode.S,KeyCode.A,KeyCode.D,KeyCode.UpArrow,KeyCode.DownArrow,KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.R,KeyCode.F,
        KeyCode.E,KeyCode.Tab,KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Alpha4,KeyCode.Alpha5,KeyCode.Alpha6,KeyCode.I,KeyCode.C,KeyCode.K,KeyCode.J,KeyCode.M,KeyCode.L,KeyCode.Escape,KeyCode.F10,KeyCode.LeftAlt,KeyCode.F5,KeyCode.F9,KeyCode.Q,KeyCode.F8,KeyCode.B,KeyCode.N,KeyCode.T };
    public static KeyCode[] Key = (KeyCode[])Def.Clone();
    public static float Sens = 1f, Volume = 1f, Zoom = 0f, Bright = 1f, Gui = 1f; public static bool VSync = true, MouseLook = true, BigHud = false, TouchPad = false; public static int AA = 2, W = 1280, H = 720; public static int Mode = 2;      // 0 jendela, 1 fullscreen eksklusif, 2 borderless
    // Nama tombol yang enak dibaca: Alpha1 -> 1, LeftAlt -> Left Alt, UpArrow -> Up.
    public static string KeyName(KeyCode k)
    {
        string t = k.ToString(); if (t.StartsWith("Alpha")) return t.Substring(5); if (t.EndsWith("Arrow")) return t.Substring(0, t.Length - 5); if (t == "Escape") return "Esc"; if (t == "Return") return "Enter";
        string o = ""; for (int i = 0; i < t.Length; i++) { if (i > 0 && (char.IsUpper(t[i]) && char.IsLower(t[i - 1]) || char.IsDigit(t[i]) && char.IsLower(t[i - 1]))) o += " "; o += t[i]; } return o;
    }
    static bool booted; static CameraSmooth cam; static float camBase; static bool looking, wheelPad; static int skip;
    public static bool Locked, Playing, Hud; public static readonly bool Fx = File.Exists(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Application.dataPath)), "d3d9.dll"));
    static string Ini { get { return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Application.dataPath)), "Aralon.ini"); } }
    static FieldInfo F(Type t, string n) { FieldInfo f = t.GetField(n, BF); if (f == null) throw new MissingFieldException(t.Name, n); return f; }
    static readonly FieldInfo fMove = F(typeof(GameInputTouch), "moveKeys"), fClimb = F(typeof(GameInputTouch), "climbKeys"), fActive = F(typeof(GameInputTouch), "moveKeysActive"),
        fPlayer = F(typeof(GameInputTouch), "player"), fGui = F(typeof(GameInputTouch), "guiGame"), fCam = F(typeof(GameInputTouch), "cameraSmooth"),
        fTurn = F(typeof(ActorPlayer), "currentTurnSpeed"), fCamDist = F(typeof(CameraSmooth), "currentDistanceTarget"), fDamp = F(typeof(CameraSmooth), "currentMoveDamping"), fRotDamp = F(typeof(CameraSmooth), "rotationDamping"), fShake = F(typeof(CameraSmooth), "shakeTime"), fInv = F(typeof(GameInputTouch), "invertY"), fSprite = F(typeof(GuiElement2D), "m_Sprite"), fModel = F(typeof(GuiOverlayInventoryNew), "modelInventory"), fModal = F(typeof(GuiMgr), "modalGroup"), fTurnSpeed = F(typeof(GameInputTouch), "turnSpeed"), fTabGroup = F(typeof(GuiOverlayTabView), "group");
    static readonly MethodInfo mCam = typeof(GameInputTouch).GetMethod("ProcessCameraMove", BF), mTouch = typeof(GameInputTouch).GetMethod("ProcessTouch", BF),
        mTarget = typeof(ActorPlayer).GetMethod("onTarget", BF, null, new Type[] { typeof(TargetInfo) }, null);

    // Dipanggil dari GuiMgr.Update di setiap scene yang punya GUI.
    public static void Boot()
    {
        if (booted) return; booted = true;
        Early();
        GameObject o = new GameObject("PortWin"); UnityEngine.Object.DontDestroyOnLoad(o); o.AddComponent(typeof(PortMenu));
        Debug.Log("PortWin siap, ini=" + Ini); Debug.Log(PortInfo.Credit + " - " + PortInfo.Url);
    }
    static bool padMove; static readonly FieldInfo fRest = F(typeof(GameInputTouch), "restPosSize"), fRange = F(typeof(GameInputTouch), "maxButtonRange");
    static readonly MethodInfo mMove = typeof(GameInputTouch).GetMethod("ProcessPlayerMove", BF), mStop = typeof(GameInputTouch).GetMethod("ProcessPlayerStop", BF);
    // LB/RB di menu tab. Tab Shop (pembelian online) dilewati.
    public static void TabStep(int d)
    {
        StateMgr s = StateMgr.instance; if (s == null || !s.isPaused || s.getGuiOverlayGame() == null || GuiMgr.instance.isModalActive) return;
        GuiOverlayTabView tv = s.getGuiOverlayGame().guiTabView; GuiElementGroup tg = (GuiElementGroup)fTabGroup.GetValue(tv); if (tg == null || tg.isHidden) return;
        List<GuiElement2D> l = new List<GuiElement2D>(); int at = -1; string cur = tv.getCurrentTabGroup();
        string[] ok = { GuiOverlayInventoryNew.GROUP_ID, GuiOverlayStats.GROUP_ID, GuiOverlayAbilityGroups.GROUP_ID, GuiOverlayAbilities.GROUP_ID, GuiOverlayTopicsNew.GROUP_ID, GuiOverlayMap.GROUP_ID, GuiOverlayCrafting.GROUP_ID, GuiOverlayAchievements.GROUP_ID, GuiOverlaySystem.GROUP_ID };
        foreach (GuiElement2D e in tv.elemProfileTabs) { string u = e != null && !e.hidden ? e.m_UserData2 as string : null; if (u != null && Array.IndexOf(ok, u) >= 0) { if (u == cur) at = l.Count; l.Add(e); } }
        if (l.Count > 0) tv.onTouch(l[at < 0 ? 0 : (at + d + l.Count) % l.Count]);
    }
    static bool loaded; static GameObject scaled;
    // Game menulis save langsung menimpa file lama. Simpan 5 salinan bergilir setiap game dibuka, bila isinya berubah.
    static void Backup()
    {
        try
        {
            string src = Path.Combine(Application.dataPath, "Documents"), root = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Application.dataPath)), "SaveBackup");
            if (!Directory.Exists(src)) return; string[] f = Directory.GetFiles(src, "*.bin"); if (f.Length == 0) return;
            DateTime t = DateTime.MinValue; foreach (string x in f) { DateTime w = File.GetLastWriteTime(x); if (w > t) t = w; }
            string dst = Path.Combine(root, t.ToString("yyyy-MM-dd_HH-mm-ss")); if (Directory.Exists(dst)) return;
            Directory.CreateDirectory(dst); foreach (string x in f) File.Copy(x, Path.Combine(dst, Path.GetFileName(x)), true);
            string[] d = Directory.GetDirectories(root, "????-??-??_??-??-??"); Array.Sort(d); for (int i = 0; i < d.Length - 5; i++) Directory.Delete(d[i], true);
        }
        catch (Exception e) { Debug.LogWarning("Backup save gagal: " + e.Message); }
    }
    // Dipanggil di awal GuiMgr.Awake, sebelum layout dihitung.
    static bool iniRead; public static void Early1() { if (!iniRead) { iniRead = true; Load(); } }
    public static void Early() { if (!loaded) { loaded = true; Early1(); PortSave.Recover(); Backup(); } ApplyHud(); }
    public static void ApplyHud() { F(typeof(GuiMgr), "useLargeScreenGui").SetValue(null, !BigHud); PortView.Classic = BigHud; PortView.Gui = Gui; }
    public static bool Blocked() { return PortMenu.Open || PortMenu.Asking || Time.frameCount <= PortMenu.AskEnd; }
    // Pengganti InputHandler.showKeyboard: aslinya membuka keyboard layar Android, di Windows tidak terjadi apa-apa.
    public static void AskText(GuiHandler h, string text) { PortMenu.Ask(h, text); }
    // Pengganti Input.GetKeyDown(Escape) di ActorPlayer: menghormati keybind dan panel setting.
    // Bug asli: Esc saat dialog konfirmasi menyembunyikan dialog tanpa closeModalDialog, sehingga input macet. Di sini Esc = tombol Cancel.
    public static bool MenuKeyDown(KeyCode k)
    {
        if (PortMenu.Open || PortMenu.Asking) return false; GuiMgr m = GuiMgr.instance;
        if (m != null && m.isModalActive)
        {
            if (Input.GetKeyDown(Key[24]) || PortPad.Hit(PortPad.B)) PressModal(m, false); else if (Input.GetKeyDown(KeyCode.Return)) PressModal(m, true);
            return false;
        }
        bool key = Input.GetKeyDown(Key[24]) || PortPad.Menu(); if (!key) return false;
        if (Tutorial) { CloseTutorial(StateMgr.instance.getGuiOverlayGame()); return false; }
        // Saat dialog/cutscene, menu yang terbuka akan ditimpa dialog. Jadi Esc/B menekan Bye atau Cancel, selain itu diabaikan.
        StateMgr s = StateMgr.instance; if (s != null && s.cutSceneActive) { if (m != null) PressBack(m); return false; }
        return true;
    }
    static void PressBack(GuiMgr m)
    {
        foreach (GuiElementGroup g in new List<GuiElementGroup>(((Dictionary<string, GuiElementGroup>)PortPad.fGroups.GetValue(m)).Values))
        {
            if (g == null || g.isHidden) continue;
            foreach (GuiElement2D e in new List<GuiElement2D>(g.list))
            {
                if (e == null || !e.isButton || e.hidden || e.handler == null) continue;
                FieldInfo f = e.handler is CutSceneDialogHandler ? F(typeof(CutSceneDialogHandler), "elemDialogBtnBye") : e.handler is CutSceneDialogQuestHandler ? F(typeof(CutSceneDialogQuestHandler), "elemCancel") : null;
                if (f != null && f.GetValue(e.handler) == (object)e) { Press(e); return; }
            }
        }
    }
    static void PressModal(GuiMgr m, bool ok)
    {
        GuiElementGroup g = (GuiElementGroup)fModal.GetValue(m); if (g == null) return;
        foreach (GuiElement2D e in new List<GuiElement2D>(g.list))
            if (e != null && e.isButton && !e.hidden && (e.handler is GuiDialogConfirm || e.handler is GuiDialogConfirmCut)
                && e.m_UserDataInt == (ok ? GuiDialogConfirm.RESULT_OK : GuiDialogConfirm.RESULT_CANCEL)) { Press(e); return; }
    }

    static bool Held(int a) { return Input.GetKey(Key[a]) || ((a == 8 || a == 9) && PortPad.ClimbHeld(a)); }
    static bool Down(int a) { return Input.GetKeyDown(Key[a]) || PortPad.Act(a); }

    // Pengganti isi GameInputTouch.doKeyInput.
    public static void Keys(object self)
    {
        GameInputTouch g = (GameInputTouch)self; StateMgr s = StateMgr.instance; if (s == null) return;
        ActorPlayer p = (ActorPlayer)fPlayer.GetValue(g); GuiOverlayGame ui = (GuiOverlayGame)fGui.GetValue(g);
        bool play = !s.isPaused && !s.cutSceneActive;
        bool[] mv = (bool[])fMove.GetValue(g), cl = (bool[])fClimb.GetValue(g);
        for (int i = 0; i < 8; i++) mv[i] = play && Held(i);
        for (int i = 0; i < 2; i++) cl[i] = play && Held(8 + i);

        PortPad.Climb = ui != null && ui.elemAscend != null && !ui.elemAscend.hidden;
        Vector2 ls = play && !PortMenu.Open && Playing ? PortPad.LS : Vector2.zero;
        if (ls != Vector2.zero && !mv[0] && !mv[1] && !mv[2] && !mv[3])
        { float lo = (float)fRest.GetValue(g) + 1f, hi = Mathf.Max(lo, (float)fRange.GetValue(g)); padMove = true; mMove.Invoke(g, new object[] { ui.navCenter + ls.normalized * Mathf.Lerp(lo, hi, ls.magnitude) }); }
        else if (padMove) { padMove = false; mStop.Invoke(g, null); }
        if (s.cutSceneActive)
        {
            if (Down(10) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                Vector2 c = new Vector2(PortView.VW() * 0.5f, PortView.VH() * 0.72f);
                mTouch.Invoke(g, new object[] { c, TouchPhase.Began, 1, 0, Vector2.zero }); mTouch.Invoke(g, new object[] { c, TouchPhase.Ended, 1, 0, Vector2.zero });
            }
            return;
        }
        Tabs(s, ui);
        if (!play) { looking = false; return; }
        Look(g, p, mv);
        if (GuiMgr.instance != null && GuiMgr.instance.isModalActive) return;
        if (Tutorial) { if (Input.GetKeyDown(Key[10]) || Input.GetKeyDown(KeyCode.Return) || PortPad.Hit(PortPad.A)) CloseTutorial(ui); return; }
        if (Down(27) && !p.isDead) { s.SaveGame(FileMgr.AUTOSAVE_INDEX); ui.guiMessageGame.ShowMessage("Quick saved"); }
        if (Down(28)) { ZoneInfo z = s.getZoneInfo(); if (z != null && z.zoneMusicMgr != null) z.zoneMusicMgr.onSceneDone(); ((GameDataMgr)UnityEngine.Object.FindObjectOfType(typeof(GameDataMgr))).LoadGameFull(FileMgr.AUTOSAVE_INDEX); return; }
        if (Down(30)) PortScene.Unstick(); if (Input.GetKeyDown(Key[32])) PortMap.Cycle(); if (Input.GetKeyDown(Key[33]) && PortMap.Guide) PortNav.Step(1);
        if (Down(10)) Press(ui.elemDefaultAction);
        if (Down(29)) Press(ui.elemDefend);
        for (int i = 0; i < 5; i++) if (Down(12 + i) && ui.elemActionLink != null && i < ui.elemActionLink.Length) Press(ui.elemActionLink[i]);
        if (GuiMgr.useLargeScreen())      // tata letak 1280x800: 10 slot sekaligus, tombol 6-9 dan 0
        { for (int i = 5; i < 10; i++) if ((Input.GetKeyDown(i == 9 ? KeyCode.Alpha0 : (KeyCode)((int)KeyCode.Alpha1 + i)) || PortPad.Slot(i)) && ui.elemActionLink != null && i < ui.elemActionLink.Length) Press(ui.elemActionLink[i]); }
        else if (Down(17)) Press(ui.elemToggleActionLinkPage);
        if (Down(11)) NextTarget(p);
        // Klik kiri saat kursor terkunci: game sudah menarget objek di tengah layar, di sini tinggal menyerang bila musuh.
        if (Locked && Input.GetMouseButtonDown(0) && p.targetInfo != null && p.isTargetEnemy && !(p.isAutoAttack && PlayerOptions.autoSwing)) Press(ui.elemDefaultAction);
    }
    // Sama dengan yang dilakukan GuiMgr saat tombol layar dilepas.
    public static bool Tutorial; static readonly FieldInfo fTutClose = F(typeof(GuiTutorial), "elemButtonClose");
    static void CloseTutorial(GuiOverlayGame ui) { ui.guiTutorial.onTouch((GuiElement2D)fTutClose.GetValue(ui.guiTutorial)); }
    // Pengganti GameDataLoader.getTip: tip yang menyebut sentuhan ditulis ulang di memori sesuai tombol yang berlaku. Aset tidak diubah.
    static string Wrap(string t, int w)
    {
        string o = "", l = ""; foreach (string k in t.Split(' ')) { if (k == "") continue; if (l != "" && l.Length + 1 + k.Length > w) { o += l + "\n"; l = k; } else l = l == "" ? k : l + " " + k; } return o + l;
    }
    public static Tip GetTip(GameDataLoader d, string id)
    {
        Tip t = d.getTip(id); if (t == null || t.tipText == null) return t; bool c = PortPad.Active; string e = c ? PortLang.P("A (Cross)", "A (Silang)") : KeyName(Key[10]), x = null;
        switch (id)
        {
            case "Tip3": x = PortLang.Id ? "Untuk bergerak, pakai " + (c ? "stik kiri." : Key[0] + ", " + Key[2] + ", " + Key[1] + ", dan " + Key[3] + ".") : ("To move around, use " + (c ? "the left stick." : Key[0] + ", " + Key[2] + ", " + Key[1] + " and " + Key[3] + ".")); break;
            case "Tip4": t.name = PortLang.P("Look Around", "Melihat Sekitar"); x = PortLang.Id ? "Pakai " + (c ? "stik kanan untuk melihat sekitar. Tekan stiknya untuk mengubah zoom." : "mouse untuk melihat sekitar dan roda untuk zoom. Tahan " + KeyName(Key[26]) + " untuk memunculkan kursor.") : ("Use " + (c ? "the right stick to look around. Click it to change the zoom." : "the mouse to look around, and the wheel to zoom. Hold " + Key[26] + " to free the cursor.")); break;
            case "Tip5": x = PortLang.Id ? "Sasaranmu sebuah wadah. Tekan " + e + " untuk membuka dan melihat isinya." : ("You have targeted a container.  To open the container and see its contents, press " + e + "."); break;
            case "Tip6": x = PortLang.Id ? "Benda di dekatmu disasar otomatis. Tekan " + (c ? "B (Bulat)" : Key[11].ToString()) + " untuk mengganti sasaran." : ("You will automatically target nearby objects.  You can also press " + (c ? "B (Circle)" : Key[11].ToString()) + " to change the target."); break;
            case "Tip7": x = PortLang.Id ? "Sasaranmu pintu ke daerah lain. Tekan " + e + " untuk melewatinya." : ("You have targeted a doorway to another area.  To go through the doorway, press " + e + "."); break;
            case "Tip8": x = PortLang.Id ? "Tekan " + e + " untuk memakai benda di sekitarmu. Ikon aksi berubah mengikuti sasaranmu." : ("Press " + e + " to interact with objects in the world.  The action icon will change based on what you have targeted."); break;
            case "Tip9": x = PortLang.Id ? "Sasaranmu sesosok mayat. Tekan " + e + " untuk menggeledahnya. Geledah musuh yang kalah untuk mendapat benda dan emas." : ("You have targeted a dead body.  Press " + e + " to search the body.  Search defeated enemies to receive items and gold coins."); break;
            case "Tip2": x = PortLang.Id ? "Kau bisa memasang senjata di bilah aksi. Tekan tombol slotnya untuk memakai senjata itu kapan saja." : ("You can link a weapon to your action bar. Press its slot button to equip the weapon at any time."); break;
            case "Tip12": x = PortLang.Id ? "Kau bisa memasang kemampuan atau benda di bilah aksi. Buka rinciannya, lalu klik tombol \"Pasang\"." : ("You can link an ability or an item to your action bar. Just view the details of the ability or item and click the \"Link\" button."); break;
            case "Tip13": if (!PortView.Classic) x = PortLang.Id ? "Bilah aksi di bawah layar memuat 10 slot. " + (c ? "Slot 1 sampai 3 adalah X, Y, dan RB. Tahan LB untuk slot 4 sampai 8." : "Tekan 1 sampai 9 dan 0 untuk memakainya.") : ("The action bar at the bottom of the screen can hold 10 action links.  " + (c ? "Slots 1 to 3 are X, Y and RB. Hold LB for slots 4 to 8." : "Press 1 to 9 and 0 to use them.")); break;
            case "Tip15": x = PortLang.Id ? "Tekan " + e + " untuk mengayunkan senjatamu." : ("Press " + e + " to swing your weapon."); break;
            case "Tip16": x = PortLang.Id ? "Tekan " + (c ? "LT (L2)" : Key[29].ToString()) + " untuk mencoba menahan atau menangkis serangan." : ("Press " + (c ? "LT (L2)" : Key[29].ToString()) + " to attempt to block or parry an incoming attack."); break;
        }
        if (x != null) t.tipText.txt = "\n" + Wrap(x, 40); else if (!PortView.Classic && !t.tipText.txt.StartsWith("\n")) t.tipText.txt = "\n" + t.tipText.txt;     // baris kosong: di layout ringkas teks menabrak judul
        return t;
    }
    static void Press(GuiElement2D e) { if (e != null && !e.hidden && e.handler != null) e.handler.onTouch(e); }

    // Kursor dikunci hanya saat benar-benar bermain.
    public static void UpdateCursor()
    {
        StateMgr s = StateMgr.instance; bool modal = GuiMgr.instance != null && GuiMgr.instance.isModalActive;
        ActorPlayer p = s != null ? StateMgr.instance.player : null; GuiOverlayGame ui = p != null ? s.getGuiOverlayGame() : null;
        bool hud = ui != null && ui.group != null && !ui.group.isHidden && !p.isDead;      // layar mati, dialog, dan menu butuh kursor
        GuiElement2D tc = hud && ui.guiTutorial != null && ui.guiTutorial.group != null && !ui.guiTutorial.group.isHidden ? (GuiElement2D)fTutClose.GetValue(ui.guiTutorial) : null;
        Tutorial = tc != null && !tc.hidden && !s.isPaused && !s.cutSceneActive;      // popup tutorial butuh kursor
        bool want = MouseLook && hud && !PortMenu.Open && !s.isPaused && !s.cutSceneActive && !modal && !Tutorial && !Input.GetKey(Key[26]);
        if (hud && !TouchPad && ui.elemPlayerMove != null)      // joystick sentuh tidak berguna di PC
        { ui.navDefaultPos = new Vector2(-500f, -500f); if (ui.elemPlayerMove.m_Rect == null || ui.elemPlayerMove.m_Rect.left > -400f) ui.elemPlayerMove.SetPosition2D(-500f, -500f); }     // posisi gambar saja; perhitungan arah memakai navCenter
        // Model 3D di inventory mengikuti ukuran GUI (posisi diatur game per slot, skalanya tidak).
        if (ui != null && s.isPaused && !PortView.Classic && PortView.Gui != 1f && ui.guiInventoryNew != null)
        { GameObject mo = (GameObject)fModel.GetValue(ui.guiInventoryNew); if (mo != null && mo != scaled) { scaled = mo; mo.transform.localScale = mo.transform.localScale * PortView.Gui; } }
        Hud = hud && !s.isPaused && !modal; Playing = hud && !PortMenu.Open && !s.isPaused && !modal && !Tutorial;
        if (want != Locked) skip = 2;
        Locked = want; if (Screen.lockCursor != want) Screen.lockCursor = want;
    }

    static void Look(GameInputTouch g, ActorPlayer p, bool[] mv)
    {
        CameraSmooth cs = (CameraSmooth)fCam.GetValue(g); bool first = PlayerOptions.camStyle == PlayerOptions.CAM_STYLE_FIRST;
        Vector2 rs = PortPad.RS; if (PortPad.Hit(PortPad.R3) && cs != null) wheelPad = true;
        if (Locked || Input.GetMouseButton(1) || rs != Vector2.zero)
        {
            float x = Input.GetAxis("Mouse X") * 3f * Sens, y = Input.GetAxis("Mouse Y") * Sens; if (skip > 0) { skip--; x = y = 0; } if (!Locked && !Input.GetMouseButton(1)) x = y = 0;
            float dt = Mathf.Max(Time.deltaTime, 0.001f);
            // Stik kanan: respons kuadratik supaya halus di tengah; satuannya sama dengan gerak mouse.
            x += rs.x * rs.magnitude * 170f * dt * PortPad.Sens; y += rs.y * rs.magnitude * 22f * dt * PortPad.Sens;
            // ProcessCameraMove mengalikan x dengan turnSpeed * deltaTime; dibagi di sini supaya x = derajat, tidak bergantung FPS.
            if (x != 0) mCam.Invoke(g, new object[] { new Vector2(x / ((float)fTurnSpeed.GetValue(g) * dt), 0) });
            else if (!mv[2] && !mv[3]) fTurn.SetValue(p, 0f);
            bool inv = (bool)fInv.GetValue(g);
            if (y != 0 && first) mCam.Invoke(g, new object[] { new Vector2(0, y * 2.5f / (10f * dt)) });
            else if (y != 0 && cs != null) cs.height = Mathf.Clamp(cs.height + (inv ? y : -y) * 0.15f, cs.minHeight, 8f);
            looking = true;
        }
        else if (looking) { looking = false; if (!mv[2] && !mv[3]) fTurn.SetValue(p, 0f); }
        // Redaman bawaan (10) dibuat untuk geseran jari dan terasa tertinggal dengan mouse.
        if (MouseLook && !first && cs != null && (float)fShake.GetValue(cs) <= 0f)
        { if ((float)fDamp.GetValue(cs) < 25f) fDamp.SetValue(cs, 25f); if ((float)fRotDamp.GetValue(cs) < 25f) fRotDamp.SetValue(cs, 25f); }

        CameraSmooth c = (CameraSmooth)fCam.GetValue(g); if (c == null) return;
        bool fresh = c != cam; if (fresh) { cam = c; camBase = c.distance; }
        float w = Input.GetAxis("Mouse ScrollWheel");
        if (wheelPad) { wheelPad = false; w = Zoom >= 3.9f ? (Zoom + 1.5f) / 5f : -0.55f; }     // klik stik kanan: menjauh bertahap, lalu kembali dekat
        if (w != 0 || (fresh && Zoom != 0)) { Zoom = Mathf.Clamp(Zoom - w * 5f, 1.5f - camBase, 6f); c.distance = camBase + Zoom; fCamDist.SetValue(c, c.distance); }
    }

    static void NextTarget(ActorPlayer p)
    {
        List<TargetInfo> l = p.listTargets; if (l == null || l.Count == 0) return;
        int at = l.IndexOf(p.targetInfo);
        for (int i = 1; i <= l.Count; i++) { TargetInfo t = l[(at + i + l.Count) % l.Count]; if (t != null && t.obj != null && t != p.targetInfo) { mTarget.Invoke(p, new object[] { t }); return; } }
    }

    static void Tabs(StateMgr s, GuiOverlayGame ui)
    {
        string[] want = null;
        if (Down(18)) want = new string[] { GuiOverlayInventoryNew.GROUP_ID };
        else if (Down(19)) want = new string[] { GuiOverlayStats.GROUP_ID };
        else if (Down(20)) want = new string[] { GuiOverlayAbilityGroups.GROUP_ID, GuiOverlayAbilities.GROUP_ID };
        else if (Down(21)) want = new string[] { GuiOverlayTopicsNew.GROUP_ID };
        else if (Down(22)) want = new string[] { GuiOverlayMap.GROUP_ID };
        else if (Down(23)) want = new string[] { GuiOverlayCrafting.GROUP_ID };
        if (want == null || GuiMgr.instance == null || GuiMgr.instance.isModalActive) return;
        GuiOverlayTabView tv = ui.guiTabView; GuiElementGroup tg = (GuiElementGroup)fTabGroup.GetValue(tv);
        if (s.isPaused)
        {
            if (tg.isHidden) return;                       // sedang dialog, bukan menu tab
            if (Array.IndexOf(want, tv.getCurrentTabGroup()) >= 0 || (!PortView.Classic && (Down(18) || Down(19))))      // layout ringkas: inventory dan stats selalu tampil di panel kanan
            { s.UnpauseGame(); GuiMgr.instance.ShowOnlyGroup(GuiOverlayGame.GROUP_ID); return; }
        }
        else ui.getGuiOverlayGameHandler().onProfile();
        if (want[0] == tv.getCurrentTabGroup()) return;
        foreach (GuiElement2D e in tv.elemProfileTabs)
            if (e != null && !e.hidden && Array.IndexOf(want, e.m_UserData2 as string) >= 0) { tv.onTouch(e); return; }
    }

    public static void Defaults() { Key = (KeyCode[])Def.Clone(); Sens = 1f; Volume = 1f; Zoom = 0f; Bright = 1f; Gui = 1f; VSync = true; MouseLook = true; AA = 2; PortPad.Enabled = true; PortPad.Rumble = true; PortPad.Sens = 1f; PortScene.View = 2f; PortScene.Fov = 0f; PortMap.Size = PortMap.Range = 1; PortMap.Guide = PortMap.Marker = true; PortScene.Cap = 0; TouchPad = false; PortHud.Pc = PortLoot.Variety = PortLoot.Elites = PortLoot.Quick = PortHunt.Respawn = true; }
    public static void Load()
    {
        try
        {
            if (!File.Exists(Ini)) { Resolution d = Screen.currentResolution; W = d.width; H = d.height; Mode = 2; Save(); return; }
            System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
            foreach (string raw in File.ReadAllLines(Ini))
            {
                int q = raw.IndexOf('='); if (q < 1 || raw[0] == ';') continue; string k = raw.Substring(0, q).Trim(), v = raw.Substring(q + 1).Trim();
                try
                {
                    int a = Array.IndexOf(Act, k);
                    if (a >= 0) Key[a] = (KeyCode)Enum.Parse(typeof(KeyCode), v, true);
                    else if (k == "Sensitivity") Sens = Mathf.Clamp(float.Parse(v, ci), 0.2f, 4f);
                    else if (k == "Volume") Volume = Mathf.Clamp01(float.Parse(v, ci));
                    else if (k == "GuiScale") Gui = Mathf.Clamp(float.Parse(v, ci), 0.6f, 1.25f); else if (k == "Brightness") Bright = Mathf.Clamp(float.Parse(v, ci), 1f, 2f); else if (k == "Zoom") Zoom = float.Parse(v, ci);
                    else if (k == "MouseLook") MouseLook = v == "1"; else if (k == "TouchPad") TouchPad = v == "1"; else if (k == "BigHud") BigHud = v == "1"; else if (k == "VSync") VSync = v == "1"; else if (k == "AntiAliasing") AA = int.Parse(v);
                    else if (k == "Width") W = int.Parse(v); else if (k == "Height") H = int.Parse(v); else if (k == "Fullscreen") Mode = v == "1" ? 1 : 0; else if (k == "Display") Mode = Mathf.Clamp(int.Parse(v), 0, 2);
                    else if (k == "Controller") PortPad.Enabled = v == "1"; else if (k == "Rumble") PortPad.Rumble = v == "1"; else if (k == "ViewDistance") PortScene.View = Mathf.Clamp(float.Parse(v, ci), 1f, 3f); else if (k == "FieldOfView") PortScene.Fov = Mathf.Clamp(float.Parse(v, ci), 0f, 30f); else if (k == "FpsLimit") PortScene.Cap = Mathf.Clamp(int.Parse(v), 0, 240);
                    else if (k == "Language") PortLang.Id = v.ToLower() != "en"; else if (k == "PcHud") PortHud.Pc = v == "1"; else if (k == "LootVariety") PortLoot.Variety = v == "1"; else if (k == "EliteEnemies") PortLoot.Elites = v == "1"; else if (k == "QuickLoot") PortLoot.Quick = v == "1"; else if (k == "Respawn") PortHunt.Respawn = v == "1"; else if (k == "Minimap") PortMap.Size = Mathf.Clamp(int.Parse(v), 0, 2); else if (k == "MinimapRange") PortMap.Range = Mathf.Clamp(int.Parse(v), 0, 2); else if (k == "QuestGuide") PortMap.Guide = v == "1"; else if (k == "QuestMarker") PortMap.Marker = v == "1";
                    else if (k == "ControllerSensitivity") PortPad.Sens = Mathf.Clamp(float.Parse(v, ci), 0.3f, 3f);
                }
                catch (Exception e) { Debug.LogWarning("Aralon.ini, baris diabaikan: " + raw + " (" + e.Message + ")"); }
            }
        }
        catch (Exception e) { Debug.LogWarning("Aralon.ini gagal dibaca: " + e.Message); }
    }
    public static void Save()
    {
        System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture; List<string> o = new List<string>();
        o.Add("; Aralon settings. Key names: UnityEngine.KeyCode (W, Alpha1, Space, F5, Mouse2, ...)"); o.Add("[Settings]");
        o.Add("Width=" + W); o.Add("Height=" + H); o.Add("Display=" + Mode); o.Add("Controller=" + (PortPad.Enabled ? 1 : 0)); o.Add("Rumble=" + (PortPad.Rumble ? 1 : 0)); o.Add("ControllerSensitivity=" + PortPad.Sens.ToString("0.00", ci)); o.Add("VSync=" + (VSync ? 1 : 0)); o.Add("AntiAliasing=" + AA); o.Add("TouchPad=" + (TouchPad ? 1 : 0)); o.Add("BigHud=" + (BigHud ? 1 : 0));
        o.Add("MouseLook=" + (MouseLook ? 1 : 0)); o.Add("Volume=" + Volume.ToString("0.00", ci)); o.Add("Sensitivity=" + Sens.ToString("0.00", ci)); o.Add("GuiScale=" + Gui.ToString("0.00", ci)); o.Add("Brightness=" + Bright.ToString("0.00", ci)); o.Add("Zoom=" + Zoom.ToString("0.00", ci)); o.Add("ViewDistance=" + PortScene.View.ToString("0.00", ci)); o.Add("FieldOfView=" + PortScene.Fov.ToString("0", ci)); o.Add("FpsLimit=" + PortScene.Cap); o.Add("Language=" + (PortLang.Id ? "id" : "en")); o.Add("PcHud=" + (PortHud.Pc ? 1 : 0)); o.Add("LootVariety=" + (PortLoot.Variety ? 1 : 0)); o.Add("EliteEnemies=" + (PortLoot.Elites ? 1 : 0)); o.Add("QuickLoot=" + (PortLoot.Quick ? 1 : 0)); o.Add("Respawn=" + (PortHunt.Respawn ? 1 : 0)); o.Add("Minimap=" + PortMap.Size); o.Add("MinimapRange=" + PortMap.Range); o.Add("QuestGuide=" + (PortMap.Guide ? 1 : 0)); o.Add("QuestMarker=" + (PortMap.Marker ? 1 : 0)); o.Add("[Keys]");
        for (int i = 0; i < Act.Length; i++) o.Add(Act[i] + "=" + Key[i]);
        try { File.WriteAllLines(Ini, o.ToArray()); } catch (Exception e) { Debug.LogWarning("Aralon.ini gagal ditulis: " + e.Message); }
    }
}

public class PortMenu : MonoBehaviour
{
    public static bool Open, Book, Guide; int bind = -1; float oldScale; string note = "";
    static readonly int[,] All = { { 1280, 720 }, { 1280, 800 }, { 1600, 900 }, { 1920, 1080 }, { 1920, 1200 }, { 2560, 1440 }, { 2560, 1600 }, { 2880, 1800 }, { 3840, 2160 } };
    List<int[]> res = new List<int[]>();
    void Awake()
    {
        Resolution d = Screen.currentResolution; int dw = d.width, dh = d.height; bool has = false;
        for (int i = 0; i < All.GetLength(0); i++) if (All[i, 0] <= dw && All[i, 1] <= dh) { res.Add(new int[] { All[i, 0], All[i, 1] }); has |= All[i, 0] == dw && All[i, 1] == dh; }
        if (!has) res.Add(new int[] { dw, dh });
    }
    void Quality()
    {
        if (QualitySettings.anisotropicFiltering != AnisotropicFiltering.ForceEnable) QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        if (QualitySettings.lodBias != 2f) QualitySettings.lodBias = 2f;
        if (QualitySettings.pixelLightCount != 4) QualitySettings.pixelLightCount = 4;
    }
    void Start() { if (PortWin.Mode == 2 || Screen.width != PortWin.W || Screen.height != PortWin.H || Screen.fullScreen != (PortWin.Mode == 1)) SetRes(PortWin.W, PortWin.H, PortWin.Mode); }
    void SetRes(int w, int h, int mode)
    {
        PortWin.Mode = mode; PortWin.W = w; PortWin.H = h; StopCoroutine("Apply"); StartCoroutine("Apply");
    }
    System.Collections.IEnumerator Apply()
    {
        int ow = Screen.width, oh = Screen.height, w = PortWin.W, h = PortWin.H;
        if (PortWin.Mode == 2)
        {
            if (Screen.fullScreen) { Screen.SetResolution(w, h, false); for (int i = 0; i < 60 && Screen.fullScreen; i++) yield return null; for (int i = 0; i < 5; i++) yield return null; }
            PortDisplay.Size(out w, out h); if (Screen.width != w || Screen.height != h) { Screen.SetResolution(w, h, false); yield return null; yield return null; yield return null; }
            // Unity memasang bingkai lagi saat menangani perubahan ukuran, jadi ulangi sampai bertahan.
            int n = 0, ok = 0; while (n < 30 && ok < 3) { if (PortDisplay.IsBorderless() && Screen.width == w && Screen.height == h) ok++; else { ok = 0; n++; PortDisplay.Borderless(); } for (int i = 0; i < 4; i++) yield return null; }
            PortWin.W = w; PortWin.H = h; Debug.Log("Borderless " + Screen.width + "x" + Screen.height + " bingkai hilang=" + PortDisplay.IsBorderless() + " percobaan=" + n);
        }
        else { PortDisplay.Restore(); Screen.SetResolution(w, h, PortWin.Mode == 1); yield return null; yield return null; yield return null; }
        if ((Screen.width != ow || Screen.height != oh) && Application.loadedLevelName == "MainMenu") Application.LoadLevel("MainMenu");    // GuiMgr menghitung layout saat scene dimuat
    }
    void OnLevelWasLoaded(int n) { PortLang.Scene(); }
    static string toast = ""; static float toastEnd; public static void Toast(string t) { toast = t; toastEnd = Time.realtimeSinceStartup + 2.5f; }
    System.Collections.IEnumerator Reload() { yield return null; yield return null; Application.LoadLevel("MainMenu"); }
    // Kontroler di panel: B = tutup, LB/RB = tab. Di LateUpdate supaya B yang sama tidak ikut dibaca game sebagai Kembali.
    void LateUpdate()
    {
        if (Asking) { if (PortPad.Hit(PortPad.B)) EndAsk(false); return; } if (!Open) return;
        if (PortPad.Hit(PortPad.B)) { if (bind >= 0) { bind = -1; note = ""; } else Toggle(); } else if (Guide) PortCodex.Step(PortPad.Hit(PortPad.LB) ? -1 : PortPad.Hit(PortPad.RB) ? 1 : 0); else if (Book) { int d = PortPad.Hit(PortPad.LB) ? 3 : PortPad.Hit(PortPad.RB) ? 1 : 0; if (d > 0) { PortForge.Decide(false); PortBook.Page = (PortBook.Page + d) % 4; } } else if (PortPad.Hit(PortPad.LB)) { side = (side + 4) % 5; bind = -1; note = ""; } else if (PortPad.Hit(PortPad.RB)) { side = (side + 1) % 5; bind = -1; note = ""; }
    }
    void ToggleBook() { if (!Open) { if (!PortBook.Can) return; Book = true; PortBook.OnOpen(); } Toggle(); }
    public void ShowGuide() { if (Open && Book) { Book = false; PortBook.OnClose(); } if (!Open) Toggle(); Guide = true; PortCodex.OnOpen(); }
    void Toggle() { Open = !Open; Guide = false; if (!Open && Book) { Book = false; PortBook.OnClose(); } bind = -1; note = ""; if (Open) { oldScale = Time.timeScale; Time.timeScale = 0; } else { Time.timeScale = oldScale; PortWin.Save(); } }
    void Update()
    {
        PortWin.UpdateCursor(); PortPad.Tick(); Quality(); PortScene.Tick(); PortBuild.Tick(); PortLoot.Tick(); PortHunt.Tick(); PortHud.Tick(); PortMap.Tick();
        if (AudioListener.volume != PortWin.Volume) AudioListener.volume = PortWin.Volume;
        PortScene.Frame(PortWin.VSync);
        int aaNow = PortWin.Fx ? 0 : PortWin.AA;   // MSAA mematikan akses depth untuk SSAO; AralonLight.fx punya AA sendiri
        if (QualitySettings.antiAliasing != aaNow) QualitySettings.antiAliasing = aaNow;
        if (Open && Book && !PortBook.Can) Toggle(); if (bind < 0 && Input.GetKeyDown(PortWin.Key[25])) Toggle(); else if (Open && Guide && Input.GetKeyDown(PortWin.Key[24])) StartCoroutine(Late()); else if (bind < 0 && !Asking && !Guide && (!Open || Book) && (Input.GetKeyDown(PortWin.Key[31]) || PortPad.Hit(PortPad.L3) && (PortWin.Playing || Open))) ToggleBook(); else if (Open && Book && Input.GetKeyDown(PortWin.Key[24])) StartCoroutine(Late());
    }
    System.Collections.IEnumerator Late() { yield return new WaitForEndOfFrame(); if (Open && (Book || Guide)) Toggle(); }     // Esc yang sama tidak boleh ikut membuka menu game
    void OnApplicationQuit() { PortPad.Release(); PortWin.Save(); }
    void OnApplicationFocus(bool f) { if (!f) PortPad.Release(); }
    Texture2D code, code2; float codeB = -1; int codeH;
    static GuiHandler askFor; static string ask = ""; static bool askFocus; public static bool Asking { get { return askFor != null; } } public static int AskEnd;
    public static void Ask(GuiHandler h, string text) { askFor = h; ask = text ?? ""; askFocus = true; }
    static void EndAsk(bool ok)
    {
        GuiHandler h = askFor; askFor = null; AskEnd = Time.frameCount + 1; string t = ask.Trim(); if (ok && t != "") h.onKeyInput(t);
    }
    void AskBox(float sw)
    {
        Event e = Event.current; if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n')) { e.Use(); EndAsk(true); return; }
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); EndAsk(false); return; }
        Rect r = new Rect(sw / 2 - 175, 270, 350, 140); PortSkin.Popup(r, 1f); string h = L("Enter a name", "Tulis nama"); PortSkin.Label(sw / 2 - PortSkin.Width(PortSkin.M, h) / 2, r.y + 24, h); GUI.SetNextControlName("ask");
        string t = PortSkin.Field(new Rect(r.x + 20, r.y + 44, 310, 34), ask, 16); System.Text.StringBuilder b = new System.Text.StringBuilder(); foreach (char c in t) if (c >= ' ' && c < 127) b.Append(c); ask = b.ToString();
        if (askFocus && e.type == EventType.Repaint)      // nama bawaan terseleksi: mengetik langsung menggantinya
        {
            if (GUI.GetNameOfFocusedControl() != "ask") GUI.FocusControl("ask"); else { askFocus = false; TextEditor te = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl); te.SelectAll(); }
        }
        if (PortSkin.Button(new Rect(r.x + 20, r.y + 90, 150, 34), "OK")) EndAsk(true); else if (PortSkin.Button(new Rect(r.x + 180, r.y + 90, 150, 34), L("Cancel", "Batal"))) EndAsk(false);
    }
    static string L(string en, string id) { return PortLang.P(en, id); }
    void OnGUI()
    {
        // Kode untuk AralonLight.fx: (8,16,24) = gameplay. Shader menutup piksel ini lagi.
        if (PortWin.Fx && PortWin.Hud && Event.current.type == EventType.Repaint)
        {
            if (code == null) { code = new Texture2D(1, 1, TextureFormat.RGB24, false); code2 = new Texture2D(1, 1, TextureFormat.RGB24, false); }
            if (codeB != PortWin.Bright || codeH != PortView.VH())
            {
                codeB = PortWin.Bright; codeH = PortView.VH(); code.SetPixel(0, 0, new Color(8 / 255f, 16 / 255f, (24 + Mathf.RoundToInt((codeB - 1f) * 40f)) / 255f)); code.Apply();
                code2.SetPixel(0, 0, new Color(8 / 255f, (PortView.Classic ? 32 : 16) / 255f, Mathf.Clamp(codeH / 8, 60, 200) / 255f)); code2.Apply();
            }
            GUI.depth = -1000; GUI.DrawTexture(new Rect(0, 0, 3, 3), code); GUI.DrawTexture(new Rect(3, 0, 3, 3), code2);
        }
        PortHud.Draw(); PortMap.Draw();
        float k = Screen.height / 720f; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(k, k, 1)); float sw = Screen.width / k; GUI.depth = -1000;
        if (!PortSkin.Begin()) return; PortSkin.On = true;
        if (Asking) { AskBox(sw); return; }
        bool menu = Application.loadedLevelName == "MainMenu";
        if (PortWin.Locked) PortSkin.Dot(new Rect(sw / 2 - 5, 355, 10, 10), 0.85f);
        if (toast != "" && Time.realtimeSinceStartup < toastEnd) { float tw = PortSkin.Width(PortSkin.M, toast) + 36; PortSkin.Plate(new Rect(sw / 2 - tw / 2, 92, tw, 30), 0.8f, 1f); PortSkin.Label(sw / 2 - tw / 2 + 18, 106.5f, toast); }
        if (!Open) { if (!menu) return; if (PortSkin.Button(new Rect(sw - 215, 616, 200, 40), L("Guide", "Panduan"))) ShowGuide(); else if (PortSkin.Button(new Rect(sw - 215, 664, 200, 40), L("PC Settings (", "Setelan PC (") + PortWin.KeyName(PortWin.Key[25]) + ")")) Toggle(); return; }
        if (Guide) { if (PortCodex.Draw(sw, k)) Toggle(); return; }
        if (Book) { if (PortBook.Draw(sw)) Toggle(); else if (PortBook.WantGuide) { PortBook.WantGuide = false; ShowGuide(); } return; }
        Event e = Event.current;
        if (bind >= 0 && e.type == EventType.KeyDown && e.keyCode != KeyCode.None) { Bind(e.keyCode); e.Use(); }
        else if (bind >= 0 && e.type == EventType.MouseDown && e.button >= 2) { Bind((KeyCode)((int)KeyCode.Mouse0 + e.button)); e.Use(); }
        Rect r = new Rect(sw / 2 - 430, 34, 860, 652); PortSkin.Panel(r); string h = L("PC Settings", "Setelan PC"); PortSkin.Label(sw / 2 - PortSkin.Width(PortSkin.M, h) / 2, r.y + 24, h);
        if (PortSkin.Close(new Rect(r.xMax - 36, r.y + 12, 24, 24))) { Toggle(); return; }
        int was = side; side = PortSkin.Tabs(new Rect(r.x + 18, r.y + 42, 828, 36), side, new string[] { L("Display", "Layar"), L("Sound, mouse", "Suara, mouse"), L("Keyboard", "Papan ketik"), L("Controller", "Kontroler"), L("Gameplay", "Permainan") }); if (side != was) { bind = -1; note = ""; }
        PortSkin.Line(new Rect(r.x + 5, r.y + 82, 850, 4)); float x = r.x + 28, y = r.y + 108;
        if (side == 0) ScreenPage(x, y, menu); else if (side == 1) SoundPage(x, y, menu); else if (side == 2) KeyPage(x, y); else if (side == 3) PadPage(x, y); else GamePage(x, y);
        PortSkin.On = true; if (note != "") PortSkin.Note(x, r.yMax - 66, 800, note);
        if (PortSkin.Button(new Rect(r.x + 24, r.yMax - 52, 200, 38), L("Close", "Tutup"))) Toggle(); if (PortSkin.Button(new Rect(r.x + 234, r.yMax - 52, 200, 38), L("Defaults", "Setelan awal"))) PortWin.Defaults();
        PortSkin.Text(PortSkin.S, r.x + 535 - PortSkin.Width(PortSkin.S, PortInfo.Button) / 2, r.yMax - 33.5f, PortInfo.Button, PortSkin.Soft, 1f);
        if (menu && PortSkin.Button(new Rect(r.xMax - 224, r.yMax - 52, 200, 38), L("Quit game", "Keluar"))) { PortWin.Save(); Application.Quit(); }
    }
    int side; const float X2 = 420f, CW = 380f;
    void ScreenPage(float x, float y, bool menu)
    {
        float y0 = y; int dm = PortSkin.Tabs(new Rect(x, y - 12, CW, 32), PortWin.Mode, new string[] { L("Windowed", "Jendela"), L("Fullscreen", "Layar penuh"), "Borderless" }); if (dm != PortWin.Mode && menu) SetRes(PortWin.W, PortWin.H, dm); y += 42;
        PortSkin.Label(x, y, L("Resolution", "Resolusi")); y += 26; PortSkin.On = menu && PortWin.Mode != 2;
        for (int i = 0; i < res.Count; i++) { int w = res[i][0], h = res[i][1]; bool on = PortWin.W == w && PortWin.H == h; if (PortSkin.Toggle(x + (i % 2) * 190, y + i / 2 * 26, 180, on, w + " x " + h) && !on) SetRes(w, h, PortWin.Mode); }
        PortSkin.On = true; y += (res.Count + 1) / 2 * 26 + 2; if (!menu) y = PortSkin.Note(x, y, CW, L("Window mode and resolution can only be changed from the main menu.", "Mode jendela dan resolusi hanya dapat diganti dari menu utama.")); y += 12;
        PortWin.VSync = PortSkin.Toggle(x, y, 180, PortWin.VSync, "VSync"); y += 34;
        PortSkin.Label(x, y, L("FPS limit", "Batas FPS")); PortScene.Cap = Caps[PortSkin.Tabs(new Rect(x + 120, y - 15, CW - 120, 30), Mathf.Max(0, Array.IndexOf(Caps, PortScene.Cap)), new string[] { L("Off", "Mati"), "30", "60", "120" })]; y += 40;
        if (!PortWin.Fx) { int[] aa = { 0, 2, 4, 8 }; PortSkin.Label(x, y, L("Smooth edges", "Haluskan tepi")); PortWin.AA = aa[PortSkin.Tabs(new Rect(x + 120, y - 15, CW - 120, 30), Mathf.Max(0, Array.IndexOf(aa, PortWin.AA)), new string[] { L("Off", "Mati"), "2x", "4x", "8x" })]; }
        else PortSkin.Note(x, y, CW, L("Smooth edges are part of the visual effects. F11 turns the effects on or off.", "Penghalus tepi termasuk efek visual. F11 menyalakan atau mematikan efek."));
        x += X2; y = y0; PortWin.BigHud = PortSkin.Toggle(x, y, CW, PortWin.BigHud, L("Classic phone HUD (large)", "HUD ponsel lama (besar)")); y += 34;
        PortSkin.On = !PortWin.BigHud; y = Slide(x, y, L("HUD and menu size: ", "Ukuran HUD dan menu: ") + Mathf.RoundToInt(PortWin.Gui * 100) + "%", ref PortWin.Gui, 0.6f, 1.25f, 0.05f); PortSkin.On = true;
        if (PortWin.BigHud != PortView.Classic || (!PortWin.BigHud && PortWin.Gui != PortView.Gui)) { if (menu) { if (PortSkin.Button(new Rect(x, y - 16, 200, 32), L("Apply size", "Terapkan ukuran"))) StartCoroutine(Reload()); } else PortSkin.Note(x, y, CW, L("Size applies in the next area, or after F5 then F9.", "Ukuran berlaku di area berikutnya, atau setelah F5 lalu F9.")); } y += 32;
        if (PortWin.Fx) y = Slide(x, y, L("Brightness: ", "Kecerahan: ") + Mathf.RoundToInt(PortWin.Bright * 100) + "%", ref PortWin.Bright, 1f, 2f, 0f);
        y = Slide(x, y, L("View distance: ", "Jarak pandang: ") + Mathf.RoundToInt(PortScene.View * 100) + "%", ref PortScene.View, 1f, 3f, 0.25f); y = PortSkin.Note(x, y - 8, CW, L("100% is the original phone setting.", "100% adalah setelan ponsel aslinya.")) + 12;
        y = Slide(x, y, L("Field of view: ", "Lebar pandang: ") + (PortScene.Fov == 0 ? L("game default", "bawaan game") : "+" + PortScene.Fov), ref PortScene.Fov, 0f, 30f, 5f);
    }
    static float Slide(float x, float y, string t, ref float v, float a, float b, float step) { PortSkin.Label(x, y, t); float n = PortSkin.Slider(x, y + 23, CW, v, a, b); if (step > 0) n = Mathf.Round(n / step) * step; v = n; return y + 56; }
    void SoundPage(float x, float y, bool menu)
    {
        float y0 = y; y = Slide(x, y, L("Master volume: ", "Volume utama: ") + Mathf.RoundToInt(PortWin.Volume * 100) + "%", ref PortWin.Volume, 0f, 1f, 0f);
        PortSkin.Note(x, y - 4, CW, L("Texture, terrain and music options are in the game's own Options menu.", "Pilihan tekstur, medan, dan musik ada di menu Pengaturan milik game.")); y += 50;
        PortWin.MouseLook = PortSkin.Toggle(x, y, CW, PortWin.MouseLook, L("Mouse look", "Mouse menggerakkan kamera")); y = PortSkin.Note(x + 27, y + 21, CW - 27, L("When off, hold the right mouse button to turn.", "Bila mati, tahan klik kanan untuk menoleh.")) + 16;
        y = Slide(x, y, L("Mouse sensitivity: ", "Kepekaan mouse: ") + PortWin.Sens.ToString("0.0"), ref PortWin.Sens, 0.2f, 4f, 0f);
        x += X2; y = y0; string[] t = { L("Mouse", "Mouse"), L("Look around", "Menoleh"), L("Wheel", "Roda"), "Zoom", L("Left click", "Klik kiri"), L("Target, attack", "Sasar, serang"), L("Right click", "Klik kanan"), L("In bags: equip, read, take", "Di tas: pakai, baca, ambil"), L("Middle click", "Klik tengah"), L("Walk there", "Jalan ke sana"), PortWin.KeyName(PortWin.Key[26]), L("Show the cursor", "Munculkan kursor") };
        y = Table(x, y, 130, t) + 20; PortSkin.Label(x, y, L("Stuck in the scenery?", "Terjebak di medan?")); y = PortSkin.Note(x, y + 22, CW, L("Moves you back along your own path. Press again to go further.", "Memundurkanmu lewat jejakmu sendiri. Tekan lagi untuk mundur lebih jauh.")) + 14;
        PortSkin.On = !menu; if (PortSkin.Button(new Rect(x, y - 10, 200, 34), L("Unstick (", "Lepaskan (") + PortWin.KeyName(PortWin.Key[30]) + ")")) { Toggle(); PortScene.Unstick(); } PortSkin.On = true;
    }
    static float Table(float x, float y, float w, string[] t) { for (int i = 0; i < t.Length; i += 2) { PortSkin.Text(PortSkin.M, x, y, t[i], PortSkin.Gold, 1f); PortSkin.Label(x + w, y, t[i + 1]); y += 25; } return y; }
    static readonly string[] ActId = { "Maju", "Mundur", "Kiri", "Kanan", "Kamera naik", "Kamera turun", "Kamera kiri", "Kamera kanan", "Panjat naik", "Panjat turun", "Aksi", "Sasaran berikut", "Slot 1", "Slot 2", "Slot 3", "Slot 4", "Slot 5", "Halaman slot", "Tas", "Status", "Keahlian", "Tugas", "Peta", "Kerajinan", "Menu game", "Setelan PC", "Munculkan kursor", "Simpan cepat", "Muat cepat", "Tangkis", "Lepas dari jebakan", "Buku Petualang", "Minimap", "Ganti tugas" };
    static readonly string[] ActEn = { "Forward", "Backward", "Left", "Right", "Camera up", "Camera down", "Camera left", "Camera right", "Climb up", "Climb down", "Interact", "Next target", "Slot 1", "Slot 2", "Slot 3", "Slot 4", "Slot 5", "Next slot page", "Inventory", "Stats", "Skills", "Quests", "Map", "Craft", "Game menu", "PC settings", "Show cursor", "Quick save", "Quick load", "Defend", "Unstick", "Adventurer's Book", "Minimap", "Switch quest" };
    void KeyPage(float x, float y)
    {
        for (int i = 0; i < PortWin.Act.Length; i++) { float px = x + i / 17 * X2, py = y + i % 17 * 27f; PortSkin.Label(px, py, L(ActEn[i], ActId[i])); if (PortSkin.Button(new Rect(px + 190, py - 13f, 180, 26), bind == i ? L("press a key", "tekan tombol") : PortWin.KeyName(PortWin.Key[i]), bind == i)) { bind = i; note = L("Press the new key now.", "Tekan tombol barunya sekarang."); } }
    }
    void PadPage(float x, float y)
    {
        PortPad.Enabled = PortSkin.Toggle(x, y, CW, PortPad.Enabled, L("Controller", "Kontroler") + (PortPad.Connected ? L(" (connected)", " (tersambung)") : L(" (none found)", " (tidak ada)"))); PortPad.Rumble = PortSkin.Toggle(x, y + 28, CW, PortPad.Rumble, L("Rumble when hit", "Bergetar saat terkena"));
        Slide(x + X2, y, L("Camera sensitivity: ", "Kepekaan kamera: ") + PortPad.Sens.ToString("0.0"), ref PortPad.Sens, 0.3f, 3f, 0f); y += 72;
        string[] a = { L("Left stick", "Stik kiri"), L("Move", "Bergerak"), L("Right stick", "Stik kanan"), L("Camera, click to zoom", "Kamera, tekan: zoom"), "A, RT", L("Interact, attack", "Aksi, serang"), "LT", L("Defend", "Tangkis"), "B", L("Next target", "Sasaran berikut"), "X, Y, RB", "Slot 1, 2, 3", "LB + X, Y", "Slot 4, 5", "LB + A, B, RB", "Slot 6, 7, 8" };
        string[] b = { L("D-pad up, left", "D-pad atas, kiri"), L("Bags, skills", "Tas, keahlian"), L("D-pad down, right", "D-pad bawah, kanan"), L("Quests, craft", "Tugas, kerajinan"), L("D-pad, climbing", "D-pad, memanjat"), L("Up, down", "Naik, turun"), "View", L("Map", "Peta"), "Menu", L("Game menu", "Menu game"), L("In menus: stick, A", "Di menu: stik, A"), L("Cursor, click", "Kursor, klik"), L("In menus: LB, RB", "Di menu: LB, RB"), L("Change tab", "Ganti tab"), L("In menus: B", "Di menu: B"), L("Back", "Kembali") };
        Table(x, y, 150, a); y = Table(x + X2, y, 190, b); PortSkin.Note(x, y + 14, 800, L("PlayStation: A = Cross, B = Circle, X = Square, Y = Triangle. Run DS4Windows in Xbox 360 mode.", "PlayStation: A = Silang, B = Bulat, X = Kotak, Y = Segitiga. Jalankan DS4Windows dalam mode Xbox 360."));
    }
    static readonly int[] Caps = { 0, 30, 60, 120 };
    void GamePage(float x, float y)
    {
        float y0 = y; PortSkin.Label(x, y, L("Language", "Bahasa")); int l = PortSkin.Tabs(new Rect(x + 120, y - 16, CW - 120, 32), PortLang.Id ? 1 : 0, new string[] { "English", "Indonesia" }); if ((l == 1) != PortLang.Id) { PortLang.Id = l == 1; note = L("Language is fully applied after restarting the game.", "Bahasa berlaku penuh setelah game dibuka ulang."); }
        y = PortSkin.Note(x, y + 30, CW, L("Indonesian covers dialogue, quests, items, skills and menus. Names of people and most places stay as they are.", "Bahasa Indonesia mencakup dialog, tugas, benda, keahlian, dan menu. Nama orang dan sebagian besar tempat tetap.")) + 18;
        PortHud.Pc = PortSkin.Toggle(x, y, CW, PortHud.Pc, L("PC HUD: key prompts, slot keys, tooltips", "HUD PC: petunjuk tombol, nomor slot, rincian")); y += 30; PortWin.TouchPad = PortSkin.Toggle(x, y, CW, PortWin.TouchPad, L("Show touch buttons", "Tampilkan tombol sentuh")); PortSkin.Note(x + 27, y + 21, CW - 27, L("Applies in the next area.", "Berlaku di area berikutnya.")); y += 66; PortSkin.Label(x, y, L("Adventurer's Book", "Buku Petualang")); y = PortSkin.Note(x, y + 22, CW, L("Paths, mastery, workshop and hunting contracts. Controller: click the left stick.", "Jalur, penguasaan, bengkel, dan kontrak berburu. Kontroler: tekan stik kiri.")) + 10; PortSkin.On = PortBook.Can; if (PortSkin.Button(new Rect(x, y - 8, 240, 34), L("Open the book (", "Buka buku (") + PortWin.KeyName(PortWin.Key[31]) + ")")) { Toggle(); ToggleBook(); } PortSkin.On = true; if (PortSkin.Button(new Rect(x + 250, y - 8, 130, 34), L("Guide", "Panduan"))) ShowGuide();
        x += X2; y = y0; PortLoot.Quick = PortSkin.Toggle(x, y, CW, PortLoot.Quick, L("Quick loot", "Ambil cepat")); y = PortSkin.Note(x + 27, y + 21, CW - 27, L("Takes everything without opening the loot window.", "Mengambil semuanya tanpa membuka jendela jarahan.")) + 14;
        PortLoot.Variety = PortSkin.Toggle(x, y, CW, PortLoot.Variety, L("Loot variety", "Jarahan beragam")); y = PortSkin.Note(x + 27, y + 21, CW - 27, L("Magic items, a few extra drops, and hunting streaks. Magic items you own keep working when this is off.", "Benda ajaib, sedikit jarahan tambahan, dan perburuan beruntun. Benda ajaib milikmu tetap berfungsi bila ini dimatikan.")) + 14;
        PortLoot.Elites = PortSkin.Toggle(x, y, CW, PortLoot.Elites, L("Elite enemies", "Musuh elite")); PortSkin.Note(x + 27, y + 21, CW - 27, L("Some enemies are tougher and give more experience.", "Sebagian musuh lebih tangguh dan memberi pengalaman lebih banyak.")); y += 74;
        PortSkin.Label(x, y, "Minimap (" + PortWin.KeyName(PortWin.Key[32]) + ")"); PortMap.Size = PortSkin.Tabs(new Rect(x + 130, y - 15, CW - 130, 30), PortMap.Size, new string[] { L("Off", "Mati"), L("Small", "Kecil"), L("Large", "Besar") }); y += 36;
        PortSkin.Label(x, y, L("Map range", "Jangkauan")); PortMap.Range = PortSkin.Tabs(new Rect(x + 130, y - 15, CW - 130, 30), PortMap.Range, new string[] { L("Near", "Dekat"), L("Medium", "Sedang"), L("Far", "Jauh") }); y += 34;
PortMap.Guide = PortSkin.Toggle(x, y, CW, PortMap.Guide, L("Quest navigator", "Navigator tugas")); y = PortSkin.Note(x + 27, y + 21, CW - 27, L("Gold ring: where to go next. Red dots: quest enemies. ", "Cincin emas: tujuan berikutnya. Titik merah: musuh tugas. ") + PortWin.KeyName(PortWin.Key[33]) + L(" switches quests. The map screen shows the full route.", " untuk ganti tugas. Layar Peta memuat rute lengkapnya.")) + 12;
        PortSkin.On = PortMap.Guide; PortMap.Marker = PortSkin.Toggle(x, y, CW, PortMap.Marker, L("Show the marker in the world", "Tampilkan penanda di layar")); PortSkin.On = true;
    }
    void Bind(KeyCode c)
    {
        int d = Array.IndexOf(PortWin.Key, c); if (d >= 0 && d != bind) { PortWin.Key[d] = PortWin.Key[bind]; note = L("Swapped with ", "Bertukar dengan ") + L(ActEn[d], ActId[d]) + "."; }
        PortWin.Key[bind] = c; bind = -1; if (d < 0) note = "";
    }
}
