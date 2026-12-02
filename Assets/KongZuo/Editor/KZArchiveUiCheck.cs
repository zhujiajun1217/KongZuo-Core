#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using KongZuo;

[InitializeOnLoad]
public static class KZArchiveUiCheck
{
 const string Key="KZ_ArchiveCheck";static double next;static int phase;static KZHud hud;
 static int closed,solved;
 static bool screenshotRequested;
 static BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static KZArchiveUiCheck(){EditorApplication.playModeStateChanged+=Changed;}
 public static void Run()
 {
  Directory.CreateDirectory("Logs/ArchiveUI");
  SessionState.SetBool(Key,true);SessionState.EraseString(Key+"Error");
  SessionState.SetBool(Key+"HadSave",PlayerPrefs.HasKey("KongZuo.P0.Progress.v1"));
  SessionState.SetString(Key+"Save",PlayerPrefs.GetString("KongZuo.P0.Progress.v1",""));
  EditorSceneManager.OpenScene(KZSceneNames.ChapterOnePath,OpenSceneMode.Single);
  EditorApplication.isPlaying=true;
 }
 static void Changed(PlayModeStateChange state)
 {
  if(!SessionState.GetBool(Key,false))return;
  if(state==PlayModeStateChange.EnteredPlayMode){phase=0;next=EditorApplication.timeSinceStartup+3;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
  if(state==PlayModeStateChange.EnteredEditMode)
  {
   if(SessionState.GetBool(Key+"HadSave",false))PlayerPrefs.SetString("KongZuo.P0.Progress.v1",SessionState.GetString(Key+"Save",""));else PlayerPrefs.DeleteKey("KongZuo.P0.Progress.v1");
   PlayerPrefs.Save();SessionState.SetBool(Key,false);
   string error=SessionState.GetString(Key+"Error","");
   Debug.Log(error==""?"KZ_ARCHIVE_UI_CHECK_OK":error);
   EditorApplication.Exit(error==""?0:1);
  }
 }
 static void Set(string n,object value){typeof(KZHud).GetField(n,F).SetValue(hud,value);}
 static object Get(string n){return typeof(KZHud).GetField(n,F).GetValue(hud);}
 static void Call(string n){typeof(KZHud).GetMethod(n,F).Invoke(hud,null);}
 static void Assert(bool v,string msg){if(!v)throw new Exception(msg);}
 static bool Capture(string name)
 {
  if (screenshotRequested)
  {
   screenshotRequested = false;
   return true;
  }
  ScreenCapture.CaptureScreenshot("Logs/ArchiveUI/"+name+".png");
  screenshotRequested = true;
  next = EditorApplication.timeSinceStartup + .25;
  return false;
 }
 static void Tick()
 {
  if(EditorApplication.timeSinceStartup<next)return;
  try
  {
   if(phase==0)
   {
    hud=UnityEngine.Object.FindFirstObjectByType<KZHud>();
    Assert(hud!=null,"HUD missing");closed=solved=0;
    KZHud.ShowPage("周明生的场务物品记录","1992年7月17日\n\n场务物品核对：钥匙串由周明生保管。旧工牌归办公室，铜哨归巡场人员。\n\n那天留座戏结束后，钥匙没有按惯例交回。",()=>closed++);
    Assert(KZHud.IsModal,"Opening must block world input");
   }
   if(phase==1){if(!Capture("01-document"))return;Call("ClosePage");Assert(KZHud.IsModal,"Closing must remain modal");Assert(closed==0,"Callback fired before closing transition");}
   if(phase==2){Assert(closed==1,"Close callback must run exactly once");Assert(PlayerPrefs.GetString("KongZuo.P0.Progress.v1").Contains("周明生的场务物品记录"),"Read journal entry was not saved");Assert(!KZHud.IsModal,"Modal not released");Call("OpenJournal");Set("journalTab",1);}
   if(phase==3){if(!Capture("02-history"))return;Set("journalTab",2);Set("showLocationHint",true);Call("SwitchContent");}
   if(phase==4){if(!Capture("03-hint"))return;KZHud.ShowRelicChoice(()=>solved++);Set("relicChoice",2);Call("SubmitRelic");Assert(solved==0,"Incorrect relic solved");}
   if(phase==5){if(!Capture("04-relic"))return;Set("relicChoice",1);Call("SubmitRelic");Assert(solved==0,"Solved callback fired too early");}
   if(phase==6){Assert(solved==1,"Relic callback missing");Assert(!KZHud.IsModal,"Modal remains after solving");Set("reducedMotion",true);KZHud.ShowPage("减弱动态与长文测试",new string('字',2000),()=>closed++);}
   if(phase==7){if(!Capture("05-longtext"))return;Call("ClosePage");}
   if(phase==8){Assert(closed==2,"Reduced-motion close callback missing");Assert(!KZHud.IsModal,"Reduced motion stuck");File.WriteAllText("Logs/ArchiveUI/check.txt","PASS: opening/closing modal lock; deferred callbacks exactly once; history reopening; explicit hint; incorrect/correct relic; reduced motion; long text scroll.\n");EditorApplication.update-=Tick;EditorApplication.isPlaying=false;return;}
   phase++;next=EditorApplication.timeSinceStartup+.7;
  }
  catch(Exception e){SessionState.SetString(Key+"Error",e.ToString());Debug.LogException(e);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
 }
}
#endif
