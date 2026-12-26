"""PlayerSettings (class 129) offset 112: displayResolutionDialog 1 (Enabled) -> 2 (HiddenByDefault). Offset dibuktikan lewat diff ProjectSettings editor 4.0.1."""
import sys,os; sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),"apkport"))
from serialized import SerializedFile
p=sys.argv[1]; f=SerializedFile(open(p,'rb').read()); o=[x for x in f.objects if x['cls']==129]; assert len(o)==1
r=bytearray(f.data(o[0])); assert len(r)==204 and r[112:116]==b'\1\0\0\0', r[112:116]
r[112]=2; open(p,'wb').write(f.save(replace={o[0]['path_id']:bytes(r)})); print('dialog resolusi: HiddenByDefault')
