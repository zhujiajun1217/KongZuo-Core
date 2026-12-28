using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static KongZuo.KZPose62;

namespace KongZuo
{
    [DefaultExecutionOrder(16000), DisallowMultipleComponent]
    internal sealed class KZSeat62 : MonoBehaviour
    {
        KZStoryDirector story;
        KZEarly62 early;
        Camera cam;
        Transform slot, spine, head, hip, kneeL, kneeR, thighL, thighR;
        KZArm62 left,right;
        Light accent;
        float shotTime = -1f, closeFov;
        bool active, usesSeat07;
        readonly List<Renderer> lit = new List<Renderer>();
        readonly List<Material[]> old = new List<Material[]>();
        readonly List<Material> made = new List<Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded-=Attach;
            SceneManager.sceneLoaded+=Attach;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FirstScene()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.IsValid() && scene.isLoaded) Attach(scene,LoadSceneMode.Single);
        }
        static void Attach(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!=KZSceneNames.Prologue && scene.name!=KZSceneNames.ChapterOne) return;
            foreach(var go in scene.GetRootGameObjects())
            {
                var d=go.GetComponentInChildren<KZStoryDirector>(true);
                if(!d || d.GetComponent<KZSeat62>()) continue;
                var p=d.gameObject.AddComponent<KZSeat62>();
                p.story=d;
                p.early=KZEarly62.Get(d.gameObject);
            }
        }
        bool Bind()
        {
            usesSeat07 = story.isPrologue && slot.TryGetComponent(out KZShenYun actress) && actress.UsesSeat07Model;
            hip=Bone(slot,"Hips");
            if(!hip) return false;
            spine=Bone(hip,"Spine"); head=Bone(hip,"Head");
            thighL=Bone(hip,"LeftUpLeg"); thighR=Bone(hip,"RightUpLeg");
            kneeL=Bone(hip,"LeftLeg"); kneeR=Bone(hip,"RightLeg");
            left=new KZArm62(hip,"Left"); right=new KZArm62(hip,"Right");
            if(!spine || !hip || !head || !left.Valid || !right.Valid || !head.IsChildOf(spine)) return false;
            // Give the dress its own low, textured fill. Never edit shared FBX materials.
            if (!usesSeat07) ApplyLegacyFill();
            var o=new GameObject("涓冨骇 路 鑲╄儗渚у厜");
            o.transform.SetParent(transform,false);
            accent=o.AddComponent<Light>();
            accent.type=LightType.Spot; accent.range=2.9f; accent.spotAngle=45;
            accent.innerSpotAngle=26; accent.intensity=story.isPrologue ? 2.9f : 2.1f;
            accent.color=new Color(.67f,.86f,1f); accent.shadows=LightShadows.None;
            return true;
        }
        static float Thigh(Transform top,Transform knee)
        {
            if(!top || !knee) return 0;
            Vector3 leg=(knee.position-top.position).normalized;
            return Vector3.ProjectOnPlane(leg,Vector3.up).magnitude;
        }

        void LateUpdate()
        {
            if (!story || !early) return;
            bool intro=story.isPrologue;
            var actor=intro ? (story.anomalyShadow ? story.anomalyShadow.transform : null) : story.echoActress;
            if (!actor || !actor.gameObject.activeInHierarchy ||
                 (!intro && (!story.IsBusy || (!KZMainlineTheatre.IsEchoActive &&
                     (!story.echo1992Group || !story.echo1992Group.activeInHierarchy)))))
            {
                if(active) Clear();
                return;
            }
            if(active && (slot!=actor || !spine || !head)) Clear();
            if(!active)
            {
                slot=actor;
                if(!Bind()) return;
                active=true;
            }
            float seat=intro ? 1 : S(.56f,.92f,Mathf.Min(Thigh(thighL,kneeL),Thigh(thighR,kneeR)));
            if(!intro && story.echoRoute!=null && story.echoRoute.Length>6 && story.echoRoute[6])
            {
                float gap=Vector3.ProjectOnPlane(hip.position-story.echoRoute[6].position,Vector3.up).magnitude;
                seat*=1-S(.46f,.95f,gap);
            }
            Vector3 across = usesSeat07
                ? Vector3.ProjectOnPlane(right.upper.position-left.upper.position,Vector3.up).normalized
                : FitLegacyPose(seat);
            var back=Vector3.Cross(across,Vector3.up);
            var aim=Vector3.Lerp(spine.position,head.position,.71f);
            if(accent)
            {
                var source=aim-across*.98f-back*.93f+Vector3.up*.89f;
                accent.transform.SetPositionAndRotation(source,Quaternion.LookRotation(aim-source));
            }
            if(!cam && story.player) cam=story.player.GetComponentInChildren<Camera>();
            if(!cam || cam.orthographic) return;
            // Sample framing once. Looking away and back cannot restart the shot.
            if (shotTime < 0)
            {
                Vector3 v = cam.transform.InverseTransformPoint(aim);
                if (v.z < 1.5f || Vector3.Angle(v, Vector3.forward) > (intro ? 23f : 30f)) return;
                if (!intro && seat < .12f) return;
                float edge = Mathf.Max(Mathf.Abs(v.x) / Mathf.Max(.6f, cam.aspect), Mathf.Abs(v.y)) + .55f;
                float margin = Mathf.Atan2(edge, v.z) * Mathf.Rad2Deg * 2.15f;
                closeFov = Mathf.Max(intro ? 46f : 30f, margin);
                if (closeFov >= cam.fieldOfView - 1f) return;
                shotTime = 0;
            }
            if (shotTime >= 2.65f) return;
            shotTime += Time.deltaTime;
            float amount = S(0, .68f, shotTime) * (1 - S(1.82f, 2.65f, shotTime));
            early.Capture(cam);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, closeFov, amount);
        }
        Vector3 FitLegacyPose(float seat)
        {
            var pose=early.body;
            // Scale above the seated pivot only. The V6.1 skirt, hip placement, knees and
            // feet stay on the original take. Re-solve the arms to their keyed grip poses.
            Vector3 lp=left.hand.position,rp=right.hand.position;
            Quaternion lr=left.hand.rotation, rr=right.hand.rotation;
            Vector3 le=left.elbow.position-left.upper.position, re=right.elbow.position-right.upper.position;
            pose.Save(spine);
            spine.localScale*=Mathf.Lerp(1.065f,1.205f,seat);
            Vector3 across=Vector3.ProjectOnPlane(right.upper.position-left.upper.position,Vector3.up).normalized;
            if (across.sqrMagnitude>.95f)
                spine.rotation=Quaternion.AngleAxis(-7f*seat,across)*spine.rotation;
            if (seat>.0001f)
            {
                Refit(pose,left,lp,lr,le,seat);
                Refit(pose,right,rp,rr,re,seat);
            }
            return across;
        }

        void ApplyLegacyFill()
        {
            foreach(var skin in slot.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                string name=skin.name.ToLowerInvariant();
                if(!name.Contains("character") && !name.Contains("dress") && !name.Contains("hair") &&
                   !name.Contains("chignon") && !name.Contains("qipao")) continue;
                var materials=skin.sharedMaterials;
                var original=(Material[])materials.Clone();
                bool changed=false;
                for(int i=0;i<materials.Length;i++)
                {
                    var m=materials[i];
                    if(!m || !m.HasProperty("_EmissionColor")) continue;
                    var copy=new Material(m);
                    var map=m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") :
                        (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                    bool hair=name.Contains("hair") || name.Contains("chignon");
                    if(copy.HasProperty("_EmissionMap") && map && !hair) copy.SetTexture("_EmissionMap",map);
                    copy.EnableKeyword("_EMISSION");
                    Color fill=hair ? new Color(.017f,.024f,.034f) :
                        (map ? new Color(.14f,.34f,.46f) : new Color(.008f,.041f,.065f));
                    copy.SetColor("_EmissionColor",m.GetColor("_EmissionColor")+fill);
                    made.Add(copy); materials[i]=copy; changed=true;
                }
                if(changed){lit.Add(skin);old.Add(original);skin.sharedMaterials=materials;}
            }
        }

        static void Refit(KZPose62 pose,KZArm62 arm,Vector3 p,Quaternion q,Vector3 pole,float w)
        {
            pose.Save(arm.upper); pose.Save(arm.elbow); pose.Save(arm.hand);
            Reach(arm.upper,arm.elbow,arm.hand,p,q,pole,w);
        }
        void Clear()
        {
            if (early) { early.Release(); early.body.Restore(); }
            if (accent) { accent.enabled=false; Destroy(accent.gameObject); }
            for(int i=0;i<lit.Count;i++) if(lit[i]) lit[i].sharedMaterials=old[i];
            foreach(var m in made) if(m) Destroy(m);
            lit.Clear(); old.Clear(); made.Clear(); active=false; shotTime=-1f;
        }
        void OnDisable() => Clear();
    }
}
