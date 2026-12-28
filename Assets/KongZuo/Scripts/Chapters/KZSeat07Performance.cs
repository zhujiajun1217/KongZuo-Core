using System.Collections;
using UnityEngine;

namespace KongZuo
{
    // One continuous, seat-relative take. The FBX holds the rig, cloth shapes and
    // brass key on the same clock. No Animator state changes in the other chapters.
    internal sealed class KZSeat07Performance
    {
        const float FramesPerSecond = 30f;
        // Match the front row without rescaling the actor root, the chair or the prop.
        const float ActorScale = 1.335f;
        const float PropScale = 1.16f;
        const float SeatDrop = .048f;
        static readonly Vector3 KeyRest = new Vector3(.324f, 1.029f, .232f);
        readonly Transform actor, original, hips, head, key, shoulder, elbow, wrist;
        readonly Transform leftFoot, rightFoot, leftShoulder, leftElbow, leftWrist, spine;
        readonly Transform middle, index, pinky, indexTip;
        readonly Quaternion? handBind;
        readonly GameObject model;
        Vector3 keyOffset;
        readonly AnimationClip take;
        readonly Camera eye;
        readonly Vector3 seat, startPosition, eyeLocalPosition;
        readonly Quaternion startRotation, eyeLocalRotation;
        readonly float startFov;
        readonly Vector3 playerView;
        readonly Quaternion playerFacing;
        readonly bool wasVisible;
        Material silk, skin;
        Light fill;

        internal static KZSeat07Performance TryCreate(KZShenYun actress, Camera camera, Vector3 seat)
        {
            var original = actress.transform.Find("ExternalModel");
            if (!camera || !original) return null;
            return Create(actress, original, camera, seat);
        }

        internal static KZSeat07Performance TryCreateApparition(KZShenYun actress)
        {
            var seat = actress.transform.position + KZShenYun.SeatOffset;
            return Create(actress, null, null, seat);
        }

        static KZSeat07Performance Create(KZShenYun actress, Transform original, Camera camera, Vector3 seat)
        {
            var source = Resources.Load<GameObject>("Seat07");
            var print = Resources.Load<Texture2D>("QingHua");
            if (!source || !print) return null;
            var clip = System.Array.Find(Resources.LoadAll<AnimationClip>("Seat07"),
                c => !c.name.StartsWith("__preview__") && c.length > 13.9f);
            if (!clip) return null;

            var model = Object.Instantiate(source, actress.transform, false);
            model.name = "Seat07";
            if (model.TryGetComponent(out Animator animator)) animator.enabled = false;
            var live = new KZSeat07Performance(actress.transform, original, camera, seat, model, clip);
            var forward = KZCastFit61.Bone(model.transform, "Facing");
            var origin = KZCastFit61.Bone(model.transform, "Origin");
            if (!live.spine || !live.leftShoulder || !live.leftElbow || !live.leftWrist || !live.leftFoot || !live.rightFoot || !live.hips || !live.head || !live.key || !live.shoulder || !live.elbow || !live.wrist || !forward || !origin)
            {
                live.Release();
                return null;
            }
            if (original) original.gameObject.SetActive(false);
            live.ApplyCostume(print);
            model.transform.localScale = Vector3.one * ActorScale;
            model.transform.localRotation = Quaternion.FromToRotation(
                actress.transform.InverseTransformDirection(forward.position - origin.position), Vector3.forward);
            if (!camera)
            {
                // The prologue has no key, follow camera or 1992 stage lighting.
                model.name = "ExternalModel";
                foreach (Transform child in actress.transform)
                    if (child != model.transform) child.gameObject.SetActive(false);
                live.key.gameObject.SetActive(false);
                live.fill = CreateBounce(model, 1.4f, 27f, 13f, new Color(.90f, .94f, 1f));
                live.SampleApparition(0f);
                return live;
            }

            // Warm, shadowless stage bounce for the actor at the lip of the stage.
            live.fill = CreateBounce(model, 5.2f, 59f, 28f, new Color(1f, .86f, .72f));
            live.Sample(0f);
            live.key.localScale *= PropScale / ActorScale;
            model.SetActive(false);
            return live;
        }

        static Light CreateBounce(GameObject model, float intensity, float angle, float inner, Color color)
        {
            var lamp = new GameObject("Seat07_Bounce");
            lamp.transform.SetParent(model.transform, false);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = angle;
            light.innerSpotAngle = inner;
            light.color = color;
            light.intensity = intensity;
            light.range = 4f;
            light.shadows = LightShadows.None;
            return light;
        }

        KZSeat07Performance(Transform actor, Transform original, Camera eye, Vector3 seat,
            GameObject model, AnimationClip clip)
        {
            this.actor = actor;
            this.original = original;
            this.eye = eye;
            this.seat = seat;
            this.model = model;
            take = clip;
            wasVisible = original && original.gameObject.activeSelf;
            startPosition = actor.position;
            startRotation = actor.rotation;
            if (eye)
            {
                eyeLocalPosition = eye.transform.localPosition;
                eyeLocalRotation = eye.transform.localRotation;
                startFov = eye.fieldOfView;
                playerView = eye.transform.position;
                playerFacing = eye.transform.rotation;
            }
            leftFoot = KZCastFit61.Bone(model.transform, "LeftFoot");
            rightFoot = KZCastFit61.Bone(model.transform, "RightFoot");
            hips = KZCastFit61.Bone(model.transform, "Hips");
            head = KZCastFit61.Bone(model.transform, "Head");
            key = KZCastFit61.Bone(model.transform, "BrassKey");
            spine = KZCastFit61.Bone(model.transform, "Spine1");
            leftShoulder = KZCastFit61.Bone(model.transform, "LeftArm");
            leftElbow = KZCastFit61.Bone(model.transform, "LeftForeArm");
            leftWrist = KZCastFit61.Bone(model.transform, "LeftHand");
            shoulder = KZCastFit61.Bone(model.transform, "RightArm");
            elbow = KZCastFit61.Bone(model.transform, "RightForeArm");
            middle = KZCastFit61.Bone(model.transform, "RightHandMiddle1");
            index = KZCastFit61.Bone(model.transform, "RightHandIndex1");
            pinky = KZCastFit61.Bone(model.transform, "RightHandPinky1");
            indexTip = KZCastFit61.Bone(model.transform, "RightHandIndex3");
            wrist = KZCastFit61.Bone(model.transform, "RightHand");
            foreach (var mesh in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var bones = mesh.bones;
                if (!elbow || !wrist) break;
                int forearm = System.Array.IndexOf(bones, elbow);
                int hand = System.Array.IndexOf(bones, wrist);
                if (forearm < 0 || hand < 0 || !mesh.sharedMesh) continue;
                var bind = mesh.sharedMesh.bindposes;
                handBind = (bind[forearm] * bind[hand].inverse).rotation;
                break;
            }
        }

        void ApplyCostume(Texture2D print)
        {
            KZCastFit61.Dress(model);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!slots[i]) continue;
                    if (slots[i].name == "Skin_legs")
                    {
                        // The final continuous arm mesh has no UVs for the legacy leg atlas.
                        if (!skin)
                        {
                            skin = new Material(slots[i]) { name = "ShenYunSkin" };
                            skin.SetTexture("_BaseMap", Texture2D.whiteTexture);
                            skin.SetColor("_BaseColor", new Color(.91f, .70f, .60f));
                            skin.SetFloat("_Smoothness", .19f);
                            skin.DisableKeyword("_NORMALMAP");
                        }
                        slots[i] = skin;
                    }
                    if (slots[i].name != "QipaoPrint") continue;
                    if (!silk)
                    {
                        silk = new Material(slots[i]) { name = "QingHua" };
                        silk.SetTexture("_BaseMap", print);
                        silk.SetColor("_BaseColor", Color.white);
                        silk.SetFloat("_Cull", 0);
                        silk.SetFloat("_Smoothness", .22f);
                    }
                    slots[i] = silk;
                }
                renderer.sharedMaterials = slots;
            }
        }

        static float Ease(float first, float last, float frame) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(first, last, frame));

        // The 1992 wooden armrest is higher than the upholstered chair in the take.
        // Translate both grip and prop, then solve the two arm segments at their
        // original lengths before guiding the wrist. Keep the baked finger curls.
        void MatchArmrest(float frame, float sit)
        {
            float release = 1f - Ease(338, 373, frame);
            // Sample the prop at rest before the lift, preserving its pendulum motion afterwards.
            if (frame <= 325f)
                keyOffset = seat + KeyRest - key.position + Vector3.up * (SeatDrop * (1f - sit));
            Vector3 correction = keyOffset * release;
            key.position += correction - Vector3.up * (SeatDrop * (1f - sit));
            float reach = Ease(276, 313, frame);
            if (reach <= 0f || release <= 0f) return;

            // Open the right shoulder toward the armrest so her elbow can stay
            // below the sleeve even when the high armrest brings the wrist close.
            float lean = reach * release;
            Vector3 grip = wrist.position + correction * reach;
            Vector3 lap = leftWrist.position;
            Quaternion gaze = head.rotation, hand = wrist.rotation, resting = leftWrist.rotation;
            spine.rotation = Quaternion.Euler(-7f * lean, 13f * lean, 0f) * spine.rotation;
            head.rotation = gaze;
            SolveLimb(leftShoulder, leftElbow, leftWrist, lap - leftWrist.position,
                new Vector3(.065f, -.075f, .015f) * lean);
            SolveLimb(shoulder, elbow, wrist, grip - wrist.position,
                new Vector3(.095f, -.12f, .01f) * lean);
            leftWrist.rotation = resting;
            wrist.rotation = hand;
            GuidePickup(frame);
        }

        void GuidePickup(float frame)
        {
            float weight = Ease(279, 300, frame) * (1f - Ease(350, 371, frame));
            if (weight <= 0 || !middle || !index || !pinky || !indexTip) return;
            // Carry the hand low until the finger pads reach the ring. The last
            // index joint is inside the finger, so offset to its pad in palm space.
            float close = Ease(297, 322, frame);
            Vector3 palm = (middle.position - wrist.position).normalized;
            Vector3 normal = Vector3.Cross(palm, index.position - pinky.position).normalized;
            Vector3 pinch = indexTip.position + .029f * normal - .007f * Vector3.Cross(normal, palm);
            Vector3 pivot = Vector3.Lerp(wrist.position, pinch, close);
            Vector3 aim = wrist.position - pivot;
            Vector3 drop = Vector3.down * (.124f * weight * (1f - close));
            Quaternion hand = wrist.rotation;
            SolveLimb(shoulder, elbow, wrist, drop, new Vector3(-.012f, .03f, -.034f) * weight);
            // Rotating about the pinch moves the wrist, changing the forearm
            // direction. Refine both together from this sample, independent of FPS.
            for (int j = 0; j < 4; j++)
            {
                Vector3 lower = wrist.position - elbow.position;
                Quaternion delta = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(palm, lower), .94f * weight);
                Vector3 target = pivot + drop + delta * aim;
                SolveLimb(shoulder, elbow, wrist, target - wrist.position);
                wrist.rotation = delta * hand;
            }

            // Extract only the roll around the forearm from the bind-relative
            // hand rotation. Counter-rotate the hand to preserve the grip.
            if (handBind.HasValue)
            {
                Quaternion keep = wrist.rotation;
                Vector3 axis = (wrist.position - elbow.position).normalized;
                Quaternion diff = keep * Quaternion.Inverse(elbow.rotation * handBind.Value);
                float roll = Vector3.Dot(new Vector3(diff.x, diff.y, diff.z), axis);
                float angle = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(roll, diff.w) * Mathf.Rad2Deg);
                elbow.rotation = Quaternion.AngleAxis(angle * .78f * weight, axis) * elbow.rotation;
                wrist.rotation = keep;
            }
        }

        static void SolveLimb(Transform rootBone, Transform joint, Transform end, Vector3 offset, Vector3 bias = default)
        {
            Vector3 root = rootBone.position;
            Vector3 upper = joint.position - root;
            Vector3 lower = end.position - joint.position;
            Quaternion endRotation = end.rotation;
            Vector3 target = end.position + offset;
            Vector3 axis = (target - root).normalized;
            float distance = Mathf.Clamp((target - root).magnitude,
                Mathf.Abs(upper.magnitude - lower.magnitude) + .0001f,
                upper.magnitude + lower.magnitude - .0001f);
            float along = (upper.sqrMagnitude - lower.sqrMagnitude + distance * distance) / (2f * distance);
            float radius = Mathf.Sqrt(Mathf.Max(0, upper.sqrMagnitude - along * along));
            // Carry the bend plane along with the end target to avoid joint flips.
            Vector3 hint = upper + offset * .59f + bias;
            Vector3 pole = Vector3.ProjectOnPlane(hint, axis).normalized;
            Vector3 bend = axis * along + pole * radius;
            rootBone.rotation = Quaternion.FromToRotation(upper, bend) * rootBone.rotation;
            joint.rotation = Quaternion.FromToRotation(end.position - joint.position,
                axis * distance - bend) * joint.rotation;
            end.rotation = endRotation;
        }

        internal void SampleApparition(float elapsed)
        {
            // Hold the seated beat with folded hands, before the reach for the key.
            float frame = 242f + 6f * (1f - Mathf.Cos(elapsed * 1.6f));
            Sample((frame - 1f) / FramesPerSecond);
        }

        void Sample(float time)
        {
            float frame = time * FramesPerSecond + 1f;
            float sit = Ease(202, 242, frame);
            actor.SetPositionAndRotation(seat - Vector3.up * (SeatDrop * sit), Quaternion.identity);
            take.SampleAnimation(model, time);
            if (sit > 0f)
            {
                // Lower the pelvis to the wooden seat without pushing the shoes through the floor.
                Vector3 offset = Vector3.up * (SeatDrop * sit);
                SolveLimb(leftFoot.parent.parent, leftFoot.parent, leftFoot, offset);
                SolveLimb(rightFoot.parent.parent, rightFoot.parent, rightFoot, offset);
            }
            // Keep both hands together as the chest turns. Let the elbows drop
            // in the actor's shoulder plane, easing out before reaching for the key.
            float folded = 1f - Ease(237, 274, frame);
            if (folded > 0f)
            {
                Vector3 across = (shoulder.position - leftShoulder.position).normalized * folded;
                SolveLimb(leftShoulder, leftElbow, leftWrist, Vector3.zero, across * .043f);
                SolveLimb(shoulder, elbow, wrist, Vector3.zero, across * -.065f);
            }
            if (eye) MatchArmrest(frame, sit);
            var lightPosition = head.position + new Vector3(-.20f, .48f, 1.65f);
            fill.transform.SetPositionAndRotation(lightPosition,
                Quaternion.LookRotation(head.position - Vector3.up * (eye ? .24f : 0f) - lightPosition));
        }

        Vector3 Aisle => seat + new Vector3(-1.63f, 1.71f, 1.53f);
        Vector3 EmptySeat => seat + new Vector3(0f, 1.08f, .05f);
        Vector3 Opening => Vector3.Lerp(EmptySeat, Vector3.Lerp(hips.position, head.position, .31f), .62f);

        void Compose(Vector3 position, Vector3 subject, float lens)
        {
            eye.transform.SetPositionAndRotation(position, Quaternion.LookRotation(subject - position));
            eye.fieldOfView = lens;
        }

        // Follow the short arc around the reserved seat, even for an approach
        // from behind it. Keep the lens clear of the armrest and seated crowd.
        const float ReturnStart = 368f;
        const float AtPlayer = 381f;
        const float FadeStart = 403f;
        const float FadeDuration = 1.30f;

        IEnumerator Travel(bool returning, KZSeat07Dissolve dissolve)
        {
            Vector3 mark = returning ? eye.transform.position : Aisle;
            Quaternion facing = returning ? eye.transform.rotation : Quaternion.LookRotation(Opening - Aisle);
            float lens = returning ? eye.fieldOfView : 55f;
            Vector3 from = playerView - seat, to = mark - seat;
            float a = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
            float b = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float arc = Mathf.DeltaAngle(a, b);
            float duration = (returning ? 1.58f : 2.55f) + Mathf.Abs(arc) / 115f;
            Renderer[] parts = null;
            float r0 = new Vector2(from.x, from.z).magnitude;
            float r1 = new Vector2(to.x, to.z).magnitude;
            Vector3 startAim = playerView + playerFacing * Vector3.forward * Vector3.Distance(playerView, EmptySeat);
            Vector3 endAim = mark + facing * Vector3.forward * Vector3.Distance(mark, EmptySeat);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0, 1, t / duration);
                if (returning) u = 1f - u;
                float angle = (a + arc * u) * Mathf.Deg2Rad;
                float bow = 4f * u * (1f - u);
                float radius = Mathf.Lerp(r0, r1, u) + .18f * bow;
                float height = Mathf.Lerp(from.y, to.y, u) + bow * Mathf.Lerp(.22f, 1.25f, Ease(55, 120, Mathf.Abs(arc)));
                Vector3 point = seat + new Vector3(Mathf.Sin(angle) * radius, height, Mathf.Cos(angle) * radius);
                Vector3 focus = Vector3.Lerp(startAim, endAim, u);
                Compose(point, Vector3.Lerp(focus, EmptySeat, .35f * bow), Mathf.Lerp(startFov, lens, u));
                eye.transform.rotation = Quaternion.Slerp(playerFacing, eye.transform.rotation, Ease(0, .15f, u));
                if (returning)
                {
                    // Stretch only the inspection beat. Land before her blink and upward glance.
                    float frame = Mathf.Lerp(ReturnStart, AtPlayer, t / duration);
                    Sample((frame - 1f) / FramesPerSecond);
                }
                else if (t >= duration * .41f)
                {
                    if (parts == null)
                    {
                        model.SetActive(true);
                        parts = System.Array.FindAll(model.GetComponentsInChildren<Renderer>(),
                            part => part.enabled && !part.forceRenderingOff && !part.transform.IsChildOf(key));
                    }
                    float amount = Mathf.InverseLerp(.41f, .98f, t / duration);
                    if (amount < 1f) dissolve.RevealActor(parts, head.position, amount);
                }
                yield return null;
            }
            if (!returning)
            {
                model.SetActive(true);
                dissolve.RevealActor(parts, head.position, 1f);
            }
            eye.transform.SetPositionAndRotation(returning ? playerView : mark, returning ? playerFacing : facing);
            eye.fieldOfView = returning ? startFov : lens;
        }

        void FrameTake(float frame)
        {
            // Drift across the front aisle, with the empty chair as a fixed
            // reference until her body occupies it.
            float orbit = Ease(1, 255, frame);
            Vector3 point = Vector3.Lerp(Aisle, seat + new Vector3(.84f, 1.74f, 1.56f), orbit);
            point.z += .39f * Mathf.Sin(Mathf.PI * orbit);
            var focus = Vector3.Lerp(Opening, Vector3.Lerp(hips.position, head.position, .4f),
                Ease(1, 135, frame));
            // Keep headroom as she crosses the nearest point of the arc.
            Vector3 toHead = head.position - point;
            toHead.y = 0;
            focus.y = Mathf.Max(focus.y, head.position.y + .36f - .375f * toHead.magnitude);
            float push = Ease(245, 311, frame);
            if (frame < 360f)
            {
                // Compose the ring below centre. Track the lift after contact.
                Vector3 close = seat + new Vector3(.78f, 1.49f, 1.19f);
                Vector3 hand = seat + new Vector3(.273f, 1.147f, .241f);
                hand += (key.position - seat - KeyRest) * .75f;
                // As the key swings off the wood its teeth drop below the ring.
                hand.y -= .043f * Ease(332, 346, frame);
                Compose(Vector3.Lerp(point, close, push), Vector3.Lerp(focus, hand, push),
                    Mathf.Lerp(55f - 4f * orbit, 22f, push));
                return;
            }
            // Cut on the lift to the opposite three-quarter angle.
            float inspect = Ease(360, 420, frame);
            Compose(seat + new Vector3(-.86f - .08f * inspect, 1.68f, 1.53f),
                seat + new Vector3(.067f, 1.482f, .16f), 33f - 1.5f * inspect);
        }

        internal IEnumerator Play(Transform[] heads, KZSeat07Dissolve dissolve)
        {
            yield return Travel(false, dissolve);
            int step = 0;
            bool turned = false, pickedUp = false;
            for (float t = 0f; t < (ReturnStart - 1f) / FramesPerSecond; t += Time.deltaTime)
            {
                if (!model || !actor) yield break;
                Sample(t);
                float frame = t * FramesPerSecond + 1f;
                FrameTake(frame);
                if (frame < 155) KZAudioFeedback.ActorStep((frame - 14) / 21f, ref step);
                if (!turned && frame >= 258)
                {
                    turned = true;
                    if (heads != null)
                        foreach (Transform h in heads)
                            if (h) KZAudienceFit.BeginTurn(h, head.position);
                }
                if (!pickedUp && frame >= 337)
                {
                    pickedUp = true;
                    KZAudioFeedback.PlayCue(KZSoundCue.Key);
                }
                yield return null;
            }
            Sample((ReturnStart - 1f) / FramesPerSecond);
            FrameTake(ReturnStart);
            yield return Travel(true, dissolve);

            // Keep her live in the restored player view as the memory fades.
            float tail = (AtPlayer - 1f) / FramesPerSecond;
            float fade = (FadeStart - 1f) / FramesPerSecond;
            for (float t = tail; t < fade + FadeDuration; t += Time.deltaTime)
            {
                if (!model || !actor) yield break;
                Sample(Mathf.Min(t, take.length));
                if (t >= fade) dissolve.ReturnToPlayer((t - fade) / FadeDuration);
                yield return null;
            }
            dissolve.ReturnToPlayer(1f);
        }

        internal void Release()
        {
            if (eye)
            {
                eye.transform.SetLocalPositionAndRotation(eyeLocalPosition, eyeLocalRotation);
                eye.fieldOfView = startFov;
            }
            if (model)
            {
                model.SetActive(false);
                Object.Destroy(model);
            }
            if (silk) Object.Destroy(silk);
            if (skin) Object.Destroy(skin);
            if (actor) actor.SetPositionAndRotation(startPosition, startRotation);
            if (original) original.gameObject.SetActive(wasVisible);
        }
    }
}
