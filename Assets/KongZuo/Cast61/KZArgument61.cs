using System;
using System.Linq;
using UnityEngine;
using Motion = KongZuo.KZChapter02Motion;

namespace KongZuo
{
    // All animation sampling uses the chapter's clock. No Update, camera, audio or save-state writes.
    internal sealed class KZArgument61
    {
        Transform pivot, bag, manStage;
        GameObject model;
        AnimationClip take;
        Performer sy, xu;
        Vector3 along;
        float clock, beatStart;
        bool entered, approached, released;
        const float Split = 2.10f;
        const float AtDoor = .87f;
        const float Waiting = .32f;

        internal bool Prepare(Transform parent, Transform prop)
        {
            if (!model || !pivot || sy == null || xu == null)
            {
                if (pivot) Discard();
                var source = Resources.Load<GameObject>(KZCastFit61.PairPath);
                take = Resources.LoadAll<AnimationClip>(KZCastFit61.PairPath)
                    .FirstOrDefault(c => !c.name.StartsWith("__preview__",StringComparison.Ordinal) &&
                                         Mathf.Abs(c.length - 5.8f) < .04f);
                if (!source || !take) return false;
                pivot = new GameObject("KZ_Argument_V61").transform;
                pivot.SetParent(parent, false);
                pivot.localScale = Vector3.one * KZCastFit61.DuoScale;
                model = UnityEngine.Object.Instantiate(source, pivot, false);
                foreach (var a in model.GetComponentsInChildren<Animator>(true)) a.enabled = false;
                KZCastFit61.Dress(model);
                take.SampleAnimation(model, 0f);
                Transform[] nodes = model.GetComponentsInChildren<Transform>(true);
                Transform s = nodes.FirstOrDefault(t => t.name.StartsWith("ShenYun_Rig",StringComparison.Ordinal));
                Transform x = nodes.FirstOrDefault(t => t.name.StartsWith("XuChengshan_Rig",StringComparison.Ordinal));
                manStage = nodes.FirstOrDefault(t => t.name.StartsWith("XuChengshan_V4_Stage",StringComparison.Ordinal));
                if (!s || !x || !manStage || !x.IsChildOf(manStage) || s.IsChildOf(manStage))
                { Discard(); return false; }
                sy = new Performer(s); xu = new Performer(x);
                if (!sy.Valid || !xu.Valid) { Discard(); return false; }
                // FBX handedness differs with import options. Measure the line from Shen to Xu first.
                Vector3 axis = parent.InverseTransformDirection(xu.hips.position - sy.hips.position);
                axis.y = 0;
                if (axis.sqrMagnitude < .01f) { Discard(); return false; }
                Vector3 door = new Vector3(-.725f,0f,-1.322f).normalized;
                pivot.localRotation = Quaternion.AngleAxis(Vector3.SignedAngle(axis,door,Vector3.up),Vector3.up);
            }
            pivot.gameObject.SetActive(true);
            along = parent.TransformDirection(new Vector3(-.725f,0f,-1.322f).normalized);
            bag = prop;
            clock = beatStart = 0f;
            entered = approached = released = false;
            Animate(Motion.Cut,0f,3f);
            return true;
        }
        void Discard()
        {
            if (pivot) { pivot.gameObject.SetActive(false); UnityEngine.Object.Destroy(pivot.gameObject); }
            pivot = null; model = null;
        }
        internal void Hide()
        {
            if (pivot) pivot.gameObject.SetActive(false);
            if (bag) bag.gameObject.SetActive(false);
        }
        internal void Begin(Motion motion)
        {
            beatStart = clock;
            if (motion == Motion.Enter) entered = true;
            if (motion == Motion.Approach) approached = true;
            if (motion == Motion.PullAway) released = true;
        }
        static float Smooth(float p) => Mathf.SmoothStep(0,1,Mathf.Clamp01(p));
        internal void Animate(Motion motion, float u, float duration)
        {
            float elapsed = u*duration;
            clock = beatStart + elapsed;
            bool core = motion == Motion.GrabWrist || motion == Motion.PullAway;
            float sample = motion == Motion.GrabWrist ? Split*u :
                motion == Motion.PullAway ? Mathf.Lerp(Split,take.length,u) : released ? take.length : 0f;
            // Remove dialogue offsets first, including constant channels the FBX may not key.
            sy.Reset(); xu.Reset();
            manStage.gameObject.SetActive(true);
            take.SampleAnimation(model,sample);
            sy.Capture(); xu.Capture();
            if (core)
            {
                bag.gameObject.SetActive(false);
                return;
            }

            float distance = !entered ? AtDoor : !approached ? Waiting : released ? AtDoor : 0f;
            if (motion == Motion.Enter) Step(AtDoor,Waiting,Mathf.InverseLerp(.15f,1.78f,elapsed),2);
            else if (motion == Motion.Approach) Step(Waiting,0f,Mathf.InverseLerp(.32f,1.44f,elapsed),1);
            else if (motion == Motion.BlockDoor) Step(0f,AtDoor,Mathf.InverseLerp(.12f,2.32f,elapsed),3);
            else xu.hips.position += along*distance;

            // Keep the whole six-second wrist exchange free of additive motion.
            float fade = released && motion == Motion.BlockDoor ? Smooth(elapsed/.52f) : 1f;
            if (!released && approached && motion == Motion.Pack) fade *= 1f - Smooth((u-.85f)/.15f);
            float pack = entered ? 0f : 1f;
            if (motion == Motion.Enter) pack = 1f - Smooth(elapsed/.78f);
            if (motion == Motion.Cut && released) fade = 1f;
            sy.Breathe(along, clock, fade, pack, motion == Motion.Pack && entered);
            xu.Breathe(-along, clock+.87f, fade, 0f, motion == Motion.Enter || motion == Motion.Approach);
            manStage.gameObject.SetActive(entered);
            // Keep the original chapter prop in the packing beat only.
            bag.gameObject.SetActive(pack > .001f);
            if (bag.gameObject.activeSelf)
            {
                bag.position = sy.hand.position + along*.043f - Vector3.up*.132f;
                bag.rotation = Quaternion.LookRotation(along, Vector3.up);
            }
        }

        // Small alternating steps outside the authored contact clip. Each shoe stays planted until its turn.
        void Step(float start,float end,float t,int cycles)
        {
            float phase = t * cycles;
            int i = Mathf.Min(cycles-1, Mathf.FloorToInt(phase));
            float p = phase-i, a = Smooth(2*p), b = Smooth(2*p-1);
            float stride = (end-start)/cycles;
            float p0 = start+i*stride;
            float offset = p0 + stride * Smooth(p);
            float bob = Mathf.Pow(Mathf.Sin(Mathf.PI*p),2f);
            float liftA = .048f*4f*a*(1-a), liftB = .048f*4f*b*(1-b);
            Vector3 right = along*(p0 + stride*a) + Vector3.up*liftA;
            Vector3 left = along*(p0 + stride*b) + Vector3.up*liftB;
            if (stride>0f) { var temp=left; left=right; right=temp; }
            // Blend the anatomical knee pole out of and back into the FBX stance at step boundaries.
            Vector3 poleR = KneePole(xu.rightThigh, xu.rightKnee, xu.rightFoot);
            Vector3 poleL = KneePole(xu.leftThigh, xu.leftKnee, xu.leftFoot);
            var goalR = xu.rightFoot.position + right;
            var goalL = xu.leftFoot.position + left;
            xu.hips.position += along*offset - Vector3.up*(.042f*bob);
            Reach(xu.rightThigh,xu.rightKnee,xu.rightFoot,goalR,Vector3.Slerp(poleR,-along,.4f*bob));
            Reach(xu.leftThigh,xu.leftKnee,xu.leftFoot,goalL,Vector3.Slerp(poleL,-along,.4f*bob));
        }
        Vector3 KneePole(Transform a, Transform b, Transform c)
        {
            Vector3 v=Vector3.ProjectOnPlane(b.position-a.position,c.position-a.position);
            return v.sqrMagnitude>.000001f ? v.normalized : -along;
        }
        static void Reach(Transform hip,Transform knee,Transform foot,Vector3 goal,Vector3 forward)
        {
            Quaternion sole = foot.rotation;
            Vector3 v = goal-hip.position;
            float a = Vector3.Distance(hip.position,knee.position), b=Vector3.Distance(knee.position,foot.position);
            float d = Mathf.Clamp(v.magnitude,Mathf.Abs(a-b)+.0001f,a+b-.0001f);
            Vector3 n=v.normalized;
            float x=(a*a-b*b+d*d)/(2f*d);
            Vector3 pole=Vector3.ProjectOnPlane(forward,n).normalized;
            Vector3 dest=n*x + pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            hip.rotation=Quaternion.FromToRotation(knee.position-hip.position,dest)*hip.rotation;
            knee.rotation=Quaternion.FromToRotation(foot.position-knee.position,goal-knee.position)*knee.rotation;
            foot.rotation=sole;
        }

        sealed class Performer
        {
            internal readonly Transform hips,hand,leftFoot,rightFoot,leftThigh,rightThigh,leftKnee,rightKnee;
            readonly Transform spine,head,elbow;
            readonly Transform[] driven;
            readonly Quaternion[] rotations;
            Vector3 original;
            bool captured;
            internal Performer(Transform rig)
            {
                Transform B(string key) => KZCastFit61.Bone(rig,key);
                hips=B("Hips"); hand=B("RightHand"); elbow=B("RightForeArm");
                spine=B("Spine1"); head=B("Head");
                leftFoot=B("LeftFoot"); rightFoot=B("RightFoot");
                leftThigh=B("LeftUpLeg"); rightThigh=B("RightUpLeg");
                leftKnee=B("LeftLeg"); rightKnee=B("RightLeg");
                driven = new[]{spine,head,elbow,leftThigh,rightThigh,leftKnee,rightKnee,leftFoot,rightFoot};
                rotations = new Quaternion[driven.Length];
            }
            internal bool Valid => hips && hand && driven.All(t => t != null);
            internal void Capture()
            {
                original=hips.localPosition;
                for (int i=0;i<driven.Length;i++) rotations[i]=driven[i].localRotation;
                captured=true;
            }
            internal void Reset()
            {
                if (!captured) return;
                hips.localPosition=original;
                for (int i=0;i<driven.Length;i++) driven[i].localRotation=rotations[i];
            }
            internal void Breathe(Vector3 forward,float time,float weight,float packing,bool speaking)
            {
                Vector3 pitch=Vector3.Cross(Vector3.up,forward);
                float breath=Mathf.Sin(time*2.31f);
                float nod=speaking ? 1.7f*Mathf.Sin(time*4.35f) : .42f*breath;
                spine.rotation=Quaternion.AngleAxis(weight*(.73f*breath+packing*7f),pitch)*spine.rotation;
                head.rotation=Quaternion.AngleAxis(weight*(nod+packing*14f),pitch)*
                    Quaternion.AngleAxis(weight*2.4f*Mathf.Sin(time*1.8f),Vector3.up)*head.rotation;
                elbow.rotation=Quaternion.AngleAxis(-weight*packing*(22f+5f*Mathf.Sin(time*3.82f)),pitch)*elbow.rotation;
            }
        }
    }
}
