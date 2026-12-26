"""Take ReShade32.dll out of the official ReShade 6.9.1 installer and place it as game/visual/d3d9.dll.
Usage: python tools/reshade.py ReShade_Setup_6.9.1.exe   (download it from https://reshade.me)"""
import sys,zipfile,hashlib,pathlib
SHA='8f696784a60b5cb6f9aa8e7c6c68f3481d27075d80c8bc8994ac9649f1e9025a'
b=zipfile.ZipFile(sys.argv[1]).read('ReShade32.dll')
if hashlib.sha256(b).hexdigest()!=SHA: sys.exit('STOP: not the ReShade32.dll from version 6.9.1')
p=pathlib.Path(__file__).resolve().parent.parent/'game/visual/d3d9.dll'; p.write_bytes(b); print('written',p.name)
