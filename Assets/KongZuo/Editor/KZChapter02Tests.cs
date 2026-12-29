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
    static GameObject mainlineTheatre;
    static Transform chapterOneHistoricalModel;
    static Transform stageCrates;
    static bool walkDone;static string walkError;
    static bool eastStartedSeen;
    static int eastNaturalAttempts;
    static Quaternion openEntryGate;
    static int legacyReadStep;
    static bool sawDark;
    static float normalLamp;
    static bool DimmingFinished()
    {
        var story = KZStoryDirector.Current;
        bool frozen = (bool)typeof(KZFirstPersonPlayer).GetField("freezeWalking", Private).GetValue(story.player);
        if (story.IsBusy)
        {
            if (!frozen) throw new Exception("walking unlocked during fade");
            if (story.AuditoriumDarkness >= .99f && story.stageLamp.intensity < .01f) sawDark = true;
            return false;
        }
        Check(sawDark && !frozen && story.AuditoriumDarkness == 0 &&
            Mathf.Approximately(story.stageLamp.intensity, normalLamp), "dark interval locks walking and restores light and control");
        sawDark = false;
        return true;
    }
    static int eastPhase,replayPhase;
    static Vector3 eastSavedEye;static Quaternion eastSavedRot;
    static double eastStartDeadline;
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static KZChapter02Tests()
    {
        EditorApplication.playModeStateChanged += Changed;
        if (SessionState.GetBool(Key, false) && EditorApplication.isPlaying)
            EditorApplication.delayCall += AbortReloadedRun;
    }
    static void AbortReloadedRun()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
        File.WriteAllText(KZChapter02Paths.Report("interrupted-test.txt"),
            "The active test was interrupted by script recompilation. Formal progress restored; rerun with stable sources.\n");
        KZProgressGuard.End();
        SessionState.SetBool(Key+"Pass", false);
        EditorApplication.isPlaying = false;
    }
    static void Check(bool ok,string message)
    {
        if(!ok)throw new Exception(message);
        log.AppendLine("PASS "+message);
        File.WriteAllText(KZChapter02Paths.Report(ReportName), log.ToString());
    }
    [MenuItem("Tools/空座/第二章/运行B2实际播放回归（隔离进度）")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("请先退出播放。");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("请先保存场景。");
        KZProgressGuard.Begin("chapter2-playtests");
        SessionState.SetString(Key+"Scene",SceneManager.GetActiveScene().path);SessionState.SetBool(Key,true);
        KZChapter02Debug.SetFreshProgress();EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);EditorApplication.isPlaying=true;
    }
    public static void CommandLine(){SessionState.SetBool(Key+"Batch",true);Run();}
    static bool observedFireBed;
    static readonly System.Collections.Generic.HashSet<AudioClip> observedVoices = new();
    static bool ExitTest => SessionState.GetBool(Key+"Exit",false);
    static string ReportName => SessionState.GetBool(Key+"Lining",false) ? "program-lining-playtest.txt" : ExitTest ? "chapter-exit-playtest.txt" : SessionState.GetBool(Key+"Voices",false) ? "echo-voice-playtests.txt" : "b2-playtests.txt";

    public static void ChapterExitCommandLine()
    {
        KZProgressGuard.Begin("chapter-exit");
        SessionState.SetString(Key+"Scene",SceneManager.GetActiveScene().path);
        SessionState.SetBool(Key+"Batch",true);
        SessionState.SetBool(Key+"Exit",true);
        SessionState.SetBool(Key,true);
        KZChapter02Debug.SetFreshProgress();
        EditorSceneManager.OpenScene(KZSceneNames.ChapterOnePath);
        EditorApplication.isPlaying=true;
    }

    public static void LiningCommandLine()
    {
        SessionState.SetBool(Key+"Lining",true);
        VoiceCommandLine();
    }

    internal static void ClickProgramDetail(KZHandInteraction held)
    {
        var hud=Object.FindFirstObjectByType<KZHud>();
        var points=(System.Array)typeof(KZHud).GetField("details",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
        var point=points.Cast<object>().Single(p=>(int)p.GetType().GetField("number").GetValue(p)==27);
        typeof(KZHud).GetMethod("SelectDetail",Private).Invoke(hud,new[]{(object)held,point});
    }

    static void ExerciseLining()
    {
        var lining=hands.HeldModel.GetComponent<KZProgramLining>();
        Check(lining && lining.transform.Find("可撕内衬"),"paper lining on held model");
        Vector2 Project(Vector2 uv)
        {
            object[] args={uv,Vector2.zero};
            Check((bool)typeof(KZHandInteraction).GetMethod("ProjectDetail",Private).Invoke(hands,args),"back-cover projection");
            return (Vector2)args[1];
        }
        var start=Project(new Vector2(.82f,.82f));
        var end=Project(new Vector2(.24f,.34f));
        void Mouse(EventType type,Vector2 at)
        {
            var mouse=new Event { type=type, button=0, mousePosition=at };
            typeof(KZProgramLining).GetMethod("HandleDrag",Private).Invoke(lining,new object[]{mouse,1f,session});
        }
        Check((start-end).sqrMagnitude>1f,"drag endpoints "+start+" -> "+end+" viewport "+Screen.width+"x"+Screen.height);
        Mouse(EventType.MouseDown,start);
        Mouse(EventType.MouseDrag,end);
        Check(!session.HasFlag(KZChapter02Flags.Compartment) && !(bool)typeof(KZProgramLining).GetField("dragging",Private).GetValue(lining),
            "drag locked before magnifier dialogue");
        ClickProgramDetail(hands);
        Check(session.HasFlag("Inspection.c2.program.back.27"),"magnifier unlocks lining");
        Mouse(EventType.MouseDown,start);
        Check((bool)typeof(KZProgramLining).GetField("dragging",Private).GetValue(lining),"corner captures mouse");
        Mouse(EventType.MouseDrag,Vector2.Lerp(start,end,.3f));
        Check((float)typeof(KZProgramLining).GetField("peel",Private).GetValue(lining)>.2f,"drag curls the mesh");
        Mouse(EventType.MouseUp,start);
        Check(!session.HasFlag(KZChapter02Flags.Compartment) && session.FindItem("c2.voucher")==null,"partial tear gives no evidence");
        Mouse(EventType.MouseDown,start);
        Mouse(EventType.MouseDrag,end);
        Mouse(EventType.MouseUp,end);
        Mouse(EventType.MouseDown,start);
        Mouse(EventType.MouseDrag,end);
        Check(session.HasFlag(KZChapter02Flags.Compartment) &&
            session.Inventory.Count(x=>x.id=="c2.voucher")==1 && session.Inventory.Count(x=>x.id=="c2.letter")==1,
            "complete drag takes both documents exactly once: "+hands.ActiveDefinition.inspectionAction+" / "+session.HasFlag(KZChapter02Flags.Compartment)+" / "+string.Join(",",session.Inventory.Select(x=>x.id)));
    }

    public static void VoiceCommandLine()
    {
        KZProgressGuard.Begin("echo-voices");
        SessionState.SetString(Key+"Scene",SceneManager.GetActiveScene().path);
        SessionState.SetBool(Key+"Batch",true);
        SessionState.SetBool(Key+"Voices",true);
        SessionState.SetBool(Key,true);
        KZChapter02Debug.SetStandaloneProgress();
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
        EditorApplication.isPlaying=true;
    }

    public static void PrologueCommandLine()
    {
        KZProgressGuard.Begin("prologue-anomaly");
        SessionState.SetBool(Key+"Batch", true);
        SessionState.SetBool(Key+"Prologue", true);
        SessionState.SetBool(Key, true);
        KZChapter02Debug.SetFreshProgress();
        EditorSceneManager.OpenScene(KZSceneNames.ProloguePath);
        EditorApplication.isPlaying = true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            Application.runInBackground = true; // Process-only automation setting, never changes PlayerSettings.
            stage=readStep=legacyReadStep=eastNaturalAttempts=0;eastStartedSeen=false;
            log=new StringBuilder("Current resource-complete project: prologue through chapter2 actual Unity PlayMode\n");
            deadline=EditorApplication.timeSinceStartup+600;next=EditorApplication.timeSinceStartup+2;
            if (SessionState.GetBool(Key+"Prologue", false))
            {
                stage = 300;
                deadline = next + 90;
            }
            if (SessionState.GetBool(Key+"Voices",false))
            {
                observedVoices.Clear();
                observedFireBed=false;
                stage=700;
                deadline=next+120;
            }
            if (SessionState.GetBool(Key+"Lining",false)) { stage=710; deadline=next+40; }
            if (ExitTest) { stage=108; deadline=next+140; }
            EditorApplication.update+=Tick;
        }
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update-=Tick;
            KZProgressGuard.End();
            SessionState.SetBool(Key, false);
            SessionState.SetBool(Key+"Prologue", false);
            SessionState.SetBool(Key+"Voices", false);
            SessionState.SetBool(Key+"Lining", false);
            SessionState.SetBool(Key+"Exit", false);
            string scene=SessionState.GetString(Key+"Scene","");if(!string.IsNullOrEmpty(scene)&&File.Exists(scene))EditorSceneManager.OpenScene(scene);
            if(SessionState.GetBool(Key+"Batch",false))EditorApplication.Exit(SessionState.GetBool(Key+"Pass",false)?0:1);
        }
    }
    static bool NarrationPlaying(string clipName) =>
        Object.FindFirstObjectByType<KZHud>().GetComponents<AudioSource>().Any(source =>
            source.isPlaying && source.clip && source.clip.name == clipName);

    static void Close(){var hud=Object.FindFirstObjectByType<KZHud>();if(KZHud.HasReadingPage)typeof(KZHud).GetMethod("ClosePage",Private).Invoke(hud,null);}
    static KZChapter02Evidence E(string id)=>d.evidence.Single(x=>x.evidenceId==id);
    static void Near(string id)
    {
        Check(KZChapter02ReachPlayTests.AimFromStanding(E(id),player,out string why),"normal standing E ray "+id+": "+why);
    }
    static void InteractWorld(string id)
    {
        Near(id);
        var target=player.GetComponent<KZInteractor>().ResolveTarget(out _,out _);
        Check(target==E(id).GetComponent<KZInteractable>(),"runtime selector resolves "+id);
        target.Interact();
    }

    static KZInteractable LegacyItem(KZActionKind action)
        => Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None)
            .First(item => item.action == action);

    static void InteractLegacy(KZActionKind action)
    {
        var item = LegacyItem(action);
        var collider = item.interactionCollider != null ? item.interactionCollider : item.GetComponentInChildren<Collider>();
        var player = KZStoryDirector.Current.player;
        Vector3 point = collider.bounds.center;
        var offset = new Vector3(0, .62f, -.65f);
        player.TeleportView(point + offset, Quaternion.LookRotation(-offset));
        Physics.SyncTransforms();
        var selected = player.GetComponent<KZInteractor>().ResolveTarget(out _, out _);
        Check(selected != null && selected.action == action,
            "earlier chapter actual selector " + action + " / hit=" + selected?.name);
        selected.Interact();
    }

    static bool ReadLegacy(KZActionKind action, string flag)
    {
        if (legacyReadStep == 0)
        {
            if (KZHud.IsModal || KZHandInteraction.InputBlockedThisFrame) return false;
            InteractLegacy(action);
            if (action == KZActionKind.Phone)
            {
                var audio = KZAudioFeedback.Current;
                Check(audio != null && new SerializedObject(audio).FindProperty("phone").objectReferenceValue is AudioClip,
                    "prologue phone has its original ring sound assigned");
                Check(KZHud.IsModal && !KZHud.HasReadingPage && !session.HasFlag(flag),
                    "answering starts the subtitle call before advancing progress");
                legacyReadStep = 2;
                return false;
            }
            legacyReadStep = 1;
            return false;
        }
        if (legacyReadStep == 1)
        {
            if (!KZHud.HasReadingPage)
            {
                if (!KZHandInteraction.BlocksWorld && !KZHandInteraction.InputBlockedThisFrame)
                {
                    log.AppendLine("RETRY interrupted earlier chapter pickup " + action);
                    InteractLegacy(action);
                }
                return false;
            }
            Close();
            legacyReadStep = 2;
            return false;
        }
        if (KZHud.IsModal || KZHandInteraction.BlocksWorld || KZHandInteraction.InputBlockedThisFrame) return false;
        Check(session.HasFlag(flag), "earlier chapter reading completed " + action);
        legacyReadStep = 0;
        return true;
    }
    static bool ViewAtVantage()=>d.doorView!=null&&Vector3.Distance(hands.view.transform.position,d.doorView.position)<.1f
        &&Quaternion.Angle(hands.view.transform.rotation,d.doorView.rotation)<4f;
    static bool ViewRestored()=>Vector3.Distance(hands.view.transform.position,eastSavedEye)<.03f
        &&Quaternion.Angle(hands.view.transform.rotation,eastSavedRot)<.5f;
    static bool FramingOk()
    {
        var cam=hands.view;var eye=cam.transform.position;var fwd=cam.transform.forward;
        var east=d.actors.eastOrigin;
        var door=E("eastLock").GetComponent<Collider>().bounds.center+Vector3.up*1.1f;
        float half=Mathf.Atan(Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*cam.aspect)*Mathf.Rad2Deg;
        var runStart=east.TransformPoint(-3f,0f,0f);
        foreach(var point in new[]{runStart,east.TransformPoint(-1.8f,.9f,0f),east.TransformPoint(.4f,1.05f,0f),
            east.TransformPoint(.4f,1.35f,0f),door})
        {
            var delta=point-eye;float dist=delta.magnitude;
            if(Vector3.Angle(fwd,delta)>half*.9f)return false;
            if(Physics.Raycast(eye,delta,out var hit,dist,~0,QueryTriggerInteraction.Ignore)&&hit.distance<dist-.35f)return false;
        }
        return DistanceToPath(eye,runStart,E("eastLock").GetComponent<Collider>().bounds.center)>=1f;
    }
    static float DistanceToPath(Vector3 point,Vector3 a,Vector3 b)
    {
        var pa=Vector3.ProjectOnPlane(a,Vector3.up);var pb=Vector3.ProjectOnPlane(b,Vector3.up);
        var p=Vector3.ProjectOnPlane(point,Vector3.up);
        var ab=pb-pa;
        float t=Mathf.Clamp01(Vector3.Dot(p-pa,ab)/Mathf.Max(.001f,ab.sqrMagnitude));
        return Vector3.Distance(p,pa+ab*t);
    }
    static bool CapsuleClear()
    {
        var controller=player.GetComponent<CharacterController>();
        var bottom=player.transform.position+Vector3.up*(controller.radius+.12f);
        var top=player.transform.position+Vector3.up*(controller.height-controller.radius-.05f);
        foreach(var col in Physics.OverlapCapsule(bottom,top,controller.radius*.75f,~0,QueryTriggerInteraction.Ignore))
            if(col.GetComponentInParent<KZInteractable>()==null&&col.GetComponentInParent<KZFirstPersonPlayer>()==null
                &&col.GetComponentInParent<KZChapter02Echo>()==null)return false;
        return true;
    }
    static void CaptureEcho(string name)
    {
        var camera=hands.view;var rt=RenderTexture.GetTemporary(1280,720,24);var prev=RenderTexture.active;
        try
        {
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
            RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
            File.WriteAllBytes(KZChapter02Paths.Report(name),image.EncodeToPNG());Object.Destroy(image);
        }
        finally{RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);}
    }
    static bool ReadWorld(string id,bool back=false)
    {
        if(readStep==0){InteractWorld(id);readStep=1;return false;}
        if(readStep==1)
        {
            if(!hands.IsInspecting)return false;
            Check(session.HasFlag(KZChapter02Flags.Side(id,false)),id+" opening the inspection records the front without Enter");
            if(back)typeof(KZHandInteraction).GetField("flip",Private).SetValue(hands,180f);
            readStep=2;return false;
        }
        if(readStep==2){Close();readStep=3;return false;}
        if(KZHud.IsModal||hands.State!=KZHandState.Idle)return false;
        Check(session.HasFlag(KZChapter02Flags.Side(id,false)),id+" front read persisted after close");
        if(back)Check(session.HasFlag(KZChapter02Flags.Side(id,true)),id+" flipping to the back records the back side");
        readStep=0;return true;
    }
    static bool ReadBag(string id)
    {
        if(readStep==0){Check(hands.InspectSaved(session.FindItem("c2."+id)),"bag retrieves "+id+" with global hands");readStep=1;return false;}
        if(readStep==1){if(!hands.IsInspecting)return false;Check(session.HasFlag(KZChapter02Flags.Side(id,false)),"bag open records "+id+" front without Enter");Close();readStep=2;return false;}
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
        // Keep the PlayMode loop advancing while automation reads its logs.
        // This only requests editor frames; gameplay focus/interruption stays active.
        if (EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate();
        if(EditorApplication.timeSinceStartup<next||!EditorApplication.isPlaying)return;next=EditorApplication.timeSinceStartup+.12;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("stage="+stage+" read="+readStep+" hand="+hands?.State);
            switch(stage)
            {
                case 710:
                    hands=KZHandInteraction.Current;
                    session=KZGameSession.EnsureExists();
                    var program=hands.catalog.Find("c2.program");
                    var book=new KZInventoryRecord{id=program.id,title=program.title,body=program.frontText,category=program.category};
                    session.AddItem(book);
                    Check(hands.InspectSaved(book),"inventory opens old program");
                    stage=711;break;
                case 711:
                    if(!hands.IsInspecting)return;
                    typeof(KZHandInteraction).GetField("flip",Private).SetValue(hands,180f);
                    stage=712;next=EditorApplication.timeSinceStartup+.8;break;
                case 712:
                    ExerciseLining();
                    passed=true;Finish();break;
                case 700:
                    d=KZChapter02Director.Current;
                    session=KZGameSession.EnsureExists();
                    foreach(string flag in KZChapter02Flags.Core) session.TryAddFlag(flag);
                    session.TryAddFlag(KZChapter02Flags.East);
                    Close();
                    Time.timeScale=2f;
                    d.BeginEcho(false);
                    Check(d.IsEcho,"argument replay starts");
                    stage=701;break;
                case 701:
                case 702:
                    var beats=stage==701?d.data.argument:d.data.eastDoor;
                    if(d.IsEcho)
                    {
                        var bed=d.GetComponents<AudioSource>().FirstOrDefault(a=>a.clip && a.clip.name=="EastDoorFireBed");
                        if(stage==702 && !observedFireBed && bed && bed.isPlaying && bed.volume>0f)
                        {
                            Check(bed.loop && bed.clip.length>29f,"trimmed fire ambience plays during east-door replay");
                            d.TogglePause();Check(!bed.isPlaying,"fire pauses with the performance");
                            d.TogglePause();Check(bed.isPlaying,"fire resumes with the performance");
                            observedFireBed=true;
                        }
                        foreach(var voice in d.GetComponents<AudioSource>())
                            if(voice.clip && voice.isPlaying && beats.Any(b=>b.audio==voice.clip && b.subtitle==d.Subtitle))
                                observedVoices.Add(voice.clip);
                        break;
                    }
                    foreach(var beat in beats.Where(b=>b.speaker=="沈芸"||b.speaker=="许承山"||b.speaker=="林砚"))
                        Check(beat.audio && observedVoices.Contains(beat.audio),"subtitle and playing clip: "+beat.speaker+" / "+beat.subtitle);
                    if(stage==701)
                    {
                        d.BeginEcho(true);
                        Check(d.IsEcho,"east door replay starts");
                        stage=702;
                    }
                    else {
                        Check(observedFireBed && !d.GetComponents<AudioSource>().Any(a=>a.clip && a.clip.name=="EastDoorFireBed" && a.isPlaying),
                            "fire stops when returning from east-door replay");
                        passed=true;Finish();
                    }
                    break;
                case 0:
                    PureRules();
                    session = KZGameSession.EnsureExists();
                    Check(SceneManager.GetActiveScene().name == KZSceneNames.ChapterTwo &&
                        KZHud.HasReadingPage && KZHud.LastReadBody.Contains("回到第一章"),
                        "direct chapter two launch with no progress explains how to return");
                    Check(!session.HasFlag(KZChapter02Flags.Started), "direct launch does not save invalid chapter two progress");
                    Close();
                    stage++;
                    break;
                case 1:
                    if (SceneManager.GetActiveScene().name != KZSceneNames.ChapterOne) return;
                    Check(KZStoryDirector.Current != null, "closing the notice returns to playable chapter one");
                    session.TryAddFlag(KZChapter02Flags.Started); // Reproduce an older save stranded in chapter two.
                    Object.DestroyImmediate(session.gameObject); // Bootstrap owns the new session on restart.
                    SceneManager.LoadScene(KZSceneNames.Bootstrap);
                    next += .5;
                    stage = 101;
                    break;
                case 101:
                    if (SceneManager.GetActiveScene().name == KZSceneNames.Bootstrap) return;
                    Check(SceneManager.GetActiveScene().name == KZSceneNames.ChapterOne,
                        "bootstrap recovers an old chapter two save with missing prerequisites");
                    session = KZGameSession.EnsureExists();
                    session.RemoveFlag(KZChapter02Flags.Started);
                    Close();
                    stage = 102;
                    break;
                case 102:
                    if (KZHud.IsModal) return;
                    var earlyGate = Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None)
                        .Single(i => i.action == KZActionKind.BackstageDoor);
                    earlyGate.Interact();
                    Close();
                    stage = 103;
                    break;
                case 103:
                    if (KZHud.IsModal) return;
                    Check(SceneManager.GetActiveScene().name == KZSceneNames.ChapterOne &&
                        !KZTitleTransition.IsPlaying, "chapter one gate stays closed before the echo");
                    session.ResetSession(); // Inside KZProgressGuard's isolated test progress.
                    Object.DestroyImmediate(session.gameObject);
                    SceneManager.LoadScene(KZSceneNames.Bootstrap);
                    stage = 300;
                    next += .5;
                    break;
                case 300:
                    if (SceneManager.GetActiveScene().name == KZSceneNames.Bootstrap) return;
                    Check(SceneManager.GetActiveScene().name == KZSceneNames.Prologue,
                        "fresh continuous play begins in the prologue through Bootstrap");
                    session = KZGameSession.EnsureExists();
                    mainlineTheatre = GameObject.Find("KZ_MainlineTheatre");
                    Check(mainlineTheatre != null, "prologue loads the shared theatre");
                    stageCrates = mainlineTheatre.transform.Find("Reality2004/KZ_StageCrates");
                    Check(stageCrates != null && stageCrates.childCount == 4 && stageCrates.gameObject.activeInHierarchy,
                        "the four stage crates are visible from the prologue");
                    Check(KZHud.HasReadingPage && KZHud.LastReadBody.Contains("清点表"), "prologue introduction opens");
                    Close();
                    stage = 301;
                    break;
                case 301:
                    if (KZHud.IsModal || KZHandInteraction.InputBlockedThisFrame) return;
                    Check(session.HasFlag(KZFlags.Worksheet), "prologue worksheet closes through its callback");
                    InteractLegacy(KZActionKind.FrontDoor);
                    stage = 302;
                    break;
                case 302:
                    if (KZStoryDirector.Current.IsBusy) return;
                    Check(session.HasFlag(KZFlags.Door), "prologue front door opens");
                    if (ReadLegacy(KZActionKind.Phone, KZFlags.Phone)) stage = 303;
                    break;
                case 303:
                    if (ReadLegacy(KZActionKind.Seat07, KZFlags.Seat)) stage = 304;
                    break;
                case 304:
                    if (!ReadLegacy(KZActionKind.Register, KZFlags.Register)) return;
                    var story = KZStoryDirector.Current;
                    normalLamp = story.stageLamp.intensity;
                    story.AudienceEntered();
                    story.AudienceExited();
                    story.AudienceEntered();
                    Check(story.IsBusy && !story.anomalyShadow.activeSelf && !story.programProp.activeSelf,
                        "audience return starts dimming before the apparition");
                    stage = 320;
                    break;
                case 320:
                    if (!DimmingFinished()) return;
                    var prologue = KZStoryDirector.Current;
                    Check(session.HasFlag(KZFlags.AnomalyStarted) && prologue.anomalyShadow.activeInHierarchy &&
                        !prologue.programProp.activeSelf, "first fade reveals only the seated figure");
                    prologue.AudienceEntered();
                    Check(!prologue.IsBusy, "repeat entry does not replay the first fade");
                    prologue.player.TeleportView(new Vector3(8.45f, 1.6f, 3.55f), Quaternion.identity);
                    Physics.SyncTransforms();
                    stage = 321;
                    break;
                case 321:
                    if (!KZStoryDirector.Current.IsBusy) return;
                    stage = 305;
                    break;
                case 305:
                    if (!DimmingFinished()) return;
                    Check(session.HasFlag(KZFlags.AnomalyResolved) && !KZStoryDirector.Current.anomalyShadow.activeSelf &&
                        KZStoryDirector.Current.programProp.activeInHierarchy, "stage aisle trigger replaces figure with paper");
                    KZStoryDirector.Current.ApproachedSeat();
                    Check(!KZStoryDirector.Current.IsBusy, "second fade plays once");
                    InteractLegacy(KZActionKind.Program);
                    stage = 306;
                    break;
                case 306:
                    if (!KZHud.HasReadingPage)
                    {
                        if (!KZHandInteraction.BlocksWorld && !KZHandInteraction.InputBlockedThisFrame)
                        {
                            log.AppendLine("RETRY prologue program pickup after interruption");
                            InteractLegacy(KZActionKind.Program);
                        }
                        return;
                    }
                    Check(KZHud.IsHeldReading && KZHandInteraction.Current.ActiveDefinition.id == "evidence.program" &&
                        session.FindItem("evidence.program") == null, "paper is held for inspection before collection");
                    KZHandInteraction.Current.Abort();
                    stage = 322;
                    break;
                case 322:
                    if (KZHandInteraction.InputBlockedThisFrame) return;
                    LegacyItem(KZActionKind.Seat07).Interact();
                    stage = 323;
                    break;
                case 323:
                    if (!KZHud.HasReadingPage) return;
                    Check(KZHud.IsHeldReading && KZHandInteraction.Current.ActiveDefinition.id == "evidence.program",
                        "chair interaction also picks up the paper after interrupted inspection");
                    Close();
                    stage = 307;
                    break;
                case 307:
                    if (SceneManager.GetActiveScene().name != KZSceneNames.ChapterOne || KZTitleTransition.IsPlaying) return;
                    Check(session.HasFlag(KZFlags.PrologueDone) && session.HasFlag(KZFlags.Program),
                        "prologue program and original title transition load chapter one");
                    Check(!session.HasFlag(KZFlags.ChapterOneDone) && !session.HasFlag(KZChapter02Flags.Started),
                        "continuous play has not skipped chapter one or seeded chapter two progress");
                    Close();
                    stage = 324;
                    break;
                case 324:
                    if (KZHud.IsModal || KZHandInteraction.InputBlockedThisFrame) return;
                    Check(session.Inventory.Count(i => i.id == "evidence.program") == 1 &&
                        KZHandInteraction.Current.InspectSaved(session.FindItem("evidence.program")),
                        "paper stored exactly once and retrievable in chapter one");
                    stage = 325;
                    break;
                case 325:
                    if (!KZHud.HasReadingPage) return;
                    var paper = KZHandInteraction.Current.ActiveDefinition;
                    Check(KZHud.IsHeldReading && paper.frontImage && paper.backImage && !string.IsNullOrEmpty(paper.backText),
                        "bag inspection has both printed faces and the handwritten clue");
                    Close();
                    stage = 326;
                    break;
                case 326:
                    if (KZHandInteraction.BlocksWorld || KZHud.IsModal) return;
                    Check(!KZTitleTransition.IsPlaying && session.Inventory.Count(i => i.id == "evidence.program") == 1,
                        "rereading neither duplicates the paper nor replays the transition");
                    if (SessionState.GetBool(Key+"Prologue", false)) { passed = true; Finish(); break; }
                    stage = 308;
                    break;
                case 308:
                    if (ReadLegacy(KZActionKind.Ritual, KZFlags.Ritual)) stage = 309;
                    break;
                case 309:
                    if (ReadLegacy(KZActionKind.OldPhoto, KZFlags.Photo)) stage = 310;
                    break;
                case 310:
                    if (!ReadLegacy(KZActionKind.Ticket, KZFlags.Ticket)) return;
                    var puzzle = KZStoryDirector.Current.photoAlignment;
                    var reference = puzzle.referenceView;
                    KZStoryDirector.Current.player.TeleportView(reference.position, reference.rotation);
                    puzzle.ToggleAlignment();
                    Check(puzzle.IsActive, "chapter one alignment starts from collected photo and ticket");
                    stage = 311;
                    break;
                case 311:
                    if (!session.HasFlag(KZFlags.PhotoAligned)) return;
                    Check(!KZStoryDirector.Current.photoAlignment.IsActive, "chapter one precise alignment completes through live matching");
                    Close();
                    stage = 312;
                    break;
                case 312:
                    if (!ReadLegacy(KZActionKind.WorkRecord, KZFlags.WorkRecord)) return;
                    var relic = Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None)
                        .First(i => i.action == KZActionKind.RelicDecision);
                    relic.Interact();
                    var hud = Object.FindFirstObjectByType<KZHud>();
                    typeof(KZHud).GetField("relicChoice", Private).SetValue(hud, 1);
                    typeof(KZHud).GetMethod("SubmitRelic", Private).Invoke(hud, null);
                    stage = 104;
                    break;
                case 108:
                    session=KZGameSession.EnsureExists();
                    session.TryAddFlag(KZFlags.RelicIdentified);
                    var gameViewType=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                    EditorWindow.GetWindow(gameViewType).Focus();
                    Time.timeScale=3f;
                    mainlineTheatre=GameObject.Find("KZ_MainlineTheatre");
                    Close();stage=104;break;
                case 104:
                    if (KZHud.IsModal) return;
                    Check(session.HasFlag(KZFlags.RelicIdentified) && !session.HasFlag(KZFlags.EchoFinished),
                        "relic choice commits the prerequisite through the actual callback");
                    Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None)
                        .First(i => i.action == KZActionKind.Seat07).Interact();
                    Check(KZStoryDirector.Current.IsBusy, "seven-seat interaction starts the chapter one echo");
                    stage = 105;
                    break;
                case 105:
                    if (KZStoryDirector.Current.IsBusy)
                    {
                        var model = mainlineTheatre.transform.Find("Echo1992/1992辉煌");
                        if (model != null && model.gameObject.activeInHierarchy) chapterOneHistoricalModel = model;
                        return;
                    }
                    Check(chapterOneHistoricalModel != null, "chapter one echo uses the original historical theatre");
                    Check(session.HasFlag(KZFlags.EchoFinished) && session.HasFlag(KZFlags.ChapterOneDone),
                        "actual chapter one echo writes both completion flags");
                    Check(!KZHud.HasReadingPage, "echo returns directly to exploration");
                    var hint = (string)typeof(KZHud).GetMethod("LocationHint", Private)
                        .Invoke(Object.FindFirstObjectByType<KZHud>(), null);
                    Check(hint == KZStoryDirector.ChapterOneExitHint, "journal gives the same route after the echo");
                    var exitHud=Object.FindFirstObjectByType<KZHud>();
                    var lineField=typeof(KZHud).GetField("storyLine",Private);
                    var queued=(System.Collections.Generic.Queue<int>)typeof(KZHud).GetField("followingLines",Private).GetValue(exitHud);
                    Check((int)lineField.GetValue(exitHud)==21 && queued.Contains(22),
                        "completion schedules narration 21 followed by 22; focused="+Application.isFocused);
                    Time.timeScale=1f;
                    if (Application.isBatchMode && !Application.isFocused)
                    {
                        // In a windowless editor the HUD pauses speech. Exercise its normal dequeue path.
                        typeof(KZHud).GetMethod("AdvanceStoryLine",Private).Invoke(exitHud,null);
                        Check((int)lineField.GetValue(exitHud)==22,"second narration becomes current without door interaction");
                        stage=110;break;
                    }
                    stage = 109;
                    break;
                case 109:
                    if (!NarrationPlaying("21")) return;
                    stage=106;break;
                case 106:
                    if (!NarrationPlaying("22")) return;
                    Check(!KZHud.IsModal,"lines 21 and 22 play in sequence before the door is used");
                    goto case 110;
                case 110:
                    Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None)
                        .Single(i => i.action == KZActionKind.BackstageDoor).Interact();
                    Check(!KZHud.HasReadingPage, "backstage door starts transition without a reading page");
                    stage = 107;
                    break;
                case 107:
                    if (!KZTitleTransition.IsPlaying) return;
                    Check(KZHud.IsModal && SceneManager.GetActiveScene().name == KZSceneNames.ChapterOne,
                        "chapter title transition begins before loading and blocks input");
                    stage = 2;
                    break;
                case 2:
                    d=Object.FindFirstObjectByType<KZChapter02Director>();if(d==null)return;
                    if (KZTitleTransition.IsPlaying) return;
                    Check(SceneManager.GetActiveScene().name==KZSceneNames.ChapterTwo,"actual chapter1 backstage E -> chapter2 scene transition");
                    if (ExitTest) { passed=true; Finish(); break; }
                    Check(mainlineTheatre != null && GameObject.Find("KZ_MainlineTheatre") == mainlineTheatre &&
                        mainlineTheatre.transform.Find("Reality2004").gameObject.activeInHierarchy,
                        "the 2004 theatre persists from prologue to chapter two");
                    Check(!SceneManager.GetActiveScene().GetRootGameObjects().Any(root =>
                        root.name.StartsWith("chinese_yoke-back_armchair", StringComparison.Ordinal) &&
                        root.GetComponentsInChildren<Renderer>().Any(renderer => renderer.enabled)),
                        "chapter two draws the shared seats without its old seat renderers");
                    Check(mainlineTheatre.transform.Find("Reality2004/KZ_StageCrates") == stageCrates &&
                        stageCrates.gameObject.activeInHierarchy, "chapter two retains the original four stage crates");
                    hands=KZHandInteraction.Current;player=d.player;d.photoFile="Chapter02-automated-test.png";
                    Check(Vector3.ProjectOnPlane(player.transform.position-d.entry.position,Vector3.up).magnitude<.08f,
                        "transition leaves the player at the chapter two spawn");
                    Check(d.Objective=="前往舞台右侧通道工具箱，取得2004年临时维修钥匙",
                        "fresh chapter progress starts at the toolbox objective, not the work coat");
                    Structure();Close();stage++;break;
                case 3:
                    if(KZHud.IsModal)return;
                    d.Inspect(E("eastLock"));Check(!d.IsBusy&&!session.HasFlag(KZChapter02Flags.East),"early east door interaction blocked");stage++;break;
                case 4:if(ReadWorld("maintenance"))stage++;break;
                case 5:
                    InteractWorld("gate");stage++;break;
                case 6:
                    if(d.IsBusy)return;Check(session.HasFlag(KZChapter02Flags.Open),"maintenance key physically opens copied gate leaf/collider");
                    openEntryGate = d.gatePivot.localRotation;
                    d.StartCoroutine(Walk());stage=61;break;
                case 61:
                    if(!walkDone)return;Check(walkError==null,walkError??"real walking: left stairs, backstage, both rooms, east corridor");
                    // Deliberately solve mirror before drawer hint; do not reset or force stage flags.
                    InteractWorld("latch");InteractWorld("cache");Check(session.HasFlag(KZChapter02Flags.Cache)&&!session.HasFlag(KZChapter02Flags.Drawer),"mirror reverse discovery without hint supported");stage=7;break;
                case 7:if(ReadWorld("program"))stage++;break;
                case 8:
                    Check(session.FindItem("c2.program")!=null,"program persists in existing inventory");hands.InspectSaved(session.FindItem("c2.program"));stage++;break;
                case 9:
                    if(!hands.IsInspecting)return;
                    typeof(KZHandInteraction).GetField("flip",Private).SetValue(hands,180f);ClickProgramDetail(hands);hands.PerformInspectionAction();hands.PerformInspectionAction();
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
                    Near("redThread");savedPosition=hands.view.transform.position;savedView=hands.view.transform.rotation;player.GetComponent<KZInteractor>().ResolveTarget(out _,out _).Interact();stage++;break;
                case 17:
                    Check(d.IsEcho,"argument starts through real director");
                    Check(chapterOneHistoricalModel.gameObject.activeInHierarchy && !stageCrates.gameObject.activeInHierarchy,
                        "argument shows the same historical model that chapter one used");
                    Check(Quaternion.Angle(d.gatePivot.localRotation,openEntryGate)>90f,
                        "chapter entry gate closes during argument echo");
                    d.TogglePause();Check(d.Paused,"first play pause supported");d.Interrupt();
                    Check(Quaternion.Angle(d.gatePivot.localRotation,openEntryGate)<.1f,
                        "interrupted argument restores previously open entry gate");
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
                    Check(Quaternion.Angle(d.gatePivot.localRotation,openEntryGate)<.1f,
                        "completed argument restores entry gate progress");
                    Check(KZHud.HasReadingPage,"full 41-second argument naturally completes to summary");
                    Check(Vector3.Distance(savedPosition,hands.view.transform.position)<.02f,"full performance restores saved location");
                    Close();stage=182;break;
                case 182:
                    if(KZHud.IsModal)return;d.BeginEcho(false);Check(d.IsReplay,"completed argument can be replayed");d.ExitReplay();
                    Check(!d.IsBusy&&session.HasFlag(KZChapter02Flags.Argument),"replay exit releases movement and preserves completed evidence");
                    InteractWorld("drawer");stage=19;break;
                case 19:if(ReadWorld("hint",true))stage++;break;
                case 20:
                    Check(session.FindItem("c2.hint")!=null,"drawer hint can be collected after reverse mirror solution");
                    typeof(KZGameSession).GetMethod("LoadProgress",Private).Invoke(session,null);
                    Check(session.FindItem("c2.voucher")!=null&&session.HasFlag(KZChapter02Flags.Compartment)&&session.HasFlag(KZChapter02Flags.Argument),"disk save reload restores separate acquisition/read/echo state");
                    Object.DestroyImmediate(session.gameObject);
                    SceneManager.LoadScene(KZSceneNames.Bootstrap);stage=210;next+=1.5;break;
                case 210:
                    if (KZHud.IsModal || KZHandInteraction.InputBlockedThisFrame) return;
                    Check(SceneManager.GetActiveScene().name == KZSceneNames.ChapterTwo,
                        "bootstrap resumes valid chapter two progress");
                    session = KZGameSession.EnsureExists();
                    d=KZChapter02Director.Current;hands=KZHandInteraction.Current;player=d.player;d.photoFile="Chapter02-automated-test.png";
                    Check(d.Progress.CoreReady&&!d.IsBusy,"scene reload restores complete core without movement lock");
                    openEntryGate = d.gatePivot.localRotation;
                    Check(!E("program").gameObject.activeSelf&&!E("hint").gameObject.activeSelf,"collected mirror/drawer objects stay absent after reload");
                    eastSavedEye=hands.view.transform.position;eastSavedRot=hands.view.transform.rotation;
                    d.BeginEcho(true);stage=211;break;
                case 211:
                    if(!d.IsEcho)return;
                    if(!ViewAtVantage())return;
                    Check(GameObject.Find("KZ_MainlineTheatre").transform.Find("Echo1992/1992辉煌").gameObject.activeInHierarchy,
                        "east-door echo after resume shows the original chapter one theatre");
                    Check(Quaternion.Angle(d.gatePivot.localRotation,openEntryGate)>90f,
                        "chapter entry gate closes during east-door echo");
                    Check(FramingOk(),"east echo vantage frames the run, latch, knock and door without occlusion");
                    typeof(KZChapter02Director).GetMethod("OnApplicationFocus",Private).Invoke(d,new object[]{false});
                    Check(!d.IsBusy&&!session.HasFlag(KZChapter02Flags.East)&&ViewRestored()&&CapsuleClear(),
                        "focus-loss interrupt restores the saved viewpoint and keeps the controller clear");
                    Check(Quaternion.Angle(d.gatePivot.localRotation,openEntryGate)<.1f,
                        "focus loss restores entry gate progress");
                    Check(GameObject.Find("KZ_MainlineTheatre").transform.Find("Reality2004").gameObject.activeInHierarchy,
                        "interrupting the east-door echo restores the 2004 theatre");
                    stage=212;break;
                case 212:
                    d.BeginEcho(true);
                    if(!d.IsEcho)return;
                    if(!ViewAtVantage())return;
                    d.Interrupt();
                    Check(!d.IsBusy&&!session.HasFlag(KZChapter02Flags.East)&&ViewRestored()&&CapsuleClear(),
                        "manual interrupt restores the saved viewpoint and keeps the controller clear");
                    stage=213;break;
                case 213:
                    InteractWorld("eastLock");
                    Check(KZHud.HasReadingPage && KZHud.LastReadBody.Contains("周围的声音"),
                        "east lock opens the echo introduction after bootstrap resume");
                    eastSavedEye=hands.view.transform.position;eastSavedRot=hands.view.transform.rotation;
                    eastPhase=0;eastStartedSeen=false;eastStartDeadline=EditorApplication.timeSinceStartup+6;
                    Close();stage=22;break;
                case 22:
                    if(d.IsEcho)eastStartedSeen=true;
                    if(!eastStartedSeen&&EditorApplication.timeSinceStartup<eastStartDeadline)return;
                    Check(eastStartedSeen,"closing the east door introduction starts the echo");
                    if(d.IsEcho)
                    {
                        if(eastPhase==0){if(!ViewAtVantage())return;Check(FramingOk(),"east echo vantage frames the run, latch, knock and door without occlusion");eastPhase=1;return;}
                        if(eastPhase==1){if(!d.Subtitle.Contains("开门！"))return;CaptureEcho("east-echo-latch.png");eastPhase=2;return;}
                        if(eastPhase==2){if(!d.Subtitle.Contains("有人吗"))return;CaptureEcho("east-echo-knock.png");eastPhase=3;return;}
                        return;
                    }
                    if (!d.IsBusy && !KZHud.HasReadingPage && !session.HasFlag(KZChapter02Flags.East) && eastNaturalAttempts < 2)
                    {
                        // A real OS focus loss must restore gameplay. Retry the
                        // interrupted natural performance without granting evidence.
                        Check(ViewRestored(), "unexpected focus interruption restores east-door viewpoint before retry");
                        eastNaturalAttempts++;
                        log.AppendLine("RETRY east natural performance after external focus loss, attempt=" + eastNaturalAttempts);
                        eastStartedSeen=false;eastPhase=0;eastStartDeadline=EditorApplication.timeSinceStartup+6;
                        d.BeginEcho(true);
                        return;
                    }
                    Check(!d.IsBusy&&KZHud.HasReadingPage,"full east-door smoke/run/latch/knock sequence naturally completes to summary");
                    Check(Quaternion.Angle(d.gatePivot.localRotation,openEntryGate)<.1f,
                        "completed east-door echo restores entry gate progress");
                    Check(ViewRestored(),"east echo ends back at the saved viewpoint");
                    Check(GameObject.Find("KZ_MainlineTheatre").transform.Find("Reality2004").gameObject.activeInHierarchy,
                        "completing the east-door echo restores the 2004 theatre");
                    Check(CapsuleClear(),"east echo keeps the controller clear after the performance");
                    Close();stage=23;break;
                case 23:
                    if(KZHud.IsModal)return;
                    if(replayPhase==0)
                    {
                        Check(session.HasFlag(KZChapter02Flags.East)&&!session.HasFlag(KZChapter02Flags.Lock)&&!d.EndingVisible,"east echo alone cannot finish before post-echo inspection/photo");
                        d.BeginEcho(true);
                        Check(d.IsReplay,"completed east echo replays");
                        replayPhase=1;return;
                    }
                    if(replayPhase==1)
                    {
                        if(!d.IsBusy)return;if(!ViewAtVantage())return;
                        d.ExitReplay();
                        Check(!d.IsBusy&&ViewRestored()&&CapsuleClear(),"replay exit releases movement and restores the saved viewpoint");
                        replayPhase=2;return;
                    }
                    InteractWorld("eastLock");Close();replayPhase=0;stage++;break;
                case 24:
                    if(KZHud.IsModal)return;Check(session.HasFlag(KZChapter02Flags.Lock)&&!session.HasFlag(KZChapter02Flags.Photo),"post-echo E inspection persisted, photograph still required");
                    Near("eastLock");d.StartCoroutine((System.Collections.IEnumerator)typeof(KZChapter02Director).GetMethod("RecordPhoto",Private).Invoke(d,null));stage++;break;
                case 25:
                    if(d.IsBusy)return;Check(session.HasFlag(KZChapter02Flags.Photo)&&File.Exists(d.PhotoPath),"actual URP camera capture writes valid photo before finish");Check(!d.EndingVisible&&KZHud.HasReadingPage,"conclusion closure required");Close();stage++;break;
                case 26:
                    if(KZHud.IsModal&&!d.EndingVisible)return;
                    Check(d.EndingVisible&&session.HasFlag(KZChapter02Flags.Done),"continuous chapter1-to-chapter2 play reaches to-be-continued");
                    if(File.Exists(d.PhotoPath))File.Delete(d.PhotoPath);stage=260;break;
                case 260:
                {
                    // 用真实玩家存档的标志集复现“续玩直接提示调查许承山工作服”：
                    // 该存档在 12-06 夜间已完成前半章（工具箱/门/合照/镜链/凭证/信/争执），
                    // 纸条已入包但未读，东门未触发——目标指向工作服属于正确的存档恢复表现。
                    string[] userFlags={"CHAPTER1_DONE","CHAPTER1_STARTED","ECHO01_FINISHED","ECHO01_STARTED","RELIC_IDENTIFIED",
                        "C2.V1.STARTED","C2.V1.MAINT_KEY_2004","C2.V1.BACKSTAGE_OPEN","C2.V1.IDENTITY_CONFIRMED","C2.V1.FRIEND_PHOTO_READ",
                        "C2.B2.DRAWER_OPEN","C2.B2.MIRROR_LATCH_RIGHT","C2.B2.MIRROR_CACHE_OPEN","C2.B2.PROGRAM_ACQUIRED","C2.B2.COMPARTMENT_OPEN",
                        "C2.V1.PURCHASE_PROOF_READ","C2.V1.UNSENT_LETTER_READ","C2.V1.ARGUMENT_DONE",
                        "C2.V1.SIDE.program.FRONT","C2.V1.SIDE.voucher.FRONT","C2.V1.SIDE.voucher.BACK"};
                    string json="{\"flags\":["+string.Join(",",userFlags.Select(f=>"\""+f+"\""))+
                        "],\"files\":[],\"inventory\":[{\"id\":\"c2.xuNote\",\"title\":\"许承山工作服内袋纸条\",\"body\":\"芸：换幕的时候你从化妆间把包拿过来，我先去把东西放好。十一点，后门碰头，我们一道去车站。——承山\",\"sourceScene\":\"03_Chapter02\",\"category\":0,\"acquiredAt\":1796571179558}]}";
                    PlayerPrefs.SetString(Save,json);PlayerPrefs.Save();
                    Object.DestroyImmediate(session.gameObject);
                    SceneManager.LoadScene(KZSceneNames.ChapterTwo);stage=261;next+=1.5;break;
                }
                case 261:
                {
                    var probe=Object.FindFirstObjectByType<KZChapter02Director>();if(probe==null)return;
                    session=KZGameSession.EnsureExists();
                    Check(session.FindItem("c2.xuNote")!=null&&!session.HasFlag(KZChapter02Flags.Xu),
                        "user save reproduction: note collected but unread, earlier core steps already recorded");
                    Check(probe.Objective.Contains("许承山"),
                        "resuming the captured real save reproduces the reported coat objective (saved mid-chapter progress)");
                    Check(probe.Objective.Contains("背包"),
                        "objective offers the backpack read for the collected-but-unread note");
                    Check(probe.PreciseHint().Contains("背包"),
                        "precise hint offers the backpack read for the collected-but-unread note");
                    log.AppendLine("PASS user-save objective="+probe.Objective);
                    passed=true;Finish();break;
                }
            }
        }
        catch(Exception ex){log.AppendLine("FAIL stage="+stage+" "+ex);passed=false;Finish();}
    }
    static void Finish()
    {
        EditorApplication.update-=Tick;File.WriteAllText(KZChapter02Paths.Report(ReportName),log.ToString());
        SessionState.SetBool(Key+"Pass",passed);EditorApplication.isPlaying=false;
    }
}
#endif
