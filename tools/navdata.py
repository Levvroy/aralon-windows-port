# Membuat shim/PortMapData.cs dari dump scene (nav.txt dan scene.txt dari tests/T10.cs): zona, ruangan di balik pintu, dan titik khusus tugas. Hanya berisi ID, nama tempat, dan koordinat.
import re,sys,collections
nz=lambda z:re.sub('Low2?$','',z)
R=[l.rstrip('\n').split('\t') for l in open(sys.argv[1],encoding='utf8')]; Z={}
for l in open(sys.argv[2],encoding='utf8'):
    r=l.rstrip('\n').split('\t')
    if r[1]=='Z' and nz(r[0])==r[0]: Z[r[0]]=(r[2],r[5]=='template=True')
canon={z.lower():z for z in Z}
D=collections.defaultdict(list);N=collections.defaultdict(set);C=collections.defaultdict(set);rooms=[];names={};craft=collections.defaultdict(set);S=[]
for r in R:
    z,t,pos,nm=r[:4]; info=r[6] if len(r)>6 else ''
    if nz(z)!=z: continue
    p=','.join(x.strip() for x in pos.strip('()').split(','))
    if t=='ZoneEntrance':
        m=re.match(r'(\S*) kunci=.* npc=(.*) peti=(.*) kunciPeti',info); tz=nz(m[1]); tz=canon.get(tz.lower(),tz); ns=[x for x in m[2].split(',') if x]; cs=[x for x in m[3].split(',') if x and x!='L8_empty']
        if not tz or tz=='Arena': continue      # Arena tidak ada scene-nya
        if Z.get(tz,('',True))[1]: rooms.append([z,tz,nm,ns,cs])
        else:
            if tz not in D[z]: D[z].append(tz)
            if nm not in('zone','Exit','exit'): names.setdefault(tz,nm)
    elif t=='SpawnPoint' and not Z[z][1]:
        if z=='Palace' and 'gf_won_game' in info and 'flag=gf_won_game' in info: N[z].add('N92?'); continue
        N[z]|={x for x in info.split(' tag=')[0].split(',') if x}
    elif t=='ActorNPC' and not Z[z][1] and info: N[z].add(info)
    elif t=='LootableChest' and not Z[z][1]:
        i=info.split(' ')[0]
        if i and i!='L8_empty': C[z].add(i)
    elif t=='CraftStation':
        k=re.search(r'craftStationType=(\w+)',info)[1]; k={'COOKING_FIRE':'1','FORGE':'2','WORK_TABLE':'3'}.get(k)
        if k: craft[z].add('craft'+k)
    elif t=='FishingSpot': S+=[('fish:'+i,z,p,'') for i in set(info.split(','))]
    elif t=='GameFlagOnItem': i,f=info.split(' '); S.append((f,z,p,i))
    elif t=='GameFlagZone': S.append((info,z,p,''))
    elif t=='LocationMsg': S.append(('loc:'+info,z,p,''))
    elif t=='FatherGrave': S.append(('CutSceneSpeakFather',z,p,''))
    elif t=='IowenTomb': S.append(('CutSceneSpeakSpirit',z,p,''))
    elif t=='CutSceneMerificusPalace': S.append((t,z,p,''))
    elif t=='CutSceneActivator' and 'CutSceneHedgeMeeting' in info: S.append(('CutSceneHedgeMeeting',z,p,''))
    elif t=='CutSceneActivator' and 'EncounterBanditRaid' in info: S.append(('Encounter_BanditRaid',z,p,'21-5'))
N['Palace'].discard('N92')
o=['// Aralon - Windows port with added gameplay features by Levvroy - https://github.com/Levvroy','// Dibuat otomatis oleh lang/navdata.py dari isi scene (diag/v2/T10.cs). Hanya ID, nama tempat, dan koordinat.','public static class PortMapData','{','    // zona|nama|zona tujuan pintunya|NPC|peti dan meja kerja','    public static readonly string[] Zones = {']
q=lambda s:s.replace('\\','\\\\').replace('"','\\"')
for z in sorted(Z):
    if Z[z][1]: continue
    o.append('        "'+q('|'.join([z,Z[z][0] or names.get(z,''),','.join(sorted(D[z])),','.join(sorted(N[z])),','.join(sorted(C[z]|craft[z]))]))+'",')
o+=['    };','    // zona luar|zona ruangan|nama|NPC|peti dan meja kerja','    public static readonly string[] Rooms = {']
for z,t,nm,ns,cs in rooms: o.append('        "'+q('|'.join([z,t,nm,','.join(dict.fromkeys(ns)),','.join(list(dict.fromkeys(cs))+sorted(craft[t]))]))+'",')
o+=['    };','    // kunci|zona|x,y,z|benda yang dibutuhkan atau jam','    public static readonly string[] Spots = {']
for s in sorted(set(S)): o.append('        "'+q('|'.join(s))+'",')
o+=['    };','}']
open('src/PortMapData.cs','w',encoding='utf8',newline='\n').write('\n'.join(o)+'\n')
print(len(Z),'zona',len(rooms),'ruangan',len(set(S)),'titik'); print('ruangan berpintu lagi:',{z:v for z,v in D.items() if Z[z][1]},[r[:3] for r in rooms if Z[r[0]][1]])
id_=open('game/lang/id.txt',encoding='utf8').read(); al={Z[z][0] or names.get(z,'') for z in Z if not Z[z][1]}|{r[2] for r in rooms}
print('nama tanpa terjemahan:',sorted(a for a in al if a and '\nui/'+a.replace('=','\\=')+'=' not in id_)); print('zona tanpa nama',[z for z in Z if not Z[z][1] and not(Z[z][0] or names.get(z))])
