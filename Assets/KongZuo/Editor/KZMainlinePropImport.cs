using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using KongZuo;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class KZMainlinePropImport
{
    const string Art="Assets/KongZuo/Art/MainlineProps/";
    static readonly string[] Paths={ KZSceneNames.ProloguePath, KZSceneNames.ChapterOnePath, KZSceneNames.ChapterTwoPath };
    [Serializable] public class Library { public Entry[] items; }
    [Serializable] public class Entry { public string id,asset,front,back; public Part[] parts; }
    [Serializable] public class Part { public string material; public Vector3[] vertices,normals; public Vector2[] uv; }
    static readonly Dictionary<string,Material> materials=new();
    static readonly Dictionary<string,KZItemDefinition> definitions=new();
    static readonly Dictionary<string,string> scenery=new();
    static void Require(bool pass,string why){ if(!pass)throw new InvalidOperationException(why); }
    static Texture2D Print(string key)
    {
        if(string.IsNullOrEmpty(key))return null;
        var path=Art+"Prints/"+key+".png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(importer.wrapMode!=TextureWrapMode.Clamp || importer.npotScale!=TextureImporterNPOTScale.None)
        {
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.anisoLevel=8;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        Require(tex,path);
        return tex;
    }
    static Material Surface(Part part)
    {
        string key=part.material;
        if(materials.TryGetValue(key,out var mat))return mat;
        string path=Art+key+".mat";
        mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        bool create=!mat;
        if(create)mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.name=key;
        mat.SetFloat("_Smoothness",key=="metal"?.43f:.09f);
        mat.SetFloat("_Metallic",key=="metal"?.7f:0);
        mat.color=key switch {
            "metal"=>new Color(.73f,.54f,.27f), "paper"=>new Color(.82f,.72f,.56f),
            "binding"=>new Color(.45f,.11f,.08f), "leather"=>new Color(.27f,.165f,.12f), _=>Color.white
        };
        if(key.Contains('_'))
        {
            mat.mainTexture=Print(key);
            // A small ink-matched fill keeps marks legible in the dark hand camera.
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap",mat.mainTexture);
            mat.SetColor("_EmissionColor",new Color(.31f,.31f,.31f));
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        }
        if(create)AssetDatabase.CreateAsset(mat,path);
        else EditorUtility.SetDirty(mat);
        materials.Add(key,mat);
        return mat;
    }
    static void ImportItem(Entry e)
    {
        var def=AssetDatabase.LoadAssetAtPath<KZItemDefinition>(e.asset);
        Require(def && def.id==e.id,e.asset);
        var faces=e.parts.Select(Surface).ToArray();
        var front=Print(e.front);
        var back=Print(e.back);
        string path=Art+e.id+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool create=!mesh;
        if(create)mesh=new Mesh();
        mesh.Clear();
        mesh.name=e.id;
        mesh.vertices=e.parts.SelectMany(p=>p.vertices).ToArray();
        mesh.normals=e.parts.SelectMany(p=>p.normals).ToArray();
        mesh.uv=e.parts.SelectMany(p=>p.uv).ToArray();
        mesh.subMeshCount=e.parts.Length;
        int offset=0;
        for(int i=0;i<e.parts.Length;i++){
            int n=e.parts[i].vertices.Length;
            mesh.SetTriangles(Enumerable.Range(offset,n).ToArray(),i);
            offset+=n;
        }
        mesh.RecalculateBounds();
        if(create)AssetDatabase.CreateAsset(mesh,path);
        else EditorUtility.SetDirty(mesh);
        var go=new GameObject(e.id,typeof(MeshFilter),typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials=faces;
        Vector3 size=mesh.bounds.size;
        // Keep the physical print aspect and thin edges. Do not distort the grip/tool assembly.
        if(front && e.id!="c2.life"){
            float ratio=(float)front.width/front.height;
            float width=Mathf.Max(size.x,size.y)*Mathf.Min(1,ratio);
            var v=mesh.vertices;
            float depth=e.id is "evidence.ritual" or "evidence.program" or "c2.program" ? .035f : .009f;
            var scale=new Vector3(width/size.x,width/ratio/size.y,Mathf.Max(size.x,size.y)*depth/size.z);
            var normals=mesh.normals;
            for(int k=0;k<v.Length;k++){
                v[k]=Vector3.Scale(v[k],scale);
                var n=normals[k];
                normals[k]=new Vector3(n.x/scale.x,n.y/scale.y,n.z/scale.z).normalized;
            }
            mesh.vertices=v;mesh.normals=normals;mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }
        mesh.RecalculateTangents();
        def.inspectionModel=PrefabUtility.SaveAsPrefabAsset(go,Art+e.id+".prefab");
        Object.DestroyImmediate(go);
        Require(def.inspectionModel,e.id);
        def.inspectEuler=Vector3.zero;
        def.frontImage=front;
        def.backImage=back;
        def.imageIsAtlas=false;
        EditorUtility.SetDirty(def);
        definitions.Add(e.id,def);
    }

    static IEnumerable<T> All<T>(Scene s) where T:Component =>
        s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true));

    static Transform Replace(string id,Transform old)
    {
        var prefab=definitions[id].inspectionModel;
        if(PrefabUtility.GetCorrespondingObjectFromSource(old.gameObject)==prefab)return old;
        Require(!old.GetComponentsInChildren<Component>(true).Any(c=>!(c is Transform || c is MeshFilter || c is MeshRenderer)),"Non-visual child: "+old.name);
        var bounds=KZHandInteraction.BoundsOf(old.GetComponentsInChildren<Renderer>(true));
        var next=((GameObject)PrefabUtility.InstantiatePrefab(prefab,old.parent)).transform;
        next.name=old.name;
        next.gameObject.SetActive(old.gameObject.activeSelf);
        next.SetSiblingIndex(old.GetSiblingIndex());
        var rotation=id switch{
            "c2.label" or "c2.xuNote" or "c2.hint"=>old.rotation,
            "c2.program"=>Quaternion.Euler(0,90,0),
            "evidence.oldphoto" or "evidence.ritual" or "c2.friend" or "c2.portrait"=>Quaternion.Euler(90,90,0),
            "c2.life"=>Quaternion.Euler(90,180,0),
            _=>Quaternion.Euler(90,0,0)
        };
        next.rotation=rotation;
        var size=prefab.GetComponent<MeshFilter>().sharedMesh.bounds.size;
        float span=id switch{
            "c2.life"=>.32f, "c2.program"=>.19f,
            "c2.portrait"=>.245f, "evidence.program"=>.255f,
            "evidence.workrecord"=>.36f, _=>Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z)
        };
        var unit=next.lossyScale;
        next.localScale=span/Mathf.Max(size.x,size.y)*new Vector3(1/unit.x,1/unit.y,1/unit.z);
        Vector3 center=bounds.center;
        if(id!="c2.program" && id!="c2.hint" && id!="c2.label" && id!="c2.xuNote")
            center.y=bounds.min.y+next.GetComponent<Renderer>().bounds.extents.y+.0015f;
        next.position=center;
        Debug.Log($"KZ_PROP {id} {bounds.center:F4} -> {next.position:F4} span {span}");
        Object.DestroyImmediate(old.gameObject);
        return next;
    }
    public static void Apply()
    {
        Require(Application.isBatchMode,"Use batch mode on a closed project.");
        var lib=JsonUtility.FromJson<Library>(File.ReadAllText("Logs/PropsExport/props.json"));
        Require(lib.items.Length==19,"Incomplete export");
        foreach(var entry in lib.items)ImportItem(entry);
        AssetDatabase.SaveAssets();
        foreach(string path in Paths){
            var s=EditorSceneManager.OpenScene(path);
            var items=All<KZPickupItem>(s).ToArray();
            foreach(var p in items){
                if(path==KZSceneNames.ChapterOnePath)scenery.Add(p.name,p.definition.id);
                p.visualRoot=Replace(p.definition.id,p.visualRoot);
                EditorUtility.SetDirty(p);
            }
            if(path==KZSceneNames.ChapterTwoPath){
                var props=s.GetRootGameObjects().Where(g=>scenery.ContainsKey(g.name)).Select(g=>g.transform.Find("ExternalModel")).Where(t=>t).ToArray();
                Require(props.Length==5,"Chapter two scenery count "+props.Length);
                foreach(var t in props)Replace(scenery[t.parent.name],t);
            }
            Require(EditorSceneManager.SaveScene(s),path);
        }
        Check();
    }
    public static void Check()
    {
        var catalog=Resources.Load<KZItemCatalog>("KZHands/全局物品目录");
        int count=0;
        foreach(var d in catalog.items.Where(d=>d&&d.id!="tool.maintenance-key")){
            var model=d.inspectionModel;
            Require(model&&AssetDatabase.GetAssetPath(model)==Art+d.id+".prefab",d.id);
            var mesh=model.GetComponent<MeshFilter>().sharedMesh;
            var mats=model.GetComponent<Renderer>().sharedMaterials;
            Require(mesh&&mesh.vertexCount>0 && mesh.subMeshCount==mats.Length&&mats.All(m=>m&&m.shader.isSupported),d.id+" mesh/material");
            Require(!model.GetComponentInChildren<Collider>()&&!model.GetComponentInChildren<MonoBehaviour>(),d.id+" triggers");
            if(d.frontImage)Require(mats.Any(m=>m.mainTexture==d.frontImage),d.id+" front");
            if(d.backImage)Require(mats.Any(m=>m.mainTexture==d.backImage),d.id+" back");
            count++;
        }
        Require(count==19,"Catalog "+count);
        int n=0;
        foreach(var path in Paths){
            var s=EditorSceneManager.OpenScene(path);
            foreach(var p in All<KZPickupItem>(s)){
                Require(p.interaction&&p.InteractionCollider&&p.visualRoot&&p.Visuals.Length==1&&p.Visuals[0].enabled,p.name);
                Require(PrefabUtility.GetCorrespondingObjectFromSource(p.visualRoot.gameObject)==p.definition.inspectionModel,p.name+" prefab");
                n++;
            }
        }
        Require(n==15,"Pickups "+n);
        Debug.Log($"KZ_PROP PASS {count} catalog models and {n} scene pickups");
    }
}
