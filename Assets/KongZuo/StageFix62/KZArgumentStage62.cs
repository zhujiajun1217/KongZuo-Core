using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using static KongZuo.KZPose62;

namespace KongZuo
{
    // Reuse the 6.2 script asset path and GUID so upgrading leaves no duplicate code.
    // The live scene calls this driver directly. Both skeletons are bound before the first shot.
    internal sealed class KZArgument63 : IDisposable
    {
        const string Source="KZCast61/Pair";
        const float Scale=1.23f;
        const float LastFrame=576f;
        readonly KZChapter02Echo owner;
        KZChapter02Director director;
        GameObject model;
        Transform stage, shen, xu, sh, faceA, faceB, outerElbow, wrist, fingers;
        AnimationClip clip;
        Renderer[] xuParts;
        readonly List<Material> refinedMaterials=new List<Material>();
        Camera cam;
        KZEarly62 early;
        Light lamp;
        Vector3 originalLamp;
        bool movedLamp, framed, disposed, opened, sawXu, backing;
        float yaw, pitch, zLimit, roomFloor, frame;
        Vector3 center, towardDoor, eye;
        int packs;
        KZChapter02Motion motion;
        const string Log="[空座 · 双人抓腕] ";

        internal KZArgument63(KZChapter02Echo echo) { owner=echo; }
        internal static AnimationClip GetTake()
        {
            AnimationClip match=null;
            foreach (var c in Resources.LoadAll<AnimationClip>(Source))
            {
                if(!c || c.name.StartsWith("__preview__",StringComparison.OrdinalIgnoreCase)) continue;
                if(Mathf.Abs(c.length-(LastFrame-1)/24f)<.03f) { match=c; break; }
            }
            if(!match) throw new InvalidOperationException("Pair.fbx 缺少 576 帧双人片段。请检查 Import Animation 和片段范围。");
            return match;
        }

        internal static Transform Rig(Transform parent, string prefix)
        {
            // Both actor subtrees may be inactive on entry. Never gate binding on visibility.
            var all=parent.GetComponentsInChildren<Transform>(true);
            foreach(var t in all)
                if(t.name.StartsWith(prefix+"_Rig",StringComparison.OrdinalIgnoreCase) && Bone(t,"Hips")) return t;
            foreach(var t in all)
                if(t.name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase) && Bone(t,"Hips") && Bone(t,"Head")) return t;
            throw new InvalidOperationException("Pair.fbx 缺少 "+prefix+" 骨架，请关闭 Optimize Game Objects 并保留骨骼层级。");
        }

        static Transform Need(Transform rig,string name)
        {
            var t=Bone(rig,name);
            if(!t) throw new InvalidOperationException(rig.name+" 缺少 "+name);
            return t;
        }
        static void ShowBranch(Transform child,Transform stop)
        {
            for(var t=child;t && t!=stop;t=t.parent) if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
        }

        internal void Load()
        {
            director=KZChapter02Director.Current;
            if(!director) director=owner.GetComponentInParent<KZChapter02Director>();
            if(!director || !director.player) throw new InvalidOperationException("场景缺少第二章导演或玩家。");
            cam=director.player.GetComponentInChildren<Camera>();
            if(!cam) throw new InvalidOperationException("找不到玩家相机。");
            early=KZEarly62.Get(director.gameObject);
            var asset=Resources.Load<GameObject>(Source);
            if(!asset) throw new InvalidOperationException("找不到 Resources/KZCast61/Pair.fbx。");
            clip=GetTake();
            roomFloor=owner.argumentOrigin.position.y;
            stage=new GameObject("化妆间 · 双人抓腕演出").transform;
            stage.SetParent(owner.transform,false);
            stage.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            stage.localScale=Vector3.one*Scale;
            model=Object.Instantiate(asset,stage,false);
            model.name="Pair";
            model.SetActive(true);
            foreach(var player in model.GetComponentsInChildren<Animator>(true)) player.enabled=false;
            foreach(var legacy in model.GetComponentsInChildren<Animation>(true)) legacy.enabled=false;
            shen=Rig(model.transform,"ShenYun"); xu=Rig(model.transform,"XuChengshan");
            ShowBranch(shen,stage); ShowBranch(xu,stage);
            sh=Need(shen,"Hips");
            faceA=Need(shen,"Head"); faceB=Need(xu,"Head");
            outerElbow=Need(xu,"LeftForeArm");
            wrist=Need(shen,"LeftHand");
            fingers=Need(xu,"RightHandMiddle1");
            ApplyLooks();
            clip.SampleAnimation(model,0);
            // The FBX carries both actors and the animated bag in the same space.
            // Orient it once. Per-actor offsets would move fingers off the wrist.
            var origin=Need(model.transform,"StageOrigin");
            var axis=Need(model.transform,"DoorAxis").position-origin.position;
            if(Mathf.Abs(axis.magnitude-Scale)>.02f)
                throw new InvalidOperationException("Pair.fbx 导入比例与化妆间不符。");
            towardDoor=Quaternion.Euler(0,4,0)*Vector3.back;
            stage.rotation=Quaternion.FromToRotation(axis.normalized,towardDoor);
            SetRoom();
            stage.position+=center-origin.position;
            lamp=director.echoLight;
            if(lamp) originalLamp=lamp.transform.position;
            if(owner.bag) owner.bag.gameObject.SetActive(false);
            opened=true;
            motion=KZChapter02Motion.Cut;
            Sample(0);
            Debug.Log(Log+"已绑定双人模型、连袖旗袍和包裹。"+clip.name,owner);
        }

        static readonly Dictionary<string, Color> Tints=new Dictionary<string, Color>
        {
            {"Canvas",new Color(.36f,.39f,.32f)}, {"Walnut",new Color(.40f,.23f,.13f)},
            {"DarkWood",new Color(.22f,.13f,.09f)}, {"Cord",new Color(.66f,.08f,.055f)},
            {"Stitch",new Color(.20f,.28f,.30f)}, {"Belt",new Color(.31f,.18f,.105f)},
            {"Pocket",new Color(.38f,.49f,.51f)}, {"Button",new Color(.77f,.76f,.63f)},
            {"Skin_legs",new Color(.91f,.70f,.60f)}, {"IndigoBinding",new Color(.08f,.13f,.41f)},
            {"QipaoPrint",Color.white}
        };

        void ApplyLooks()
        {
            var map=new Dictionary<string,Material>(StringComparer.Ordinal);
            foreach(var m in Resources.LoadAll<Material>("KZCast61/Looks")) if(m)map[m.name]=m;
            var print=Resources.Load<Texture2D>("QingHua");
            if(!print || !map.TryGetValue("Skin_legs",out var basic))
                throw new InvalidOperationException("缺少青花贴图或演出材质。");
            foreach(var item in Tints)
            {
                var copy=new Material(map.TryGetValue(item.Key,out var m) ? m : basic);
                refinedMaterials.Add(copy);
                copy.name=item.Key;
                copy.SetTexture("_BaseMap",item.Key=="QipaoPrint" ? print : Texture2D.whiteTexture);
                copy.SetColor("_BaseColor",item.Value);
                copy.SetFloat("_Smoothness",.21f);
                copy.SetFloat("_Cull",0f);
                copy.DisableKeyword("_NORMALMAP");
                map[item.Key]=copy;
            }
            var man=new List<Renderer>();
            foreach(var part in model.GetComponentsInChildren<Renderer>(true))
            {
                var skin=part as SkinnedMeshRenderer;
                if(skin) skin.updateWhenOffscreen=true;
                if(part.transform.IsChildOf(xu) || (skin && skin.rootBone && skin.rootBone.IsChildOf(xu))
                   || part.name.StartsWith("Xu",StringComparison.Ordinal)) man.Add(part);
                var slots=part.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    if(!slots[i] || !map.TryGetValue(slots[i].name,out var actual))
                        throw new InvalidOperationException("未绑定的演出材质 "+part.name+" / "+slots[i]?.name);
                    slots[i]=actual;
                }
                part.sharedMaterials=slots;
            }
            xuParts=man.ToArray();
            if(xuParts.Length==0 || !KZCastFit61.Bone(model.transform,"ShenYun_ContinuousQipao"))
                throw new InvalidOperationException("化妆间双人模型版本不符。");
        }

        void SetRoom()
        {
            var room=KZMainlineTheatre.Instance ? KZMainlineTheatre.Instance.transform.Find("Echo1992/后台化妆间") : null;
            if(!room && KZMainlineTheatre.Instance)
                room=KZMainlineTheatre.Instance.transform.Find("Echo1992");
            var scenery=room ? room.GetComponentsInChildren<Renderer>(false) : Array.Empty<Renderer>();
            zLimit=16.93f;
            if(scenery.Length==0)
                Debug.LogWarning(Log+"没有取得 1992 化妆间的可见物体，使用项目原坐标预留门侧空间。",owner);
            foreach(var r in scenery)
            {
                if(!r.enabled || r.forceRenderingOff) continue;
                var b=r.bounds;
                if(b.min.z>17.10f || b.max.z>17.95f || b.max.x< -8.10f || b.min.x> -6.45f ||
                   b.max.y<.38f || b.min.y>2.4f) continue;
                zLimit=Mathf.Max(zLimit,b.max.z+.27f);
            }
            // Reserve the entire retreat as well, before moving either actor.
            center=new Vector3(-7.19f,roomFloor,Mathf.Max(19.18f,zLimit+2.22f));
            float best=float.PositiveInfinity;
            foreach(float x in new[]{ -9.04f,-8.91f,-8.76f,-8.61f })
            foreach(float dz in new[]{-.22f,-.04f,-.42f,.16f,.36f,-.63f,.61f})
            {
                Vector3 test=new Vector3(x,roomFloor+1.79f,center.z+dz);
                float cost=5*Mathf.Abs(x+9.04f)+Mathf.Abs(dz+.22f);
                foreach(var r in scenery)
                {
                    if(!r.enabled || r.forceRenderingOff) continue;
                    var box=r.bounds;
                    if(box.max.y<1.05f || box.min.y>roomFloor+2.52f || (box.size.x>3.5f && box.size.z>3.5f)) continue;
                    if(box.SqrDistance(test)<.0729f) cost+=200;
                    foreach(var pt in new[]{center+Vector3.up*1.95f-towardDoor*.6f,center+Vector3.up*2.04f+towardDoor*1.43f,
                                             center+Vector3.up*1.31f-towardDoor*.30f,center+Vector3.up*1.55f})
                    {
                        var d=pt-test;
                        if(box.IntersectRay(new Ray(test,d),out float hit) && hit<d.magnitude-.10f) cost+=33;
                    }
                }
                foreach(var c in Physics.OverlapSphere(test,.23f,~0,QueryTriggerInteraction.Ignore))
                    if(!c.GetComponentInParent<KZFirstPersonPlayer>() && !c.GetComponentInParent<KZInteractable>() &&
                       !c.transform.IsChildOf(owner.transform)) cost+=50;
                if(cost<best) { best=cost; eye=test; }
            }
            if(best>30) Debug.LogWarning(Log+"机位附近有遮挡，请在 Game 里确认。",owner);
        }

        internal void Begin(KZChapter02Motion m)
        {
            motion=m;
            if(m==KZChapter02Motion.Pack) packs++;
            if(m==KZChapter02Motion.Enter) sawXu=true;
            if(m==KZChapter02Motion.BlockDoor) backing=true;
        }

        // Match the existing story beats. Time still belongs to the story director.
        float SourceFrame(float t)
        {
            switch(motion)
            {
                case KZChapter02Motion.Pack:
                    if(packs==1) return Mathf.Lerp(6,55,t);
                    if(packs==2) return Mathf.Lerp(115,180,t);
                    return Mathf.Lerp(284,381,t);
                case KZChapter02Motion.HoldPose: return frame;
                case KZChapter02Motion.Enter: return Mathf.Lerp(55,115,t);
                case KZChapter02Motion.Approach: return Mathf.Lerp(180,284,t);
                case KZChapter02Motion.GrabWrist: return Mathf.Lerp(381,427,t);
                case KZChapter02Motion.PullAway: return Mathf.Lerp(427,511,t);
                case KZChapter02Motion.BlockDoor: return Mathf.Lerp(511,LastFrame,t);
                default: return backing ? LastFrame : Mathf.Lerp(1,6,t);
            }
        }

        internal void Sample(float t)
        {
            if(!opened) return;
            frame=SourceFrame(t);
            clip.SampleAnimation(model,Mathf.Min(clip.length-.0001f,(frame-1)/24f));
            foreach(var part in xuParts) if(part)part.forceRenderingOff=!sawXu;
#if UNITY_EDITOR
            CheckRetreat(t);
#endif
            if(lamp)
            {
                movedLamp=true;
                lamp.transform.position=center+new Vector3(-1.18f,2.28f,.24f);
            }
        }

        float Fit(Quaternion inv,Vector3 pt,float margin=.29f)
        {
            Vector3 local=inv*(pt-eye);
            if(local.z<.15f) return 0;
            return Mathf.Max(local.y/(.86f*local.z),(Mathf.Abs(local.x)+margin)/(.91f*local.z*Mathf.Max(cam.aspect,.72f)));
        }

        internal void Frame()
        {
            if(!opened || !cam || !early || !director || !director.IsEcho) return;
            var ct=cam.transform;
            if(!framed) { framed=true; yaw=ct.eulerAngles.y; pitch=ct.eulerAngles.x; }
            float lookX=Mathf.DeltaAngle(yaw,ct.eulerAngles.y),lookY=Mathf.DeltaAngle(pitch,ct.eulerAngles.x);
            float mix=S(55,85,frame);
            var pair=(faceA.position+faceB.position)*.5f-Vector3.up*.36f;
            var solo=Vector3.Lerp(sh.position,faceA.position,.42f)+towardDoor*.10f;
            var aim=Vector3.Lerp(solo,pair,mix);
            var basis=Quaternion.LookRotation(aim-eye,Vector3.up);
            var inv=Quaternion.Inverse(basis);
            float tangent=Mathf.Lerp(.48f,.58f,mix);
            tangent=Mathf.Max(tangent,Fit(inv,faceA.position+Vector3.up*.30f));
            if(sawXu)
            {
                tangent=Mathf.Max(tangent,mix*Fit(inv,faceB.position+Vector3.up*.30f));
                tangent=Mathf.Max(tangent,mix*Fit(inv,outerElbow.position,.12f));
            }
            float detail=S(395,407,frame)*(1-S(440,459,frame));
            var grip=Vector3.Lerp(wrist.position,fingers.position,.32f);
            basis=Quaternion.Slerp(basis,Quaternion.LookRotation(grip-eye,Vector3.up),detail);
            float wide=Mathf.Clamp(2*Mathf.Rad2Deg*Mathf.Atan(tangent),47,95);
            float close=2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Max(.295f,.46f/cam.aspect)/Mathf.Max(.5f,(grip-eye).magnitude));
            early.Capture(cam);
            ct.SetPositionAndRotation(eye,Quaternion.AngleAxis(lookX,Vector3.up)*basis*Quaternion.Euler(lookY,0,0));
            cam.fieldOfView=Mathf.Lerp(wide,close,detail);
        }
#if UNITY_EDITOR
        // Only the disposable in-game checkpoint review pays for mesh sampling.
        // This reports distance to the conservative door plane, not triangle/triangle collision.
        Mesh baked;
        SkinnedMeshRenderer[] skins;
        readonly List<Vector3> vertices = new List<Vector3>();
        float meshMargin = float.PositiveInfinity;
        int checkpoint = -1, sampled;
        bool review = UnityEditor.SessionState.GetBool("KZ.InGameReview.Active",false);
        void CheckRetreat(float t)
        {
            if (!review || !sawXu || (motion!=KZChapter02Motion.Cut && motion!=KZChapter02Motion.BlockDoor &&
                            motion!=KZChapter02Motion.Enter)) return;
            int key=100*(int)motion+Mathf.FloorToInt(t*4);
            if (key==checkpoint) return;
            checkpoint=key;
            try
            {
                if(!baked)
                {
                    baked=new Mesh { name="临时测量",hideFlags=HideFlags.HideAndDontSave };
                    skins=Array.ConvertAll(xuParts,part=>part as SkinnedMeshRenderer);
                }
                bool any=false;
                foreach(var skin in skins)
                {
                    if(!skin || !skin.enabled || skin.forceRenderingOff || !skin.gameObject.activeInHierarchy ||
                        !skin.sharedMesh || skin.sharedMesh.vertexCount<20) continue;
                    baked.Clear();
                    skin.BakeMesh(baked,false);
                    baked.GetVertices(vertices);
                    var world=skin.transform.localToWorldMatrix;
                    foreach(var v in vertices)
                    {
                        float z=world.m20*v.x+world.m21*v.y+world.m22*v.z+world.m23;
                        meshMargin=Mathf.Min(meshMargin,z-zLimit);
                        any=true;
                    }
                }
                if(any) sampled++;
            }
            catch(Exception e)
            {
                review=false;
                Debug.LogWarning(Log+"已停用网格抽查，演出继续。"+e.Message,owner);
            }
        }
#endif

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(early) early.Release();
            if(movedLamp && lamp) lamp.transform.position=originalLamp;
            if(stage) { stage.gameObject.SetActive(false); Object.Destroy(stage.gameObject); }
            foreach(var material in refinedMaterials) if(material) Object.Destroy(material);
            refinedMaterials.Clear();
#if UNITY_EDITOR
            if(baked) Object.Destroy(baked);
            if(sampled>0)
            {
                string result=Log+"许承山蒙皮抽查 "+sampled+" 帧，距门侧保护线最小余量 "+meshMargin.ToString("F3")+" m。";
                if(meshMargin<0) Debug.LogWarning(result+" 有顶点超过保护线。",owner);
                else Debug.Log(result,owner);
            }
#endif
            opened=false;
        }
    }
}
