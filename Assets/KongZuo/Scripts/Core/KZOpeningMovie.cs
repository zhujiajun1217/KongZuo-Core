using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KongZuo
{
    // Only Bootstrap owns this overlay. It never modifies saves, scenes, or player state.
    public sealed class KZOpeningMovie : MonoBehaviour
    {
        private const string MoviePath = "KongZuoIntro/Opening";
        private const float PrepareTimeout = 12f;
        private const float FirstFrameTimeout = 5f;

        private VideoPlayer video;
        private AudioSource movieAudio, backgroundAudio;
        private bool backgroundWasMuted, mutedBackground;
        private RenderTexture target;
        private RawImage picture;
        private Button skipButton;
        private Text status;
        private bool requestedSkip, failed, ended, loading;
        private float createdAt;

        public static KZOpeningMovie Create(Transform canvas, Font font)
        {
            var host = new GameObject("KZ_OpeningMovie", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)host.transform;
            rect.SetParent(canvas, false);
            Stretch(rect);
            rect.SetAsLastSibling();
            var background = host.GetComponent<Image>();
            background.color = Color.black;
            background.raycastTarget = true; // Blocks the underlying menu.

            var result = host.AddComponent<KZOpeningMovie>();
            result.BuildUI(font);
            return result;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static RectTransform Child(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Text Label(RectTransform parent, Font font, string text, int size)
        {
            var rect = Child("Label", parent);
            Stretch(rect);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = new Color(.90f, .85f, .77f);
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private void BuildUI(Font font)
        {
            var rect = Child("Film", transform);
            Stretch(rect);
            var fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;
            picture = rect.gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            picture.enabled = false;

            var textRect = Child("Status", transform);
            textRect.anchorMin = new Vector2(.12f, .25f);
            textRect.anchorMax = new Vector2(.88f, .75f);
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            status = Label(textRect, font, "正在准备前情提要…", 24);

            var buttonRect = Child("Skip", transform);
            buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = new Vector2(1, 0);
            buttonRect.anchoredPosition = new Vector2(-26, 26);
            buttonRect.sizeDelta = new Vector2(242, 50);
            var fill = buttonRect.gameObject.AddComponent<Image>();
            fill.color = new Color(.07f, .06f, .05f, .82f);
            skipButton = buttonRect.gameObject.AddComponent<Button>();
            skipButton.targetGraphic = fill;
            skipButton.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(buttonRect, font, "跳过  ·  Esc / 空格", 20);
            skipButton.onClick.AddListener(() =>
            {
                if (Time.realtimeSinceStartup - createdAt >= .35f) requestedSkip = true;
            });
        }

        private bool Begin()
        {
            try
            {
                var clip = Resources.Load<VideoClip>(MoviePath);
                if (!clip)
                {
                    Debug.LogWarning("[空座前情] 找不到 Resources/" + MoviePath + "，直接进入原序章。");
                    return false;
                }

                picture.GetComponent<AspectRatioFitter>().aspectRatio = (float)clip.width / clip.height;
                target = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32);
                target.name = "KZ_OpeningMovie_RT";
                target.Create();
                if (!target.IsCreated()) throw new System.InvalidOperationException("无法创建视频纹理。");
                picture.texture = target;

                movieAudio = gameObject.AddComponent<AudioSource>();
                movieAudio.playOnAwake = false;
                movieAudio.spatialBlend = 0f;
                movieAudio.volume = 1f;
                // AudioListener volume already reflects the existing main-menu settings.
                video = gameObject.AddComponent<VideoPlayer>();
                video.playOnAwake = false;
                video.isLooping = false;
                video.waitForFirstFrame = true;
                video.skipOnDrop = true;
                video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
                video.source = VideoSource.VideoClip;
                video.clip = clip;
                video.renderMode = VideoRenderMode.RenderTexture;
                video.targetTexture = target;
                video.audioOutputMode = clip.audioTrackCount == 0
                    ? VideoAudioOutputMode.None : VideoAudioOutputMode.AudioSource;
                if (clip.audioTrackCount > 0)
                {
                    video.controlledAudioTrackCount = 1;
                    video.EnableAudioTrack(0, true);
                    video.SetTargetAudioSource(0, movieAudio);
                }

                var music = FindFirstObjectByType<KZBackgroundMusic>();
                if (music != null) backgroundAudio = music.GetComponent<AudioSource>();
                if (backgroundAudio != null)
                {
                    backgroundWasMuted = backgroundAudio.mute;
                    backgroundAudio.mute = true;
                    mutedBackground = true;
                }

                video.errorReceived += OnError;
                video.loopPointReached += OnEnded;
                video.Prepare();
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[空座前情] 视频初始化失败，继续序章：" + exception.Message);
                return false;
            }
        }

        private bool Skip()
        {
            if (requestedSkip) return true;
            if (Time.realtimeSinceStartup - createdAt < .35f) return false;
#if ENABLE_INPUT_SYSTEM
            requestedSkip = KZInput.ConsumeEscape() ||
                            (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            requestedSkip = KZInput.ConsumeEscape() || Input.GetKeyDown(KeyCode.Space);
#else
            requestedSkip = KZInput.ConsumeEscape();
#endif
            return requestedSkip;
        }

        private bool TryPlay()
        {
            try { video.Play(); return true; }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[空座前情] 视频播放失败，继续序章：" + exception.Message);
                return false;
            }
        }

        public IEnumerator Play()
        {
            createdAt = Time.realtimeSinceStartup;
            try
            {
                if (!Begin()) yield break;

                float deadline = Time.realtimeSinceStartup + PrepareTimeout;
                while (!video.isPrepared && !failed && !Skip() && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (failed || Skip()) yield break;
                if (!video.isPrepared)
                {
                    Debug.LogWarning("[空座前情] 视频准备超时，继续序章。");
                    yield break;
                }
                if (!TryPlay()) yield break;

                deadline = Time.realtimeSinceStartup + FirstFrameTimeout;
                while (video.frame < 0 && !failed && !ended && !Skip() && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (failed || ended || Skip()) yield break;
                if (video.frame < 0)
                {
                    Debug.LogWarning("[空座前情] 未获得视频首帧，继续序章。");
                    yield break;
                }

                picture.enabled = true;
                status.gameObject.SetActive(false);
                deadline = Time.realtimeSinceStartup + Mathf.Max(1f, (float)video.clip.length) + 15f;
                while (!ended && !failed && !Skip() && Time.realtimeSinceStartup < deadline)
                    yield return null;

                // The authored cut already fades to black. This also softly handles a manual skip.
                if (!ended && Time.realtimeSinceStartup >= deadline)
                    Debug.LogWarning("[空座前情] 视频结束事件超时，继续序章。");
                skipButton.gameObject.SetActive(false);
                if (!ended)
                {
                    float fade = PlayerPrefs.GetInt(KZBootstrapEntry.MotionKey, 0) == 1 ? .12f : .32f;
                    for (float elapsed = 0; elapsed < fade; elapsed += Time.unscaledDeltaTime)
                    {
                        float alpha = 1f - Mathf.SmoothStep(0, 1, elapsed / fade);
                        picture.color = new Color(1f, 1f, 1f, alpha);
                        if (movieAudio != null) movieAudio.volume = alpha;
                        yield return null;
                    }
                }
            }
            finally
            {
                ReleaseVideo();
                // Remain black throughout scene loading. Bootstrap destroys this overlay on scene activation.
                if (picture != null) picture.enabled = false;
                if (skipButton != null) skipButton.gameObject.SetActive(false);
                if (status != null)
                {
                    status.gameObject.SetActive(true);
                    status.text = "正在载入序章…";
                }
                loading = true;
                EventSystem.current?.SetSelectedGameObject(null);
            }
        }

        public void SetLoadingText(string message)
        {
            if (loading && status != null) status.text = message;
        }

        private void OnError(VideoPlayer source, string message)
        {
            failed = true;
            Debug.LogWarning("[空座前情] 视频解码错误，继续序章：" + message);
        }

        private void OnEnded(VideoPlayer source) => ended = true;

        private void ReleaseVideo()
        {
            if (video != null)
            {
                video.errorReceived -= OnError;
                video.loopPointReached -= OnEnded;
                video.Stop();
                video.targetTexture = null;
                Destroy(video);
                video = null;
            }
            if (movieAudio != null)
            {
                movieAudio.Stop();
                Destroy(movieAudio);
                movieAudio = null;
            }
            if (picture != null) picture.texture = null;
            if (target != null)
            {
                target.Release();
                Destroy(target);
                target = null;
            }
        }

        private void OnDestroy()
        {
            ReleaseVideo();
            if (mutedBackground && backgroundAudio != null)
                backgroundAudio.mute = backgroundWasMuted;
        }
    }
}
