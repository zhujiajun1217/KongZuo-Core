#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class KZMakeupLayoutFix
{
    static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;
    static string V(Vector3 v) => $"{v.x:F3},{v.y:F3},{v.z:F3}";
    public static void Inspect()
    {
        Directory.CreateDirectory("Logs");
        var log = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/KongZuo/Scenes/03_Chapter02.unity", OpenSceneMode.Single);
        foreach(var root in scene.GetRootGameObjects())
        foreach(var e in root.GetComponentsInChildren<KZChapter02Evidence>(true))
            log.AppendLine("EVIDENCE|" + e.evidenceId + "|" + V(e.transform.position) + "|" + V(e.transform.eulerAngles) + "|" + V(e.transform.lossyScale) + "|" + PathOf(e.transform));
        foreach (var root in scene.GetRootGameObjects())
        foreach(var c in root.GetComponentsInChildren<Collider>(true))
        {
            if(!c.enabled || !c.gameObject.activeInHierarchy) continue;
            var bounds = c.bounds;
            if(bounds.max.x < -9.9f || bounds.min.x > -5 || bounds.max.z < 14 || bounds.min.z > 19.5f) continue;
            string mesh = c is MeshCollider mc ? AssetDatabase.GetAssetPath(mc.sharedMesh) : "";
            log.AppendLine("COLLIDER|" + c.GetType().Name + "|" + V(bounds.center) + "|" + V(bounds.size) + "|" + c.isTrigger + "|" + PathOf(c.transform) + "|" + mesh);
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KongZuo/Art/Art01/2004破旧/化妆间·待拆/后台化妆间·待拆.prefab");
        foreach(var r in prefab.GetComponentsInChildren<Renderer>(true))
            log.AppendLine("ROOM_RENDERER|" + V(r.bounds.center) + "|" + V(r.bounds.size) + "|" + PathOf(r.transform));
        foreach(var c in prefab.GetComponentsInChildren<Collider>(true))
            log.AppendLine("ROOM_COLLIDER|" + c.GetType().Name + "|" + c.enabled + "|" + PathOf(c.transform));
        File.WriteAllText("Logs/MakeupLayout-Before.txt", log.ToString());
        Debug.Log("MAKEUP_LAYOUT_INSPECT_OK");
    }

    const string ChapterPath = "Assets/KongZuo/Scenes/03_Chapter02.unity";
    const string TheatrePath = "Assets/KongZuo/Resources/KZMainlineTheatre.prefab";
    const string RoomPath = "Assets/KongZuo/Art/Art01/2004破旧/化妆间·待拆/后台化妆间·待拆.prefab";
    const string MeshFolder = "Assets/KongZuo/SceneCleanup/MakeupLayout";
    static readonly Bounds ClearRegion = new Bounds(new Vector3(-7.46f, 1.69f, 19.425f), new Vector3(4.48f, 3.12f, 8.05f));
    static StringBuilder changes;
    static void Need(bool ok, string why) { if(!ok) throw new InvalidOperationException(why); }

    public static void Apply()
    {
        changes = new StringBuilder();
        Directory.CreateDirectory(MeshFolder);
        var scene = EditorSceneManager.OpenScene(ChapterPath, OpenSceneMode.Single);
        // Preview objects are editor-owned and are never serialized or modified.
        var roots = scene.GetRootGameObjects().Where(g => (g.hideFlags & HideFlags.DontSaveInEditor) == 0).ToArray();
        foreach(var mc in roots.SelectMany(r => r.GetComponentsInChildren<MeshCollider>(true)))
            if(mc.sharedMesh && PathOf(mc.transform).Contains("99_PhysicalColliders_Floor01"))
                ClearLegacyCollision(mc);
        foreach(var t in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
            if(t.name == "MakeupRoom_Integrated") { t.gameObject.SetActive(false); Record(t.gameObject); }

        var director = roots.SelectMany(r => r.GetComponentsInChildren<KZChapter02Director>(true)).Single();
        KZChapter02Evidence E(string id) => director.evidence.Single(e => e.evidenceId == id);
        var room = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPath);
        Need(room, "New dressing room prefab missing");

        var lifePickup=E("life").GetComponent<KZPickupItem>();
        if(lifePickup.visualRoot && !lifePickup.visualRoot.IsChildOf(E("life").transform))
        {
            Need(lifePickup.definition && lifePickup.definition.inspectionModel, "Life evidence inspection model missing");
            var model=(GameObject)PrefabUtility.InstantiatePrefab(lifePickup.definition.inspectionModel,E("life").transform);
            model.name="ExternalModel";
            model.transform.localPosition=Vector3.zero;
            model.transform.localRotation=Quaternion.identity;
            foreach(var col in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(col);
            lifePickup.visualRoot=model.transform;
            Record(lifePickup);
        }
        PlacePaper(E("portrait"), room, "左墙·妆位01", -9.36f, 17.17f);
        PlacePaper(E("friend"), room, "左墙·妆位01", -9.36f, 17.71f);
        PlaceOnTable(E("life").transform, room, "左墙·妆位05", -9.35f, 21.69f, Quaternion.identity);
        PlaceOnTable(E("redThread").transform, room, "右墙·妆位02", -5.52f, 17.48f, Quaternion.identity);
        PlaceOnTable(E("program").transform, room, "右墙·妆位02", -5.52f, 17.86f, Quaternion.identity);

        var drawer = E("drawer").transform;
        drawer.SetPositionAndRotation(new Vector3(-5.835f, .794f, 17.166f), Quaternion.Euler(0,90,0));
        // The visible new drawer faces west; opening must follow the same axis.
        var settings = new SerializedObject(director);
        settings.FindProperty("drawerOpenOffset").vector3Value = Vector3.left * .20f;
        settings.FindProperty("latchOpenOffset").vector3Value = Vector3.forward * .045f;
        settings.ApplyModifiedPropertiesWithoutUndo();
        Record(drawer);
        PlaceOnTable(E("hint").transform, room, "右墙·妆位02", -5.50f, 17.18f, Quaternion.Euler(0,90,0));
        E("latch").transform.SetPositionAndRotation(new Vector3(-5.295f,1.40f,17.973f),Quaternion.Euler(0,90,0));
        E("cache").transform.SetPositionAndRotation(new Vector3(-5.295f,1.32f,17.866f),Quaternion.Euler(0,90,0));
        Record(E("latch").transform); Record(E("cache").transform);

        foreach(string id in new[] {"portrait","friend","life","redThread","program","drawer","hint","latch","cache"})
        {
            var item=E(id).GetComponent<KZInteractable>();
            item.blocksWalking=false;
            EditorUtility.SetDirty(item);Record(item);
            changes.AppendLine("PLACED " + id + " at " + V(E(id).transform.position));
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Need(EditorSceneManager.SaveScene(scene), "Could not save chapter");

        var theatre = PrefabUtility.LoadPrefabContents(TheatrePath);
        try
        {
            foreach(var mc in theatre.GetComponentsInChildren<MeshCollider>(true))
                if(mc.sharedMesh && PathOf(mc.transform).Contains("/Reality2004/") &&
                   PathOf(mc.transform).Contains("99_PhysicalColliders_Floor01"))
                    ClearLegacyCollision(mc);
            PrefabUtility.SaveAsPrefabAsset(theatre,TheatrePath);
        }
        finally { PrefabUtility.UnloadPrefabContents(theatre); }
        AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/MakeupLayout-Changes.txt",changes.ToString());
        Validate();
        Debug.Log("MAKEUP_LAYOUT_APPLY_PASS");
    }

    static void Record(UnityEngine.Object obj)
    {
        EditorUtility.SetDirty(obj);
        if(PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }

    static void PlacePaper(KZChapter02Evidence e, GameObject room, string group, float x, float z)
    {
        PlaceOnTable(e.transform,room,group,x,z,Quaternion.Euler(90,90,0));
    }

    static Bounds VisualBounds(Transform t)
    {
        var renderers=t.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
        Need(renderers.Length>0,"No visible model: "+t.name);
        Bounds ModelBounds(Renderer r)
        {
            if(!(r is LineRenderer line))return r.bounds;
            Need(line.positionCount>0,"Empty line model");
            Vector3 World(int i)=>line.useWorldSpace?line.GetPosition(i):line.transform.TransformPoint(line.GetPosition(i));
            var b=new Bounds(World(0),Vector3.zero);
            for(int i=1;i<line.positionCount;i++)b.Encapsulate(World(i));
            b.Expand(Mathf.Max(line.startWidth,line.endWidth));
            return b;
        }
        var bounds=ModelBounds(renderers[0]);
        foreach(var r in renderers.Skip(1))bounds.Encapsulate(ModelBounds(r));
        return bounds;
    }

    static float TableTop(GameObject room,string group,float x,float z)
    {
        var table=room.GetComponentsInChildren<MeshFilter>(true).Single(m =>
            m.name=="Table" && PathOf(m.transform).Contains("/"+group+"/"));
        var vertices=table.sharedMesh.vertices;var triangles=table.sharedMesh.triangles;
        float top=float.NegativeInfinity;
        for(int i=0;i<triangles.Length;i+=3)
        {
            Vector3 a=table.transform.TransformPoint(vertices[triangles[i]]);
            Vector3 b=table.transform.TransformPoint(vertices[triangles[i+1]]);
            Vector3 c=table.transform.TransformPoint(vertices[triangles[i+2]]);
            Vector3 n=Vector3.Cross(b-a,c-a);
            if(n.y<.000001f || n.normalized.y<.8f)continue;
            Vector2 ab=new Vector2(b.x-a.x,b.z-a.z),ac=new Vector2(c.x-a.x,c.z-a.z),ap=new Vector2(x-a.x,z-a.z);
            float det=ab.x*ac.y-ab.y*ac.x;
            if(Mathf.Abs(det)<.000001f)continue;
            float u=(ap.x*ac.y-ap.y*ac.x)/det,v=(ab.x*ap.y-ab.y*ap.x)/det;
            if(u<-.001f||v<-.001f||u+v>1.001f)continue;
            float y=a.y+u*(b.y-a.y)+v*(c.y-a.y);
            if(y>.65f && y<1.05f)top=Mathf.Max(top,y);
        }
        Need(!float.IsNegativeInfinity(top),"No tabletop at "+x+","+z+" in "+group);
        return top;
    }

    static void PlaceOnTable(Transform t,GameObject room,string group,float x,float z,Quaternion rotation)
    {
        t.SetPositionAndRotation(new Vector3(x,1,z),rotation);
        var bounds=VisualBounds(t);float top=TableTop(room,group,x,z);
        t.position+=new Vector3(x-bounds.center.x,top+.004f-bounds.min.y,z-bounds.center.z);
        Record(t);
        changes.AppendLine("TABLE_SUPPORT "+t.name+" top="+top+" visualMin="+VisualBounds(t).min.y);
    }

    static System.Collections.Generic.List<Vector3> Clip(System.Collections.Generic.List<Vector3> polygon,Plane plane,bool inside)
    {
        var output=new System.Collections.Generic.List<Vector3>();
        if(polygon.Count==0)return output;
        Vector3 a=polygon[polygon.Count-1];float da=plane.GetDistanceToPoint(a);
        foreach(var b in polygon)
        {
            float db=plane.GetDistanceToPoint(b);bool ina=inside?da>=0:da<=0,inb=inside?db>=0:db<=0;
            if(ina!=inb)output.Add(Vector3.LerpUnclamped(a,b,da/(da-db)));
            if(inb)output.Add(b);
            a=b;da=db;
        }
        return output;
    }

    static void ClearLegacyCollision(MeshCollider collider)
    {
        var source=collider.sharedMesh;
        if(AssetDatabase.GetAssetPath(source).StartsWith(MeshFolder+"/"))return;
        var min=ClearRegion.min;var max=ClearRegion.max;
        var planes=new[] {new Plane(Vector3.right,-min.x),new Plane(Vector3.left,max.x),
            new Plane(Vector3.up,-min.y),new Plane(Vector3.down,max.y),
            new Plane(Vector3.forward,-min.z),new Plane(Vector3.back,max.z)};
        var vertices=source.vertices;var indices=source.triangles;
        var outputVertices=new System.Collections.Generic.List<Vector3>();
        var outputIndices=new System.Collections.Generic.List<int>();
        int affected=0;
        void Emit(System.Collections.Generic.List<Vector3> poly)
        {
            for(int k=1;k+1<poly.Count;k++)
            {
                if(Vector3.Cross(poly[k]-poly[0],poly[k+1]-poly[0]).sqrMagnitude<1e-12f)continue;
                outputIndices.Add(outputVertices.Count);outputVertices.Add(collider.transform.InverseTransformPoint(poly[0]));
                outputIndices.Add(outputVertices.Count);outputVertices.Add(collider.transform.InverseTransformPoint(poly[k]));
                outputIndices.Add(outputVertices.Count);outputVertices.Add(collider.transform.InverseTransformPoint(poly[k+1]));
            }
        }
        for(int i=0;i<indices.Length;i+=3)
        {
            var poly=new System.Collections.Generic.List<Vector3> {collider.transform.TransformPoint(vertices[indices[i]]),
                collider.transform.TransformPoint(vertices[indices[i+1]]),collider.transform.TransformPoint(vertices[indices[i+2]])};
            var bounds=new Bounds(poly[0],Vector3.zero);bounds.Encapsulate(poly[1]);bounds.Encapsulate(poly[2]);
            if(!bounds.Intersects(ClearRegion)){Emit(poly);continue;}
            var inside=poly;
            foreach(var plane in planes)
            {
                Emit(Clip(inside,plane,false));
                inside=Clip(inside,plane,true);
                if(inside.Count==0)break;
            }
            if(inside.Count>=3)affected++;
        }
        Need(affected>0,"No legacy collision faces found in makeup room");
        var mesh=new Mesh {name=source.name+"_MakeupInteriorCleared",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(outputVertices);mesh.SetTriangles(outputIndices,0);mesh.RecalculateBounds();
        string id=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
        string path=MeshFolder+"/Clear_"+id+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}
        else AssetDatabase.CreateAsset(mesh,path);
        collider.sharedMesh=mesh;Record(collider);
        changes.AppendLine("COLLISION_CLEARED "+PathOf(collider.transform)+" source="+AssetDatabase.GetAssetPath(source)+" faces="+affected);
    }

    public static void Validate()
    {
        var scene=EditorSceneManager.OpenScene(ChapterPath,OpenSceneMode.Single);
        var roots=scene.GetRootGameObjects().Where(g=>(g.hideFlags & HideFlags.DontSaveInEditor)==0).ToArray();
        var director=roots.SelectMany(r=>r.GetComponentsInChildren<KZChapter02Director>(true)).Single();
        var room=AssetDatabase.LoadAssetAtPath<GameObject>(RoomPath);
        foreach(var pair in new[] {("portrait","左墙·妆位01"),("friend","左墙·妆位01"),("life","左墙·妆位05"),
            ("redThread","右墙·妆位02"),("program","右墙·妆位02"),("hint","右墙·妆位02")})
        {
            var e=director.evidence.Single(v=>v.evidenceId==pair.Item1);
            var bounds=VisualBounds(e.transform);float top=TableTop(room,pair.Item2,bounds.center.x,bounds.center.z);
            Need(Mathf.Abs(bounds.min.y-top-.004f)<.003f,"Floating or embedded evidence: "+pair.Item1);
            Need(!e.GetComponent<KZInteractable>().blocksWalking,"Evidence still blocks walking: "+pair.Item1);
        }
        Need(director.drawer.position.x< -5.8f,"Drawer not on vanity face");
        Need(Vector3.Dot(director.drawerOpenOffset,Vector3.left)>.19f,"Wrong drawer opening axis");
        foreach(var c in roots.SelectMany(r=>r.GetComponentsInChildren<MeshCollider>(true)))
            if(c.sharedMesh && PathOf(c.transform).Contains("99_PhysicalColliders_Floor01"))
                Need(AssetDatabase.GetAssetPath(c.sharedMesh).StartsWith(MeshFolder+"/"),"Old collision mesh still referenced");
        Debug.Log("MAKEUP_LAYOUT_VALIDATE_PASS: six evidence models supported by actual tabletops, controls on new mirror/drawer, legacy room collision removed.");
    }


    public static void CheckPhysics()
    {
        Validate();
        var scene=SceneManager.GetActiveScene();
        var log=new StringBuilder();
        var roots=scene.GetRootGameObjects();
        var director=roots.SelectMany(r=>r.GetComponentsInChildren<KZChapter02Director>(true)).Single();
        var shared=roots.Single(r=>r.name=="KZ_MainlineTheatre (Editor Preview)");
        var room=shared.transform.Find("Reality2004/后台化妆间·待拆");
        Need(room,"Shared room missing");
        foreach(var c in shared.GetComponentsInChildren<Collider>(true))
            if(!c.transform.IsChildOf(room))c.enabled=false;
        foreach(var e in director.evidence)
            if(new[]{"portrait","friend","life","redThread","program","hint","drawer","latch","cache"}.Contains(e.evidenceId))
                e.gameObject.SetActive(true);
        Physics.SyncTransforms();
        float radius=.23f;
        foreach(var x in new[]{-8.3f,-7.75f,-7.25f})
        for(float z=16.45f;z<=22.6f;z+=.25f)
        {
            var feet=new Vector3(x,.09f,z);
            var hits=Physics.OverlapCapsule(feet+Vector3.up*.32f,feet+Vector3.up*1.48f,radius,~0,QueryTriggerInteraction.Ignore)
                .Where(c=>c.GetComponentInParent<KZFirstPersonPlayer>()==null &&
                    c.GetComponentInParent<KZInteractable>()==null).ToArray();
            Need(hits.Length==0,"Aisle still blocked at "+V(feet)+": "+string.Join(",",hits.Select(c=>PathOf(c.transform))));
        }
        log.AppendLine("PASS 75 standing capsule samples across room aisles");
        // Use actual first-hit rays from normal standing eye height.
        foreach(var data in new[] {("portrait",new Vector3(-8.70f,1.65f,17.17f)),("friend",new Vector3(-8.70f,1.65f,17.71f)),
            ("life",new Vector3(-8.65f,1.65f,21.69f)),("redThread",new Vector3(-6.27f,1.65f,17.48f)),
            ("program",new Vector3(-6.27f,1.65f,17.86f)),("hint",new Vector3(-6.27f,1.65f,17.18f)),
            ("drawer",new Vector3(-6.5f,1.65f,17.166f)),("latch",new Vector3(-6.25f,1.65f,17.973f)),
            ("cache",new Vector3(-6.25f,1.65f,17.866f))})
        {
            var e=director.evidence.Single(v=>v.evidenceId==data.Item1);
            var col=e.GetComponent<KZInteractable>().interactionCollider ?? e.GetComponent<Collider>();
            Need(col,"Missing evidence collider: "+data.Item1);
            var target=col.bounds.center;
            Need(Physics.Raycast(data.Item2,target-data.Item2,out var hit,2f,~0,QueryTriggerInteraction.Ignore),
                "No eye ray hit: "+data.Item1);
            Need(hit.collider.GetComponentInParent<KZChapter02Evidence>()==e,
                "Evidence obstructed: "+data.Item1+" by "+PathOf(hit.collider.transform));
            var pickup=e.GetComponent<KZPickupItem>();
            if(pickup)Need(Vector3.Distance(data.Item2,col.ClosestPoint(data.Item2))<=pickup.EffectiveReach+.01f,
                "Evidence beyond pickup reach: "+data.Item1);
            log.AppendLine("PASS standing first-hit ray "+data.Item1);
        }
        // New walls/table colliders must remain active when chapter two swaps the legacy layout.
        var use=typeof(KZMainlineTheatre).GetMethod("UseChapterTwoLayout",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        use.Invoke(null,new object[]{shared});
        Need(room.GetComponentsInChildren<Collider>(true).Where(c=>c.gameObject.activeInHierarchy).All(c=>c.enabled),
            "Chapter two disabled new room collision");
        typeof(KZMainlineTheatre).GetMethod("RestoreSharedLayout",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,null);
        log.AppendLine("PASS new room collision survives chapter layout swap");
        File.WriteAllText("Logs/MakeupLayout-Physics.txt",log.ToString());
        Debug.Log("MAKEUP_LAYOUT_PHYSICS_PASS");
    }


    public static void RenderPreview()
    {
        CheckPhysics();
        var camera=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)
            .First(c=>c.gameObject.scene==SceneManager.GetActiveScene());
        camera.transform.SetPositionAndRotation(new Vector3(-7.5f,1.62f,16.15f),
            Quaternion.LookRotation(new Vector3(0,-.10f,1)));
        camera.fieldOfView=82;camera.nearClipPlane=.03f;camera.farClipPlane=65;
        camera.allowHDR=false;
        var rt=RenderTexture.GetTemporary(1440,900,24);
        var old=RenderTexture.active;
        try
        {
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,
                new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
            RenderTexture.active=rt;
            var image=new Texture2D(1440,900,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();
            File.WriteAllBytes("Logs/MakeupLayout-After.png",image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
        }
        finally {RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}
        Debug.Log("MAKEUP_LAYOUT_RENDER_PASS");
    }

}
#endif
