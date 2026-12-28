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
using Object = UnityEngine.Object;

public static class KZChapter02Setup
{
    const string Folder = "Assets/KongZuo/Chapter02";
    const string DataPath = Folder + "/第二章剧情资料.asset";
    static string Report => KZChapter02Paths.Report("build.txt");
    static Material paper, wood, blue, dark;
    static Transform content;
    static KZChapter02Director director;

    static Transform Find(Scene scene, string name) => scene.GetRootGameObjects()
        .SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == name);
    static Transform Require(Scene scene, string name) => Find(scene, name) ??
        throw new InvalidOperationException("场景缺少真实锚点：" + name);
    static void Folders()
    {
        foreach(var sub in new[]{"Items","Models"}) { if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/KongZuo","Chapter02");if(!AssetDatabase.IsValidFolder(Folder+"/"+sub))AssetDatabase.CreateFolder(Folder,sub); }
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/KongZuo", "Chapter02");
        if (!AssetDatabase.IsValidFolder(Folder + "/Meshes")) AssetDatabase.CreateFolder(Folder, "Meshes");
    }
    [MenuItem("Tools/空座/第二章/创建第二章场景（已有则保留）")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出播放。");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("有未保存场景，为保护现有编辑，本次没有继续写入。请先保存。");
        var previous = EditorSceneManager.GetSceneManagerSetup();
        var report = new StringBuilder("第二章增量安装\n");
        try
        {
            Folders();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(KZSceneNames.ChapterTwoPath) == null)
            {
                if (!AssetDatabase.CopyAsset(KZSceneNames.ChapterOnePath, KZSceneNames.ChapterTwoPath))
                    throw new IOException("无法从当前第一章建立第二章场景。");
                BuildChapter(report);
            }
            else if(!File.ReadAllText(KZSceneNames.ChapterTwoPath).Contains("guid: "+AssetDatabase.AssetPathToGUID("Assets/KongZuo/Scripts/Chapters/KZChapter02Director.cs")))
                BuildChapter(report);
            else report.AppendLine("第二章已存在，保留现有场景内容。");
            var build = EditorBuildSettings.scenes.ToList();
            if (!build.Any(s => s.path == KZSceneNames.ChapterTwoPath))
                build.Add(new EditorBuildSettingsScene(KZSceneNames.ChapterTwoPath, true));
            EditorBuildSettings.scenes = build.ToArray();
            AssetDatabase.SaveAssets();
            report.AppendLine("INSTALL_OK");
        }
        finally
        {
            File.WriteAllText(Report, report.ToString());
            var validPrevious=previous.Where(s=>!string.IsNullOrWhiteSpace(s.path)).ToArray();
            if(validPrevious.Length>0)EditorSceneManager.RestoreSceneManagerSetup(validPrevious);
            else EditorSceneManager.OpenScene(KZSceneNames.BootstrapPath,OpenSceneMode.Single);
        }
        Debug.Log("KZ_CHAPTER02_INSTALL_OK " + Report);
    }

    static void BuildChapter(StringBuilder report)
    {
        Scene scene=EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath,OpenSceneMode.Single);
        Transform makeup=Require(scene,"P0_MakeupRoom"), costume=Require(scene,"P0_CostumeRoom"), east=Require(scene,"K_EastLockedWorkDoor");
        Transform mirror=Require(scene,"Mirror");
        var oldDirector=Object.FindFirstObjectByType<KZStoryDirector>();
        var player=oldDirector.player;
        var gateItem=Object.FindObjectsByType<KZInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(i=>i.action==KZActionKind.BackstageDoor);
        if(oldDirector.echo1992Group!=null)Object.DestroyImmediate(oldDirector.echo1992Group);
        foreach(var p in Object.FindObjectsByType<KZPhotoAlignmentPuzzle>(FindObjectsInactive.Include,FindObjectsSortMode.None))Object.DestroyImmediate(p);
        foreach(var t in Object.FindObjectsByType<KZStoryTrigger>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {t.enabled=false;var c=t.GetComponent<Collider>();if(c!=null)c.enabled=false;}
        // Disable old interactions only in this new scene. Every building/art Transform remains.
        foreach(var i in Object.FindObjectsByType<KZInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(i==gateItem)continue;
            var pickup=i.GetComponent<KZPickupItem>();if(pickup!=null){pickup.enabled=false;Object.DestroyImmediate(pickup);}
            Object.DestroyImmediate(i);
        }
        Object.DestroyImmediate(oldDirector);
        content=new GameObject("第二章内容_人").transform;
        director=content.gameObject.AddComponent<KZChapter02Director>();director.player=player;director.data=CreateData();
        paper=AssetDatabase.LoadAssetAtPath<Material>("Assets/KongZuo/Art/Prototype/M_Paper.mat");
        wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/KongZuo/Art/Prototype/M_Wood.mat");
        dark=AssetDatabase.LoadAssetAtPath<Material>("Assets/KongZuo/Art/Prototype/M_Shadow.mat");
        blue=MakeMaterial("靛蓝滚边",new Color(.13f,.21f,.36f));
        if(paper==null)paper=MakeMaterial("临时纸张",new Color(.76f,.69f,.51f));
        if(wood==null)wood=MakeMaterial("临时木色",new Color(.25f,.14f,.07f));
        if(dark==null)dark=MakeMaterial("临时铁色",new Color(.13f,.14f,.14f));
        var hud=Object.FindFirstObjectByType<KZHud>();hud.chapterName="第二章 · 人";
        var hinge=Point("后台普通门_原门板枢轴",gateItem.transform.position+Vector3.left,Quaternion.identity);
        gateItem.transform.SetParent(hinge,true);gateItem.name="交互碰撞箱_后台普通工作门";
        gateItem.action=KZActionKind.ChapterTwo;gateItem.displayName="后台普通工作门";gateItem.interactionDistance=1.5f;
        var gate=gateItem.gameObject.AddComponent<KZChapter02Evidence>();gate.evidenceId="gate";gate.director=director;director.gatePivot=hinge;
        director.entry=Point("第二章入口_左侧台",Floor(gateItem.transform.position+Vector3.back*1.8f,scene),Quaternion.identity);
        AddAt("maintenance","2004年临时维修钥匙",gateItem.transform.position+new Vector3(-.55f,-.65f,-1.15f),new Vector3(.42f,.30f,.32f),wood,1.5f);
        // Attach small mechanisms to the existing primary vanity / mirror. No new table, room or entry furniture.
        Vector3 rightVanity=mirror.position+new Vector3(-.25f,-.17f,-.48f);
        var drawer=AddAt("drawer","化妆台右抽屉",rightVanity,new Vector3(.42f,.15f,.10f),wood,1.5f);
        director.drawer=drawer.transform;
        var hint=AddAt("hint","抽屉便签",rightVanity+new Vector3(0,.12f,-.10f),new Vector3(.18f,.012f,.12f),paper,1.5f);
        hint.transform.SetParent(drawer.transform,true);
        var latch=AddAt("latch","墙镜右侧铜扣_向右拨",mirror.position+new Vector3(.35f,.39f,-.18f),new Vector3(.09f,.09f,.045f),MakeMaterial("铜扣",new Color(.5f,.34f,.14f)),1.5f);director.latch=latch.transform;
        var cache=AddAt("cache","镜背小背板",mirror.position+new Vector3(.20f,.25f,-.15f),new Vector3(.15f,.22f,.035f),wood,1.5f);director.cachePanel=cache.transform;
        AddAt("program","镜后旧节目册",mirror.position+new Vector3(.17f,.22f,-.23f),new Vector3(.20f,.025f,.27f),paper,1.5f);
        Add("portrait","沈芸旧剧照",makeup,new Vector3(-.55f,1.14f,1.08f),new Vector3(.26f,.31f,.025f),blue,1.5f);
        Add("friend","沈芸与顾兰生活合照",makeup,new Vector3(-.12f,1.06f,1.05f),new Vector3(.28f,.21f,.025f),paper,1.5f);
        Add("life","眉笔盒、伙食账与城市地图",makeup,new Vector3(-.90f,.89f,1.0f),new Vector3(.24f,.08f,.16f),wood,1.5f);
        Add("redThread","旧红线_主动查看残响",makeup,new Vector3(.70f,.91f,.95f),new Vector3(.20f,.025f,.06f),MakeMaterial("旧红线",new Color(.4f,.06f,.06f)),1.5f);
        // Named work coat and chest are explicit temporary story props until final art is supplied.
        Visual("许承山工作服_演出道具暂代",costume.TransformPoint(new Vector3(-1.35f,1.2f,.9f)),new Vector3(.55f,.7f,.08f),dark);
        Add("xuNote","许承山工作服内袋纸条",costume,new Vector3(-1.35f,1.24f,.80f),new Vector3(.22f,.18f,.025f),paper,1.5f);
        Add("label","旧戏箱钥匙登记标签",costume,new Vector3(.9f,.85f,1.25f),new Vector3(.27f,.18f,.025f),paper,1.5f);
        Visual("旧铁锁戏箱_临时外观",costume.TransformPoint(new Vector3(.9f,.40f,1.55f)),new Vector3(1.1f,.75f,.55f),wood);
        Add("route","东门工作路线说明",east,new Vector3(-1.4f,.35f,.5f),new Vector3(.38f,.28f,.025f),paper,1.5f);
        director.eastLock=Add("eastLock","东门内侧门锁与划痕",east,new Vector3(-.30f,0,0),new Vector3(.10f,.24f,.32f),dark,1.5f);
        EnsureLockDetails(scene);
        var trim=Find(scene,"DoorTrim");if(trim!=null){trim.rotation=east.rotation*Quaternion.Euler(0,90,0);PrefabUtility.RecordPrefabInstancePropertyModifications(trim);}
        director.argumentView=Point("争执残响_取景参考",Floor(makeup.TransformPoint(new Vector3(-1,0,-.05f)),scene),Quaternion.identity);
        director.doorView=Point("东门残响_取景参考",Floor(east.position+new Vector3(-2,0,-.3f),scene),Quaternion.Euler(0,90,0));
        var argumentOrigin=Point("化妆间残响_演员锚点",Floor(makeup.position+new Vector3(.1f,0,.7f),scene),Quaternion.identity);
        var eastOrigin=Point("东门残响_演员锚点",Floor(east.position+new Vector3(-.2f,0,0),scene),Quaternion.identity);
        BuildActors(argumentOrigin,eastOrigin);ConfigureAudio(scene);
        var light=new GameObject("卡关提示_局部柔光").AddComponent<Light>();light.transform.SetParent(content);light.type=LightType.Point;light.intensity=.3f;light.range=.6f;light.enabled=false;director.hintLight=light;
        OpenRoomDoor(scene,makeup,"化妆间",report);OpenRoomDoor(scene,costume,"服装间",report);
        director.evidence=content.GetComponentsInChildren<KZChapter02Evidence>(true);
        BuildItems(report);
        foreach(var e in director.evidence)report.AppendLine(e.evidenceId+" | "+e.name+" | "+e.transform.position);
        EditorSceneManager.SaveScene(scene);
    }
    [Serializable] sealed class Manifest { public Prop[] props; }
    [Serializable] sealed class Prop { public string id,name,file,front,back; }
    static void BuildItems(StringBuilder report)
    {
        var catalog=AssetDatabase.LoadAssetAtPath<KZItemCatalog>("Assets/KongZuo/Resources/KZHands/全局物品目录.asset");
        if(catalog==null)throw new Exception("必须保留并使用已安装的全局背包目录。");
        var items=catalog.items.Where(x=>x!=null).ToList();
        var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText("Docs/第二章交付_B2_20261130/delivery_manifest.json"));
        string[] ids={"hint","voucher","letter","xuNote","label"};
        for(int k=0;k<manifest.props.Length;k++)
        {
            var p=manifest.props[k];string id=ids[k];
            var doc=director.data.Find(id);doc.title=p.name;doc.front=p.front;
            doc.back=(id=="letter"||id=="xuNote")?"七月十七":p.back;
            doc.requiresBack=false;
            var def=Definition(id,doc,items);
            def.imageIsAtlas=true;def.frontImage=def.backImage=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/KongZuo/Art/Batch02_Documents/Textures/"+p.file);
            def.inspectionModel=PaperModel(id,def.frontImage);EditorUtility.SetDirty(def);
        }
        foreach(string id in new[]{"portrait","friend","maintenance","program","life","route"})
        {
            var doc=director.data.Find(id);var def=Definition(id,doc,items);
            def.inspectionModel=AssetDatabase.LoadAssetAtPath<GameObject>(id=="maintenance"?"Assets/KongZuo/GlobalInteraction/Models/Program.prefab":"Assets/KongZuo/GlobalInteraction/Models/WorkRecord.prefab");
            if(id=="program")def.inspectionAction="c2.program.compartment";
            if(id=="maintenance") {def.category=KZItemCategory.Key;def.longestSide=.15f;}
            EditorUtility.SetDirty(def);
        }
        foreach(var e in director.evidence)
        {
            var def=items.Find(x=>x.id=="c2."+e.evidenceId);if(def==null)continue;
            var pickup=e.gameObject.AddComponent<KZPickupItem>();pickup.definition=def;pickup.interaction=e.GetComponent<KZInteractable>();pickup.reachDistance=e.evidenceId=="maintenance"?1.9f:1.5f;
            if(e.evidenceId=="maintenance")pickup.interaction.interactionDistance=pickup.reachDistance;
            var vis=new GameObject("物品外观_"+def.title).transform;vis.SetParent(e.transform,false);
            if(def.imageIsAtlas)
            {
                var model=(GameObject)PrefabUtility.InstantiatePrefab(def.inspectionModel);
                model.transform.SetParent(vis,false);model.transform.localRotation=Quaternion.Euler(90,0,0);
                model.transform.localScale=new Vector3(1/e.transform.lossyScale.x,1/e.transform.lossyScale.y,1/e.transform.lossyScale.z);
                e.GetComponent<Renderer>().enabled=false;
            }
            else
            {
                var r=e.GetComponent<MeshRenderer>();var f=e.GetComponent<MeshFilter>();
                var part=new GameObject("原外观",typeof(MeshFilter),typeof(MeshRenderer));part.transform.SetParent(vis,false);
                part.GetComponent<MeshFilter>().sharedMesh=f.sharedMesh;part.GetComponent<MeshRenderer>().sharedMaterials=r.sharedMaterials;r.enabled=false;
            }
            pickup.visualRoot=vis;
        }
        catalog.items=items.ToArray();EditorUtility.SetDirty(catalog);EditorUtility.SetDirty(director.data);AssetDatabase.SaveAssets();
        report.AppendLine("Global inventory extended; no duplicate HUD/player/save system.");
    }
    static KZItemDefinition Definition(string id,KZChapter02Document doc,List<KZItemDefinition> items)
    {
        string path=Folder+"/Items/"+id+".asset";
        var def=AssetDatabase.LoadAssetAtPath<KZItemDefinition>(path);
        if(def==null){def=ScriptableObject.CreateInstance<KZItemDefinition>();AssetDatabase.CreateAsset(def,path);items.Add(def);}
        def.id="c2."+id;def.title=doc.title;def.frontText=doc.front;def.backText=doc.back;def.explicitRead=true;
        def.frontReadFlag=KZChapter02Flags.Side(id,false);def.backReadFlag=KZChapter02Flags.Side(id,true);
        def.category=(id=="portrait"||id=="friend")?KZItemCategory.Photograph:KZItemCategory.Evidence;
        def.disposition=(id=="portrait"||id=="friend"||id=="life"||id=="route"||id=="label")?KZItemDisposition.ReturnToScene:KZItemDisposition.Collect;
        def.grip=KZGripStyle.TwoHands;def.inspectEuler=new Vector3(0,0,0);def.inspectPosition=new Vector3(-.12f,-.06f,.45f);def.longestSide=.26f;
        def.leftGrip=new Vector3(-.11f,-.06f,-.02f);def.rightGrip=new Vector3(.11f,-.06f,-.02f);
        return def;
    }
    static GameObject PaperModel(string id,Texture2D atlas)
    {
        string path=Folder+"/Models/"+id+".prefab";
        var go=new GameObject(id+"_正反独立纸面");
        for(int side=0;side<2;side++)
        {
            var part=new GameObject(side==0?"正面":"背面",typeof(MeshFilter),typeof(MeshRenderer));part.transform.SetParent(go.transform,false);
            Mesh mesh=new Mesh();float z=side==0?-.0006f:.0006f;
            mesh.vertices=new[]{new Vector3(-.105f,-.065f,z),new Vector3(.105f,-.065f,z),new Vector3(.105f,.065f,z),new Vector3(-.105f,.065f,z)};
            mesh.uv=side==0?new[]{new Vector2(0,.5f),new Vector2(1,.5f),new Vector2(1,1),new Vector2(0,1)}:new[]{new Vector2(1,0),new Vector2(0,0),new Vector2(0,.5f),new Vector2(1,.5f)};
            mesh.triangles=side==0?new[]{0,2,1,0,3,2}:new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,Folder+"/Meshes/"+id+"_"+side+".asset");part.GetComponent<MeshFilter>().sharedMesh=mesh;
            var mat=MakeMaterial("纸面_"+id,Color.white);mat.SetTexture("_BaseMap",atlas);mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.5f);mat.SetFloat("_Smoothness",.08f);mat.EnableKeyword("_ALPHATEST_ON");EditorUtility.SetDirty(mat);
            part.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
        var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);Object.DestroyImmediate(go);return prefab;
    }
    static Transform Point(string name, Vector3 position, Quaternion rotation)
    {
        var p = new GameObject(name).transform; p.SetParent(content, false); p.SetPositionAndRotation(position, rotation); return p;
    }
    static Vector3 Floor(Vector3 point, Scene scene)
    {
        Physics.SyncTransforms();
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(point.x,5,point.z), Vector3.down, 8, ~0, QueryTriggerInteraction.Ignore);
        var floor = hits.Where(h => h.collider.gameObject.scene == scene && h.normal.y > .7f && h.point.y < 1.1f)
            .OrderByDescending(h => h.point.y).FirstOrDefault();
        return new Vector3(point.x, floor.collider == null ? 0 : floor.point.y + .03f, point.z);
    }
    static Material MakeMaterial(string name, Color color)
    {
        string p = Folder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color = color; AssetDatabase.CreateAsset(m,p); }
        return m;
    }
    static GameObject Visual(string name, Vector3 position, Vector3 size, Material mat, PrimitiveType shape = PrimitiveType.Cube)
    {
        var go = GameObject.CreatePrimitive(shape); go.name = name; go.transform.SetParent(content, false);
        go.transform.position = position; go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }
    static KZChapter02Evidence Add(string id, string title, Transform anchor, Vector3 offset, Vector3 size, Material mat, float reach) =>
        AddAt(id,title,anchor.TransformPoint(offset),size,mat,reach);
    static KZChapter02Evidence AddAt(string id, string title, Vector3 position, Vector3 size, Material mat, float reach)
    {
        var go = Visual("交互碰撞箱_" + title,position,size,mat);
        var item = go.AddComponent<KZInteractable>(); item.action = KZActionKind.ChapterTwo;
        item.displayName = title; item.interactionDistance = reach; item.interactionCollider = go.GetComponent<Collider>();
        var e = go.AddComponent<KZChapter02Evidence>(); e.evidenceId = id; e.director = director;
        return e;
    }
    static void BuildActors(Transform argument, Transform east)
    {
        var root = new GameObject("1992残响演员_临时演出占位").transform; root.SetParent(content,false);
        var actors = root.gameObject.AddComponent<KZChapter02Echo>(); director.actors = actors;
        actors.argumentOrigin=argument; actors.eastOrigin=east;
        actors.shen = Actor("沈芸_演出占位",root,blue,out Transform wrist); actors.shenWrist=wrist;
        actors.xu=Actor("许承山_演出占位",root,wood,out Transform hand); actors.xuHand=hand;
        var bag=Visual("布包_演出占位",Vector3.zero,new Vector3(.26f,.2f,.16f),wood);
        Object.DestroyImmediate(bag.GetComponent<Collider>()); bag.transform.SetParent(root); actors.bag=bag.transform;
        var light = new GameObject("1992局部灯光").AddComponent<Light>(); light.transform.SetParent(content);
        light.type=LightType.Point; light.range=5.5f; light.color=new Color(1,.65f,.38f); light.intensity=1.4f; light.enabled=false; director.echoLight=light;
        var smoke = new GameObject("东门局部烟气_非火灾模拟").AddComponent<ParticleSystem>(); smoke.transform.SetParent(content);
        smoke.transform.position=east.position+Vector3.up*.2f; smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=smoke.main;main.playOnAwake=false;main.startSize=.55f;main.startSpeed=.25f;main.startLifetime=2;main.startColor=new Color(.5f,.48f,.45f,.25f);main.maxParticles=40;
        var emission=smoke.emission;emission.rateOverTime=8;
        var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if(shader!=null)
        {
            var mat=new Material(shader);
            mat.SetFloat("_Surface",1);mat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);mat.SetFloat("_ZWrite",0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.renderQueue=3000;
            AssetDatabase.CreateAsset(mat,Folder+"/局部烟气.mat");smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
        }
        else smoke.GetComponent<ParticleSystemRenderer>().enabled=false;
        director.smoke=smoke; director.echoAudio=content.gameObject.AddComponent<AudioSource>();director.echoAudio.playOnAwake=false;
        director.echoAudio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/KongZuo/Audio/Placeholder/ambience_1992.wav");
        director.echoAudio.volume=.23f;
        root.gameObject.SetActive(false);
    }
    static Transform Actor(string name,Transform parent,Material mat,out Transform hand)
    {
        var actor=new GameObject(name).transform;actor.SetParent(parent,false);
        var body=Visual("身体",Vector3.zero,new Vector3(.45f,.65f,.35f),mat,PrimitiveType.Capsule);Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(actor,false);body.transform.localPosition=new Vector3(0,.95f,0);
        var head=Visual("头部",Vector3.zero,Vector3.one*.25f,mat,PrimitiveType.Sphere);Object.DestroyImmediate(head.GetComponent<Collider>());
        head.transform.SetParent(actor,false);head.transform.localPosition=new Vector3(0,1.7f,0);
        var wrist=Visual("手腕动作占位",Vector3.zero,Vector3.one*.11f,mat,PrimitiveType.Sphere);Object.DestroyImmediate(wrist.GetComponent<Collider>());
        wrist.transform.SetParent(actor,false);wrist.transform.localPosition=new Vector3(.32f,1.05f,0);hand=wrist.transform;
        return actor;
    }
    static void OpenRoomDoor(Scene scene,Transform room,string title,StringBuilder report)
    {
        // Copy only triangles of this visible door leaf; all asset GUIDs and other building triangles remain.
        Bounds region=new Bounds(room.position+new Vector3(0,1.3f,-.71f),new Vector3(1.30f,2.6f,.36f));
        var hinge=Point(title+"门_已打开",new Vector3(room.position.x-.625f,room.position.y,room.position.z-.622f),Quaternion.identity);
        int visuals=0,colliders=0;
        foreach(var filter in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshFilter>(true)).ToArray())
        {
            if(filter.transform.IsChildOf(content)||filter.sharedMesh==null)continue;
            string source=AssetDatabase.GetAssetPath(filter.sharedMesh);
            if(!source.Contains("05_Backstage__")&&!source.Contains("MakeupDoor_"))continue;
            if(!Split(filter.sharedMesh,filter.transform,region,out Mesh remain,out Mesh leaf))continue;
            filter.sharedMesh=Store(remain,title+"_"+filter.GetInstanceID()+"_门洞");
            var go=new GameObject(title+"门板_真实模型",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);go.transform.localScale=filter.transform.lossyScale;go.transform.SetParent(hinge,true);
            go.GetComponent<MeshFilter>().sharedMesh=Store(leaf,title+"_"+filter.GetInstanceID()+"_门板");
            go.GetComponent<MeshRenderer>().sharedMaterials=filter.GetComponent<MeshRenderer>().sharedMaterials;
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);visuals++;
        }
        foreach(var col in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshCollider>(true)).ToArray())
        {
            if(col.transform.IsChildOf(content)||col.sharedMesh==null)continue;
            string collisionSource=AssetDatabase.GetAssetPath(col.sharedMesh);
            if(!collisionSource.Contains("Collision")&&!collisionSource.Contains("MakeupDoor_"))continue;
            if(!Split(col.sharedMesh,col.transform,region,out Mesh remain,out Mesh leaf))continue;
            col.sharedMesh=Store(remain,title+"_"+col.GetInstanceID()+"_门洞碰撞");Object.DestroyImmediate(leaf);
            PrefabUtility.RecordPrefabInstancePropertyModifications(col);colliders++;
        }
        hinge.rotation=Quaternion.Euler(0,170,0);
        report.AppendLine(title+"局部门洞：visual="+visuals+",collision="+colliders+"（已开门时可以为0）");
    }
    static bool Split(Mesh source,Transform space,Bounds region,out Mesh remain,out Mesh leaf)
    {
        remain=leaf=null;
        Vector3[] vertices=source.vertices;var inside=vertices.Select(v=>region.Contains(space.TransformPoint(v))).ToArray();
        var keep=new List<int>[source.subMeshCount];var moved=new List<int>[source.subMeshCount];int selected=0;
        for(int sub=0;sub<source.subMeshCount;sub++)
        {
            keep[sub]=new List<int>();moved[sub]=new List<int>();int[] tri=source.GetTriangles(sub);
            for(int i=0;i<tri.Length;i+=3)
            {
                bool yes=inside[tri[i]]&&inside[tri[i+1]]&&inside[tri[i+2]];
                var list=yes?moved[sub]:keep[sub];list.Add(tri[i]);list.Add(tri[i+1]);list.Add(tri[i+2]);if(yes)selected++;
            }
        }
        if(selected==0)return false;
        remain=Object.Instantiate(source);leaf=Object.Instantiate(source);
        for(int s=0;s<source.subMeshCount;s++){remain.SetTriangles(keep[s],s);leaf.SetTriangles(moved[s],s);}remain.RecalculateBounds();leaf.RecalculateBounds();return true;
    }
    static Mesh Store(Mesh mesh,string name)
    { mesh.name=name;AssetDatabase.CreateAsset(mesh,Folder+"/Meshes/"+name+".asset");return mesh; }

    public static void ConfigureAudio(Scene scene)
    {
        if(!AssetDatabase.IsValidFolder(Folder+"/Audio"))AssetDatabase.CreateFolder(Folder,"Audio");
        var feedback=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<KZAudioFeedback>(true)).FirstOrDefault();
        if(feedback==null){var host=new GameObject("章节音效_复用公共系统");SceneManager.MoveGameObjectToScene(host,scene);feedback=host.AddComponent<KZAudioFeedback>();}
        var fields=new SerializedObject(feedback);
        fields.FindProperty("ambienceLoop").objectReferenceValue=Wave("临时2004底噪",2,0);
        fields.FindProperty("door").objectReferenceValue=Wave("临时门闩",.3f,1);
        fields.FindProperty("key").objectReferenceValue=Wave("临时门闩",.3f,1);
        fields.FindProperty("paper").objectReferenceValue=Wave("临时翻纸",.22f,2);
        fields.FindProperty("gong").objectReferenceValue=Wave("临时低锣",1.2f,3);
        fields.FindProperty("puzzleSuccess").objectReferenceValue=Wave("临时记录提示",.35f,4);
        fields.FindProperty("ambienceVolume").floatValue=.16f;
        fields.ApplyModifiedPropertiesWithoutUndo();
        var c2=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<KZChapter02Director>(true)).FirstOrDefault();
        if(c2!=null&&c2.echoAudio!=null)c2.echoAudio.clip=Wave("临时1992底噪",2,0);
    }
    public static void EnsureLockDetails(Scene scene)
    {
        var c2=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<KZChapter02Director>(true)).FirstOrDefault();
        if(c2==null||c2.eastLock==null||c2.eastLock.transform.Find("门锁旧划痕_现实占位")!=null)return;
        var parent=new GameObject("门锁旧划痕_现实占位").transform;parent.SetParent(c2.eastLock.transform,false);
        var material=MakeMaterial("锁座旧划痕",new Color(.53f,.45f,.33f));
        for(int i=0;i<3;i++)
        {
            var scratch=GameObject.CreatePrimitive(PrimitiveType.Cube);scratch.name="旧擦痕_"+(i+1);
            Object.DestroyImmediate(scratch.GetComponent<Collider>());
            scratch.transform.position=c2.eastLock.transform.position+new Vector3(-.058f,(i-1)*.045f,0);
            scratch.transform.rotation=Quaternion.Euler(i==1?15:-9,0,0);
            scratch.transform.localScale=new Vector3(.008f,.006f,.17f-i*.02f);
            scratch.transform.SetParent(parent,true);
            scratch.GetComponent<Renderer>().sharedMaterial=material;
        }
    }
    static AudioClip Wave(string name,float seconds,int kind)
    {
        string path=Folder+"/Audio/"+name+".wav";
        if(!File.Exists(path))
        {
            const int rate=22050;int count=(int)(seconds*rate);var random=new System.Random(24+kind);
            using(var writer=new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);
                writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(count*2);
                for(int i=0;i<count;i++)
                {
                    float t=i/(float)rate;double noise=random.NextDouble()*2-1;
                    double signal=kind==0?.045*Math.Sin(t*Math.PI*2*55)+noise*.012:
                        kind==1?(.45*noise+.35*Math.Sin(t*Math.PI*2*420))*Math.Exp(-t*26):
                        kind==2?noise*.25*Math.Sin(Math.PI*t/seconds):
                        kind==3?(.28*Math.Sin(t*Math.PI*2*110)+.12*Math.Sin(t*Math.PI*2*294))*Math.Exp(-t*4):
                        .14*Math.Sin(t*Math.PI*2*660)*Math.Sin(Math.PI*t/seconds);
                    writer.Write((short)(Math.Max(-1,Math.Min(1,signal))*short.MaxValue));
                }
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    static KZChapter02Data CreateData()
    {
        var existing=AssetDatabase.LoadAssetAtPath<KZChapter02Data>(DataPath);if(existing!=null)return existing;
        var data=ScriptableObject.CreateInstance<KZChapter02Data>();
        data.documents=new[]{
            Doc("maintenance","2004年临时维修钥匙","左侧台","工具箱里有一把钥匙，钥匙头缠着施工胶带。\n\n这是2004年普通后台门的维修钥匙，与周明生1992年的遗物铜钥匙串不同。",KZChapter02Flags.Key),
            Doc("roster","演员排班表","化妆间门旁","沈芸、顾兰等姓名留在排班表上。仅凭名单，还不能确认上一章女子的身份。","C2.V1.ROSTER"),
            Doc("portrait","沈芸剧照","化妆间镜框","旧剧照里，衣袖有清晰的靛蓝滚边，与第一章残响中的女子相符。",KZChapter02Flags.Portrait,"沈芸／长明戏班／1992",true),
            Doc("friend","沈芸顾兰生活合照","化妆间镜框","两人在日常生活中合影。翻到背面核对留下的文字。",KZChapter02Flags.Friend,"阿兰，明年一起去看看真正的江。\n\n另一种笔迹：说话算话。",true),
            Doc("life","眉笔盒、账页与地图杂志","化妆台","盒盖内写着：借笔先问我。\n\n零散伙食账与折有江州地图的杂志，留下日常生活痕迹。","C2.V1.LIFE"),
            Doc("hint","抽屉便签","化妆台","那本旧节目册别扔，凭证在里面。","C2.V1.BOOK_HINT"),
            Doc("program","旧节目册","主墙镜背后浅槽","旧节目册。可自由翻到封底，检查翘起的内衬。",KZChapter02Flags.Program,"封底比别处厚，内衬边角翘起，露出一截纸。先点击封底放大镜，再按住内衬右下角，向左上拖开夹层。"),
            Doc("voucher","购票凭证","节目册封底口袋","",KZChapter02Flags.Voucher),
            Doc("letter","未寄出的信","化妆台右侧桌角","承山说外面不见得好，我知道。可是好不好，总该我自己看看。",KZChapter02Flags.Letter),
            Doc("xuNote","许承山纸条","服装间旧工作服内袋","芸：换幕的时候你从化妆间把包拿过来，我先去把东西放好。十一点，后门碰头，我们一道去车站。——承山。",KZChapter02Flags.Xu),
            Doc("label","旧戏箱登记标签","服装间靠墙戏箱","地下道具仓／旧铁锁戏箱／保管钥匙：周明生。\n\n这是移放在服装间的对照样式箱，目前不能开箱。标签描述原属地点，不指引进入B1。",KZChapter02Flags.Label),
            Doc("gu","顾兰空纸套与唱段草稿","服装间戏衣夹层","先放我这儿，别生气。\n\n人走，戏可以接着唱。\n\n那我呢？\n\n这里只记录原文，无法据此判断谁藏了票。","C2.V1.GU"),
            Doc("brief","旧调查简报","化妆台左下抽屉","失踪后去向不明，据其离镇意愿推测或已离开。\n\n这是推测，不是已经登车的记录。","C2.V1.BRIEF"),
            Doc("route","工作路线图","通廊东段","东侧工作门 → 外巷。\n\n地下楼梯封闭。东门独立通向楼外，不是地下通道入口。","C2.V1.ROUTE")
        };
        data.Find("program").flag="C2.B2.PROGRAM_FRONT_READ";
        data.Find("maintenance").flag="C2.B2.MAINT_KEY_INSPECTED";
        data.argument=new[]{
            Beat("1992 · 临时演出","[旧红线轻颤，2004年的环境声音渐远]",3,KZChapter02Motion.Cut),
            Beat("","沈芸整理布包。",5,KZChapter02Motion.Pack),
            Beat("许承山","你不能现在走。",5,KZChapter02Motion.Enter,"Xu_01_CannotLeave.wav"),
            Beat("沈芸","我知道。",1.1f,KZChapter02Motion.HoldPose,"Shen_01_IKnow.mp3"),
            Beat("沈芸","你不是说会和我一起吗？",3,KZChapter02Motion.Pack,"Shen_02_Together.mp3"),
            Beat("许承山","我知道。可外面还有人，再等一会儿。",4,KZChapter02Motion.Approach,"Xu_02_Wait.wav"),
            Beat("沈芸","你是不是也觉得，我不该走？",6,KZChapter02Motion.Pack,"Shen_03_ShouldNotGo.mp3"),
            Beat("许承山","我不是那个意思。",2,KZChapter02Motion.GrabWrist,"Xu_03_NotWhatIMeant.wav"),
            Beat("沈芸","那就放开！你不能替我决定。",4,KZChapter02Motion.PullAway,"Shen_04_LetGo.mp3"),
            Beat("","许承山挡在门口，残响在后续行为显现前中断。",4,KZChapter02Motion.BlockDoor),
            Beat("林砚","“不能现在走”，是指不能离开小镇，还是别的事？",5,KZChapter02Motion.Cut,"Assets/KongZuo/Audio/Resources/KZVoice/31.mp3")
        };
        data.eastDoor=new[]{
            Beat("1992 · 约20:15","烟气和混乱声中，沈芸由通廊西侧冲向东门。",6,KZChapter02Motion.RunToDoor),
            Beat("沈芸","开门！",5,KZChapter02Motion.TurnLatch,"Shen_05_OpenDoor.mp3"),
            Beat("沈芸","有人吗？开门啊！",7,KZChapter02Motion.Knock,"Shen_06_Anyone.mp3"),
            Beat("1992 · 临时演出","门没有打开。残响在此中断。",4,KZChapter02Motion.Cut),
            Beat("","残响突然中断。",2,KZChapter02Motion.Cut)
        };
        AssetDatabase.CreateAsset(data,DataPath);return data;
    }
    static KZChapter02Document Doc(string id,string title,string location,string front,string flag,string back="",bool requireBack=false) =>
        new KZChapter02Document{id=id,title=title,location=location,front=front,back=back,requiresBack=requireBack,flag=flag};
    static KZChapter02Beat Beat(string speaker,string text,float seconds,KZChapter02Motion motion,string recording=null) =>
        new KZChapter02Beat{speaker=speaker,subtitle=text,seconds=seconds,motion=motion,
            audio=recording==null?null:AssetDatabase.LoadAssetAtPath<AudioClip>(recording.StartsWith("Assets/") ? recording : Folder+"/Voice/"+recording)};
}
#endif
