using UnityEngine;

namespace KongZuo
{
    // The story director owns time, pauses, skip and replay. Keep the original fallback slots.
    public sealed class KZChapter02Echo : MonoBehaviour
    {
        public Transform shen, xu, shenWrist, xuHand, bag;
        public Transform argumentOrigin, eastOrigin;
        Vector3 fromShen, fromXu, wristLocal, handLocal;
        bool atDoor;
        KZArgument61 pair;
        bool playingPair;
        KZShenYun eastPerformer;
        Vector3 eastStart, eastStop;
        Quaternion eastFacing;
        const float EastTakeSeconds = 2.52f;
        const float EastRepeatAt = 3.24f;
        public void Prepare(bool east)
        {
            atDoor = east;
            playingPair = false;
            pair?.Hide();
            if (eastPerformer) eastPerformer.gameObject.SetActive(false);
            shen.gameObject.SetActive(true);
            transform.SetPositionAndRotation((east ? eastOrigin : argumentOrigin).position,
                (east ? eastOrigin : argumentOrigin).rotation);
            gameObject.SetActive(true);
            shen.localPosition = east ? new Vector3(-3, 0, 0) : new Vector3(-.7f, 0, 0);
            xu.localPosition = new Vector3(1.2f, 0, -1.4f);
            xu.gameObject.SetActive(!east);
            wristLocal = new Vector3(.32f, 1.05f, 0);
            handLocal = new Vector3(-.32f, 1.05f, 0);
            shenWrist.localPosition = wristLocal; xuHand.localPosition = handLocal;
            bag.gameObject.SetActive(!east);
            if (east) PrepareEastPerformer();
            else
            {
                if (pair == null) pair = new KZArgument61();
                try { playingPair = pair.Prepare(transform, bag); }
                catch (System.Exception e)
                {
                    pair.Hide();
                    Debug.LogException(e, this);
                }
                if (playingPair)
                {
                    shen.gameObject.SetActive(false);
                    xu.gameObject.SetActive(false);
                }
                else Debug.LogWarning("[空座] 双人资源未就绪，继续使用原争执占位。", this);
            }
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
                    eastPerformer.Pose("EastKnock", Mathf.Min(elapsed, leadIn));
                    break;
                case KZChapter02Motion.Knock:
                    eastPerformer.transform.SetPositionAndRotation(eastStop, eastFacing);
                    // As in the rehearsal: a 2.52-second take and a .72-second rest.
                    // The existing 7-second beat can fit two complete passes.
                    float sampleTime = elapsed;
                    if (duration >= EastRepeatAt + EastTakeSeconds && elapsed >= EastRepeatAt)
                        sampleTime -= EastRepeatAt;
                    eastPerformer.Pose("EastKnock", Mathf.Min(sampleTime, EastTakeSeconds));
                    break;
                case KZChapter02Motion.Cut:
                    // Keep the final pose until the director's original cleanup hides the echo.
                    eastPerformer.Pose("EastKnock", EastTakeSeconds);
                    break;
            }
        }

        public void BeginBeat(KZChapter02Motion motion)
        {
            if (playingPair) { pair.Begin(motion); return; }
            fromShen = shen.localPosition; fromXu = xu.localPosition;
        }
        public void Animate(KZChapter02Motion motion, float t, float duration = 1f)
        {
            if (playingPair)
            {
                pair.Animate(motion, Mathf.Clamp01(t), Mathf.Max(.1f, duration));
                return;
            }
            if (atDoor && eastPerformer && eastPerformer.gameObject.activeSelf)
            {
                AnimateEast(motion, t, Mathf.Max(.1f, duration));
                return;
            }
            float u = Mathf.SmoothStep(0, 1, t);
            switch (motion)
            {
                case KZChapter02Motion.Pack:
                    bag.position = shen.position + transform.forward * (.2f + Mathf.Sin(t * Mathf.PI) * .05f) + Vector3.up * .9f;
                    break;
                case KZChapter02Motion.Enter:
                case KZChapter02Motion.Approach:
                    xu.localPosition = Vector3.Lerp(fromXu, new Vector3(-.05f, 0, -.1f), u); break;
                case KZChapter02Motion.GrabWrist:
                    xu.localPosition = Vector3.Lerp(fromXu, new Vector3(-.05f, 0, -.1f), u);
                    xuHand.position = Vector3.Lerp(xu.TransformPoint(handLocal), shenWrist.position, u); break;
                case KZChapter02Motion.PullAway:
                    shen.localPosition = Vector3.Lerp(fromShen, new Vector3(-1.05f, 0, .15f), u);
                    shenWrist.localPosition = Vector3.Lerp(wristLocal, new Vector3(-.12f, 1.2f, .08f), u);
                    xuHand.localPosition = Vector3.Lerp(xuHand.localPosition, handLocal, u); break;
                case KZChapter02Motion.BlockDoor:
                    xu.localPosition = Vector3.Lerp(fromXu, new Vector3(.2f, 0, -1.25f), u); break;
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
            playingPair = false;
            pair?.Hide();
            if (eastPerformer) eastPerformer.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
