using System;
using System.Collections.Generic;
using UnityEngine;

namespace KongZuo
{
    // Source heights in metres, measured on the supplied FBX takes, soles to hair.
    internal static class KZCastFit61
    {
        internal const float SoloScale = 1.24f;
        internal const float DuoScale = 2.262f / 1.717f;
        internal const float SeatDrop = .112f;
        internal const string PairPath = "KZCast61/Pair";
        internal const string LookPath = "KZCast61/Looks/";

        internal static Transform Bone(Transform rig, string suffix)
        {
            foreach (var b in rig.GetComponentsInChildren<Transform>(true))
                if (b.name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return b;
            return null;
        }

        internal static int Dress(GameObject model)
        {
            var map = new Dictionary<string, Material>(StringComparer.Ordinal);
            int missing = 0;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
                var slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; ++i)
                {
                    if (!slots[i]) { missing++; continue; }
                    string key = slots[i].name;
                    if (!map.TryGetValue(key, out var mat))
                    {
                        mat = Resources.Load<Material>(LookPath + key);
                        map[key] = mat;
                    }
                    if (mat) slots[i] = mat;
                    else { ++missing; Debug.LogWarning("[空座] 未匹配演出材质 " + key, r); }
                }
                r.sharedMaterials = slots;
            }
            return missing;
        }

        // Restore the raw pose before sampling, even when a channel has no key on this frame.
        internal sealed class SeatSolver
        {
            readonly Transform pelvis;
            readonly Leg left, right;
            Vector3 raw;
            bool applied;
            internal SeatSolver(Transform rig)
            {
                pelvis = Bone(rig, "Hips");
                left = new Leg(rig, "Left");
                right = new Leg(rig, "Right");
            }
            internal bool Ready => pelvis && left.Ready && right.Ready;
            internal void Restore()
            {
                if (!applied) return;
                pelvis.localPosition = raw;
                left.Restore(); right.Restore();
                applied = false;
            }
            internal void Place(float seconds)
            {
                if (!Ready) return;
                float u = Mathf.InverseLerp(82f, 142f, 1f + seconds * 60f);
                if (u <= 0f) return;
                raw = pelvis.localPosition;
                left.Pin(); right.Pin();
                pelvis.position -= Vector3.up * (SeatDrop * u * u * (3f - 2f * u));
                left.Solve(); right.Solve();
                applied = true;
            }
            sealed class Leg
            {
                readonly Transform upper, lower, shoe;
                Quaternion a, b, c, flat;
                Vector3 goal;
                internal Leg(Transform rig, string side)
                {
                    upper = Bone(rig, side + "UpLeg");
                    lower = Bone(rig, side + "Leg");
                    shoe = Bone(rig, side + "Foot");
                }
                internal bool Ready => upper && lower && shoe;
                internal void Pin()
                {
                    a = upper.localRotation; b = lower.localRotation; c = shoe.localRotation;
                    goal = shoe.position; flat = shoe.rotation;
                }
                internal void Restore()
                {
                    upper.localRotation = a; lower.localRotation = b; shoe.localRotation = c;
                }
                internal void Solve()
                {
                    Vector3 hip = upper.position, knee = lower.position;
                    Vector3 ray = goal - hip;
                    float d = ray.magnitude;
                    if (d < .0001f) return;
                    Vector3 axis = ray / d;
                    // Retain the original bend plane and ankle orientation, including axial twist.
                    Vector3 pole = Vector3.ProjectOnPlane(knee - hip, axis);
                    if (pole.sqrMagnitude < 1e-9f) return;
                    float a2 = (knee - hip).sqrMagnitude, b2 = (shoe.position - knee).sqrMagnitude;
                    float x = (d*d + a2 - b2) / (2f*d);
                    Vector3 offset = axis*x + pole.normalized*Mathf.Sqrt(Mathf.Max(0f, a2 - x*x));
                    upper.rotation = Quaternion.FromToRotation(knee - hip, offset) * upper.rotation;
                    lower.rotation = Quaternion.FromToRotation(shoe.position - lower.position,
                        goal - lower.position) * lower.rotation;
                    shoe.rotation = flat;
                }
            }
        }
    }
}
