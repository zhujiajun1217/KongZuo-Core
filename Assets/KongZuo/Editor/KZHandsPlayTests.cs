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
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class KZHandsPlayTests
{
    const string Key="KZ.Hands.PlayCheck",SaveKey="KongZuo.P0.Progress.v1";
    static double deadline,next;
    static int stage;
    static StringBuilder report;
    static KZHandInteraction driver;
    static KZPickupItem borrowed,photo,ticket,stagePhoto;
    static KZFirstPersonPlayer player;
    static KZGameSession session;
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static bool batch;
    static KZItemDefinition original;
    static KZItemDefinition fast;
    static Vector3 photoPosition;static Quaternion photoRotation;
    static KZPhotoAlignmentPuzzle puzzle;
    static KZInventoryRecord saved;
        static KZPickupItem demoKey;
    static KZHandsPlayTests(){EditorApplication.playModeStateChanged+=Changed;}
    static void Check(bool value,string message){if(!value)throw new Exception(message);report.AppendLine("PASS "+message);}
    [MenuItem("Tools/空座/全局手持/运行实际播放回归（隔离进度）")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("退出播放后测试。");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("先保存场景；测试不会丢弃编辑。");
        SessionState.SetString(Key+"Save",PlayerPrefs.GetString(SaveKey,""));SessionState.SetBool(Key+"HadSave",PlayerPrefs.HasKey(SaveKey));
        SessionState.SetString(Key+"Scene",SceneManager.GetActiveScene().path);SessionState.SetBool(Key,true);
        PlayerPrefs.DeleteKey(SaveKey);PlayerPrefs.Save();
        EditorSceneManager.OpenScene(KZSceneNames.ChapterOnePath);EditorApplication.isPlaying=true;
    }
    public static void CommandLine(){SessionState.SetBool(Key+"Batch",true);Run();}
    public static void PhotoCommandLine()
    {
        SessionState.SetBool(Key+"Photos",true);
        CommandLine();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            report=new StringBuilder("Unity global hands/inventory/photo actual PlayMode\n");
            stage=0;deadline=EditorApplication.timeSinceStartup+100;next=EditorApplication.timeSinceStartup+2;
            batch=SessionState.GetBool(Key+"Batch",false);EditorApplication.update+=Tick;
        }
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update-=Tick;
            if(SessionState.GetBool(Key+"HadSave",false))PlayerPrefs.SetString(SaveKey,SessionState.GetString(Key+"Save",""));
            else PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();SessionState.SetBool(Key,false);SessionState.SetBool(Key+"Photos",false);
            string old=SessionState.GetString(Key+"Scene","");if(!string.IsNullOrWhiteSpace(old)&&File.Exists(old))EditorSceneManager.OpenScene(old);
            if(batch)EditorApplication.Exit(SessionState.GetBool(Key+"Pass",false)?0:1);
        }
    }
    static void Close()
    {typeof(KZHud).GetMethod("ClosePage",Private).Invoke(Object.FindFirstObjectByType<KZHud>(),null);}
    static void Near(KZPickupItem item)
    {
        var col=item.GetComponent<Collider>();Vector3 point=col.bounds.center;
        player.TeleportView(point+new Vector3(0,.5f,-.55f),Quaternion.LookRotation(new Vector3(0,-.5f,.55f)));
        Physics.SyncTransforms();
    }
    static void Speed(KZPickupItem item)
    {
        original=item.definition;fast=Object.Instantiate(original);
        fast.reachSeconds=.12f;fast.liftSeconds=.18f;fast.stowSeconds=.18f;item.definition=fast;
    }
    static void RestoreDefinition(KZPickupItem item)
    {if(original!=null)item.definition=original;if(fast!=null)Object.Destroy(fast);fast=null;original=null;}
    static void Capture(string file)
    {
        var camera=driver.view;var rt=RenderTexture.GetTemporary(1280,720,24);var old=RenderTexture.active;float aspect=camera.aspect;
        try
        {
            camera.aspect=1280f/720;
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
            RenderTexture.active=rt;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(KZHandsSetup.LogPath+"/"+file+".png",image.EncodeToPNG());Object.Destroy(image);
        }
        finally{camera.aspect=aspect;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
    }
    static void Tick()
    {
        if(EditorApplication.timeSinceStartup<next||!EditorApplication.isPlaying)return;next=EditorApplication.timeSinceStartup+.1;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("stage="+stage+" hand="+driver?.State);
            switch(stage)
            {
                case 0:
                    driver=Object.FindFirstObjectByType<KZHandInteraction>();session=KZGameSession.EnsureExists();
                    player=Object.FindFirstObjectByType<KZFirstPersonPlayer>();
                    Check(driver!=null&&driver.hands!=null&&driver.catalog!=null,"global driver with serialized bones, animator and catalog");
                    Check(driver.hands.leftFingers.Length==15&&driver.hands.rightFingers.Length==15,"five fingers and three joints on each hand");
                    Check(driver.hands.skins.All(s=>s.sharedMesh.boneWeights.Length>0),"real skinned mesh and bones, not floating hand sprites");
                    Close();stage=1;break;
                case 1:
                    if(KZHud.IsModal)return;
                    var pickups=Object.FindObjectsByType<KZPickupItem>(FindObjectsInactive.Include,FindObjectsSortMode.None);
                    photo=pickups.First(p=>p.interaction.action==KZActionKind.OldPhoto);
                    stagePhoto=pickups.Single(p=>p.interaction && p.interaction.action==KZActionKind.StagePhoto);
                    if(SessionState.GetBool(Key+"Photos",false))
                    {
                        Near(photo);photo.interaction.Interact();stage=91;break;
                    }
                    ticket=pickups.First(p=>p.interaction.action==KZActionKind.Ticket);
                    borrowed=pickups.First(p=>p.interaction.action==KZActionKind.SeatRecord);
                    Check(photo.definition.disposition==KZItemDisposition.Collect&&borrowed.definition.disposition==KZItemDisposition.ReturnToScene,"per-item collection policy");
                    Near(borrowed);Speed(borrowed);borrowed.interaction.Interact();Check(driver.State==KZHandState.Reaching,"E dispatch begins reach before UI");
                    Check(!KZHud.HasReadingPage,"reading waits for grab and lift");stage=2;break;
                case 2:
                    if(!driver.IsInspecting)return;
                    Check(KZHud.HasReadingPage&&driver.HeldModel!=null,"held scene model and reading UI coexist");
                    Check(borrowed.Visuals.All(r=>!r.enabled),"world source hidden while held");
                    Check(driver.hands.skins.All(s=>!s.enabled),"hidden arms during inspection");
                    foreach(var skin in driver.hands.skins)report.AppendLine("SKIN "+skin.name+" materials="+string.Join(",",skin.sharedMaterials.Select(m=>m.name)));
                    Check(driver.HeldModel.GetComponentsInChildren<KZInteractable>(true).Length==0&&driver.HeldModel.GetComponentsInChildren<Collider>(true).Length==0,"visual clone cannot duplicate story triggers or colliders");
                    Check(driver.view.GetUniversalAdditionalCameraData().cameraStack.Any(c=>c!=null&&c.name=="第一人称手部摄像机"),"URP hand overlay avoids world surface clipping");
                    Check(Vector3.Distance(driver.hands.leftHand.position,driver.hands.leftTarget.position)<.08f,"left hand IK contacts hold point");
                    stage=21;next=EditorApplication.timeSinceStartup+.25;break;
                case 21:
                    Capture("01-borrowed-held");
                    ScreenCapture.CaptureScreenshot(KZHandsSetup.LogPath+"/03-reading-ui.png");
                    stage=22;next=EditorApplication.timeSinceStartup+.6;break;
                case 22:
                    Close();stage=3;break;
                case 3:
                    if(driver.State!=KZHandState.Idle||KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    Check(borrowed.Visuals.Any(r=>r.enabled)&&session.FindItem(borrowed.definition.id)==null,"borrowed item returned, never collected");
                    RestoreDefinition(borrowed);
                    Near(photo);Speed(photo);photo.interaction.Interact();stage=4;break;
                case 4:
                    if(!driver.IsInspecting)return;
                    Check(!session.HasFlag(KZFlags.Photo),"story flag deferred while held");
                    stage=41;next=EditorApplication.timeSinceStartup+.25;break;
                case 41:
                    Capture("02-photo-held");Close();stage=5;break;
                case 5:
                    if(driver.State!=KZHandState.Idle||KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    saved=session.FindItem(photo.definition.id);
                    Check(saved!=null&&session.HasFlag(KZFlags.Photo),"stow saves inventory and delivers original story callback");
                    Check(!photo.interaction.enabled&&photo.Visuals.All(r=>!r.enabled),"collected scene item no longer visible or interactable");
                    Check(!session.AddItem(saved)&&session.Inventory.Count==1,"duplicate pickup cannot create second inventory record");
                    Check(PlayerPrefs.GetString(SaveKey).Contains(saved.title),"existing read archive preserved");
                    RestoreDefinition(photo);
                    driver.InspectSaved(saved);stage=6;break;
                case 6:
                    if(!driver.IsInspecting)return;
                    Check(KZHud.LastReadBody==saved.body,"inventory reopen retains text");
                    Close();stage=7;break;
                case 7:
                    if(driver.State!=KZHandState.Idle||KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    Check(session.Inventory.Count==1,"inventory reinspection is idempotent");
                    var bag=player.GetComponent<KZInventoryUI>();bag.Open();
                    Check(KZInventoryUI.IsOpen&&Cursor.lockState==CursorLockMode.None,"inventory UI opens with mouse control");
                    bag.Close();Check(!KZInventoryUI.IsOpen,"inventory close restores exploration");
                    Near(ticket);Speed(ticket);ticket.interaction.Interact();stage=8;break;
                case 8:
                    if(!driver.IsInspecting)return;
                    driver.enabled=false;
                    Check(driver.State==KZHandState.Idle&&!session.HasFlag(KZFlags.Ticket),"disabled/interrupted held reading cannot complete story");
                    Check(ticket.Visuals.Any(r=>r.enabled)&&ticket.GetComponent<Collider>().enabled,"abort restores source render and collision");
                    driver.enabled=true;
                    RestoreDefinition(ticket);
                    session.TryAddFlag(KZFlags.Ticket);
                    stage=81;break;
                case 81:
                    if(KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    var keyDefinition=driver.catalog.Find("tool.maintenance-key");
                    var keyObject=new GameObject("测试用功能钥匙");
                    var keyModel=Object.Instantiate(keyDefinition.inspectionModel,keyObject.transform);
                    keyObject.transform.position=driver.view.transform.position+driver.view.transform.forward*.6f;
                    foreach(var c in keyObject.GetComponentsInChildren<Collider>(true))Object.Destroy(c);
                    demoKey=keyObject.AddComponent<KZPickupItem>();demoKey.definition=keyDefinition;demoKey.visualRoot=keyModel.transform;
                    Check(driver.Pickup(demoKey),"functional key uses same global interface");
                    stage=82;break;
                case 82:
                    if(!driver.IsInspecting)return;
                    Check(driver.hands.grip==KZGripStyle.RightRing,"right-hand ring grip selected for key");
                    Close();stage=83;break;
                case 83:
                    if(driver.State!=KZHandState.Idle||KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    Check(session.FindItem("tool.maintenance-key")!=null,"functional key collection persists without chapter-specific manager");
                    Object.Destroy(demoKey.gameObject);
                    Near(stagePhoto);stagePhoto.interaction.Interact();stage=93;break;
                case 91:
                    if(!driver.IsInspecting)return;
                    Close();stage=92;break;
                case 92:
                    if(driver.State!=KZHandState.Idle||KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    Check(session.FindItem(photo.definition.id)!=null,"first photo stows in backpack");
                    Near(stagePhoto);stagePhoto.interaction.Interact();stage=93;break;
                case 93:
                    if(!driver.IsInspecting)return;
                    Close();stage=94;break;
                case 94:
                    if(driver.State!=KZHandState.Idle||KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    var second=session.FindItem(stagePhoto.definition.id);
                    Check(second!=null && session.FindItem(photo.definition.id)!=null && photo.definition.id!=second.id,
                        "both mainline photos have distinct inventory entries");
                    Check(session.HasFlag(KZFlags.Photo) && session.HasFlag(KZFlags.StagePhoto),"both photo callbacks complete");
                    Check(!stagePhoto.interaction.enabled && stagePhoto.Visuals.All(r=>!r.enabled),"second photo leaves the table");
                    Check(driver.InspectSaved(second),"stage photo reopens from catalog");
                    stage=95;break;
                case 95:
                    if(!driver.IsInspecting)return;
                    Check(driver.HeldModel && driver.ActiveDefinition==stagePhoto.definition,"backpack displays correct photo model");
                    Close();stage=96;break;
                case 96:
                    if(driver.State!=KZHandState.Idle||KZHud.IsModal||KZHandInteraction.InputBlockedThisFrame)return;
                    if(SessionState.GetBool(Key+"Photos",false))
                    {
                        SceneManager.LoadScene(KZSceneNames.Prologue);stage=97;break;
                    }
                    puzzle=Object.FindFirstObjectByType<KZPhotoAlignmentPuzzle>();
                    photoPosition=driver.view.transform.position;photoRotation=driver.view.transform.rotation;
                    if(!puzzle.IsActive)puzzle.ToggleAlignment();
                    Check(puzzle.IsActive&&!KZHandInteraction.BlocksWorld,"photo alignment keeps free movement");
                    Check(Vector3.Distance(driver.view.transform.position,photoPosition)<.00001f&&Quaternion.Angle(driver.view.transform.rotation,photoRotation)<.001f,"starting alignment never teleports body or camera");
                    player.TeleportView(puzzle.referenceView.position,puzzle.referenceView.rotation);stage=9;break;
                case 97:
                    var theatre=GameObject.Find("KZ_MainlineTheatre");
                    var tablePhoto=theatre.transform.Find("Reality2004/1992留座戏现场照");
                    Check(tablePhoto && !tablePhoto.gameObject.activeSelf,"prologue hides the table photo on the shared theatre");
                    report.AppendLine("PHOTO_PLAYMODE_PASS");Finish(true);break;
                case 9:
                    if(!session.HasFlag(KZFlags.PhotoAligned))return;
                    Check(!puzzle.IsActive&&driver.State==KZHandState.Idle,"real-time hold confirms photo and releases hand pose");
                    Close();stage=10;break;
                case 10:
                    if(KZHud.IsModal)return;
                    SceneManager.LoadScene(KZSceneNames.Prologue);stage=11;next=EditorApplication.timeSinceStartup+1;break;
                case 11:
                    Check(KZGameSession.EnsureExists().FindItem(saved.id)!=null,"inventory survives real scene transition");
                    session=KZGameSession.EnsureExists();Object.DestroyImmediate(session.gameObject);
                    session=KZGameSession.EnsureExists();
                    Check(session.FindItem(saved.id)!=null&&session.HasFlag(KZFlags.PhotoAligned),"inventory and story flags restore from disk");
                    Check(PlayerPrefs.GetString(SaveKey).Contains(saved.title),"old read files retained across load");
                    report.AppendLine("PLAYMODE_PASS");Finish(true);break;
            }
        }
        catch(Exception e){report.AppendLine("FAIL "+e);Finish(false);}
    }
    static void Finish(bool pass)
    {
        if(driver!=null)driver.Abort();
        Directory.CreateDirectory(KZHandsSetup.LogPath);File.WriteAllText(KZHandsSetup.LogPath+"/playtests.txt",report.ToString());
        SessionState.SetBool(Key+"Pass",pass);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
    }
}
#endif
