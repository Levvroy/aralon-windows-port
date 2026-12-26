// HANYA build diagnosa: uji Tahap 1. Mode "t1" dan "kill <langkah>".
using System; using System.Collections; using System.IO; using System.Reflection; using UnityEngine;
public static class PortT1 {
  const BindingFlags BF=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
  static IEnumerator run; static float until; public static string Dir; public static Action<string> W;
  static byte[] R(string n){ string f=Path.Combine(FileMgr.docPath,n); return File.Exists(f)?File.ReadAllBytes(f):new byte[0]; }
  static bool Eq(byte[] a,byte[] b){ if(a.Length!=b.Length||a.Length==0) return false; for(int i=0;i<a.Length;i++) if(a[i]!=b[i]) return false; return true; }
  public static void Tick(string[] mode){ if(run==null) run= mode[0]=="kill"?Kill(mode[1]):mode[0]=="vista"?Vista(mode[1].Split(',')):All(); if(Time.realtimeSinceStartup<until) return; try{ if(run.MoveNext()&&run.Current is float) until=Time.realtimeSinceStartup+(float)run.Current; }catch(Exception e){ W("DIAGERR "+e); run=Empty(); } }
  static IEnumerator Empty(){ Application.Quit(); while(true) yield return 1f; }
  static readonly string[] P={"autosave_world.bin","autosave_player.bin"};
  static IEnumerator Kill(string st){ yield return 2f; StateMgr.instance.gameTick+=5; StateMgr.instance.player.transform.position+=Vector3.right*0.3f;
    for(int i=0;i<2;i++) File.WriteAllBytes(Dir+"/old_"+P[i],R(P[i]));
    PortSaveCore.Probe=delegate(string s){ for(int i=0;i<2;i++) if(File.Exists(Path.Combine(FileMgr.docPath,P[i]+".tmp"))) File.Copy(Path.Combine(FileMgr.docPath,P[i]+".tmp"),Dir+"/new_"+P[i],true); if(s==st) System.Diagnostics.Process.GetCurrentProcess().Kill(); };
    StateMgr.instance.SaveGame(FileMgr.AUTOSAVE_INDEX); W("kill tidak terjadi"); }
  static void Shot(string n){ Application.CaptureScreenshot(Dir+"/"+n+".png"); }
  static int Pets(string id){ int n=0; foreach(ActorNPC a in StateMgr.instance.npcListAll) if(a!=null&&a.isPet&&a.npc.id==id) n++; return n; }
  static IEnumerator All(){
    yield return 2f; StateMgr s=StateMgr.instance; ActorPlayer p=s.player; GameDataMgr g=(GameDataMgr)UnityEngine.Object.FindObjectOfType(typeof(GameDataMgr));
    foreach(string st in new string[]{"tmp0","tmp1","jurnal","ganti0","ganti1"}){
      byte[] a0=R(P[0]),a1=R(P[1]); byte[][] nw=new byte[2][]; s.gameTick+=5; p.transform.position+=Vector3.right*0.3f; bool threw=false;
      PortSaveCore.Probe=delegate(string q){ for(int i=0;i<2;i++) if(File.Exists(Path.Combine(FileMgr.docPath,P[i]+".tmp"))) nw[i]=R(P[i]+".tmp"); if(q==st) throw new Exception("SUNTIK"); };
      try{ s.SaveGame(FileMgr.AUTOSAVE_INDEX); }catch(Exception){ threw=true; } PortSaveCore.Probe=null;
      typeof(PortSaveCore).GetField("slot",BF).SetValue(null,null); typeof(PortSaveCore).GetField("have",BF).SetValue(null,0); PortSaveCore.Recover(FileMgr.docPath);
      bool wantOld=st.StartsWith("tmp"); bool ok=threw&&(wantOld?Eq(R(P[0]),a0)&&Eq(R(P[1]),a1):Eq(R(P[0]),nw[0])&&Eq(R(P[1]),nw[1])); int left=Directory.GetFiles(FileMgr.docPath,"autosave*").Length;
      W((ok&&left==2?"LULUS":"GAGAL")+" save terputus di "+st+": "+(wantOld?"lama":"baru")+" utuh="+ok+", file="+left); yield return 0.05f; }
    float t0=Time.realtimeSinceStartup; for(int i=0;i<10;i++) s.SaveGame(FileMgr.AUTOSAVE_INDEX); W("waktu per save "+((Time.realtimeSinceStartup-t0)*100).ToString("0.0")+" ms");
    // Unstick
    Vector3 A=p.transform.position; yield return 0.5f; object tr=typeof(PortScene).GetField("trail",BF).GetValue(null); int hp=p.currentHealth; W("playing="+PortWin.Playing+" jejak="+((ICollection)tr).Count+" grounded="+p.grounded);
    p.transform.position=A+Vector3.forward*6f+Vector3.up*3f; PortScene.Unstick(); yield return 1f;
    W("unstick jejak: jarak ke titik awal "+Vector3.Distance(p.transform.position,A).ToString("0.00")+", hp "+hp+"->"+p.currentHealth); ((IList)tr).Clear(); typeof(ActorPlayer).GetField("fallStart",BF);
    Vector3 B=p.transform.position; ((IList)tr).Clear(); PortScene.Unstick(); yield return 1.2f; W("unstick tanpa jejak: pindah "+Vector3.Distance(p.transform.position,B).ToString("0.0")+" m, y="+p.transform.position.y.ToString("0.0")+" grounded="+p.grounded+" hp="+p.currentHealth); p.transform.position=A;
    // Companion
    string id=((ActorNPC)s.npcListAll[0]).npc.id; p.addHenchman(id); string home=Application.loadedLevelName; W("companion "+id+" di "+home);
    foreach(string z in new string[]{"ContSouth","ContWest"}){ g=(GameDataMgr)UnityEngine.Object.FindObjectOfType(typeof(GameDataMgr)); StateMgr.instance.TransitionToZone(z,Vector3.zero,0f,""); string was=Application.loadedLevelName; float w=Time.realtimeSinceStartup; while((Application.loadedLevelName==was||StateMgr.instance==null||StateMgr.instance.player==null)&&Time.realtimeSinceStartup-w<12f) yield return 0.2f; yield return 1f;
      UnityEngine.Object[] e=UnityEngine.Object.FindObjectsOfType(typeof(ZoneEntrance)); if(e.Length>0) StateMgr.instance.player.transform.position=((Component)e[0]).transform.position+Vector3.up;
      W("zona "+Application.loadedLevelName+": companion ikut="+Pets(id)+" henchman="+StateMgr.instance.player.getNumHenchman()); yield return 1.5f;
      foreach(Camera c in UnityEngine.Object.FindObjectsOfType(typeof(Camera))) W("cam "+c.name+" ortho="+c.orthographic+" fov="+c.fieldOfView+" far="+c.farClipPlane+" aktif="+c.enabled);
      foreach(float v in new float[]{1f,2f,3f}){ PortScene.View=v; yield return 1.5f; float a=Time.realtimeSinceStartup; int f=Time.frameCount; yield return 1.2f; W("view "+v+" far="+Camera.main.farClipPlane+" fog="+RenderSettings.fogDensity+"/"+RenderSettings.fog+"/"+RenderSettings.fogMode+" fps="+((Time.frameCount-f)/(Time.realtimeSinceStartup-a)).ToString("0")+" mem="+(GC.GetTotalMemory(false)>>20)); Shot(z+"_v"+v); yield return 0.4f; }
      PortScene.View=1f; PortScene.Fov=20f; yield return 0.5f; Shot(z+"_fov20"); yield return 0.4f; PortScene.Fov=0f; }
    foreach(int cap in new int[]{30,60,120,0}){ PortScene.Cap=cap; yield return 0.5f; float a=Time.realtimeSinceStartup; int f=Time.frameCount; yield return 1.5f; W("cap "+cap+" fps="+((Time.frameCount-f)/(Time.realtimeSinceStartup-a)).ToString("0.0")); }
    W("SELESAI"); Application.Quit(); while(true) yield return 1f; }
  static IEnumerator Vista(string[] zs){ yield return 1f;
    foreach(string z in zs){ StateMgr.instance.TransitionToZone(z,Vector3.zero,0f,""); string was=Application.loadedLevelName; float w=Time.realtimeSinceStartup; while((Application.loadedLevelName==was||StateMgr.instance==null||StateMgr.instance.player==null)&&Time.realtimeSinceStartup-w<12f) yield return 0.2f; yield return 0.6f;
      Vector3 c=Vector3.zero; UnityEngine.Object[] e=UnityEngine.Object.FindObjectsOfType(typeof(ZoneEntrance)); foreach(UnityEngine.Object o in e) c+=((Component)o).transform.position/e.Length;
      Vector3 at=((Component)e[0]).transform.position; ActorPlayer p=StateMgr.instance.player; p.transform.position=at+Vector3.up; yield return 0.8f;
      Camera m=Camera.main; foreach(MonoBehaviour b in m.GetComponents(typeof(MonoBehaviour))) if(b is CameraSmooth) b.enabled=false;
      Vector3 from=at+Vector3.up*35f, d=c-at; d.y=0; m.transform.position=from; m.transform.rotation=Quaternion.LookRotation(d.normalized+Vector3.down*0.18f);
      foreach(float v in new float[]{1f,2f,3f}){ PortScene.View=v; yield return 0.8f; float a=Time.realtimeSinceStartup; int f=Time.frameCount; yield return 0.8f; W("vista "+z+" v"+v+" far="+m.farClipPlane+" fogOn="+RenderSettings.fog+" fps="+((Time.frameCount-f)/(Time.realtimeSinceStartup-a)).ToString("0")); Shot("vista_"+z+"_"+v); yield return 0.3f; } PortScene.View=1f; }
    W("SELESAI"); Application.Quit(); while(true) yield return 1f; }
}
