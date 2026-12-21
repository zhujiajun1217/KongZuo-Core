#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using KongZuo;
public static class KZGameplayPolish
{
 const string Chapter="Assets/KongZuo/Scenes/03_Chapter02.unity";
 const string Room="Assets/KongZuo/Art/Art01/2004破旧/化妆间·待拆/后台化妆间·待拆.prefab";
 const string Folder="Assets/KongZuo/SceneCleanup/GameplayPolish";
 static string H(Transform t)=>t.parent?H(t.parent)+"/"+t.name:t.name;
 static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
 static void Record(UnityEngine.Object o){EditorUtility.SetDirty(o);if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
 public static void Inspect()
 {
  var log=new StringBuilder();
  foreach(string name in new[]{"01_Prologue","02_Chapter01","03_Chapter02","2004破旧"})
  {
   var scene=EditorSceneManager.OpenScene("Assets/KongZuo/Scenes/"+name+".unity",OpenSceneMode.Single);
   foreach(var r in scene.GetRootGameObjects().Where(g=>(g.hideFlags&HideFlags.DontSaveInEditor)==0).SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)))
   {
    var b=r.bounds;
    if(!r.enabled||!r.gameObject.activeInHierarchy||b.center.z<10||b.center.z>16.5f||b.size.y<1||b.size.y>3.5f||b.size.x<.7f||b.size.x>3||b.size.z>.5f)continue;
    log.AppendLine(name+"|"+H(r.transform)+"|"+b.center+"|"+b.size);
   }
  }
  File.WriteAllText("Logs/GameplayPolish-Panels.txt",log.ToString());Debug.Log("POLISH_INSPECT_PASS");
 }

 static void RemoveSoot(GameObject root)
 {
  foreach(var t in root.GetComponentsInChildren<Transform>(true))
   if(t.name=="05_Backstage__SOOT_Part_01")
   {t.gameObject.SetActive(false);Record(t.gameObject);}
 }
 static Bounds Geometry(MeshFilter f)
 {
  var verts=f.sharedMesh.vertices;bool first=true;Bounds b=default;
  foreach(int i in f.sharedMesh.triangles){var v=f.transform.TransformPoint(verts[i]);if(first){b=new Bounds(v,Vector3.zero);first=false;}else b.Encapsulate(v);}
  return b;
 }
 static void Clear(Transform t)
 {
  foreach(var r in t.GetComponentsInChildren<Renderer>(true)){r.enabled=false;Record(r);}
  foreach(Transform c in t.Cast<Transform>().ToArray())
   if(c.name=="实木抽屉盒"||c.name=="镜后木质滑匣")UnityEngine.Object.DestroyImmediate(c.gameObject);
 }
 static Transform Box(string name,Transform parent,Vector3 at,Vector3 size,Material material)
 {
  var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;
  UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
  go.transform.SetParent(parent,false);go.transform.localPosition=at;go.transform.localScale=size;
  go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
 }
 static Transform Holder(string name,Transform parent)
 {
  var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;
 }
 static void SetBox(Transform t,Vector3 center,Vector3 size)
 {
  var box=t.GetComponent<BoxCollider>();Need(box,"Missing interaction box");
  box.center=center;box.size=size;box.enabled=true;Record(box);
 }
 public static void Apply()
 {
  Directory.CreateDirectory(Folder);
  string backup="Backup/GameplayPolishAssets-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
  foreach(string path in new[]{Chapter,Room,"Assets/KongZuo/Resources/KZMainlineTheatre.prefab","Assets/KongZuo/Scenes/01_Prologue.unity","Assets/KongZuo/Scenes/2004破旧.unity"})
  {var dest=Path.Combine(backup,path);Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(path,dest);}
  var scene=EditorSceneManager.OpenScene(Chapter,OpenSceneMode.Single);
  var roots=scene.GetRootGameObjects().Where(g=>(g.hideFlags&HideFlags.DontSaveInEditor)==0).ToArray();
  foreach(var root in roots)RemoveSoot(root);
  var d=roots.SelectMany(g=>g.GetComponentsInChildren<KZChapter02Director>(true)).Single();
  KZChapter02Evidence E(string id)=>d.evidence.Single(e=>e.evidenceId==id);
  var room=AssetDatabase.LoadAssetAtPath<GameObject>(Room);
  var face=room.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="Drawer2"&&H(f.transform).Contains("/右墙·妆位02/"));
  var wood=face.GetComponent<Renderer>().sharedMaterials[0];
  Need(wood&&wood.shader,"Drawer material missing");
  var drawer=E("drawer").transform;var hint=E("hint").transform;
  hint.SetParent(drawer.parent,true);
  Clear(drawer);drawer.SetPositionAndRotation(new Vector3(-5.544f,.794f,17.166f),Quaternion.identity);drawer.localScale=Vector3.one;
  var body=Holder("实木抽屉盒",drawer);
  var mesh=new Mesh{name="Vanity02_RealDrawer"};var vertices=face.sharedMesh.vertices;
  mesh.indexFormat=face.sharedMesh.indexFormat;
  mesh.vertices=vertices.Select(v=>drawer.InverseTransformPoint(face.transform.TransformPoint(v))).ToArray();
  mesh.subMeshCount=face.sharedMesh.subMeshCount;
  for(int i=0;i<mesh.subMeshCount;i++)mesh.SetTriangles(face.sharedMesh.GetTriangles(i),i);
  mesh.RecalculateNormals();mesh.RecalculateBounds();
  string meshPath=Folder+"/Vanity02_RealDrawer.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
  if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,meshPath);
  var front=new GameObject("原妆台抽屉与拉手",typeof(MeshFilter),typeof(MeshRenderer));front.transform.SetParent(body,false);
  front.GetComponent<MeshFilter>().sharedMesh=mesh;front.GetComponent<MeshRenderer>().sharedMaterials=face.GetComponent<Renderer>().sharedMaterials;
  Box("抽屉底",body,new Vector3(0,-.049f,0),new Vector3(.48f,.014f,.35f),wood);
  Box("抽屉左帮",body,new Vector3(0,-.006f,-.183f),new Vector3(.48f,.10f,.016f),wood);
  Box("抽屉右帮",body,new Vector3(0,-.006f,.183f),new Vector3(.48f,.10f,.016f),wood);
  Box("抽屉后帮",body,new Vector3(.235f,-.006f,0),new Vector3(.016f,.10f,.35f),wood);
  SetBox(drawer,new Vector3(-.267f,0,0),new Vector3(.06f,.14f,.42f));
  d.drawerOpenOffset=Vector3.left*.28f;
  hint.SetParent(drawer,true);hint.SetPositionAndRotation(new Vector3(-5.57f,.756f,17.166f),Quaternion.Euler(0,90,0));
  // Preserve inspection model rotation; place its visible bottom over the drawer bottom.
  var hr=hint.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
  if(hr.Length>0){var hb=hr[0].bounds;foreach(var r in hr.Skip(1))hb.Encapsulate(r.bounds);hint.position+=new Vector3(-5.57f-hb.center.x,.755f-hb.min.y,17.166f-hb.center.z);}
  Record(drawer);Record(hint);

  var cache=E("cache").transform;
  var program=E("program").transform;program.SetParent(cache.parent,true);
  Clear(cache);cache.SetPositionAndRotation(new Vector3(-5.235f,1.318f,17.59f),Quaternion.identity);cache.localScale=Vector3.one;
  var tray=Holder("镜后木质滑匣",cache);
  Box("镜后背板",tray,Vector3.zero,new Vector3(.018f,.34f,.46f),wood);
  Box("匣底",tray,new Vector3(-.035f,-.17f,0),new Vector3(.088f,.014f,.46f),wood);
  Box("匣顶",tray,new Vector3(-.035f,.17f,0),new Vector3(.088f,.014f,.46f),wood);
  Box("侧封板",tray,new Vector3(-.035f,0,.238f),new Vector3(.088f,.354f,.025f),wood);
  var brass=AssetDatabase.LoadAssetAtPath<Material>("Assets/KongZuo/Art/KZ_OperaHouse_P0_V03/Generated/Materials/KZM_BRASS.mat");
  Box("铜把手",tray,new Vector3(-.035f,0,.26f),new Vector3(.04f,.09f,.028f),brass?brass:wood);
  SetBox(cache,new Vector3(-.035f,0,.24f),new Vector3(.11f,.36f,.07f));
  d.cacheSlideOffset=Vector3.forward*.34f;
  E("latch").transform.SetPositionAndRotation(new Vector3(-5.29f,1.40f,17.91f),Quaternion.Euler(0,90,0));
  Record(E("latch").transform);
  // The booklet now belongs to the mirror's shallow pull-out compartment.
  program.SetParent(cache,true);program.SetPositionAndRotation(new Vector3(-5.27f,1.285f,17.59f),Quaternion.Euler(0,0,90));
  Record(program);Record(cache);EditorUtility.SetDirty(d);
  EditorSceneManager.MarkSceneDirty(scene);Need(EditorSceneManager.SaveScene(scene),"Chapter save failed");
  var contents=PrefabUtility.LoadPrefabContents(Room);
  try{
   var original=contents.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="Drawer2"&&H(f.transform).Contains("/右墙·妆位02/"));
   original.GetComponent<Renderer>().enabled=false;Record(original.GetComponent<Renderer>());
   PrefabUtility.SaveAsPrefabAsset(contents,Room);
  }finally{PrefabUtility.UnloadPrefabContents(contents);}
  const string shared="Assets/KongZuo/Resources/KZMainlineTheatre.prefab";
  contents=PrefabUtility.LoadPrefabContents(shared);
  try{RemoveSoot(contents);PrefabUtility.SaveAsPrefabAsset(contents,shared);}finally{PrefabUtility.UnloadPrefabContents(contents);}
  foreach(string path in new[]{"Assets/KongZuo/Scenes/01_Prologue.unity","Assets/KongZuo/Scenes/2004破旧.unity"})
  {
   scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
   foreach(var root in scene.GetRootGameObjects().Where(g=>(g.hideFlags&HideFlags.DontSaveInEditor)==0))RemoveSoot(root);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  }
  AssetDatabase.SaveAssets();
  File.WriteAllText("Logs/GameplayPolish-Changes.txt","Removed SOOT_Part_01 across active era assets; real drawer and mirror slide built; backup="+backup);
  Validate();Debug.Log("GAMEPLAY_POLISH_APPLY_PASS");
 }
 public static void Validate()
 {
  var scene=EditorSceneManager.OpenScene(Chapter,OpenSceneMode.Single);
  var roots=scene.GetRootGameObjects().Where(g=>(g.hideFlags&HideFlags.DontSaveInEditor)==0).ToArray();
  var d=roots.SelectMany(g=>g.GetComponentsInChildren<KZChapter02Director>(true)).Single();
  Need(d.drawer.Find("实木抽屉盒")&&d.drawer.Find("实木抽屉盒").childCount>=5,"Real drawer missing");
  Need(d.cachePanel.Find("镜后木质滑匣")&&d.cachePanel.Find("镜后木质滑匣").childCount>=5,"Mirror tray missing");
  Need(d.cachePanel.position.x> -5.254f,"Mirror panel is not behind mirror plane");
  Need(d.drawerOpenOffset.x<-.27f&&d.cacheSlideOffset.z>.33f,"Wrong pull-out axes");
  foreach(var r in d.cachePanel.Find("镜后木质滑匣").GetComponentsInChildren<Renderer>())
   Need(r.sharedMaterials.All(m=>m&&m.shader),"Untextured mirror tray");
  Need(d.evidence.Single(e=>e.evidenceId=="hint").transform.IsChildOf(d.drawer),"Note not moving with drawer");
  Need(d.evidence.Single(e=>e.evidenceId=="program").transform.IsChildOf(d.cachePanel),"Book not moving with mirror tray");
  foreach(var t in roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="05_Backstage__SOOT_Part_01"))
   Need(!t.gameObject.activeSelf,"Floating smoke panel remains");
  var room=AssetDatabase.LoadAssetAtPath<GameObject>(Room);
  Need(!room.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="Drawer2"&&H(f.transform).Contains("/右墙·妆位02/")).GetComponent<Renderer>().enabled,"Duplicate drawer still visible");
  Debug.Log("GAMEPLAY_POLISH_STRUCTURE_PASS");
 }


 const string TestKey="KZ.GameplayPolish.Test";
 static double started;
 static int phase;
 static KZChapter02Director director;
 static KZFirstPersonPlayer player;
 static Vector3 rootBefore,eyeBefore;
 static Quaternion viewBefore;
 static StringBuilder testLog;
 static readonly System.Reflection.BindingFlags Private=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
 [InitializeOnLoadMethod] static void RegisterTest()
 {
  EditorApplication.playModeStateChanged-=PlayState;
  EditorApplication.playModeStateChanged+=PlayState;
 }
 public static void TestPlay()
 {
  Validate();
  KZProgressGuard.Begin("GameplayPolish");
  SessionState.SetBool(TestKey,true);
  KZChapter02Debug.SetStandaloneProgress();
  EditorApplication.isPlaying=true;
 }
 static void PlayState(PlayModeStateChange state)
 {
  if(!SessionState.GetBool(TestKey,false))return;
  if(state==PlayModeStateChange.EnteredPlayMode)
  {
   phase=0;started=EditorApplication.timeSinceStartup;testLog=new StringBuilder();
   EditorApplication.update+=TickTest;
  }
  if(state==PlayModeStateChange.EnteredEditMode)
  {
   EditorApplication.update-=TickTest;KZProgressGuard.End();SessionState.SetBool(TestKey,false);
   EditorApplication.Exit(SessionState.GetBool(TestKey+".Passed",false)?0:1);
  }
 }
 static void Pass(bool ok,string label){Need(ok,label);testLog.AppendLine("PASS "+label);}
 static void TickTest()
 {
  if(!EditorApplication.isPlaying)return;
  EditorApplication.QueuePlayerLoopUpdate();
  try
  {
   if(EditorApplication.timeSinceStartup-started>45)throw new TimeoutException("Polish phase="+phase);
   if(phase==0)
   {
    director=KZChapter02Director.Current;if(!director||EditorApplication.timeSinceStartup-started<2)return;
    player=director.player;var session=KZGameSession.EnsureExists();
    foreach(var flag in KZChapter02Flags.Core)session.TryAddFlag(flag);
    session.TryAddFlag(KZChapter02Flags.Voucher);session.TryAddFlag(KZChapter02Flags.Letter);
    var close=typeof(KZHud).GetMethod("ClosePage",Private);if(KZHud.HasReadingPage)close.Invoke(UnityEngine.Object.FindFirstObjectByType<KZHud>(),null);
    started=EditorApplication.timeSinceStartup;phase=1;return;
   }
   if(phase==1)
   {
    if(KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
    var eye=player.GetComponentInChildren<Camera>().transform;
    player.TeleportView(new Vector3(-6.40f,1.65f,17.55f),Quaternion.Euler(0,90,0));
    rootBefore=player.transform.position;eyeBefore=eye.position;viewBefore=eye.rotation;
    director.BeginEcho(false);
    Pass(director.IsEcho,"red-thread echo started");
    Pass((bool)typeof(KZFirstPersonPlayer).GetField("observing",Private).GetValue(player),"player observation active before era swap");
    // Exercise the same look method used by normal mouse input, beyond one whole turn.
    var look=typeof(KZFirstPersonPlayer).GetMethod("ApplyLook",Private);
    look.Invoke(player,new object[]{new Vector2(225,0)});
    Pass(Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y,315))<.5f,"observation yaw passes former 70 degree limit");
    look.Invoke(player,new object[]{new Vector2(225,0)});
    Pass(Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y,180))<.5f,"observation yaw passes 360 degrees");
    phase=2;started=EditorApplication.timeSinceStartup;return;
   }
   if(phase==2)
   {
    if(EditorApplication.timeSinceStartup-started<2)return;
    Pass(Vector3.Distance(player.transform.position,rootBefore)<.005f,"no player fall or body movement while echo floor is switched");
    director.Interrupt();
    Pass(!director.IsBusy,"echo interruption releases busy state");
    Pass(Vector3.Distance(player.GetComponentInChildren<Camera>().transform.position,eyeBefore)<.01f,"echo restores original viewpoint position");
    Pass(Quaternion.Angle(player.GetComponentInChildren<Camera>().transform.rotation,viewBefore)<.1f,"echo restores original viewpoint rotation");
    Pass(!(bool)typeof(KZFirstPersonPlayer).GetField("observing",Private).GetValue(player),"observation state restored");
    var session=KZGameSession.EnsureExists();session.TryAddFlag(KZChapter02Flags.Drawer);session.TryAddFlag(KZChapter02Flags.Cache);
    typeof(KZChapter02Director).GetMethod("RestoreProps",Private).Invoke(director,null);
    phase=3;started=EditorApplication.timeSinceStartup;return;
   }
   if(phase==3)
   {
    if(EditorApplication.timeSinceStartup-started<1)return;
    var drawerClosed=(Vector3)typeof(KZChapter02Director).GetField("drawerClosed",Private).GetValue(director);
    var cacheClosed=(Vector3)typeof(KZChapter02Director).GetField("cacheClosedPosition",Private).GetValue(director);
    Pass(Vector3.Distance(director.drawer.localPosition,drawerClosed+director.drawerOpenOffset)<.001f,"real drawer reaches fully open position");
    Pass(Vector3.Distance(director.cachePanel.localPosition,cacheClosed+director.cacheSlideOffset)<.001f,"mirror tray reaches fully open position");
    Pass(director.evidence.Single(e=>e.evidenceId=="hint").transform.IsChildOf(director.drawer),"drawer carries note");
    Pass(director.evidence.Single(e=>e.evidenceId=="program").transform.IsChildOf(director.cachePanel),"mirror tray carries program");
    foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(t=>t.name=="05_Backstage__SOOT_Part_01"))
     Pass(!t.gameObject.activeInHierarchy,"floating smoke panel inactive in runtime");
    File.WriteAllText("Logs/GameplayPolish-PlayTests.txt",testLog.ToString());
    SceneManager.LoadScene(KZSceneNames.ChapterOne);phase=5;started=EditorApplication.timeSinceStartup;
   }
   if(phase==5)
   {
    if(EditorApplication.timeSinceStartup-started<2)return;
    var story=KZStoryDirector.Current;if(!story)return;
    player=story.player;var eye=player.GetComponentInChildren<Camera>().transform;
    rootBefore=player.transform.position;eyeBefore=eye.position;viewBefore=eye.rotation;
    KZGameSession.EnsureExists().RemoveFlag(KZFlags.EchoStarted);
    var routine=(System.Collections.IEnumerator)typeof(KZStoryDirector).GetMethod("PlayEcho",Private).Invoke(story,null);
    Pass(routine.MoveNext(),"first chapter echo starts");
    var standing=(Vector3)typeof(KZFirstPersonPlayer).GetField("standingEyeLocalPosition",Private).GetValue(player);
    float expectedY=story.echoPlayerView.position.y+.85f+Vector3.Scale(player.transform.lossyScale,standing).y;
    Pass(Mathf.Abs(eye.position.y-expectedY)<.01f,"first chapter observation camera raised by 85 cm");
    rootBefore=player.transform.position;
    routine.MoveNext();
    SessionState.SetFloat(TestKey+".FixedY",player.transform.position.y);
    phase=6;started=EditorApplication.timeSinceStartup;
   }
   if(phase==6)
   {
    if(EditorApplication.timeSinceStartup-started<1.5)return;
    Pass(Mathf.Abs(player.transform.position.y-SessionState.GetFloat(TestKey+".FixedY",0))<.005f,"raised first chapter view does not fall");
    var story=KZStoryDirector.Current;
    typeof(KZStoryDirector).GetMethod("Restore2004",Private).Invoke(story,null);
    Pass(Vector3.Distance(player.GetComponentInChildren<Camera>().transform.position,eyeBefore)<.01f,"first chapter returns to previous viewpoint");
    File.WriteAllText("Logs/GameplayPolish-PlayTests.txt",testLog.ToString());
    SessionState.SetBool(TestKey+".Passed",true);EditorApplication.isPlaying=false;phase=7;
   }
  }
  catch(Exception e)
  {
   testLog?.AppendLine("FAIL "+e);File.WriteAllText("Logs/GameplayPolish-PlayTests.txt",testLog?.ToString()??e.ToString());
   SessionState.SetBool(TestKey+".Passed",false);EditorApplication.isPlaying=false;
  }
 }


 public static void RenderPreview()
 {
  Validate();
  var scene=SceneManager.GetActiveScene();
  var d=scene.GetRootGameObjects().Where(g=>(g.hideFlags&HideFlags.DontSaveInEditor)==0).SelectMany(g=>g.GetComponentsInChildren<KZChapter02Director>(true)).Single();
  d.drawer.localPosition+=d.drawerOpenOffset;d.cachePanel.localPosition+=d.cacheSlideOffset;
  d.evidence.Single(e=>e.evidenceId=="hint").gameObject.SetActive(true);
  d.evidence.Single(e=>e.evidenceId=="program").gameObject.SetActive(true);
  var camera=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c=>c.gameObject.scene==scene);
  camera.transform.SetPositionAndRotation(new Vector3(-6.67f,1.68f,16.94f),Quaternion.LookRotation(new Vector3(1.15f,-.48f,.55f)));
  camera.fieldOfView=64;camera.nearClipPlane=.025f;camera.farClipPlane=65;camera.allowHDR=false;
  var fill=new GameObject("Polish Preview Fill").AddComponent<Light>();fill.type=LightType.Point;fill.range=5;fill.intensity=1.7f;fill.transform.position=camera.transform.position;
  var rt=RenderTexture.GetTemporary(1400,1050,24);var old=RenderTexture.active;
  try
  {
   UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
   RenderTexture.active=rt;var image=new Texture2D(1400,1050,TextureFormat.RGB24,false);
   image.ReadPixels(new Rect(0,0,1400,1050),0,0);image.Apply();File.WriteAllBytes("Logs/GameplayPolish-Drawers.png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
  }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(fill.gameObject);}
  Debug.Log("GAMEPLAY_POLISH_RENDER_PASS");
 }

}
#endif