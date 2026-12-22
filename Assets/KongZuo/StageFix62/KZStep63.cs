using UnityEngine;
using static KongZuo.KZPose62;

namespace KongZuo
{
    // 6.3.2. Applied only to Xu, after sampling Pair and before the original room guard.
    // All goals are reconstructed from the current sample so a seek or a pause is safe.
    internal sealed class KZStep63
    {
        const float WaitingMark = .29f; // KZArgument63.Near, also used by the intervening Pack
        readonly Transform hips, spine, neck;
        readonly Leg left, right;
        readonly Arm leftArm, rightArm;
        internal float Distance { get; private set; }

        internal KZStep63(Transform rig, Transform pelvis)
        {
            hips = pelvis;
            spine = Bone(rig, "Spine");
            neck = Bone(rig, "Neck");
            left = new Leg(rig, "Left");
            right = new Leg(rig, "Right");
            leftArm = new Arm(rig, "Left", -1f);
            rightArm = new Arm(rig, "Right", 1f);
#if UNITY_EDITOR
            Debug.Log("[空座 6.3.2] 许成山步态已加载", rig);
#endif
        }

        // One acceleration and one stop for the entire move. No stop on a foot exchange.
        static float Travel(float t)
        {
            const float ramp = .21f;
            if (t < ramp) return t*t / (2f*ramp*(1f-ramp));
            if (t > 1f-ramp) return 1f - (1f-t)*(1f-t) / (2f*ramp*(1f-ramp));
            return (t-.5f*ramp) / (1f-ramp);
        }

        static float Arch(float t)
        {
            if (t <= 0f || t >= 1f) return 0f;
            float s = Mathf.Sin(Mathf.PI*t);
            return s*s;
        }

        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).normalized;

        void Translate(KZPose62 pose, Vector3 along)
        {
            if (Mathf.Abs(Distance) < .00001f) return;
            pose.Save(hips);
            hips.position += along*Distance;
        }

        internal void Move(KZPose62 pose, Vector3 along, float from, float to, float u)
        {
            // Keep the director's eased time and the camera's original pan intact.
            Distance = Mathf.Lerp(from, to, u);
            bool hold = Mathf.Approximately(from, to);
            bool waiting = hold && Mathf.Approximately(from, WaitingMark);
            bool entering = !hold && from > to && to > 0f;
            bool back = !hold && to > from;
            bool single = !entering && !back;
            if ((hold && !waiting) || !left.Valid || !right.Valid || !spine || !neck)
            {
                Translate(pose, along);
                return;
            }

            float edge = back ? .13f : .08f;
            float t = waiting ? 0f : Mathf.InverseLerp(edge, 1f-edge, u);
            // Return literally to the source pose before the wrist beat and after backing up.
            if (single && t >= 1f) return;
            if (back && (u <= 0f || u >= 1f))
            {
                Translate(pose, along);
                return;
            }

            var across = Vector3.Cross(Vector3.up, -along).normalized;
            float travel = Travel(t);
            float first = single ? Mathf.InverseLerp(.12f,.83f,t) : Mathf.InverseLerp(.015f,.475f,t);
            float second = single ? 0f : Mathf.InverseLerp(.525f,.985f,t);
            float a = S(0,1,first), b = S(0,1,second);
            float airR = Arch(first), airL = Arch(second);
            float turn, lower, arms;
            float d = Mathf.Lerp(from, to, travel);

            if (entering)
            {
                // Right, then left. Put the left foot on its final mark now.
                float stride = from-to;
                left.Aim(pose, along, across, stride*(1f-b), -.065f*(1f-b)-.024f*airL,
                         .85f*(1f-b), second, false);
                right.Aim(pose, along, across, 2f*to+stride*(1f-a), .052f+.015f*airR,
                          1f, first, false);
                turn = .91f-.20f*a+.20f*b;
                lower = .014f+.003f*Arch(t)-.011f*(airL+airR);
                arms = 1f-S(.61f,1f,u);
            }
            else if (back)
            {
                // Take two backward steps. Turn back into the recorded stance about the heel.
                float swivel = S(0,.73f,first)*(1f-S(.68f,1f,t));
                left.Aim(pose, along, across, to*b, -.064f*airL, .72f*airL, second, true);
                right.Aim(pose, along, across, to*a, .05f*airR, swivel, first, true, -.052f);
                turn = S(.05f,.46f,t)-S(.54f,.97f,t);
                lower = .034f*Arch(t)-.013f*(airL+airR);
                arms = S(0,.27f,u)*(1f-S(.72f,1f,u));
            }
            else
            {
                // Pack holds exactly the last Enter stance. Only the right foot advances on Approach.
                left.Aim(pose, along, across, 0, 0, 0, 0, false);
                right.Aim(pose, along, across, 2f*from*(1f-a), .052f*(1f-a)+.025f*airR,
                          1f-S(.47f,.98f,first), first, false);
                turn = .91f*(1f-S(.14f,.88f,t));
                lower = .014f*(1f-travel)-.005f*airR;
                arms = 0f;
            }

            // Face the path through the pelvis, keeping the actor's gaze on his partner.
            var line = Flat(right.upper.position-left.upper.position);
            var yaw = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(line,across),turn);
            var chest = Quaternion.Slerp(Quaternion.identity,yaw,.43f);
            pose.Save(hips);
            pose.Save(spine);
            pose.Save(neck);
            var spineRotation = spine.rotation;
            var neckRotation = neck.rotation;
            hips.rotation = yaw*hips.rotation;
            Vector3 shift = along*d + across*(.029f*(airL-airR));
            float height = Mathf.Min(-lower, Mathf.Min(left.Limit(shift),right.Limit(shift)));
            hips.position += shift + Vector3.up*height;
            spine.rotation = chest*spineRotation;
            neck.rotation = neckRotation;
            left.Plant();
            right.Plant();

            if (!leftArm.Valid || !rightArm.Valid) return;
            Vector3 side = Flat(rightArm.upper.position-leftArm.upper.position);
            Vector3 forward = Vector3.Cross(side,Vector3.up);
            if (arms > .0001f)
            {
                float swing = Vector3.Dot(left.goal-right.goal,along) * (back ? .31f : .50f);
                leftArm.Swing(pose, -side, forward, .035f+swing, arms);
                rightArm.Swing(pose, side, forward, .035f-swing, arms);
            }
            // Clear the moving thigh as the hands enter or leave the talking pose.
            if (entering) leftArm.Guide(pose, -side*(.037f*airL));
            else rightArm.Guide(pose, forward*(.065f*(single ? Arch(t) : Mathf.Sin(Mathf.PI*arms))));
        }

        sealed class Leg
        {
            internal readonly Transform upper;
            readonly Transform knee, foot, toe;
            internal Vector3 goal;
            Vector3 pole;
            Quaternion rotation;
            float reach;

            internal Leg(Transform rig, string prefix)
            {
                upper = Bone(rig,prefix+"UpLeg");
                knee = Bone(rig,prefix+"Leg");
                foot = Bone(rig,prefix+"Foot");
                toe = Bone(rig,prefix+"ToeBase");
            }
            internal bool Valid => upper && knee && foot && toe;

            internal void Aim(KZPose62 pose, Vector3 along, Vector3 across, float distance,
                              float width, float facing, float flight, bool back, float pivot = 0f)
            {
                pose.Save(upper);
                pose.Save(knee);
                pose.Save(foot);
                Vector3 start = foot.position;
                Vector3 original = Flat(toe.position-start);
                var yaw = Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(original,-along),facing);
                Vector3 direction = yaw*original;
                pole = yaw*Vector3.ProjectOnPlane(knee.position-upper.position,start-upper.position);
                if (pole.sqrMagnitude < .00001f) pole = direction;
                reach = Vector3.Distance(upper.position,knee.position)+Vector3.Distance(knee.position,start)-.0015f;

                // Roll about the sole, using the toe on push-off and the heel on landing.
                bool toeDown = (flight < .5f) != back;
                float pitch = (toeDown ? -.185f : .123f)*Arch(Mathf.Repeat(flight*2f,1f));
                var roll = Quaternion.FromToRotation(direction, direction+Vector3.up*pitch);
                Vector3 contact = direction*(toeDown ? .19f : -.067f)-Vector3.up*.097f;
                goal = start + along*distance + across*width + (original-direction)*pivot
                     + Vector3.up*(.048f*Arch(flight)) + (contact-roll*contact);
                rotation = roll*yaw*foot.rotation;
            }

            internal float Limit(Vector3 shift)
            {
                Vector3 v = goal-upper.position-shift;
                return v.y + Mathf.Sqrt(Mathf.Max(0f,reach*reach-v.x*v.x-v.z*v.z));
            }

            internal void Plant() => Reach(upper,knee,foot,goal,rotation,pole,1f);
        }

        sealed class Arm
        {
            internal readonly Transform upper;
            readonly Transform elbow, hand, middle, index, pinky;
            readonly float sign;
            internal Arm(Transform rig, string prefix, float side)
            {
                upper = Bone(rig,prefix+"Arm");
                elbow = Bone(rig,prefix+"ForeArm");
                hand = Bone(rig,prefix+"Hand");
                middle = Bone(rig,prefix+"HandMiddle1");
                index = Bone(rig,prefix+"HandIndex1");
                pinky = Bone(rig,prefix+"HandPinky1");
                sign = side;
            }
            internal bool Valid => upper && elbow && hand;

            internal void Guide(KZPose62 pose, Vector3 offset)
            {
                if (offset.sqrMagnitude < 1e-10f) return;
                pose.Save(upper);
                Vector3 ray = hand.position-upper.position;
                upper.rotation = Quaternion.FromToRotation(ray,ray+offset)*upper.rotation;
            }

            internal void Swing(KZPose62 pose, Vector3 outward, Vector3 forward, float amount, float weight)
            {
                pose.Save(upper);
                pose.Save(elbow);
                pose.Save(hand);
                float length = Vector3.Distance(upper.position,elbow.position)
                             + Vector3.Distance(elbow.position,hand.position);
                float space = .15f+.16f*(1f-weight);
                Vector3 wrist = upper.position + (Vector3.down+outward*space+forward*amount).normalized
                                * Mathf.Max(0f,length-.014f);
                Quaternion rotation = hand.rotation;
                if (middle && index && pinky)
                {
                    Vector3 fingers = middle.position-hand.position;
                    Vector3 palm = sign*Vector3.Cross(fingers,index.position-pinky.position);
                    if (palm.sqrMagnitude > 1e-10f)
                    {
                        Vector3 direction = (Vector3.down+outward*.24f+forward*(amount+.11f)).normalized;
                        rotation = Quaternion.LookRotation(direction,-outward)
                                 * Quaternion.Inverse(Quaternion.LookRotation(fingers,palm))*rotation;
                    }
                }
                Reach(upper,elbow,hand,wrist,rotation,outward*.37f-forward,weight);
            }
        }
    }
}
