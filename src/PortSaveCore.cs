// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy
// Penyimpanan aman. Satu save = pasangan <slot>_world.bin + <slot>_player.bin, jadi keduanya harus berganti bersama.
// Urutan: tulis kedua .tmp (di-flush dan dibaca ulang) -> tulis jurnal <slot>.commit -> ganti kedua file -> hapus jurnal.
// Proses mati sebelum jurnal ada: save lama utuh. Mati sesudahnya: Recover menyelesaikan penggantian.
using System; using System.IO; using System.Runtime.InteropServices; using System.Threading;
public static class PortSaveCore
{
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool MoveFileExW(string a, string b, uint f);
    [DllImport("kernel32", SetLastError = true)] static extern bool FlushFileBuffers(IntPtr h);
    static readonly string[] Part = { "_world.bin", "_player.bin" };
    static string slot; static int have;      // separuh pasangan yang sudah ditulis
    public static Action<string> Probe;       // hanya diisi program uji
    static void At(string s) { if (Probe != null) Probe(s); }

    // true = save sudah lengkap di disk; false = baru separuh pasangan.
    public static bool Write(string dir, string name, byte[] data)
    {
        int p = name.EndsWith(Part[0]) ? 0 : name.EndsWith(Part[1]) ? 1 : -1; if (p < 0) throw new ArgumentException("nama save tidak dikenal: " + name);
        string s = name.Substring(0, name.Length - Part[p].Length);
        if (s != slot || (have & (1 << p)) != 0) { slot = null; have = 0; Recover(dir); slot = s; }
        try { WriteNew(Path.Combine(dir, name + ".tmp"), data); } catch { slot = null; have = 0; throw; }
        At("tmp" + p); have |= 1 << p; if (have != 3) return false;
        slot = null; have = 0;
        WriteNew(Path.Combine(dir, s + ".commit"), new byte[] { (byte)'o', (byte)'k' }); At("jurnal");
        Apply(dir, s); return true;
    }
    public static void Recover(string dir)
    {
        if (slot != null || !Directory.Exists(dir)) return;
        foreach (string c in Directory.GetFiles(dir, "*.commit"))
        { if (new FileInfo(c).Length == 2) Apply(dir, Path.GetFileNameWithoutExtension(c)); else File.Delete(c); }
        foreach (string t in Directory.GetFiles(dir, "*.bin.tmp")) File.Delete(t);
    }
    static void Apply(string dir, string s)
    {
        for (int i = 0; i < 2; i++) { string f = Path.Combine(dir, s + Part[i]); if (File.Exists(f + ".tmp")) Move(f + ".tmp", f); At("ganti" + i); }
        File.Delete(Path.Combine(dir, s + ".commit")); At("selesai");
    }
    static void Move(string a, string b)
    {
        for (int i = 0; ; i++)      // antivirus atau sinkron cloud bisa memegang file sesaat
        {
            if (MoveFileExW(a, b, 1 | 8)) return; int e = Marshal.GetLastWin32Error();
            if (i >= 20) throw new IOException("gagal mengganti " + Path.GetFileName(b) + ", kode Windows " + e); Thread.Sleep(25);
        }
    }
    static void WriteNew(string f, byte[] d)
    {
        using (FileStream o = new FileStream(f, FileMode.Create, FileAccess.Write, FileShare.None))
        { o.Write(d, 0, d.Length); o.Flush(); if (!FlushFileBuffers(o.Handle)) throw new IOException("flush gagal, kode Windows " + Marshal.GetLastWin32Error()); }
        byte[] r = File.ReadAllBytes(f); bool ok = r.Length == d.Length; for (int i = 0; ok && i < d.Length; i++) ok = r[i] == d[i];
        if (!ok) throw new IOException("isi " + Path.GetFileName(f) + " tidak sama setelah ditulis");
    }
}
