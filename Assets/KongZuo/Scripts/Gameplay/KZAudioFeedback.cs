using UnityEngine;

namespace KongZuo
{
    public enum KZSoundCue
    {
        Paper,
        Door,
        Phone,
        Key,
        Gong,
        PuzzleSuccess,
        PuzzleFailure,
        ReceiverUp,
        ReceiverDown,
        LiftPaper,
        Stow,
        Drawer,
        Latch,
        BumpWood,
        BumpMetal,
        BumpSolid,
        Knock,
        EastDoorPalm,
        ApparitionHeartbeat
    }

    // Mainline clips are shared by all three scenes. Keep authored ambience and puzzle cues.
    [DisallowMultipleComponent]
    public sealed class KZAudioFeedback : MonoBehaviour
    {
        public static KZAudioFeedback Current { get; private set; }

        [Header("环境、备用音效与剧情提示")]
        [SerializeField] private AudioClip ambienceLoop;
        [SerializeField] private AudioClip paper;
        [SerializeField] private AudioClip door;
        [SerializeField] private AudioClip phone;
        [SerializeField] private AudioClip key;
        [SerializeField] private AudioClip gong;
        [SerializeField] private AudioClip puzzleSuccess;
        [SerializeField] private AudioClip puzzleFailure;

        [Header("音量")]
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.28f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.72f;

        private readonly System.Collections.Generic.Dictionary<KZSoundCue, AudioClip> mainline = new();
        private readonly AudioClip[] woodSteps = new AudioClip[3];
        private readonly AudioClip[] stoneSteps = new AudioClip[3];
        private int nextStep;

        private void LoadMainlineSounds()
        {
            foreach (KZSoundCue cue in System.Enum.GetValues(typeof(KZSoundCue)))
            {
                var clip = Resources.Load<AudioClip>("KZMainlineSfx/" + cue);
                if (clip) mainline[cue] = clip;
            }
            for (int i = 0; i < woodSteps.Length; i++)
            {
                woodSteps[i] = Resources.Load<AudioClip>("KZMainlineSfx/StepWood" + i);
                stoneSteps[i] = Resources.Load<AudioClip>("KZMainlineSfx/StepStone" + i);
            }
            var knock = Resources.Load<AudioClip>("ShenYun/KnockWood");
            if (knock) mainline[KZSoundCue.Knock] = knock;
            if (mainline.TryGetValue(KZSoundCue.Phone, out var ring)) phone = ring;
        }

        // One walk cycle has two contacts. Only play the latest contact after a long frame.
        internal static void ActorStep(float steps, ref int lastStep)
        {
            int contact = Mathf.FloorToInt(steps + .5f);
            if (contact <= lastStep) return;
            lastStep = contact;
            if (Current) Current.PlayStep(false, false);
        }

        public void PlayStep(bool outside, bool sprinting)
        {
            var steps = outside ? stoneSteps : woodSteps;
            var clip = steps[nextStep];
            nextStep = (nextStep + 1) % steps.Length;
            if (clip && sfxSource && sfxVolume > 0f)
                sfxSource.PlayOneShot(clip, sfxVolume * (sprinting ? 1f : .78f));
        }

        private AudioSource musicSource;
        private AudioSource sfxSource;
        private AudioSource phoneRingSource;
        public bool IsPhoneRinging => phoneRingSource != null && phoneRingSource.isPlaying;

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Debug.LogWarning("[空座] 当前场景有重复的 KZAudioFeedback；已忽略后加载的组件。", this);
                enabled = false;
                return;
            }
            Current = this;
            if (KZMainlineTheatre.IsMainlineScene(gameObject.scene.name)) LoadMainlineSounds();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;

            AudioSource[] existing = GetComponents<AudioSource>();
            musicSource = existing.Length > 0 ? existing[0] : gameObject.AddComponent<AudioSource>();
            sfxSource = existing.Length > 1 ? existing[1] : gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
        }

        private void Start()
        {
            if (Current != this || musicSource == null || ambienceLoop == null) return;
            musicSource.clip = ambienceLoop;
            musicSource.volume = ambienceVolume;
            musicSource.Play();
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if(scene.name!=KZSceneNames.Prologue)SetPhoneRinging(false);
        }

        private void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Current == this) Current = null;
        }

        public static void SetPhoneRinging(bool ring)
        {
            if(Current==null)return;
            if(!ring){if(Current.phoneRingSource!=null)Current.phoneRingSource.Stop();return;}
            if(Current.phone==null)return;
            if(Current.phoneRingSource==null)
            {
                var host=new GameObject("办公室来电铃声");host.transform.SetParent(Current.transform,false);
                Current.phoneRingSource=host.AddComponent<AudioSource>();
                Current.phoneRingSource.playOnAwake=false;Current.phoneRingSource.loop=true;
                Current.phoneRingSource.spatialBlend=0f;
            }
            if(Current.phoneRingSource.isPlaying || AudioListener.pause)return;
            Current.phoneRingSource.clip=Current.phone;
            Current.phoneRingSource.volume=Current.sfxVolume * .65f;
            Current.phoneRingSource.Play();
        }

        public static void PlayCue(KZSoundCue cue)
        {
            if (Current != null) Current.Play(cue);
        }

        public void Play(KZSoundCue cue)
        {
            if (sfxSource == null) return;
            if (mainline.TryGetValue(cue, out var effect))
            {
                if (sfxVolume > 0f) sfxSource.PlayOneShot(effect, sfxVolume);
                return;
            }
            AudioClip clip = null;
            switch (cue)
            {
                case KZSoundCue.Paper: clip = paper; break;
                case KZSoundCue.Door: clip = door; break;
                case KZSoundCue.Phone: clip = phone; break;
                case KZSoundCue.Key: clip = key; break;
                case KZSoundCue.Gong: clip = gong; break;
                case KZSoundCue.PuzzleSuccess: clip = puzzleSuccess; break;
                case KZSoundCue.PuzzleFailure: clip = puzzleFailure; break;
            }
            if (clip != null && sfxVolume > 0f) sfxSource.PlayOneShot(clip, sfxVolume);
        }
    }
}
