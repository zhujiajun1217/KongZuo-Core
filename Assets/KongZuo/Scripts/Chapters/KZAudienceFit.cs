using UnityEngine;
using System;
using System.Collections;
using System.Linq;
namespace KongZuo {
public sealed class KZAudienceFit : MonoBehaviour {
    public const float StandingHeight = 2.55f;
    public const float PelvisHeight = .83f;
    // Chair names come from the 1992 seating prefab. Index 6 is Shen Yun's seat.
    static readonly int[] EchoSeats = {
        0, 1, 2, 3, 4, 5, 7, 8, 9, 10, 11, 12,
        14, 15, 16, 22, 23,
        29, 36,
        39, 40, 43, 44, 45, 50,
        53, 54, 59,
        67, 68, 69, 75,
        92, 102,
        81, 82, 83, 87, 88,
        105, 112, 113
    };
    const string ChairName = "chinese_yoke-back_armchair_-_the_squire_armchair";

    internal static Transform[] BuildEchoAudience(Transform[] existing)
    {
        var theatre = KZMainlineTheatre.Instance;
        var seating = theatre ? theatre.transform.Find("Echo1992/1992辉煌/OriginalChapter01Seating") : null;
        if (!seating || existing == null || existing.Length == 0 || existing.Length > EchoSeats.Length ||
            Array.Exists(existing, head => !head))
            return Build(existing);

        var chairs = new Transform[EchoSeats.Length];
        for (int i = 0; i < chairs.Length; i++)
        {
            int index = EchoSeats[i];
            chairs[i] = seating.Find(index == 0 ? ChairName : $"{ChairName} ({index})");
            if (!chairs[i] || !chairs[i].gameObject.activeInHierarchy)
                return Build(existing);
        }

        var slots = new Transform[chairs.Length];
        var template = existing[0].parent;
        Vector3 offset = seating.TransformVector(new Vector3(.314f, .106f, -.24f));
        for (int i = 0; i < slots.Length; i++)
        {
            Transform slot;
            if (i < existing.Length)
            {
                slots[i] = existing[i];
                var fitted = slots[i].GetComponentInParent<KZAudienceFit>();
                slot = fitted ? fitted.transform.parent : slots[i].parent;
            }
            else
            {
                slot = Instantiate(template, template.parent, false);
                slot.name = $"1992观众_{i}";
                slots[i] = slot.GetChild(existing[0].GetSiblingIndex());
                // Fallback geometry is decorative and must not obstruct the player.
                foreach (var collider in slot.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
            }
            // The imported chair pivot is offset from the sitting point.
            slot.position = chairs[i].position + offset;
        }
        return Build(slots, true);
    }

    public static Transform[] Build(Transform[] old) {
        return Build(old, false);
    }

    static Transform[] Build(Transform[] old, bool varyPose) {
        if(old==null) return old;
        var source=Resources.Load<GameObject>("KZCH01Audience/Wong");
        if(!source) { Debug.LogError("Wong model missing"); return old; }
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
            float height = varyPose ? StandingHeight * Mathf.Lerp(.94f, 1.04f, SeatRandom(EchoSeats[i])) : StandingHeight;
            if(!f.Fit(height)) { Destroy(model); continue; }
            if (varyPose) f.VaryPose(EchoSeats[i]);
            foreach(Transform child in parent) if(child!=model.transform) child.gameObject.SetActive(false);
            result[i]=f.head;
        }
        return result;
    }
    Transform head;
    Quaternion restingHead;

    static float SeatRandom(int seat) => new System.Random(1992 + seat * 7919).Next(1000) / 999f;

    void VaryPose(int seat)
    {
        var random = new System.Random(1992 + seat * 7919);
        float yaw = Mathf.Lerp(-13f, 13f, (float)random.NextDouble());
        float tilt = Mathf.Lerp(-6f, 6f, (float)random.NextDouble());
        float pitch = Mathf.Lerp(-7f, 5f, (float)random.NextDouble());
        var spine = Bone("Spine2");
        if (spine) spine.localRotation *= Quaternion.Euler(pitch * .6f, yaw * .3f, tilt * .55f);
        head.localRotation *= Quaternion.Euler(pitch, yaw, tilt);
        restingHead = head.localRotation;
    }

    void OnEnable()
    {
        if (head && restingHead != default) head.localRotation = restingHead;
    }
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
    bool Fit(float standingHeight) {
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
        transform.localScale*=standingHeight/b.size.y;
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
