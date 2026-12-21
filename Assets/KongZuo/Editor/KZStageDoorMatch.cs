#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using KongZuo;
public static class KZStageDoorMatch
{
    static string H(Transform t)=>t.parent?H(t.parent)+"/"+t.name:t.name;
    static string V(Vector3 v)=>$"{v.x:F3},{v.y:F3},{v.z:F3}";
    public static void Inspect()
    {
        var scene=EditorSceneManager.OpenScene("Assets/KongZuo/Scenes/03_Chapter02.unity",OpenSceneMode.Single);
        var log=new StringBuilder();
        foreach(var root in scene.GetRootGameObjects())
        {
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var b=r.bounds;
                if(Mathf.Abs(b.center.x)<7.5f||Mathf.Abs(b.center.x)>10.2f||b.center.z<9||b.center.z>14.5f||b.center.y>4.5f)continue;
                var f=r.GetComponent<MeshFilter>();
                log.AppendLine("RENDER|"+r.enabled+"|"+r.gameObject.activeInHierarchy+"|"+V(b.center)+"|"+V(b.size)+"|"+H(r.transform)+"|"+(f?AssetDatabase.GetAssetPath(f.sharedMesh):"")+"|"+string.Join(",",r.sharedMaterials.Select(m=>m?AssetDatabase.GetAssetPath(m):"NULL")));
            }
            foreach(var c in root.GetComponentsInChildren<Collider>(true))
            {
                var b=c.bounds;
                if(Mathf.Abs(b.center.x)<7.5f||Mathf.Abs(b.center.x)>10.2f||b.center.z<9||b.center.z>14.5f||b.center.y>4.5f)continue;
                log.AppendLine("COL|"+c.enabled+"|"+V(b.center)+"|"+V(b.size)+"|"+H(c.transform));
            }
        }
        File.WriteAllText("Logs/StageDoor-Before.txt",log.ToString());
        Debug.Log("STAGE_DOOR_INSPECT_PASS");
    }

    const string VisualName="模型_与左侧同款工作门";
    static readonly string[] ScenePaths={"Assets/KongZuo/Scenes/01_Prologue.unity","Assets/KongZuo/Scenes/02_Chapter01.unity","Assets/KongZuo/Scenes/03_Chapter02.unity","Assets/KongZuo/Scenes/2004破旧.unity"};
    static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static Transform[] SceneTransforms(Scene scene)=>scene.GetRootGameObjects()
        .Where(r=>(r.hideFlags&HideFlags.DontSaveInEditor)==0)
        .SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
    static Bounds BoundsOf(Transform root)
    {
        bool first=true;Bounds bounds=default;
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer=f.GetComponent<Renderer>();if(!renderer||!renderer.enabled||!f.sharedMesh)continue;
            var vertices=f.sharedMesh.vertices;
            foreach(int id in f.sharedMesh.triangles)
            {
                var v=f.transform.TransformPoint(vertices[id]);
                if(first){bounds=new Bounds(v,Vector3.zero);first=false;}else bounds.Encapsulate(v);
            }
        }
        Need(!first,"No visible door model: "+root.name);
        return bounds;
    }
    static Transform LeftVisual(Transform[] transforms)=>transforms.Single(t=>t.name=="模型_现有木门板_绑定门体"&&t.position.x<0);
    public static void Apply()
    {
        string backup="Backup/StageDoorMatch-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var report=new StringBuilder();int changed=0;
        foreach(string path in ScenePaths)
        {
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
            var transforms=SceneTransforms(scene);
            var matches=transforms.Where(t=>t.name=="右侧台检修门_关闭").ToArray();
            if(matches.Length==0){report.AppendLine("UNCHANGED no target in "+path);continue;}
            Need(matches.Length==1,"Ambiguous right-side door: "+path);
            var right=matches[0];var source=LeftVisual(transforms);
            Need(source.GetComponentsInChildren<MonoBehaviour>(true).Length==0,"Source visual owns unexpected gameplay scripts");
            Need(source.GetComponentsInChildren<Collider>(true).Length==0,"Source visual owns unexpected collision");
            string dest=Path.Combine(backup,path);Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(path,dest);
            var oldPosition=right.position;var oldRotation=right.rotation;var oldScale=right.localScale;
            string components=string.Join(",",right.GetComponents<Component>().Select(c=>c.GetType().FullName));
            var collision=right.GetComponent<BoxCollider>();Need(collision,"Right door collision missing");
            var size=collision.size;var center=collision.center;bool enabled=collision.enabled;
            var existing=right.Find(VisualName);if(existing)UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var own=right.GetComponent<Renderer>();Need(own,"Right prototype renderer missing");own.enabled=false;
            Bounds leftBounds=BoundsOf(source);
            var model=UnityEngine.Object.Instantiate(source.gameObject);
            model.name=VisualName;
            model.transform.SetPositionAndRotation(source.position,source.rotation);
            model.transform.localScale=source.lossyScale;
            Bounds copyBounds=BoundsOf(model.transform);
            Vector3 targetCenter=new Vector3(-leftBounds.center.x,leftBounds.center.y,leftBounds.center.z);
            model.transform.position+=targetCenter-copyBounds.center;
            model.transform.SetParent(right,true);
            Need(right.position==oldPosition&&right.rotation==oldRotation&&right.localScale==oldScale,"Door transform changed");
            Need(collision.size==size&&collision.center==center&&collision.enabled==enabled,"Collision configuration changed");
            Need(components==string.Join(",",right.GetComponents<Component>().Select(c=>c.GetType().FullName)),"Gameplay components changed");
            var rightBounds=BoundsOf(model.transform);
            Need(Vector3.Distance(leftBounds.size,rightBounds.size)<.001f,"Door dimensions differ");
            Need(Vector3.Distance(targetCenter,rightBounds.center)<.001f,"Door not centered on right portal");
            EditorUtility.SetDirty(right.gameObject);EditorUtility.SetDirty(own);
            if(PrefabUtility.IsPartOfPrefabInstance(own))PrefabUtility.RecordPrefabInstancePropertyModifications(own);
            EditorSceneManager.MarkSceneDirty(scene);Need(EditorSceneManager.SaveScene(scene),"Could not save "+path);
            report.AppendLine("MATCHED "+path+" | parts="+source.GetComponentsInChildren<MeshFilter>(true).Length+
                " | size="+V(rightBounds.size)+" | center="+V(rightBounds.center)+" | original collision and gameplay retained");
            changed++;
        }
        Need(changed>0,"No right stage door was found");
        Directory.CreateDirectory(backup);File.WriteAllText(Path.Combine(backup,"changes.txt"),report.ToString());
        File.WriteAllText("Logs/StageDoor-Changes.txt",report.ToString());AssetDatabase.SaveAssets();
        Validate();Debug.Log("STAGE_DOOR_APPLY_PASS scenes="+changed+" backup="+backup);
    }
    public static void Validate()
    {
        int total=0;
        foreach(string path in ScenePaths)
        {
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);var transforms=SceneTransforms(scene);
            var right=transforms.SingleOrDefault(t=>t.name=="右侧台检修门_关闭");if(!right)continue;
            var source=LeftVisual(transforms);var model=right.Find(VisualName);Need(model,"Matched door model not saved: "+path);
            Need(!right.GetComponent<Renderer>().enabled,"Prototype box still visible: "+path);
            var left=source.GetComponentsInChildren<MeshFilter>(true);var target=model.GetComponentsInChildren<MeshFilter>(true);
            Need(left.Length==target.Length&&left.Length>0,"Door mesh part count differs");
            for(int i=0;i<left.Length;i++)
            {
                Need(left[i].sharedMesh==target[i].sharedMesh,"Door mesh differs");
                Need(left[i].GetComponent<Renderer>().sharedMaterials.SequenceEqual(target[i].GetComponent<Renderer>().sharedMaterials),"Door material differs");
            }
            Need(Vector3.Distance(BoundsOf(source).size,BoundsOf(model).size)<.001f,"Door dimensions differ after reload");
            Need(right.GetComponent<BoxCollider>().enabled,"Door is no longer closed");
            Need(model.GetComponentsInChildren<MonoBehaviour>(true).Length==0&&model.GetComponentsInChildren<Collider>(true).Length==0,"Visual added gameplay components");
            Debug.Log("STAGE_DOOR_SCENE_PASS "+scene.name);total++;
        }
        Need(total>0,"No edited doors validated");Debug.Log("STAGE_DOOR_VALIDATE_PASS scenes="+total);
    }
    public static void RenderPreview()
    {
        Validate();
        var scene=EditorSceneManager.OpenScene("Assets/KongZuo/Scenes/03_Chapter02.unity",OpenSceneMode.Single);
        var transforms=SceneTransforms(scene);var left=LeftVisual(transforms);var right=transforms.Single(t=>t.name=="右侧台检修门_关闭").Find(VisualName);
        var view=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c=>c.gameObject.scene==scene);
        view.fieldOfView=60;view.nearClipPlane=.03f;view.farClipPlane=75;view.allowHDR=false;
        var fill=new GameObject("StageDoor preview light").AddComponent<Light>();fill.type=LightType.Point;fill.range=9;fill.intensity=2.2f;
        foreach(var pair in new[]{(left,"Left"),(right,"Right")})
        {
            Bounds b=BoundsOf(pair.Item1);Vector3 eye=b.center+new Vector3(0,.10f,-3.0f);
            view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(b.center-eye));fill.transform.position=eye+new Vector3(-.4f,.4f,.3f);
            var rt=RenderTexture.GetTemporary(900,1000,24);var old=RenderTexture.active;
            try
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(view,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
                RenderTexture.active=rt;var image=new Texture2D(900,1000,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,900,1000),0,0);image.Apply();File.WriteAllBytes("Logs/StageDoor-"+pair.Item2+".png",image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
        }
        UnityEngine.Object.DestroyImmediate(fill.gameObject);Debug.Log("STAGE_DOOR_RENDER_PASS");
    }

}
#endif