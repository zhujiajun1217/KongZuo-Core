using System.Collections.Generic;
using UnityEngine;

namespace KongZuo
{
    // Positions in metres relative to the authored dressing room anchor.
    // Test once in the blackout. The same rigid transform then holds for the full take.
    internal sealed class KZLive9Room
    {
        internal Vector3 Center { get; private set; }
        readonly List<Bounds> obstacles = new List<Bounds>();
        readonly Vector3 axis, front, eye;
        readonly float size;

        // Conservative swept volumes of the baked clip in the StageOrigin coordinate frame.
        // Local x points to the door, z towards the viewer. Xu enters the shot at frame 366.
        static Bounds Box(float left, float right, float back, float forward, float top)
        {
            Bounds b = new Bounds();
            b.SetMinMax(new Vector3(left,.005f,back),new Vector3(right,top,forward));
            return b;
        }
        static readonly Bounds[] Sweep = {
            Box(-1.51f,-.93f,.23f,.69f,1.01f),     // chair, bag and pull
            Box(-1.64f,-.85f,-.26f,.55f,1.86f),    // packing and turning
            Box(-1.46f,-.17f,-.40f,.39f,1.87f),    // cross to centre
            Box(-.70f,.86f,-.48f,.40f,1.90f),      // dialogue, catch and throw
            Box(.40f,2.02f,-.37f,.39f,1.89f)       // visible entrance and retreat
        };
        static Bounds World(Bounds b, Vector3 center, float scale, Vector3 along, Vector3 front)
        {
            Vector3 p=b.center, e=b.size;
            Vector3 v=center+(along*p.x+Vector3.up*p.y+front*p.z)*scale;
            Vector3 s=new Vector3(Mathf.Abs(along.x)*e.x+Mathf.Abs(front.x)*e.z,e.y,
                                  Mathf.Abs(along.z)*e.x+Mathf.Abs(front.z)*e.z);
            return new Bounds(v,s*scale);
        }
        internal KZLive9Room(KZChapter02Echo owner, Transform stage, Transform origin, Transform door, Transform down)
        {
            Vector3 anchor=owner.argumentOrigin.position;
            Vector3 start=anchor+new Vector3(.21f,0,2.48f);
            Transform root=KZMainlineTheatre.Instance ? KZMainlineTheatre.Instance.transform.Find("Echo1992") : null;
            float threshold=anchor.z+.23f;
            if (root)
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(false))
                {
                    if (!r.enabled || r.forceRenderingOff || r is ParticleSystemRenderer) continue;
                    var b=r.bounds;
                    if (b.max.y < anchor.y+.045f || b.min.y>anchor.y+2.30f ||
                        b.max.x < anchor.x-2.65f || b.min.x>anchor.x+1.8f ||
                        b.max.z < anchor.z-.25f || b.min.z>anchor.z+5.4f) continue;
                    // Whole-building renderers enclose the room, and are not solid boxes.
                    if (b.size.x>3.5f && b.size.z>3.5f) continue;
                    obstacles.Add(b);
                    if (b.min.z<=anchor.z+.40f && b.max.z<=anchor.z+1.25f &&
                        b.max.x>=anchor.x-.7f && b.min.x<=anchor.x+.95f && b.max.y>anchor.y+.35f)
                        threshold=Mathf.Max(threshold,b.max.z+.12f);
                }
            }
            Vector3 raw=door.position-origin.position;
            if (raw.magnitude<.0001f || Mathf.Abs(raw.normalized.y)>.05f)
                throw new System.InvalidOperationException("V9 方向标记异常。");
            float unit=raw.magnitude;
            Vector3 localFront=(down.position-origin.position).normalized;
            float best=float.PositiveInfinity;
            int hits=int.MaxValue;
            Vector3 bestCenter=start, bestAxis=Vector3.back, bestFront=Vector3.left;
            float bestScale=1f;
            foreach (float yaw in new[]{4f,0f,-5f,9f})
            {
                Vector3 dir=Quaternion.Euler(0,yaw,0)*Vector3.back;
                Vector3 face=Quaternion.FromToRotation(raw.normalized,dir)*localFront;
                foreach (float scale in new[]{1f,.98f,.95f})
                foreach (float dx in new[]{0f,-.13f,.13f,-.26f,.26f,-.39f,.39f,-.52f,.52f})
                foreach (float dz in new[]{0f,-.10f,.10f,.22f,.34f,.46f,.58f})
                {
                    Vector3 pos=start+new Vector3(dx,0,dz);
                    pos.z=Mathf.Max(pos.z,threshold+(2.02f*Mathf.Abs(dir.z)+.39f*Mathf.Abs(face.z))*scale+.045f);
                    int count=0;
                    foreach (var slice in Sweep)
                    {
                        Bounds body=World(slice,pos,scale,dir,face);
                        body.Expand(new Vector3(.08f,0,.08f));
                        foreach (var obj in obstacles) if (obj.Intersects(body)) ++count;
                    }
                    float score=count*100f+(pos-start).sqrMagnitude+(1-scale)*6f+Mathf.Abs(yaw-4f)*.009f;
                    if (score>=best) continue;
                    best=score; hits=count; bestCenter=pos; bestAxis=dir; bestFront=face; bestScale=scale;
                }
            }
            Center=bestCenter; axis=bestAxis; front=bestFront; size=bestScale;
            stage.localScale*=size/unit;
            stage.rotation=Quaternion.FromToRotation(raw.normalized,axis);
            stage.position+=Center-origin.position;
            if (hits>0 || obstacles.Count==0)
                Debug.LogWarning("[空座 V9] 化妆间未能确认全部净空，请检查椅背、门框和后退终点。包围盒交叠数 "+hits,owner);
            eye=ChooseCamera();
            obstacles.Clear();
        }

        Vector3 ChooseCamera()
        {
            float best=float.PositiveInfinity;
            Vector3 chosen=Center+front*1.84f+Vector3.up*1.52f;
            Vector3[] check={Point(-1.22f,.91f,.45f), Point(-1.21f,1.59f,.12f),
                Point(-.46f,1.68f,0), Point(.61f,1.68f,0), Point(-.10f,1.24f,-.12f),
                Point(1.77f,1.64f,0), Point(-.44f,.11f,0)};
            foreach (float depth in new[]{1.86f,1.72f,1.58f,2.02f,1.46f})
            foreach (float lateral in new[]{.10f,-.08f,.25f,-.32f,.44f,-.50f})
            foreach (float height in new[]{1.56f,1.68f,1.45f})
            {
                Vector3 p=Center+front*depth+axis*lateral+Vector3.up*height;
                float cost=Mathf.Abs(depth-1.86f)*4+Mathf.Abs(lateral-.10f)+Mathf.Abs(height-1.56f);
                foreach (var b in obstacles)
                {
                    if (b.SqrDistance(p)<.075f) cost+=150;
                    foreach (var target in check)
                    {
                        var delta=target-p;
                        if (b.IntersectRay(new Ray(p,delta),out float hit) && hit<delta.magnitude-.06f)
                            cost+=12;
                    }
                }
                if (cost<best) { best=cost; chosen=p; }
            }
            if (best>=12) Debug.LogWarning("[空座 V9] 相机视线附近有布景，请在 Game 视图核对。");
            return chosen;
        }
        Vector3 Point(float along,float up,float near)
        {
            return Center+(axis*along+Vector3.up*up+front*near)*size;
        }
        static float S(float a,float b,float t) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));
        // Smooth camera moves follow story beats, not individual steps or hand positions.
        internal void Frame(Camera camera, float t)
        {
            float enter=S(6.10f,7.28f,t), walk=S(9.02f,11.1f,t);
            float close=S(18.82f,20.46f,t)*(1f-S(24.16f,25.42f,t));
            float exit=S(24.84f,28.54f,t);
            float x=-1.18f+.88f*enter+.37f*walk-.10f*close+.55f*exit;
            float y=1.03f-.085f*enter+.07f*walk+.26f*close-.055f*exit;
            Vector3 aim=Point(x,y,.20f*(1-enter));
            Quaternion rotation=Quaternion.LookRotation(aim-eye,Vector3.up);
            float aspect=Mathf.Max(camera.aspect,.65f);
            float half=.68f+.075f*enter-.078f*walk-.255f*close+.062f*exit;
            float width=1.0f+.47f*enter-.37f*walk-.29f*close+.50f*exit;
            float tangent=Mathf.Max(half,width/aspect)*size/Mathf.Max(1.15f,Vector3.Dot(eye-Center,front)/1.84f*1.15f);
            camera.transform.SetPositionAndRotation(eye,rotation);
            camera.fieldOfView=Mathf.Clamp(2f*Mathf.Atan(tangent)*Mathf.Rad2Deg,39f,103f);
        }
    }
}
