# Simulasi keseimbangan loot: rumus dari source game (GameEventMgr, ActorNPC, Loot) dan tabel dari gameData asli.
# Pakai: python tests/balance/sim.py <kebijakan,...> [ulangan]   kebijakan: asli, v1 (tahap 2 lama), v2 (penyeimbangan)
# Batas model: tanpa kemampuan aktif/pasif, crafting, peti, dan quest. Belanja: tiap level, emas dipakai membeli barang pedagang asli (harga 10x nilai) yang paling menaikkan daya tahan/TTK. Hanya perbandingan antar kebijakan yang bermakna.
import sys,random,statistics as st,collections
import gamedata
G=gamedata.load(['Npc','Loot','LootSlot','Effect','Item'])
E={e['id']:e for e in G['Effect']}; I={i['id']:i for i in G['Item']}; LO={l['id']:l for l in G['Loot']}; LS={l['id']:l for l in G['LootSlot']}
STR,AGI,END,INT,SPI,HP,MANA,CRIT,PARRY=0,1,2,3,4,9,10,25,29; RES=(35,36,39)
ALL=[0,1,2,3,4,9,10,25,29,35,36,39]
NUSE={'warrior':{0,1,2,3,4,5,13,14,15,17},'rogue':{0,1,2,3,13,14}}
def base_eff(i):
    d=collections.Counter()
    for e in i['effects']:
        x=E.get(e)
        if x and x['type'] in(1,2): d[x['dint']]+=(x['minp']+x['maxp'])/2*(1 if x['type']==1 else -1)
    return d
class It:
    __slots__=('i','slot','type','power','speed','gold','eff','r','two')
    def __init__(s,i,power=None,gold=None,eff=None,r=0):
        s.i=i;s.slot=i['slot'];s.type=i['type'];s.speed=i['speed'];s.two=i['two'];s.power=i['power'] if power is None else power;s.gold=i['gold'] if gold is None else gold;s.eff=eff if eff is not None else base_eff(i);s.r=r
qi={x for q in gamedata.load(['Quest'])['Quest'] for x in q['items']}|{g['target'] for g in gamedata.load(['QuestGoal'])['QuestGoal']}
def fits(i): return i and 0<=i['slot']<10 and i['stack']<=1 and i['type']!=11 and 'Torch' not in i['name'] and 'Fishing Pole' not in i['name'] and not i['quest'] and not i['topics'] and i['id'] not in qi and not i['name'].startswith('OLD')
FOES=[n for n in G['Npc'] if not n['merchant'] and n['loot'] in LO and not n['qstart'] and not n['qend'] and not n['boss']]
POOL={}
for n in G['Npc']:
    if n['merchant'] or n['loot'] not in LO: continue
    lv=int((n['min']+n['max'])/2)
    for s in LO[n['loot']]['slots']:
        q=LS.get(s)
        if q and len(q['items'])>=3:
            for x in q['items']:
                if fits(I.get(x)) and lv<POOL.get(x,999): POOL[x]=lv
SHOP={}
for n in G['Npc']:
    if n['merchant'] and n['loot'] in LO:
        for q in LO[n['loot']]['slots']:
            for x in LS.get(q,{'items':[]})['items']:
                if fits(I.get(x)): SHOP[x]=1
def tier(g): return 1 if g<60 else 2 if g<160 else 3 if g<420 else 4
def pools(i,pol):
    t=i['type']; caster=t in(16,6); wpn=1<=t<=10; martial=(wpn and not caster) or t in(15,14,17)
    p=[a for a in ALL if not(caster and a in(0,1,25,29)) and not(martial and a in(3,10))]
    if pol!='v1':
        s=i['slot']; ok={0:{END,HP,SPI,INT,35,36,39},1:{STR,INT,CRIT,AGI},2:{STR,INT,AGI,CRIT,PARRY,HP,MANA},3:{END,HP,MANA,SPI},4:{SPI,INT,MANA,HP,35,36,39},5:{STR,AGI,END,INT,SPI,HP,MANA},6:{STR,INT,END,PARRY,CRIT,HP,MANA},7:{AGI,END,SPI,MANA},8:{STR,END,HP,INT},9:{INT,SPI,HP,MANA,35,36,39}}[s]
        p=[a for a in p if a in ok]
    return p
def magic(i,r,pol):
    b=base_eff(i); d=collections.Counter(b); T=tier(i['gold']); p=pools(i,pol)
    n=r if pol=='v1' else (1,1,2,2)[r-1]
    for _ in range(min(n,len(p))):
        a=p.pop(random.randrange(len(p))); roll=random.randrange(3)
        if pol=='v1': v=12*T+6*roll+(T-1)*8 if a in(9,10) else 1+T+roll if a>=18 else T+roll-(T>1)
        else:
            up=r>=2 and 1 or 0; up+=r==4
            if a in(9,10): v=(15,30,50,75)[T-1]+up*(8,12,18,25)[T-1]+roll*5
            elif a==CRIT: v=1+(T>2)+(r==4)+(roll==2)
            elif a==PARRY: v=2+(T>2)+up+(roll==2)
            elif a in RES: v=2+T+up+roll
            else: v=1+(T>2)*(roll>0)+(r==4)
        d[a]+=max(1,v)
    pw=((1,1.05,1.1,1.16,1.25) if pol=='v1' else (1,1.03,1.06,1.09,1.12))[r]; gd=((1,1.3,1.8,2.6,4) if pol=='v1' else (1,1.2,1.5,2,3))[r]
    P=i['power']; step=r if pol=='v1' else (0,1,1,2,2)[r]
    return It(i,(max(P+step,round(P*pw)) if P>0 else 0),round(i['gold']*gd)+(5*r if pol=='v1' else 2*r),d,r)
def rarity(l,pol):
    x=random.random()
    a,b,c=(.03+.05*l,.10+.10*l,.27+.10*l) if pol=='v1' else (.01+.03*l,.05+.07*l,.20+.12*l)
    return 4 if x<a else 3 if x<a+b else 2 if x<a+b+c else 1
CH={'v3a':(.15,.03,.05,1/20,.12,.5,-2),'v3b':(.15,.02,.04,1/20,.10,.4,-3),'v3c':(.15,.02,.03,1/20,.10,.3,-4),'v3d':(.18,.01,.03,1/20,.10,.25,-4),'v2a':(0,.05,.10,1/20,.12),'v2b':(.15,0,0,1/20,0),'v1':(.25,.12,.18,1/10,.12),'v2':(.15,.05,.10,1/20,.12)}
def roll_loot(n,cls,pol):
    l=LO[n['loot']]; out=[]
    for s in l['slots']:
        q=LS.get(s)
        if not q or random.randint(1,100)>q['pct']: continue
        c=[x for x in q['items'] if x in I and (not q['filter'] or I[x]['type'] in NUSE[cls])]
        if not c: continue
        i=I[random.choice(c)]; k=1 if q['stack']<=1 else min(i['stack'],q['stack'])
        for _ in range(k): out.append(magic(i,rarity(0,pol),pol) if pol!='asli' and fits(i) and random.random()<CH[pol][0] else It(i))
    return out,random.randint(l['min'],l['max'])
def pick(L,cls):
    w=2; c=[]
    while w<=40 and len(c)<6: c=[x for x,l in POOL.items() if L-w<=l<=L+1]; w+=3
    if not c: return None
    x=random.choice(c)
    for _ in range(8):
        if random.random()<.85 and I[x]['type'] not in NUSE[cls]: x=random.choice(c)
        else: break
    return I[x]
def foe(L):
    c=[n for n in FOES if n['min']<0 or n['min']-1<=L<=n['max']+2] or sorted(FOES,key=lambda n:abs((n['min']+n['max'])/2-L))[:6]
    n=random.choice(c); lv=max(1,random.randint(L+n['min'],L+n['max']) if n['min']<0 else random.randint(n['min'],n['max']))
    a=10+lv//3 if n['min']<0 else None
    return n,lv,(a,a,a,n['def']) if a else (n['str'],n['agi'],n['end'],n['def'])
def player(L,eq,cls):
    m=collections.Counter()
    for x in eq.values(): m.update(x.eff)
    pts=L-1; b={STR:10+pts*.5,AGI:10+(pts*.25 if cls=='rogue' else 0),END:11+pts*(.25 if cls=='rogue' else .5)}
    d=sum(x.power for x in eq.values() if 13<=x.type<=15 or x.type==17)
    return dict(L=L,str=b[STR]+m[STR],agi=b[AGI]+m[AGI],end=b[END]+m[END],hp=2*L*int(b[END]+m[END])+m[HP],df=max(1,d),crit=3+m[CRIT]+(b[AGI]+m[AGI])*.5,parry=40+m[PARRY],res=max(m[a] for a in RES))
def dps(ra,la,power,spd,crit,dfn,lt,agit,clamp=True):
    r=min(1.5,max(.5,la*5*(1+.05*(ra-10))/max(1,dfn)))
    if clamp: power=min(power,3*la*spd)
    hit=max(15,90-(lt-la)*5-agit)/100
    return power*r/spd*min(1,hit)*(1+min(100,int(crit))/100)
def fight(P,eq,ref):
    # musuh acuan sepadan level: 10+L/3, HP 2*L*att, def median data
    L=P['L']; a,hp,pw,sp,df=ref; w=eq.get(2); wp,ws=(w.power,w.speed) if w else (1,2.)
    out=dps(P['str'],L,wp,ws,P['crit'],df,L,a); inn=dps(a,L,pw,sp,5+a*.5,P['df'],L,P['agi'])
    return hp/out,P['hp']/inn,inn,out
DEF={}
def ref(L):
    if L not in DEF:
        c=[n['def'] for n in FOES if n['min']>0 and abs((n['min']+n['max'])/2-L)<=5] or [L*5]
        DEF[L]=st.median(c)
    a=10+L//3; return a,2*L*a,L*2+L//4,2.05,DEF[L]
def run(pol,cls,seed,marks):
    random.seed(seed); eq={}; gold=0; spent=0; streak=0; got=collections.Counter(); res={}; kills=0
    eq[0]=It(next(i for i in G['Item'] if i['name']=='Heavy Shirt'))
    for L in range(1,51):
        n=2 if L<3 else 5+(L+1)//5
        if L in marks:
            P=player(L,eq,cls); t,s,inn,o=fight(P,eq,ref(L)); a=ref(L)[0]
            res[L]=dict(ttk=t,surv=s,margin=s/t,dps=o,hp=P['hp'],evade=100-max(15,90-P['agi']),crit=P['crit'],parry=P['parry'],res=P['res'],str=P['str'],df=P['df'],gold=gold+spent,kills=kills,**{f'r{k}':sum(x.r==k for x in eq.values()) for k in range(5)})
        buyL=[I[x] for x in SHOP if I[x]['type'] in NUSE[cls] and I[x]['gold']*10<=gold]
        for _b in range(3):
            P0=player(L,eq,cls); m0=fight(P0,eq,ref(L)); best=None; bs=1.08*m0[1]/m0[0]
            for i in random.sample(buyL,min(len(buyL),25)):      # stok pedagang terbatas dan acak
                if i['gold']*10>gold: continue
                x=It(i); old=eq.get(x.slot); eq[x.slot]=x; m=fight(player(L,eq,cls),eq,ref(L)); v=m[1]/m[0]
                if old: eq[x.slot]=old
                else: del eq[x.slot]
                if v>bs: bs=v; best=x
            if not best: break
            old=eq.get(best.slot); eq[best.slot]=best; gold-=best.gold*10; spent+=best.gold*10; gold+=old.gold if old else 0
        for _ in range(n*2):       # sekitar 2x minimum musuh per level (grinding wajar)
            f,lv,_a=foe(L); drops,g=roll_loot(f,cls,pol); kills+=1; gold+=g
            if pol!='asli':
                ch,b0,b1,step,el,eb,sh=(CH[pol]+(1,0))[:7]; e=random.random()<el; streak=min(streak+1,10+1) if random.random()<.8 else 1; luck=min(1,(streak-1)*step)
                if random.random()<(eb if e else b0+b1*luck):
                    x=pick(max(1,lv+sh),cls)
                    if x: r=rarity(.6 if e and pol=='v1' else .3 if e else luck,pol); r=max(r,2) if e else r; drops.append(magic(x,r,pol))
            for x in drops:
                got[x.r if 0<=x.slot<10 else -1]+=1
                if not 0<=x.slot<10 or x.type not in NUSE[cls]: gold+=x.gold; continue
                P0=player(L,eq,cls); m0=fight(P0,eq,ref(L)); old=eq.get(x.slot); eq[x.slot]=x; m1=fight(player(L,eq,cls),eq,ref(L))
                if m1[1]/m1[0]>m0[1]/m0[0]: gold+=old.gold if old else 0
                else:
                    gold+=x.gold
                    if old: eq[x.slot]=old
                    else: del eq[x.slot]
    return res,got
if __name__=='__main__':
    only=sys.argv[3] if len(sys.argv)>3 else None
    pols=(sys.argv[1] if len(sys.argv)>1 else 'asli,v1,v2').split(','); N=int(sys.argv[2]) if len(sys.argv)>2 else 40; marks=(5,10,20,30,40,50)
    for cls in((only,) if only else ('warrior','rogue')):
        base={}
        for pol in pols:
            R=[run(pol,cls,s,marks) for s in range(N)]; print(f'\n== {cls} / {pol}  (median {N} permainan)')
            print(' Lv  TTK   tahan  margin  xAsli  DPS   HP  hindar crit parry res  def   gold(xAsli)  slot biasa/ist/lgk/psk/lgd')
            for L in marks:
                m={k:st.median(r[0][L][k] for r in R) for k in R[0][0][L]}; mean={k:st.mean(r[0][L][k] for r in R) for k in('r0','r1','r2','r3','r4')}
                if pol=='asli': base[L]=m
                b=base.get(L,m)
                print(f"{L:3} {m['ttk']:5.1f} {m['surv']:6.1f} {m['margin']:7.2f} {m['margin']/b['margin']:5.2f}x {m['dps']:6.0f} {m['hp']:5.0f} {m['evade']:5.0f}% {m['crit']:4.0f} {m['parry']:4.0f} {m['res']:4.0f} {m['df']:5.0f} {m['gold']:7.0f} ({m['gold']/max(1,b['gold']):.2f}x)  "+'/'.join(f"{mean['r%d'%k]:.1f}" for k in range(5)))
            c=sum((r[1] for r in R),collections.Counter()); t=sum(v for k,v in c.items() if k>=0); k=R[0][0][50]['kills']; print('   drop perlengkapan per 100 musuh:',{('biasa','istimewa','langka','pusaka','legenda')[q]:round(100*c[q]/N/k,2) for q in range(5)})
