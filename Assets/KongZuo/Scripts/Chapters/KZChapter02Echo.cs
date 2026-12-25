using UnityEngine;

namespace KongZuo
{
    // The story director owns time, pauses, skip and replay. Keep the original fallback slots.
    [DefaultExecutionOrder(15800)]
    public sealed class KZChapter02Echo : MonoBehaviour
    {
        public Transform shen, xu, shenWrist, xuHand, bag;
        public Transform argumentOrigin, eastOrigin;
        public const string ArgumentRevision = "6.3-Pair-349";
        Vector3 fromShen;
        bool atDoor;
        KZArgument63 stage;
        string argumentError;
        KZShenYun eastPerformer;
        Vector3 eastStart, eastStop;
        Quaternion eastFacing;
        bool useMotionSounds;
        int lastStep;
        float lastSample;
        const float EastTakeSeconds = 2.52f;
        const float EastRepeatAt = 3.24f;
        void CloseArgument()
        {
            var old=stage;
            stage=null;
            old?.Dispose();
        }
        void Report(System.Exception problem)
        {
            CloseArgument();
            argumentError="[空座 6.3] 争执无法播放。"+problem.Message;
            Debug.LogError(argumentError+"\n"+problem,this);
        }
        void OnDisable() { CloseArgument(); }
        void LateUpdate()
        {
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
        public void Prepare(bool east)
        {
            CloseArgument();
            argumentError=null;
            atDoor=east;
            if (eastPerformer) eastPerformer.gameObject.SetActive(false);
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
                    stage=new KZArgument63(this);
                    stage.Load();
                }
                catch(System.Exception e) { Report(e); }
                return;
            }
            shen.localPosition=new Vector3(-3,0,0);
            if(shenWrist) shenWrist.localPosition=new Vector3(.32f,1.05f,0);
            PrepareEastPerformer();
        }

        void PrepareEastPerformer()
        {
            // Use the chapter's actual (mirrored) east-door anchor, not the
            // rehearsal's old hard-coded +X door coordinates.
            Vector3 towardsDoor = Vector3.ProjectOnPlane(eastOrigin.right, Vector3.up).normalized;
            eastFacing = Quaternion.LookRotation(towardsDoor, Vector3.up);
            // The current scene anchor is 0.15 m inside the lock interaction point.
            // Transfer the rehearsal's timber contact distance and side offset.
            Vector3 panel = eastOrigin.TransformPoint(.235f, 0f, .11f);
            eastStop = panel - towardsDoor * KZShenYun.DoorDistance;
            eastStart = eastOrigin.TransformPoint(-3f, 0f, 0f);
            if (!eastPerformer)
            {
                var actor = new GameObject("沈芸_正式演出_东门");
                actor.SetActive(false);
                actor.transform.SetParent(transform, false);
                var candidate = actor.AddComponent<KZShenYun>();
                bool prepared = false;
                try { prepared = candidate.Prepare(); }
                catch (System.Exception ex) { Debug.LogException(ex, this); }
                if (!prepared)
                {
                    Destroy(actor);
                    Debug.LogWarning("[空座] 东门沈芸正式模型未能加载，保留原有演出占位。", this);
                    return;
                }
                eastPerformer = candidate;
            }
            eastPerformer.transform.SetPositionAndRotation(eastStart, eastFacing);
            eastPerformer.gameObject.SetActive(true);
            shen.gameObject.SetActive(false);
            Debug.Log("[空座] 第二章东门已接入正式沈芸与 EastKnock 动作。", this);
        }

        void AnimateEast(KZChapter02Motion motion, float t, float duration)
        {
            float elapsed = Mathf.Clamp01(t) * duration;
            switch (motion)
            {
                case KZChapter02Motion.RunToDoor:
                    // No new run clip: reuse the existing Walk cycle, matched to distance.
                    // Retain the original six-second story beat and existing observation view.
                    float distance = Vector3.Distance(eastStart, eastStop);
                    float travel = Mathf.Min(Mathf.Max(.1f, distance / 1.61f), duration);
                    float delay = Mathf.Min(1.2f, Mathf.Max(0f, duration - travel));
                    float progress = Mathf.Clamp01((elapsed - delay) / travel);
                    if (useMotionSounds)
                        KZAudioFeedback.ActorStep(progress * distance * 2f / KZShenYun.Stride, ref lastStep);
                    eastPerformer.transform.SetPositionAndRotation(
                        Vector3.Lerp(eastStart, eastStop, progress), eastFacing);
                    if (progress > 0f && progress < 1f)
                        eastPerformer.Pose("Walk", progress * distance * .5f / KZShenYun.Stride);
                    else
                        eastPerformer.Pose("Idle", elapsed);
                    break;
                case KZChapter02Motion.TurnLatch:
                    // The delivered FBX has no separate latch-turn animation.
                    // Keep the original beat; use the existing knocking take's lead-in
                    // before its first impact, rather than inventing a new take.
                    eastPerformer.transform.SetPositionAndRotation(eastStop, eastFacing);
                    float leadIn = Mathf.Max(0f, (KZShenYun.DoorHits[0] - 1f) / 60f);
                    if (useMotionSounds && lastSample < leadIn && elapsed >= leadIn)
                        KZAudioFeedback.PlayCue(KZSoundCue.Latch);
                    lastSample = elapsed;
                    eastPerformer.Pose("EastKnock", Mathf.Min(elapsed, leadIn));
                    break;
                case KZChapter02Motion.Knock:
                    eastPerformer.transform.SetPositionAndRotation(eastStop, eastFacing);
                    // As in the rehearsal: a 2.52-second take and a .72-second rest.
                    // The existing 7-second beat can fit two complete passes.
                    float sampleTime = elapsed;
                    if (duration >= EastRepeatAt + EastTakeSeconds && elapsed >= EastRepeatAt)
                        sampleTime -= EastRepeatAt;
                    if (sampleTime < lastSample) lastSample = 0f;
                    if (useMotionSounds)
                    {
                        foreach (int frame in KZShenYun.DoorHits)
                        {
                            if (lastSample < frame / 60f && sampleTime >= frame / 60f)
                            {
                                KZAudioFeedback.PlayCue(KZSoundCue.Knock);
                                break;
                            }
                        }
                    }
                    lastSample = sampleTime;
                    eastPerformer.Pose("EastKnock", Mathf.Min(sampleTime, EastTakeSeconds));
                    break;
                case KZChapter02Motion.Cut:
                    // Keep the final pose until the director's original cleanup hides the echo.
                    eastPerformer.Pose("EastKnock", EastTakeSeconds);
                    break;
            }
        }

        public void BeginBeat(KZChapter02Motion motion, bool useMotionSounds = true)
        {
            this.useMotionSounds = useMotionSounds;
            lastSample = 0f;
            lastStep = 0;
            if(!atDoor) { stage?.Begin(motion); return; }
            fromShen=shen.localPosition;
        }
        public void Animate(KZChapter02Motion motion,float t,float duration=1f)
        {
            if(!atDoor)
            {
                try { stage?.Sample(Mathf.Clamp01(t)); }
                catch(System.Exception e) { Report(e); }
                return;
            }
            if(eastPerformer && eastPerformer.gameObject.activeSelf)
            {
                AnimateEast(motion,t,Mathf.Max(.1f,duration));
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
                    shenWrist.localPosition = new Vector3(.4f, 1.35f, Mathf.Sin(t * Mathf.PI * 8) * .09f); break;
            }
        }
        public void Hide()
        {
            CloseArgument();
            if(eastPerformer) eastPerformer.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
