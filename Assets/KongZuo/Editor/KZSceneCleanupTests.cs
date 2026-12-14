#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class KZSceneCleanupTests
{
    static StringBuilder report;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);report.AppendLine("PASS "+message);}
    public static void RunThenPlay()
    {
        report=new StringBuilder("Screenshot object cleanup scene verification\n");
        try
        {
            foreach(string path in KZInteractionFeedbackFix.Scenes)
            {
                var scene=EditorSceneManager.OpenScene(path);Physics.SyncTransforms();
                var all=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None);
                Check(!all.Any(t=>t.name=="30_Furniture_WestCabinet"&&t.gameObject.activeInHierarchy),scene.name+" no visible unused front cabinet");
                Check(!all.Any(t=>t.name=="BackstageDoorTrim"&&t.gameObject.activeInHierarchy),scene.name+" no freestanding old gate frame");
                var gate=Object.FindObjectsByType<KZInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(i=>i.action==KZActionKind.BackstageDoor||i.GetComponent<KZChapter02Evidence>()?.evidenceId=="gate");
                Check(Mathf.Abs(gate.transform.position.z-11.02f)<.03f&&gate.transform.position.x< -8,scene.name+" gate aligned with actual stair portal");
                Check(!gate.GetComponent<Renderer>().enabled&&gate.transform.Find("模型_现有木门板_绑定门体")!=null,scene.name+" gate uses existing timber-door model, no visible generic slab");
                var b=KZSceneObjectCleanup.GeometryBounds(gate.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray());
                Check(Vector3.Distance(gate.GetComponent<Collider>().bounds.center,b.center)<.02f&&Vector3.Distance(gate.GetComponent<Collider>().bounds.size,b.size)<.04f,scene.name+" gate collision and visible door move together");
                var shell=Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Single(c=>KZInteractionFeedbackFix.Hierarchy(c.transform).Contains("99_PhysicalColliders_Floor01"));
                var parts=KZInteractionFeedbackFix.Components(shell.sharedMesh,shell.transform);
                foreach(var p in new[]{new Vector3(-2.9f,.46f,12.61f),new Vector3(-4.6f,.46f,12.61f),new Vector3(3.6f,.46f,12.79f),new Vector3(9.24f,1.07f,-13.25f)})
                    Check(!parts.Any(t=>Vector3.Distance(t.bounds.center,p)<.09f),scene.name+" legacy blocking box removed "+p);
                if(scene.name==KZSceneNames.ChapterTwo)
                {
                    var d=Object.FindFirstObjectByType<KZChapter02Director>();
                    foreach(var e in d.evidence)
                    {
                        Check(e.director==d&&e.GetComponent<Collider>()!=null, "preserved serialized story evidence "+e.evidenceId);
                        if(e.evidenceId!="drawer"&&e.evidenceId!="latch"&&e.evidenceId!="cache")Check(e.GetComponent<Renderer>()==null||!e.GetComponent<Renderer>().enabled,"no generic evidence block "+e.evidenceId);
                    }
                    var sign=Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Single(f=>f.sharedMesh!=null&&AssetDatabase.GetAssetPath(f.sharedMesh).Contains("05_Backstage__SIGN_EAST"));
                    Check(Mathf.Sign(d.eastLock.transform.position.x)==Mathf.Sign(sign.GetComponent<Renderer>().bounds.center.x),"ending bound to actual East work-door sign, not stale positive-X anchor");
                    Check(!all.Any(t=>t.name=="交互碰撞箱_东门工作路线说明"&&t.gameObject.activeInHierarchy),"floating route block retired without altering ending gates");
                    foreach(string name in new[]{"许承山工作服_演出道具暂代","旧铁锁戏箱_临时外观"})Check(!all.Any(t=>t.name==name),"reused actual scene model instead of "+name);
                }
            }
            File.WriteAllText(KZSceneObjectCleanup.Logs+"/scene-tests.txt",report.ToString());KZChapter02Tests.CommandLine();
        }
        catch(Exception e){report.AppendLine("FAIL "+e);File.WriteAllText(KZSceneObjectCleanup.Logs+"/scene-tests.txt",report.ToString());throw;}
    }
}
#endif
