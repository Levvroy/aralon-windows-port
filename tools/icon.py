"""Ganti ikon exe dengan app_icon.png milik APK pengguna (UpdateResource)."""
import sys,os,shutil,struct,zipfile,io,glob,ctypes as C
from ctypes import wintypes as W
from PIL import Image
p=os.path.abspath(sys.argv[1]); src=Image.open(io.BytesIO(zipfile.ZipFile(glob.glob('input/*.apk')[0]).read('res/drawable-xhdpi/app_icon.png'))).convert('RGBA')
im=[]
for n in(16,24,32,48,64,96,256): b=io.BytesIO(); src.resize((n,n),Image.LANCZOS).save(b,'PNG'); im.append((n,b.getvalue()))
k=C.WinDLL('kernel32',use_last_error=True); V=C.c_void_p; k.LoadLibraryExW.restype=V; k.LoadLibraryExW.argtypes=[W.LPCWSTR,V,W.DWORD]; k.FreeLibrary.argtypes=[V]; k.BeginUpdateResourceW.restype=V
h=k.LoadLibraryExW(p,None,2); g=[]
L=C.WINFUNCTYPE(W.BOOL,V,V,V,W.WORD,V)(lambda h,t,n,l,x:(g.append((n,l)),True)[1])
N=C.WINFUNCTYPE(W.BOOL,V,V,V,V)(lambda h,t,n,x:(k.EnumResourceLanguagesW(V(h),V(14),V(n),L,None),True)[1]); k.EnumResourceNamesW(V(h),V(14),N,None); k.FreeLibrary(h)
assert g and all(n<65536 for n,_ in g),g
t=p+'.tmp'; shutil.copyfile(p,t); u=k.BeginUpdateResourceW(t,False); assert u
def up(ty,n,l,d): assert k.UpdateResourceW(V(u),V(ty),V(n),l,d,len(d)),C.get_last_error()
base=1000; grp=struct.pack('<HHH',0,1,len(im))
for i,(n,d) in enumerate(im): grp+=struct.pack('<BBBBHHIH',n%256,n%256,0,0,1,32,len(d),base+i)
for n,l in g:
    up(14,n,l,grp)
    for i,(_,d) in enumerate(im): up(3,base+i,l,d)
assert k.EndUpdateResourceW(V(u),False); os.remove(p); os.rename(t,p); print('ikon diganti',g)
