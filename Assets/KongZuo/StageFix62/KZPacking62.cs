using UnityEngine;
using static KongZuo.KZPose62;

namespace KongZuo
{
    internal sealed class KZPacking62
    {
        readonly KZArm62 left, right;
        readonly Transform hips, chest, head, neck;
        readonly KZParcel62 parcel = new KZParcel62();
        int packs;
        bool free, entering, approach;
        float carry, priorCarry;
        readonly Vector3 up = Vector3.up;

        internal KZPacking62(Transform shen)
        {
            left = new KZArm62(shen,"Left"); right = new KZArm62(shen,"Right");
            hips = Bone(shen,"Hips"); chest = Bone(shen,"Spine2");
            head = Bone(shen,"Head"); neck = Bone(shen,"Neck");
        }
        internal bool Valid => left.Valid && right.Valid && hips && chest;
        internal void Load(Transform owner) => parcel.Create(owner);
        internal void Close() => parcel.Dispose();
        internal void Begin(KZChapter02Motion motion)
        {
            if (motion==KZChapter02Motion.Pack) packs++;
            if (motion==KZChapter02Motion.Enter) entering=true;
            if (motion==KZChapter02Motion.Approach) approach=true;
            if (motion==KZChapter02Motion.GrabWrist || motion==KZChapter02Motion.PullAway ||
                motion==KZChapter02Motion.BlockDoor) free=true;
            priorCarry=carry;
        }

        internal void Sample(KZPose62 pose, KZChapter02Motion motion, float t)
        {
            var lateral = Vector3.ProjectOnPlane(right.upper.position-left.upper.position,up);
            if (lateral.sqrMagnitude < .001f) return;
            var R = lateral.normalized;
            var F = Vector3.Cross(R,up).normalized;
            float size = Mathf.Clamp((Vector3.Distance(left.upper.position,left.elbow.position)+
                                  Vector3.Distance(left.elbow.position,left.hand.position))/.65f, .72f,1.2f);
            bool pack=motion==KZChapter02Motion.Pack;
            float u = packs==0 ? 0 : (packs==1 && pack ? t : 1);
            float lift = S(.01f,.22f,u) - S(.68f,.90f,u);
            float smooth = S(.13f,.31f,u) - S(.32f,.47f,u);
            float gather = S(.31f,.49f,u);
            float pull = S(.52f,.66f,u)-S(.69f,.86f,u);
            float press = S(.68f,.79f,u)-S(.80f,.94f,u);
            float again = packs==2 && pack ? Mathf.Sin(t*Mathf.PI) : 0;
            if (free) carry=1;
            else if (pack && (packs>=3 || approach)) carry = Mathf.Lerp(priorCarry,1,S(.22f,.81f,t));
            float arm = 1-S(.80f,.985f,carry);
            float focus = entering ? (motion==KZChapter02Motion.Enter ? 1-S(0,.29f,t) : 0) :
                          (pack ? .68f+.32f*lift : .68f*S(.30f,.96f,t));
            if (free) focus=0;
            if (focus > .001f)
            {
                pose.Save(chest);
                chest.rotation = Quaternion.AngleAxis(6*focus,R)*chest.rotation;
                if (head && neck)
                {
                    pose.Save(neck); pose.Save(head);
                    var toward=hips.position+size*(up*.22f+F*.38f)-head.position;
                    float bend=Mathf.Clamp(36f-Vector3.SignedAngle(F,Vector3.ProjectOnPlane(head.position-neck.position,R),R)-90f,0,23);
                    bend=Mathf.Min(bend,Vector3.Angle(toward,F)*.5f);
                    neck.rotation = Quaternion.AngleAxis(.45f*bend*focus,R)*neck.rotation;
                    head.rotation = Quaternion.AngleAxis(.55f*bend*focus,R)*head.rotation;
                }
            }
            float tighten = .13f+.73f*press+.16f*again+.18f*S(.88f,1,u);
            float l = .08f+.90f*pull, r=.08f+.22f*smooth+.88f*pull;
            float swing=Mathf.Sin(carry*Mathf.PI);
            // A diagonal shoulder strap takes the load, leaving both hands free before the wrist grab.
            float x = Mathf.Lerp(0,.302f,carry)+.204f*swing+.09f*S(.39f,.72f,carry)*(1-S(.8f,1f,carry));
            float z = Mathf.Lerp(.351f,-.318f,carry)+.104f*swing;
            float y = Mathf.Lerp(.114f,-.195f,carry)+.055f*lift+.036f*pull-.034f*press+.021f*again;
            var center = hips.position + size*(R*x+up*y+F*z);
            var rot=Quaternion.LookRotation(F,up)*Quaternion.Euler(-5+6*press,127*carry,-5+6*lift+4*again-6*swing);
            var bag = parcel.root;
            bag.SetPositionAndRotation(center,rot);
            bag.localScale=Vector3.one*size;
            parcel.Shape(l,r,tighten);
            parcel.Strap(left.upper.position, hips.position, chest.position, R, F, size, carry);
            if (arm <= .0001f) return;
            float reachR = Mathf.Max(S(.02f,.17f,u),again);
            float reachL = gather;
            float relax = S(.85f,.99f,u);
            // Hands start under the sides. Right smooths the outer flap, left gathers its corner.
            // They take separate ends, draw apart, press down together and return to support.
            float rightOn = Mathf.Clamp01(reachR-.80f*relax+.50f*again+.80f*S(0,.3f,carry));
            float leftOn = Mathf.Clamp01(reachL-.91f*relax);
            var lp = Vector3.Lerp(new Vector3(-.262f,-.026f,.023f),
                new Vector3(-.079f-.083f*l,.189f+.027f*l-.026f*tighten,-.014f),leftOn);
            var rp = Vector3.Lerp(new Vector3(.262f,-.027f,.025f),
                new Vector3(.076f+.079f*r-.054f*smooth,.195f+.030f*r-.030f*tighten-.058f*smooth,.043f+.086f*smooth),rightOn);
            lp.x-=.068f*Mathf.Sin(leftOn*Mathf.PI);
            rp.x+=.063f*Mathf.Sin(rightOn*Mathf.PI);
            lp.y+=.081f*Mathf.Sin(leftOn*Mathf.PI);
            rp.y+=.084f*Mathf.Sin(rightOn*Mathf.PI);
            float lw = (1-S(.40f,.68f,carry))*(1-S(.16f,.54f,carry));
            var outL=Vector3.Lerp(new Vector3(.97f,.27f,-.12f),Vector3.down,leftOn);
            var outR=Vector3.Lerp(new Vector3(-.97f,.27f,-.12f),Vector3.down,rightOn);
            var dirL=Vector3.Lerp(new Vector3(.21f,-.15f,.95f),new Vector3(1,-.25f,.30f),leftOn);
            var dirR=Vector3.Lerp(new Vector3(-.21f,-.15f,.95f),new Vector3(-1,-.25f,.30f),rightOn);
            left.Touch(pose,bag.TransformPoint(lp),rot*dirL,rot*outL,-R*.85f-up*.82f-F*.54f,
                lw,.24f+.62f*pull+.37f*carry,size);
            // Unhook from above and clear the soft end before lowering the wrist.
            float shift=S(.41f,.66f,carry), drop=S(.64f,.91f,carry);
            Vector3 target=hips.position+size*(R*(.412f-.045f*drop)+up*(.123f-.176f*drop)+F*(.314f-.067f*drop));
            var palmPoint=Vector3.Lerp(bag.TransformPoint(rp),target,shift);
            var aim=Vector3.Lerp(rot*dirR,.58f*F-.77f*up-.20f*R,shift);
            var into=Vector3.Lerp(rot*outR,-R-.20f*up,shift);
            right.Touch(pose,palmPoint,aim,into,R*.85f-up*.82f-F*.54f,
                arm,.24f+.62f*pull+.37f*carry,size);
        }
    }
}
