#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class KZHandsSetup
{
    public static void InstallThenPlay(){Install();KZHandsPlayTests.CommandLine();}
    public const string Root="Assets/KongZuo/GlobalInteraction";
    const string Resources="Assets/KongZuo/Resources/KZHands";
    static readonly string[] Scenes={KZSceneNames.ProloguePath,KZSceneNames.ChapterOnePath};
    static void Folder(string path)
    {
        if(AssetDatabase.IsValidFolder(path))return;
        string parent=Path.GetDirectoryName(path).Replace('\\','/');Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
    }
    static bool Supported(KZActionKind action)=>new[]{KZActionKind.Worksheet,KZActionKind.Register,KZActionKind.Program,
        KZActionKind.Ritual,KZActionKind.OldPhoto,KZActionKind.Ticket,KZActionKind.SeatRecord,KZActionKind.WorkRecord}.Contains(action);
    static string Id(KZActionKind action)
    {
        switch(action)
        {
            case KZActionKind.OldPhoto:return "evidence.oldphoto";
            case KZActionKind.Program:return "evidence.program";
            default:return "evidence."+action.ToString().ToLowerInvariant();
        }
    }
    public static string LogPath=>Path.GetFullPath("Logs/GlobalInteraction");
    [MenuItem("Tools/空座/全局手持/安装手臂与物品适配")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("请先退出播放。");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)
            throw new Exception("有未保存场景，请先保存。安装不会丢弃已有编辑。");
        Folder(Root);Folder(Root+"/Models");Folder(Root+"/Items");Folder(Root+"/Animation");Folder(Resources);
        Directory.CreateDirectory(LogPath);
        var previous=EditorSceneManager.GetSceneManagerSetup();
        var report=new StringBuilder("Global hands and inventory installation\n");
        var catalog=AssetDatabase.LoadAssetAtPath<KZItemCatalog>(Resources+"/全局物品目录.asset");
        if(catalog==null){catalog=ScriptableObject.CreateInstance<KZItemCatalog>();AssetDatabase.CreateAsset(catalog,Resources+"/全局物品目录.asset");}
        var defs=catalog.items.Where(x=>x!=null).ToList();
        var rig=CreateRig();
        try
        {
            foreach(var path in Scenes)
            {
                var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                catalog=AssetDatabase.LoadAssetAtPath<KZItemCatalog>(Resources+"/全局物品目录.asset");
                rig=AssetDatabase.LoadAssetAtPath<GameObject>(Resources+"/第一人称临时骨骼手臂.prefab");
                var player=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<KZFirstPersonPlayer>(true)).Single();
                var camera=player.GetComponentInChildren<Camera>(true);
                var driver=player.GetComponent<KZHandInteraction>()??player.gameObject.AddComponent<KZHandInteraction>();
                var hands=player.GetComponentInChildren<KZFirstPersonHands>(true);
                if(hands==null)hands=((GameObject)PrefabUtility.InstantiatePrefab(rig,camera.transform)).GetComponent<KZFirstPersonHands>();
                hands.transform.localPosition=Vector3.zero;hands.transform.localRotation=Quaternion.identity;
                hands.Show(false);
                driver.view=camera;driver.hands=hands;driver.catalog=catalog;
                if(player.GetComponent<KZInventoryUI>()==null)player.gameObject.AddComponent<KZInventoryUI>();
                // Explicit profiles; the story actor and historical key never become collectible inventory.
                var items=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<KZInteractable>(true)).ToArray();
                foreach(var item in items)
                {
                    if(!Supported(item.action))continue;
                    var definition=defs.FirstOrDefault(d=>d!=null&&d.id==Id(item.action)) ??
                        AssetDatabase.LoadAssetAtPath<KZItemDefinition>(Root+"/Items/"+item.action+".asset");
                    if(definition!=null&&!defs.Contains(definition))defs.Add(definition);
                    var external=item.transform.Find("ExternalModel");
                    Transform visual=external!=null?external:item.transform;
                    if(definition==null)
                    {
                        definition=ScriptableObject.CreateInstance<KZItemDefinition>();
                        definition.id=Id(item.action);definition.title=item.DisplayName;
                        definition.frontText=item.body;
                        definition.category=item.action==KZActionKind.OldPhoto?KZItemCategory.Photograph:KZItemCategory.Evidence;
                        definition.grip=item.action==KZActionKind.OldPhoto||item.action==KZActionKind.Ticket?KZGripStyle.LeftPinch:KZGripStyle.TwoHands;
                        definition.disposition=new[]{KZActionKind.Program,KZActionKind.Ritual,KZActionKind.OldPhoto,KZActionKind.Ticket,KZActionKind.WorkRecord}.Contains(item.action)?
                            KZItemDisposition.Collect:KZItemDisposition.ReturnToScene;
                        definition.inspectPosition=new Vector3(-.14f,-.08f,.48f);
                        definition.longestSide=item.action==KZActionKind.Ticket?.20f:.28f;
                        definition.inspectEuler=new Vector3(65,0,0);
                        definition.leftGrip=new Vector3(-definition.longestSide*.34f,-definition.longestSide*.28f,-.025f);
                        definition.rightGrip=new Vector3(definition.longestSide*.34f,-definition.longestSide*.28f,-.025f);
                        definition.leftHandEuler=new Vector3(0,0,-12);definition.rightHandEuler=new Vector3(0,0,12);
                        AssetDatabase.CreateAsset(definition,Root+"/Items/"+item.action+".asset");defs.Add(definition);
                        definition.inspectionModel=VisualPrefab(visual,item.action.ToString(),external!=null);
                        EditorUtility.SetDirty(definition);
                    }
                    var pickup=item.GetComponent<KZPickupItem>()??item.gameObject.AddComponent<KZPickupItem>();
                    if(Mathf.Approximately(definition.leftGrip.y,-.012f))
                    {
                        definition.leftGrip=new Vector3(-definition.longestSide*.34f,-definition.longestSide*.28f,-.025f);
                        definition.rightGrip=new Vector3(definition.longestSide*.34f,-definition.longestSide*.28f,-.025f);
                        EditorUtility.SetDirty(definition);
                    }
                    pickup.definition=definition;pickup.visualRoot=visual;pickup.interaction=item;
                    // Preserve collider transforms and references; only root name already Chinese.
                    report.AppendLine(scene.name+" | "+item.DisplayName+" | "+definition.disposition+" | "+definition.grip+" | "+AssetDatabase.GetAssetPath(definition.inspectionModel));
                    foreach(var col in item.GetComponentsInChildren<Collider>(true))
                        if(col.enabled)report.AppendLine("  collider "+col.GetType().Name+" "+col.bounds);
                }
                var photo=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<KZPhotoAlignmentPuzzle>(true)).FirstOrDefault();
                if(photo!=null){photo.requiredHoldSeconds=1.5f;photo.maxAngleDegrees=2;photo.maxViewDistance=.6f;photo.maxViewportError=.012f;photo.maxHeightDifference=.18f;}
                catalog.items=defs.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            // Functional keys can be configured with a right-hand ring grip; not added to reality inventory.
            if(!defs.Any(x=>x.id=="tool.maintenance-key"))
            {
                var key=ScriptableObject.CreateInstance<KZItemDefinition>();key.id="tool.maintenance-key";key.title="临时维修钥匙（适配模板）";
                key.category=KZItemCategory.Key;key.grip=KZGripStyle.RightRing;key.disposition=KZItemDisposition.Collect;key.longestSide=.12f;
                key.inspectionModel=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KongZuo/Art/Art01/Prefabs/Keyring.prefab");
                key.inspectPosition=new Vector3(-.08f,-.08f,.44f);key.inspectEuler=new Vector3(15,0,0);
                key.rightGrip=new Vector3(0,.04f,0);key.frontText="功能钥匙适配模板；需要关卡明确放置和绑定用途。不得将历史铜钥匙作为现实拾取物。";
                AssetDatabase.CreateAsset(key,Root+"/Items/MaintenanceKeyTemplate.asset");defs.Add(key);
            }
            catalog=AssetDatabase.LoadAssetAtPath<KZItemCatalog>(Resources+"/全局物品目录.asset");
            catalog.items=defs.Where(x=>x!=null).ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            report.AppendLine("INSTALL_PASS");File.WriteAllText(LogPath+"/installation.txt",report.ToString());
        }
        finally
        {
            var valid=previous.Where(x=>!string.IsNullOrWhiteSpace(x.path)).ToArray();
            if(valid.Length>0)EditorSceneManager.RestoreSceneManagerSetup(valid);
            else EditorSceneManager.OpenScene(KZSceneNames.BootstrapPath);
        }
        Debug.Log("KZ_HANDS_INSTALL_PASS");
    }
    static GameObject VisualPrefab(Transform source,string name,bool overrideHidden)
    {
        string destination=Root+"/Models/"+name+".prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(destination);if(existing!=null)return existing;
        var holder=new GameObject(name+"_检视外观");
        try
        {
            foreach(var renderer in source.GetComponentsInChildren<Renderer>(true))
            {
                if(!overrideHidden&&!renderer.enabled)continue;
                var mesh=renderer.GetComponent<MeshFilter>();if(mesh==null||mesh.sharedMesh==null)continue;
                var child=new GameObject(renderer.name,typeof(MeshFilter),typeof(MeshRenderer));
                child.transform.SetParent(holder.transform,false);
                child.transform.localPosition=source.InverseTransformPoint(renderer.transform.position);
                child.transform.localRotation=Quaternion.Inverse(source.rotation)*renderer.transform.rotation;
                var scale=renderer.transform.lossyScale;var root=source.lossyScale;
                child.transform.localScale=new Vector3(scale.x/root.x,scale.y/root.y,scale.z/root.z);
                child.GetComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
                child.GetComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;
            }
            if(holder.transform.childCount==0)throw new Exception("没有实际网格："+source.name);
            return PrefabUtility.SaveAsPrefabAsset(holder,destination);
        }
        finally{Object.DestroyImmediate(holder);}
    }
    static Material Material(string name,Color color)
    {
        string path=Root+"/Models/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;m.SetFloat("_Smoothness",.18f);AssetDatabase.CreateAsset(m,path);}
        return m;
    }
    static GameObject CreateRig()
    {
        string target=Resources+"/第一人称临时骨骼手臂.prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(target);
        if(existing!=null&&existing.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh.subMeshCount==2)return existing;
        var host=new GameObject("第一人称临时骨骼手臂_待正式美术替换");
        var rig=host.AddComponent<KZFirstPersonHands>();
        try
        {
            var sleeve=Material("临时袖口",new Color(.16f,.18f,.19f));
            var skin=Material("临时皮肤",new Color(.58f,.40f,.29f));
            var left=Arm(host.transform,-1,sleeve,skin);var right=Arm(host.transform,1,sleeve,skin);
            rig.leftUpper=left[0];rig.leftForearm=left[1];rig.leftHand=left[2];
            rig.rightUpper=right[0];rig.rightForearm=right[1];rig.rightHand=right[2];
            rig.leftFingers=left.Skip(3).ToArray();rig.rightFingers=right.Skip(3).ToArray();
            rig.leftTarget=new GameObject("左手IK目标").transform;rig.leftTarget.SetParent(host.transform,false);
            rig.rightTarget=new GameObject("右手IK目标").transform;rig.rightTarget.SetParent(host.transform,false);
            rig.skins=host.GetComponentsInChildren<SkinnedMeshRenderer>();
            rig.animator=host.AddComponent<Animator>();
            rig.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            rig.animator.runtimeAnimatorController=Controller();
            return PrefabUtility.SaveAsPrefabAsset(host,target);
        }
        finally{Object.DestroyImmediate(host);}
    }
    static AnimatorController Controller()
    {
        string path=Root+"/Animation/全局手部动作.controller";
        var found=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);if(found!=null)return found;
        var controller=AnimatorController.CreateAnimatorControllerAtPath(path);
        string[] names={"Idle","Reach","Grasp","Lift","Inspect","Stow","Return"};
        float[] first={0,0,.05f,.6f,.6f,.6f,.6f},last={0,.05f,.65f,.65f,.65f,.45f,0};
        for(int i=0;i<names.Length;i++)
        {
            var clip=new AnimationClip{name=names[i],frameRate=60};
            var curve=AnimationCurve.EaseInOut(0,first[i],i==2?.18f:.5f,last[i]);
            clip.SetCurve("",typeof(KZFirstPersonHands),"curl",curve);
            string cp=Root+"/Animation/"+names[i]+".anim";AssetDatabase.CreateAsset(clip,cp);
            var state=controller.layers[0].stateMachine.AddState(names[i]);state.motion=clip;
            if(i==0)controller.layers[0].stateMachine.defaultState=state;
        }
        return controller;
    }
    static Transform[] Arm(Transform host,int side,Material sleeve,Material skin)
    {
        var bones=new List<Transform>();
        Transform Bone(string n,Transform parent,Vector3 p)
        {var t=new GameObject(n).transform;t.SetParent(parent,false);t.localPosition=p;bones.Add(t);return t;}
        var upper=Bone((side<0?"左":"右")+"上臂",host,new Vector3(side*.24f,-.30f,.02f));
        var fore=Bone("前臂",upper,new Vector3(side*.06f,-.08f,.28f));
        var hand=Bone("手掌",fore,new Vector3(-side*.02f,.03f,.27f));
        for(int i=0;i<5;i++)
        {
            float x=(i-2)*.018f;
            var b0=Bone(i==0?"拇指根":"手指"+i+"_根",hand,i==0?new Vector3(side*.044f,0,.018f):new Vector3(x,0,.072f));
            if(i==0)b0.localRotation=Quaternion.Euler(0,side*45,-side*15);
            var b1=Bone("中节",b0,new Vector3(0,0,i==0?.024f:.03f));
            Bone("末节",b1,new Vector3(0,0,.023f));
        }
        var vertices=new List<Vector3>();var weights=new List<BoneWeight>();var triangles=new List<int>();var uv=new List<Vector2>();
        // A continuous skinned hierarchy with palm volume and three joints per finger.
        void Tube(int bone,Vector3 start,Vector3 end,float r0,float r1)
        {
            const int sides=12;int offset=vertices.Count;
            Vector3 d=(end-start).normalized,n=Vector3.Cross(d,Vector3.up).normalized;if(n.sqrMagnitude<.1f)n=Vector3.right;
            Vector3 bin=Vector3.Cross(d,n);
            for(int row=0;row<2;row++)for(int j=0;j<sides;j++)
            {
                float angle=j*Mathf.PI*2/sides;var local=(row==0?start:end)+(n*Mathf.Cos(angle)+bin*Mathf.Sin(angle))*(row==0?r0:r1);
                vertices.Add(host.InverseTransformPoint(bones[bone].TransformPoint(local)));weights.Add(new BoneWeight{boneIndex0=bone,weight0=1});uv.Add(new Vector2(j/(float)sides,row));
            }
            for(int j=0;j<sides;j++){int k=(j+1)%sides;triangles.AddRange(new[]{offset+j,offset+k,offset+sides+j,offset+k,offset+sides+k,offset+sides+j});}
            for(int j=1;j<sides-1;j++){triangles.AddRange(new[]{offset,offset+j+1,offset+j,offset+sides,offset+sides+j,offset+sides+j+1});}
        }
        Tube(0,Vector3.zero,fore.localPosition,.057f,.046f);
        Tube(1,Vector3.zero,hand.localPosition,.045f,.029f);
        int sleeveIndices=triangles.Count;
        // Palm is a rounded elliptical volume instead of a flat hand sprite.
        int palmStart=vertices.Count;
        const int ps=16;
        for(int row=0;row<3;row++)for(int j=0;j<ps;j++)
        {
            float angle=j*Mathf.PI*2/ps,width=row==1?.047f:.035f;
            Vector3 v=new Vector3(Mathf.Cos(angle)*width,Mathf.Sin(angle)*.018f,row*.04f);
            vertices.Add(host.InverseTransformPoint(hand.TransformPoint(v)));weights.Add(new BoneWeight{boneIndex0=2,weight0=1});uv.Add(new Vector2(j/(float)ps,row*.5f));
        }
        for(int r=0;r<2;r++)for(int j=0;j<ps;j++){int k=(j+1)%ps,o=palmStart+r*ps;triangles.AddRange(new[]{o+j,o+k,o+ps+j,o+k,o+ps+k,o+ps+j});}
        for(int i=3;i<bones.Count;i++)
        {
            bool last=(i-3)%3==2;float length=last?.020f:bones[i+1].localPosition.z;
            Tube(i,Vector3.zero,new Vector3(0,0,length),.0105f,last?.007f:.009f);
        }
        var mesh=new Mesh{name=(side<0?"左":"右")+"临时骨骼手臂"};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.boneWeights=weights.ToArray();mesh.subMeshCount=2;
        mesh.SetTriangles(triangles.Take(sleeveIndices).ToArray(),0);mesh.SetTriangles(triangles.Skip(sleeveIndices).ToArray(),1);
        mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*host.localToWorldMatrix).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
        string mp=Root+"/Models/"+mesh.name+".asset";
        var stored=AssetDatabase.LoadAssetAtPath<Mesh>(mp);
        if(stored==null)AssetDatabase.CreateAsset(mesh,mp);
        else {EditorUtility.CopySerialized(mesh,stored);Object.DestroyImmediate(mesh);mesh=stored;EditorUtility.SetDirty(stored);}
        var renderer=new GameObject(mesh.name+"_蒙皮").AddComponent<SkinnedMeshRenderer>();renderer.transform.SetParent(host,false);
        renderer.sharedMesh=mesh;renderer.bones=bones.ToArray();renderer.rootBone=upper;renderer.sharedMaterials=new[]{sleeve,skin};renderer.updateWhenOffscreen=true;
        renderer.localBounds=new Bounds(Vector3.zero,Vector3.one*8);renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return bones.ToArray();
    }
}
#endif
