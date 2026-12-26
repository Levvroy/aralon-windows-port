# Gambar berisi tulisan (ikon tab, teks tempur, nama wilayah di peta) versi bahasa Indonesia, dibuat dari aset game ke obj/tex/. Font: Bitter (OFL).
import sys,os,struct; sys.path.insert(0,'tools/apkport')
from serialized import SerializedFile
from PIL import Image
def find(names):
    out={}
    for n in os.listdir('data'):
        p='data/'+n
        if n.endswith('.resS') or not 2e5<os.path.getsize(p)<9e7: continue
        b=open(p,'rb').read()
        if not any(x.encode() in b for x in names): continue
        try: f=SerializedFile(b)
        except Exception: continue
        for o in f.objects:
            if o['cls']!=28: continue
            d=f.data(o); l=struct.unpack_from('<i',d,0)[0]; nm=d[4:4+l].decode('latin1')
            if nm not in names: continue
            i=(4+l+3)&~3; w,h,sz,fmt=struct.unpack_from('<iiii',d,i); q={3:3,4:4,5:4}[fmt]; k=d.find(struct.pack('<i',sz),i+16); px=d[len(d)-sz:] if k<0 else d[k+4:k+4+sz]
            im=Image.frombytes({3:'RGB',4:'RGBA',5:'RGBA'}[fmt],(w,h),px[:w*h*q])
            if fmt==5: a,r,g,b2=im.split(); im=Image.merge('RGBA',(r,g,b2,a))
            out[nm]=im.transpose(Image.FLIP_TOP_BOTTOM); print(n,nm,w,h,fmt)
    return out
from PIL import ImageDraw,ImageFont,ImageFilter,ImageChops
def font(s,w): f=ImageFont.truetype('game/lang/Bitter.ttf',s); f.set_variation_by_axes([w]); return f
K=4
def word(t,h,fill,maxw,w=700,edge=(20,14,0),glow=None):      # teks bergaris tepi, digambar 4x lalu diperkecil
    s=h
    while True:
        f=font(s*K,w); b=f.getbbox(t); tw=(b[2]-b[0])/K+3
        if tw<=maxw or s<7: break
        s-=0.5
    W,H=int(tw+2),int(h*1.5)+2; im=Image.new('RGBA',(W*K,H*K),edge+(0,)); d=ImageDraw.Draw(im); d.text((K*1.5-b[0],K*1),t,font=f,fill=fill+(255,),stroke_width=K if edge else 0,stroke_fill=edge+(255,)); return im.resize((W,H),Image.LANCZOS),s
os.makedirs('obj/tex',exist_ok=True)
MAP={'city1-topdown':[((222,102,320,122),'Callaheim Barat'),((14,215,88,238),'Rumah Besar')],'contdesert-topdown':[((134,103,240,124),'Gurun Raya'),((285,191,361,212),'Laut Timur')],
'contnorth-topdown':[((146,75,266,96),'Kerajaan Utara'),((126,154,209,171),'Danau Windspray')],'contsouth-topdown':[((146,75,266,96),'Kerajaan Selatan'),((251,181,330,199),'Danau Craythorn'),((172,290,249,311),'Laut Timur')],
'contwest-topdown':[((126,80,242,101),'Kerajaan Barat'),((107,330,184,351),'Laut Timur')],'swamp-topdown2':[((130,49,258,78),'Tanah Rawa')],'cityeast-topdown':[((52.6, 66.5, 154.7, 83.5),'Callaheim Barat'),((80.4, 176.3, 201.1, 196.5),'Callaheim Timur'),((266.1, 196.5, 360.4, 213.5),'Teluk Callaheim')]}
T=find({'gui'}|set(MAP)); g=T['gui']; d=ImageDraw.Draw(g)
def cell(i): return i%20*50,i//20*50
hand=g.crop((*cell(333),cell(333)[0]+50,cell(333)[1]+50)); g.paste(hand,cell(190))
for i,t in {152:'Status',154:'Keahlian',155:'Tugas',156:'Peta',157:'Rakit',158:'Prestasi',190:'Buang',339:'Toko'}.items():
    x,y=cell(i)
    if i!=190: d.rectangle((x,y+38,x+49,y+49),fill=(0,0,0,0))
    w,_=word(t,11,(236,214,40),49); g.alpha_composite(w,(x+(50-w.width)//2,y+35))
d.rectangle((300,996,999,1023),fill=(0,0,0,0))
for off,span,t in((6,2,'Kritis'),(8,2,'Naik Tingkat'),(10,1,'Tahan'),(12,1,'Luput'),(13,1,'Blok'),(14,1,'Tangkis'),(15,2,'Kebal'),(17,2,'Terserap'),(19,1,'Pingsan')):
    w,s=word(t,15,(240,240,240),50*span-1,600,(40,40,40)); g.alpha_composite(w,(off*50,int(998+(15-s)*0.7)))
g.save('obj/tex/gui.png')
for n,ls in MAP.items():
    m=T[n].convert('RGB'); med=m.filter(ImageFilter.MedianFilter(15)).filter(ImageFilter.GaussianBlur(1.5)); q=512/396
    for (a,b,c,e),t in ls:
        a,b,c,e=[int(v*q) for v in(a,b,c,e)]; k=Image.new('L',m.size,0); ImageDraw.Draw(k).rectangle((a+2,b+2,c-2,e-2),fill=255); m.paste(med,(0,0),k.filter(ImageFilter.GaussianBlur(2)))
        h=int((e-b)*0.62); f=font(h*K,560); bb=f.getbbox(t); lay=Image.new('L',(512*K,64*K),0); ImageDraw.Draw(lay).text((0,0),t,font=f,fill=255); lay=lay.resize((512,64),Image.LANCZOS); tw=(bb[2]+bb[0])/K; x=max(12,min(int((a+c)/2-tw/2),500-int(tw))); y=int((b+e)/2-(bb[1]+bb[3])/2/K)
        full=Image.new('L',m.size,0); full.paste(lay,(x,y)); lum=(225,205,170); m.paste(lum,(0,0),full.filter(ImageFilter.GaussianBlur(2)).point(lambda v:min(200,v*2))); m.paste((28,20,14),(0,0),full)
    m.save(f'obj/tex/{n}.png')
