using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KongZuo
{
    public enum KZHandState { Idle, Reaching, Grasping, Lifting, Inspecting, Stowing, Returning, Aligning, CarryingWorksheet }
    [DefaultExecutionOrder(-80),DisallowMultipleComponent]
    public sealed class KZHandInteraction : MonoBehaviour
    {
        public static KZHandInteraction Current { get; private set; }
        static int blockedFrame=-1;
        public static bool InputBlockedThisFrame=>Time.frameCount<=blockedFrame;
        public static bool BlocksWorld=>Current!=null&&Current.State!=KZHandState.Idle&&Current.State!=KZHandState.Aligning;
        public KZFirstPersonHands hands;
        public KZItemCatalog catalog;
        public Camera view;
        public KZHandState State { get; private set; }
        public KZItemDefinition ActiveDefinition=>definition;
        internal bool StowsOnClose => fromBag || (definition && definition.disposition == KZItemDisposition.Collect);
        public bool IsInspecting=>State==KZHandState.Inspecting;
        public GameObject HeldModel=>held;
        // A fixed pocket can reopen a saved item in the scene without collecting it again.
        bool sceneReview;
        internal bool SceneInspection => IsInspecting && !PresentingWorksheet && (!fromBag || sceneReview);
        internal bool HasReverse => definition && (definition.backImage || !string.IsNullOrWhiteSpace(definition.backText)
            || !string.IsNullOrEmpty(definition.inspectionAction));
        Vector3 inspectionSize;

        // Coordinates are measured from the top left of the visible face, including after a flip.
        internal bool ProjectDetail(Vector2 uv, out Vector2 screen)
        {
            screen = default;
            if (!IsInspecting || !visual || !handCamera || PresentingWorksheet) return false;
            float facing = Vector3.Dot(visual.forward, handCamera.transform.forward);
            if ((ShowingBack ? -facing : facing) < .42f) return false;
            float side = ShowingBack ? -1 : 1;
            var point = Vector3.Scale(inspectionSize, new Vector3((uv.x - .5f) * side, .5f - uv.y, -.5f * side));
            // The overlay camera may report a different pixel size than a resized Game view.
            var viewport = handCamera.WorldToViewportPoint(visual.TransformPoint(point));
            screen = new Vector2(viewport.x * Screen.width, (1 - viewport.y) * Screen.height);
            return viewport.z > handCamera.nearClipPlane;
        }

        Vector3 SceneInspectionPosition()
        {
            // Fit the physical model without changing the world camera or the backpack pose.
            float height = Mathf.Max(inspectionSize.y / .65f, inspectionSize.x / Mathf.Min(.88f, .78f * view.aspect));
            float z = height * .5f / Mathf.Tan(.5f * view.fieldOfView * Mathf.Deg2Rad) + inspectionSize.z * .5f;
            return new Vector3(0, 0, Mathf.Max(z, inspectionSize.magnitude * .55f + .02f));
        }
        public bool ShowingBack=>flip>90;
        public static event Action<string> InspectionActionRequested;
        // Opening an inspection records the front side; flipping past 90° records the back. No Enter press needed.
        void MarkSide(bool back)
        {
            if(definition==null||!definition.explicitRead)return;
            string text=back?definition.backText:definition.frontText;
            if(back&&string.IsNullOrWhiteSpace(text))return;
            string flag=back?definition.backReadFlag:definition.frontReadFlag;
            if(!string.IsNullOrEmpty(flag))KZGameSession.EnsureExists().TryAddFlag(flag);
            KZGameSession.EnsureExists().RecordReadFile(definition.title+(back?" · 背面":" · 正面"),text);
            if(!SceneInspection) KZHud.ShowToast(back?"已记录背面内容。":"已记录正面内容。");
        }
        public void PerformInspectionAction()
        { if(IsInspecting&&ShowingBack&&!string.IsNullOrEmpty(definition.inspectionAction))InspectionActionRequested?.Invoke(definition.inspectionAction); }
        const int ViewModelLayer=30;
        Camera handCamera;
        KZPickupItem source;
        KZItemDefinition definition;
        KZInventoryRecord record;
        GameObject held;
        Transform visual;
        Vector3 worldPosition;
        Quaternion worldRotation;
        Vector3 inspectPosition;
        Quaternion inspectRotation;
        Dictionary<Renderer,bool> originalRenderers=new Dictionary<Renderer,bool>();
        List<(Collider,bool)> originalColliders=new List<(Collider,bool)>();
        Action deferred;
        Coroutine sequence;
        bool fromBag,oldVisible,interrupted,backRecorded;
        CursorLockMode oldLock;
        Vector2 rotation;
        float flip;
        float alignmentFade;
        // The opening sheet is already in hand. It has no world pickup or inventory entry.
        public bool PresentingWorksheet { get; private set; }
        public void PresentWorksheet()
        {
            if (State != KZHandState.Idle || !catalog || !view || !hands) return;
            var sheet = catalog.Find("evidence.worksheet");
            if (!sheet || !sheet.inspectionModel) return;
            definition = sheet;
            oldLock = Cursor.lockState;
            oldVisible = Cursor.visible;
            held = new GameObject(sheet.title);
            visual = held.transform;
            visual.SetParent(view.transform, false);
            CloneVisual(sheet.inspectionModel.transform, visual);
            foreach (var t in held.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = ViewModelLayer;
            NormalizeModel(held.GetComponentsInChildren<Renderer>(true));
            visual.localPosition = sheet.inspectPosition;
            visual.localRotation = inspectRotation = Quaternion.Euler(sheet.inspectEuler);
            rotation = Vector2.zero;
            flip = 0;
            backRecorded = false;
            PresentingWorksheet = true;
            State = KZHandState.Inspecting;
            hands.Hide();
        }

        internal void CarryWorksheet()
        {
            if (!PresentingWorksheet) return;
            State = KZHandState.CarryingWorksheet;
            hands.Hide();
        }

        internal void PoseWorksheet(float lower, float read, float sway, float bob)
        {
            if (State != KZHandState.CarryingWorksheet) return;
            var position = Vector3.Lerp(new Vector3(-.018f, -.045f, .39f),
                new Vector3(-.058f, -.192f, .425f), lower);
            position += new Vector3(.009f * sway, .006f * bob, .004f * sway);
            visual.localPosition = Vector3.Lerp(position, definition.inspectPosition, read);
            var tilt = Quaternion.Euler(-8f - 19f * lower + bob, 4f, 3f + 2f * sway);
            visual.localRotation = Quaternion.Slerp(tilt * inspectRotation, inspectRotation, read);
        }

        internal void ReadWorksheet()
        {
            if (State != KZHandState.CarryingWorksheet) return;
            PoseWorksheet(0, 1, 0, 0);
            State = KZHandState.Inspecting;
        }

        public void BeginPhotoReference()
        {
            if(State!=KZHandState.Idle||catalog==null||hands==null)return;
            definition=Resources.Load<KZItemDefinition>("KZStagePhoto/StagePhoto");if(definition==null||definition.inspectionModel==null)return;
            oldLock=Cursor.lockState;oldVisible=Cursor.visible;
            held=new GameObject("对景手持旧照片");visual=held.transform;visual.SetParent(view.transform,false);
            CloneVisual(definition.inspectionModel.transform,visual);
            foreach(var t in held.GetComponentsInChildren<Transform>(true))t.gameObject.layer=ViewModelLayer;
            NormalizeModel(visual.GetComponentsInChildren<Renderer>(true));
            inspectRotation=Quaternion.Euler(definition.inspectEuler);
            visual.localRotation=inspectRotation;visual.localPosition=new Vector3(-.18f,-.28f,.45f);
            alignmentFade=0;State=KZHandState.Aligning;hands.Show(false);hands.Play("Inspect");
            hands.poseWeight=1;hands.curl=definition.fingerCurl;
        }
        public void EndPhotoReference(){if(State==KZHandState.Aligning)CleanHands();}
        void Awake()
        {
            Current=this;
            if(view==null)view=GetComponentInChildren<Camera>();
            if(view!=null)ConfigureViewCamera();
        }
        void ConfigureViewCamera()
        {
            var existing=view.transform.Find("第一人称手部摄像机");
            if(existing!=null)handCamera=existing.GetComponent<Camera>();
            else
            {
                var go=new GameObject("第一人称手部摄像机",typeof(Camera));
                go.transform.SetParent(view.transform,false);handCamera=go.GetComponent<Camera>();
                var overlay=handCamera.GetUniversalAdditionalCameraData();
                overlay.renderType=CameraRenderType.Overlay;
                var baseData=view.GetUniversalAdditionalCameraData();
                if(!baseData.cameraStack.Contains(handCamera))baseData.cameraStack.Add(handCamera);
            }
            handCamera.cullingMask=1<<ViewModelLayer;handCamera.nearClipPlane=.01f;handCamera.farClipPlane=3;
            handCamera.fieldOfView=view.fieldOfView;view.cullingMask&=~(1<<ViewModelLayer);
            if(hands!=null)foreach(var t in hands.GetComponentsInChildren<Transform>(true))t.gameObject.layer=ViewModelLayer;
        }
        public void InitializeView(){if(view!=null)ConfigureViewCamera();}
        void OnEnable(){Current=this;}
        public bool Pickup(KZPickupItem item)
        {
            if(State!=KZHandState.Idle||item==null||!item.CanPickup||hands==null)return false;
            if(!item.IsWithinReach(view.transform.position))
            {KZHud.Say(6);return false;}
            source=item;definition=item.definition;record=null;fromBag=false;sceneReview=false;interrupted=false;
            oldLock=Cursor.lockState;oldVisible=Cursor.visible;
            sequence=StartCoroutine(Take());return true;
        }
        public bool InspectSaved(KZInventoryRecord saved) => InspectRecord(saved, false);
        internal bool InspectAtSource(KZInventoryRecord saved) => InspectRecord(saved, true);
        bool InspectRecord(KZInventoryRecord saved, bool inScene)
        {
            if(State!=KZHandState.Idle||saved==null||hands==null)return false;
            definition=catalog?.Find(saved.id);
            if(definition==null||definition.inspectionModel==null){KZHud.ShowToast("该物品的检视模型尚未配置。");return false;}
            source=null;record=saved;fromBag=true;sceneReview=inScene;interrupted=false;oldLock=Cursor.lockState;oldVisible=Cursor.visible;
            sequence=StartCoroutine(Take());return true;
        }
        void LateUpdate()
        {
            if(held==null||definition==null||hands==null)return;
            if(handCamera!=null){handCamera.fieldOfView=view.fieldOfView;handCamera.aspect=view.aspect;}
            if(State==KZHandState.Aligning)
            {
                alignmentFade=Mathf.MoveTowards(alignmentFade,1,Time.deltaTime*3);
                visual.localPosition=Vector3.Lerp(new Vector3(-.18f,-.35f,.45f),new Vector3(-.18f,-.22f,.45f),Mathf.SmoothStep(0,1,alignmentFade));
            }
            if(State==KZHandState.Inspecting)
            {
                if(KZInput.Photo())
                {
                    flip=flip<90?180:0;
                    if(definition.category==KZItemCategory.Evidence || definition.category==KZItemCategory.Photograph)
                        KZAudioFeedback.PlayCue(KZSoundCue.Paper);
                }
                if(!backRecorded&&ShowingBack){backRecorded=true;MarkSide(true);}
                if(definition.allowRotate&&KZInput.InspectDrag())
                {
                    Vector2 look=KZInput.Look();rotation.x=Mathf.Clamp(rotation.x+look.x*2,-50,50);
                    rotation.y=Mathf.Clamp(rotation.y-look.y*2,-30,30);
                }
                if(KZInput.ResetHeldItem()){rotation=Vector2.zero;flip=0;}
                visual.localRotation=Quaternion.Slerp(visual.localRotation,inspectRotation*Quaternion.Euler(rotation.y,rotation.x+flip,0),1-Mathf.Exp(-Time.unscaledDeltaTime*12));
            }
            if (State != KZHandState.CarryingWorksheet) SetHands();
        }
        void SetHands()
        {
            Transform root=visual;
            bool reaching=source!=null&&(State==KZHandState.Reaching||State==KZHandState.Grasping);
            Quaternion stable = view.transform.rotation;
            Vector3 left=reaching&&source.leftGrip!=null?source.leftGrip.position:root.position+stable*definition.leftGrip;
            Vector3 right=reaching&&source.rightGrip!=null?source.rightGrip.position:root.position+stable*definition.rightGrip;
            // The authored grip offsets are metres; the visual pivot itself always has scale one.
            hands.Target(left,stable*Quaternion.Euler(definition.leftHandEuler),right,
                stable*Quaternion.Euler(definition.rightHandEuler),definition.grip);
        }
        IEnumerator Take()
        {
            bool reachedUI=false;
            try
            {
                State=KZHandState.Reaching;rotation=Vector2.zero;flip=0;backRecorded=false;
                held=new GameObject("手持物品_"+definition.title);
                visual=held.transform;visual.SetParent(view.transform,false);
                GameObject model=definition.inspectionModel;
                if(model==null&&source!=null)model=source.visualRoot!=null?source.visualRoot.gameObject:source.gameObject;
                if(model==null)throw new InvalidOperationException("没有可检视的模型："+definition.title);
                CloneVisual(model.transform,visual);
                foreach(var t in held.GetComponentsInChildren<Transform>(true))t.gameObject.layer=ViewModelLayer;
                var renderers=visual.GetComponentsInChildren<Renderer>(true);
                if(renderers.Length==0)throw new InvalidOperationException("物品没有可见网格："+definition.title);
                NormalizeModel(renderers);
                inspectPosition=fromBag && !sceneReview ? definition.inspectPosition : SceneInspectionPosition();inspectRotation=Quaternion.Euler(definition.inspectEuler);
                if(fromBag)
                {
                    visual.localPosition=new Vector3(.20f,-.45f,.30f);visual.localRotation=inspectRotation;
                    worldPosition=visual.position;worldRotation=visual.rotation;
                }
                else
                {
                    worldPosition=source.visualRoot!=null?BoundsOf(source.visualRoot.GetComponentsInChildren<Renderer>(true)).center:BoundsOf(source.Visuals).center;
                    worldRotation=source.visualRoot!=null?source.visualRoot.rotation:source.transform.rotation;
                    visual.SetPositionAndRotation(worldPosition,worldRotation);
                    foreach(var r in renderers)r.enabled=false;
                }
                hands.Hide();hands.Play("Reach");hands.poseWeight=0;
                float reach=fromBag?.2f:definition.reachSeconds;
                for(float t=0;t<reach;t+=Time.deltaTime)
                {hands.poseWeight=Mathf.SmoothStep(0,1,t/reach);SetHands();yield return null;}
                hands.poseWeight=1;
                State=KZHandState.Grasping;hands.Play("Grasp");
                yield return new WaitForSeconds(.18f);
                if(source!=null)
                {
                    foreach(var renderer in source.Visuals){originalRenderers[renderer]=renderer.enabled;renderer.enabled=false;}
                    foreach(var collider in source.GetComponentsInChildren<Collider>(true)){originalColliders.Add((collider,collider.enabled));collider.enabled=false;}
                }
                hands.Show(false);
                foreach(var r in renderers)r.enabled=true;
                State=KZHandState.Lifting;hands.Play("Lift");
                KZAudioFeedback.PlayCue(definition.category switch
                {
                    KZItemCategory.Key => KZSoundCue.Key,
                    KZItemCategory.Tool => KZSoundCue.BumpMetal,
                    _ => KZSoundCue.LiftPaper
                });
                Vector3 start=visual.localPosition;Quaternion startRotation=visual.localRotation;
                for(float t=0;t<definition.liftSeconds;t+=Time.deltaTime)
                {
                    float u=Mathf.SmoothStep(0,1,t/definition.liftSeconds);
                    visual.localPosition=Vector3.Lerp(start,inspectPosition,u)+Vector3.up*Mathf.Sin(u*Mathf.PI)*.04f;
                    visual.localRotation=Quaternion.Slerp(startRotation,inspectRotation,u);yield return null;
                }
                visual.localPosition=inspectPosition;visual.localRotation=inspectRotation;
                State=KZHandState.Inspecting;hands.Play("Inspect");hands.curl=definition.fingerCurl;
                if(fromBag)
                    KZHud.ShowPage(record.title,record.body);
                else if(source.interaction!=null)source.interaction.ExecuteStory();
                else KZHud.ShowPage(definition.title,definition.frontText);
                if(!KZHud.HasReadingPage)throw new InvalidOperationException("此物件尚未提供阅读内容，已恢复原位。");
                reachedUI=true;
                MarkSide(false);
            }
            finally
            {
                sequence=null;
                if(!reachedUI)Abort();
            }
        }
        // HUD calls this after its closing animation. Story completion runs only after stow/return.
        public static bool FinishReading(Action completion)
        {
            var owner=Current;
            if(owner==null||!owner.IsInspecting)return false;
            if(owner.sequence!=null)return true;
            if (owner.PresentingWorksheet)
            {
                owner.CleanHands();
                completion?.Invoke();
                return true;
            }
            owner.deferred=completion;
            owner.sequence=owner.StartCoroutine(owner.PutAway());
            return true;
        }
        IEnumerator PutAway()
        {
            bool completed=false;
            try
            {
                bool collect=StowsOnClose;
                State=collect?KZHandState.Stowing:KZHandState.Returning;hands.Play(collect?"Stow":"Return");
                Vector3 start=visual.position;Quaternion startRotation=visual.rotation;
                for(float t=0;t<definition.stowSeconds;t+=Time.deltaTime)
                {
                    float u=Mathf.SmoothStep(0,1,t/definition.stowSeconds);
                    Vector3 end=collect?view.transform.TransformPoint(new Vector3(.18f,-.55f,.25f)):worldPosition;
                    visual.position=Vector3.Lerp(start,end,u);
                    visual.rotation=Quaternion.Slerp(startRotation,collect?startRotation*Quaternion.Euler(0,0,-30):worldRotation,u);
                    yield return null;
                }
                if(collect) KZAudioFeedback.PlayCue(KZSoundCue.Stow);
                if(collect&&!fromBag&&source!=null)
                {
                    bool added=KZGameSession.EnsureExists().AddItem(new KZInventoryRecord{
                        id=definition.id,title=source.interaction!=null?source.interaction.DisplayName:definition.title,
                        body=KZHud.LastReadBody,category=definition.category,sourceScene=source.gameObject.scene.name,
                        acquiredAt=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()});
                    if(added)source.onCollected?.Invoke();
                }
                RestoreSource();
                if(collect&&source!=null)source.ApplyCollected();
                completed=true;
            }
            finally
            {
                sequence=null;CleanHands();
                if(completed&&!interrupted){var callback=deferred;deferred=null;callback?.Invoke();}
                else deferred=null;
            }
        }
        void RestoreSource()
        {
            foreach(var pair in originalRenderers)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            originalRenderers.Clear();
            foreach(var pair in originalColliders)if(pair.Item1!=null)pair.Item1.enabled=pair.Item2;
            originalColliders.Clear();
            if(source!=null&&source.interaction!=null)source.interaction.RefreshCollisionPolicy();
        }
        void CleanHands()
        {
            if(held!=null)Destroy(held);held=null;visual=null;
            if(hands!=null){hands.Hide();hands.Play("Idle");hands.poseWeight=0;}
            State=KZHandState.Idle;blockedFrame=Time.frameCount+1;
            if(!KZInventoryUI.IsOpen){Cursor.lockState=Application.isFocused?oldLock:CursorLockMode.None;Cursor.visible=Application.isFocused?oldVisible:true;}
            PresentingWorksheet=false;
            source=null;definition=null;record=null;
        }
        public void Abort()
        {
            interrupted=true;
            if(sequence!=null){var routine=sequence;sequence=null;StopCoroutine(routine);}
            KZHud.CancelHeldReading();
            RestoreSource();deferred=null;CleanHands();
        }
        void OnDisable(){Abort();if(Current==this)Current=null;}
        void OnApplicationFocus(bool focus){if(!focus&&!PresentingWorksheet&&State!=KZHandState.Idle)Abort();}
        public static Bounds BoundsOf(Renderer[] renderers)
        {
            Bounds b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;
        }
        void NormalizeModel(Renderer[] renderers)
        {
            // Fit in camera-local space. World bounds shrink at oblique view angles.
            var b = new Bounds();
            bool first = true;
            foreach (var renderer in renderers)
            {
                var m = visual.worldToLocalMatrix * renderer.localToWorldMatrix;
                var local = renderer.localBounds;
                for (int i = 0; i < 8; ++i)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    Vector3 point = m.MultiplyPoint3x4(local.center + Vector3.Scale(sign, local.extents));
                    if (first) { b = new Bounds(point, Vector3.zero); first = false; }
                    else b.Encapsulate(point);
                }
            }
            float span=Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z));
            var model=visual.GetChild(0);
            Vector3 center=b.center;
            float factor=definition.longestSide/Mathf.Max(.001f,span);
            inspectionSize = b.size * factor;
            model.localPosition=(model.localPosition-center)*factor;model.localScale*=factor;
        }
        static void CloneVisual(Transform model,Transform parent)
        {
            // Never Instantiate the world object: it can run story components or include triggers.
            var root=new GameObject("物品外观").transform;root.SetParent(parent,false);
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh=null;var filter=renderer.GetComponent<MeshFilter>();
                if(filter!=null)mesh=filter.sharedMesh;
                if(mesh==null)continue;
                var part=new GameObject(renderer.name,typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(root,false);
                part.transform.localPosition=model.InverseTransformPoint(renderer.transform.position);
                part.transform.localRotation=Quaternion.Inverse(model.rotation)*renderer.transform.rotation;
                Vector3 s=renderer.transform.lossyScale,ms=model.lossyScale;
                part.transform.localScale=new Vector3(s.x/ms.x,s.y/ms.y,s.z/ms.z);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=part.GetComponent<MeshRenderer>();r.sharedMaterials=renderer.sharedMaterials;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
