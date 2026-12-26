// T11: uji bahasa dan minimap. "t11 teks" = semua data lewat kode tampilan asli, "t11 tab" = foto layar menu, "t11 peta <ukuran> <zona,...>" = foto minimap, "t11 save" = isi save.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Reflection; using UnityEngine;
public static class PortT11
{
    const BindingFlags BF=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic; public static string Dir; public static Action<string> W; static StateMgr s; static ActorPlayer p; static float until; static IEnumerator run; static readonly Stack<IEnumerator> st=new Stack<IEnumerator>();
    public static void Tick(string[] m){ if(run==null) run=Go(m); float now=Time.realtimeSinceStartup; if(now<until) return; try{ while(true){ if(!run.MoveNext()){ if(st.Count>0){ run=st.Pop(); continue; } return; } object c=run.Current; if(c is IEnumerator){ st.Push(run); run=(IEnumerator)c; continue; } if(c is float) until=now+(float)c; return; } }catch(Exception e){ W("GAGAL "+e); Application.Quit(); until=now+99; } }
    static IEnumerator To(string z){ s=StateMgr.instance; s.TransitionToZone(z,Vector3.zero,0f,""); yield return 1f; float t=Time.realtimeSinceStartup; while((StateMgr.instance==null||StateMgr.instance==s||StateMgr.instance.player==null)&&Time.realtimeSinceStartup-t<15f) yield return 0.1f; yield return 0.8f; s=StateMgr.instance; p=s.player; }
    static void Shot(string n){ if(File.Exists(Dir+"/tanpafoto")) return; Application.CaptureScreenshot(Dir+"/"+n+".png"); }
    static IEnumerator Go(string[] m){ yield return 1.5f; s=StateMgr.instance; p=s.player; W("mulai "+Application.loadedLevelName); if(m[1]=="teks") Teks(); else if(m[1]=="tab") yield return Tab(); else if(m[1]=="peta") yield return Peta(m); else if(m[1]=="save") yield return Save(); else if(m[1]=="tulis"){ yield return Save(); s.SaveGame(FileMgr.AUTOSAVE_INDEX); yield return 1f; yield return To("ContSouthStart"); yield return Save(); s.SaveGame(FileMgr.AUTOSAVE_INDEX); yield return 1f; } else if(m[1]=="fps") yield return Fps(m[2]); else if(m[1]=="f10") yield return F10(); else if(m[1]=="nav") yield return Nav(m); else if(m[1]=="bicara") yield return Bicara(m[2],m[3].Split(',')); else if(m[1]=="buat") yield return Buat(m[2]); W("SELESAI"); Application.Quit(); while(true) yield return 1f; }
    public static bool Luar; static string[] mo; public static void TickLuar(){ if(Luar) Tick(mo); }
    static List<GuiElement2D> Btn(){ List<GuiElement2D> l=new List<GuiElement2D>(); foreach(DictionaryEntry g in Groups()){ GuiElementGroup q=(GuiElementGroup)g.Value; if(q.isHidden) continue; foreach(object o in (IEnumerable)q.list){ GuiElement2D e=(GuiElement2D)o; if(e!=null&&e.isButton&&!e.hidden&&e.m_Text!=null&&e.handler!=null) l.Add(e); } } return l; }
    static IDictionary Groups(){ foreach(FieldInfo f in typeof(GuiMgr).GetFields(BF)){ object v=f.GetValue(f.IsStatic?null:GuiMgr.instance); IDictionary h=v as IDictionary; if(h!=null&&h.Count>0) foreach(object x in h.Values) if(x is GuiElementGroup) return h; else break; } return new Hashtable(); }
    static void List(string n){ string t=""; foreach(GuiElement2D e in Btn()) t+="["+e.m_Text.text.Replace("\n"," ")+"]"; W(n+" "+t); }
    static IEnumerator Bicara(string z,string[] ids)
    {
        yield return To(z); GuiOverlayGame ui=s.getGuiOverlayGame(); foreach(string id in ids){ ActorNPC n=null; foreach(UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(ActorNPC))) if(((ActorNPC)o).npc!=null&&((ActorNPC)o).npc.id==id) n=(ActorNPC)o; if(n==null){ W("tidak ada "+id); continue; }
            p.transform.position=n.transform.position+n.transform.forward*2f+Vector3.up*0.3f; yield return 1f; typeof(ActorPlayer).GetMethod("onTarget",BF,null,new Type[]{typeof(TargetInfo)},null).Invoke(p,new object[]{n.getExternalTargetInfo()}); yield return 0.2f; ui.elemDefaultAction.handler.onTouch(ui.elemDefaultAction); for(int w=0;w<5;w++){ yield return 0.9f; Shot("d_"+id+"_w"+w); string g=""; foreach(UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(GUIText))){ GUIText q=(GUIText)o; if(q.enabled&&q.text.Length>12) g+="{"+q.text.Replace("\n"," ")+" a="+q.material.color.a.ToString("0.0")+"}"; } W(id+" w"+w+" "+g); } List(id);
            for(int k=1;k<4;k++){ List<GuiElement2D> b=Btn(); if(b.Count==0) break; GuiElement2D e=b[0]; e.handler.onTouch(e); yield return 1.2f; List(id+" klik "+k); Shot("d_"+id+"_"+k); yield return 0.4f; } yield return To(z); ui=s.getGuiOverlayGame(); }
        ui.getGuiOverlayGameHandler().onProfile(); yield return 0.5f; GuiElement2D[] sl=(GuiElement2D[])typeof(GuiOverlayInventoryNew).GetField("slotElem",BF).GetValue(ui.guiInventoryNew); int c=0; foreach(GuiElement2D e in sl){ if(e==null||p.inventory.slot[e.m_UserDataInt].isEmpty) continue; if(c++>2) break; ui.guiInventoryNew.onTouch(e); yield return 0.5f; Shot("i_"+c); yield return 0.4f; }
    }
    static IEnumerator Buat(string lv){ Luar=true; mo=new string[]{"t11","buat"}; Application.LoadLevel("MainMenu"); yield return 3f; Shot("menu"); yield return 0.5f; Application.LoadLevel(lv); yield return 3f; for(int i=0;i<6;i++){ List("buat "+i); Shot("b_"+i); yield return 0.5f; GuiElement2D nx=null; foreach(GuiElement2D e in Btn()) if(e.m_Text.text=="Lanjut"||e.m_Text.text=="Next") nx=e; if(nx==null) break; nx.handler.onTouch(nx); yield return 1.5f; } }
    static IEnumerator Fps(string z){ yield return To(z); foreach(int k in new int[]{0,1,2,0,1,2}){ PortMap.Size=k; yield return 0.5f; int a=Time.frameCount; float t=Time.realtimeSinceStartup; yield return 3f; W(z+" minimap "+k+" fps "+((Time.frameCount-a)/(Time.realtimeSinceStartup-t)).ToString("0")); } }
    static IEnumerator F10(){ PortMenu o=(PortMenu)UnityEngine.Object.FindObjectOfType(typeof(PortMenu)); typeof(PortMenu).GetMethod("Toggle",BF).Invoke(o,null); for(int i=0;i<5;i++){ typeof(PortMenu).GetField("side",BF).SetValue(o,i); yield return 0.4f; Shot("f10_"+i); yield return 0.4f; } typeof(PortMenu).GetMethod("Toggle",BF).Invoke(o,null); yield return 0.3f; PortMap.Cycle(); yield return 0.5f; Shot("besar"); yield return 0.5f; }
    static void V(string x){ if(x!=null) PortLang.T(x); }
    static void Teks()
    {
        GameDataLoader d=s.gameData; int n=0, err=0; ItemSlotDetailInfo info=new ItemSlotDetailInfo(d);
        foreach(Item i in Item.ListAll){ if(i.name.StartsWith("OLD")) continue; try{ foreach(string id in i.slot>=0&&i.slot<10?new string[]{i.id,i.id+"~2abc",i.id+"~4abc"}:new string[]{i.id}){ Item q=d.getItem(id); info.fillInfo(new ItemInstance(q),true); foreach(string x in info.info) if(x!=null){ V(x); n++; } V(q.name); if(id!=i.id&&i.slot<10&&i.slot>=0&&n%97==0) W("contoh "+q.name); } }catch(Exception e){ if(err++<5) W("item "+i.id+" "+e.GetType().Name+" "+e.StackTrace.Split('\n')[0]); } }
        foreach(Ability a in Ability.ListAll){ try{ V(a.name); foreach(int k in new int[]{1,Mathf.Max(1,a.maxSkill)}) foreach(string l in a.getTextDesc(k).Split('\n')){ V(l); n++; } V(a.msgActivate); V(a.msgReceive); }catch(Exception e){ if(err++<5) W("ability "+a.id+" "+e.GetType().Name); } }
        foreach(Quest q in Quest.ListAll){ V(q.name); foreach(string g in q.goalList){ QuestGoal y=d.getQuestGoal(g); try{ V(y.getDesc(q)); n++; V(p.questMgr.getGoalStatusText(y)); }catch(Exception e){ if(err++<5) W("goal "+g+" "+e.GetType().Name); } } try{ V(p.questMgr.getQuestStatusText(q.id)); }catch(Exception){} }
        foreach(Npc x in Npc.ListAll) V(x.name); for(int h=0;h<24;h++) V(StateMgr.getTimeDesc(StateMgr.TICKS_PER_HOUR*h));
        foreach(DictionaryEntry e in d.htData){ if(e.Value is Recipe){ V(((Recipe)e.Value).name); V(((Recipe)e.Value).getCraftStationDesc()); } if(e.Value is Topic){ V(((Topic)e.Value).name); } }
        int run=0,tor=0,pole=0; foreach(Item i in Item.ListAll){ int r,k; if(PortForge.RuneAt(i,out r,out k)) run++; if(i.isTorch()) tor++; if(i.isFishingPole()) pole++; } int sum=0; foreach(Ability a in Ability.ListAll) if(PortLang.En(a).Contains("Summon")&&a.isFriendly()) sum++;
        W("teks "+n+" galat "+err+" rune "+run+" obor "+tor+" pancing "+pole+" panggil "+sum+" acak "+(PortForge.RandomRune(1)!=null)+" npc Practice Dummy="+d.getNpc("N183").name);
    }
    static IEnumerator Save()
    {
        W("nama "+p.charName+" kelas "+p.charClass+" lv "+p.level+" xp "+p.xp+" hp "+p.currentHealth+"/"+p.getMaxHealth()+" emas "+p.inventory.gold+" zona "+Application.loadedLevelName+" pos "+p.transform.position);
        string t=""; foreach(ItemSlot q in p.inventory.slot) if(!q.isEmpty) t+=q.itemInstance.item.id+"x"+q.quantity+" "; W("tas "+t); t=""; for(int i=0;i<10;i++) t+=p.getCurrentAttInt(i)+" "; W("atribut "+t);
        List<string> a=new List<string>(); foreach(FieldInfo f in p.achievementMgr.GetType().GetFields(BF)){ IDictionary h=f.GetValue(p.achievementMgr) as IDictionary; if(h!=null) foreach(object k in h.Keys) a.Add(""+k); } a.Sort(); W("prestasi "+a.Count+" "+string.Join(";",a.ToArray())); ArrayList l=new ArrayList(); p.questMgr.fillActiveQuests(l); t=""; foreach(QuestInstance q in l) t+=q.quest.id+" "; W("tugas "+t+"| tuntas "+p.questMgr.getNumCompletedQuests()+" | jalur "+(PortBuild.PathsOf(p)!=null)); W("arah "+(PortNav.Cur==null?"-":PortNav.Cur.Debug)); yield return 0.1f;
    }
    static IEnumerator Tab()
    {
        Shot("0_main"); yield return 0.6f; GuiOverlayGame ui=s.getGuiOverlayGame(); ui.getGuiOverlayGameHandler().onProfile(); yield return 0.5f; int n=1;
        foreach(GuiElement2D e in ui.guiTabView.elemProfileTabs){ if(e==null||e.hidden||e.m_UserData2=="game") continue; ui.guiTabView.onTouch(e); yield return 0.5f; Shot(n+"_"+e.m_UserData2); n++; yield return 0.4f; }
    }
    // t11 nav zona@tugas,tugas;zona@tugas : ambil tugas (hanya di salinan), foto layar dan halaman peta, ganti tugas dengan T
    static IEnumerator Nav(string[] m)
    {
        foreach(string x in m[2].Split(';')){ string[] a=x.Split('@'); yield return To(a[0]); foreach(string q in a[1].Split(',')) foreach(Quest k in Quest.ListAll) if(k.id.StartsWith(q+"_")) p.questMgr.addActiveQuest(k.id); yield return 2.5f;
            for(int i=0;i<PortNav.All.Count&&i<3;i++){ PortNav.Step(i==0?0:1); yield return 1.3f; W(a[0]+" "+PortNav.Cur.Debug+" musuh="+PortNav.Cur.foes.Count); Shot("n_"+a[0]+"_"+i); yield return 0.4f; }
            GuiOverlayGame ui=s.getGuiOverlayGame(); ui.getGuiOverlayGameHandler().onProfile(); yield return 0.4f; foreach(GuiElement2D e in ui.guiTabView.elemProfileTabs) if(e!=null&&!e.hidden&&(string)e.m_UserData2=="map") ui.guiTabView.onTouch(e); yield return 1.2f; Shot("n_"+a[0]+"_peta"); yield return 0.4f; foreach(GuiElement2D e in ui.guiTabView.elemProfileTabs) if(e!=null&&!e.hidden&&(string)e.m_UserData2=="game") ui.guiTabView.onTouch(e); yield return 0.5f; }
    }
    static IEnumerator Peta(string[] m)
    {
        PortMap.Size=int.Parse(m[2]); W("arah awal "+(PortNav.Cur==null?"-":PortNav.Cur.Debug)); Shot("a_awal"); yield return 0.5f;
        foreach(string z in m[3].Split(',')){ yield return To(z); UnityEngine.Object[] e=UnityEngine.Object.FindObjectsOfType(typeof(ZoneEntrance)); if(e.Length>0){ Transform t=((Component)e[e.Length/2]).transform; p.transform.position=t.position+Vector3.up; } yield return 2.2f; W(z+" tujuan "+(PortNav.Cur==null?"-":PortNav.Cur.Debug)); Shot("p_"+z); yield return 0.5f; }
    }
}
