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
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class KZInteractionFeedbackTests
{
    const string Key="KZ.Feedback.Tests",Save="KongZuo.P0.Progress.v1";
    static StringBuilder report;
    static int stage;
    static double deadline,next;
    static float started;
    static bool passed,walking,walkFinished;
    static string walkError;
    static KZHandInteraction hands;
    static KZFirstPersonPlayer player;
    static KZGameSession session;
    static KZPickupItem ticket;
    static KZPhotoAlignmentPuzzle puzzle;
    static readonly BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static KZInteractionFeedbackTests(){EditorApplication.playModeStateChanged+=Changed;}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);report.AppendLine("PASS "+message);}
    public static void Run()
    {
        report=new StringBuilder("Unity actual frontend collision / ticket rendering / precision photo tests\n");
        foreach(string path in KZInteractionFeedbackFix.Scenes)
        {
            var scene=EditorSceneManager.OpenScene(path);
            foreach(string name in new[]{"办公室木桌（装饰）","前厅长桌（装饰）"})
            {
                var t=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(x=>x.name==name);
                Bounds visual=default;bool first=true;
                foreach(var r in t.GetComponentsInChildren<Renderer>())if(r.enabled){if(first){visual=r.bounds;first=false;}else visual.Encapsulate(r.bounds);}
                var physical=t.GetComponent<BoxCollider>().bounds;
                Check(Vector3.Distance(visual.center,physical.center)<.003f&&Vector3.Distance(visual.size,physical.size)<.004f,scene.name+" table collider equals visible mesh "+name);
            }
            var shell=Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Single(c=>KZInteractionFeedbackFix.Hierarchy(c.transform).Contains("99_PhysicalColliders_Floor01"));
            var parts=KZInteractionFeedbackFix.Components(shell.sharedMesh,shell.transform);
            Check(!parts.Any(p=>Vector3.Distance(p.bounds.center,new Vector3(-7.28f,.88f,-15.42f))<.08f||Vector3.Distance(p.bounds.center,new Vector3(7.5f,.75f,-15.95f))<.08f),scene.name+" both hidden legacy tabletops removed without replacing building");
            Physics.SyncTransforms();
            foreach(float side in new[]{-1f,1f})
            {
                Vector3 at=new Vector3(side*7.5f,0,-15.1f);
                var hits=Physics.OverlapCapsule(at+Vector3.up*.35f,at+Vector3.up*1.45f,.29f,~0,QueryTriggerInteraction.Ignore).Where(c=>c.GetComponentInParent<KZFirstPersonPlayer>()==null).ToArray();
                Check(hits.Length==0,scene.name+" room front is clear side="+side+(hits.Length>0?" blocked by "+string.Join(",",hits.Select(h=>h.name)):""));
            }
        }
        SessionState.SetString(Key+"EditReport",report.ToString());SessionState.SetString(Key+"Save",PlayerPrefs.GetString(Save,""));SessionState.SetBool(Key+"Had",PlayerPrefs.HasKey(Save));
        SessionState.SetBool(Key,true);PlayerPrefs.DeleteKey(Save);PlayerPrefs.Save();
        EditorSceneManager.OpenScene(KZSceneNames.ChapterOnePath);EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {report=new StringBuilder(SessionState.GetString(Key+"EditReport",""));stage=0;next=EditorApplication.timeSinceStartup+2;deadline=next+240;EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update-=Tick;
            if(SessionState.GetBool(Key+"Had",false))PlayerPrefs.SetString(Save,SessionState.GetString(Key+"Save",""));else PlayerPrefs.DeleteKey(Save);
            PlayerPrefs.Save();SessionState.SetBool(Key,false);EditorApplication.Exit(SessionState.GetBool(Key+"Pass",false)?0:1);
        }
    }
    static void Close(){if(KZHud.HasReadingPage)typeof(KZHud).GetMethod("ClosePage",Private).Invoke(Object.FindFirstObjectByType<KZHud>(),null);}
    static Texture2D Render()
    {
        var cam=hands.view;var rt=RenderTexture.GetTemporary(1280,720,24);var old=RenderTexture.active;float aspect=cam.aspect;
        try
        {
            cam.aspect=1280f/720;UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
            RenderTexture.active=rt;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();return image;
        }
        finally{cam.aspect=aspect;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
    }
    static void AssertTicketVisible(string imageName,int minimum)
    {
        var rs=hands.HeldModel.GetComponentsInChildren<Renderer>();var visible=Render();
        foreach(var r in rs)r.enabled=false;var without=Render();foreach(var r in rs)r.enabled=true;
        var a=visible.GetPixels32();var b=without.GetPixels32();int pixels=0;
        for(int i=0;i<a.Length;i++)if(Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b)>18)pixels++;
        File.WriteAllBytes(KZInteractionFeedbackFix.LogPath+"/"+imageName+".png",visible.EncodeToPNG());
        Object.Destroy(visible);Object.Destroy(without);Check(pixels>=minimum,"ticket actually draws "+pixels+" distinct pixels: "+imageName);
    }
    static IEnumerator WalkRooms()
    {
        walking=true;walkFinished=false;walkError=null;player.enabled=false;var cc=player.GetComponent<CharacterController>();
        var probe=player.gameObject.AddComponent<KZFeedbackCollisionProbe>();
        foreach(float side in new[]{-1f,1f})
        {
            player.Teleport(new Vector3(side*6.2f,.08f,-14.55f),Quaternion.identity);
            foreach(Vector3 target in new[]{new Vector3(side*6.2f,0,-15.1f),new Vector3(side*8.7f,0,-15.1f),new Vector3(side*9.35f,0,-15.1f),new Vector3(side*9.35f,0,-16.5f)})
            {
                int steps=0;
                while(Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up).magnitude>.12f)
                {
                    var delta=Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up);const float dt=.02f;
                    cc.Move(delta.normalized*Mathf.Min(delta.magnitude,2.5f*dt)+Vector3.down*2*dt);Physics.SyncTransforms();steps++;
                    if(steps>240)
                    {
                        walkError="walk blocked at "+player.transform.position+" towards "+target;
                        foreach(var c in probe.contacts.Values)report.AppendLine("ACTUAL CONTACT "+c);
                        Vector3 center=player.transform.TransformPoint(cc.center);
                        foreach(var hit in Physics.CapsuleCastAll(center-Vector3.up*(cc.height/2-cc.radius),center+Vector3.up*(cc.height/2-cc.radius),cc.radius+.08f,delta.normalized,1))
                            if(hit.collider!=cc)report.AppendLine("WALK BLOCK "+KZInteractionFeedbackFix.Hierarchy(hit.collider.transform)+" hit="+hit.point+" normal="+hit.normal+" bounds="+hit.collider.bounds);
                        foreach(float y in new[]{.1f,.4f,.8f,1.1f,1.6f})
                        foreach(var hit in Physics.RaycastAll(new Vector3(player.transform.position.x,y,-14),Vector3.back,3))
                        {
                            report.AppendLine("FRONT RAY y="+y+" "+KZInteractionFeedbackFix.Hierarchy(hit.collider.transform)+" hit="+hit.point+" triangle="+hit.triangleIndex);
                            if(hit.collider is MeshCollider mc&&hit.triangleIndex>=0)
                            {var ix=mc.sharedMesh.triangles;var vv=mc.sharedMesh.vertices;report.AppendLine("TRIANGLE "+string.Join(" | ",new[]{0,1,2}.Select(j=>mc.transform.TransformPoint(vv[ix[hit.triangleIndex*3+j]]).ToString("F4"))));}
                        }
                        break;
                    }
                }
                if(walkError!=null)break;report.AppendLine("PASS real CharacterController traversed room="+side+" to "+target);
            }
            if(walkError!=null)break;
        }
        Object.Destroy(probe);player.enabled=true;walking=false;walkFinished=true;
        yield break;
    }
    static void Pose(Vector3 offset,Quaternion rotation){player.TeleportView(puzzle.referenceView.position+offset,rotation);Physics.SyncTransforms();}
    static void Tick()
    {
        if(EditorApplication.timeSinceStartup<next||!EditorApplication.isPlaying)return;next=EditorApplication.timeSinceStartup+.06;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("stage="+stage+" state="+hands?.State+" walk="+walking);
            switch(stage)
            {
                case 0:
                    session=KZGameSession.EnsureExists();hands=KZHandInteraction.Current;player=Object.FindFirstObjectByType<KZFirstPersonPlayer>();
                    ticket=Object.FindObjectsByType<KZPickupItem>(FindObjectsSortMode.None).Single(x=>x.interaction.action==KZActionKind.Ticket);
                    puzzle=Object.FindFirstObjectByType<KZPhotoAlignmentPuzzle>();Close();stage++;break;
                case 1:
                    if(KZHud.IsModal)return;player.StartCoroutine(WalkRooms());stage++;break;
                case 2:
                    if(!walkFinished)return;Check(walkError==null,walkError??"both rooms walkable up to actual desk edges");
                    Vector3 target=ticket.GetComponent<Collider>().bounds.center,offset=new Vector3(0,.62f,-.55f);
                    player.TeleportView(target+offset,Quaternion.LookRotation(-offset));Physics.SyncTransforms();
                    Check(hands.Pickup(ticket),"ticket starts real reach animation");stage++;break;
                case 3:
                    if(hands.State==KZHandState.Lifting){started=Time.time;stage=31;}break;
                case 31:
                    if(Time.time-started<.15f)return;AssertTicketVisible("ticket-lifting",120);stage=4;break;
                case 4:
                    if(!hands.IsInspecting)return;AssertTicketVisible("ticket-front",400);
                    Check(!session.HasFlag(KZFlags.Ticket),"ticket story callback still waits for reading and stow");
                    typeof(KZHandInteraction).GetField("flip",Private).SetValue(hands,180f);started=Time.time;stage++;break;
                case 5:
                    if(Time.time-started<.6f)return;AssertTicketVisible("ticket-back",400);Close();stage++;break;
                case 6:
                    if(KZHud.IsModal||hands.State!=KZHandState.Idle||KZHandInteraction.InputBlockedThisFrame)return;
                    Check(session.HasFlag(KZFlags.Ticket)&&session.FindItem("evidence.ticket")!=null,"ticket collection and chapter progress preserved");
                    Check(hands.InspectSaved(session.FindItem("evidence.ticket")),"ticket reinspection from inventory starts");stage++;break;
                case 7:
                    if(!hands.IsInspecting)return;AssertTicketVisible("ticket-inventory",400);Close();stage++;break;
                case 8:
                    if(KZHud.IsModal||hands.State!=KZHandState.Idle||KZHandInteraction.InputBlockedThisFrame)return;
                    session.TryAddFlag(KZFlags.Photo);puzzle.ToggleAlignment();Check(puzzle.IsActive,"F mode opens without forcing a correct camera pose");
                    Pose(Vector3.zero,puzzle.referenceView.rotation*Quaternion.Euler(0,7,0));Check(!puzzle.Matches(out _),"seven-degree wrong aim rejected");
                    Pose(Vector3.right*1.2f,puzzle.referenceView.rotation);Check(!puzzle.Matches(out _),"one-metre wrong position rejected");
                    Pose(Vector3.up*.25f,puzzle.referenceView.rotation);Check(!puzzle.Matches(out _),"wrong camera height rejected");
                    Pose(Vector3.zero,puzzle.referenceView.rotation);Check(puzzle.Matches(out _),"authored pose aligns all three visible landmarks");
                    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="测试遮挡_自动移除";wall.transform.position=(puzzle.landmarks[0].position+puzzle.viewCamera.transform.position)*.5f;wall.transform.localScale=Vector3.one;
                    Physics.SyncTransforms();Check(!puzzle.Matches(out _),"intervening real collider prevents matching");Object.DestroyImmediate(wall);Physics.SyncTransforms();
                    Pose(Vector3.zero,puzzle.referenceView.rotation);started=Time.time;stage++;break;
                case 9:
                    if(Time.time-started<.45f)return;
                    Check(!session.HasFlag(KZFlags.PhotoAligned)&&puzzle.Progress<.7f,"one tap / half-second hold cannot solve photo");
                    Pose(Vector3.zero,puzzle.referenceView.rotation*Quaternion.Euler(0,6,0));stage++;break;
                case 10:
                    Check(puzzle.Progress==0,"deviating resets continuous alignment hold");
                    Pose(Vector3.zero,puzzle.referenceView.rotation);started=Time.time;stage++;break;
                case 11:
                    if(!session.HasFlag(KZFlags.PhotoAligned))return;
                    Check(Time.time-started>=1.45f,"success requires fresh uninterrupted 1.5-second precise hold");
                    Check(!puzzle.IsActive&&hands.State==KZHandState.Idle,"success releases hand reference and free exploration");
                    report.AppendLine("FEEDBACK_PLAYMODE_PASS");passed=true;Finish();break;
            }
        }
        catch(Exception e){report.AppendLine("FAIL stage="+stage+" "+e);passed=false;Finish();}
    }
    static void Finish()
    {
        if(hands!=null)hands.Abort();File.WriteAllText(KZInteractionFeedbackFix.LogPath+"/playtests.txt",report.ToString());
        SessionState.SetBool(Key+"Pass",passed);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
    }
}
#endif
