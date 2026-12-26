"""Tambahkan dpiAware ke manifest tertanam Aralon.exe lewat UpdateResource. Menulis ke salinan baru lalu mengganti (hardlink aman)."""
import sys,os,shutil,ctypes as C
from ctypes import wintypes as W
p=sys.argv[1]; b=open(p,'rb').read(); i=b.find(b'<assembly'); j=b.find(b'</assembly>',i)+11; m=b[i:j]
if b'dpiAware' in m: print('manifest sudah dpiAware'); sys.exit()
new=m.replace(b'</assembly>',b'<application xmlns="urn:schemas-microsoft-com:asm.v3"><windowsSettings><dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true</dpiAware></windowsSettings></application>\r\n</assembly>')
k=C.WinDLL('kernel32',use_last_error=True)
k.LoadLibraryExW.restype=C.c_void_p; k.LoadLibraryExW.argtypes=[W.LPCWSTR,C.c_void_p,W.DWORD]; k.FreeLibrary.argtypes=[C.c_void_p]
found=[]
P=C.WINFUNCTYPE(W.BOOL,C.c_void_p,C.c_void_p,C.c_void_p,W.WORD,C.c_void_p)
def cb(h,t,n,l,x): found.append((n,l)); return True
h=k.LoadLibraryExW(os.path.abspath(p),None,2); f=P(cb)
def en(h,t,n,x): k.EnumResourceLanguagesW(C.c_void_p(h),C.c_void_p(24),C.c_void_p(n),f,None); return True
N=C.WINFUNCTYPE(W.BOOL,C.c_void_p,C.c_void_p,C.c_void_p,C.c_void_p); g=N(en); k.EnumResourceNamesW(C.c_void_p(h),C.c_void_p(24),g,None); k.FreeLibrary(h)
assert len(found)==1,found
t=p+'.tmp'; shutil.copyfile(p,t); k.BeginUpdateResourceW.restype=C.c_void_p; u=k.BeginUpdateResourceW(os.path.abspath(t),False); assert u,C.get_last_error()
assert k.UpdateResourceW(C.c_void_p(u),C.c_void_p(24),C.c_void_p(found[0][0]),found[0][1],new,len(new)),C.get_last_error()
assert k.EndUpdateResourceW(C.c_void_p(u),False),C.get_last_error()
os.remove(p); os.rename(t,p); print('manifest dpiAware ditanam, id/lang',found[0])
