using UnityEngine;
using System;
using System.Collections;
using System.Linq;
namespace KongZuo {
public sealed class KZAudienceFit : MonoBehaviour {
    public const float StandingHeight = 2.55f;
    public const float PelvisHeight = .83f;
    // Each line is a row viewed from the back of the auditorium. The aisle and
    // the sightline to Shen Yun are intentionally more open than the side blocks.
    static readonly string[] seating = {
        "######.######",
        ".##......#...",
        "....#......#.",
        "#......###...",
        "..#..#.......",
        "....##......#",
        ".........#...",
        "..##....#....",
        ".#.........#."
    };

    static Transform[] ChapterOneSeats(Transform[] authored)
    {
        const int columns = 13;
        const int reserved = 6; // First row, seat 7 (zero based).
        var story = KZStoryDirector.Current;
        if (!story || story.isPrologue || story.crowdHeads != authored || authored.Length != columns - 1 ||
            !story.echo1992Group || story.echoRoute == null || story.echoRoute.Length <= reserved ||
            !story.echoRoute[reserved] || authored.Any(h => !h || !h.parent)) return authored;
        var theatre = KZMainlineTheatre.Instance;
        var echo = theatre ? theatre.transform.Find("Echo1992/1992辉煌") : null;
        if (!echo) return authored;

        // Numbered model suffixes reverse direction in some rows. Sort by physical position.
        var seats = echo.GetComponentsInChildren<Transform>()
            .Where(t => t.name.StartsWith("chinese_yoke-back_armchair_-_the_squire_armchair", StringComparison.Ordinal))
            .OrderByDescending(t => t.position.z).ToArray();
        if (seats.Length != seating.Length * columns)
        {
            Debug.LogWarning($"[空座] 1992 年观众席数量变化（{seats.Length}），沿用原有观众。");
            return authored;
        }
        var leftToRight = System.Collections.Generic.Comparer<Transform>.Create(
            (a, b) => a.position.x.CompareTo(b.position.x));
        for (int row = 0; row < seating.Length; row++)
            Array.Sort(seats, row * columns, columns, leftToRight);

        // The chair import pivot is not its sitting point. Use the existing performance mark as calibration.
        Vector3 offset = story.echoRoute[reserved].position - seats[reserved].position;
        var result = new System.Collections.Generic.List<Transform>(seats.Length);
        var variation = new System.Random(717);
        for (int i = 0; i < seats.Length; i++)
        {
            int row = i / columns, column = i % columns;
            if (i == reserved || seating[row][column] != '#') continue;
            Transform head;
            if (row == 0) head = authored[column < reserved ? column : column - 1];
            else
            {
                var anchor = new GameObject($"1992观众_第{row+1}排_{column+1}座").transform;
                anchor.SetParent(story.echo1992Group.transform, false);
                head = new GameObject("头部定位").transform;
                head.SetParent(anchor, false);
            }
            float yaw = (float)variation.NextDouble() * 10f - 5f;
            float lean = (float)variation.NextDouble() * .054f - .027f;
            head.parent.SetPositionAndRotation(seats[i].position + offset + Vector3.right * lean,
                Quaternion.Euler(0, yaw, 0));
            result.Add(head);
        }
        return result.ToArray();
    }
    public static Transform[] Build(Transform[] old) {
        if(old==null) return old;
        var source=Resources.Load<GameObject>("KZCH01Audience/Wong");
        if(!source) { Debug.LogError("Wong model missing"); return old; }
        var expanded = ChapterOneSeats(old);
        bool inAudience = expanded != old;
        old = expanded;
        var result=(Transform[])old.Clone();
        for(int i=0;i<old.Length;i++) {
            if(!old[i]) continue;
            var parent=old[i].parent;
            var existing=parent.Find("KZ_Wong_Seated");
            if(existing) { var fit=existing.GetComponent<KZAudienceFit>(); if(fit && fit.head) result[i]=fit.head; continue; }
            if(old[i].GetComponentInParent<KZAudienceFit>()) continue;
            var model=Instantiate(source,parent,false);
            model.name="KZ_Wong_Seated";
            var f=model.AddComponent<KZAudienceFit>();
            if(!f.Fit(inAudience ? .91f + ((i * 37) % 17) * .006f : 1f)) { Destroy(model); continue; }
            foreach(Transform child in parent) if(child!=model.transform) child.gameObject.SetActive(false);
            result[i]=f.head;
        }
        return result;
    }
    Transform head;
    Transform Bone(string suffix) {
        return GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.EndsWith(suffix,StringComparison.OrdinalIgnoreCase));
    }
    Bounds MeshBounds() {
        var rs=GetComponentsInChildren<Renderer>(true);
        var b=rs[0].bounds; foreach(var r in rs) b.Encapsulate(r.bounds); return b;
    }
    static void Aim(Transform a, Transform b, Vector3 dir) {
        if(a && b && (b.position-a.position).sqrMagnitude>0.000001f)
            a.rotation=Quaternion.FromToRotation(b.position-a.position,dir)*a.rotation;
    }
    bool Fit(float heightFactor) {
        var hips=Bone("Pelvis") ?? Bone("Hips");
        head=Bone("Head");
        var l=Bone("L_Thigh"); var r=Bone("R_Thigh");
        var lk=Bone("L_Calf"); var rk=Bone("R_Calf");
        var lf=Bone("L_Foot"); var rf=Bone("R_Foot");
        if(!hips||!head||!l||!r||!lk||!rk||!lf||!rf||GetComponentsInChildren<Renderer>(true).Length==0) {
            Debug.LogError("Wong skeleton mapping failed",this); return false;
        }
        foreach(var animator in GetComponentsInChildren<Animator>(true)) animator.enabled=false;
        var b=MeshBounds(); if(b.size.y<.01f) return false;
        transform.localScale*=StandingHeight*heightFactor/b.size.y;
        var forward=transform.parent.forward;
        var up=Vector3.up;
        var right=transform.parent.right;
        var lrot=lf.rotation; var rrot=rf.rotation;
        Aim(l,lk,forward); Aim(r,rk,forward);
        Aim(lk,lf,-up); Aim(rk,rf,-up);
        lf.rotation=lrot; rf.rotation=rrot;
        foreach(var side in new[]{"L","R"}) {
            var arm=Bone(side+"_Upperarm"); var fore=Bone(side+"_Forearm"); var hand=Bone(side+"_Hand");
            Aim(arm,fore,-up+forward*.12f); Aim(fore,hand,forward-up*.25f);
        }
        // Seat anchor: parent origin is the authored audience floor point.
        var floor=transform.parent.position;
        transform.position+=floor+up*PelvisHeight-hips.position;
        // Preserve the R2 floor contact approximately by solving each knee
        // toward the original R2 ankle location with the enlarged limb lengths.
        FitLeg(l, lk, lf, forward, floor);
        FitLeg(r, rk, rf, forward, floor);
        lf.rotation=lrot; rf.rotation=rrot;
        foreach(var side in new[]{"L","R"}) {
            var arm=Bone(side+"_Upperarm"); var fore=Bone(side+"_Forearm"); var hand=Bone(side+"_Hand");
            var thigh=side=="L"?l:r; var knee=side=="L"?lk:rk;
            if(arm && fore && hand) {
                Vector3 target=Vector3.Lerp(thigh.position,knee.position,.72f)+up*.09f;
                Solve(arm,fore,hand,target,-forward);
            }
        }
        return true;
    }
    static void Solve(Transform a, Transform b, Transform c, Vector3 target, Vector3 bend) {
        float u=Vector3.Distance(a.position,b.position), v=Vector3.Distance(b.position,c.position);
        Vector3 delta=target-a.position;
        if(u<.001f || v<.001f || delta.sqrMagnitude<.000001f) return;
        Vector3 d=delta.normalized;
        float dist=Mathf.Clamp(delta.magnitude,Mathf.Abs(u-v)+.001f,u+v-.001f);
        Vector3 pole=Vector3.ProjectOnPlane(bend,d).normalized;
        if(pole.sqrMagnitude<.001f) pole=Vector3.ProjectOnPlane(Vector3.right,d).normalized;
        float x=(u*u-v*v+dist*dist)/(2*dist);
        Vector3 joint=a.position+d*x+pole*Mathf.Sqrt(Mathf.Max(0,u*u-x*x));
        Aim(a,b,joint-a.position);
        Aim(b,c,a.position+d*dist-b.position);
    }
    static void FitLeg(Transform hip,Transform knee,Transform foot,Vector3 forward,Vector3 floor) {
        Vector3 target=hip.position+forward*.55f;
        target.y=floor.y+.09f;
        Solve(hip,knee,foot,target,forward);
    }
    public static void BeginTurn(Transform h,Vector3 target) {
        if(!h) return;
        var fit=h.GetComponentInParent<KZAudienceFit>();
        if(fit) fit.StartCoroutine(fit.Turn(h,target));
    }
    IEnumerator Turn(Transform h,Vector3 target) {
        var start=h.rotation;
        var forward=transform.parent.forward;
        var dir=Vector3.ProjectOnPlane(target-h.position,Vector3.up);
        if(dir.sqrMagnitude<.001f) yield break;
        float yaw=Mathf.Clamp(Vector3.SignedAngle(forward,dir,Vector3.up),-75,75);
        var end=Quaternion.AngleAxis(yaw,Vector3.up)*start;
        for(float t=0;t<.65f;t+=Time.deltaTime) {
            h.rotation=Quaternion.Slerp(start,end,Mathf.SmoothStep(0,1,t/.65f)); yield return null;
        }
        h.rotation=end;
    }
}}
