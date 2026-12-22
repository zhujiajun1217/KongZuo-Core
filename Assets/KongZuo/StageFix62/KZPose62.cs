using System;
using System.Collections.Generic;
using UnityEngine;

namespace KongZuo
{
    // The original take is sampled without the previous frame's IK or staging.
    internal sealed class KZPose62
    {
        struct Local
        {
            public Transform t;
            public Vector3 p, s;
            public Quaternion r;
        }
        readonly List<Local> values = new List<Local>(40);
        internal void Save(Transform t)
        {
            if (t) values.Add(new Local { t=t, p=t.localPosition, r=t.localRotation, s=t.localScale });
        }
        internal void Restore()
        {
            for (int i = values.Count - 1; i >= 0; --i)
            {
                Local v = values[i];
                if (!v.t) continue;
                v.t.localScale = v.s; v.t.localPosition = v.p; v.t.localRotation = v.r;
            }
            values.Clear();
        }
        internal static Transform Bone(Transform root, string end)
        {
            if (!root) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                int dot = n.LastIndexOf('.');
                if (dot >= 0 && int.TryParse(n.Substring(dot+1), out _)) n = n.Substring(0,dot);
                if (n.EndsWith(end, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }
        internal static float S(float a, float b, float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));

        internal static void Reach(Transform arm, Transform elbow, Transform hand, Vector3 wrist,
            Quaternion rotation, Vector3 bend, float weight)
        {
            var p = arm.position;
            float u = Vector3.Distance(p,elbow.position), v = Vector3.Distance(elbow.position,hand.position);
            Vector3 ray = wrist - p;
            if (u < .001f || v < .001f || ray.sqrMagnitude < 1e-8f) return;
            var d = ray.normalized;
            var pole = Vector3.ProjectOnPlane(bend, d);
            if (pole.sqrMagnitude < .00001f) pole = Vector3.ProjectOnPlane(elbow.position-p,d);
            if (pole.sqrMagnitude < .00001f) return;
            float length = Mathf.Clamp(ray.magnitude, Mathf.Abs(u-v)+.0001f, u+v-.0001f);
            float x = (length*length + u*u - v*v) / (2*length);
            var mid = p + d*x + pole.normalized*Mathf.Sqrt(Mathf.Max(0,u*u-x*x));
            var a = arm.localRotation; var b = elbow.localRotation; var c = hand.localRotation;
            arm.rotation = Quaternion.FromToRotation(elbow.position-p,mid-p) * arm.rotation;
            elbow.rotation = Quaternion.FromToRotation(hand.position-elbow.position,p+d*length-elbow.position)*elbow.rotation;
            hand.rotation = rotation;
            if (weight < 1)
            {
                arm.localRotation = Quaternion.Slerp(a,arm.localRotation,weight);
                elbow.localRotation = Quaternion.Slerp(b,elbow.localRotation,weight);
                hand.localRotation = Quaternion.Slerp(c,hand.localRotation,weight);
            }
        }
    }

    internal sealed class KZArm62
    {
        internal readonly Transform upper, elbow, hand;
        readonly Transform middle, index, pinky;
        readonly Transform[,] fingers = new Transform[4,3];
        readonly float side;
        internal KZArm62(Transform rig, string prefix)
        {
            side = prefix=="Right" ? 1 : -1;
            upper = KZPose62.Bone(rig,prefix+"Arm");
            elbow = KZPose62.Bone(rig,prefix+"ForeArm");
            hand = KZPose62.Bone(rig,prefix+"Hand");
            var names = new [] {"Index","Middle","Ring","Pinky"};
            for(int i=0;i<4;i++) for(int j=0;j<3;j++)
                fingers[i,j] = KZPose62.Bone(hand,prefix+"Hand"+names[i]+(j+1));
            index = fingers[0,0]; middle = fingers[1,0]; pinky = fingers[3,0];
        }
        internal bool Valid => upper && elbow && hand;
        internal void Touch(KZPose62 pose, Vector3 point, Vector3 aim, Vector3 into,
            Vector3 pole, float weight, float curl, float scale)
        {
            if (!Valid || weight <= .0001f) return;
            pose.Save(upper); pose.Save(elbow); pose.Save(hand);
            Quaternion rot = hand.rotation;
            var fingertip = aim.normalized;
            var palm = Vector3.ProjectOnPlane(into,fingertip).normalized;
            var wrist = point - fingertip * (.094f*scale);
            if (index && pinky && middle)
            {
                Vector3 along = middle.position-hand.position;
                var inward = side * Vector3.Cross(along,index.position-pinky.position);
                if (inward.sqrMagnitude > 1e-10f && palm.sqrMagnitude > .1f)
                {
                    Quaternion turn = Quaternion.LookRotation(fingertip,palm) *
                                      Quaternion.Inverse(Quaternion.LookRotation(along,inward));
                    rot = turn*rot;
                    wrist = point - turn*along*.82f - palm*(.023f*scale);
                }
            }
            KZPose62.Reach(upper,elbow,hand,wrist,rot,pole,weight);
            if (!middle || !index || !pinky) return;
            // Flex the finger chain around the fold, using the loaded hand's own axes.
            for(int i=0;i<4;i++)
            {
                for(int j=0;j<2;j++)
                {
                    var a = fingers[i,j]; var b = fingers[i,j+1];
                    if (!a || !b) continue;
                    pose.Save(a);
                    float rad = ((j==0 ? 8f+20f*curl : 22f+39f*curl)+i*2f)*Mathf.Deg2Rad;
                    Vector3 goal = fingertip*Mathf.Cos(rad) + palm*Mathf.Sin(rad);
                    var to = Quaternion.FromToRotation(b.position-a.position,goal)*a.rotation;
                    a.rotation = Quaternion.Slerp(a.rotation,to,weight*.92f);
                }
            }
        }
    }
}
