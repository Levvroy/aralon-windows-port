// T8: mode "t8": periksa isi Panduan terhadap data game, lalu foto semua halaman dalam dua bahasa. Berjalan di menu utama.
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using UnityEngine;
public static class PortT8
{
    static int at=-1; static string dir; static float t; static List<string> shots;
    static string Check()
    {
        GameDataLoader d=GameDataMgr.instance.gameDataLoader; string o=""; int bad=0,n=0; HashSet2 used=new HashSet2();
        foreach(CodexRole r in CodexData.Roles)
        {
            CharClass c=d.getCharClass(r.ClassId); if(c==null||c.name!=r.ClassName){ bad++; o+="KELAS "+r.ClassId+"\n"; continue; } AbilityGroup g=d.getAbilityGroup((string)c.abilityGroupList[0]);
            foreach(object x in g.abilityList){ string id=x as string; if(string.IsNullOrEmpty(id)||id==AbilityGroup.DEPENDENCY_BRIDGE) continue; Ability a=d.getAbility(id); foreach(bool lang in new bool[]{false,true}){ PortLang.Id=lang; Txt q; if(!CodexData.Skill.TryGetValue(PortCodex.Family(PortLang.En(a)),out q)){ bad++; o+="TANPA URAIAN "+a.name+"\n"; continue; } used.Add(PortCodex.Family(PortLang.En(a)));
                foreach(int k in new int[]{1,a.maxSkill}) try{ string s=string.Format(q.ToString(),PortCodex.Numbers(a,k)); n++; if(s.Contains(" 0 ")||s.Contains("+0")){ bad++; o+="NOL "+a.name+": "+s+"\n"; } if(!lang) o+="  "+r.ClassName+" | "+a.name+" "+k+" | "+s+" || "+a.getTextDesc(k).Replace("\n"," ")+"\n"; }catch(Exception e){ bad++; o+="ANGKA "+a.name+" "+e.Message+" ["+string.Join(",",PortCodex.Numbers(a,k))+"] "+a.getTextDesc(k)+"\n"; } } }
            foreach(PortCodex.PlanStep s in PortCodex.Schedule(d,r)){ n++; if(s.Error!=null){ bad++; o+="URUTAN "+r.ClassName+" "+s.Id+": "+s.Error+"\n"; } else o+="  plan "+r.ClassName+" Lv"+s.Done+" "+s.Id+" "+s.From+">"+s.To+"\n"; }
            List<string> ids=new List<string>(); foreach(CodexPhase f in r.Flow) ids.AddRange(f.Skills); foreach(string[] q in r.Traits) ids.AddRange(q); foreach(string raw in ids){ string id=raw.TrimStart('|'); n++; if(g.getAbilityIndex(id)<0){ bad++; o+="BUKAN MILIK "+r.ClassName+": "+id+"\n"; } }
            if(r.Traits.Length!=CodexData.TraitName.Length){ bad++; o+="BARIS "+r.ClassName+"\n"; } if(PortBuild.PathsFor(r.ClassName)==null){ bad++; o+="JALUR\n"; }
        }
        foreach(string k in CodexData.Skill.Keys) if(!used.Has(k)){ bad++; o+="URAIAN TIDAK TERPAKAI "+k+"\n"; }
        return "PERIKSA "+n+" SALAH "+bad+"\n"+o;
    }
    class HashSet2 { Dictionary<string,bool> d=new Dictionary<string,bool>(); public void Add(string s){ d[s]=true; } public bool Has(string s){ return d.ContainsKey(s); } }
    public static bool Tick(string folder)
    {
        dir=folder; float now=Time.realtimeSinceStartup; if(at<0){ if(now<3f) return false; bool was=PortLang.Id; File.WriteAllText(dir+"/panduan.txt",Check()); PortLang.Id=was; PortMenu m=(PortMenu)UnityEngine.Object.FindObjectOfType(typeof(PortMenu)); m.ShowGuide(); at=0; shots=new List<string>(); foreach(string l in new string[]{"en","id"}){ for(int r=0;r<5;r++) for(int b=0;b<5;b++) shots.Add(l+",0,"+r+","+b); for(int p=1;p<5;p++) shots.Add(l+","+p+",0,0"); shots.Add(l+",4,0,1"); } t=0; }
        if(now<t) return false; int i=at/2; if(i>=shots.Count){ Application.Quit(); return true; } string[] q=shots[i].Split(',');
        if(at%2==0){ PortLang.Id=q[0]=="id"; PortCodex.Page=int.Parse(q[1]); PortCodex.Role=int.Parse(q[2]); PortCodex.Picked=null; if(PortCodex.Page==4) PortCodex.GlossaryPage=int.Parse(q[3]); else PortCodex.Tab=int.Parse(q[3]); t=now+0.12f; } else { Application.CaptureScreenshot(dir+"/"+shots[i].Replace(',','_')+".png"); t=now+0.25f; } at++; return false;
    }
}
