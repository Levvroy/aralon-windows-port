// T10: teks yang tertanam di scene dan data peta tiap zona (dipanggil dari mode "loop ... map").
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using UnityEngine;
public static class PortT10
{
    const BindingFlags BF=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static string E(string s){ return s.Replace("\r","").Replace("\n","\\n"); }
    public static void Dump(string dir,string zone)
    {
        List<string> o=new List<string>(); Dictionary<string,bool> seen=new Dictionary<string,bool>();
        foreach(UnityEngine.Object x in Resources.FindObjectsOfTypeAll(typeof(MonoBehaviour)))
        {
            MonoBehaviour b=(MonoBehaviour)x; if(b==null) continue; Type t=b.GetType(); if(t.Namespace!=null&&t.Namespace.StartsWith("Unity")) continue;
            foreach(FieldInfo f in t.GetFields(BF)){ object v=null; try{ v=f.GetValue(b); }catch(Exception){} string[] a=v is string?new string[]{(string)v}:v as string[]; if(a!=null) foreach(string s in a) if(!string.IsNullOrEmpty(s)){ string k="S\t"+t.Name+"."+f.Name+"\t"+E(s); if(!seen.ContainsKey(k)){ seen[k]=true; o.Add(zone+"\t"+k); } } }
            if(b is Activatable||b is ZoneEntrance||b is LootableChest){ string k="N\t"+t.Name+"\t"+E(b.gameObject.name); if(!seen.ContainsKey(k)){ seen[k]=true; o.Add(zone+"\t"+k); } }
            if(b is MapInfo){ MapInfo m=(MapInfo)b; o.Add(zone+"\tM\t"+t.Name+"\t"+m.myMethod+" world="+m.worldRect+" map="+m.mapRect+" off="+m.dirOffset+" mul="+m.dirMultiply); }
            if(b is MapLabels){ MapLabels m=(MapLabels)b; for(int i=0;i<m.labels.Length;i++) o.Add(zone+"\tL\t"+m.labels[i]+"\t"+m.labelPosition[i]); }
        }
        foreach(UnityEngine.Object q in UnityEngine.Object.FindObjectsOfType(typeof(ZoneEntrance))){ ZoneEntrance e=(ZoneEntrance)q; o.Add(zone+"\tD\t"+e.targetZoneId+"\t"+e.isTargetTemplate+"\t"+e.isTemplateExit+"\t"+e.templateNpcId1+","+e.templateNpcId2+","+e.templateNpcId3+","+e.templateNpcId4+"\t"+e.templateChestId1+","+e.templateChestId2+","+e.templateChestId3+","+e.templateChestId4+"\t"+E(e.gameObject.name)); }
        foreach(UnityEngine.Object q in Resources.FindObjectsOfTypeAll(typeof(SpawnPoint))){ SpawnPoint e=(SpawnPoint)q; if(e.npcIds!=null) o.Add(zone+"\tP\t"+string.Join(",",e.npcIds)); }
        foreach(UnityEngine.Object q in Resources.FindObjectsOfTypeAll(typeof(ActorNPC))){ ActorNPC e=(ActorNPC)q; if(!string.IsNullOrEmpty(e.npcId)) o.Add(zone+"\tP\t"+e.npcId); }
        foreach(UnityEngine.Object q in Resources.FindObjectsOfTypeAll(typeof(LootableChest))){ LootableChest e=(LootableChest)q; if(!string.IsNullOrEmpty(e.lootId)) o.Add(zone+"\tC\t"+e.lootId); }
        List<string> nv=new List<string>(); foreach(UnityEngine.Object q in Resources.FindObjectsOfTypeAll(typeof(MonoBehaviour)))
        {
            MonoBehaviour b=(MonoBehaviour)q; if(b==null) continue; string t=b.GetType().Name, h=b.transform.position.ToString("0")+"\t"+E(b.gameObject.name)+"\tpar="+(b.transform.parent!=null?b.transform.parent.name:"")+"\taktif="+b.gameObject.activeInHierarchy+"\t";
            if(b is CutSceneActivator){ CutSceneActivator c=(CutSceneActivator)b; string n=""; if(c.objCutScene!=null) foreach(Component k in c.objCutScene.GetComponents(typeof(CutScene))) n+=k.GetType().Name+" "; h+=n+"quest="+c.conditionQuestActive+" jam="+c.hourStart+"-"+c.hourEnd; }
            else if(b is GameFlagZone) h+=((GameFlagZone)b).gameFlag; else if(b is GameFlagOnItem) h+=((GameFlagOnItem)b).itemId+" "+((GameFlagOnItem)b).gameFlag; else if(b is LocationMsg) h+=((LocationMsg)b).locName; else if(b is FishingSpot) h+=string.Join(",",((FishingSpot)b).catchItemIds);
            else if(b is CutScene||b is IowenTomb||b is FatherGrave||b is DragonMountSpawner||b is CraftStation||b is Gate||b is SecretDoor){ foreach(FieldInfo f in t=="CraftStation"||t=="DragonMountSpawner"||t=="Gate"||t=="SecretDoor"?b.GetType().GetFields():new FieldInfo[0]) if(f.FieldType==typeof(string)||f.FieldType==typeof(int)||f.FieldType==typeof(bool)||f.FieldType.IsEnum) h+=f.Name+"="+f.GetValue(b)+" "; }
            else if(b is ZoneEntrance){ ZoneEntrance e=(ZoneEntrance)b; h+=e.targetZoneId+" kunci="+e.lockLevel+" item="+e.keyItemId+" jamkunci="+e.hourLocked+"-"+e.hourUnlocked+" ke="+e.targetPos.ToString("0")+" npc="+e.templateNpcId1+","+e.templateNpcId2+","+e.templateNpcId3+","+e.templateNpcId4+" peti="+e.templateChestId1+","+e.templateChestId2+","+e.templateChestId3+","+e.templateChestId4+" kunciPeti="+e.templateLockLevel+"/"+e.templateItemIdKey; }
            else if(b is LootableChest){ LootableChest c=(LootableChest)b; h+=c.lootId; foreach(FieldInfo f in b.GetType().GetFields()) if(f.Name.ToLower().Contains("lock")||f.Name.ToLower().Contains("key")||f.Name.ToLower().Contains("tag")) h+=" "+f.Name+"="+f.GetValue(b); }
            else if(b is SpawnPoint){ SpawnPoint c=(SpawnPoint)b; h+=string.Join(",",c.npcIds)+" tag="+c.npcTemplateTag+" jam="+c.hourStart+"-"+c.hourEnd+" quest="+c.conditionHasQuestId+" tuntas="+c.conditionCompletedQuestId+" belum="+c.conditionNotCompletedQuestId+" flag="+c.conditionGameFlag+" bukan="+c.conditionNotGameFlag+" persen="+c.percentSpawn; }
            else if(b is ActorNPC&&!string.IsNullOrEmpty(((ActorNPC)b).npcId)) h+=((ActorNPC)b).npcId; else continue;
            nv.Add(zone+"\t"+t+"\t"+h);
        }
        File.AppendAllText(dir+"/nav.txt",string.Join("\n",nv.ToArray())+"\n");
        ZoneInfo z=StateMgr.instance.getZoneInfo(); Transform p=StateMgr.instance.player.transform; Bounds w=new Bounds(p.position,Vector3.zero); int r=0,obor=0; foreach(UnityEngine.Object q in UnityEngine.Object.FindObjectsOfType(typeof(Renderer))){ Renderer c=(Renderer)q; if(c.bounds.size.magnitude<400f&&c.bounds.size.magnitude>1f){ w.Encapsulate(c.bounds); r++; } }
        bool has=z.findMapInfo(); o.Add(zone+"\tZ\t"+z.zoneName+"\tmap="+z.zoneMap+"\tada="+has+"\ttemplate="+z.isTemplateZone+"\tluar="+z.isOutdoor+"\tpos="+p.position+"\tuv="+(has?z.getMapCoordinates(p.position).ToString():"-")+"\tbounds="+w.min+w.max+"\trend="+r+"\tpintu="+UnityEngine.Object.FindObjectsOfType(typeof(ZoneEntrance)).Length+"\tnpc="+UnityEngine.Object.FindObjectsOfType(typeof(ActorNPC)).Length);
        File.AppendAllText(dir+"/scene.txt",string.Join("\n",o.ToArray())+"\n");
    }
}
