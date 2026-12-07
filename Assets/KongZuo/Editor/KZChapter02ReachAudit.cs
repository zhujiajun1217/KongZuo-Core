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

public static class KZChapter02ReachAudit
{
    public static string LogFolder=>Path.GetFullPath("Logs/Chapter02Reach");
    public static void Run()
    {
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
        var d=Object.FindFirstObjectByType<KZChapter02Director>();
        var player=d.player;var cc=player.GetComponent<CharacterController>();
        var eye=player.GetComponentInChildren<Camera>();float eyeHeight=eye.transform.position.y-player.transform.position.y;
        var log=new StringBuilder("Current Chapter2 real standing-eye interaction audit\n");
        log.AppendLine("entry="+d.entry.position+" eye height="+eyeHeight+" radius="+cc.radius+" camera mask="+eye.cullingMask);
        cc.enabled=false;d.gatePivot.localRotation*=Quaternion.Euler(0,-100,0);
        d.drawer.localPosition+=Vector3.back*.2f;d.cachePanel.localRotation=Quaternion.Euler(0,100,0);
        foreach(var e in d.evidence)e.gameObject.SetActive(true);Physics.SyncTransforms();
        var floors=new List<Vector3>();
        for(float x=-9.6f;x<=9.6f;x+=.2f)for(float z=9.5f;z<=17.6f;z+=.2f)
        {
            var hits=Physics.RaycastAll(new Vector3(x,3,z),Vector3.down,4,~0,QueryTriggerInteraction.Ignore)
                .Where(h=>h.normal.y>.8f&&h.point.y<1.1f&&h.collider.GetComponentInParent<KZInteractable>()==null)
                .OrderByDescending(h=>h.point.y).ToArray();
            if(hits.Length==0)continue;Vector3 feet=hits[0].point+Vector3.up*.08f;
            if(Physics.CheckCapsule(feet+Vector3.up*(cc.radius+.04f),feet+Vector3.up*(cc.height-cc.radius),cc.radius,~0,QueryTriggerInteraction.Ignore))continue;
            floors.Add(feet);
        }
        foreach(var e in d.evidence)
        {
            var item=e.GetComponent<KZInteractable>();var pickup=e.GetComponent<KZPickupItem>();
            var collider=item.interactionCollider!=null?item.interactionCollider:e.GetComponent<Collider>();
            float allowed=pickup==null?item.interactionDistance:Mathf.Min(item.interactionDistance,pickup.reachDistance);
            log.AppendLine("EVIDENCE "+e.evidenceId+" pos="+e.transform.position+" collider="+collider.bounds+" reach="+allowed+" active="+item.enabled);
            if(pickup!=null)log.AppendLine("   visual="+KZSceneObjectCleanup.GeometryBounds(pickup.Visuals)+" root="+pickup.visualRoot.name+" definition="+pickup.definition.id);
            Vector3 target=collider.bounds.center;var candidates=new List<(Vector3 eye,float dist)>();float nearest=float.PositiveInfinity;string blocker="";
            foreach(var feet in floors)
            {
                Vector3 at=feet+Vector3.up*eyeHeight;Vector3 delta=target-at;float distance=delta.magnitude;
                if(distance>3)continue;
                if(Physics.Raycast(at,delta.normalized,out var hit,distance+.02f,~0,QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<KZInteractable>()==item)
                {nearest=Mathf.Min(nearest,hit.distance);if(hit.distance<=allowed)candidates.Add((at,hit.distance));}
                else if(hit.collider!=null)blocker=hit.collider.name+" at "+hit.point;
            }
            log.AppendLine((candidates.Count>0?"REACHABLE ":"UNREACHABLE ")+e.evidenceId+" legal standing views="+candidates.Count+" nearest real ray="+nearest+" last blocker="+blocker);
            foreach(var p in candidates.OrderBy(p=>p.dist).Take(2))log.AppendLine("   eye="+p.eye+" ray distance="+p.dist);
        }
        Directory.CreateDirectory(LogFolder);File.WriteAllText(LogFolder+"/before-reach.txt",log.ToString());Debug.Log("KZ_CH2_REACH_AUDIT_OK");
    }
}
#endif
