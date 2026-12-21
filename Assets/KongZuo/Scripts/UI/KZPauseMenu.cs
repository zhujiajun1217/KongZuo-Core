using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KongZuo
{
    [DefaultExecutionOrder(-100), DisallowMultipleComponent]
    internal sealed class KZPauseMenu : MonoBehaviour
    {
        private enum Page { Main, Save, Overwrite, Load, Settings, Loading }

        private const float PanelWidth = 440;
        private static readonly Color Gold = new(.88f, .67f, .37f);
        private static readonly Color Paper = new(.88f, .83f, .74f);
        private static KZPauseMenu active;
        private static int closedFrame = -1;
        internal static bool BlocksInput => active != null || Time.frameCount == closedFrame;

        private GameObject overlay;
        private GameObject ownedEventSystem;
        private RectTransform panel;
        private RectTransform content;
        private CanvasGroup shade;
        private Font font;
        private bool ownsFont;
        private Page page;
        private int pendingSlot;
        private float openness;
        private bool closing;
        private float previousTimeScale;
        private bool previousAudioPause;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisibility;
        private Text notice;

        private void Update()
        {
            if (active != this)
            {
                if (active == null && CanOpen() && KZInput.ConsumeEscape()) Open();
                return;
            }

            if (Application.isFocused)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (page != Page.Loading && !closing && KZInput.ConsumeEscape())
            {
                if (page == Page.Main) Resume();
                else Show(page == Page.Overwrite ? Page.Save : Page.Main);
            }

            float duration = PlayerPrefs.GetInt(KZBootstrapEntry.MotionKey, 0) == 1 ? .08f : .27f;
            openness = Mathf.MoveTowards(openness, closing ? 0 : 1, Time.unscaledDeltaTime / duration);
            float slide = Mathf.SmoothStep(0, 1, openness);
            panel.anchoredPosition = new Vector2(-PanelWidth * (1 - slide), 0);
            shade.alpha = slide;
            if (closing && openness == 0) Close();
        }

        private static bool CanOpen()
        {
            var chapter = KZChapter02Director.Current;
            bool chapterEnded = chapter != null && chapter.EndingVisible;
            return !KZTitleTransition.IsPlaying && (!KZHud.HasOtherModal || chapterEnded) &&
                !KZInventoryUI.IsOpen && !KZHandInteraction.BlocksWorld &&
                !KZHandInteraction.InputBlockedThisFrame && !KZPhotoAlignmentPuzzle.IsAnyActive &&
                (chapter == null || !chapter.IsBusy) &&
                (KZStoryDirector.Current == null || !KZStoryDirector.Current.IsBusy);
        }

        private void Open()
        {
            if (overlay == null) BuildOverlay();
            active = this;
            closing = false;
            openness = 0;
            panel.anchoredPosition = new Vector2(-PanelWidth, 0);
            shade.alpha = 0;
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            previousCursorLock = Cursor.lockState;
            previousCursorVisibility = Cursor.visible;
            Time.timeScale = 0;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            overlay.SetActive(true);
            if (EventSystem.current == null)
            {
                if (ownedEventSystem == null)
                {
                    ownedEventSystem = new GameObject("KZ Pause Input", typeof(EventSystem),
                        typeof(InputSystemUIInputModule));
                    ownedEventSystem.transform.SetParent(overlay.transform, false);
                }
            }
            Show(Page.Main);
        }

        private void Resume()
        {
            closing = true;
            content.GetComponent<CanvasGroup>().interactable = false;
            PlayerPrefs.Save();
        }

        private void Close()
        {
            if (active != this) return;
            active = null;
            closedFrame = Time.frameCount;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            Cursor.lockState = Application.isFocused ? previousCursorLock : CursorLockMode.None;
            Cursor.visible = !Application.isFocused || previousCursorVisibility;
            overlay.SetActive(false);
        }

        private void OnDisable() => Close();

        private void OnDestroy()
        {
            if (overlay != null) Destroy(overlay);
            if (ownsFont) Destroy(font);
        }

        private void BuildOverlay()
        {
            overlay = new GameObject("KZ Pause Menu", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 800);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            font = Font.CreateDynamicFontFromOSFont(new[] { "SimSun", "Songti SC", "Noto Serif CJK SC", "Microsoft YaHei" }, 24);
            ownsFont = font != null;
            if (!ownsFont) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var dim = ImageAt("Dim", overlay.transform, new Color(0, 0, 0, .5f), Rect.zero);
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;
            shade = dim.gameObject.AddComponent<CanvasGroup>();

            panel = ImageAt("Panel", overlay.transform, new Color(.055f, .043f, .037f, .97f),
                new Rect(0, 0, PanelWidth, 0)).rectTransform;
            panel.anchorMin = new Vector2(0, 0);
            panel.anchorMax = new Vector2(0, 1);
            panel.sizeDelta = new Vector2(PanelWidth, 0);
            panel.anchoredPosition = Vector2.zero;
            ImageAt("Rule", panel, Gold, new Rect(48, 166, 91, 1));
            content = Place("Controls", panel, new Rect(0, 0, PanelWidth, 760));
            content.gameObject.AddComponent<CanvasGroup>();
        }

        private void Show(Page next)
        {
            page = next;
            EventSystem.current?.SetSelectedGameObject(null);
            foreach (Transform child in content)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            content.GetComponent<CanvasGroup>().interactable = true;
            string title = next switch
            {
                Page.Save => "选择存档位置",
                Page.Overwrite => "覆盖存档",
                Page.Load => "读档",
                Page.Settings => "设置",
                Page.Loading => "正在载入",
                _ => "游戏暂停"
            };
            Label(title, new Rect(48, 91, 340, 66), 41, Gold);
            notice = Label("", new Rect(48, 601, 340, 85), 21, Paper);
            notice.alignment = TextAnchor.UpperLeft;
            if (next == Page.Main)
            {
                ButtonAt("继续游戏", 205, Resume);
                ButtonAt("存档", 270, () => Show(Page.Save));
                ButtonAt("读档", 335, () => Show(Page.Load));
                ButtonAt("设置", 400, () => Show(Page.Settings));
                ButtonAt("返回主菜单", 465, ReturnToMainMenu);
                Label("Esc  返回游戏", new Rect(48, 703, 340, 34), 18, Paper);
            }
            else if (next == Page.Save || next == Page.Load)
            {
                bool saving = next == Page.Save;
                for (int i = 0; i < KZGameSession.SaveSlotCount; i++)
                {
                    int slot = i;
                    string chapter = KZGameSession.GetSaveSlotChapter(slot);
                    var button = ButtonAt($"存档 {slot + 1}   ·   {chapter ?? "空存档位"}", 205 + i * 65,
                        () => ChooseSlot(slot, saving));
                    button.interactable = saving || chapter != null;
                }
                ButtonAt("返回", 465, () => Show(Page.Main));
            }
            else if (next == Page.Overwrite)
            {
                Label($"确定要覆盖存档 {pendingSlot + 1} 吗？", new Rect(48, 205, 340, 56), 24, Paper);
                ButtonAt("确认覆盖", 290, () => Save(pendingSlot));
                ButtonAt("返回", 355, () => Show(Page.Save));
            }
            else if (next == Page.Settings)
            {
                DrawSettings();
                ButtonAt("返回", 520, () => Show(Page.Main));
            }
        }

        private void ChooseSlot(int slot, bool saving)
        {
            if (!saving)
            {
                Load(slot);
                return;
            }

            pendingSlot = slot;
            if (KZGameSession.HasSaveSlot(slot)) Show(Page.Overwrite);
            else Save(slot);
        }

        private void Save(int slot)
        {
            if (!KZGameSession.EnsureExists().SaveToSlot(slot))
            {
                notice.text = "无法写入此存档，请重试。";
                return;
            }

            Show(Page.Main);
            notice.text = $"进度已保存至存档 {slot + 1}。";
        }

        private void ReturnToMainMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(KZSceneNames.Bootstrap))
            {
                notice.text = "无法载入主菜单。";
                return;
            }

            PlayerPrefs.Save();
            LoadScene(KZSceneNames.Bootstrap);
        }

        private void Load(int slot)
        {
            string scene = KZGameSession.GetSaveSlotScene(slot);
            if (scene == null || !Application.CanStreamedLevelBeLoaded(scene) ||
                !KZGameSession.EnsureExists().SelectSaveSlot(slot))
            {
                notice.text = "无法读取此存档。";
                return;
            }

            LoadScene(scene);
        }

        private void LoadScene(string scene)
        {
            Show(Page.Loading);
            // Keep the old world blocked until the scene unloads and this component releases pause.
            SceneManager.LoadSceneAsync(scene);
        }

        private void DrawSettings()
        {
            Button display = null;
            string DisplayLabel(bool fullscreen) => fullscreen ? "显示模式   ·   全屏" : "显示模式   ·   窗口";
            display = ButtonAt(DisplayLabel(Screen.fullScreen), 205, () =>
            {
                bool fullscreen = !Screen.fullScreen;
                Screen.fullScreen = fullscreen;
                display.GetComponentInChildren<Text>().text = DisplayLabel(fullscreen);
            });
            ButtonAt("切换分辨率", 261, KZBootstrapEntry.ChangeResolution);

            var volume = Label(VolumeLabel(AudioListener.volume), new Rect(48, 320, 340, 37), 24, Paper);
            var track = ImageAt("Volume", content, new Color(.24f, .19f, .15f), new Rect(48, 371, 300, 14));
            track.raycastTarget = true;
            var slider = track.gameObject.AddComponent<Slider>();
            var handle = ImageAt("Handle", track.transform, Gold, new Rect(0, 0, 14, 14));
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(AudioListener.volume);
            slider.onValueChanged.AddListener(value =>
            {
                AudioListener.volume = value;
                PlayerPrefs.SetFloat(KZBootstrapEntry.VolumeKey, value);
                volume.text = VolumeLabel(value);
            });

            bool reduced = PlayerPrefs.GetInt(KZBootstrapEntry.MotionKey, 0) == 1;
            ButtonAt(reduced ? "降低转场动画   ·   开启" : "降低转场动画   ·   关闭", 422, () =>
            {
                PlayerPrefs.SetInt(KZBootstrapEntry.MotionKey, reduced ? 0 : 1);
                PlayerPrefs.Save();
                KZHud.RefreshMotionPreference();
                Show(Page.Settings);
            });
        }

        private static string VolumeLabel(float value) => $"主音量   ·   {Mathf.RoundToInt(value * 100)}%";

        private Button ButtonAt(string title, float y, UnityEngine.Events.UnityAction action)
        {
            var hit = ImageAt(title, content, Color.clear, new Rect(46, y, 344, 53));
            hit.raycastTarget = true;
            var label = Label(title, new Rect(2, 0, 340, 53), 28, Color.white, hit.transform);
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = label;
            var colors = button.colors;
            colors.normalColor = Paper;
            colors.highlightedColor = colors.selectedColor = Gold;
            colors.pressedColor = Gold * .8f;
            colors.disabledColor = new Color(.5f, .46f, .41f);
            button.colors = colors;
            button.onClick.AddListener(action);
            return button;
        }

        private Text Label(string title, Rect bounds, int size, Color color, Transform parent = null)
        {
            var label = Place(title, parent == null ? content : parent, bounds).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            label.text = title;
            label.raycastTarget = false;
            return label;
        }

        private static Image ImageAt(string name, Transform parent, Color color, Rect bounds)
        {
            var image = Place(name, parent, bounds).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform Place(string name, Transform parent, Rect bounds)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
            return rect;
        }
    }
}
