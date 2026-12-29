using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KongZuo
{
    // One sampled take drives both characters, their morphs, the chair and the zipper.
    internal sealed class KZArgumentLive9 : IDisposable
    {
        const string Root = "KZLiveV9/";
        const string Asset = Root + "KZ_Pair_Live9";
        const float Duration = 29.5f;
        const float FirstVisible = 365f / 60f;
        readonly KZChapter02Echo owner;
        Transform stage;
        GameObject model;
        AnimationClip clip;
        KZChapter02Director director;
        KZEarly62 early;
        Camera camera;
        Light lamp;
        Vector3 savedLight;
        KZLive9Room room;
        AudioSource voice;
        readonly List<Renderer> man = new List<Renderer>();
        float seconds;
        double lastDSP;
        bool started, paused, visible, disposed, haveAudio;
        internal bool Finished => disposed || seconds >= Duration;

        // Times are in the complete 48 kHz recording, including its silent lead-in.
        static readonly float[] In = { 7.68f, 9.49f, 10.91f, 13.50f, 15.72f, 17.40f, 19.53f, 21.32f, 23.34f, 24.35f };
        static readonly float[] Out = { 9.23f, 10.64f, 13.12f, 15.72f, 16.99f, 19.53f, 21.01f, 22.96f, 24.35f, 26.30f };
        static readonly string[] Lines = {
            "你不能现在走。", "我知道。", "你不是说会和我一起吗？",
            "我知道。可外面还有人，", "再等一会儿。", "你是不是也觉得，",
            "我不该走？", "我不是那个意思。", "那就放开！", "你不能替我决定！"
        };
        internal int CaptionIndex
        {
            get
            {
                for (int i = 0; i < In.Length; ++i)
                    if (seconds >= In[i] && seconds < Out[i]) return i;
                return -1;
            }
        }
        internal string Caption { get { int i = CaptionIndex; return i < 0 ? "" : Lines[i]; } }

        internal KZArgumentLive9(KZChapter02Echo owner) { this.owner = owner; }
        Transform Node(string name)
        {
            var t = KZPose62.Bone(model.transform, name);
            if (!t) throw new InvalidOperationException("缺少演出节点 " + name);
            return t;
        }
        internal void Load()
        {
            director = KZChapter02Director.Current;
            if (!director || !director.player || !owner.argumentOrigin)
                throw new InvalidOperationException("第二章导演、玩家或演员锚点缺失。");
            camera = director.player.GetComponentInChildren<Camera>();
            if (!camera) throw new InvalidOperationException("没有找到第二章玩家相机。");
            var prefab = Resources.Load<GameObject>(Asset);
            var wav = Resources.Load<AudioClip>(Root + "KZ_Dialogue_V9");
            foreach (var c in Resources.LoadAll<AnimationClip>(Asset))
                if (c && !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)
                    && Mathf.Abs(c.length - Duration) < .04f && Mathf.Abs(c.frameRate - 60f) < .1f)
                { clip = c; break; }
            if (!prefab || !clip || !wav || Mathf.Abs(wav.length - Duration) > .03f)
                throw new InvalidOperationException("需要完整的 60 fps 双人动画和 29.5 秒配音。");
            early = KZEarly62.Get(director.gameObject);
            stage = new GameObject("化妆间 · V9 双人演出").transform;
            stage.SetParent(owner.transform, false);
            stage.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            model = Object.Instantiate(prefab, stage, false);
            model.name = "Pair_Live9";
            model.SetActive(true);
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            foreach (var a in model.GetComponentsInChildren<Animation>(true)) a.enabled = false;
            Node("ShenYun_Rig"); Node("XuChengshan_Rig"); Node("Chair_Walnut");
            Node("Bag_Cloth"); Node("Zipper_Runner");
            var looks = new Dictionary<string, Material>(StringComparer.Ordinal);
            foreach (var m in Resources.LoadAll<Material>(Root + "Looks")) if (m) looks[m.name] = m;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("XuNew_", StringComparison.Ordinal)) man.Add(r);
                if (r is SkinnedMeshRenderer sk)
                {
                    sk.updateWhenOffscreen = true;
                    if (sk.name == "ShenYun_Hands" || sk.name == "ShenYun_ContinuousQipao")
                    {
                        int count = sk.name == "ShenYun_Hands" ? 41 : 80;
                        if (!sk.sharedMesh || sk.sharedMesh.blendShapeCount < count)
                            throw new InvalidOperationException("请检查 Import BlendShapes 及 V9 文件版本。");
                    }
                }
                var slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; ++i)
                {
                    if (!slots[i] || !looks.TryGetValue(slots[i].name, out var replace))
                        throw new InvalidOperationException("材质缺失 " + r.name + " / " + slots[i]?.name);
                    slots[i] = replace;
                }
                r.sharedMaterials = slots;
            }
            if (man.Count == 0) throw new InvalidOperationException("许承山模型缺失。");
            clip.SampleAnimation(model, 0f);
            room = new KZLive9Room(owner, stage, Node("StageOrigin"), Node("DoorAxis"), Node("Downstage"));
            lamp = director.echoLight;
            if (lamp) savedLight = lamp.transform.position;
            voice = stage.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 0;
            voice.dopplerLevel = 0;
            voice.priority = 32;
            voice.clip = wav;
            if (director.echoAudio) voice.outputAudioMixerGroup = director.echoAudio.outputAudioMixerGroup;
            if (wav.loadState == AudioDataLoadState.Unloaded) wav.LoadAudioData();
            visible = true;
            ShowMan(false);
            Debug.Log("[空座 V9] 已接入 1770 帧双人演出，位置 " + room.Center.ToString("F2"), owner);
        }
        void ShowMan(bool value)
        {
            if (visible == value) return;
            visible = value;
            foreach (var r in man) if (r) r.forceRenderingOff = !value;
        }
        internal void Play()
        {
            if (disposed || started) return;
            started = true;
            lastDSP = AudioSettings.dspTime;
            voice.Play();
        }
        internal void SetPaused(bool pause)
        {
            if (!started || Finished || !voice || paused == pause) return;
            paused = pause;
            if (pause) voice.Pause();
            else { lastDSP = AudioSettings.dspTime; voice.UnPause(); }
        }
        internal void Tick()
        {
            if (!started || Finished || paused) return;
            // Interpolate between audio buffers. Never snap to integer frames or rewind on clip end.
            double now = AudioSettings.dspTime;
            float delta = (float)(now - lastDSP);
            lastDSP = now;
            if (delta <= 0 || delta > 1f) delta = Time.unscaledDeltaTime;
            float predicted = seconds + delta;
            if (voice && voice.isPlaying && voice.timeSamples > 0)
            {
                float t = voice.timeSamples / (float)voice.clip.frequency;
                haveAudio = true;
                float drift = t - predicted;
                predicted += Mathf.Abs(drift) > .065f ? drift : drift * .10f;
            }
            else if (haveAudio && seconds > Duration - .1f) predicted = Duration;
            seconds = Mathf.Clamp(predicted, seconds, Duration);
            clip.SampleAnimation(model, Mathf.Min(seconds, clip.length - .00001f));
            ShowMan(seconds >= FirstVisible);
        }
        internal void Frame()
        {
            if (disposed || room == null || !camera || !early || !director || !director.IsEcho) return;
            if (lamp) lamp.transform.position = room.Center + new Vector3(-1.15f, 2.2f, .19f);
            early.Capture(camera);
            room.Frame(camera, seconds);
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (voice) voice.Stop();
            if (early) early.Release();
            if (lamp) lamp.transform.position = savedLight;
            if (stage) { stage.gameObject.SetActive(false); Object.Destroy(stage.gameObject); }
        }
    }
}
