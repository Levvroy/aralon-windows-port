# Pembaca gameData Aralon (format dari GameDataLoader.read*). Hanya membaca; aset tidak diubah.
import sys,struct,os
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..'); sys.path.insert(0,os.path.join(ROOT,'tools','apkport'))
from serialized import SerializedFile
S,I,F,B,T,L='S','I','F','B','T','L'
SCH={
'Quest':[('id',S),('name',S),('gold',I),('prereq',S),('minLevel',I),('itemOnAccept',S),('start',T),('progress',T),('end',T),('xp',I),('faction',I),('minFaction',I),('maxTicks',I),('flag',S),('journal',T),('items',L),('goals',L)],
'QuestGoal':[('id',S),('name',S),('type',I),('target',S),('qty',I)],
'Topic':[('id',S),('name',S),('text',T),('player',T),('recipe',S),('ability',S),('gold',I),('minLevel',I),('maxLevel',I),('minF',I),('maxF',I),('align',I),('questPrereq',S),('startQuest',S),('questActive',S),('questIncomplete',S),('flag',S),('flagReq',S),('topicPrereq',S),('fv',I),('script',S),('hench',I),('topics',L)],
'Npc':[('id',S),('name',S),('min',I),('max',I),('faction',S),('speed',F)]+[(k,I) for k in('str','agi','end','int','spi','def')]+[('greet',T),('warm',T),('taunt',T),('merchant',B),('unique',B),('loot',S),('invw',B),('model',S)]+[(k,I) for k in('rf','rp','ra','rw','ri')]+[('boss',B),('style',I),('labels',S),('humanoid',B),('topics',L),('qstart',L),('qend',L),('scripts',L)],
'Loot':[('id',S),('name',S),('min',I),('max',I),('slots',L)],
'LootSlot':[('id',S),('name',S),('pct',I),('filter',B),('stack',I),('items',L)],
'Effect':[('id',S),('name',S),('type',I),('minp',I),('maxp',I),('reapply',B),('revert',B),('data',S),('dint',I)],
'Item':[('id',S),('name',S),('slot',I),('power',I),('speed',F),('stack',I),('charges',I),('gold',I),('icon',I),('two',B),('type',I),('model',S),('ar',S),('aa',S),('range',F),('ps',S),('weight',F),('ability',S),('askill',I),('quest',S),('effects',L),('topics',L)],
}
def raw():
    f=SerializedFile(open(ROOT+'/data/91ec6b76ef3a1d34bbd1248823e581a1','rb').read()); return f.data(f.objects[0])
def load(kinds=None):
    b=raw(); out={}
    for k,sch in SCH.items():
        if kinds and k not in kinds: continue
        n=('com.gg.object.'+k).encode(); p=b.find(struct.pack('<i',len(n))+n)
        if p<0: raise SystemExit('tidak ada '+k)
        i=p+4+len(n)
        def rd(t):
            nonlocal i
            if t in(I,B): v=struct.unpack_from('<i',b,i)[0]; i+=4; return bool(v) if t==B else v
            if t==F: v=struct.unpack_from('<f',b,i)[0]; i+=4; return round(v,3)
            if t==S: l=struct.unpack_from('<i',b,i)[0]; assert 0<=l<20000,(k,i,l); v=b[i+4:i+4+l].decode('utf8'); i+=4+l; return v
            if t==T: rd(I); return rd(S)
            return [rd(S) for _ in range(rd(I))]
        c=rd(I); out[k]=[{a:rd(t) for a,t in sch} for _ in range(c)]
    return out
