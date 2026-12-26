"""Reader/writer minimal untuk Unity SerializedFile versi 9 (Unity 3.5 s/d 4.x) tanpa type tree.

Metadata dipertahankan byte per byte. Yang berubah hanya target platform,
offset/size di tabel objek, dan isi objek yang memang diganti.
"""
import struct

ANDROID, WIN32 = 13, 5


class Unsupported(Exception):
    pass


class SerializedFile:
    def __init__(self, blob):
        if len(blob) < 32:
            raise Unsupported("file terlalu kecil")
        self.meta_size, self.file_size, self.version, self.data_offset = struct.unpack_from(">4I", blob, 0)
        if self.version != 9:
            raise Unsupported(f"serialized version {self.version}, tool ini hanya mendukung 9")
        if blob[16] != 0:
            raise Unsupported("metadata big-endian tidak didukung")
        if self.file_size != len(blob):
            raise Unsupported(f"ukuran di header {self.file_size}, ukuran asli {len(blob)} (split belum digabung?)")
        self.blob = blob
        end = blob.index(b"\0", 20)
        self.unity_version = blob[20:end].decode()
        pos = end + 1
        self.platform_pos = pos
        self.platform, n_types, _big, n_obj = struct.unpack_from("<4i", blob, pos)
        if n_types:
            raise Unsupported("file punya type tree, layout ini belum didukung")
        pos += 16
        self.table_pos = pos
        self.objects = []
        for i in range(n_obj):
            pid, off, size, type_id, cls, _d = struct.unpack_from("<iIIihh", blob, pos)
            self.objects.append({"i": i, "path_id": pid, "off": off, "size": size, "cls": cls, "type": type_id})
            pos += 20
        n_ext = struct.unpack_from("<i", blob, pos)[0]
        pos += 4
        self.externals = []
        for _ in range(n_ext):
            pos = blob.index(b"\0", pos) + 1 + 16 + 4
            e = blob.index(b"\0", pos)
            self.externals.append(blob[pos:e].decode())
            pos = e + 1

    def data(self, o):
        a = self.data_offset + o["off"]
        return self.blob[a:a + o["size"]]

    def save(self, platform=None, replace=None):
        """replace: {path_id: bytes}"""
        replace = replace or {}
        head = bytearray(self.blob[:self.data_offset])
        out = bytearray()
        prev_end = 0
        for o in sorted(self.objects, key=lambda x: x["off"]):
            gap = self.blob[self.data_offset + prev_end:self.data_offset + o["off"]]
            if o["off"] < prev_end:
                raise Unsupported("objek saling tumpang tindih")
            if len(out) == prev_end:
                out += gap                      # belum ada pergeseran, pertahankan padding asli
            out += b"\0" * (-len(out) % 8)
            new = replace.get(o["path_id"], self.data(o))
            struct.pack_into("<II", head, self.table_pos + o["i"] * 20 + 4, len(out), len(new))
            out += new
            prev_end = o["off"] + o["size"]
        tail = self.blob[self.data_offset + prev_end:]
        out += tail
        if platform is not None:
            struct.pack_into("<i", head, self.platform_pos, platform)
        struct.pack_into(">I", head, 4, len(head) + len(out))
        return bytes(head + out)


def read_string(b, i):
    n = struct.unpack_from("<I", b, i)[0]
    return b[i + 4:i + 4 + n], i + 4 + n + (-n % 4)


def pad4(b):
    return b + b"\0" * (-len(b) % 4)
