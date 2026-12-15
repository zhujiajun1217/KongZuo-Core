#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class KZSceneCleanupCapture
{
    const string Key="KZ.Cleanup.Capture",Save="KongZuo.P0.Progress.v1";
    static int stage;static double next;
    static KZChapter02Director d;
    static KZFirstPersonPlayer player;
    static Camera camera;
    static bool walkDone,walkPass;
    static KZFeedbackCollisionProbe probe;
    static KZSceneCleanupCapture(){EditorApplication.playModeStateChanged+=Changed;}
    public static void Run()
    {
        SessionState.SetString(Key+"Save",PlayerPrefs.GetString(Save,""));SessionState.SetBool(Key+"Had",PlayerPrefs.HasKey(Save));SessionState.SetBool(Key,true);
        KZChapter02Debug.SetStandaloneProgress();
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){stage=0;next=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            if(SessionState.GetBool(Key+"Had",false))PlayerPrefs.SetString(Save,SessionState.GetString(Key+"Save",""));else PlayerPrefs.DeleteKey(Save);
            PlayerPrefs.Save();SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(SessionState.GetBool(Key+"Pass",false)?0:1);
        }
    }
    static void Capture(string name,Vector3 eye,Vector3 target)
    {
        player.TeleportView(eye,Quaternion.LookRotation(target-eye));Physics.SyncTransforms();
        var rt=RenderTexture.GetTemporary(1280,720,24);var previous=RenderTexture.active;float aspect=camera.aspect;
        try
        {
            camera.aspect=1280f/720;UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(KZSceneObjectCleanup.Logs+"/"+name+".png",image.EncodeToPNG());Object.Destroy(image);
        }
        finally{camera.aspect=aspect;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
    }
    static IEnumerator Walk()
    {
        walkDone=false;walkPass=true;player.enabled=false;var cc=player.GetComponent<CharacterController>();
        var session=KZGameSession.EnsureExists();session.TryAddFlag(KZChapter02Flags.Open);d.gatePivot.localRotation=Quaternion.Euler(0,-100,0);
        foreach(var lane in new[]{12.3f,12.7f,13.1f})
        {
            player.Teleport(new Vector3(-7,.08f,lane),Quaternion.identity);
            Vector3 target=new Vector3(7,0,lane);
            for(int step=0;Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up).magnitude>.12f;step++)
            {
                var direction=Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up).normalized;
                cc.Move(direction*.05f+Vector3.down*.04f);Physics.SyncTransforms();
                if(step>600){walkPass=false;File.AppendAllText(KZSceneObjectCleanup.Logs+"/corridor-walk.txt","FAIL lane="+lane+" stuck="+player.transform.position+"\n");break;}
            }
            if(walkPass)File.AppendAllText(KZSceneObjectCleanup.Logs+"/corridor-walk.txt","PASS actual CharacterController traversed whole corridor lane="+lane+"\n");
        }
        player.enabled=true;walkDone=true;yield break;
    }
    static void Tick()
    {
        if(EditorApplication.timeSinceStartup<next||!EditorApplication.isPlaying)return;next=EditorApplication.timeSinceStartup+.1;
        try
        {
            switch(stage)
            {
                case 0:
                    d=KZChapter02Director.Current;player=d.player;camera=player.GetComponentInChildren<Camera>();
                    var hud=Object.FindFirstObjectByType<KZHud>();if(KZHud.HasReadingPage)typeof(KZHud).GetMethod("ClosePage",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(hud,null);
                    File.WriteAllText(KZSceneObjectCleanup.Logs+"/corridor-walk.txt","");stage++;next+=.5;break;
                case 1:
                    var remnants=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.bounds.center.x>8.5f&&r.bounds.center.z> -13.6f&&r.bounds.center.z< -12&&r.bounds.center.y<2.5f);
                    File.WriteAllText(KZSceneObjectCleanup.Logs+"/cabinet-remnants.txt",string.Join("\n",remnants.Select(r=>KZInteractionFeedbackFix.Hierarchy(r.transform)+" "+r.bounds+" mesh="+(r.GetComponent<MeshFilter>()==null?"none":AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh)))));
                    Capture("01-cabinet-removed",new Vector3(8,1.62f,-15),new Vector3(9.3f,1,-12.9f));
                    Capture("02-gate-at-stairs",new Vector3(-8.7f,2.5f,9.6f),new Vector3(-8.7f,1.9f,11));
                    Capture("03-makeup-bound",new Vector3(-7.5f,1.62f,15.7f),new Vector3(-7.3f,1.2f,17.3f));
                    Capture("04-real-east-latch",new Vector3(-8.6f,1.65f,13.8f),d.eastLock.transform.position);
                    Capture("05-clear-corridor",new Vector3(5.7f,1.62f,12.5f),new Vector3(-5.7f,1.62f,12.5f));
                    player.StartCoroutine(Walk());stage++;break;
                case 2:
                    if(!walkDone)return;SessionState.SetBool(Key+"Pass",walkPass);EditorApplication.isPlaying=false;break;
            }
        }
        catch(Exception e){File.AppendAllText(KZSceneObjectCleanup.Logs+"/corridor-walk.txt","FAIL "+e);SessionState.SetBool(Key+"Pass",false);EditorApplication.isPlaying=false;}
    }
}
#endif
