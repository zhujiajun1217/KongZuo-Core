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
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class KZChapter02ReachPlayTests
{
    const string Key="KZ.C2.ReachTests",Save="KongZuo.P0.Progress.v1";
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static int stage,index;
    static double next,deadline;
    static StringBuilder log;
    static KZChapter02Director d;
    static KZHandInteraction hands;
    static KZFirstPersonPlayer player;
    static KZGameSession session;
    static string[] ids={"drawer","hint","latch","cache","program","portrait","friend","life","redThread","xuNote","label","eastLock"};
    static bool pass;
    static KZChapter02ReachPlayTests(){EditorApplication.playModeStateChanged+=Changed;}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);log.AppendLine("PASS "+message);}
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("先停止播放。");
        KZProgressGuard.Begin("chapter2-standing-reach");
        SessionState.SetString(Key+"Scene",SceneManager.GetActiveScene().path);SessionState.SetBool(Key,true);
        KZChapter02Debug.SetStandaloneProgress();
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {stage=index=0;pass=false;log=new StringBuilder("Actual Chapter2 E selector / normal eye height / no through-wall pickup\n");next=EditorApplication.timeSinceStartup+2;deadline=next+120;EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update-=Tick;
            KZProgressGuard.End();SessionState.SetBool(Key,false);
            var scene=SessionState.GetString(Key+"Scene","");if(!string.IsNullOrEmpty(scene)&&File.Exists(scene))EditorSceneManager.OpenScene(scene);
            EditorApplication.Exit(SessionState.GetBool(Key+"Pass",false)?0:1);
        }
    }
    static KZChapter02Evidence E(string id)=>d.evidence.Single(e=>e.evidenceId==id);
    static void Close(){if(KZHud.HasReadingPage)typeof(KZHud).GetMethod("ClosePage",Private).Invoke(Object.FindFirstObjectByType<KZHud>(),null);}
    public static bool AimFromStanding(KZChapter02Evidence evidence,KZFirstPersonPlayer player,out string why)
    {
        var camera=player.GetComponentInChildren<Camera>();var cc=player.GetComponent<CharacterController>();
        var item=evidence.GetComponent<KZInteractable>();var col=item.interactionCollider!=null?item.interactionCollider:evidence.GetComponent<Collider>();
        var selector=player.GetComponent<KZInteractor>();var pickup=evidence.GetComponent<KZPickupItem>();
        float allowed=pickup==null?item.interactionDistance:pickup.EffectiveReach;
        var target=col.bounds.center;float height=camera.transform.position.y-player.transform.position.y;bool enabled=cc.enabled;cc.enabled=false;
        var candidates=new System.Collections.Generic.List<Vector3>();
        for(float x=target.x-1.6f;x<=target.x+1.6f;x+=.2f)for(float z=target.z-1.6f;z<=target.z+1.6f;z+=.2f)
        {
            var hits=Physics.RaycastAll(new Vector3(x,3,z),Vector3.down,4,~0,QueryTriggerInteraction.Ignore)
                .Where(h=>h.normal.y>.8f&&h.point.y<1.1f&&h.collider.GetComponentInParent<KZInteractable>()==null)
                .Where(h=>z<13.5f||h.point.y<.2f)
                .OrderByDescending(h=>h.point.y).ToArray();if(hits.Length==0)continue;
            Vector3 feet=hits[0].point+Vector3.up*.08f,eye=feet+Vector3.up*height;
            Vector3 delta=target-eye;if(delta.magnitude>allowed+.2f)continue;
            var blocking=Physics.OverlapCapsule(feet+Vector3.up*(cc.radius+.04f),feet+Vector3.up*(cc.height-cc.radius),cc.radius,~0,QueryTriggerInteraction.Ignore)
                .Where(c=>c.GetComponentInParent<KZFirstPersonPlayer>()==null && !(c.GetComponentInParent<KZInteractable>() is KZInteractable i&&!i.blocksWalking));
            if(blocking.Any())continue;
            if(Physics.Raycast(eye,delta.normalized,out var h,allowed+.001f,~0,QueryTriggerInteraction.Ignore)&&h.collider.GetComponentInParent<KZInteractable>()==item)candidates.Add(feet);
        }
        cc.enabled=enabled;
        foreach(var feet in candidates.OrderBy(f=>Mathf.Abs(Vector3.ProjectOnPlane(f-target,Vector3.up).magnitude-.75f)))
        {
            Vector3 at=feet+Vector3.up*height;player.TeleportView(at,Quaternion.LookRotation(target-at));Physics.SyncTransforms();
            if(selector.ResolveTarget(out var h,out _)==item)
            {why="feet="+player.transform.position+" eye="+camera.transform.position+" distance="+h.distance+" reach="+allowed;return true;}
        }
        why="no standing-eye E ray can reach "+evidence.evidenceId+" target="+target+" allowed="+allowed;return false;
    }
    static void Select(string id)
    {
        Check(AimFromStanding(E(id),player,out string why),"standing eye selector "+id+": "+why);
        var target=player.GetComponent<KZInteractor>().ResolveTarget(out _,out _);
        Check(target==E(id).GetComponent<KZInteractable>(),"actual first-hit interaction binding "+id);
        target.Interact();
    }
    static void Capture(string file)
    {
        var cam=hands.view;var rt=RenderTexture.GetTemporary(1280,720,24);var old=RenderTexture.active;float aspect=cam.aspect;
        try
        {
            cam.aspect=1280f/720;UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(KZChapter02ReachAudit.LogFolder+"/"+file+".png",image.EncodeToPNG());Object.Destroy(image);
        }
        finally{cam.aspect=aspect;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
    }

    static KZInteractable AimAt(Vector3 eye, Vector3 point)
    {
        player.TeleportView(eye, Quaternion.LookRotation(point - eye));
        Physics.SyncTransforms();
        return player.GetComponent<KZInteractor>().ResolveTarget(out _, out _);
    }

    static void Tick()
    {
        if(EditorApplication.timeSinceStartup<next||!EditorApplication.isPlaying)return;next=EditorApplication.timeSinceStartup+.1;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("stage="+stage+" index="+index+" hands="+hands?.State);
            switch(stage)
            {
                case 0:
                    d=KZChapter02Director.Current;player=d.player;hands=KZHandInteraction.Current;session=KZGameSession.EnsureExists();Close();stage++;break;
                case 1:
                    if(KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    Check(!E("hint").gameObject.activeSelf&&!E("program").gameObject.activeSelf,"hidden note and program remain gated on fresh save");
                    var key=E("maintenance");var target=key.GetComponent<Collider>().bounds.center;
                    Check(key.transform.position.x > 7f, "maintenance key is in the right stage passage");
                    Check(AimFromStanding(key,player,out string keyPosition),"right passage standing pose: "+keyPosition);
                    Vector3 eye=hands.view.transform.position;player.TeleportView(eye,Quaternion.LookRotation(target-eye));Physics.SyncTransforms();
                    Check(eye.y>2.3f,"key test preserves real raised-stage eye height "+eye.y);
                    var selector=player.GetComponent<KZInteractor>();var selected=selector.ResolveTarget(out var hit,out _);
                    Check(selected==key.GetComponent<KZInteractable>(),"key selects from right passage at normal height; ray="+hit.distance);
                    Check(key.GetComponent<KZPickupItem>().IsWithinReach(eye),"hand and HUD agree on key reach");
                    Check(AimAt(eye, target + Vector3.right * .15f) == selected,
                        "aiming at the toolbox beside the key also selects the key");
                    AimAt(eye, target);
                    Capture("key-standing-view");
                    // Same eye ray, beyond the new reach: no unlimited range.
                    Vector3 away=eye+(eye-target).normalized*1.3f;player.TeleportView(away,Quaternion.LookRotation(target-away));Physics.SyncTransforms();
                    Check(selector.ResolveTarget(out _,out bool far)==null&&far,"distant key is rejected with approach hint");
                    Check(!hands.Pickup(key.GetComponent<KZPickupItem>()),"direct pickup also rejects distant key");
                    player.TeleportView(eye,Quaternion.LookRotation(target-eye));Physics.SyncTransforms();
                    var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="临时测试遮挡";blocker.transform.position=(eye+target)*.5f;blocker.transform.localScale=Vector3.one*.2f;Physics.SyncTransforms();
                    Check(selector.ResolveTarget(out _,out _)==null,"real solid obstruction blocks key E selection");Object.DestroyImmediate(blocker);Physics.SyncTransforms();
                    selected=selector.ResolveTarget(out _,out _);selected.Interact();Check(hands.State==KZHandState.Reaching,"normal E selection starts key reach");stage++;break;
                case 2:
                    if(!hands.IsInspecting)return;Check(KZHud.HasReadingPage,"key reading opens after grab/lift");
                    Check(session.FindItem("c2.maintenance")==null&&!session.HasFlag(KZChapter02Flags.Key),"opening key inspection does not prematurely grant inventory");Capture("key-held");
                    hands.Abort();Check(hands.State==KZHandState.Idle&&E("maintenance").GetComponent<Collider>().enabled,"cancel/interruption restores key collider and movement");stage++;break;
                case 3:
                    if(KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;Select("maintenance");stage++;break;
                case 4:
                    if(!hands.IsInspecting)return;Check(session.HasFlag(KZChapter02Flags.Side("maintenance",false)),"opening the key inspection records its front");Close();stage++;break;
                case 5:
                    if(hands.State!=KZHandState.Idle||KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    Check(session.FindItem("c2.maintenance")!=null&&session.HasFlag(KZChapter02Flags.Key),"key persists and unlocks work gate after stow");
                    Check(!E("maintenance").GetComponent<Collider>().enabled&&E("maintenance").GetComponent<KZPickupItem>().Visuals.All(r=>!r.enabled),"collected key disappears and cannot be collected twice");Select("gate");stage++;break;
                case 6:
                    if(d.IsBusy)return;Check(session.HasFlag(KZChapter02Flags.Open),"key opens normal backstage work gate");
                    Check(AimFromStanding(E("drawer"),player,out string drawerWhy),"drawer reachable before opening: "+drawerWhy);
                    // Inspect true puzzle mechanisms to expose their items, then test all targets.
                    d.Inspect(E("drawer"));d.Inspect(E("latch"));d.Inspect(E("cache"));stage++;break;
                case 7:
                    if(index>=ids.Length){stage++;return;}
                    string id=ids[index++];Check(AimFromStanding(E(id),player,out string why),"all evidence "+id+": "+why);break;
                case 8:
                    var note = E("xuNote");
                    Check(AimFromStanding(note, player, out string pocketPosition),
                        "work coat pocket reachable from floor: " + pocketPosition);
                    // Approach the hanging coat from the room, facing its front.
                    Vector3 pocketEye = new Vector3(-3.85f, 1.70f, 16.58f);
                    var noteInteraction = note.GetComponent<KZInteractable>();
                    var coatTarget = note.transform.position + new Vector3(.16f, .24f, -.03f);
                    var coatSelection = AimAt(pocketEye, coatTarget);
                    player.GetComponent<KZInteractor>().ResolveTarget(out var coatHit, out _);
                    Check(coatSelection == noteInteraction,
                        "aiming at the coat around the pocket selects the note; hit=" + coatHit.collider?.name);
                    Check(!noteInteraction.blocksWalking, "pocket inspection box does not block walking");
                    var plate = GameObject.Find("姓名牌_许承山").GetComponent<MeshRenderer>();
                    Check(Vector3.Dot(-plate.transform.forward, (pocketEye - plate.transform.position).normalized) > 0f &&
                        plate.sharedMaterial.renderQueue < 2500 && plate.sharedMaterial.HasProperty("_BaseMap") &&
                        plate.sharedMaterial.GetTexture("_BaseMap") != null,
                        "opaque nameplate faces the room approach and carries its text texture");
                    Check(!Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .Any(label => label.name.StartsWith("美术资源状态_", StringComparison.Ordinal) ||
                            label.name == "标识_许承山工作服"), "obsolete floating text removed");
                    AimAt(pocketEye, plate.transform.position);
                    Capture("coat-nameplate");
                    AimAt(pocketEye, coatTarget);
                    noteInteraction.Interact();
                    stage++;
                    break;
                case 9:
                    if (!hands.IsInspecting) return;
                    Check(KZHud.HasReadingPage && hands.ActiveDefinition.id == "c2.xuNote",
                        "interacting at the coat opens the meeting note inspection");
                    Check(session.HasFlag(KZChapter02Flags.Side("xuNote",false)),
                        "opening the note inspection records its front without Enter");
                    Close();
                    stage++;
                    break;
                case 10:
                    if (KZHud.IsModal || hands.State != KZHandState.Idle) return;
                    Check(session.FindItem("c2.xuNote") != null, "work coat note goes into the bag");
                    SceneManager.LoadScene(KZSceneNames.ChapterTwo);
                    stage++;
                    next += 1;
                    break;
                case 11:
                    d=KZChapter02Director.Current;session=KZGameSession.EnsureExists();
                    Check(session.FindItem("c2.maintenance")!=null&&d.HasProgress(KZChapter02Flags.Key)&&d.HasProgress(KZChapter02Flags.Open),"scene reentry restores key and gate progress");
                    Check(!E("maintenance").GetComponent<Collider>().enabled,"saved key does not reappear on scene reentry");
                    reportFinish();break;
            }
        }
        catch(Exception e){log.AppendLine("FAIL "+e);pass=false;Finish();}
    }
    static void reportFinish(){log.AppendLine("CHAPTER02_REACH_PLAYMODE_PASS");pass=true;Finish();}
    static void Finish()
    {EditorApplication.update-=Tick;Directory.CreateDirectory(KZChapter02ReachAudit.LogFolder);File.WriteAllText(KZChapter02ReachAudit.LogFolder+"/playtests.txt",log.ToString());SessionState.SetBool(Key+"Pass",pass);EditorApplication.isPlaying=false;}
}
#endif
