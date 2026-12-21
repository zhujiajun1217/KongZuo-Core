#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class KZBackstageBoardFix
{
 static string H(Transform t)=>t.parent?H(t.parent)+"/"+t.name:t.name;
 static string V(Vector3 v)=>$"{v.x:F2},{v.y:F2},{v.z:F2}";
 public static void Inspect()
 {
  var scene=EditorSceneManager.OpenScene("Assets/KongZuo/Scenes/03_Chapter02.unity",OpenSceneMode.Single);
  var sb=new StringBuilder();
  var root=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
      .FirstOrDefault(t=>t.name=="KZ_MainlineTheatre (Editor Preview)");
  if(root) foreach(string target in new[]{"P0_ArchiveLocked","P0_CostumeRoom"})
  {
   var room=root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==target);
   if(!room){sb.AppendLine("MISSING "+target);continue;}
   sb.AppendLine("ROOM "+target+" "+H(room));
   foreach(var r in room.GetComponentsInChildren<Renderer>(true))
   {
    var b=r.bounds;
    sb.AppendLine("R|"+r.enabled+"|"+H(r.transform)+"|"+V(b.center)+"|"+V(b.size)+"|"+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"NULL"))+"|"+string.Join(",",r.sharedMaterials.Select(m=>m?AssetDatabase.GetAssetPath(m):"")));
   }
   foreach(var c in room.GetComponentsInChildren<Collider>(true))
       sb.AppendLine("C|"+c.enabled+"|"+c.GetType().Name+"|"+H(c.transform)+"|"+V(c.bounds.center)+"|"+V(c.bounds.size));
  }
  if(root) foreach(var r in root.GetComponentsInChildren<Renderer>(true))
  {
   var b=r.bounds;
   if(b.size.x>1.0f && b.size.y>1.0f && Mathf.Min(b.size.x,b.size.y,b.size.z)<.35f)
    sb.AppendLine("FLAT|"+r.enabled+"|"+H(r.transform)+"|"+V(b.center)+"|"+V(b.size)+"|"+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"NULL")));
  }
  foreach(var g in scene.GetRootGameObjects().Where(g=>(g.hideFlags&HideFlags.DontSaveInEditor)==0))
  foreach(var r in g.GetComponentsInChildren<Renderer>(true))
  {
   var b=r.bounds;
   if(b.center.z<11 || b.center.z>18 || b.center.y>4 || b.size.y<.15f)continue;
   sb.AppendLine("SCENE|"+r.enabled+"|"+r.gameObject.activeInHierarchy+"|"+H(r.transform)+"|"+V(b.center)+"|"+V(b.size)+"|"+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"NULL")));
  }
  File.WriteAllText("Logs/BackstageBoards-Before.txt",sb.ToString());Debug.Log("BACKSTAGE_BOARD_INSPECT_PASS");
 }

 static void Need(bool ok,string why){if(!ok)throw new System.InvalidOperationException(why);}
 const string Prefab="Assets/KongZuo/Resources/KZMainlineTheatre.prefab";
 const string Chapter="Assets/KongZuo/Scenes/03_Chapter02.unity";
 const string Folder="Assets/KongZuo/SceneCleanup/BackstageBoards";
 static readonly Bounds Board=new Bounds(new Vector3(3.6f,.94f,13.2f),new Vector3(3.58f,.83f,.14f));
 static int boards,pillars,doors,faces;
 static void Record(UnityEngine.Object o){EditorUtility.SetDirty(o);if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
 static void Fix(GameObject root,bool shared)
 {
  var filters=root.GetComponentsInChildren<MeshFilter>(true);
  foreach(var f in filters)
  {
   if(shared&&!H(f.transform).Contains("/Reality2004/"))continue;
   var r=f.GetComponent<Renderer>();if(!r||!f.sharedMesh)continue;
   if(f.name=="05_Backstage__TIMBER_Part_08")
   {
    r.enabled=false;Record(r);
    foreach(var c in f.GetComponents<Collider>()){c.enabled=false;Record(c);}
    boards++;
   }
   if(new[]{"05_Backstage__TIMBER_Part_04","05_Backstage__TIMBER_Part_05","05_Backstage__TIMBER_Part_06","05_Backstage__TIMBER_Part_07"}.Contains(f.name))
   {
    var b=f.sharedMesh.bounds;
    var c=f.GetComponent<BoxCollider>();if(!c)c=f.gameObject.AddComponent<BoxCollider>();
    c.center=b.center;c.size=b.size;c.enabled=true;c.isTrigger=false;Record(c);pillars++;
   }
  }
  foreach(var mc in root.GetComponentsInChildren<MeshCollider>(true))
  {
   if(!mc.sharedMesh||!H(mc.transform).Contains("99_PhysicalColliders_Floor01"))continue;
   if(shared&&!H(mc.transform).Contains("/Reality2004/"))continue;
   string original=AssetDatabase.GetAssetPath(mc.sharedMesh);
   if(original.StartsWith(Folder+"/"))continue;
   var source=mc.sharedMesh;var vertices=source.vertices;int removed=0;
   var mesh=UnityEngine.Object.Instantiate(source);
   for(int sub=0;sub<source.subMeshCount;sub++)
   {
    var tri=source.GetTriangles(sub);var keep=new System.Collections.Generic.List<int>();
    for(int i=0;i<tri.Length;i+=3)
    {
     bool inside=Board.Contains(mc.transform.TransformPoint(vertices[tri[i]]))&&Board.Contains(mc.transform.TransformPoint(vertices[tri[i+1]]))&&Board.Contains(mc.transform.TransformPoint(vertices[tri[i+2]]));
     if(inside){removed++;continue;}
     keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);
    }
    mesh.SetTriangles(keep,sub);
   }
   if(removed==0){UnityEngine.Object.DestroyImmediate(mesh);continue;}
   mesh.RecalculateBounds();string path=Folder+"/NoBoard_"+AssetDatabase.AssetPathToGUID(original)+".asset";
   var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
   if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);
   mc.sharedMesh=mesh;Record(mc);faces+=removed;
  }
  if(!shared)foreach(var t in root.GetComponentsInChildren<Transform>(true))
   if(t.name=="化妆间门_已打开"){t.gameObject.SetActive(false);Record(t.gameObject);doors++;}
 }
 public static void Apply()
 {
  string backup="Backup/BackstageBoards-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
  foreach(var path in new[]{Prefab,Chapter})
  {var dest=Path.Combine(backup,path);Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(path,dest);}
  Directory.CreateDirectory(Folder);boards=pillars=doors=faces=0;
  var scene=EditorSceneManager.OpenScene(Chapter,OpenSceneMode.Single);
  foreach(var root in scene.GetRootGameObjects().Where(r=>(r.hideFlags&HideFlags.DontSaveInEditor)==0))Fix(root,false);
  Need(doors==1,"Image two old door panel missing or ambiguous");
  EditorSceneManager.MarkSceneDirty(scene);Need(EditorSceneManager.SaveScene(scene),"Cannot save scene");
  var prefab=PrefabUtility.LoadPrefabContents(Prefab);
  try{Fix(prefab,true);PrefabUtility.SaveAsPrefabAsset(prefab,Prefab);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
  AssetDatabase.SaveAssets();
  Need(boards==2&&pillars==8,"Unexpected board/pillar count: "+boards+"/"+pillars);
  File.WriteAllText("Logs/BackstageBoards-Changes.txt",$"Removed board renderers={boards}; fitted pillar colliders={pillars}; removed old open door groups={doors}; old collision triangles removed={faces}; backup={backup}");
  Validate();Debug.Log("BACKSTAGE_BOARD_APPLY_PASS");
 }
 public static void Validate()
 {
  var scene=EditorSceneManager.OpenScene(Chapter,OpenSceneMode.Single);
  var all=scene.GetRootGameObjects().Where(r=>(r.hideFlags&HideFlags.DontSaveInEditor)==0).SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
  var board=all.Single(t=>t.name=="05_Backstage__TIMBER_Part_08");
  Need(!board.GetComponent<Renderer>().enabled,"Board still visible");
  var door=all.Single(t=>t.name=="化妆间门_已打开");Need(!door.gameObject.activeSelf,"Image two panel still active");
  var columns=all.Where(t=>new[]{"05_Backstage__TIMBER_Part_04","05_Backstage__TIMBER_Part_05","05_Backstage__TIMBER_Part_06","05_Backstage__TIMBER_Part_07"}.Contains(t.name)).ToArray();
  Need(columns.Length==4,"Wrong pillar count");
  Physics.SyncTransforms();
  foreach(var t in columns)
  {
   var c=t.GetComponent<BoxCollider>();Need(c&&c.enabled&&!c.isTrigger,"Pillar missing solid collider");
   var p=t.GetComponent<Renderer>().bounds.center;p.y=1.2f;
   Need(c.Raycast(new Ray(p-Vector3.forward,p.normalized*0+Vector3.forward),out var hit,2),"Pillar front ray not blocked");
  }
  // The removed horizontal panel must no longer block the centre of the opening.
  var ray=new Ray(new Vector3(3.6f,.94f,12.8f),Vector3.forward);
  Need(!Physics.RaycastAll(ray,.8f,~0,QueryTriggerInteraction.Ignore).Any(h=>Mathf.Abs(h.point.z-13.2f)<.12f),"Residual invisible board collision");
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
  var reality=prefab.transform.Find("Reality2004");
  var sharedBoard=reality.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="05_Backstage__TIMBER_Part_08");
  Need(!sharedBoard.GetComponent<Renderer>().enabled,"Shared board still visible");
  Need(reality.GetComponentsInChildren<Transform>(true).Where(t=>new[]{"05_Backstage__TIMBER_Part_04","05_Backstage__TIMBER_Part_05","05_Backstage__TIMBER_Part_06","05_Backstage__TIMBER_Part_07"}.Contains(t.name)).All(t=>t.GetComponent<BoxCollider>()&&t.GetComponent<BoxCollider>().enabled),"Shared pillar collision missing");
  Debug.Log("BACKSTAGE_BOARD_VALIDATE_PASS: two pictured panels removed, four solid pillars, horizontal opening ray clear.");
 }

}
#endif