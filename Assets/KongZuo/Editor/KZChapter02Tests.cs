#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class KZChapter02Tests
{
    const string Key="KZ.C2B2.Tests", Save="KongZuo.P0.Progress.v1";
    static int stage, readStep;
    static double next,deadline;
    static StringBuilder log;
    static KZChapter02Director d;
    static KZGameSession session;
    static KZHandInteraction hands;
    static KZFirstPersonPlayer player;
    static Vector3 savedPosition;static Quaternion savedView;
    static bool passed;
    static bool walkDone;static string walkError;
    static bool eastStartedSeen;
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static KZChapter02Tests(){EditorApplication.playModeStateChanged+=Changed;}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);log.AppendLine("PASS "+message);}
    [MenuItem("Tools/空座/第二章/运行B2实际播放回归（隔离进度）")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("请先退出播放。");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("请先保存场景。");
        SessionState.SetString(Key+"Save",PlayerPrefs.GetString(Save,""));SessionState.SetBool(Key+"Had",PlayerPrefs.HasKey(Save));
        SessionState.SetString(Key+"Scene",SceneManager.GetActiveScene().path);SessionState.SetBool(Key,true);
        PlayerPrefs.DeleteKey(Save);PlayerPrefs.Save();EditorSceneManager.OpenScene(KZSceneNames.ChapterOnePath);EditorApplication.isPlaying=true;
    }
    public static void CommandLine(){SessionState.SetBool(Key+"Batch",true);Run();}
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {stage=readStep=0;eastStartedSeen=false;log=new StringBuilder("Current resource-complete project: B2 actual Unity PlayMode\n");deadline=EditorApplication.timeSinceStartup+330;next=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update-=Tick;
            if(SessionState.GetBool(Key+"Had",false))PlayerPrefs.SetString(Save,SessionState.GetString(Key+"Save",""));else PlayerPrefs.DeleteKey(Save);
            PlayerPrefs.Save();SessionState.SetBool(Key,false);
            string scene=SessionState.GetString(Key+"Scene","");if(!string.IsNullOrEmpty(scene)&&File.Exists(scene))EditorSceneManager.OpenScene(scene);
            if(SessionState.GetBool(Key+"Batch",false))EditorApplication.Exit(SessionState.GetBool(Key+"Pass",false)?0:1);
        }
    }
    static void Close(){var hud=Object.FindFirstObjectByType<KZHud>();if(KZHud.HasReadingPage)typeof(KZHud).GetMethod("ClosePage",Private).Invoke(hud,null);}
    static KZChapter02Evidence E(string id)=>d.evidence.Single(x=>x.evidenceId==id);
    static void Near(string id)
    {
        var c=E(id).GetComponent<Collider>();Vector3 point=c.bounds.center;
        Vector3 offset=id=="eastLock"?new Vector3(-Mathf.Sign(point.x)*.95f,1.7f-point.y,.45f):new Vector3(0,.55f,-.65f);
        player.TeleportView(point+offset,Quaternion.LookRotation(-offset));Physics.SyncTransforms();
    }
    static bool ReadWorld(string id,bool back=false)
    {
        if(readStep==0){Near(id);E(id).GetComponent<KZInteractable>().Interact();readStep=1;return false;}
        if(readStep==1)
        {
            if(!hands.IsInspecting)return false;
            Check(!session.HasFlag(KZChapter02Flags.Side(id,false)),id+" open/hold does not silently mark front read");
            hands.ConfirmRead();if(back)typeof(KZHandInteraction).GetField("flip",Private).SetValue(hands,180f);
            readStep=2;return false;
        }
        if(readStep==2){if(back)hands.ConfirmRead();Close();readStep=3;return false;}
        if(KZHud.IsModal||hands.State!=KZHandState.Idle)return false;
        Check(session.HasFlag(KZChapter02Flags.Side(id,false)),id+" explicit front read saved");
        if(back)Check(session.HasFlag(KZChapter02Flags.Side(id,true)),id+" explicit back read saved");
        readStep=0;return true;
    }
    static bool ReadBag(string id)
    {
        if(readStep==0){Check(hands.InspectSaved(session.FindItem("c2."+id)),"bag retrieves "+id+" with global hands");readStep=1;return false;}
        if(readStep==1){if(!hands.IsInspecting)return false;Check(!session.HasFlag(KZChapter02Flags.Side(id,false)),"bag open does not read "+id);hands.ConfirmRead();Close();readStep=2;return false;}
        if(KZHud.IsModal||hands.State!=KZHandState.Idle)return false;readStep=0;return true;
    }
    static void PureRules()
    {
        var flags=new HashSet<string>();var p=new KZChapter02Progress(flags.Contains,f=>flags.Add(f));
        Check(!p.CoreReady&&!p.CanArgument&&!p.CanFinish,"empty progress blocks echoes/ending");
        flags.Add(KZChapter02Flags.Letter);flags.Add(KZChapter02Flags.Voucher);
        Check(p.CanArgument,"B2 argument requires voucher and letter fronts, not optional back or identity ordering");
        foreach(var f in KZChapter02Flags.Core)flags.Add(f);Check(p.CoreReady&&!p.CanFinish,"core evidence alone cannot end chapter");
        flags.Add(KZChapter02Flags.East);flags.Add(KZChapter02Flags.Photo);Check(!p.CanFinish,"photo without post-echo lock inspection blocks ending");
        flags.Add(KZChapter02Flags.Lock);Check(p.CanFinish,"full ending conditions");
        foreach(string missing in KZChapter02Flags.Core){flags.Remove(missing);Check(!p.CanFinish,"missing core gate "+missing);flags.Add(missing);}
    }
    static void Structure()
    {
        Check(Object.FindObjectsByType<KZFirstPersonPlayer>(FindObjectsSortMode.None).Length==1,"single reused first-person player");
        Check(Object.FindObjectsByType<KZHud>(FindObjectsSortMode.None).Length==1,"single reused archive HUD");
        Check(Object.FindObjectsByType<KZHandInteraction>(FindObjectsSortMode.None).Length==1,"single reused hand/inventory driver");
        Check(Object.FindObjectsByType<KZStoryDirector>(FindObjectsSortMode.None).Length==0,"old chapter director cannot intercept chapter2 actions");
        var transforms=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        foreach(var t in transforms)if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)!=0)throw new Exception("Missing script "+t.name);
        log.AppendLine("PASS all "+transforms.Length+" scene objects have valid script references");
        int materials=0;
        foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))foreach(var m in r.sharedMaterials)
        {if(m==null||m.shader==null||!m.shader.isSupported)throw new Exception("missing/unsupported material "+r.name);materials++;}
        log.AppendLine("PASS all "+materials+" material references supported");
        foreach(var e in d.evidence)Check(e.director==d&&e.GetComponent<Collider>()!=null&&e.GetComponent<KZInteractable>().action==KZActionKind.ChapterTwo,"serialized target "+e.evidenceId);
        Check(EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==KZSceneNames.ChapterTwoPath),"Chapter2 build entry enabled");
    }
    static void Capture()
    {
        ScreenCapture.CaptureScreenshot(KZChapter02Paths.Report("B2-reading-ui.png"));
        var camera=hands.view;var rt=RenderTexture.GetTemporary(1280,720,24);var prev=RenderTexture.active;
        try{UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(KZChapter02Paths.Report("B2-held-voucher.png"),image.EncodeToPNG());Object.Destroy(image);}
        finally{RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);}
    }
    static System.Collections.IEnumerator Walk()
    {
        walkDone=false;walkError=null;player.SetFreezeWalking(true);player.enabled=false;
        var controller=player.GetComponent<CharacterController>();
        player.Teleport(new Vector3(-8.68f,.92f,10.2f),Quaternion.identity);
        foreach(var target in new[]{new Vector3(-8.68f,0,13.7f),new Vector3(-7.5f,0,14.1f),new Vector3(-7.5f,0,16.1f),new Vector3(-7.5f,0,14.1f),new Vector3(-2.5f,0,14.1f),new Vector3(-2.5f,0,15.7f),new Vector3(-2.5f,0,14.1f),new Vector3(3,0,14.1f),new Vector3(8.6f,0,14.1f),new Vector3(8.9f,0,13.45f)})
        {
            float elapsed=0;
            while(Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up).magnitude>.13f)
            {
                Vector3 delta=Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up);
                const float dt=.02f;
                controller.Move(delta.normalized*Mathf.Min(delta.magnitude,3*dt)+Vector3.down*2*dt);
                elapsed+=dt;
                if(elapsed>30)
                {
                    walkError="real controller stuck at "+player.transform.position+" toward "+target;
                    log.AppendLine("controller radius="+controller.radius+" center="+controller.center+" height="+controller.height+" step="+controller.stepOffset);
                    Vector3 center=player.transform.TransformPoint(controller.center);
                    foreach(var hit in Physics.CapsuleCastAll(center-Vector3.up*(controller.height/2-controller.radius),center+Vector3.up*(controller.height/2-controller.radius),controller.radius,delta.normalized,1))
                        log.AppendLine("WALK HIT "+hit.collider.name+" point="+hit.point+" normal="+hit.normal+" bounds="+hit.collider.bounds+" active="+hit.collider.enabled);
                    break;
                }
            }
            if(walkError!=null)break;log.AppendLine("PASS real CharacterController walked to "+target+" at y="+player.transform.position.y);
        }
        player.enabled=true;player.SetFreezeWalking(false);Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;walkDone=true;yield break;
    }
    static void Tick()
    {
        if(EditorApplication.timeSinceStartup<next||!EditorApplication.isPlaying)return;next=EditorApplication.timeSinceStartup+.12;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("stage="+stage+" read="+readStep+" hand="+hands?.State);
            switch(stage)
            {
                case 0:
                    PureRules();session=KZGameSession.EnsureExists();Close();stage++;break;
                case 1:
                    if(KZHud.IsModal)return;
                    session.TryAddFlag(KZFlags.ChapterOneDone);session.TryAddFlag(KZFlags.EchoFinished);session.TryAddFlag(KZFlags.RelicIdentified);
                    Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None).Single(i=>i.action==KZActionKind.BackstageDoor).Interact();Close();stage++;break;
                case 2:
                    d=Object.FindFirstObjectByType<KZChapter02Director>();if(d==null)return;
                    Check(SceneManager.GetActiveScene().name==KZSceneNames.ChapterTwo,"actual chapter1 backstage E -> chapter2 scene transition");
                    hands=KZHandInteraction.Current;player=d.player;d.photoFile="Chapter02-automated-test.png";Structure();Close();stage++;break;
                case 3:
                    if(KZHud.IsModal)return;
                    d.Inspect(E("eastLock"));Check(!d.IsBusy&&!session.HasFlag(KZChapter02Flags.East),"early east door interaction blocked");stage++;break;
                case 4:if(ReadWorld("maintenance"))stage++;break;
                case 5:
                    d.Inspect(E("gate"));stage++;break;
                case 6:
                    if(d.IsBusy)return;Check(session.HasFlag(KZChapter02Flags.Open),"maintenance key physically opens copied gate leaf/collider");
                    d.StartCoroutine(Walk());stage=61;break;
                case 61:
                    if(!walkDone)return;Check(walkError==null,walkError??"real walking: left stairs, backstage, both rooms, east corridor");
                    // Deliberately solve mirror before drawer hint; do not reset or force stage flags.
                    d.Inspect(E("latch"));d.Inspect(E("cache"));Check(session.HasFlag(KZChapter02Flags.Cache)&&!session.HasFlag(KZChapter02Flags.Drawer),"mirror reverse discovery without hint supported");stage=7;break;
                case 7:if(ReadWorld("program"))stage++;break;
                case 8:
                    Check(session.FindItem("c2.program")!=null,"program persists in existing inventory");hands.InspectSaved(session.FindItem("c2.program"));stage++;break;
                case 9:
                    if(!hands.IsInspecting)return;
                    typeof(KZHandInteraction).GetField("flip",Private).SetValue(hands,180f);hands.PerformInspectionAction();hands.PerformInspectionAction();
                    Check(session.Inventory.Count(x=>x.id=="c2.voucher")==1&&session.Inventory.Count(x=>x.id=="c2.letter")==1,"back pocket from bag adds separate voucher/letter once, retries idempotent");
                    Check(!session.HasFlag(KZChapter02Flags.Voucher)&&!session.HasFlag(KZChapter02Flags.Letter),"acquisition distinct from reading");Close();stage++;break;
                case 10:if(readStep==0&&(KZHud.IsModal||hands.State!=KZHandState.Idle))return;if(ReadBag("letter"))stage++;break;
                case 11:
                    if(readStep==1&&hands.IsInspecting)Capture();if(ReadBag("voucher"))stage++;break;
                case 12:
                    if(!d.Progress.CanArgument)return;
                    // Read Xu's note before the argument to verify the reverse-order branch.
                    if(ReadWorld("xuNote"))stage++;break;
                case 13:
                    if(ReadWorld("label"))stage++;break;
                case 14:
                    if(ReadWorld("friend",true))stage++;break;
                case 15:
                    if(ReadWorld("portrait",true))stage++;break;
                case 16:
                    Check(session.HasFlag(KZChapter02Flags.Identity)&&session.HasFlag(KZChapter02Flags.Linked),"identity and chapter1 relic-key associations reconciled");
                    Near("redThread");savedPosition=hands.view.transform.position;savedView=hands.view.transform.rotation;d.BeginEcho(false);stage++;break;
                case 17:
                    Check(d.IsEcho,"argument starts through real director");d.TogglePause();Check(d.Paused,"first play pause supported");d.Interrupt();
                    Check(!d.IsBusy&&!session.HasFlag(KZChapter02Flags.Argument),"interruption restores input and leaves echo retryable");
                    Check(Vector3.Distance(savedPosition,hands.view.transform.position)<.02f&&Quaternion.Angle(savedView,hands.view.transform.rotation)<.2f,"interrupt restores exact saved viewpoint without teleport cut");
                    d.BeginEcho(false);d.RequestSkip();d.ConfirmSkip();Check(!session.HasFlag(KZChapter02Flags.Argument)&&KZHud.HasReadingPage,"confirmed skip still requires summary close before reward");
                    Check(KZHud.LastReadBody.Contains("纸条说要一起走")&&KZHud.LastReadBody.Contains("抓住"),"paper-first variant preserves co-departure and grabbing facts");Close();stage++;break;
                case 18:
                    if(KZHud.IsModal)return;Check(session.HasFlag(KZChapter02Flags.Argument),"closing summary commits argument");
                    d.SetHypothesis(0);d.SetHypothesis(2);Check(session.HasFlag("C2.B2.HYPOTHESIS.HISTORY.0")&&session.HasFlag("C2.B2.HYPOTHESIS.HISTORY.2"),"hypotheses unscored with persistent history");
                    Near("redThread");savedPosition=hands.view.transform.position;savedView=hands.view.transform.rotation;
                    d.BeginEcho(false);stage=181;break;
                case 181:
                    if(d.IsBusy)return;
                    Check(KZHud.HasReadingPage,"full 41-second argument naturally completes to summary");
                    Check(Vector3.Distance(savedPosition,hands.view.transform.position)<.02f,"full performance restores saved location");
                    Close();stage=182;break;
                case 182:
                    if(KZHud.IsModal)return;d.BeginEcho(false);Check(d.IsReplay,"completed argument can be replayed");d.ExitReplay();
                    Check(!d.IsBusy&&session.HasFlag(KZChapter02Flags.Argument),"replay exit releases movement and preserves completed evidence");
                    d.Inspect(E("drawer"));stage=19;break;
                case 19:if(ReadWorld("hint",true))stage++;break;
                case 20:
                    Check(session.FindItem("c2.hint")!=null,"drawer hint can be collected after reverse mirror solution");
                    typeof(KZGameSession).GetMethod("LoadProgress",Private).Invoke(session,null);
                    Check(session.FindItem("c2.voucher")!=null&&session.HasFlag(KZChapter02Flags.Compartment)&&session.HasFlag(KZChapter02Flags.Argument),"disk save reload restores separate acquisition/read/echo state");
                    SceneManager.LoadScene(KZSceneNames.ChapterTwo);stage++;next+=1.5;break;
                case 21:
                    d=KZChapter02Director.Current;hands=KZHandInteraction.Current;player=d.player;d.photoFile="Chapter02-automated-test.png";
                    Check(d.Progress.CoreReady&&!d.IsBusy,"scene reload restores complete core without movement lock");
                    Check(!E("program").gameObject.activeSelf&&!E("hint").gameObject.activeSelf,"collected mirror/drawer objects stay absent after reload");
                    Near("eastLock");d.Inspect(E("eastLock"));Close();stage++;break;
                case 22:
                    if(d.IsEcho){eastStartedSeen=true;return;}
                    if(!eastStartedSeen)return;
                    Check(KZHud.HasReadingPage,"full east-door smoke/run/latch/knock sequence naturally completes to summary");
                    Close();stage++;break;
                case 23:
                    if(KZHud.IsModal)return;Check(session.HasFlag(KZChapter02Flags.East)&&!session.HasFlag(KZChapter02Flags.Lock)&&!d.EndingVisible,"east echo alone cannot finish before post-echo inspection/photo");
                    Near("eastLock");d.Inspect(E("eastLock"));Close();stage++;break;
                case 24:
                    if(KZHud.IsModal)return;Check(session.HasFlag(KZChapter02Flags.Lock)&&!session.HasFlag(KZChapter02Flags.Photo),"post-echo E inspection persisted, photograph still required");
                    Near("eastLock");d.StartCoroutine((System.Collections.IEnumerator)typeof(KZChapter02Director).GetMethod("RecordPhoto",Private).Invoke(d,null));stage++;break;
                case 25:
                    if(d.IsBusy)return;Check(session.HasFlag(KZChapter02Flags.Photo)&&File.Exists(d.PhotoPath),"actual URP camera capture writes valid photo before finish");Check(!d.EndingVisible&&KZHud.HasReadingPage,"conclusion closure required");Close();stage++;break;
                case 26:
                    if(KZHud.IsModal&&!d.EndingVisible)return;
                    Check(d.EndingVisible&&session.HasFlag(KZChapter02Flags.Done),"continuous chapter1-to-chapter2 play reaches to-be-continued");
                    if(File.Exists(d.PhotoPath))File.Delete(d.PhotoPath);passed=true;Finish();break;
            }
        }
        catch(Exception ex){log.AppendLine("FAIL stage="+stage+" "+ex);passed=false;Finish();}
    }
    static void Finish()
    {
        EditorApplication.update-=Tick;File.WriteAllText(KZChapter02Paths.Report("b2-playtests.txt"),log.ToString());
        SessionState.SetBool(Key+"Pass",passed);EditorApplication.isPlaying=false;
    }
}
#endif
