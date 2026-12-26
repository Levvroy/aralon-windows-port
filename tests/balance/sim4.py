# Tahap 4: simulasi pembentukan karakter (tempa, rune, jalur, penguasaan, bestiari, kekuatan legenda) dan tingkat ancaman.
# Pakai: python tests/balance/sim4.py [ulangan]. Dasar drop dan rumus tarung sama dengan sim.py (kebijakan v3c). Pembanding: game asli.
import sys,random,statistics as st,collections,concurrent.futures as cf
import sim as S
import os
K=dict(c=1.,p=.75,m=.6,l=1.,r=.5,kh=.08,kd=.115,b=.6,q=2.); K.update({a.split('=')[0]:float(a.split('=')[1]) for a in os.environ.get('K','').split(',') if a}); KH,KD=K['kh'],K['kd']
MARK=(10,20,30,40,50)
LV=lambda L,T:0            # selisih level musuh terhadap pemain
THP=lambda T:1+KH*T; TDM=lambda T:1+KD*T   # nyawa dan serangan musuh per tingkat
GB=(60,240,750,2000)                           # emas dasar tempa per kelas benda
def tier(x): return S.tier(x.i['gold'])
def temper_cost(t,r): c=K['c']; return (int((10,20,36,70)[r]*t*c),int((0,3,14,50)[r]*c),int(GB[t-1]*(1,2,4,8)[r]*c))
# Jalur: (ofensif %, defensif %) per simpul Lv 10/20/30/40, setelah dibobot peluang syaratnya terpenuhi (mis. "nyawa sasaran di bawah 30%" berlaku pada 30% pertarungan).
PATH={'serang':((4,0),(5,0),(4,4),(4.5,0)),'tahan':((0,5),(0,5.5),(3,2),(0,8)),'none':((0,0),)*4}
def bonus(L,path,extra,leg,lv50):
    o=d=0
    for k,q in enumerate((10,20,30,40)):
        if L>=q: a,b=PATH[path][k]; o+=a*K['p']; d+=b*K['p']
    m=min(40,max(0,(L-5)//5)+(lv50 if L>=50 else 0)); might=min(10,(m+1)//2); vit=min(10,m//2)
    o+=.6*might*K['m']; d+=vit*K['m']; o+=min(6,L/8)*K['b']                  # bestiari
    o+=2.4*min(3,leg)*K['l']; d+=1.6*min(3,leg)*K['l']                  # kekuatan legenda, maksimal 3
    return 1+o/100,1+d/100
RU=(1,2,3,4,5)
def eff(L,eq,cls,rune):
    P=S.player(L,eq,cls); n=len(eq)
    if rune: P['hp']+=rune*50*n//2; P['str']+=rune*(n-n//2)*.5; P['hp']+=int(2*L*rune*(n-n//2)*.5)
    return P
def fight(L,eq,cls,T,build,path='serang',lv50=0,rune=0):
    P=eff(L,eq,cls,rune); a,hp,pw,sp,df=S.ref(L); w=eq.get(2); wp,ws=(w.power,w.speed) if w else (1,2.); lt=max(1,L+LV(L,T))
    if T: a=10+lt//3; hp=2*lt*max(a,10+lt//3); pw=lt*2+lt//4
    leg=sum(x.r==4 for x in eq.values()); o,d=bonus(L,path,0,leg,lv50) if build else (1,1)
    out=S.dps(P['str'],L,wp,ws,P['crit'],df,lt,a)*o; inn=S.dps(a,lt,pw,sp,5+a*.5,P['df'],L,P['agi'])*TDM(T)
    return hp*THP(T)/out, P['hp']*d/inn
def run(a):
    cls,seed,build,path,T=a; random.seed(seed); eq={0:S.It(next(i for i in S.G['Item'] if i['name']=='Heavy Shirt'))}
    gold=spent=0; sh=es=0; res={}; bag=0; used=collections.Counter()
    for L in range(1,51):
        n=2 if L<3 else 5+(L+1)//5
        # kontrak: q per level; XP tiap kontrak setara 2 bunuhan, jadi bunuhan yang dibutuhkan untuk naik level berkurang
        q=int(K['q']) if build else 0; gold+=q*20*L; sh+=q*(4+L//4); es+=q*(1+L//20)
        for _ in range(max(4,n*2-2*q)):
            f,lv,_a=S.foe(L)
            if T: lv=max(lv,L+LV(L,T))
            drops,g=S.roll_loot(f,cls,'v3c' if build is not None else 'asli'); gold+=int(g*(1+.1*T))
            if build is not None:
                el=random.random()<.10; luck=min(1,.25+.12*T)
                if el and build and random.random()<.4: es+=1
                if random.random()<(.3 if el else .02+.015*luck)*(1+.15*T):
                    x=S.pick(max(1,lv-4),cls)
                    if x: r=S.rarity(.3 if el else luck*.5,'v3c'); drops.append(S.magic(x,max(r,2) if el else r,'v3c'))
            for x in drops:
                if not 0<=x.slot<10: gold+=x.gold; continue
                ok=x.type in S.NUSE[cls]
                if ok:
                    m0=fight(L,eq,cls,0,0); old=eq.get(x.slot); eq[x.slot]=x; m1=fight(L,eq,cls,0,0)
                    if m1[1]/m1[0]>m0[1]/m0[0]: x=old
                    elif old: eq[x.slot]=old
                    else: del eq[x.slot]
                if x is None: continue
                if build and (x.r or random.random()<.5): sh+=tier(x)+x.r; es+=(0,0,1,2,5)[x.r]
                else: gold+=x.gold
        # belanja seperti sim.py
        for _b in range(3):
            c=[S.I[x] for x in S.SHOP if S.I[x]['type'] in S.NUSE[cls] and S.I[x]['gold']*10<=gold*(.6 if build else 1)]; m0=fight(L,eq,cls,0,0); bs=1.08*m0[1]/m0[0]; best=None
            for i in random.sample(c,min(len(c),25)):
                x=S.It(i); old=eq.get(x.slot); eq[x.slot]=x; m=fight(L,eq,cls,0,0)
                if m[1]/m[0]>bs: bs=m[1]/m[0]; best=x
                if old: eq[x.slot]=old
                else: del eq[x.slot]
            if not best: break
            gold-=best.gold*10; spent+=best.gold*10; eq[best.slot]=best
        if build:       # tempa: senjata dulu, lalu yang termurah
            for _t in range(4):
                o=[]
                for k,x in eq.items():
                    if x.r<4 and S.fits(x.i):
                        c=temper_cost(tier(x),x.r)
                        if c[0]<=sh and c[1]<=es and c[2]<=gold: o.append((k!=2,c[0]+c[1]*4,k,c))
                if not o: break
                _,_,k,c=min(o); sh-=c[0]; es-=c[1]; gold-=c[2]; spent+=c[2]; x=eq[k]; cand=[S.magic(x.i,x.r+1,'v3c') for _ in range(2)]; used[x.r+1]+=1   # reroll: ambil yang terbaik dari 2
                def val(q): eq[k]=q; m=fight(L,eq,cls,0,0); return m[1]/m[0]
                eq[k]=max(cand,key=val)
        if L in MARK:
            rn=min(5,1+L//12)*.6*K['r'] if build else 0; t,s=fight(L,eq,cls,T,build,path,25,rn); res[L]=(s/t,t,s,gold,gold+spent,sh,es,[sum(x.r==q for x in eq.values()) for q in range(5)])
    return res
if __name__=='__main__':
    N=int(sys.argv[1]) if len(sys.argv)>1 else 24
    CF=[('asli',None,'none',0),('tahap3',0,'none',0)]+[(f'build {p} T{T}',1,p,T) for p in os.environ.get('P','serang,tahan').split(',') for T in map(int,os.environ.get('T','0,1,2,3,4,5').split(','))]
    with cf.ProcessPoolExecutor(6) as ex:
        for cls in('warrior','rogue'):
            J=[(cls,s,b,p,T) for _,b,p,T in CF for s in range(N)]; R=list(ex.map(run,J,chunksize=4)); base=None
            print('\n==',cls,'| margin = tahan/TTK dibanding game asli; TTK dtk; sisa emas; serpihan/esensi; slot per tingkat')
            for k,(nm,b,p,T) in enumerate(CF):
                r=R[k*N:k*N+N]; m=[st.median(x[L][0] for x in r) for L in MARK]; base=base or m
                q=[x[50] for x in r]; print(f'{nm:16}',' '.join(f'Lv{L}:{a/b_:.2f}x' for L,a,b_ in zip(MARK,m,base)),'| TTK50 %.0f'%st.median(x[1] for x in q),'emas %.0f sh %.0f es %.0f'%tuple(st.median(x[i] for x in q) for i in(3,5,6)),'slot','/'.join('%.1f'%st.mean(x[7][i] for x in q) for i in range(5)))
