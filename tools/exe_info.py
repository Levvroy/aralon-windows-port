"""Isi properti Aralon.exe (tab Details): deskripsi dan kredit port. Nomor versi biner Unity tidak diubah."""
import sys,os,re,shutil,struct,ctypes as C
from ctypes import wintypes as W
p=os.path.abspath(sys.argv[1]); s=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','src','PortInfo.cs'),encoding='utf-8').read()
I=dict(re.findall(r'const string (\w+) = "([^"]*)"',s))
T={'FileDescription':'Aralon: Sword and Shadow (Windows port)','ProductName':'Aralon: Sword and Shadow','Comments':I['Credit']+' - '+I['Url'],'LegalCopyright':'Game (c) Crescent Moon Games. '+I['Credit'],'OriginalFilename':'Aralon.exe'}
KEEP='FileVersion','ProductVersion','Unity Version'      # tanpa FileVersion, .NET/PowerShell menganggap semua string kosong
k=C.WinDLL('kernel32',use_last_error=True); V=C.c_void_p
k.LoadLibraryExW.restype=V; k.LoadLibraryExW.argtypes=[W.LPCWSTR,V,W.DWORD]; k.FreeLibrary.argtypes=[V]; k.BeginUpdateResourceW.restype=V
b=open(p,'rb').read(); i=b.find(struct.pack('<II',0xFEEF04BD,0x10000)); assert i>0; fixed=b[i:i+52]
def old(key):
    j=b.find((key+'\0').encode('utf-16le'),i); assert j>0,key; n,v=struct.unpack('<HH',b[j-6:j-2]); o=j-6+(6+2*len(key)+2+3)//4*4
    return b[o:o+2*v].decode('utf-16le').rstrip('\0')
T.update({a:old(a) for a in KEEP}); assert T['FileVersion'][0].isdigit(),T
h=k.LoadLibraryExW(p,None,2); g=[]
L=C.WINFUNCTYPE(W.BOOL,V,V,V,W.WORD,V)(lambda h,t,n,l,x:(g.append((n,l)),True)[1])
N=C.WINFUNCTYPE(W.BOOL,V,V,V,V)(lambda h,t,n,x:(k.EnumResourceLanguagesW(V(h),V(16),V(n),L,None),True)[1]); k.EnumResourceNamesW(V(h),V(16),N,None); k.FreeLibrary(h)
assert len(g)==1,g
pad=lambda d:d+b'\0'*(-len(d)%4)
def node(key,val=b'',kids=(),text=False,n=None):
    d=pad(struct.pack('<HHH',0,len(val) if n is None else n,int(text))+(key+'\0').encode('utf-16le'))+val
    for c in kids: d=pad(d)+c
    return struct.pack('<H',len(d))+d[2:]
st=[node(a,(v+'\0').encode('utf-16le'),text=True,n=len(v)+1) for a,v in T.items()]
r=node('VS_VERSION_INFO',fixed,[node('StringFileInfo',kids=[node('040904b0',kids=st,text=True)],text=True),node('VarFileInfo',kids=[node('Translation',struct.pack('<HH',0x409,1200))],text=True)])
t=p+'.tmp'; shutil.copyfile(p,t); u=k.BeginUpdateResourceW(t,False); assert u
assert k.UpdateResourceW(V(u),V(16),V(g[0][0]),g[0][1],r,len(r)),C.get_last_error()
assert k.EndUpdateResourceW(V(u),False),C.get_last_error(); os.remove(p); os.rename(t,p); print('properti exe diisi',g[0])
