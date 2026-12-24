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
        const float Scale=2.262f/1.717f;
        const float Walk=.91f;
        const float Near=.29f;
        readonly KZChapter02Echo owner;
        readonly KZPose62 pose=new KZPose62();
        KZChapter02Director director;
        GameObject model;
        Transform stage, shen, xu, sh, xh, faceA, faceB, outerElbow;
        KZPacking62 hands;
        KZStep63 feet;
        AnimationClip clip;
        Renderer[] xuParts;
        readonly List<Material> refinedMaterials=new List<Material>();
        Camera cam;
        KZEarly62 early;
        Light lamp;
        Vector3 originalLamp;
        bool movedLamp, framed, disposed, opened, sawXu, backing;
        float yaw, pitch, zLimit, roomFloor;
        Vector3 center, towardDoor, eye, firstAim, twoAim;
        int packs;
        float mix;
        KZChapter02Motion motion;
        readonly List<Transform> boundary=new List<Transform>();
        float clearance=float.PositiveInfinity;
        const string Log="[空座 6.3] ";

        internal KZArgument63(KZChapter02Echo echo) { owner=echo; }
        internal static AnimationClip GetTake()
        {
            AnimationClip match=null;
            foreach (var c in Resources.LoadAll<AnimationClip>(Source))
            {
                if(!c || c.name.StartsWith("__preview__",StringComparison.OrdinalIgnoreCase)) continue;
                if(Mathf.Abs(c.length-5.8f)<.08f) { match=c; break; }
            }
            if(!match) throw new InvalidOperationException("Pair.fbx 缺少 5.8 秒双人片段。请检查 Import Animation 和片段范围。");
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
            stage=new GameObject("KZ 6.3 · 化妆间双人演出").transform;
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
            sh=Need(shen,"Hips"); xh=Need(xu,"Hips");
            faceA=Need(shen,"Head"); faceB=Need(xu,"Head");
            outerElbow=Need(xu,"LeftForeArm");
            hands=new KZPacking62(shen);
            if(!hands.Valid) throw new InvalidOperationException("沈芸的双臂骨骼不完整。");
            feet=new KZStep63(xu,xh);
            foreach(var rig in new[]{shen,xu}) foreach(var name in new[]{"Hips","Head","Spine2",
                "LeftArm","RightArm","LeftForeArm","RightForeArm","LeftHand","RightHand",
                "LeftHandMiddle3","RightHandMiddle3","LeftFoot","RightFoot","LeftToeBase","RightToeBase"})
            {
                var joint=Bone(rig,name);
                if(joint) boundary.Add(joint);
            }
            ApplyLooks();
            clip.SampleAnimation(model,0);
            Vector3 across=Vector3.ProjectOnPlane(xh.position-sh.position,Vector3.up);
            if(across.magnitude<.5f || across.magnitude>2f)
                throw new InvalidOperationException("Pair.fbx 角色间距异常。检查模型的 Scale Factor 与原 6.1 导入设置。");
            // The wrapper owns only yaw and translation. Sampling the child cannot overwrite them.
            towardDoor=Quaternion.Euler(0,4,0)*Vector3.back;
            stage.rotation=Quaternion.FromToRotation(across.normalized,towardDoor);
            SetRoom();
            Vector3 pivot=(sh.position+xh.position)*.5f;
            stage.position+=center-Vector3.ProjectOnPlane(pivot,Vector3.up);
            firstAim=Vector3.Lerp(sh.position,faceA.position,.45f)+towardDoor*.09f;
            firstAim.y=roomFloor+1.48f;
            hands.Load(owner.transform);
            lamp=director.echoLight;
            if(lamp) originalLamp=lamp.transform.position;
            if(owner.bag) owner.bag.gameObject.SetActive(false);
            opened=true;
            Debug.Log(Log+"Pair 已接管争执，双手和梅花包袱已绑定，门侧保护线 Z="+zLimit.ToString("F2")+"，相机 "+eye,owner);
        }

        void ApplyLooks()
        {
            var looks=new Dictionary<string,Material>(StringComparer.OrdinalIgnoreCase);
            var refined=new Dictionary<Material,Material>();
            foreach(var mat in Resources.LoadAll<Material>("KZCast61/Looks")) if(mat) looks[mat.name]=mat;
            int restored=0;
            var man=new List<Renderer>();
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var skin=r as SkinnedMeshRenderer;
                if(skin) skin.updateWhenOffscreen=true;
                bool his=r.transform.IsChildOf(xu) || (skin && skin.rootBone && skin.rootBone.IsChildOf(xu))
                    || r.name.StartsWith("Xu",StringComparison.OrdinalIgnoreCase);
                bool isShen=r.transform.IsChildOf(shen) || (skin && skin.rootBone && skin.rootBone.IsChildOf(shen))
                    || r.name.StartsWith("ShenYun",StringComparison.OrdinalIgnoreCase);
                if(his) man.Add(r);
                var mats=r.sharedMaterials;
                for(int k=0;k<mats.Length;k++)
                {
                    if(!mats[k]) continue;
                    string key=mats[k].name.Replace(" (Instance)","");
                    looks.TryGetValue(key,out Material actual);
#if UNITY_EDITOR
                    if(!actual) actual=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
                        "Assets/KongZuo/Cast61/Resources/KZCast61/Looks/"+key+".mat");
#endif
                    if(actual)
                    {
                        if(isShen)
                        {
                            if(!refined.TryGetValue(actual,out Material copy))
                            {
                                copy=new Material(actual) { name=actual.name+" (Refined)" };
                                if(actual.name.StartsWith("Std_Skin_",StringComparison.Ordinal) || actual.name=="Skin_legs")
                                {
                                    if(copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor",new Color(1f,.93f,.89f,1));
                                    if(copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness",.2f);
                                    if(copy.HasProperty("_BumpScale")) copy.SetFloat("_BumpScale",.34f);
                                }
                                else if(actual.name.StartsWith("Std_Eye_",StringComparison.Ordinal))
                                {
                                    if(copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness",.71f);
                                }
                                else if(actual.name=="QipaoPrint" || actual.name=="IndigoBinding")
                                {
                                    if(actual.name=="QipaoPrint" && copy.HasProperty("_BaseColor"))
                                        copy.SetColor("_BaseColor",new Color(.79f,.85f,.89f,1));
                                    if(copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness",.2f);
                                    if(copy.HasProperty("_BumpScale")) copy.SetFloat("_BumpScale",.52f);
                                }
                                else if(actual.name.Contains("Transparency") || actual.name=="TempleSilk")
                                {
                                    if(copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness",.22f);
                                    if(copy.HasProperty("_Cutoff")) copy.SetFloat("_Cutoff",.2f);
                                }
                                refined.Add(actual,copy);
                                refinedMaterials.Add(copy);
                            }
                            mats[k]=copy;
                        }
                        else mats[k]=actual;
                        restored++;
                    }
                }
                r.sharedMaterials=mats;
            }
            xuParts=man.ToArray();
            if(xuParts.Length==0) throw new InvalidOperationException("缺少许承山蒙皮网格。");
            if(restored==0) Debug.LogWarning(Log+"没有找到 Looks 材质，沿用模型原材质。",owner);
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
            // Full 349-sample mesh envelope in the forward direction is under 0.94 m.
            // Reserve the entire retreat as well, before moving either actor.
            center=new Vector3(-7.19f,roomFloor,Mathf.Max(19.08f,zLimit+Walk+1.18f));
            float best=float.PositiveInfinity;
            foreach(float x in new[]{ -9.04f,-8.91f,-8.76f,-8.61f })
            foreach(float dz in new[]{-.22f,-.04f,-.42f,.16f,.36f,-.63f,.61f})
            {
                Vector3 test=new Vector3(x,roomFloor+2.03f,center.z+dz);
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
            hands.Begin(m);
        }

        // Source samples are numbered 0..348 at 60 Hz. The story coroutine supplies
        // normalized time for each beat, so pause, replay and skip use its clock.
        float SourceFrame(float t)
        {
            switch(motion)
            {
                case KZChapter02Motion.Pack:
                    if(packs==1) return Mathf.Lerp(5,10,t);
                    if(packs==2) return Mathf.Lerp(26,33,t);
                    return Mathf.Lerp(47,54,t);
                case KZChapter02Motion.Enter: return Mathf.Lerp(10,26,t);
                case KZChapter02Motion.Approach: return Mathf.Lerp(33,47,t);
                case KZChapter02Motion.GrabWrist:
                    return t<.48f ? Mathf.Lerp(54,91,t/.48f) : Mathf.Lerp(91,119,(t-.48f)/.52f);
                case KZChapter02Motion.PullAway:
                    return t<.32f ? Mathf.Lerp(119,166,t/.32f) : Mathf.Lerp(166,229,(t-.32f)/.68f);
                case KZChapter02Motion.BlockDoor: return Mathf.Lerp(229,307,t);
                default: return backing ? Mathf.Lerp(307,348,t) : Mathf.Lerp(0,5,t);
            }
        }

        internal void Sample(float t)
        {
            if(!opened) return;
            pose.Restore();
            // A looping importer must not jump to the first pose on the final sample.
            clip.SampleAnimation(model,Mathf.Min(clip.length-.0001f,SourceFrame(t)/60f));
            if(owner.bag && owner.bag.gameObject.activeSelf) owner.bag.gameObject.SetActive(false);
            foreach(var r in xuParts) if(r) r.forceRenderingOff=!sawXu;
            mix=sawXu ? (motion==KZChapter02Motion.Enter ? S(0,.29f,t) : 1f) : 0;
            if(!sawXu) feet.Move(pose,towardDoor,Walk,Walk,0);
            else if(motion==KZChapter02Motion.Enter) feet.Move(pose,towardDoor,Walk,Near,S(.025f,.41f,t));
            else if(motion==KZChapter02Motion.Approach) feet.Move(pose,towardDoor,Near,0,S(.11f,.40f,t));
            else if(motion==KZChapter02Motion.BlockDoor) feet.Move(pose,towardDoor,0,Walk,S(.12f,.75f,t));
            else if(backing) feet.Move(pose,towardDoor,Walk,Walk,0);
            else if(packs==2 && motion==KZChapter02Motion.Pack) feet.Move(pose,towardDoor,Near,Near,0);
            // Track the changing separation with a slight pan. Keep both faces in shot.
            Vector3 toA=center+new Vector3(.06f,1.45f,.63f)-eye;
            Vector3 toB=center+new Vector3(-.15f,1.45f,-.57f)+towardDoor*feet.Distance-eye;
            twoAim=(toA.normalized+toB.normalized).normalized;
            // The original grasp and release take has no independent actor corrections.
            hands.Sample(pose,motion,t);
            KeepClear();
#if UNITY_EDITOR
            CheckRetreat(t);
#endif
            if(lamp)
            {
                movedLamp=true;
                lamp.transform.position=center+new Vector3(-.55f,2.94f,.20f);
            }
        }

        void KeepClear()
        {
            float near=float.PositiveInfinity, left=float.PositiveInfinity, right=float.NegativeInfinity;
            foreach(var joint in boundary)
            {
                Vector3 v=joint.position;
                near=Mathf.Min(near,v.z); left=Mathf.Min(left,v.x); right=Mathf.Max(right,v.x);
            }
            float dz=Mathf.Max(0,zLimit+.18f-near);
            float dx=Mathf.Max(0,-8.44f-left)-Mathf.Max(0,right+6.28f);
            if(dz>0 || Mathf.Abs(dx)>.0001f)
            {
                // Shift the actor wrapper AND parcel together, only on unexpected room/rig variants.
                pose.Save(owner.transform);
                owner.transform.position+=new Vector3(dx,0,dz);
            }
            clearance=Mathf.Min(clearance,near+dz-zLimit);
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
            var aim=Vector3.Lerp((firstAim-eye).normalized,twoAim,mix);
            var basis=Quaternion.LookRotation(aim,Vector3.up);
            var inv=Quaternion.Inverse(basis);
            float tangent=Mathf.Lerp(.438f,.614f,mix);
            tangent=Mathf.Max(tangent,Fit(inv,faceA.position+Vector3.up*.314f));
            if(sawXu)
            {
                tangent=Mathf.Max(tangent,mix*Fit(inv,faceB.position+Vector3.up*.31f));
                tangent=Mathf.Max(tangent,mix*Fit(inv,outerElbow.position,.12f));
            }
            early.Capture(cam);
            ct.SetPositionAndRotation(eye,Quaternion.AngleAxis(lookX,Vector3.up)*basis*Quaternion.Euler(lookY,0,0));
            cam.fieldOfView=Mathf.Clamp(2*Mathf.Rad2Deg*Mathf.Atan(tangent),47,95);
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
                Debug.LogWarning("[空座 6.3] 已停用网格抽查，演出继续。"+e.Message,owner);
            }
        }
#endif

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(early) early.Release();
            pose.Restore();
            if(movedLamp && lamp) lamp.transform.position=originalLamp;
            hands?.Close();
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
            else if(framed && !float.IsInfinity(clearance))
                Debug.Log(Log+"演出结束。所测骨点距门侧保护线最小余量 "+clearance.ToString("F3")+" m。",owner);
#endif
            opened=false;
        }
    }
}
