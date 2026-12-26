// HANYA untuk build diagnosa. mode.txt: "bench <detik>" (diam di save) atau "loop <menit> <foto 0/1> <detik per zona>".
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using UnityEngine;
public static class PortDiag { static bool defWas;
  static string[] zones, mode; static int i=-1, loop=1, errs; static string level=""; static float t0, start, last; static int step; static List<float> ft=new List<float>(); static bool init;
  static Type T(string n){ foreach(Assembly a in AppDomain.CurrentDomain.GetAssemblies()){ Type t=a.GetType(n); if(t!=null) return t; } return null; }
  static string Dir { get { return Application.dataPath+"/../diag"; } }
  static void W(string s){ File.AppendAllText(Dir+"/sweep.txt", (Time.realtimeSinceStartup-start).ToString("0.0")+"\t"+s+"\r\n"); }
  static string Stats(){ ft.Sort(); int n=ft.Count; if(n<5) return "n="+n; float s=0; foreach(float f in ft) s+=f;
    return "fps="+(n/s).ToString("0")+"\tp99="+(ft[(int)(n*0.99f)]*1000).ToString("0.0")+"ms\tmax="+(ft[n-1]*1000).ToString("0.0")+"ms\tgc="+(GC.GetTotalMemory(false)/1048576)+"MB\terr="+errs; }
  public static void Tick(object self){
    float now=Time.realtimeSinceStartup, d=now-last; last=now;
    try {
      if(!init){ init=true; start=now; File.WriteAllText(Dir+"/started",""); mode=File.ReadAllText(Dir+"/mode.txt").Trim().Split(' '); if(mode[0]=="loop") zones=File.ReadAllLines(Dir+"/zones.txt"); Application.runInBackground=true;
        Application.RegisterLogCallback(delegate(string c,string s,LogType t){ if(t==LogType.Exception){ errs++; File.AppendAllText(Dir+"/exc.txt",(i>=0?zones[i]:"-")+"\t"+c+"\t"+s.Replace("\n"," | ")+"\r\n"); } }); }
      { object pl=self.GetType().GetField("player",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(self); if(pl!=null){ bool df=(bool)pl.GetType().GetField("isDefend").GetValue(pl); if(df!=defWas){ defWas=df; W("isDefend="+df); } } }
      if(mode[0]=="t11"){ PortT11.Dir=Dir; PortT11.W=W; PortT11.Tick(mode); return; }
      if(mode[0]=="t2"||mode[0]=="q"){ PortT2.Dir=Dir; PortT2.W=W; PortT2.Tick(mode); return; }
      if(mode[0]=="t6"){ PortT6.Dir=Dir; PortT6.W=W; PortT6.Tick(mode); return; }
      if(mode[0]=="t5"){ PortT5.Dir=Dir; PortT5.W=W; PortT5.Tick(mode); return; }
      if(mode[0]=="t4"){ PortT4.Dir=Dir; PortT4.W=W; PortT4.Tick(mode); return; }
      if(mode[0]=="probe"||mode[0]=="t3"){ PortT3.Dir=Dir; PortT3.W=W; PortT3.Tick(mode); return; }
      if(mode[0]=="t1"||mode[0]=="vista"||mode[0]=="kill"){ PortT1.Dir=Dir; PortT1.W=W; PortT1.Tick(mode); return; }
      if(mode[0]=="bench"){ if(now-start>3f) ft.Add(d); if(now-start>3f+float.Parse(mode[1])){ W("BENCH\t"+Stats()); Application.Quit(); mode[0]="x"; } return; }
      if(mode[0]!="loop") return; float hold=float.Parse(mode[3]);
      string lv=Application.loadedLevelName+self.GetHashCode(); if(level!=lv){ level=lv; t0=now; step=0; ft.Clear(); }
      float dt=now-t0;
      if(step==0 && dt>0.8f){ step=1; if(i>=0){ if(mode.Length>4) Map(); Place(self); } }
      if(step==1 && dt>1.4f) ft.Add(d);
      if(step==1 && dt>hold){ step=2; if(i>=0) W("OK\t"+loop+"\t"+zones[i]+"\t"+Stats()); if(mode[2]=="1") File.WriteAllText(Dir+"/shot_"+(i>=0?zones[i]:"x"),""); }
      if(step==2 && dt>hold+(mode[2]=="1"?1.2f:0.1f)){ step=3; i++; if(i>=zones.Length){ i=0; loop++; } if(now-start>float.Parse(mode[1])*60f || ((mode[2]=="1"||mode.Length>4) && loop>1)){ W("SELESAI"); Application.Quit(); return; }
          UnityEngine.Object g=UnityEngine.Object.FindObjectOfType(T("GameDataMgr")); T("GameDataMgr").GetMethod("TransitionToZone").Invoke(g,new object[]{zones[i],Vector3.zero,0f,""}); }
    } catch(Exception e){ W("DIAGERR\t"+(i>=0&&zones!=null&&i<zones.Length?zones[i]:"-")+"\t"+e.GetType().Name+" "+e.Message); step=2; }
  }
  // Dipanggil dari GuiMgr.Update: di menu utama, foto menu (mode t3) lalu lanjutkan simpanan terakhir tanpa mouse.
  static int ms; static float mt;
  public static void Menu(){ if(PortT11.Luar){ PortT11.TickLuar(); return; } if(Application.loadedLevelName!="MainMenu"||ms>8) return; if(File.ReadAllText(Dir+"/mode.txt").StartsWith("t8")){ Application.runInBackground=true; try{ if(PortT8.Tick(Dir)) ms=9; }catch(Exception e){ ms=9; File.WriteAllText(Dir+"/panduan.txt","GAGAL "+e); Application.Quit(); } return; } float n=Time.realtimeSinceStartup; if(ms==0){ ms=1; mt=n; Application.runInBackground=true; return; } if(n-mt<1f) return; mt=n; bool shot=File.ReadAllText(Dir+"/mode.txt").StartsWith("t3");
    if(ms==1&&n<4f) return; Type pm=typeof(PortMenu); UnityEngine.Object o=UnityEngine.Object.FindObjectOfType(pm); MethodInfo tg=pm.GetMethod("Toggle",BindingFlags.Instance|BindingFlags.NonPublic);
    if(shot&&ms==1) Application.CaptureScreenshot(Dir+"/m1.png"); if(shot&&ms==2) tg.Invoke(o,null); if(shot&&ms==3) Application.CaptureScreenshot(Dir+"/m2.png"); if(shot&&ms==4) tg.Invoke(o,null); if(shot&&ms==5) { PortT3.Dir=Dir; PortMenu.Ask(new PortT3Ask(),"Taryn"); mt=n+(File.Exists(Dir+"/tunggu")?7f:0f); }; 
    if(shot&&ms==6) Application.CaptureScreenshot(Dir+"/m3.png");
    ms=shot?ms+1:9; if(ms>=8){ ms=9; ((GameDataMgr)UnityEngine.Object.FindObjectOfType(typeof(GameDataMgr))).LoadGameFull(new FileMgr().getMostRecentGameIndex()); } }
  static void Map(){ PortT10.Dump(Dir,zones[i]); PortT12.Dump(Dir,zones[i]); string t="",b=""; int fish=UnityEngine.Object.FindObjectsOfType(typeof(FishingSpot)).Length,cl=UnityEngine.Object.FindObjectsOfType(typeof(Climbable)).Length,wa=UnityEngine.Object.FindObjectsOfType(typeof(DeepWater)).Length,ho=0; foreach(UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(RidableHorse))) if(((RidableHorse)o).trackStart==null) ho++;
    foreach(UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ZoneEntrance))){ ZoneEntrance z=(ZoneEntrance)o; t+=z.targetZoneId+(z.isTargetTemplate?"*":"")+","; } foreach(UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(SpawnPoint))){ SpawnPoint q=(SpawnPoint)o; if(q.npcIds!=null) foreach(string n in q.npcIds){ Npc x=StateMgr.instance.gameData.getNpc(n); if(x!=null&&x.isBoss) b+=x.name+","; } } File.AppendAllText(Dir+"/map.txt",zones[i]+"|pintu "+t+"|bos "+b+"|panjat "+cl+"|air "+wa+"|pancing "+fish+"|kuda "+ho+"\r\n"); }
  static void Place(object self){
    Component p=(Component)self.GetType().GetField("player",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(self);
    UnityEngine.Object[] e=UnityEngine.Object.FindObjectsOfType(T("ZoneEntrance")); if(e.Length==0) return;
    p.transform.position=((Component)e[0]).transform.position+Vector3.up*1.0f; }
}
