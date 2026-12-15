#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class KZChapter02SpatialCheck
{
    public static void RunThenHands(){Run();KZHandsPlayTests.CommandLine();}
    const float Step=.25f, Radius=.24f;
    static StringBuilder report;
    static Dictionary<Vector2Int,Vector3> grid;
    static HashSet<Vector2Int> reached;
    static KZChapter02Director d;
    static Vector2Int Cell(Vector3 p)=>new Vector2Int(Mathf.RoundToInt(p.x/Step),Mathf.RoundToInt(p.z/Step));
    public static void Run()
    {
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);d=Object.FindFirstObjectByType<KZChapter02Director>();
        // Simulate an opened maintenance gate and all room puzzle mechanisms, without saving edits.
        d.gatePivot.localRotation*=Quaternion.Euler(0,-100,0);d.drawer.localPosition+=Vector3.back*.2f;
        d.cachePanel.localRotation=Quaternion.Euler(0,100,0);
        foreach(var e in d.evidence)e.gameObject.SetActive(true);
        var player=d.player.GetComponent<CharacterController>();player.enabled=false;Physics.SyncTransforms();
        report=new StringBuilder("Chapter2 geometry: capsule clearance and reachable line-of-sight\n");
        grid=new Dictionary<Vector2Int,Vector3>();
        for(int x=-40;x<=40;x++)for(int z=-40;z<=72;z++)
        {
            Vector3 at=new Vector3(x*Step,0,z*Step);
            var floor=Physics.RaycastAll(at+Vector3.up*3,Vector3.down,4,~0,QueryTriggerInteraction.Ignore)
                .Where(h=>h.normal.y>.8f&&h.point.y<1.11f).OrderByDescending(h=>h.point.y).FirstOrDefault();
            if(floor.collider==null)continue;
            at.y=floor.point.y+.04f;
            // The player's .3m step allowance must not be classified as torso obstruction.
            if(!Physics.CheckCapsule(at+Vector3.up*.56f,at+Vector3.up*1.52f,Radius,~0,QueryTriggerInteraction.Ignore))grid[new Vector2Int(x,z)]=at;
        }
        var start=Cell(d.entry.position);if(!grid.ContainsKey(start))start=grid.OrderBy(p=>(p.Value-d.entry.position).sqrMagnitude).First().Key;
        reached=new HashSet<Vector2Int>{start};var queue=new Queue<Vector2Int>();queue.Enqueue(start);
        var offsets=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right,Vector2Int.up*2,Vector2Int.down*2,Vector2Int.left*2,Vector2Int.right*2};
        while(queue.Count>0)
        {
            var c=queue.Dequeue();foreach(var delta in offsets)
            {
                var n=c+delta;if(reached.Contains(n)||!grid.ContainsKey(n))continue;
                if(delta.sqrMagnitude>1 && grid[c].y-grid[n].y<.35f)continue;
                if(grid[n].y-grid[c].y>.32f||grid[c].y-grid[n].y>1.1f)continue;
                // Walk off a stage edge horizontally, then fall. A diagonal downward
                // sweep incorrectly treats the stage edge itself as an impassable wall.
                Vector3 move=grid[n]-grid[c];move.y=0;
                Vector3 at=grid[c];at.y=Mathf.Max(grid[n].y,grid[c].y);
                if(Physics.CapsuleCast(at+Vector3.up*.56f,at+Vector3.up*1.52f,Radius,move.normalized,move.magnitude,~0,QueryTriggerInteraction.Ignore))continue;
                reached.Add(n);queue.Enqueue(n);
            }
        }
        report.AppendLine("clear cells="+grid.Count+" reachable="+reached.Count+" start="+grid[start]);
        report.AppendLine("reachable bounds x="+reached.Min(c=>grid[c].x)+".."+reached.Max(c=>grid[c].x)+" z="+reached.Min(c=>grid[c].z)+".."+reached.Max(c=>grid[c].z));
        for(int z=40;z<=51;z++)
        {
            var p=new Vector3(-8.5f,0,z*Step);
            var cols=Physics.OverlapCapsule(p+Vector3.up*.3f,p+Vector3.up*1.55f,Radius,~0,QueryTriggerInteraction.Ignore);
            var floors=Physics.RaycastAll(p+Vector3.up*3,Vector3.down,5,~0,QueryTriggerInteraction.Ignore).Where(h=>h.normal.y>.8f);
            report.AppendLine("SIDE "+p+" cell="+grid.ContainsKey(Cell(p))+" floor="+string.Join(";",floors.Select(h=>h.point.ToString()))+" blockers="+string.Join(";",cols.Select(c=>c.name+" "+c.bounds+" mesh="+(c is MeshCollider mc?AssetDatabase.GetAssetPath(mc.sharedMesh):"box"))));
        }
        for(int x=-9;x<=9;x++)foreach(float y in new[]{.5f,1.2f,1.8f,2.5f})
        {
            var hits=Physics.RaycastAll(new Vector3(x,y,10.25f),Vector3.forward,3.8f,~0,QueryTriggerInteraction.Ignore);
            report.AppendLine("section x="+x+" y="+y+" "+string.Join(";",hits.Select(h=>h.collider.name+" hit="+h.point+" normal="+h.normal)));
        }
        foreach(var p in new[]{new Vector3(-4.8f,0,11),new Vector3(-4.8f,0,11.5f),new Vector3(-4.8f,0,12),new Vector3(-4.8f,0,12.5f),new Vector3(-4.8f,0,13),new Vector3(-4.8f,0,13.5f)})
        {
            var floorHits=Physics.RaycastAll(p+Vector3.up*3,Vector3.down,4,~0,QueryTriggerInteraction.Ignore).Where(h=>h.normal.y>.8f);
            report.AppendLine("probe "+p+" floors="+string.Join(";",floorHits.Select(h=>h.collider.name+" "+h.point)));
            foreach(var c in Physics.OverlapCapsule(p+Vector3.up*1.1f,p+Vector3.up*2.2f,.24f,~0,QueryTriggerInteraction.Ignore))report.AppendLine("blocking "+c.name+" mesh="+(c is MeshCollider mc?UnityEditor.AssetDatabase.GetAssetPath(mc.sharedMesh):c.bounds.ToString()));
        }
        int fail=0;
        foreach(var e in d.evidence)
        {
            if(e.evidenceId=="gate")continue;
            var col=e.GetComponent<Collider>();bool found=false;Vector3 best=default;string blocker="";
            foreach(var cell in reached)
            {
                Vector3 eye=grid[cell]+Vector3.up*1.6f;Vector3 target=col.bounds.center;float distance=Vector3.Distance(eye,target);
                if(distance>e.GetComponent<KZInteractable>().interactionDistance)continue;
                if(Physics.Raycast(eye,(target-eye).normalized,out var hit,distance+.01f,~0,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<KZChapter02Evidence>()==e){found=true;best=eye;break;}
                else if(hit.collider!=null)blocker=hit.collider.name+" @"+hit.point;
            }
            report.AppendLine((found?"PASS ":"FAIL ")+e.evidenceId+" standing-eye="+best+" obstruction="+blocker);
            if(!found)fail++;
        }
        foreach(string anchor in new[]{"P0_ArchiveLocked","P0_ElectricalLocked"})
        {
            var t=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(x=>x.name==anchor);
            bool inside=reached.Any(c=>Mathf.Abs(grid[c].x-t.position.x)<1&&grid[c].z>15.6f);
            report.AppendLine((inside?"FAIL ":"PASS ")+anchor+" remains inaccessible");if(inside)fail++;
        }
        File.WriteAllText(KZChapter02Paths.Report("spatial.txt"),report.ToString());
        Debug.Log("KZ_C2_SPATIAL failures="+fail);
    }
}
#endif
