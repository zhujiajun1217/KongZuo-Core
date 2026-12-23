using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using KongZuo;
using System.IO;
using System.Linq;
public static class KZRoomPass {
 static string H(Transform t)=>t.parent?H(t.parent)+"/"+t.name:t.name;
 public static void Check(){
 var s=EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
 using var w=new StreamWriter("Logs/RoomGeo.txt");
 var ts=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 var door=ts.Single(t=>t.name=="右侧台检修门_关闭");
 foreach(var t in door.GetComponentsInChildren<Transform>(true))w.WriteLine($"door {t.name} {t.position:F3} {t.lossyScale} {t.childCount}");
 var coll=ts.First(t=>t.name=="default"&&t.parent&&t.parent.name=="99_Collision__COLLIDER"&&t.gameObject.activeInHierarchy&&!H(t).Contains("Preview")).GetComponent<MeshCollider>();
 var mesh=coll.sharedMesh;w.WriteLine($"{AssetDatabase.GetAssetPath(mesh)} {mesh.vertexCount} {mesh.triangles.Length} {coll.transform.localToWorldMatrix}");
 var verts=mesh.vertices.Select(v=>coll.transform.TransformPoint(v)).ToArray();var tri=mesh.triangles;
 for(int i=0;i<tri.Length;i+=3){
 var a=verts[tri[i]];var b=verts[tri[i+1]];var c=verts[tri[i+2]];
 var bb=new Bounds(a,Vector3.zero);bb.Encapsulate(b);bb.Encapsulate(c);
 if(bb.max.z>=15&&bb.min.x<0&&bb.max.x>-5)w.WriteLine($"T {i} {a:F3} {b:F3} {c:F3}");
 }
 foreach(var t in ts.Where(t=>t.parent&&t.parent.name.Contains("包铜角与工作服")&&t.gameObject.activeInHierarchy&&t.GetComponent<MeshFilter>())){
 var mc=t.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=t.GetComponent<MeshFilter>().sharedMesh;Physics.SyncTransforms();
 for(float y=.2f;y<1.04f;y+=.1f){
 string line="";for(float x=-1.75f;x<-.38f;x+=.05f)if(mc.Raycast(new Ray(new Vector3(x,y,16),Vector3.forward),out var hit,2))line+=$" {x:F2}/{hit.point.z:F3}";
 if(line!="")w.WriteLine($"B {t.name} {y:F2}"+line);
 }
 }
 }
}
