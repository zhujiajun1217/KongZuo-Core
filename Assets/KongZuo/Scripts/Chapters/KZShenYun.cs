using System;
using System.Collections.Generic;
using UnityEngine;

namespace KongZuo
{
    [DisallowMultipleComponent]
    public sealed class KZShenYun : MonoBehaviour
    {
        const string ModelPath = "KZCast61/Solo";
        // World scale is set once. The pose, not renderer bounds, determines height.
        internal const float Scale = KZCastFit61.SoloScale;
        internal const float SeatStart = .42753f * Scale;
        internal const float Stride = .955f * Scale;
        internal const float DoorDistance = .478f * Scale;

        // Zero-based sample numbers, at 60 Hz. Shared by sound, blink and pose sampling.
        internal static readonly int[] DoorHits = { 13, 26, 38, 81, 100 };
        internal const float SeatFrame = 157f / 60f;
        internal const float Pickup = 234f / 60f;
        internal const float Tuck = 281f / 60f;
        internal const float LastFrame = 341f / 60f;
        internal static readonly Vector3 SeatOffset = new Vector3(-.022f, 0f, .045f);

        [SerializeField] bool prologue;
        readonly Dictionary<Renderer, Material[]> originalMaterials = new Dictionary<Renderer, Material[]>();
        readonly List<Material> refinedMaterials = new List<Material>();
        readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        readonly Dictionary<string, int> faceKeys = new Dictionary<string, int>();
        Animator animator;
        SkinnedMeshRenderer face;
        SkinnedMeshRenderer dress;
        int drape = -1;
        GameObject instance;
        KZCastFit61.SeatSolver seated;
        Transform finger;
        Transform cuff;
        Transform key;
        Transform keySlot;
        Vector3 seat;
        Quaternion keyRotation;
        bool lifted;
        Vector3 gripOffset;
        Quaternion gripRotation;
        bool ready;
        float shadowTime;
        KZSeat07Performance apparition;
        internal bool UsesSeat07Model => apparition != null;

        public void SetPrologue() => prologue = true;
        void ApplyAppearance()
        {
            if (originalMaterials.Count == 0)
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                    originalMaterials[renderer] = renderer.sharedMaterials;

            foreach (var pair in originalMaterials)
                if (pair.Key) pair.Key.sharedMaterials = pair.Value;
            foreach (Material material in refinedMaterials)
                if (material) Destroy(material);
            refinedMaterials.Clear();

            var cache = new Dictionary<Material, Material>();
            foreach (var pair in originalMaterials)
            {
                if (!pair.Key) continue;
                var slots = (Material[])pair.Value.Clone();
                for (int i = 0; i < slots.Length; ++i)
                {
                    Material source = slots[i];
                    if (!source) continue;
                    if (!cache.TryGetValue(source, out Material copy))
                    {
                        copy = new Material(source) { name = source.name + " (Refined)" };
                        string name = source.name;
                        if (name.StartsWith("Std_Skin_", StringComparison.Ordinal) || name == "Skin_legs")
                        {
                            if (copy.HasProperty("_BaseColor"))
                                copy.SetColor("_BaseColor", new Color(1f, .93f, .89f, 1));
                            if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", .2f);
                            if (copy.HasProperty("_BumpScale")) copy.SetFloat("_BumpScale", .34f);
                        }
                        else if (name.StartsWith("Std_Eye_", StringComparison.Ordinal))
                        {
                            if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", .71f);
                        }
                        else if (name == "QipaoPrint" || name == "IndigoBinding")
                        {
                            if (name == "QipaoPrint" && copy.HasProperty("_BaseColor"))
                                copy.SetColor("_BaseColor", new Color(.79f, .85f, .89f, 1));
                            if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", .2f);
                            if (copy.HasProperty("_BumpScale")) copy.SetFloat("_BumpScale", .52f);
                        }
                        else if (name.Contains("Transparency") || name == "TempleSilk")
                        {
                            if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", .22f);
                            if (copy.HasProperty("_Cutoff")) copy.SetFloat("_Cutoff", .2f);
                        }
                        cache.Add(source, copy);
                        refinedMaterials.Add(copy);
                    }
                    slots[i] = copy;
                }
                pair.Key.sharedMaterials = slots;
            }
        }

        void OnDestroy()
        {
            apparition?.Release();
            foreach (Material material in refinedMaterials)
                if (material) Destroy(material);
        }

        internal bool Prepare()
        {
            if (ready) return true;
            if (prologue)
            {
                apparition = KZSeat07Performance.TryCreateApparition(this);
                if (apparition != null)
                {
                    ready = true;
                    return true;
                }
                Debug.LogWarning("[空座] 序章七号座模型加载失败，使用备用人物。", this);
            }
            string path = ModelPath;
            var source = Resources.Load<GameObject>(path);
            if (!source) { path = "ShenYun/ShenYun"; source = Resources.Load<GameObject>(path); }
            if (source == null) return Missing("角色 FBX");
            AnimationClip[] imported = Resources.LoadAll<AnimationClip>(path);
            foreach (var clip in imported)
            {
                if (clip.name.StartsWith("__preview__", StringComparison.Ordinal)) continue;
                foreach (string name in new[] { "Idle", "Walk", "Seat07", "EastKnock" })
                    if (clip.name.EndsWith(name, StringComparison.Ordinal)) clips[name] = clip;
            }
            // A model importer can choose its own display names for multi-take FBX files.
            // These four takes have distinct, fixed sample counts.
            if (clips.Count < 4)
            {
                foreach (var clip in imported)
                {
                    if (clip.name.StartsWith("__preview__", StringComparison.Ordinal) || clips.ContainsValue(clip)) continue;
                    int intervals = Mathf.RoundToInt(clip.length * 60);
                    string id = intervals == 180 ? "Idle" : intervals == 30 ? "Walk" :
                        intervals == 341 ? "Seat07" : intervals == 121 ? "EastKnock" : null;
                    if (id != null && !clips.ContainsKey(id)) clips[id] = clip;
                }
            }
            if (clips.Count != 4) return Missing("动作片段");
            var anchor = new GameObject("ExternalModel").transform;
            anchor.SetParent(transform, false);
            anchor.localScale = Vector3.one * Scale;
            var model = Instantiate(source, anchor, false);
            instance = model;
            animator = model.GetComponent<Animator>();
            if (animator) animator.enabled = false;
            if (path == ModelPath) KZCastFit61.Dress(model);
            ApplyAppearance();
            clips["Idle"].SampleAnimation(instance, 0f);

            Transform origin = null, front = null;
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                if (part.name == "FacingReference") front = part;
                if (part.name == "FeetOrigin") origin = part;
                if (part.name.EndsWith("RightHandMiddle3", StringComparison.Ordinal)) finger = part;
                if (part.name.EndsWith("LeftHand", StringComparison.Ordinal)) cuff = part;
            }
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.updateWhenOffscreen = true;
                if (skin.name == "ShenYun_Face" || (skin.sharedMesh && skin.sharedMesh.blendShapeCount >= 140)) face = skin;
                if (skin.name == "ShenYun_Character") dress = skin;
                if (skin.sharedMesh)
                    for (int i = 0; i < skin.sharedMesh.blendShapeCount; i++)
                        if (skin.sharedMesh.GetBlendShapeName(i).EndsWith("SeatDrape", StringComparison.Ordinal))
                        {
                            dress = skin;
                            drape = i;
                        }
            }
            if (!front || !origin || !face || !dress || drape < 0 || !finger || !cuff)
            {
                model.SetActive(false);
                Destroy(anchor.gameObject);
                return Missing("骨骼、朝向标记或蒙皮");
            }
            Vector3 forward = transform.InverseTransformVector(front.position - origin.position);
            anchor.localRotation = Quaternion.FromToRotation(forward.normalized, Vector3.forward);
            anchor.localPosition -= transform.InverseTransformPoint(origin.position);
            seated = new KZCastFit61.SeatSolver(model.transform);
            if (!seated.Ready)
            {
                anchor.gameObject.SetActive(false);
                Destroy(anchor.gameObject);
                return Missing("腿部关节");
            }

            for (int i = 0; i < face.sharedMesh.blendShapeCount; i++)
            {
                string name = face.sharedMesh.GetBlendShapeName(i);
                faceKeys[name.Substring(name.LastIndexOf('.') + 1)] = i;
            }

            foreach (Transform child in transform)
                if (child != anchor) child.gameObject.SetActive(false);
            ready = true;
            if (prologue) transform.position += SeatOffset;
            return true;
        }

        bool Missing(string part)
        {
            Debug.LogError("[空座] 沈芸缺少" + part + "，请检查 Cast61 的 Solo.fbx 导入设置。", this);
            return false;
        }

        void OnEnable()
        {
            if (!Prepare()) return;
            shadowTime = 0;
            if (UsesSeat07Model) apparition.SampleApparition(0f);
            else Pose(prologue ? "Seat07" : "Idle", prologue ? SeatFrame : 0);
        }

        void Update()
        {
            if (!ready || !prologue) return;
            shadowTime += Time.deltaTime;
            if (UsesSeat07Model) apparition.SampleApparition(shadowTime);
            else Pose("Seat07", SeatFrame + .22f * (1f - Mathf.Cos(shadowTime * 1.6f)));
        }

        internal void BindKey(Transform slot, Vector3 anchor)
        {
            seat = anchor;
            keySlot = slot;
            if (!slot) return;
            if (!key)
            {
                var asset = Resources.Load<GameObject>("ShenYun/OldKey");
                if (!asset) return;
                foreach (Transform part in slot) part.gameObject.SetActive(false);
                foreach (var collider in slot.GetComponents<Collider>()) collider.enabled = false;
                foreach (var renderer in slot.GetComponents<Renderer>()) renderer.enabled = false;
                slot.localScale = Vector3.one;
                key = Instantiate(asset, slot, false).transform;
                key.name = "ExternalModel";
                keyRotation = key.localRotation;
            }
            lifted = false;
            slot.gameObject.SetActive(true);
            slot.position = seat + new Vector3(.246f, .6695f, .140f);
            key.localPosition = Vector3.zero;
            key.localRotation = keyRotation;
        }

        void MoveKey(float time)
        {
            if (!key || !keySlot || time < Pickup) return;
            if (time >= Tuck)
            {
                keySlot.gameObject.SetActive(false);
                return;
            }
            if (!lifted)
            {
                // Keep the key at the point where the fingertip first touches its shaft.
                gripOffset = Quaternion.Inverse(finger.rotation) * (key.position - finger.position);
                gripRotation = Quaternion.Inverse(finger.rotation) * key.rotation;
                lifted = true;
            }
            float tuck = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4.40f, Tuck, time));
            Vector3 grip = finger.position + finger.rotation * gripOffset;
            key.position = Vector3.Lerp(grip, cuff.position, tuck);
            key.rotation = Quaternion.Slerp(finger.rotation * gripRotation, cuff.rotation * keyRotation, tuck);
        }

        internal void Pose(string take, float time)
        {
            if (!ready || !isActiveAndEnabled) return;
            AnimationClip clip = clips[take];
            seated.Restore();
            float t = take == "Walk" || take == "Idle" ? Mathf.Repeat(time, clip.length) :
                Mathf.Clamp(time, 0, clip.length);
            clip.SampleAnimation(instance, t);
            bool sitting = take == "Seat07";
            if (drape >= 0)
                dress.SetBlendShapeWeight(drape, sitting ? 100f * DrapeAt(t) : 0);
            if (sitting)
            {
                seated.Place(t);
                MoveKey(t);
            }

            bool panic = take == "EastKnock";
            float blink = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat(time, 3.3f) - 1.08f) / .078f);
            float frame = 1f + 60f * t;
            float listen = 0, strain = 0, call = 0;
            if (panic)
            {
                listen = Ease((frame - 41) / 12) * (1 - Ease((frame - 65) / 10)) + Ease((frame - 105) / 15);
                foreach (int hit in DoorHits)
                    strain += Pulse(frame, hit + 2.5f, 4.5f);
                blink = Mathf.Max(.84f * Pulse(frame, 42, 4.3f),
                    Mathf.Max(.58f * Pulse(frame, 85, 3.2f), .36f * Pulse(frame, 16, 3.3f)));
                call = .43f + .43f * Pulse(frame, 12, 11) + .42f * Pulse(frame, 33, 11)
                    + .55f * Pulse(frame, 78, 10) + .34f * Pulse(frame, 96, 8) - .33f * listen;
            }
            float lids = panic ? 5 + 88 * blink : 9.5f + 90.5f * blink;
            if (!panic)
                lids = 6f + 94f * blink;
            float brow = panic ? 46 + 24 * call + 9 * listen : 0;
            float pinch = panic ? 39 + 18 * strain : 0;
            float wide = panic ? (25 + 12 * listen) * (1 - blink) * (1 - strain) : 0;
            float frown = panic ? 18 + 8 * listen : 0;
            float tense = panic ? 12 + 8 * call : 0;
            SetFace("Eye_Blink_L", lids);
            SetFace("Eye_Blink_R", lids);
            SetFace("Brow_Raise_Inner_L", brow);
            SetFace("Brow_Raise_Inner_R", .9f * brow);
            SetFace("Brow_Compress_L", pinch);
            SetFace("Brow_Compress_R", .9f * pinch);
            SetFace("Brow_Drop_L", panic ? 9 + 7 * strain : 0);
            SetFace("Brow_Drop_R", panic ? 9 + 7 * strain : 0);
            SetFace("Eye_Wide_L", wide);
            SetFace("Eye_Wide_R", wide);
            SetFace("Eye_Squint_L", 15 * strain);
            SetFace("Eye_Squint_R", 15 * strain);
            SetFace("Mouth_Frown_L", frown);
            SetFace("Mouth_Frown_R", .9f * frown);
            SetFace("Mouth_Stretch_L", tense);
            SetFace("Mouth_Stretch_R", .9f * tense);
            SetFace("Nose_Nostril_Dilate_L", 24 * call);
            SetFace("Nose_Nostril_Dilate_R", 24 * call);
            SetFace("V_Lip_Open", panic ? 12 + 47 * call : 0);
            SetFace("V_Open", 23 * call);
            SetFace("Jaw_Open", panic ? 6 + 31 * call : 0);
            if (!panic)
            {
                SetFace("Brow_Raise_Inner_L", 3f);
                SetFace("Brow_Raise_Inner_R", 1.5f);
                SetFace("Mouth_Smile_L", 4.5f);
                SetFace("Mouth_Smile_R", 3f);
            }
        }

        static float Ease(float u) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(u));
        static float Pulse(float frame, float centre, float radius) =>
            Ease(1 - Mathf.Abs(frame - centre) / radius);

        static float DrapeAt(float time)
        {
            float frame = time * 60 + 1;
            if (frame < 95) return Mathf.Lerp(0f, .17f, Mathf.InverseLerp(75, 95, frame));
            if (frame < 118) return Mathf.Lerp(.17f, .63f, Mathf.InverseLerp(95, 118, frame));
            return Mathf.Lerp(.63f, 1f, Mathf.InverseLerp(118, 142, frame));
        }

        void SetFace(string name, float weight)
        {
            if (faceKeys.TryGetValue(name, out int index)) face.SetBlendShapeWeight(index, weight);
        }
    }
}
