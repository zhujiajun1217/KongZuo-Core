using UnityEngine;

namespace KongZuo
{
    [DefaultExecutionOrder(150)]
    public sealed class KZFirstPersonHands : MonoBehaviour
    {
        [Header("临时骨骼手臂；可替换为美术FPS Arms")]
        public Animator animator;
        public Transform leftUpper, leftForearm, leftHand, rightUpper, rightForearm, rightHand;
        public Transform leftTarget, rightTarget;
        public Transform[] leftFingers, rightFingers;
        public SkinnedMeshRenderer[] skins;
        [Range(0,1)] public float curl;
        [Range(0,1)] public float poseWeight;
        public KZGripStyle grip;
        Vector3 leftRest=new Vector3(-.25f,-.4f,.2f),rightRest=new Vector3(.25f,-.4f,.2f);
        Quaternion[] fingerBasesLeft, fingerBasesRight;
        Vector3 leftPosition,rightPosition;
        Quaternion leftRotation,rightRotation;
        bool hasTargets;
        public void Show(bool visible)
        {
            foreach (var renderer in skins)
                if (renderer != null) renderer.enabled = visible;
        }
        public void Hide() { Show(false); }
        public void Play(string state) { if(animator!=null&&animator.isActiveAndEnabled&&animator.runtimeAnimatorController!=null)animator.CrossFadeInFixedTime(state,.08f); }
        public void Target(Vector3 left,Quaternion lr,Vector3 right,Quaternion rr,KZGripStyle style)
        { leftPosition=left;rightPosition=right;leftRotation=lr;rightRotation=rr;grip=style;hasTargets=true; }
        void Awake()
        {
            fingerBasesLeft=System.Array.ConvertAll(leftFingers,t=>t.localRotation);
            fingerBasesRight=System.Array.ConvertAll(rightFingers,t=>t.localRotation);
            Hide();
        }
        void LateUpdate()
        {
            if(!hasTargets)return;
            bool left=grip==KZGripStyle.LeftPinch||grip==KZGripStyle.TwoHands;
            bool right=grip!=KZGripStyle.LeftPinch;
            leftTarget.position=left?Vector3.Lerp(transform.TransformPoint(leftRest),leftPosition,poseWeight):transform.TransformPoint(leftRest);
            rightTarget.position=right?Vector3.Lerp(transform.TransformPoint(rightRest),rightPosition,poseWeight):transform.TransformPoint(rightRest);
            leftTarget.rotation=leftRotation;rightTarget.rotation=rightRotation;
            // A small shoulder lean extends the reach without moving the player or camera.
            Lean(leftUpper,leftForearm,leftHand,leftTarget.position,new Vector3(-.24f,-.30f,.02f));
            Lean(rightUpper,rightForearm,rightHand,rightTarget.position,new Vector3(.24f,-.30f,.02f));
            Solve(leftUpper,leftForearm,leftHand,leftTarget.position,transform.TransformPoint(new Vector3(-.7f,-.42f,.12f)));
            Solve(rightUpper,rightForearm,rightHand,rightTarget.position,transform.TransformPoint(new Vector3(.7f,-.42f,.12f)));
            leftHand.rotation=leftRotation;rightHand.rotation=rightRotation;
            Fingers(leftFingers,fingerBasesLeft,left);Fingers(rightFingers,fingerBasesRight,right);
        }
        void Lean(Transform upper,Transform forearm,Transform hand,Vector3 target,Vector3 rest)
        {
            Vector3 origin=transform.TransformPoint(rest);
            float length=Vector3.Distance(upper.position,forearm.position)+Vector3.Distance(forearm.position,hand.position);
            Vector3 delta=target-origin;
            upper.position=origin+delta.normalized*Mathf.Clamp(delta.magnitude-length+.01f,0,.22f);
        }
        void Fingers(Transform[] fingers,Quaternion[] bases,bool active)
        {
            for(int i=0;i<fingers.Length;i++)
            {
                int finger=i/3;
                float angle=(!active?0:curl)*(finger==0?38:75);
                if(grip==KZGripStyle.LeftPinch&&finger>1)angle*=.42f;
                fingers[i].localRotation=bases[i]*Quaternion.Euler(angle,0,0);
            }
        }
        // Two-bone analytic IK. Bones keep their authored lengths and an outward elbow pole.
        static void Solve(Transform upper,Transform lower,Transform hand,Vector3 target,Vector3 pole)
        {
            float a=Vector3.Distance(upper.position,lower.position),b=Vector3.Distance(lower.position,hand.position);
            Vector3 start=upper.position,direction=target-start;
            float distance=Mathf.Clamp(direction.magnitude,.025f,a+b-.001f);
            direction=direction.sqrMagnitude<.00001f?Vector3.forward:direction.normalized;
            Vector3 normal=Vector3.ProjectOnPlane(pole-start,direction).normalized;
            if(normal.sqrMagnitude<.01f)normal=Vector3.up;
            float x=(a*a-b*b+distance*distance)/(2*distance),y=Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            Vector3 elbow=start+direction*x+normal*y;
            upper.rotation=Quaternion.FromToRotation(lower.position-start,elbow-start)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
        }
    }
}
