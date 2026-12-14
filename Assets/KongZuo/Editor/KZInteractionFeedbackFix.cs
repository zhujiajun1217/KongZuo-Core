#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class KZInteractionFeedbackFix
{
    public static string LogPath=>Path.GetFullPath("Logs/InteractionFeedback");
    public static readonly string[] Scenes={KZSceneNames.ProloguePath,KZSceneNames.ChapterOnePath,KZSceneNames.ChapterTwoPath};
    const string AssetsRoot="Assets/KongZuo/InteractionFeedback";
    [MenuItem("Tools/空座/调试/重试照片对位（保留其它进度）")]
    public static void RetryPhoto()
    {
        var p=Object.FindFirstObjectByType<KZPhotoAlignmentPuzzle>();
        if(!EditorApplication.isPlaying||p==null||KZStoryDirector.Current==null||KZStoryDirector.Current.isPrologue)
        {Debug.Log("请在第一章播放期间使用此项；不会清空存档或其它调查进度。");return;}
        if(KZHud.IsModal||KZInventoryUI.IsOpen||KZHandInteraction.BlocksWorld)
        {KZHud.ShowToast("先关闭阅读和背包，再重试照片对位。");return;}
        if(p.IsActive)p.ToggleAlignment();
        KZHandInteraction.Current?.EndPhotoReference();
        KZGameSession.EnsureExists().RemoveFlag(KZFlags.PhotoAligned);
        KZHud.ShowToast("仅重置照片对位结果，其它进度已保留。回到观众厅后方，按 F 开始对位。",7);
    }
    [MenuItem("Tools/空座/修复/前厅碰撞、票根手持与精准照片对位")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("请先停止播放。");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("请先保存当前场景，修复不会丢弃未保存编辑。");
        Directory.CreateDirectory(LogPath);
        if(!AssetDatabase.IsValidFolder(AssetsRoot))AssetDatabase.CreateFolder("Assets/KongZuo","InteractionFeedback");
        var report=new StringBuilder("Targeted feedback fixes; preserve source model GUIDs\n");
        var previous=EditorSceneManager.GetSceneManagerSetup();
        try
        {
            FixTicket(report);
            foreach(string path in Scenes)
            {
                var scene=EditorSceneManager.OpenScene(path);
                foreach(var collider in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                {
                    if(collider.sharedMesh==null||!Hierarchy(collider.transform).Contains("99_PhysicalColliders_Floor01"))continue;
                    RemoveOldDeskTops(collider,report);
                }
                foreach(string name in new[]{"办公室木桌（装饰）","前厅长桌（装饰）"})
                {
                    var table=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name==name);
                    var box=table.GetComponent<BoxCollider>();Bounds before=box.bounds;
                    FitBoxToMeshes(table,box);report.AppendLine(scene.name+" "+name+" old="+before+" fitted="+box.bounds);
                }
                var p=Object.FindFirstObjectByType<KZPhotoAlignmentPuzzle>();
                if(p!=null)
                {
                    p.maxViewDistance=.6f;p.maxViewportError=.012f;p.maxAngleDegrees=2;p.maxHeightDifference=.18f;p.requiredHoldSeconds=1.5f;
                    // The old low stair marker was hidden behind the seat backs.
                    // Bind the third marker to a visible real stair/rail vertex.
                    CalibrateStairLandmark(p,report);
                    EditorUtility.SetDirty(p);
                    Physics.SyncTransforms();
                    foreach(var landmark in p.landmarks)
                    {
                        Vector3 ray=landmark.position-p.referenceView.position;
                        foreach(var h in Physics.RaycastAll(p.referenceView.position,ray.normalized,ray.magnitude-.35f,p.occlusionMask,QueryTriggerInteraction.Ignore))
                            report.AppendLine("REFERENCE OCCLUSION "+landmark.name+" <- "+Hierarchy(h.collider.transform)+" at "+h.point+" remaining="+(ray.magnitude-h.distance));
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();report.AppendLine("APPLY_OK");
        }
        finally
        {
            File.WriteAllText(LogPath+"/fixes.txt",report.ToString());
            if(previous.Any(s=>!string.IsNullOrEmpty(s.path)))EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }
    public static void FitBoxToMeshes(Transform table,BoxCollider box)
    {
        bool first=true;Bounds b=default;
        foreach(var filter in table.GetComponentsInChildren<MeshFilter>(true))
        {
            var r=filter.GetComponent<Renderer>();if(r==null||!r.enabled||!r.gameObject.activeInHierarchy||filter.sharedMesh==null)continue;
            foreach(var v in filter.sharedMesh.vertices)
            {
                Vector3 point=table.InverseTransformPoint(filter.transform.TransformPoint(v));
                if(first){b=new Bounds(point,Vector3.zero);first=false;}else b.Encapsulate(point);
            }
        }
        if(first)throw new Exception("桌子缺少可见网格："+table.name);
        box.center=b.center;box.size=b.size;EditorUtility.SetDirty(box);
        PrefabUtility.RecordPrefabInstancePropertyModifications(box);
    }
    static void CalibrateStairLandmark(KZPhotoAlignmentPuzzle puzzle,StringBuilder report)
    {
        var marker=puzzle.landmarks[2];var anchor=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(t=>t.name=="H_StageStair_Right");
        Vector3 preferred=anchor.position+Vector3.up*1.9f;
        var candidates=new List<Vector3>();
        foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var r=f.GetComponent<Renderer>();if(r==null||!r.enabled||f.sharedMesh==null)continue;
            if(r.bounds.min.x>anchor.position.x+1||r.bounds.max.x<anchor.position.x-1||r.bounds.min.z>anchor.position.z+2||r.bounds.max.z<anchor.position.z-1)continue;
            foreach(var v in f.sharedMesh.vertices)
            {
                Vector3 pt=f.transform.TransformPoint(v);
                if(Mathf.Abs(pt.x-anchor.position.x)>.8f||Mathf.Abs(pt.z-anchor.position.z)>1.5f||pt.y<1.65f||pt.y>2.5f)continue;
                candidates.Add(pt);
            }
        }
        foreach(var pt in candidates.Distinct().OrderBy(pt=>(pt-preferred).sqrMagnitude))
        {
            Vector3 ray=pt-puzzle.referenceView.position;
            if(Physics.RaycastAll(puzzle.referenceView.position,ray.normalized,ray.magnitude-.35f,puzzle.occlusionMask,QueryTriggerInteraction.Ignore).Any(h=>h.collider.GetComponentInParent<KZFirstPersonPlayer>()==null))continue;
            report.AppendLine("Stair landmark old="+marker.position+" -> visible mesh vertex="+pt);
            marker.SetParent(anchor,true);marker.position=pt;EditorUtility.SetDirty(marker);return;
        }
        throw new Exception("新版楼梯未找到可见真实地标，不能绕过遮挡检查。");
    }
    static void RemoveOldDeskTops(MeshCollider collider,StringBuilder report)
    {
        var source=collider.sharedMesh;
        var oldParts=Components(source,collider.transform).Where(p=>
            (Vector3.Distance(p.bounds.center,new Vector3(7.5f,.75f,-15.95f))<.08f ||
             Vector3.Distance(p.bounds.center,new Vector3(-7.28f,.88f,-15.42f))<.08f) &&
            p.bounds.size.x>2 && p.bounds.size.x<3.2f && p.bounds.size.y<.35f && p.bounds.size.z<1.3f).ToArray();
        if(oldParts.Length==0){report.AppendLine(collider.gameObject.scene.name+" old desk collision already removed");return;}
        if(oldParts.Length!=2)throw new Exception("旧桌碰撞与审查不符，停止修改："+oldParts.Length);
        var removed=new HashSet<int>(oldParts.SelectMany(p=>p.triangles));
        var mesh=Object.Instantiate(source);mesh.name="前厅物理网格_仅去除两张已隐藏旧桌面";
        int triangle=0;
        for(int sub=0;sub<source.subMeshCount;sub++)
        {
            var old=source.GetTriangles(sub);var keep=new List<int>();
            for(int i=0;i<old.Length;i+=3,triangle++)if(!removed.Contains(triangle)){keep.Add(old[i]);keep.Add(old[i+1]);keep.Add(old[i+2]);}
            mesh.SetTriangles(keep,sub);
        }
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long id);
        string path=AssetsRoot+"/FrontRoomCollision_"+guid+"_"+id+".asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved==null){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}else {EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);}
        collider.sharedMesh=saved;PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        report.AppendLine(collider.gameObject.scene.name+" removed only "+removed.Count+" legacy tabletop triangles; walls/floor/stairs retained");
    }
    static void FixTicket(StringBuilder report)
    {
        var def=AssetDatabase.LoadAssetAtPath<KZItemDefinition>("Assets/KongZuo/GlobalInteraction/Items/Ticket.asset");
        string path=AssetDatabase.GetAssetPath(def.inspectionModel);var model=PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials=r.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    string materialPath=AssetsRoot+"/TicketInspection_"+i+".mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if(mat==null){mat=new Material(materials[i]);mat.name="残旧票根_手持双面";AssetDatabase.CreateAsset(mat,materialPath);}
                    mat.SetFloat("_Cull",0);mat.SetFloat("_Smoothness",.1f);EditorUtility.SetDirty(mat);materials[i]=mat;
                }
                r.sharedMaterials=materials;r.enabled=true;
            }
            PrefabUtility.SaveAsPrefabAsset(model,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(model);}
        // Source ticket lies on XZ with its front normal +Y. Negative X turns
        // that printed front towards the player (-Z), rather than away from them.
        def.inspectEuler=new Vector3(-78,0,0);def.longestSide=.24f;
        def.inspectPosition=new Vector3(-.14f,-.07f,.44f);
        EditorUtility.SetDirty(def);report.AppendLine("Ticket keeps original mesh/texture; printed face now points at player, dedicated two-sided inspection material");
    }
    public static void Audit()
    {
        Directory.CreateDirectory(LogPath);var log=new StringBuilder();
        foreach(string path in Scenes)
        {
            var scene=EditorSceneManager.OpenScene(path);log.AppendLine(path);
            foreach(var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if(!c.enabled||c.isTrigger||c.bounds.min.z> -13||c.bounds.max.z< -18)continue;
                log.AppendLine("COL "+Hierarchy(c.transform)+" "+c.GetType().Name+" "+c.bounds);
                if(c is MeshCollider mc&&mc.sharedMesh!=null)
                    foreach(var part in Components(mc.sharedMesh,mc.transform))
                        if(part.bounds.center.z< -13 && part.bounds.center.z> -18 && Mathf.Abs(part.bounds.center.x)>5 && part.bounds.max.y>.3f)
                            log.AppendLine("  PART "+part.bounds+" triangles="+part.triangles.Count);
            }
            foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if(r.enabled&&r.bounds.center.z< -14&&r.bounds.center.z> -18&&Mathf.Abs(r.bounds.center.x)>5)
                    log.AppendLine("VIS "+Hierarchy(r.transform)+" "+r.bounds);
            var p=Object.FindFirstObjectByType<KZPhotoAlignmentPuzzle>();
            if(p!=null){log.AppendLine("PHOTO camera="+p.viewCamera.transform.position+" ref="+p.referenceView.position+" rot="+p.referenceView.eulerAngles);foreach(var t in p.landmarks)log.AppendLine("LANDMARK "+t.name+" "+t.position);}
            Physics.SyncTransforms();
            foreach(float y in new[]{.1f,.4f,.8f,1.1f,1.6f})
            foreach(var h in Physics.RaycastAll(new Vector3(-7.33f,y,-14),Vector3.back,3))
            {
                log.AppendLine("FRONT RAY y="+y+" "+Hierarchy(h.collider.transform)+" hit="+h.point+" triangle="+h.triangleIndex);
                if(h.collider is MeshCollider mc&&h.triangleIndex>=0)
                {var ix=mc.sharedMesh.triangles;var vv=mc.sharedMesh.vertices;log.AppendLine("TRIANGLE "+string.Join(" | ",new[]{0,1,2}.Select(j=>mc.transform.TransformPoint(vv[ix[h.triangleIndex*3+j]]).ToString("F4"))));}
            }
        }
        var def=AssetDatabase.LoadAssetAtPath<KZItemDefinition>("Assets/KongZuo/GlobalInteraction/Items/Ticket.asset");
        log.AppendLine("TICKET definition "+def.inspectEuler+" model="+AssetDatabase.GetAssetPath(def.inspectionModel));
        foreach(var r in def.inspectionModel.GetComponentsInChildren<MeshRenderer>(true))
        {
            Mesh mesh=r.GetComponent<MeshFilter>().sharedMesh;Vector3 normal=Vector3.zero;
            var v=mesh.vertices;var tri=mesh.triangles;
            for(int i=0;i<tri.Length;i+=3)normal+=Vector3.Cross(v[tri[i+1]]-v[tri[i]],v[tri[i+2]]-v[tri[i]]);
            log.AppendLine("TICKET MESH bounds="+mesh.bounds+" orientation="+r.transform.localEulerAngles+" averageNormal="+normal.normalized+" mesh="+AssetDatabase.GetAssetPath(mesh));
            foreach(var m in r.sharedMaterials)log.AppendLine("TICKET MAT "+AssetDatabase.GetAssetPath(m)+" shader="+m.shader.name+" color="+m.color+" cull="+(m.HasProperty("_Cull")?m.GetFloat("_Cull"):-1));
        }
        File.WriteAllText(LogPath+"/audit.txt",log.ToString());Debug.Log("KZ_FEEDBACK_AUDIT_OK");
    }
    public sealed class Part { public Bounds bounds; public List<int> triangles=new List<int>(); }
    public static List<Part> Components(Mesh mesh,Transform space)
    {
        var v=mesh.vertices;var tri=mesh.triangles;int[] parent=new int[v.Length];
        int Root(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
        void Join(int a,int b){a=Root(a);b=Root(b);if(a!=b)parent[a]=b;}
        var unique=new Dictionary<Vector3Int,int>();
        for(int i=0;i<v.Length;i++)
        {parent[i]=i;var key=Vector3Int.RoundToInt(v[i]*10000);if(unique.TryGetValue(key,out int n))Join(i,n);else unique[key]=i;}
        for(int i=0;i<tri.Length;i+=3){Join(tri[i],tri[i+1]);Join(tri[i],tri[i+2]);}
        var parts=new Dictionary<int,Part>();
        for(int i=0;i<tri.Length;i+=3)
        {
            int key=Root(tri[i]);
            if(!parts.TryGetValue(key,out var part)){part=new Part{bounds=new Bounds(space.TransformPoint(v[tri[i]]),Vector3.zero)};parts[key]=part;}
            part.triangles.Add(i/3);for(int j=0;j<3;j++)part.bounds.Encapsulate(space.TransformPoint(v[tri[i+j]]));
        }
        return parts.Values.ToList();
    }
    public static string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;
}
#endif
