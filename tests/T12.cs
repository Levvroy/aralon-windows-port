// T12: navigator diuji untuk semua tugas di setiap zona (dipanggil dari "loop ... map"), hanya di salinan uji. Setiap tugas dicoba pada tahap awal dan tahap serah.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using UnityEngine;
public static class PortT12
{
    public static void Dump(string dir,string zone)
    {
        StateMgr s=StateMgr.instance; ActorPlayer p=s.player; List<string> o=new List<string>(); Hashtable old=p.questMgr.htActiveQuest; ZoneInfo z=s.getZoneInfo(); float t0=Time.realtimeSinceStartup;
        PortNav.Forget(); o.Add(zone+"\tQ38\t"+p.achievementMgr.hasAchievement("gf_missing_husband")+" "+p.inventory.hasItem("I565")); foreach(Quest q in Quest.ListAll){ string n=q.name; if(n.StartsWith("OLD")||n.EndsWith("OLD")) continue; try{ p.questMgr.htActiveQuest=new Hashtable(); p.questMgr.addActiveQuest(q.id); PortNav.Tick(s,p,z); foreach(PortNav.Goal g in PortNav.All) o.Add(zone+"\tawal\t"+g.Debug);
            ArrayList gl=q.goalList; if(gl.Count>0){ q.goalList=new ArrayList(); try{ PortNav.Tick(s,p,z); foreach(PortNav.Goal g in PortNav.All) o.Add(zone+"\tserah\t"+g.Debug); }finally{ q.goalList=gl; } } }catch(Exception e){ o.Add(zone+"\tGALAT\t"+q.id+" "+e.ToString().Replace("\n"," ")); } }
        // tahap naga: izin terbang dan segel kuil sudah dimiliki
        if(zone=="ContDesert"||zone=="Outlands"){ string[] st={"izin","segel","pulau"}; Vector3 at=p.transform.position; for(int i=0;i<3;i++){ if(i==0){ p.achievementMgr.ensureAchievement("TP80_take_me_to_d",Achievement.ACHIEVEMENT_TYPE_TOPIC); p.achievementMgr.ensureAchievement("gf_icefang_fly",Achievement.ACHIEVEMENT_TYPE_GAME_FLAG); } if(i==1) p.inventory.addItemInstance(new ItemInstance(s.gameData.getItem("I572"))); if(i==2) p.transform.position=new Vector3(-590,-30,330); p.questMgr.htActiveQuest=new Hashtable(); p.questMgr.addActiveQuest(zone=="Outlands"?"Q16_shadowspire":"Q13_the_plan"); PortNav.Tick(s,p,z); o.Add(zone+"\tnaga-"+st[i]+"\t"+PortNav.Cur.Debug); } p.transform.position=at; }
        p.questMgr.htActiveQuest=old; o.Add(zone+"\tMS\t"+((Time.realtimeSinceStartup-t0)*1000f/o.Count).ToString("0.0")); File.AppendAllText(dir+"/quest.txt",string.Join("\n",o.ToArray())+"\n");
    }
}
