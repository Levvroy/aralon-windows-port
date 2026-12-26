#!/usr/bin/env python3
"""apkport: bantu port game Unity 4.x (backend Mono) dari APK/OBB ke Windows player.

  inspect   laporan engine, backend, asset, shader, API Android
  data      gabung APK+OBB, ganti target platform, konversi texture/audio
  patch     patch IL kecil dengan verifikasi byte (lihat patches/*.json)
  refs      cek semua referensi type/member terhadap folder Managed Windows
  assemble  gabungkan data dengan Windows player shell
  check     validasi struktur hasil akhir
"""
import argparse, collections, hashlib, json, os, pathlib, re, shutil, struct, sys, zipfile

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from serialized import SerializedFile, Unsupported, ANDROID, WIN32, read_string  # noqa: E402

DATA = "assets/bin/Data/"
TEXTURE, SHADER, AUDIO, PLAYER_SETTINGS, BUILD_SETTINGS = 28, 48, 83, 129, 141


def die(msg):
    sys.exit("STOP: " + msg)


def sha(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def read_data(archives):
    """{path relatif Data: bytes}, bagian .splitN sudah digabung. APK diberikan terakhir supaya menang."""
    files = {}
    for a in archives:
        with zipfile.ZipFile(a) as z:
            for n in z.namelist():
                if n.startswith(DATA) and not n.endswith("/"):
                    rel = n[len(DATA):]
                    if ".." in rel.split("/") or rel.startswith("/") or "\\" in rel or ":" in rel:
                        die(f"path mencurigakan di arsip: {n}")
                    files[rel] = z.read(n)
    groups = collections.defaultdict(dict)
    for n in list(files):
        m = re.fullmatch(r"(.+)\.split(\d+)", n)
        if m:
            groups[m[1]][int(m[2])] = files.pop(n)
    for base, parts in groups.items():
        if sorted(parts) != list(range(len(parts))):
            die(f"split {base} tidak lengkap: {sorted(parts)}")
        files[base] = b"".join(parts[i] for i in range(len(parts)))
    return files


def is_asset(n):
    return "/" not in n and not n.endswith((".resS", ".xml", ".png")) and n != "PlayerConnectionConfigFile"


def cmd_inspect(a):
    with zipfile.ZipFile(a.apk) as z:
        names = z.namelist()
    if any(n.endswith("libil2cpp.so") for n in names):
        die("backend IL2CPP. Toolkit ini khusus Mono; lihat references/routes.md")
    if not any(n.startswith(DATA + "Managed/") for n in names):
        die("tidak ada assets/bin/Data/Managed, sepertinya bukan Unity Mono")
    files = read_data(([a.obb] if a.obb else []) + [a.apk])
    vers, cls, tex, aud, sh = (collections.Counter() for _ in range(5))
    bad, gles, missing = [], [], collections.Counter()
    for n, b in sorted(files.items()):
        if not is_asset(n):
            continue
        try:
            f = SerializedFile(b)
        except Unsupported as x:
            bad.append(f"{n}: {x}")
            continue
        vers[f"{f.unity_version} platform={f.platform}"] += 1
        for e in f.externals:
            if e not in files and e.split("/")[-1] not in files:
                missing[e] += 1
        for o in f.objects:
            cls[o["cls"]] += 1
            if o["cls"] not in (TEXTURE, SHADER, AUDIO):
                continue
            r = f.data(o)
            name, i = read_string(r, 0)
            if o["cls"] == TEXTURE:
                tex[struct.unpack_from("<i", r, i + 12)[0]] += 1
            elif o["cls"] == AUDIO:
                aud[f"type={struct.unpack_from('<i', r, i + 4)[0]} stream={struct.unpack_from('<i', r, i + 12)[0]}"] += 1
            elif n != "unity default resources":
                src = read_string(r, i)[0].decode("utf8", "replace")
                kind = "programmable" if "SubProgram" in src else "fixed-function"
                sh[kind] += 1
                if kind == "programmable":
                    q = re.search(r'Shader "([^"]+)"', src)
                    fb = re.search(r'Fallback "([^"]+)"', src, re.I)
                    gles.append({"file": n, "shader": q and q[1], "fallback": fb and fb[1]})
    rep = {"apk_sha256": sha(a.apk), "obb_sha256": sha(a.obb) if a.obb else None,
           "native_libs": [n for n in names if n.endswith(".so")],
           "assemblies": sorted(n for n in files if n.startswith("Managed/")),
           "unity": vers, "unreadable": bad, "missing_externals": missing,
           "object_classes": dict(cls.most_common()), "texture_formats": tex, "audio": aud,
           "game_shaders": sh, "game_shaders_gles_only": gles}
    print(json.dumps(rep, indent=1, ensure_ascii=False))


def cmd_data(a):
    from convert import texture, audio
    out = pathlib.Path(a.out)
    if out.exists() and any(out.iterdir()):
        die(f"{out} tidak kosong")
    if a.audio == "ogg" and not shutil.which("ffmpeg"):
        die("ffmpeg tidak ada di PATH (atau pakai --audio keep)")
    out.mkdir(parents=True, exist_ok=True)
    files = read_data(([a.obb] if a.obb else []) + [a.apk])
    log, grew, errors = collections.Counter(), 0, []
    for n, b in sorted(files.items()):
        if n == "unity default resources" or n.startswith("Managed/") or n in ("settings.xml", "splash.png", "PlayerConnectionConfigFile"):
            log["dilewati (engine/Managed/Android)"] += 1
            continue
        if n.endswith(".resS"):
            if not (out / n).exists():
                (out / n).write_bytes(b)
            continue
        f = SerializedFile(b)
        if f.platform != ANDROID:
            die(f"{n}: platform {f.platform}, bukan Android")
        if f.save() != b:
            die(f"{n}: round-trip tidak identik, jangan lanjut")
        rep = {}
        for o in f.objects:
            try:
                if o["cls"] == TEXTURE:
                    new, old, nf = texture(f.data(o))
                    if new:
                        rep[o["path_id"]] = new
                        grew += len(new) - o["size"]
                        log[f"texture {old}->{nf}"] += 1
                elif o["cls"] == AUDIO and a.audio == "ogg":
                    new, ress = audio(f.data(o), files.get(n + ".resS"))
                    if new:
                        rep[o["path_id"]] = new
                        log["audio mp3->ogg"] += 1
                    if ress:
                        (out / (n + ".resS")).write_bytes(ress)
            except ValueError as x:
                errors.append(f"{n}#{o['path_id']}: {x}")
        nb = f.save(platform=WIN32, replace=rep)
        g = SerializedFile(nb)
        for o, q in zip(f.objects, g.objects):
            if g.data(q) != rep.get(o["path_id"], f.data(o)):
                die(f"{n}: verifikasi objek {o['path_id']} gagal")
        (out / n).write_bytes(nb)
        log["file asset"] += 1
    print(json.dumps({"log": log, "texture_tambah_MB": round(grew / 1e6, 1), "errors": errors}, indent=1))
    if errors:
        sys.exit(1)


def _method_offset(pe, cls, meth):
    hit = []
    for t in pe.net.mdtables.TypeDef.rows:
        if str(t.TypeName) == cls:
            hit += [m.row for m in t.MethodList if str(m.row.Name) == meth]
    if len(hit) != 1:
        die(f"{cls}::{meth} ditemukan {len(hit)} kali")
    return pe.get_offset_from_rva(hit[0].Rva)


def cmd_patch(a):
    import dnfile
    spec = json.loads(pathlib.Path(a.spec).read_text(encoding="utf8"))
    src = pathlib.Path(a.dll)
    blob = bytearray(src.read_bytes())
    if hashlib.sha256(blob).hexdigest() != spec["sha256"]:
        die("hash DLL tidak cocok dengan spec, offset dan byte harus dianalisis ulang")
    pe = dnfile.dnPE(data=bytes(blob))
    for p in spec["patches"]:
        o = _method_offset(pe, p["class"], p["method"])
        size = 1 if blob[o] & 3 == 2 else struct.unpack_from("<H", blob, o)[0] >> 12 << 2
        o += size + p["il_offset"]
        old, new = bytes.fromhex(p["old"]), bytes.fromhex(p["new"])
        if len(old) != len(new) or blob[o:o + len(old)] != old:
            die(f"{p['class']}::{p['method']}: byte asli {blob[o:o + len(old)].hex()} != {old.hex()}")
        blob[o:o + len(old)] = new
        print("OK", p["class"] + "::" + p["method"], "-", p["why"])
    dst = pathlib.Path(a.out)
    if dst.resolve() == src.resolve():
        die("jangan timpa DLL asli")
    dst.parent.mkdir(parents=True, exist_ok=True)
    dst.write_bytes(blob)
    print("ditulis", dst, hashlib.sha256(blob).hexdigest())


def _index(path):
    import dnfile
    md = dnfile.dnPE(str(path)).net.mdtables
    outer = {id(r.NestedClass.row): r.EnclosingClass.row for r in (md.NestedClass or [])}

    def full(t):
        n, up = str(t.TypeName), outer.get(id(t))
        return full(up) + "/" + n if up is not None else (str(t.TypeNamespace) + "." if str(t.TypeNamespace) else "") + n
    types = {}
    for t in md.TypeDef.rows:
        base = t.Extends.row if t.Extends else None
        types[full(t)] = ({str(m.row.Name) for m in t.MethodList if m.row} | {str(f.row.Name) for f in t.FieldList if f.row},
                          _refname(base)[1] if base is not None else None)
    fwd = {(str(e.TypeNamespace) + "." if str(e.TypeNamespace) else "") + str(e.TypeName) for e in (md.ExportedType or [])}
    return md, types, fwd


def _refname(t):
    """(assembly | None, nama lengkap) untuk TypeRef/TypeDef; TypeSpec -> (None, None)"""
    if not hasattr(t, "TypeName"):
        return None, None
    n = (str(t.TypeNamespace) + "." if str(t.TypeNamespace) else "") + str(t.TypeName)
    scope = getattr(t, "ResolutionScope", None)
    row = scope.row if scope else None
    if row is not None and hasattr(row, "TypeName"):
        asm, up = _refname(row)
        return asm, up + "/" + n
    return (str(row.Name) if row is not None else None), n


def cmd_refs(a):
    man = pathlib.Path(a.managed)
    lib, miss = {}, set()

    def get(asm):
        if asm not in lib:
            p = man / (asm + ".dll")
            if not p.exists():
                p = pathlib.Path(a.game) / (asm + ".dll")
                if not p.exists() or not asm.startswith(tuple(a.own)):
                    p = None
            lib[asm] = _index(p) if p else None
            if p is None:
                miss.add(f"assembly {asm}.dll tidak ada")
        return lib[asm]

    def has(name, member):
        seen = set()
        while name and name not in seen:
            seen.add(name)
            hit = next((x[1][name] for x in lib.values() if x and name in x[1]), None)
            if hit is None:
                return None
            if member in hit[0]:
                return True
            name = hit[1]
        return False
    checked = unsure = 0
    for asm in ("mscorlib",):
        get(asm)
    dlls = [p for p in pathlib.Path(a.game).glob("*.dll") if p.stem.startswith(tuple(a.own))]
    if not dlls:
        die("tidak ada assembly game yang cocok dengan --own")
    for p in dlls:
        md, _, _ = _index(p)
        for r in (md.AssemblyRef or []):
            get(str(r.Name))
        for t in (md.TypeRef or []):
            asm, n = _refname(t)
            if asm and lib.get(asm) and n not in lib[asm][1] and n not in lib[asm][2]:
                miss.add(f"{p.name}: type [{asm}]{n}")
        for m in (md.MemberRef or []):
            c = m.Class.row if m.Class else None
            asm, n = _refname(c) if c is not None else (None, None)
            if n is None:
                unsure += 1
                continue
            checked += 1
            if has(n, str(m.Name)) is False:
                miss.add(f"{p.name}: member [{asm}]{n}::{m.Name}")
    print(json.dumps({"dll": [p.name for p in dlls], "member_dicek": checked,
                      "generic_tidak_dicek": unsure, "hilang": sorted(miss)}, indent=1))
    sys.exit(1 if miss else 0)


def _shell(shell):
    shell = pathlib.Path(shell)
    exes = [p for p in shell.glob("*.exe") if (shell / (p.stem + "_Data") / "mainData").exists()]
    if len(exes) != 1:
        die("folder shell harus berisi tepat satu <Nama>.exe + <Nama>_Data/mainData (Unity 4.0.x)")
    return exes[0], shell / (exes[0].stem + "_Data")


def cmd_assemble(a):
    exe, sdata = _shell(a.shell)
    data, out = pathlib.Path(a.data), pathlib.Path(a.out)
    if out.exists() and any(out.iterdir()):
        die(f"{out} tidak kosong")
    sm = SerializedFile((sdata / "mainData").read_bytes())
    gm = SerializedFile((data / "mainData").read_bytes())
    if sm.unity_version != gm.unity_version:
        die(f"versi shell {sm.unity_version} != data {gm.unity_version}")
    if sm.platform != WIN32:
        die(f"shell bukan Windows x86 (platform {sm.platform})")
    dst = out / (a.name + "_Data")
    shutil.copytree(data, dst)
    shutil.copy2(exe, out / (a.name + ".exe"))
    for p in exe.parent.iterdir():
        if p.is_file() and p != exe and p.suffix.lower() == ".dll":
            shutil.copy2(p, out / p.name)
    for d in ("Mono", "Resources", "Managed"):
        if (sdata / d).exists():
            shutil.copytree(sdata / d, dst / d)
    if not (dst / "Resources" / "unity default resources").exists():
        die("shell tidak punya Resources/unity default resources")
    for p in list((dst / "Managed").glob("Assembly-*.dll")):
        p.unlink()
    for p in pathlib.Path(a.game).glob("*.dll"):
        if p.stem.startswith(tuple(a.own)):
            shutil.copy2(p, dst / "Managed" / p.name)
    if not a.keep_player_settings:
        s = [o for o in sm.objects if o["cls"] == PLAYER_SETTINGS]
        g = [o for o in gm.objects if o["cls"] == PLAYER_SETTINGS]
        if len(s) != 1 or len(g) != 1:
            die("PlayerSettings tidak ditemukan")
        (dst / "mainData").write_bytes(gm.save(replace={g[0]["path_id"]: sm.data(s[0])}))
        print("PlayerSettings diambil dari shell")
    (dst / "Documents").mkdir(exist_ok=True)
    print("OK", out / (a.name + ".exe"))


def cmd_check(a):
    out = pathlib.Path(a.out)
    exe, d = _shell(out)
    err, n = [], 0
    have = {p.name for p in d.iterdir()} | {p.name for p in (d / "Resources").iterdir()}
    for p in sorted(d.iterdir()):
        if not p.is_file() or p.suffix == ".resS" or p.suffix in (".ini", ".txt", ".info", ".bmp", ".png"):
            continue
        try:
            f = SerializedFile(p.read_bytes())
        except Unsupported as x:
            err.append(f"{p.name}: {x}")
            continue
        n += 1
        if f.platform != WIN32:
            err.append(f"{p.name}: platform {f.platform}")
        err += [f"{p.name}: external hilang {e}" for e in f.externals if e.split("/")[-1] not in have]
    md = SerializedFile((d / "mainData").read_bytes())
    scenes = struct.unpack_from("<i", next(md.data(o) for o in md.objects if o["cls"] == BUILD_SETTINGS))[0]
    err += [f"scene hilang: level{i}" for i in range(scenes - 1) if not (d / f"level{i}").exists()]
    b = exe.read_bytes()
    pe = struct.unpack_from("<I", b, 0x3C)[0]
    if b[:2] != b"MZ" or b[pe:pe + 4] != b"PE\0\0":
        err.append("exe bukan PE")
    elif struct.unpack_from("<H", b, pe + 4)[0] != 0x14C:
        err.append("exe bukan x86 32-bit")
    print(json.dumps({"asset_valid": n, "scene": scenes, "errors": err[:50], "catatan": "lolos check != game jalan; tetap uji di Windows"}, indent=1))
    sys.exit(1 if err else 0)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    s = p.add_subparsers(dest="cmd", required=True)
    own = ["Assembly-", "P31RestKit"]

    def add(name, fn, *args):
        q = s.add_parser(name)
        q.set_defaults(fn=fn)
        for x, kw in args:
            q.add_argument(x, **kw)
    R = {"required": True}
    add("inspect", cmd_inspect, ("--apk", R), ("--obb", {}))
    add("data", cmd_data, ("--apk", R), ("--obb", {}), ("--out", R), ("--audio", {"choices": ["ogg", "keep"], "default": "ogg"}))
    add("patch", cmd_patch, ("--dll", R), ("--spec", R), ("--out", R))
    add("refs", cmd_refs, ("--game", R), ("--managed", R), ("--own", {"nargs": "+", "default": own}))
    add("assemble", cmd_assemble, ("--shell", R), ("--data", R), ("--game", R), ("--out", R), ("--name", R),
        ("--own", {"nargs": "+", "default": own}), ("--keep-player-settings", {"action": "store_true"}))
    add("check", cmd_check, ("--out", R))
    a = p.parse_args()
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    a.fn(a)


if __name__ == "__main__":
    main()
