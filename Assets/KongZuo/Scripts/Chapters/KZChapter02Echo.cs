using UnityEngine;

namespace KongZuo
{
    // The story director owns time, pauses, skip and replay. Keep the original fallback slots.
    [DefaultExecutionOrder(15800)]
    public sealed class KZChapter02Echo : MonoBehaviour
    {
        public Transform shen, xu, shenWrist, xuHand, bag;
        public Transform argumentOrigin, eastOrigin;
        public const string ArgumentRevision = "Pair-Live9-1770";
        internal KZArgumentLive9 LiveArgument { get; private set; }
        Vector3 fromShen;
        bool atDoor;
        KZArgument63 stage;
        string argumentError;
        GameObject eastPerformer;
        AnimationClip eastTake;
        Material eastSkin, eastSilk, eastBinding;
        const float EastScale = 1.23f;
        bool useMotionSounds, finalCut;
        int lastStep;
        float lastSample;
        KZChapter02Motion previousMotion;
        static readonly float[] Footfalls = { 1.18f, 1.48f, 1.78f, 2.08f, 2.38f, 2.72f, 3.04f };
        static readonly float[] LatchTurns = { 7.65f, 9.35f };
        static readonly float[] DoorHits = { 11.45f, 11.90f, 12.30f, 14.92f, 15.56f };

        void CloseArgument()
        {
            var live = LiveArgument;
            LiveArgument = null;
            live?.Dispose();
            var old=stage;
            stage=null;
            old?.Dispose();
        }
        void Report(System.Exception problem)
        {
            CloseArgument();
            argumentError="[空座 · 双人抓腕] 争执无法播放。"+problem.Message;
            Debug.LogError(argumentError+"\n"+problem,this);
        }
        void OnDisable() { CloseArgument(); }
        void LateUpdate()
        {
            if (LiveArgument != null)
            {
                try { LiveArgument.Frame(); }
                catch (System.Exception e) { Report(e); }
                return;
            }
            if (stage==null) return;
            try { stage.Frame(); }
            catch(System.Exception e) { Report(e); }
        }
#if UNITY_EDITOR
        void OnGUI()
        {
            if(!atDoor && !string.IsNullOrEmpty(argumentError))
                GUI.Box(new Rect(12,12,Mathf.Min(860,Screen.width-24),62),argumentError);
        }
#endif
        public void Prepare(bool east, Transform latch = null)
        {
            CloseArgument();
            argumentError=null;
            atDoor=east;
            if (eastPerformer) eastPerformer.SetActive(false);
            var origin=east ? eastOrigin : argumentOrigin;
            transform.SetPositionAndRotation(origin.position,origin.rotation);
            gameObject.SetActive(true);
            // The old scene cube is never passed into a second animation driver.
            if(bag) bag.gameObject.SetActive(false);
            if(xu) xu.gameObject.SetActive(false);
            if(shen) shen.gameObject.SetActive(east);
            if(!east)
            {
                try
                {
                    LiveArgument = new KZArgumentLive9(this);
                    LiveArgument.Load();
                    return;
                }
                catch (System.Exception e)
                {
                    CloseArgument();
                    Debug.LogWarning("[空座 V9] 加载失败，使用原 Pair 演出。请检查导入包。 " + e, this);
                }
                try
                {
                    stage=new KZArgument63(this);
                    stage.Load();
                }
                catch(System.Exception e) { Report(e); }
                return;
            }
            shen.localPosition=new Vector3(-3,0,0);
            if(shenWrist) shenWrist.localPosition=new Vector3(.32f,1.05f,0);
            PrepareEastPerformer(latch);
        }

        void PrepareEastPerformer(Transform latch)
        {
            if (!eastPerformer)
            {
                const string path = "KZCast61/EastShenYun";
                var model = Resources.Load<GameObject>(path);
                var fabric = Resources.Load<Texture2D>("QingHua");
                eastTake = System.Array.Find(Resources.LoadAll<AnimationClip>(path),
                    clip => !clip.name.StartsWith("__preview__") && Mathf.Abs(clip.length - 24f) < .05f);
                if (!model || !fabric || !eastTake)
                {
                    Debug.LogError("[空座] 东门缺少连袖旗袍沈芸、青花贴图或 24 秒动作。", this);
                    return;
                }

                eastPerformer = Instantiate(model, transform, false);
                eastPerformer.name = "沈芸_东门_连袖青花旗袍";
                if (eastPerformer.TryGetComponent(out Animator animator)) animator.enabled = false;
                KZCastFit61.Dress(eastPerformer);
                ApplyEastFabric(fabric);
            }

            // The clip includes all strides and the braking step. Align its locked hand
            // to the scene's actual iron bolt, leaving the model at its authored scale.
            eastPerformer.SetActive(true);
            eastTake.SampleAnimation(eastPerformer, 0f);
            Transform rig = eastPerformer.transform;
            rig.localScale = Vector3.one * EastScale;
            Transform origin = KZCastFit61.Bone(rig, "EastOrigin");
            Transform front = KZCastFit61.Bone(rig, "EastForward");
            Vector3 forward = Vector3.ProjectOnPlane(eastOrigin.right, Vector3.up).normalized;
            rig.rotation = Quaternion.LookRotation(forward) *
                Quaternion.Inverse(Quaternion.LookRotation(front.position - origin.position)) * rig.rotation;
            Vector3 bolt = latch ? latch.position : eastOrigin.TransformPoint(.15f, 1.31f, 0f);
            // The new take travels 2.2742 model units, then reaches .36 to the latch.
            Vector3 standingOrigin = bolt - EastScale *
                (forward * (2.2742f + .36f) + Vector3.Cross(Vector3.up, forward) * .115f);
            standingOrigin.y = eastOrigin.position.y;
            rig.position += standingOrigin - origin.position;
            shen.gameObject.SetActive(false);
            previousMotion = KZChapter02Motion.RunToDoor;
            lastSample = 0f;
        }

        // The continuous arms and calves have no UVs for the old skin normal atlas.
        // Use local materials so the first chapter and the argument keep their own settings.
        static Material EastMaterial(Material source, Texture texture, Color tint, float smoothness)
        {
            var mat = new Material(source);
            mat.SetTexture("_BaseMap", texture);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Cull", 0f);
            mat.DisableKeyword("_NORMALMAP");
            return mat;
        }

        void ApplyEastFabric(Texture2D fabric)
        {
            foreach (Renderer part in eastPerformer.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = part.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!slots[i]) continue;
                    switch (slots[i].name)
                    {
                        case "QipaoPrint":
                            if (!eastSilk) eastSilk = EastMaterial(slots[i], fabric, Color.white, .22f);
                            slots[i] = eastSilk;
                            break;
                        case "Skin_legs":
                            if (!eastSkin) eastSkin = EastMaterial(slots[i], Texture2D.whiteTexture,
                                new Color(.91f, .70f, .60f), .19f);
                            slots[i] = eastSkin;
                            break;
                        case "IndigoBinding":
                            if (!eastBinding) eastBinding = EastMaterial(slots[i], Texture2D.whiteTexture,
                                new Color(.08f, .13f, .41f), .22f);
                            slots[i] = eastBinding;
                            break;
                    }
                }
                part.sharedMaterials = slots;
            }
        }

        void OnDestroy()
        {
            if (eastSkin) Destroy(eastSkin);
            if (eastSilk) Destroy(eastSilk);
            if (eastBinding) Destroy(eastBinding);
        }

        void AnimateEast(KZChapter02Motion motion, float progress)
        {
            // The two consecutive Cut beats share one continuous six-second reaction.
            float sample = motion switch
            {
                KZChapter02Motion.RunToDoor => 6f * progress,
                KZChapter02Motion.TurnLatch => 6f + 5f * progress,
                KZChapter02Motion.Knock => 11f + 7f * progress,
                _ => finalCut ? 22f + 2f * progress : 18f + 4f * progress
            };
            eastTake.SampleAnimation(eastPerformer, sample);
            if (motion == KZChapter02Motion.Knock)
                PlayContacts(DoorHits, KZSoundCue.EastDoorPalm, sample);
            else if (useMotionSounds)
            {
                if (motion == KZChapter02Motion.RunToDoor)
                {
                    foreach (float time in Footfalls)
                        if (lastSample < time && sample >= time)
                            KZAudioFeedback.ActorStep(lastStep + 1, ref lastStep);
                }
                else if (motion == KZChapter02Motion.TurnLatch)
                    PlayContacts(LatchTurns, KZSoundCue.Latch, sample);
            }
            lastSample = sample;
        }

        void PlayContacts(float[] times, KZSoundCue cue, float sample)
        {
            foreach (float time in times)
                if (lastSample < time && sample >= time) KZAudioFeedback.PlayCue(cue);
        }

        public void BeginBeat(KZChapter02Motion motion, bool useMotionSounds = true)
        {
            this.useMotionSounds = useMotionSounds;
            if (!atDoor) { stage?.Begin(motion); return; }
            fromShen = shen.localPosition;
            finalCut = previousMotion == KZChapter02Motion.Cut && motion == previousMotion;
            previousMotion = motion;
            if (motion == KZChapter02Motion.RunToDoor)
            {
                lastStep = 0;
                lastSample = 0f;
            }
        }


        public void Animate(KZChapter02Motion motion,float t,float duration=1f)
        {
            if(!atDoor)
            {
                try { stage?.Sample(Mathf.Clamp01(t)); }
                catch(System.Exception e) { Report(e); }
                return;
            }
            if(eastPerformer && eastPerformer.activeSelf)
            {
                AnimateEast(motion, Mathf.Clamp01(t));
                return;
            }
            float u=Mathf.SmoothStep(0,1,t);
            switch(motion)
            {
                case KZChapter02Motion.RunToDoor:
                    shen.localPosition = Vector3.Lerp(fromShen, new Vector3(-.55f, 0, 0), u); break;
                case KZChapter02Motion.TurnLatch:
                    shenWrist.localPosition = new Vector3(.4f, 1.05f, Mathf.Sin(t * Mathf.PI * 4) * .05f); break;
                case KZChapter02Motion.Knock:
                    shenWrist.localPosition = new Vector3(.4f, 1.35f, Mathf.Sin(t * Mathf.PI * 8) * .09f);
                    float sample = 11f + 7f * t;
                    PlayContacts(DoorHits, KZSoundCue.EastDoorPalm, sample);
                    lastSample = sample;
                    break;
            }
        }
        public void Hide()
        {
            CloseArgument();
            if(eastPerformer) eastPerformer.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
