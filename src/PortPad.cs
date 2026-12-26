// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Controller lewat XInput (Xbox asli, atau PS4/PS5 lewat DS4Windows / Steam Input) dan mode borderless. Hanya memanggil DLL sistem Windows.
using System; using System.Collections.Generic; using System.Reflection; using System.Runtime.InteropServices; using UnityEngine;

public static class PortPad
{
    [StructLayout(LayoutKind.Sequential)] struct XState { public uint packet; public ushort b; public byte lt, rt; public short lx, ly, rx, ry; }
    [StructLayout(LayoutKind.Sequential)] struct XVib { public ushort l, r; }
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern uint Get14(uint i, out XState s);
    [DllImport("xinput1_4.dll", EntryPoint = "XInputSetState")] static extern uint Set14(uint i, ref XVib v);
    [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")] static extern uint Get9(uint i, out XState s);
    [DllImport("xinput9_1_0.dll", EntryPoint = "XInputSetState")] static extern uint Set9(uint i, ref XVib v);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out PortDisplay.PT p);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);

    public const int Up = 1, DownB = 2, Left = 4, Right = 8, Start = 16, View = 32, L3 = 64, R3 = 128, LB = 256, RB = 512, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000, LT = 0x10000, RT = 0x20000;
    public static bool Enabled = true, Rumble = true; public static float Sens = 1f;
    public static bool Connected, Active; public static Vector2 LS, RS;
    static int api = 0, id = -1, now, prev, frame = -1; static float nextScan, rumbleEnd; static bool rumbling, clickHeld;
    static uint Get(uint i, out XState s)
    {
        s = new XState(); if (api == 2) return 1167;
        try { return api == 0 ? Get14(i, out s) : Get9(i, out s); }
        catch (Exception e) { api++; Debug.Log("XInput " + (api == 1 ? "1_4" : "9_1_0") + " tidak tersedia: " + e.GetType().Name); return 1167; }
    }
    // Dead zone radial, lalu sisa jangkauan diskalakan ulang ke 0..1 (panduan XInput Microsoft: kiri 7849, kanan 8689).
    static Vector2 Stick(short x, short y, float dz) { Vector2 v = new Vector2(x, y); float m = v.magnitude; if (m <= dz) return Vector2.zero; return v / m * Mathf.Clamp01((m - dz) / (32000f - dz)); }

    public static void Poll()
    {
        if (frame == Time.frameCount) return; frame = Time.frameCount; prev = now; now = 0; LS = RS = Vector2.zero;
        if (!Enabled || !PortDisplay.Focused()) { Release(); return; }
        XState s = new XState(); float t = Time.realtimeSinceStartup;
        if (id >= 0 && Get((uint)id, out s) != 0) { id = -1; Connected = false; Release(); nextScan = t + 1f; PortMenu.Toast(PortLang.P("Controller disconnected", "Kontroler terputus")); }
        if (id < 0)
        {
            if (t < nextScan) return; nextScan = t + 2f;      // memeriksa slot kosong mahal, jadi jangan tiap frame
            for (int i = 0; i < 4 && id < 0; i++) if (Get((uint)i, out s) == 0) id = i;
            if (id < 0) return; Connected = true; PortMenu.Toast(PortLang.P("Controller connected", "Kontroler tersambung"));
        }
        now = s.b | (s.lt > 60 ? LT : 0) | (s.rt > 60 ? RT : 0); LS = Stick(s.lx, s.ly, 7849f); RS = Stick(s.rx, s.ry, 8689f);
        if (now != 0 || LS != Vector2.zero || RS != Vector2.zero) Active = true;
        else if (t > movedAt + 0.2f && Mathf.Abs(Input.GetAxis("Mouse X")) + Mathf.Abs(Input.GetAxis("Mouse Y")) > 0.5f) Active = false;
        if (rumbling && t > rumbleEnd) Vibrate(0, 0, 0);
    }
    public static bool Held(int b) { Poll(); return (now & b) != 0; }
    public static bool Hit(int b) { Poll(); return (now & b & ~prev) != 0; }
    static bool Plain(int b) { return Hit(b) && (now & LB) == 0; }
    static bool Shift(int b) { return Hit(b) && (now & LB) != 0; }

    public static bool Climb;     // tombol naik/turun sedang tampil (berenang atau memanjat)
    // Aksi bernomor PortWin.Act saat bermain.
    public static bool Act(int a)
    {
        Poll(); if (a == 22) return Hit(View); if (!PortWin.Playing) return false;
        switch (a)
        {
            case 10: return Plain(A) || Hit(RT); case 11: return Plain(B); case 29: return Hit(LT);
            case 12: return Plain(X); case 13: return Plain(Y); case 14: return Plain(RB); case 15: return Shift(X); case 16: return Shift(Y); case 17: return Shift(RB);
            case 18: return Hit(Up) && !Climb; case 21: return Hit(DownB) && !Climb; case 20: return Hit(Left); case 23: return Hit(Right);
        }
        return false;
    }
    public static bool Slot(int i) { Poll(); return PortWin.Playing && (i == 5 ? Shift(A) : i == 6 ? Shift(B) : i == 7 && Shift(RB)); }
    public static bool ClimbHeld(int a) { return Climb && Held(a == 8 ? Up : DownB); }
    public static bool Menu() { return Hit(Start) || (!PortWin.Playing && Hit(B)); }

    static void Vibrate(float l, float r, float sec)
    {
        if (id < 0) { rumbling = false; return; } XVib v = new XVib(); v.l = (ushort)(l * 65535); v.r = (ushort)(r * 65535);
        try { if (api == 0) Set14((uint)id, ref v); else if (api == 1) Set9((uint)id, ref v); } catch (Exception) { Rumble = false; }
        rumbling = l + r > 0; rumbleEnd = Time.realtimeSinceStartup + sec;
    }
    public static void Release() { if (rumbling) Vibrate(0, 0, 0); if (clickHeld) { clickHeld = false; mouse_event(4, 0, 0, 0, UIntPtr.Zero); } }

    static ActorPlayer who; static float hp;
    static void Hurt()
    {
        ActorPlayer p = StateMgr.instance != null ? StateMgr.instance.player : null; if (p == null) { who = null; return; }
        float h = p.currentHealth; if (p == who && h < hp && Rumble && Active) { float k = Mathf.Clamp01(0.35f + (hp - h) / Mathf.Max(1f, p.maxHealth) * 2f); Vibrate(k, k * 0.6f, 0.22f); } who = p; hp = h;
    }

    // Di luar gameplay: stik kiri = kursor, A = klik (bisa ditahan untuk drag), D-pad = lompat ke tombol terdekat, LB/RB = tab.
    static float rx, ry, repeat; static string sig = "";
    public static void Tick()
    {
        Poll(); Hurt(); if (id < 0) return; bool click = clickHeld;
        if (PortWin.Playing || PortWin.Tutorial) { sig = ""; clickAt = -1; if (clickHeld) Release(); return; }
        if (LS != Vector2.zero)
        {
            float v = Screen.height * 0.95f * Mathf.Min(Time.realtimeSinceStartup - lastT, 0.05f) * Mathf.Max(0.12f, LS.magnitude); PortDisplay.PT p; GetCursorPos(out p); rx += LS.x * v; ry -= LS.y * v;
            int dx = (int)rx, dy = (int)ry; rx -= dx; ry -= dy; Move(p.X + dx, p.Y + dy);
        }
        lastT = Time.realtimeSinceStartup;
        // Kursor harus sudah di tempat sebelum klik: bila fokus baru dipindah di frame ini, klik ditunda dua frame.
        bool moved = Active && !PortMenu.Open && !PortMenu.Asking && GuiMgr.instance != null && AutoFocus();
        if (Hit(A) && !click) clickAt = Time.frameCount + (moved ? 2 : 0);
        if (clickAt >= 0 && Time.frameCount >= clickAt) { clickAt = -1; clickHeld = true; mouse_event(2, 0, 0, 0, UIntPtr.Zero); }
        if (click && !Held(A)) { clickHeld = false; mouse_event(4, 0, 0, 0, UIntPtr.Zero); }
        if (PortMenu.Open || PortMenu.Asking || GuiMgr.instance == null) return;
        int d = now & 15; if (d != 0 && (Hit(15) || Time.realtimeSinceStartup > repeat)) { repeat = Time.realtimeSinceStartup + (Hit(15) ? 0.38f : 0.13f); Snap((d & Right) != 0 ? 1 : (d & Left) != 0 ? -1 : 0, (d & Up) != 0 ? 1 : (d & DownB) != 0 ? -1 : 0); }
        if (StateMgr.instance == null && Application.loadedLevelName != "MainMenu" && !clickHeld && (Hit(LB) || Hit(RB)))      // pembuatan karakter: Prev / Next di pojok bawah
        {
            string g; float w = PortView.VW(); bool next = Hit(RB); foreach (Vector2 b in Buttons(out g)) if (b.y < PortView.VH() * 0.1f && (next ? b.x > w * 0.85f : b.x < w * 0.15f)) { MoveVirtual(b); clickHeld = true; mouse_event(2, 0, 0, 0, UIntPtr.Zero); return; }
        }
        if (Hit(LB)) PortWin.TabStep(-1); else if (Hit(RB)) PortWin.TabStep(1);
    }
    static float lastT, movedAt = -1f; static int clickAt = -1;
    static void Move(int x, int y) { movedAt = Time.realtimeSinceStartup; PortDisplay.PT o = PortDisplay.Origin(); SetCursorPos(Mathf.Clamp(x, o.X + 1, o.X + Screen.width - 2), Mathf.Clamp(y, o.Y + 1, o.Y + Screen.height - 2)); }
    static void MoveVirtual(Vector2 v) { PortDisplay.PT o = PortDisplay.Origin(); Move(o.X + Mathf.RoundToInt(v.x * Screen.width / PortView.VW()), o.Y + Screen.height - Mathf.RoundToInt(v.y * Screen.height / PortView.VH())); }
    public static readonly FieldInfo fGroups = typeof(GuiMgr).GetField("htGroup", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    static List<Vector2> Buttons(out string s)
    {
        List<Vector2> o = new List<Vector2>(); GuiMgr m = GuiMgr.instance; s = "";
        if (m.isModalActive && m.modalGroup != null) { s = "modal"; Add(o, m.modalGroup); return o; }
        foreach (KeyValuePair<string, GuiElementGroup> g in (Dictionary<string, GuiElementGroup>)fGroups.GetValue(m)) if (g.Value != null && !g.Value.isHidden) { int n = o.Count; Add(o, g.Value); if (o.Count > n) s += g.Key + ";"; }
        return o;
    }
    static void Add(List<Vector2> o, GuiElementGroup g)
    {
        foreach (GuiElement2D e in g.list) if (e != null && e.isButton && !e.hidden && e.m_Rect != null && e.m_Rect.width > 4 && e.m_Rect.width < PortView.VW() * 0.8f)
            { Vector2 c = new Vector2(e.m_Rect.left + e.m_Rect.width * 0.5f, e.m_Rect.bottom + e.m_Rect.height * 0.5f); if (c.x > 0 && c.y > 0 && c.x < PortView.VW() && c.y < PortView.VH()) o.Add(c); }
    }
    static void Snap(int dx, int dy)
    {
        string s; Vector2 at = PortView.Mouse(), dir = new Vector2(dx, dy), best = at; float score = 1e9f;
        foreach (Vector2 b in Buttons(out s)) { Vector2 r = b - at; float along = dx != 0 ? r.x * dx : r.y * dy, side = Mathf.Abs(dx != 0 ? r.y : r.x); if (along < 6f) continue; float k = along + side * 2.5f; if (k < score) { score = k; best = b; } }
        if (score < 1e9f) MoveVirtual(best);
    }
    // Dialog, konfirmasi, atau menu baru muncul: taruh kursor di tombol teratas supaya A langsung bisa dipakai.
    static bool AutoFocus()
    {
        string s; List<Vector2> l = Buttons(out s); if (s == sig) return false; sig = s; if (l.Count == 0 || l.Count > 12) return false;
        Vector2 best = l[0]; foreach (Vector2 b in l) if (b.y > best.y + 4f || (Mathf.Abs(b.y - best.y) <= 4f && b.x < best.x)) best = b; MoveVirtual(best); return true;
    }
}

public static class PortDisplay
{
    [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct RC { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct MI { public int size; public RC mon, work; public uint flags; }
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint t, EnumProc p, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, [Out] char[] s, int n);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref PT p);
    [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h, int i);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int c, uint f);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(IntPtr m, ref MI i);
    static IntPtr hwnd;
    static bool Find(IntPtr h, IntPtr l) { char[] c = new char[64]; int n = GetClassNameW(h, c, 64); if (new string(c, 0, n) == "UnityWndClass") { hwnd = h; return false; } return true; }
    public static IntPtr Window() { if (hwnd == IntPtr.Zero) EnumThreadWindows(GetCurrentThreadId(), new EnumProc(Find), IntPtr.Zero); return hwnd; }
    public static bool Focused() { uint p; GetWindowThreadProcessId(GetForegroundWindow(), out p); return p == GetCurrentProcessId(); }
    public static PT Origin() { PT p = new PT(); ClientToScreen(Window(), ref p); return p; }
    static RC Monitor() { MI m = new MI(); m.size = Marshal.SizeOf(typeof(MI)); GetMonitorInfoW(MonitorFromWindow(Window(), 2), ref m); return m.mon; }
    public static void Size(out int w, out int h) { RC r = Monitor(); w = r.R - r.L; h = r.B - r.T; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n);
    // Player Unity 4.0.1f2 punya opsi resmi -popupwindow (jendela tanpa bingkai). Opsi itu hanya satu flag bool, dan style jendela dihitung ulang dari flag itu
    // tiap ukuran berubah. Flag diisi dari sini supaya bisa diganti saat game jalan. Instruksi "mov byte ptr [flag], 1" (C6 05 addr 01) dicek dulu.
    static bool Popup(bool on)
    {
        long c = GetModuleHandleW(null).ToInt64() + 0x260BB1; IntPtr q = new IntPtr(c);
        if (Marshal.ReadByte(q) != 0xC6 || Marshal.ReadByte(q, 1) != 0x05 || Marshal.ReadByte(q, 6) != 1) { Debug.LogWarning("Borderless: player tidak dikenal"); return false; }
        Marshal.WriteByte(new IntPtr(Marshal.ReadInt32(q, 2)), (byte)(on ? 1 : 0)); return true;
    }
    public static void Borderless()
    {
        IntPtr h = Window(); if (h == IntPtr.Zero) { Debug.LogWarning("Borderless: jendela tidak ditemukan"); return; }
        if (!Popup(true)) return; RC r = Monitor(); SetWindowPos(h, IntPtr.Zero, r.L, r.T, r.R - r.L - 8, r.B - r.T - 8, 0x0020 | 0x0040); SetWindowPos(h, IntPtr.Zero, r.L, r.T, r.R - r.L, r.B - r.T, 0x0020 | 0x0040);
    }
    public static bool IsBorderless() { return (GetWindowLongW(Window(), -16) & 0xC00000) == 0; }
    public static void Restore() { IntPtr h = Window(); if (h == IntPtr.Zero || !Popup(false)) return; if (IsBorderless() && !Screen.fullScreen) SetWindowPos(h, IntPtr.Zero, 80, 60, Mathf.Max(640, PortWin.W - 8), Mathf.Max(480, PortWin.H - 8), 0x0020); }
}
