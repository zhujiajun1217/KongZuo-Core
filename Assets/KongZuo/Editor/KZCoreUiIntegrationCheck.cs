#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class KZCoreUiIntegrationCheck
{
 const string Key="KZ.CoreUiIntegrationCheck";
 const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
 static int phase;
 static double next,deadline;
 static KZInventoryUI bag;
 static KZHandInteraction hands;
 static KZGameSession session;
 static StringBuilder report;
 static object Get(object o,string name)=>o.GetType().GetField(name,Private).GetValue(o);
 static void Set(object o,string name,object v)=>o.GetType().GetField(name,Private).SetValue(o,v);
 static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,Private).Invoke(o,args);
 static void Check(bool ok,string label)
 {if(!ok)throw new InvalidOperationException(label);report.AppendLine("PASS "+label);File.WriteAllText("Logs/CoreUI-Checks.txt",report.ToString());}
 [InitializeOnLoadMethod] static void Register(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;}
 public static void Run()
 {
  Directory.CreateDirectory("Logs");
  var background=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/KongZuo/Resources/KZInventory/PerformerBackground.png");
  if(!background||background.width<1000)throw new InvalidOperationException("UI background missing or incomplete");
  var gameType=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
  var gameView=EditorWindow.GetWindow(gameType);
  gameView.position=new Rect(20,20,1672,941);gameView.Show();gameView.Focus();gameView.Repaint();
  KZProgressGuard.Begin("Core-UI-integration");
  SessionState.SetBool(Key,true);SessionState.SetBool(Key+".Pass",false);
  KZChapter02Debug.SetFreshProgress();
  EditorSceneManager.OpenScene(KZSceneNames.ChapterOnePath,OpenSceneMode.Single);
  EditorApplication.isPlaying=true;
 }
 static void Changed(PlayModeStateChange state)
 {
  if(!SessionState.GetBool(Key,false))return;
  if(state==PlayModeStateChange.EnteredPlayMode){phase=0;next=EditorApplication.timeSinceStartup+2;deadline=next+100;report=new StringBuilder();EditorApplication.update+=Tick;}
  if(state==PlayModeStateChange.EnteredEditMode)
  {EditorApplication.update-=Tick;KZProgressGuard.End();SessionState.SetBool(Key,false);EditorApplication.Exit(SessionState.GetBool(Key+".Pass",false)?0:1);}
 }
 static void Capture(string name)
 {
  var gameType=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
  var view=Resources.FindObjectsOfTypeAll(gameType).FirstOrDefault();
  if(view==null)return;
  RenderTexture target=null;
  for(var type=view.GetType();type!=null&&target==null;type=type.BaseType)
  {
   foreach(var field in type.GetFields(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly))
    if(typeof(RenderTexture).IsAssignableFrom(field.FieldType))
    {var candidate=field.GetValue(view) as RenderTexture;if(candidate&&candidate.width>100){target=candidate;break;}}
   foreach(var prop in type.GetProperties(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly))
    if(target==null&&typeof(RenderTexture).IsAssignableFrom(prop.PropertyType)&&prop.GetIndexParameters().Length==0)
    {try{var candidate=prop.GetValue(view) as RenderTexture;if(candidate&&candidate.width>100)target=candidate;}catch{}}
  }
  if(!target){report.AppendLine("SCREENSHOT_UNAVAILABLE "+name);return;}
  var old=RenderTexture.active;
  try
  {
   RenderTexture.active=target;
   var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
   image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
   if(SystemInfo.graphicsUVStartsAtTop)
   {
    var pixels=image.GetPixels32();var flipped=new Color32[pixels.Length];
    for(int row=0;row<target.height;row++)Array.Copy(pixels,row*target.width,flipped,(target.height-1-row)*target.width,target.width);
    image.SetPixels32(flipped);image.Apply();
   }
   File.WriteAllBytes("Logs/CoreUI-"+name+".png",image.EncodeToPNG());
   UnityEngine.Object.DestroyImmediate(image);
  }finally{RenderTexture.active=old;}
 }
 static void ClosePage(){if(KZHud.HasReadingPage)Call(UnityEngine.Object.FindFirstObjectByType<KZHud>(),"ClosePage");}
 static void Tick()
 {
  EditorApplication.QueuePlayerLoopUpdate();
  UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
  if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<next)return;
  next=EditorApplication.timeSinceStartup+.15;
  try
  {
   if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("phase="+phase);
   switch(phase)
   {
    case 0:
     bag=UnityEngine.Object.FindFirstObjectByType<KZInventoryUI>();hands=KZHandInteraction.Current;session=KZGameSession.EnsureExists();
     Check(bag&&hands&&UnityEngine.Object.FindFirstObjectByType<KZHud>(),"chapter HUD, inventory and inspection components load");
     Check(Resources.Load<Texture2D>("KZInventory/PerformerBackground"),"performer background loads via Resources");
     ClosePage();phase=1;break;
    case 1:
     if(KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
     bag.Open();Check(KZInventoryUI.IsOpen,"empty inventory opens");
     Check(((IList)Get(bag,"items")).Count==0,"empty inventory has no stale selection");
     Check((int)Get(bag,"selection")==-1,"empty inventory selection is safe");
     Capture("EmptyInventory");next+=.5;phase=2;break;
    case 2:
     Capture("EmptyInventory");bag.Close();
     var definition=hands.catalog.Find("evidence.oldphoto");
     Check(definition&&definition.inspectionModel,"existing saved-item inspection model is bound");
     session.AddItem(new KZInventoryRecord{id=definition.id,title="旧合照",body="Core UI 整合检查：照片正文与检视入口。",category=KZItemCategory.Photograph,sourceScene="02_Chapter01"});
     for(int i=0;i<7;i++)session.AddItem(new KZInventoryRecord{id="ui-check-"+i,title="界面检查物品 "+i,body="检查分页、分类与详情。",category=i<2?KZItemCategory.Key:KZItemCategory.Evidence,sourceScene="02_Chapter01"});
     bag.Open();Check(KZInventoryUI.IsOpen,"populated inventory opens");
     Check(((IList)Get(bag,"items")).Count==8,"all saved records appear");
     Check((int)bag.GetType().GetProperty("PageCount",Private).GetValue(bag)==2,"six-card pagination creates two pages");
     Set(bag,"page",1);Call(bag,"SelectFirstOnPage");Check((int)Get(bag,"selection")==6,"second page selects its first item");
     Set(bag,"category",2);Call(bag,"RefreshItems");Call(bag,"SelectFirstOnPage");
     Check(((IList)Get(bag,"items")).Count==2,"tool tab groups keys and tools");
     Set(bag,"category",1);Call(bag,"RefreshItems");Call(bag,"SelectFirstOnPage");Check(((IList)Get(bag,"items")).Count==6,"evidence tab groups photos and evidence");
     Set(bag,"category",0);Set(bag,"page",0);Call(bag,"RefreshItems");Call(bag,"SelectFirstOnPage");
     Capture("Inventory");phase=3;next+=1;break;
    case 3:
     Capture("Inventory");Call(bag,"InspectSelection");
     Check(!KZInventoryUI.IsOpen,"view selection closes inventory");
     phase=4;break;
    case 4:
     if(!hands.IsInspecting)return;
     Check(KZHud.HasReadingPage&&hands.HeldModel,"selected item opens held model and reading UI");
     Check(hands.hands.skins.All(s=>!s.enabled),"arms stay hidden while reading saved item");
     Capture("Inspect");next+=1;phase=5;break;
    case 5:
     Capture("Inspect");hands.Abort();phase=6;break;
    case 6:
     if(KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
     Check(hands.State==KZHandState.Idle,"inspection cancellation restores idle state");
     hands.hands.Show(true);hands.Abort();
     Check(hands.hands.skins.All(s=>!s.enabled),"interrupted reach hides arms during cleanup");
     KZHud.ShowPage("调查档案","新版 Core 档案界面：背景、宋体、暖色面板与原有关闭回调。");
     phase=7;next+=1;break;
    case 7:
     Check(KZHud.HasReadingPage&&KZHud.IsModal,"archive reading modal opens");
     Capture("Archive");next+=.5;phase=8;break;
    case 8:ClosePage();phase=9;break;
    case 9:
     if(KZHud.IsModal)return;
     Check(!KZHud.HasReadingPage,"archive closes without leaving input locked");
     SceneManager.LoadScene(KZSceneNames.Bootstrap);phase=10;next+=2;break;
    case 10:
     Check(UnityEngine.Object.FindFirstObjectByType<KZBootstrapEntry>(),"main menu remains available");
     Check(GameObject.Find("KZ_MainMenu"),"main menu canvas loads");
     Capture("MainMenu");phase=11;next+=1;break;
    case 11:
     SessionState.SetBool(Key+".Pass",true);EditorApplication.isPlaying=false;break;
   }
  }
  catch(Exception e){report.AppendLine("FAIL "+e);File.WriteAllText("Logs/CoreUI-Checks.txt",report.ToString());SessionState.SetBool(Key+".Pass",false);EditorApplication.isPlaying=false;}
 }
}
#endif
