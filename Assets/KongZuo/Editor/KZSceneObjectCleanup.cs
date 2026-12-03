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
using Object=UnityEngine.Object;

public static class KZSceneObjectCleanup
{
    public const string Folder="Assets/KongZuo/SceneCleanup";
    public static string Logs=>Path.GetFullPath("Logs/SceneCleanup");
    static StringBuilder report;
    static Transform content;
    static Transform[] All=>Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    static Transform Find(string name)=>All.FirstOrDefault(t=>t.name==name);
    public static void RemoveRemnantsThenCapture()
    {
        report=new StringBuilder();
        foreach(string path in KZInteractionFeedbackFix.Scenes)
        {
            var scene=EditorSceneManager.OpenScene(path);
            foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(f.sharedMesh!=null&&AssetDatabase.GetAssetPath(f.sharedMesh).Contains("02_FrontRooms__CLOTH_BLUE"))
                    RemoveTriangles(f,new Bounds(new Vector3(9.23f,1.62f,-13.6f),new Vector3(.8f,.38f,.12f)),"已移除旧柜的蓝色书脊");
            foreach(var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(renderer.transform.IsChildOf(Find("已移除_旧资料柜_无剧情用途")))renderer.enabled=false;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();File.WriteAllText(Logs+"/last-remnants.txt",report.ToString());KZSceneCleanupCapture.Run();
    }
    public static void ProbeCabinetRemnants()
    {
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);var camera=Object.FindFirstObjectByType<KZFirstPersonPlayer>().GetComponentInChildren<Camera>();
        camera.transform.SetPositionAndRotation(new Vector3(8,1.62f,-15),Quaternion.LookRotation(new Vector3(1.3f,-.62f,2.1f)));camera.aspect=1280f/720;
        var log=new StringBuilder();
        foreach(float x in new[]{.519f,.598f})
        {
            Ray ray=camera.ViewportPointToRay(new Vector3(x,.65f,0));float distance=float.PositiveInfinity;string hitText="";
            foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                var r=f.GetComponent<Renderer>();if(r==null||!r.enabled||f.sharedMesh==null||!r.bounds.IntersectRay(ray))continue;
                var existing=f.GetComponent<MeshCollider>();var c=existing==null?f.gameObject.AddComponent<MeshCollider>():existing;
                if(existing==null)c.sharedMesh=f.sharedMesh;Physics.SyncTransforms();
                if(c.Raycast(ray,out var hit,20)&&hit.distance<distance)
                {
                    distance=hit.distance;var tri=f.sharedMesh.triangles;var vertices=f.sharedMesh.vertices;
                    hitText=KZInteractionFeedbackFix.Hierarchy(f.transform)+" mesh="+AssetDatabase.GetAssetPath(f.sharedMesh)+" point="+hit.point+" vertices="+string.Join("|",new[]{0,1,2}.Select(j=>f.transform.TransformPoint(vertices[tri[hit.triangleIndex*3+j]]).ToString("F4")));
                }
                if(existing==null)Object.DestroyImmediate(c);
            }
            log.AppendLine("probe "+x+" "+hitText);
        }
        File.WriteAllText(Logs+"/remnant-probe.txt",log.ToString());
    }
    public static void FinalizeThenTest()
    {
        var scene=EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
        var director=Object.FindFirstObjectByType<KZChapter02Director>();
        foreach(string id in new[]{"portrait","friend"})
        {
            var e=director.evidence.Single(x=>x.evidenceId==id);
            foreach(var label in e.GetComponentsInChildren<TextMesh>(true))Object.DestroyImmediate(label.gameObject);
            report=new StringBuilder();BindPhoto(e,e.transform.position,id=="portrait"?"沈芸旧剧照":"沈芸与顾兰生活合照",director);
        }
        foreach(var i in Object.FindObjectsByType<KZInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(i.action==KZActionKind.ChapterTwo){i.blocksWalking=i.GetComponent<KZChapter02Evidence>().evidenceId=="gate";EditorUtility.SetDirty(i);}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);KZSceneCleanupTests.RunThenPlay();
    }
    [MenuItem("Tools/空座/修复/清理旧占位并绑定第二章模型")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("先停止播放。");
        for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new Exception("先保存场景；不丢弃未保存编辑。");
        Directory.CreateDirectory(Logs);if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/KongZuo","SceneCleanup");
        report=new StringBuilder("Five screenshot cleanup; source architecture/assets/GUIDs preserved\n");
        foreach(string path in KZInteractionFeedbackFix.Scenes)
        {
            var scene=EditorSceneManager.OpenScene(path);
            if(scene.GetRootGameObjects().Any(g=>g.name=="场景整理_模型绑定与真实碰撞")){report.AppendLine("Already bound; preserve "+path);continue;}
            content=new GameObject("场景整理_模型绑定与真实碰撞").transform;
            CleanupCabinet();FixCorridorCollision();
            var d=Object.FindFirstObjectByType<KZChapter02Director>();
            if(d!=null)BindChapter(d);
            var old=Object.FindFirstObjectByType<KZStoryDirector>();
            if(old!=null)BindEntry(old);
            RenameDecorations();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            report.AppendLine("SAVED "+path);
        }
        AssetDatabase.SaveAssets();File.WriteAllText(Logs+"/changes.txt",report.ToString());
    }
    static void CleanupCabinet()
    {
        var cabinet=Find("30_Furniture_WestCabinet");
        if(cabinet!=null){report.AppendLine("REMOVE non-interactive old front-room cabinet: "+KZInteractionFeedbackFix.Hierarchy(cabinet));cabinet.gameObject.SetActive(false);cabinet.name="已移除_旧资料柜_无剧情用途";}
        // A shared paper mesh still contains the three book spines on that cabinet.
        foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(f.sharedMesh==null||!AssetDatabase.GetAssetPath(f.sharedMesh).Contains("02_FrontRooms__PAPER"))continue;
            var b=new Bounds(new Vector3(9.25f,1.62f,-13.17f),new Vector3(1.2f,.5f,.4f));
            RemoveTriangles(f,b,"旧资料柜书脊");
        }
    }
    static void RemoveTriangles(MeshFilter filter,Bounds region,string label)
    {
        var source=filter.sharedMesh;var vertices=source.vertices;int removed=0;var mesh=Object.Instantiate(source);
        for(int sub=0;sub<source.subMeshCount;sub++)
        {
            var tri=source.GetTriangles(sub);var keep=new List<int>();
            for(int i=0;i<tri.Length;i+=3)
            {
                if(Enumerable.Range(0,3).All(j=>region.Contains(filter.transform.TransformPoint(vertices[tri[i+j]])))){removed++;continue;}
                keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);
            }
            mesh.SetTriangles(keep,sub);
        }
        if(removed==0){Object.DestroyImmediate(mesh);return;}
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long id);
        filter.sharedMesh=Store(mesh,label+"_"+guid+"_"+id);PrefabUtility.RecordPrefabInstancePropertyModifications(filter);report.AppendLine(label+" removed triangles="+removed);
    }
    static Mesh Store(Mesh mesh,string label)
    {
        string path=Folder+"/"+label+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old==null){mesh.name=label;AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,old);EditorUtility.SetDirty(old);Object.DestroyImmediate(mesh);return old;
    }
    static void FixCorridorCollision()
    {
        foreach(var col in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(col.sharedMesh==null||!KZInteractionFeedbackFix.Hierarchy(col.transform).Contains("99_PhysicalColliders_Floor01"))continue;
            var source=col.sharedMesh;var parts=KZInteractionFeedbackFix.Components(source,col.transform);
            var targets=parts.Where(p=>
                Vector3.Distance(p.bounds.center,new Vector3(9.24f,1.07f,-13.25f))<.09f ||
                Vector3.Distance(p.bounds.center,new Vector3(3.6f,.46f,12.79f))<.09f ||
                Vector3.Distance(p.bounds.center,new Vector3(-2.9f,.46f,12.61f))<.09f ||
                Vector3.Distance(p.bounds.center,new Vector3(-4.6f,.46f,12.61f))<.09f).ToArray();
            if(targets.Length==0)continue;
            var removed=new HashSet<int>(targets.SelectMany(p=>p.triangles));
            foreach(var p in targets.Where(p=>p.bounds.center.z>0))ReplaceFurnitureCollider(p.bounds);
            var mesh=Object.Instantiate(source);int triangle=0;
            for(int sub=0;sub<source.subMeshCount;sub++)
            {
                int[] old=source.GetTriangles(sub);var kept=new List<int>();
                for(int i=0;i<old.Length;i+=3,triangle++)if(!removed.Contains(triangle)){kept.Add(old[i]);kept.Add(old[i+1]);kept.Add(old[i+2]);}
                mesh.SetTriangles(kept,sub);
            }
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long id);
            col.sharedMesh=Store(mesh,"仅清理旧家具碰撞_"+guid+"_"+id);PrefabUtility.RecordPrefabInstancePropertyModifications(col);
            report.AppendLine("Collision copy removes "+removed.Count+" old cabinet/stool/bench triangles, keeps all architectural faces");
        }
    }
    static void ReplaceFurnitureCollider(Bounds old)
    {
        var region=old;region.Expand(.16f);var vertices=new List<Vector3>();var triangles=new List<int>();
        foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var r=f.GetComponent<Renderer>();if(r==null||!r.enabled||f.sharedMesh==null||f.transform.IsChildOf(content)||!r.bounds.Intersects(region))continue;
            var vv=f.sharedMesh.vertices;var tt=f.sharedMesh.triangles;
            for(int i=0;i<tt.Length;i+=3)
            {
                var points=new[]{0,1,2}.Select(j=>f.transform.TransformPoint(vv[tt[i+j]])).ToArray();
                if(!points.All(p=>region.Contains(p)))continue;
                for(int j=0;j<3;j++){triangles.Add(vertices.Count);vertices.Add(points[j]);}
            }
        }
        if(triangles.Count==0){report.AppendLine("REMOVE invisible furniture collider "+old);return;}
        var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
        var go=new GameObject("实体碰撞_后台可见家具_"+old.center.x);go.transform.SetParent(content,false);
        var c=go.AddComponent<MeshCollider>();c.sharedMesh=Store(mesh,"后台可见家具_"+old.center.x.ToString(System.Globalization.CultureInfo.InvariantCulture));
        report.AppendLine("KEEP furniture using "+triangles.Count/3+" actual visible triangles at "+old.center);
    }
    static void RenameDecorations()
    {
        foreach(var t in All)
        {
            if(t.name=="DoorTrim")t.name="装饰_东侧工作门门框_无交互";
            if(t.name=="MakeupBox")t.name="模型_化妆间眉笔颜料盒";
            if(t.name=="OperaShoes")t.name="装饰_化妆间戏鞋_无交互";
            if(t.name=="MakeupEverlight")t.name="装饰_化妆台油灯_无交互";
            if(t.name=="DressingChair")t.name="装饰_化妆间座椅_无交互";
        }
    }
    static void BindEntry(KZStoryDirector old)
    {
        var gate=Object.FindObjectsByType<KZInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(i=>i.action==KZActionKind.BackstageDoor);
        FitGate(gate,null);
    }
    static void FitGate(KZInteractable gate,KZChapter02Director d)
    {
        // Use the existing rear-stage portal at the top of the left timber stair,
        // rather than leaving a new freestanding frame on its lower landing.
        var platform=All.First(t=>t.name=="与舞台翼板连接的平台"&&t.position.x<0).GetComponent<Renderer>().bounds;
        var jambs=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.bounds.center.x< -7.8f&&r.bounds.center.x> -9.6f&&Mathf.Abs(r.bounds.center.z-11)<.12f&&r.bounds.size.y>3&&r.bounds.size.x<.25f).ToArray();
        if(jambs.Length<2)throw new Exception("找不到左侧台真实门框，停止移动门。");
        float left=jambs.Min(r=>r.bounds.max.x),right=jambs.Max(r=>r.bounds.min.x),bottom=platform.max.y,top=3.5f;
        float center=(left+right)/2;Vector3 pos=new Vector3(center,(bottom+top)/2,11.02f);
        if(d!=null){d.gatePivot.position=new Vector3(left,bottom,11.02f);d.gatePivot.rotation=Quaternion.identity;}
        gate.transform.SetPositionAndRotation(pos,Quaternion.identity);gate.transform.localScale=new Vector3(right-left-.02f,top-bottom,.11f);
        gate.name="交互_左侧台楼梯口工作门";gate.displayName="左侧台楼梯口工作门";
        var trim=Find("BackstageDoorTrim");if(trim!=null){trim.gameObject.SetActive(false);trim.name="已移除_错位的独立后台门框";}
        // Copy a real timber door leaf already supplied with the current building.
        var sources=Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)
            .Where(f=>f.sharedMesh!=null&&AssetDatabase.GetAssetPath(f.sharedMesh).Contains("05_Backstage__TIMBER_SPLIT"))
            .Where(f=>f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().bounds.center.x>9.7f&&f.GetComponent<Renderer>().bounds.center.x<9.9f&&f.GetComponent<Renderer>().bounds.center.z>12.3f&&f.GetComponent<Renderer>().bounds.center.z<14.3f).ToArray();
        if(sources.Length<5)throw new Exception("当前建筑缺少可复用的木门板。");
        ClearVisual(gate.transform);
        var visual=new GameObject("模型_现有木门板_绑定门体").transform;visual.SetParent(gate.transform,false);
        foreach(var source in sources)CopyMesh(source,visual,Quaternion.Euler(0,90,0));FitVisual(visual,gate.transform,new Vector3(right-left-.02f,top-bottom,.11f));
        var box=gate.GetComponent<BoxCollider>();box.center=Vector3.zero;box.size=Vector3.one;gate.interactionCollider=box;gate.interactionDistance=2;
        report.AppendLine("BIND gate to left stair portal "+pos+" size="+gate.transform.lossyScale);
        if(d!=null)
        {
            d.entry.position=new Vector3(center,platform.max.y+.03f,10.15f);d.entry.rotation=Quaternion.identity;
        }
    }
    static void ClearVisual(Transform target)
    {
        var own=target.GetComponent<Renderer>();if(own!=null)own.enabled=false;
        foreach(var child in target.Cast<Transform>().ToArray())if(child.name.StartsWith("物品外观_")||child.name.StartsWith("模型_"))Object.DestroyImmediate(child.gameObject);
    }
    static void CopyMesh(MeshFilter source,Transform parent,Quaternion rotation)
    {
        var go=new GameObject("门板网格",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.transform.localRotation=rotation;
        go.GetComponent<MeshFilter>().sharedMesh=source.sharedMesh;go.GetComponent<MeshRenderer>().sharedMaterials=source.GetComponent<Renderer>().sharedMaterials;
    }
    static void FitVisual(Transform visual,Transform target,Vector3 size)
    {
        // Normalize in world space once; nonuniform interaction-root scale must not squash imported models.
        visual.SetParent(null,true);visual.SetPositionAndRotation(Vector3.zero,Quaternion.identity);visual.localScale=Vector3.one;
        var rs=visual.GetComponentsInChildren<Renderer>();Bounds b=GeometryBounds(rs);
        Vector3 factor=new Vector3(size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z));
        visual.localScale=factor;b=GeometryBounds(rs);visual.position=target.position-b.center;visual.SetParent(target,true);
    }
    public static Bounds GeometryBounds(Renderer[] rs)
    {
        Bounds b=default;bool first=true;
        foreach(var r in rs)
        {
            var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null)continue;var v=f.sharedMesh.vertices;
            foreach(int id in f.sharedMesh.triangles){Vector3 p=f.transform.TransformPoint(v[id]);if(first){b=new Bounds(p,Vector3.zero);first=false;}else b.Encapsulate(p);}
        }
        return b;
    }
    static void BindChapter(KZChapter02Director d)
    {
        var gate=d.evidence.Single(e=>e.evidenceId=="gate");FitGate(gate.GetComponent<KZInteractable>(),d);
        BindEvidenceModels(d);
    }
    static void BindEvidenceModels(KZChapter02Director d)
    {
        KZChapter02Evidence E(string id)=>d.evidence.Single(e=>e.evidenceId==id);
        var mirror=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.name.Contains("GLASS")||MeshPath(r).Contains("06_RearRooms__GLASS"))
            .FirstOrDefault(r=>r.bounds.center.x< -5&&r.bounds.center.z>17&&r.bounds.center.y>1.5f);
        if(mirror==null)throw new Exception("找不到化妆间现有墙镜。");
        Bounds mirrorBounds=GeometryBounds(new[]{mirror});
        var vanity=All.First(t=>t.name=="MakeupRoom_Integrated");
        var drawer=E("drawer");drawer.transform.localScale=Vector3.one;drawer.transform.position=new Vector3(-6.35f,.69f,16.98f);
        ClearVisual(drawer.transform);BoxVisual(drawer.transform,"模型_化妆台右抽屉面板",new Vector3(.38f,.13f,.035f),Wood());SetBox(drawer,new Vector3(.38f,.13f,.035f));
        var hint=E("hint");SetPaperVisual(hint,new Vector3(-6.35f,.78f,16.91f),Quaternion.Euler(80,0,0),.17f);hint.transform.SetParent(drawer.transform,true);
        var latch=E("latch");latch.transform.localScale=Vector3.one;latch.transform.position=new Vector3(mirrorBounds.max.x+.035f,1.72f,mirrorBounds.center.z-.09f);
        ClearVisual(latch.transform);
        var lever=GameObject.CreatePrimitive(PrimitiveType.Capsule);Object.DestroyImmediate(lever.GetComponent<Collider>());lever.name="模型_镜背黄铜拨扣";lever.transform.SetParent(latch.transform,false);lever.transform.localScale=new Vector3(.025f,.06f,.025f);lever.transform.localRotation=Quaternion.Euler(0,0,90);lever.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/KongZuo/Chapter02/铜扣.mat");SetBox(latch,new Vector3(.11f,.10f,.05f));
        var cache=E("cache");cache.transform.localScale=Vector3.one;cache.transform.position=new Vector3(mirrorBounds.max.x-.09f,1.5f,mirrorBounds.center.z-.07f);
        ClearVisual(cache.transform);BoxVisual(cache.transform,"模型_墙镜背板侧边",new Vector3(.16f,.20f,.02f),Wood());SetBox(cache,new Vector3(.16f,.20f,.04f));
        BindImported(E("program"),"Assets/KongZuo/Art/Art01/Materials/旧书/source/Book_low.fbx",new Vector3(mirrorBounds.max.x-.1f,1.45f,mirrorBounds.center.z-.12f),new Vector3(.19f,.025f,.24f),Quaternion.Euler(0,0,0));
        BindPhoto(E("portrait"),new Vector3(-8.6f,1.14f,17.08f),"沈芸旧剧照",d);
        BindPhoto(E("friend"),new Vector3(-8.05f,1.10f,17.06f),"沈芸与顾兰生活合照",d);
        var box=Find("MakeupBox");
        if(box==null)box=Find("模型_化妆间眉笔颜料盒");
        BindExisting(E("life"),box,"交互_眉笔盒与生活资料",true);
        var red=E("redThread");red.transform.localScale=Vector3.one;red.transform.position=new Vector3(-6.9f,.91f,16.98f);ClearVisual(red.transform);
        var line=red.gameObject.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=16;line.startWidth=line.endWidth=.008f;
        line.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/KongZuo/Chapter02/旧红线.mat");for(int i=0;i<16;i++){float t=i/15f;line.SetPosition(i,new Vector3((t-.5f)*.18f,.003f,Mathf.Sin(t*10)*.025f));}SetBox(red,new Vector3(.22f,.04f,.09f));
        // Keep the already supplied cloth and chest rather than stacking generic cubes over them.
        var coat=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r=>r.name.Contains("Garment")&&r.bounds.center.x< -3.7f&&r.bounds.center.z>17);
        var coatTag=new GameObject("标识_许承山工作服").AddComponent<TextMesh>();coatTag.transform.SetParent(coat.transform,false);coatTag.transform.position=new Vector3(coat.bounds.center.x,2.22f,17.36f);coatTag.transform.rotation=Quaternion.Euler(0,180,0);coatTag.characterSize=.022f;coatTag.fontSize=44;coatTag.text="许承山";coatTag.anchor=TextAnchor.MiddleCenter;
        SetPaperVisual(E("xuNote"),new Vector3(coat.bounds.center.x,1.37f,17.34f),Quaternion.Euler(0,0,0),.18f);
        var oldCoat=Find("许承山工作服_演出道具暂代");if(oldCoat!=null)Object.DestroyImmediate(oldCoat.gameObject);
        var chest=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(r=>r.name=="TIMBER_DARK_Part_15");
        if(chest==null)throw new Exception("找不到服装间现有戏箱。");
        var oldChest=Find("旧铁锁戏箱_临时外观");if(oldChest!=null)Object.DestroyImmediate(oldChest.gameObject);
        SetPaperVisual(E("label"),new Vector3(chest.bounds.center.x,.72f,chest.bounds.min.z-.025f),Quaternion.identity,.21f);
        // The key uses the current keyring model. The world holder is a recognizable toolbox.
        var key=E("maintenance");
        BindImported(key,"Assets/KongZuo/Art/Art01/Prefabs/Keyring.prefab",new Vector3(-8.1f,1.04f,10.35f),new Vector3(.13f,.014f,.12f),Quaternion.identity);
        var toolbox=new GameObject("模型_侧台维修工具箱").transform;toolbox.SetParent(content,false);toolbox.position=new Vector3(-8.1f,.91f,10.35f);
        BoxVisual(toolbox,"箱体",new Vector3(.40f,.20f,.23f),Wood());BoxVisual(toolbox,"掀开的箱盖",new Vector3(.40f,.025f,.24f),Wood(),new Vector3(0,.17f,.12f),Quaternion.Euler(-65,0,0));
        var handle=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Object.DestroyImmediate(handle.GetComponent<Collider>());handle.name="提手";handle.transform.SetParent(toolbox,false);handle.transform.localPosition=new Vector3(0,.16f,.15f);handle.transform.localScale=new Vector3(.035f,.1f,.035f);handle.transform.localRotation=Quaternion.Euler(0,0,90);handle.GetComponent<Renderer>().sharedMaterial=Wood();
        var eastSign=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Single(r=>MeshPath(r).Contains("05_Backstage__SIGN_EAST"));
        Vector3 inner=Vector3.right*-Mathf.Sign(eastSign.bounds.center.x);
        var lockItem=E("eastLock");var lockPart=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
            .Where(r=>MeshPath(r).Contains("05_Backstage__METAL")&&Mathf.Sign(r.bounds.center.x)==Mathf.Sign(eastSign.bounds.center.x)&&Mathf.Abs(r.bounds.center.x)>9.5f&&r.bounds.center.y>1&&r.bounds.center.y<1.5f)
            .OrderBy(r=>Mathf.Abs(r.bounds.center.z-eastSign.bounds.center.z)+Mathf.Abs(r.bounds.center.y-1.32f)).FirstOrDefault();
        if(lockPart==null)throw new Exception("找不到东侧工作门现有门闩。");
        // Preserve and reparent old scratches onto the real lock/bolt, then remove the floating block.
        var scratches=lockItem.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="门锁旧划痕_现实占位");
        if(scratches!=null){scratches.SetParent(content,true);scratches.name="模型_东门门闩旁旧划痕";}
        BindExisting(lockItem,lockPart.transform,"交互_东侧工作门原门闩与划痕",false);
        lockItem.transform.position+=inner*.06f;
        if(scratches!=null){Vector3 delta=lockItem.transform.position-scratches.position;scratches.position+=delta;}
        // This redundant route block carried no evidence gate. Keep its configuration for later editing.
        var route=E("route");route.gameObject.SetActive(false);route.name="已停用_东门工作路线说明_非主线";
        d.evidence=d.evidence.Where(e=>e!=route).ToArray();
        d.actors.eastOrigin.position=new Vector3(lockItem.transform.position.x,0,lockItem.transform.position.z)+inner*.15f;
        d.actors.eastOrigin.rotation=Quaternion.Euler(0,inner.x>0?180:0,0);
        if(d.smoke!=null)d.smoke.transform.position=d.actors.eastOrigin.position+Vector3.up*.2f;
        var eastAnchor=Find("K_EastLockedWorkDoor");if(eastAnchor!=null){eastAnchor.position=eastSign.bounds.center+Vector3.down*(eastSign.bounds.center.y-1.1f);report.AppendLine("AUTHORITATIVE EAST DOOR by visible sign "+eastAnchor.position);}
        var extraTrim=Find("DoorTrim");if(extraTrim!=null){extraTrim.gameObject.SetActive(false);extraTrim.name="已移除_重复工作门附加门框";}
        foreach(var e in d.evidence){e.GetComponent<KZInteractable>().blocksWalking=e.evidenceId=="gate";e.name="交互_"+e.GetComponent<KZInteractable>().DisplayName;report.AppendLine("BIND "+e.evidenceId+" -> "+e.name+" "+e.transform.position);}
        foreach(var def in d.GetComponentInChildren<KZHandInteraction>()?.catalog.items??Array.Empty<KZItemDefinition>())EditorUtility.SetDirty(def);
    }
    static Material Wood()=>AssetDatabase.LoadAssetAtPath<Material>("Assets/KongZuo/Art/Prototype/M_Wood.mat");
    static string MeshPath(Renderer r){var f=r.GetComponent<MeshFilter>();return f==null||f.sharedMesh==null?"":AssetDatabase.GetAssetPath(f.sharedMesh);}
    static void BoxVisual(Transform parent,string name,Vector3 size,Material mat,Vector3 position=default,Quaternion rotation=default)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;Object.DestroyImmediate(go.GetComponent<Collider>());go.transform.SetParent(parent,false);go.transform.localScale=size;go.transform.localPosition=position;go.transform.localRotation=rotation==default?Quaternion.identity:rotation;go.GetComponent<Renderer>().sharedMaterial=mat;
    }
    static void SetBox(KZChapter02Evidence e,Vector3 size)
    {var c=e.GetComponent<BoxCollider>();c.center=Vector3.zero;c.size=size;c.enabled=true;e.GetComponent<KZInteractable>().interactionCollider=c;}
    static void SetPaperVisual(KZChapter02Evidence e,Vector3 position,Quaternion rotation,float width)
    {
        var pickup=e.GetComponent<KZPickupItem>();ClearVisual(e.transform);e.transform.SetParent(content,true);e.transform.SetPositionAndRotation(position,Quaternion.identity);e.transform.localScale=Vector3.one;
        var model=(GameObject)PrefabUtility.InstantiatePrefab(pickup.definition.inspectionModel);model.name="模型_"+pickup.definition.title;model.transform.SetParent(e.transform,false);model.transform.localRotation=rotation;
        var bounds=GeometryBounds(model.GetComponentsInChildren<Renderer>());float span=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));model.transform.localScale*=width/span;
        bounds=GeometryBounds(model.GetComponentsInChildren<Renderer>());model.transform.position+=position-bounds.center;
        var local=e.transform.InverseTransformPoint(bounds.center);SetBox(e,rotation==Quaternion.identity?new Vector3(width,.14f,.035f):new Vector3(width,.035f,.15f));pickup.visualRoot=model.transform;
    }
    static void BindExisting(KZChapter02Evidence e,Transform model,string title,bool inspectModel)
    {
        ClearVisual(e.transform);e.transform.SetParent(content,true);e.transform.SetPositionAndRotation(model.position,Quaternion.identity);e.transform.localScale=Vector3.one;
        var rs=model.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();Bounds b=GeometryBounds(rs);e.transform.position=b.center;SetBox(e,new Vector3(Mathf.Max(.10f,b.size.x),Mathf.Max(.035f,b.size.y),Mathf.Max(.08f,b.size.z)));
        var item=e.GetComponent<KZInteractable>();item.displayName=title.Replace("交互_","");
        var pickup=e.GetComponent<KZPickupItem>();
        if(pickup!=null)
        {
            pickup.visualRoot=model;
            if(inspectModel){var prefab=VisualPrefab(model,e.evidenceId);pickup.definition.inspectionModel=prefab;pickup.definition.inspectEuler=new Vector3(-65,0,0);EditorUtility.SetDirty(pickup.definition);}
        }
        foreach(var t in model.GetComponentsInChildren<Transform>(true))if(t.name=="default")t.name=item.displayName+"_模型部件";
        report.AppendLine("REAL MODEL "+e.evidenceId+" "+KZInteractionFeedbackFix.Hierarchy(model));
    }
    static void BindImported(KZChapter02Evidence e,string path,Vector3 position,Vector3 size,Quaternion rotation)
    {
        ClearVisual(e.transform);e.transform.SetParent(content,true);e.transform.SetPositionAndRotation(position,Quaternion.identity);e.transform.localScale=Vector3.one;
        var visual=new GameObject("模型_"+e.GetComponent<KZInteractable>().DisplayName).transform;visual.SetParent(e.transform,false);
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(asset==null)throw new Exception("缺少实际道具模型 "+path);
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(asset,visual);obj.transform.localRotation=rotation;
        foreach(var c in obj.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        FitVisual(visual,e.transform,size);SetBox(e,size+Vector3.one*.025f);
        var pickup=e.GetComponent<KZPickupItem>();pickup.visualRoot=visual;
        pickup.definition.inspectionModel=VisualPrefab(visual,e.evidenceId);pickup.definition.inspectEuler=new Vector3(-75,0,0);EditorUtility.SetDirty(pickup.definition);
    }
    static GameObject VisualPrefab(Transform source,string id)
    {
        var copy=new GameObject(id+"_真实检视模型");
        foreach(var f in source.GetComponentsInChildren<MeshFilter>(true))
        {
            var r=f.GetComponent<MeshRenderer>();if(r==null||!r.enabled||f.sharedMesh==null)continue;
            var part=new GameObject(f.name,typeof(MeshFilter),typeof(MeshRenderer));part.transform.SetParent(copy.transform,false);
            part.transform.SetPositionAndRotation(f.transform.position,f.transform.rotation);part.transform.localScale=f.transform.lossyScale;
            part.GetComponent<MeshFilter>().sharedMesh=f.sharedMesh;part.GetComponent<MeshRenderer>().sharedMaterials=r.sharedMaterials;
        }
        // Bounds in prefab local space must be near the pivot for global hand normalization.
        var b=GeometryBounds(copy.GetComponentsInChildren<Renderer>());foreach(Transform t in copy.transform)t.position-=b.center;
        var prefab=PrefabUtility.SaveAsPrefabAsset(copy,Folder+"/"+id+"_检视模型.prefab");Object.DestroyImmediate(copy);return prefab;
    }
    static void BindPhoto(KZChapter02Evidence e,Vector3 position,string title,KZChapter02Director d)
    {
        string path="Assets/KongZuo/GlobalInteraction/Models/OldPhoto.prefab";
        BindImported(e,path,position,new Vector3(.30f,.25f,.03f),Quaternion.Euler(90,0,0));
        var label=new GameObject("美术资源状态_"+title).AddComponent<TextMesh>();label.transform.SetParent(e.transform,false);label.transform.localPosition=new Vector3(0,0,-.025f);label.transform.localRotation=Quaternion.identity;label.text=title+"\n图像待美术替换";label.fontSize=40;label.characterSize=.012f;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.9f,.82f,.65f);
        e.GetComponent<KZPickupItem>().definition.inspectEuler=Vector3.zero;
        report.AppendLine("PHOTO frame bound; final image missing for "+title+", visibly marked without inventing portrait art");
    }
    public static void Audit()
    {
        Directory.CreateDirectory(Logs);var log=new StringBuilder();
        foreach(string scene in KZInteractionFeedbackFix.Scenes)
        {
            EditorSceneManager.OpenScene(scene);Physics.SyncTransforms();log.AppendLine(scene);
            foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                var r=t.GetComponent<Renderer>();var c=t.GetComponent<Collider>();
                bool front=(r!=null&&r.enabled&&r.bounds.center.z< -11&&r.bounds.center.z> -18&&r.bounds.center.y<3);
                bool back=(r!=null&&r.enabled&&r.bounds.center.z>10.5f&&r.bounds.center.z<18&&r.bounds.center.y<3);
                if(front&&(t.name.Contains("Cabinet")||t.name.Contains("Directory"))||back||t.GetComponent<KZChapter02Evidence>()!=null||t.GetComponent<KZInteractable>()?.action==KZActionKind.BackstageDoor)
                    log.AppendLine("OBJ "+KZInteractionFeedbackFix.Hierarchy(t)+" pos="+t.position+" rot="+t.eulerAngles+" scale="+t.lossyScale+(r==null?"":" VIS="+r.bounds)+" COLLIDER="+(c==null?"none":c.bounds.ToString())+" mesh="+(t.GetComponent<MeshFilter>()==null?"":AssetDatabase.GetAssetPath(t.GetComponent<MeshFilter>().sharedMesh)));
            }
            foreach(var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
                if(c.enabled&&!c.isTrigger&&c.bounds.max.z>11.5f&&c.bounds.min.z<15.2f&&c.bounds.min.y<2&&c.bounds.max.y>0)
                {
                    log.AppendLine("CORRIDOR "+KZInteractionFeedbackFix.Hierarchy(c.transform)+" "+c.GetType().Name+" "+c.bounds);
                    if(c is MeshCollider mc&&KZInteractionFeedbackFix.Hierarchy(c.transform).Contains("99_Physical"))
                    foreach(var p in KZInteractionFeedbackFix.Components(mc.sharedMesh,mc.transform))
                        if(p.bounds.center.z>11.2f&&p.bounds.center.z<15.5f&&p.bounds.max.y>0&&p.bounds.min.y<2)
                            log.AppendLine("PART "+p.bounds+" triangles="+p.triangles.Count);
                }
        }
        foreach(string path in new[]{"Assets/KongZuo/Art/Art01/Prefabs/DoorTrim.prefab","Assets/KongZuo/Art/Art01/Prefabs/Mirror.prefab"})
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);log.AppendLine("PREFAB "+path);
            if(asset!=null)foreach(var t in asset.GetComponentsInChildren<Transform>(true))log.AppendLine(KZInteractionFeedbackFix.Hierarchy(t));
        }
        File.WriteAllText(Logs+"/audit.txt",log.ToString());Debug.Log("KZ_SCENE_CLEANUP_AUDIT_OK");
    }
}
#endif
