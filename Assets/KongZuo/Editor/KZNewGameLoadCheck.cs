#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class KZNewGameLoadCheck
{
 const string Key="KZ.NewGameLoadCheck",Slot="KongZuo.P0.SaveSlot.2";
 static int phase;
 static double next,deadline,started;
 static StringBuilder log;
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Check(bool ok,string text){if(!ok)throw new InvalidOperationException(text);log.AppendLine("PASS "+text);Flush();}
 static void Flush(){File.WriteAllText("Logs/NewGameLoad-Checks.txt",log.ToString());}
 [InitializeOnLoadMethod]static void Register(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;}
 public static void Run()
 {
  Directory.CreateDirectory("Logs");KZProgressGuard.Begin("new-game-from-menu");
  SessionState.SetBool(Key+".Had",PlayerPrefs.HasKey(Slot));SessionState.SetString(Key+".Slot",PlayerPrefs.GetString(Slot,""));
  SessionState.SetBool(Key,true);SessionState.SetBool(Key+".Pass",false);
  PlayerPrefs.DeleteKey(Slot);PlayerPrefs.Save();
  EditorSceneManager.OpenScene(KZSceneNames.BootstrapPath,OpenSceneMode.Single);EditorApplication.isPlaying=true;
 }
 static void Changed(PlayModeStateChange s)
 {
  if(!SessionState.GetBool(Key,false))return;
  if(s==PlayModeStateChange.EnteredPlayMode){log=new StringBuilder();phase=0;next=EditorApplication.timeSinceStartup+2;deadline=next+90;EditorApplication.update+=Tick;}
  if(s==PlayModeStateChange.EnteredEditMode)
  {
   EditorApplication.update-=Tick;
   if(SessionState.GetBool(Key+".Had",false))PlayerPrefs.SetString(Slot,SessionState.GetString(Key+".Slot",""));else PlayerPrefs.DeleteKey(Slot);
   PlayerPrefs.Save();KZProgressGuard.End();SessionState.SetBool(Key,false);EditorApplication.Exit(SessionState.GetBool(Key+".Pass",false)?0:1);
  }
 }
 static void Tick()
 {
  if(!EditorApplication.isPlaying)return;EditorApplication.QueuePlayerLoopUpdate();
  if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.2;
  try
  {
   if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("phase="+phase+" scene="+SceneManager.GetActiveScene().name);
   if(phase==0)
   {
    var menu=UnityEngine.Object.FindFirstObjectByType<KZBootstrapEntry>();if(!menu)return;
    Check(GameObject.Find("KZ_MainMenu"),"menu canvas exists");
    Check(Application.CanStreamedLevelBeLoaded(KZSceneNames.Prologue),"prologue registered in current editor scene list");
    typeof(KZBootstrapEntry).GetMethod("ChooseSlot",Hidden).Invoke(menu,new object[]{2,true});
    started=EditorApplication.timeSinceStartup;phase=1;return;
   }
   if(phase==1)
   {
    var scene=SceneManager.GetActiveScene();
    log.AppendLine("LOAD_PROGRESS elapsed="+(EditorApplication.timeSinceStartup-started).ToString("F2")+" scene="+scene.name);Flush();
    if(scene.name!=KZSceneNames.Prologue)return;
    if(KZStoryDirector.Current && KZStoryDirector.Current.IsBusy)return;
    Check(KZStoryDirector.Current&&KZStoryDirector.Current.isPrologue,"new slot opens playable prologue");
    Check(KZHud.HasReadingPage,"worksheet introduction visible");
    Check(UnityEngine.Object.FindFirstObjectByType<KZFirstPersonPlayer>(),"player exists");
    Check(!GameObject.Find("KZ_MainMenu"),"loading menu destroyed with Bootstrap");
    Check(KZGameSession.HasSaveSlot(2),"new slot persisted");
    Check(UnityEngine.Object.FindObjectsByType<KZGameSession>(FindObjectsSortMode.None).Length==1,"single persistent session");
    log.AppendLine("NEW_GAME_SECONDS "+(EditorApplication.timeSinceStartup-started).ToString("F2"));Flush();
    SessionState.SetBool(Key+".Pass",true);EditorApplication.isPlaying=false;
   }
  }
  catch(Exception e){log.AppendLine("FAIL "+e);Flush();SessionState.SetBool(Key+".Pass",false);EditorApplication.isPlaying=false;}
 }
}
#endif
