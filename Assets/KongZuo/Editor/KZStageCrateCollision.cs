using System;
using KongZuo;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class KZStageCrateCollision
{
    static string H(Transform t)=>t.parent?H(t.parent)+"/"+t.name:t.name;
    static string V(Vector3 v)=>$"{v.x:F4},{v.y:F4},{v.z:F4}";
    public static void Inspect()
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KongZuo/Resources/KZMainlineTheatre.prefab");
        var root=asset.transform.Find("Reality2004/KZ_StageCrates");
        Debug.Assert(root,"KZ_StageCrates missing");
        var sb=new StringBuilder();
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
        {
            var renderers=t.GetComponents<Renderer>().Where(r=>r.enabled).ToArray();
            var mesh=t.GetComponent<MeshFilter>()?.sharedMesh;
            var collider=t.GetComponents<Collider>();
            if(renderers.Length==0 && mesh==null && collider.Length==0)continue;
            var bounds=renderers.Length>0?renderers[0].bounds:new Bounds(t.position,Vector3.zero);
            foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
            sb.AppendLine($"{H(t)}|mesh={AssetDatabase.GetAssetPath(mesh)}|vertices={mesh?.vertexCount}|bounds={V(bounds.min)}..{V(bounds.max)}|collider={string.Join(",",collider.Select(c=>c.GetType().Name))}");
        }
        Directory.CreateDirectory("Logs");File.WriteAllText("Logs/StageCrateCollision-Before.txt",sb.ToString());
        Debug.Log("STAGE_CRATE_INSPECT_OK");
    }

    public static void ValidateRuntime()
    {
        var scene=SceneManager.GetSceneByPath(KZSceneNames.ChapterTwoPath);
        if(!scene.isLoaded)scene=EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath,OpenSceneMode.Single);
        var theatre=PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KongZuo/Resources/KZMainlineTheatre.prefab"),scene) as GameObject;
        Debug.Assert(theatre,"Could not instantiate the shared theatre");
        theatre.name="KZ_MainlineTheatre";
        var crates=theatre.transform.Find("Reality2004/KZ_StageCrates");
        Debug.Assert(crates&&crates.GetComponentsInChildren<Collider>(true).Length==4,"Stage crate colliders are missing");
        var apply=typeof(KZMainlineTheatre).GetMethod("UseChapterTwoLayout",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        apply.Invoke(null,new object[]{theatre});
        var all=crates.GetComponentsInChildren<Collider>(true);
        if(all.Any(c=>!c.enabled||c.isTrigger))throw new InvalidOperationException("Some stage crates are non-solid after Chapter 2 layout setup.");
        Debug.Log("STAGE_CRATE_COLLISION_VALIDATE_PASS count="+all.Length+" enabled solid BoxColliders remain active after Chapter 2 layout setup");
    }

}
