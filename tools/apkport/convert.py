"""Konversi isi objek: texture mobile dan AudioClip MP3 (layout Unity 4.0)."""
import struct
import subprocess
from serialized import read_string, pad4

ALPHA8, RGB24, RGBA32, ARGB32, RGB565, DXT1, DXT5 = 1, 3, 4, 5, 7, 10, 12
RGBA4444, PVRTC_RGBA4, ETC1 = 13, 33, 34
DESKTOP_OK = {ALPHA8, RGB24, RGBA32, ARGB32, RGB565, DXT1, DXT5}
MPEG, OGG, WAV = 13, 14, 20


def _mip_dims(w, h, mips):
    while True:
        yield w, h
        if not mips or (w == 1 and h == 1):
            return
        w, h = max(1, w // 2), max(1, h // 2)


def _bgra_to(b, channels):
    out = bytearray(len(b) // 4 * channels)
    out[0::channels], out[1::channels], out[2::channels] = b[2::4], b[1::4], b[0::4]
    if channels == 4:
        out[3::4] = b[3::4]
    return bytes(out)


def _rgba4444(b):
    lo, hi = b[0::2], b[1::2]
    up = bytes((x >> 4) * 17 for x in range(256))
    dn = bytes((x & 15) * 17 for x in range(256))
    out = bytearray(len(b) * 2)
    out[0::4], out[1::4] = hi.translate(up), hi.translate(dn)
    out[2::4], out[3::4] = lo.translate(up), lo.translate(dn)
    return bytes(out)


def texture(raw):
    """return (raw_baru | None, format_lama, format_baru)"""
    name, i = read_string(raw, 0)
    w, h, csize, fmt = struct.unpack_from("<4i", raw, i)
    mips = raw[i + 16] != 0
    count, _dim = struct.unpack_from("<2i", raw, i + 20)
    size = struct.unpack_from("<i", raw, i + 52)[0]
    body = raw[i + 56:i + 56 + size]
    if fmt in DESKTOP_OK or size == 0:
        return None, fmt, fmt
    if size != csize * count:
        raise ValueError(f"{name!r}: ukuran data {size} != {csize}*{count}")
    if fmt == RGBA4444:
        new, nfmt = _rgba4444(body), RGBA32
    elif fmt in (ETC1, PVRTC_RGBA4):
        import texture2ddecoder as t2d
        nfmt = RGB24 if fmt == ETC1 else RGBA32
        parts, p = [], 0
        for _ in range(count):
            for mw, mh in _mip_dims(w, h, mips):
                if fmt == ETC1:
                    n = max(1, (mw + 3) // 4) * max(1, (mh + 3) // 4) * 8
                    px = t2d.decode_etc1(body[p:p + n], mw, mh)
                else:
                    n = max(mw, 8) * max(mh, 8) // 2
                    dw, dh = max(mw, 8), max(mh, 8)
                    full = t2d.decode_pvrtc(body[p:p + n], dw, dh, False)
                    px = b"".join(full[y * dw * 4:y * dw * 4 + mw * 4] for y in range(mh))
                parts.append(_bgra_to(px, 3 if nfmt == RGB24 else 4))
                p += n
        if p != size:
            raise ValueError(f"{name!r}: mip chain {p} byte, data {size} byte")
        new = b"".join(parts)
    else:
        raise ValueError(f"{name!r}: TextureFormat {fmt} belum didukung")
    head = bytearray(raw[:i + 56])
    struct.pack_into("<2i", head, i + 8, len(new) // count, nfmt)
    struct.pack_into("<i", head, i + 52, len(new))
    return bytes(head) + pad4(new), fmt, nfmt


def _to_ogg(mp3):
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", "pipe:0", "-vn", "-map_metadata", "-1",
                        "-c:a", "libvorbis", "-q:a", "6", "-f", "ogg", "pipe:1"],
                       input=mp3, capture_output=True)
    if r.returncode or not r.stdout.startswith(b"OggS"):
        raise ValueError("ffmpeg gagal: " + r.stderr.decode(errors="replace")[-300:])
    return r.stdout


def audio(raw, ress):
    """return (raw_baru | None, resS_baru | None). ress = isi file .resS atau None"""
    name, i = read_string(raw, 0)
    fmt, typ = struct.unpack_from("<2i", raw, i)
    stream, size = struct.unpack_from("<2i", raw, i + 12)
    if typ != MPEG:
        return None, None
    head = bytearray(raw[:i + 20])
    struct.pack_into("<i", head, i + 4, OGG)
    if stream == 2:
        off = struct.unpack_from("<i", raw, i + 20)[0]
        if ress is None or off != 0 or size != len(ress):
            raise ValueError(f"{name!r}: layout .resS tidak sesuai dugaan")
        new = _to_ogg(ress)
        struct.pack_into("<i", head, i + 16, len(new))
        return bytes(head) + struct.pack("<i", 0), new
    new = _to_ogg(raw[i + 20:i + 20 + size])
    struct.pack_into("<i", head, i + 16, len(new))
    return bytes(head) + pad4(new), None
