// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Fitur Tahap 1: jembatan save aman, jarak pandang, FOV, batas FPS, dan Unstick.
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using UnityEngine;

public static class PortSave
{
    static bool checkedDir;
    public static void Recover()
    {
        if (checkedDir) return; checkedDir = true;
        // Panggilan pertama terjadi di GuiMgr.Awake, sebelum FileMgr mengisi docPath.
        string d = string.IsNullOrEmpty(FileMgr.docPath) ? Path.Combine(Application.dataPath, "Documents") : FileMgr.docPath;
        try { if (Directory.Exists(d) && Directory.GetFiles(d, "*.commit").Length > 0) Debug.Log("Save terputus ditemukan, diselesaikan: " + d); PortSaveCore.Recover(d); } catch (Exception e) { checkedDir = false; Debug.LogWarning("Pemulihan save gagal: " + e.Message); }
    }
    // Pengganti FileMgr.saveMemoryStream. Error tetap dilempar: pindah zona membaca autosave ini, jadi tidak boleh lanjut memakai data lama.
    public static void Write(MemoryStream ms, string name)
    {
        try { PortSaveCore.Write(FileMgr.docPath, name, ms.ToArray()); }
        catch (Exception e) { PortMenu.Toast(PortLang.P("SAVE FAILED: ", "GAGAL MENYIMPAN: ") + e.Message); Debug.LogWarning("Save gagal: " + e); throw; }
    }
}

public static class PortScene
{
    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static FieldInfo F(Type t, string n) { FieldInfo f = t.GetField(n, BF); if (f == null) throw new MissingFieldException(t.Name, n); return f; }
    static readonly FieldInfo fCur = F(typeof(ZoneInfo), "currentCamSettings"), fDefault = F(typeof(ZoneInfo), "camSettingsDefault"), fActor = F(typeof(ZoneInfo), "camActorModelTerrainObject"),
        fText = F(typeof(ZoneInfo), "camGUIText"), fSky = F(typeof(ZoneInfo), "camSky"), fFall = F(typeof(ActorPlayer), "fallStart");
    static readonly MethodInfo mTile = typeof(DynamicTerrain).GetMethod("doTileUpdate", BF);
    public static float View = 2f, Fov = 0f; public static int Cap = 0;      // Cap 0 = tanpa batas
    static ZoneInfo zone; static float lastFar; static float[] cullBase, cullSet; static float cullK;
    static readonly Dictionary<Camera, float> fovBase = new Dictionary<Camera, float>();

    public static void Tick()
    {
        StateMgr s = StateMgr.instance; ZoneInfo z = s != null ? s.getZoneInfo() : null; Camera main = Camera.main;
        if (z == null || main == null) { if (zone != null) Reset(null); return; }
        if (z != zone) Reset(z);
        CameraSettings c = (CameraSettings)fCur.GetValue(z); if (c == null) return;
        Camera actor = (Camera)fActor.GetValue(z), text = (Camera)fText.GetValue(z);
        // Hanya setelan normal zona. Di bawah air dan saat cuaca, pandangan pendek memang disengaja.
        float k = c == fDefault.GetValue(z) ? View : 1f, far = main.farClipPlane, want = c.farClip * k;
        if (far != want && (far == c.farClip || far == lastFar))      // nilai lain = kamera sedang dipakai cutscene
        {
            main.farClipPlane = want; if (actor != null) actor.farClipPlane = want; if (text != null) text.farClipPlane = want;
            if (c.enableFog) RenderSettings.fogDensity = c.fogValue / k; lastFar = want;
            foreach (UnityEngine.Object t in UnityEngine.Object.FindObjectsOfType(typeof(DynamicTerrain))) try { mTile.Invoke(t, null); } catch (TargetInvocationException) { }     // terrain belum siap; ia memperbarui diri saat pemain bergerak
        }
        if (actor != null)
        {
            float[] now = actor.layerCullDistances; bool mine = cullSet != null; for (int i = 0; mine && i < now.Length; i++) mine = now[i] == cullSet[i];
            if (!mine) { cullBase = now; cullK = 0; }
            if (cullK != k) { cullK = k; cullSet = new float[cullBase.Length]; for (int i = 0; i < cullSet.Length; i++) cullSet[i] = cullBase[i] * k; actor.layerCullDistances = cullSet; }
        }
        float add = s.cutSceneActive ? 0f : Fov; SetFov(main, add); SetFov(actor, add); SetFov(text, add); SetFov((Camera)fSky.GetValue(z), add);
        Trail(s);
    }
    static void Reset(ZoneInfo z) { zone = z; lastFar = -1f; cullBase = cullSet = null; fovBase.Clear(); trail.Clear(); }
    static void SetFov(Camera c, float add)
    {
        if (c == null || c.orthographic) return; float b; if (!fovBase.TryGetValue(c, out b)) fovBase[c] = b = c.fieldOfView;
        float w = Mathf.Min(b + add, 100f); if (c.fieldOfView != w) c.fieldOfView = w;
    }

    // Jejak titik pijak terakhir untuk Unstick.
    static readonly List<Vector3> trail = new List<Vector3>(); static float airAt; static Vector3 lastPos;
    static void Trail(StateMgr s)
    {
        ActorPlayer p = s.player; if (p == null) return; Vector3 v = p.transform.position; bool jump = (v - lastPos).sqrMagnitude > 4f; lastPos = v;      // sesudah teleport, nilai grounded masih milik posisi lama
        if (jump || !PortWin.Playing || p.isDead || !p.grounded || p.ridable != null || p.climbable != null || p.moveState == ActorBase.STATE_SWIMMING) { airAt = Time.time; return; }
        if (Time.time - airAt < 0.3f) return;      // hanya pijakan yang bertahan; tersentuh sesaat atau di dalam air tidak dihitung
        if (trail.Count > 0 && (trail[trail.Count - 1] - v).sqrMagnitude < 4f) return;
        trail.Add(v); if (trail.Count > 60) trail.RemoveAt(0);
    }
    public static void Unstick()
    {
        StateMgr s = StateMgr.instance; ActorPlayer p = s != null ? s.player : null; if (p == null || p.isDead || s.cutSceneActive) return;
        if (p.ridable != null) { PortMenu.Toast(PortLang.P("Dismount first, then unstick.", "Turun dulu dari tunggangan.")); return; }
        Vector3 at = p.transform.position, to = at; bool ok = false;
        while (!ok && trail.Count > 0) { to = trail[trail.Count - 1]; trail.RemoveAt(trail.Count - 1); ok = (to - at).sqrMagnitude > 9f; }     // tekan lagi = mundur lebih jauh
        if (!ok)      // baru dimuat dari save, belum ada jejak: pintu zona terdekat
        {
            float best = float.MaxValue; foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ZoneEntrance)))
            { Vector3 e = ((Component)o).transform.position; float d = (e - at).sqrMagnitude; if (d < best) { best = d; to = e + Vector3.up; ok = true; } }
        }
        if (!ok) { PortMenu.Toast(PortLang.P("No safe spot found here.", "Tidak ada tempat aman di sini.")); return; }
        p.transform.position = to + Vector3.up * 0.2f; p.currentVerticalSpeed = 0f; fFall.SetValue(p, ActorPlayer.NOT_FALLING);      // tanpa damage jatuh
        PortMenu.Toast(PortLang.P("Moved back. Press again to go further back.", "Dimundurkan. Tekan lagi untuk mundur lebih jauh.")); Debug.Log("Unstick " + at + " -> " + to + " sisa jejak " + trail.Count);
    }

    // Batas FPS. Bila refresh rate kelipatan bulatnya, dipakai VSync interval 2 supaya tetap tanpa tearing.
    public static void Frame(bool vsync)
    {
        int v = vsync ? 1 : 0, t = -1;
        if (Cap > 0) { int hz = Screen.currentResolution.refreshRate; if (vsync && hz > 0 && Mathf.Abs(hz - Cap) <= 1) v = 1; else if (vsync && hz > 0 && Mathf.Abs(hz - 2 * Cap) <= 2) v = 2; else if (!vsync || hz <= 0 || hz > Cap) { v = 0; t = Cap; } }
        if (QualitySettings.vSyncCount != v) QualitySettings.vSyncCount = v; if (Application.targetFrameRate != t) Application.targetFrameRate = t;
    }
}

// Dua pintu kamar di istana (Oliver, Zerah) menunjuk scene yang tidak pernah ada di Aralon 4.53; aslinya pemuat zona mengulang tanpa henti.
// Posisi tibanya sama persis dengan PalaceBedroom, jadi keduanya diarahkan ke sana. Pintu lain tanpa scene ditolak, bukan mengunci game.
public static class PortDoor
{
    public static bool Block(ZoneEntrance z)
    {
        if (z == null || z.isTemplateExit || string.IsNullOrEmpty(z.targetZoneId) || Application.CanStreamedLevelBeLoaded(z.targetZoneId)) return false;
        if (z.targetZoneId.StartsWith("PalaceBedroom")) { z.targetZoneId = "PalaceBedroom"; return false; }
        Debug.LogWarning("PortDoor: scene tidak ada: " + z.targetZoneId); StateMgr.instance.getGuiOverlayGame().guiMessageGame.ShowMessage(PortLang.P("This door is sealed.", "Pintu ini tertutup rapat.")); return true;
    }
}
