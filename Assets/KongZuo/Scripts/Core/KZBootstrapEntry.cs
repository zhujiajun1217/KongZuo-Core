using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KongZuo
{
    public sealed class KZBootstrapEntry : MonoBehaviour
    {
        private enum Page { Main, NewGame, LoadGame, Overwrite, Settings, Credits, Exit, Loading }

        internal const string VolumeKey = "KongZuo.UI.MasterVolume";
        internal const string MotionKey = "KongZuo.UI.ReducedMotion";
        private const int ArtworkWidth = 1672;
        private const int ArtworkHeight = 941;
        private const int MenuRowCount = 4;
        private const int MenuRowHeight = 50;
        private static readonly Color Ink = new(.055f, .034f, .031f);
        private static readonly Color Gold = new(.88f, .67f, .37f);
        private static readonly Color Paper = new(.88f, .83f, .74f);
        private static readonly Color Muted = new(.76f, .71f, .62f);

        private KZGameSession session;
        private RectTransform menu;
        private const float SidebarWidth = 290f;
        private const float PanelWidth = 544f;
        private Font font;
        private Texture2D menuRows;
        private readonly RawImage[] rowImages = new RawImage[MenuRowCount];
        private AudioListener menuListener;
        private Page page;
        private int selectedSlot;
        private string error;
        private AsyncOperation sceneLoad;
        private KZOpeningMovie openingMovie;
        private Text loadingMessage;
        private string loadingScene;
        private string loadingError;
        private float loadingStarted, nextLoadLog;
        private bool slowLoadReported;

        private void OnEnable() => Application.logMessageReceived += OnLoadMessage;
        private void OnDisable() => Application.logMessageReceived -= OnLoadMessage;

        private void OnLoadMessage(string condition,string trace,LogType type)
        {
            if(page==Page.Loading&&(type==LogType.Error||type==LogType.Exception||type==LogType.Assert))
                loadingError=condition;
        }

        private void Update()
        {
            if(page!=Page.Loading||sceneLoad==null)return;
            float seconds=Time.realtimeSinceStartup-loadingStarted;
            string status=sceneLoad.progress<.9f
                ? $"正在读取场景资源  {Mathf.FloorToInt(sceneLoad.progress*100)}%"
                : "正在初始化序章与场景物件…";
            if(loadingScene!=KZSceneNames.Prologue&&sceneLoad.progress>=.9f)status="正在初始化场景物件…";
            if(loadingMessage!=null)loadingMessage.text=status+$"\n已等待 {Mathf.FloorToInt(seconds)} 秒"+
                (!string.IsNullOrEmpty(loadingError)?"\n载入时发生错误，请查看 Console 第一条红色报错。":seconds>=30?"\n首次导入可能较慢；如一直不变，请查看 Console。":"");
            if (openingMovie != null && loadingMessage != null)
                openingMovie.SetLoadingText(loadingMessage.text);
            if(Time.realtimeSinceStartup>=nextLoadLog)
            {
                nextLoadLog=Time.realtimeSinceStartup+10;
                Debug.Log($"[空座载入] scene={loadingScene} progress={sceneLoad.progress:F3} done={sceneLoad.isDone} activation={sceneLoad.allowSceneActivation} elapsed={seconds:F1}s error={loadingError}");
            }
            if(seconds>=30&&!slowLoadReported)
            {
                slowLoadReported=true;
                Debug.LogWarning($"[空座载入] {loadingScene} 已等待30秒。请记录此后的 progress，以及 Console 第一条红色报错；不要删除存档。");
            }
        }

        private void Start()
        {
            session = KZGameSession.EnsureExists();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, .8f));
            KZBackgroundMusic.EnsurePlaying();

            CreateCanvas();
            Show(Page.Main);
        }

        private void CreateCanvas()
        {
            // The session persists between chapters; the menu and its input system belong to Bootstrap.
            var host = new GameObject("KZ_MainMenu", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ArtworkWidth, ArtworkHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            // The overlay still needs a base camera in the otherwise empty Bootstrap scene.
            var camera = new GameObject("Menu Camera", typeof(Camera)).GetComponent<Camera>();
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.allowHDR = false;
            camera.allowMSAA = false;

            var backdrop = Box("Backdrop", canvas.transform, Ink, Rect.zero);
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;

            var artwork = Place("Artwork", backdrop, Rect.zero);
            artwork.pivot = new Vector2(.5f, .5f);
            var fit = artwork.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)ArtworkWidth / ArtworkHeight;
            var image = artwork.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("KongZuoTitle/MainMenuBackground");
            image.raycastTarget = false;
            image.enabled = image.texture != null;
            menuRows = Resources.Load<Texture2D>("KongZuoTitle/MainMenuRows");
            menu = Place("Menu", canvas.transform, Rect.zero);
            font = Font.CreateDynamicFontFromOSFont(new[] { "SimSun", "Songti SC", "Noto Serif CJK SC", "Microsoft YaHei" }, 24);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (FindFirstObjectByType<AudioListener>() == null)
                menuListener = host.AddComponent<AudioListener>();
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("KZ_MenuEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private void Show(Page next)
        {
            page = next;
            EventSystem.current?.SetSelectedGameObject(null);
            foreach (Transform child in menu)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            // Only the controls change size when navigating. The picture stays fixed.
            bool main = next == Page.Main;
            float width = main ? SidebarWidth : PanelWidth;
            menu.anchorMin = menu.anchorMax = menu.pivot = new Vector2(0, .5f);
            menu.anchoredPosition = new Vector2(36f, 0);
            menu.sizeDelta = new Vector2(width, main ? 520 : 444);

            if (main)
            {
                ShowMainMenu();
                return;
            }

            var panel = Place("Menu", menu, new Rect(0, 0, 510, 444));
            string heading = next switch
            {
                Page.NewGame => "创建初始存档",
                Page.LoadGame => "选择存档",
                Page.Overwrite => "覆盖存档",
                Page.Settings => "设置",
                Page.Credits => "开发人员",
                Page.Exit => "退出游戏",
                Page.Loading => "正在载入",
                _ => "主菜单"
            };
            Label(panel, heading, new Rect(46, 5, 464, 54), 32, Gold);

            switch (next)
            {
                case Page.Loading:
                    loadingMessage=Label(panel,"准备读取场景…",new Rect(46,72,430,190),20,Paper);
                    break;
                case Page.NewGame:
                case Page.LoadGame:
                    DrawSlots(panel, next == Page.NewGame);
                    Back(panel, Page.Main);
                    break;
                case Page.Overwrite:
                    Label(panel, $"覆盖存档 {selectedSlot + 1} 会清空此位置的剧情进度。",
                        new Rect(46, 72, 464, 72), 24, Muted);
                    ActionButton(panel, "确认覆盖并开始", 154, StartSelectedSlot);
                    Back(panel, Page.NewGame);
                    break;
                case Page.Settings:
                    DrawSettings(panel);
                    ActionButton(panel, "开发人员", 322, () => Show(Page.Credits));
                    Back(panel, Page.Main);
                    break;
                case Page.Credits:
                    Label(panel, "《空座》开发团队", new Rect(46, 72, 464, 54), 24, Paper);
                    Back(panel, Page.Settings);
                    break;
                case Page.Exit:
                    Label(panel, "确定要退出游戏吗？", new Rect(46, 72, 464, 54), 24, Paper);
                    ActionButton(panel, "确认退出", 154, Quit);
                    Back(panel, Page.Main);
                    break;
            }

            if (!string.IsNullOrEmpty(error))
                Label(panel, error, new Rect(46, 300, 464, 38), 20, Paper);
        }

        private void ShowMainMenu()
        {
            var strip = menu;
            var title = Place("Title", strip, new Rect(45, 18, 200, 80)).gameObject.AddComponent<RawImage>();
            title.texture = Resources.Load<Texture2D>("KongZuoTitle/TitleOverlay");
            title.uvRect = new Rect(769f / 1920, 672f / 1080, 387f / 1920, 154f / 1080);
            title.raycastTarget = false;
            Box("Divider", strip, new Color(.55f, .39f, .22f), new Rect(53, 143, 184, 1));

            var start = MainButton(strip, 0, "开始游戏", Page.NewGame);
            MainButton(strip, 1, "继续游戏", Page.LoadGame);
            MainButton(strip, 2, "设置", Page.Settings);
            MainButton(strip, 3, "退出游戏", Page.Exit);
            HighlightMainRow(0);
            EventSystem.current?.SetSelectedGameObject(start.gameObject);
        }

        private Button MainButton(RectTransform strip, int row, string title, Page target)
        {
            float width = 194;
            var bounds = new Rect(40, 194 + row * 82, width, MenuRowHeight);
            var hit = Box(title, strip, Color.clear, bounds);
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit.GetComponent<Image>();
            button.targetGraphic.raycastTarget = true;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Show(target));

            var picture = Place("Artwork", hit, new Rect(0, 0, bounds.width, bounds.height))
                .gameObject.AddComponent<RawImage>();
            picture.texture = menuRows;
            picture.raycastTarget = false;
            picture.enabled = menuRows != null;
            rowImages[row] = picture;
            if (menuRows == null)
                Label(hit, title, new Rect(50, 0, 144, MenuRowHeight), 30, Paper);

            var events = hit.gameObject.AddComponent<EventTrigger>();
            var pointerEnter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            pointerEnter.callback.AddListener(_ => EventSystem.current?.SetSelectedGameObject(button.gameObject));
            events.triggers.Add(pointerEnter);
            var select = new EventTrigger.Entry { eventID = EventTriggerType.Select };
            select.callback.AddListener(_ => HighlightMainRow(row));
            events.triggers.Add(select);
            return button;
        }

        private void HighlightMainRow(int selected)
        {
            float rowHeight = 1f / (MenuRowCount * 2);
            for (int row = 0; row < MenuRowCount; row++)
            {
                int atlasRow = row + (row == selected ? MenuRowCount : 0);
                rowImages[row].uvRect = new Rect(0, 1 - (atlasRow + 1) * rowHeight,
                    1, rowHeight);
            }
        }

        private void DrawSlots(RectTransform parent, bool create)
        {
            bool hasSave = false;
            for (int i = 0; i < KZGameSession.SaveSlotCount; i++)
            {
                int slot = i;
                string chapter = KZGameSession.GetSaveSlotChapter(slot);
                hasSave |= chapter != null;
                var row = ActionButton(parent, $"存档 {slot + 1}   ·   {chapter ?? "空存档位"}", 68 + slot * 62,
                    () => ChooseSlot(slot, create));
                row.interactable = create || chapter != null;
            }

            if (!create && !hasSave)
                Label(parent, "暂无存档。请选择开始游戏创建初始存档。",
                    new Rect(46, 253, 464, 54), 20, Muted);
        }

        private void ChooseSlot(int slot, bool create)
        {
            selectedSlot = slot;
            if (create)
            {
                if (KZGameSession.HasSaveSlot(slot)) Show(Page.Overwrite);
                else StartSelectedSlot();
                return;
            }

            string scene = KZGameSession.GetSaveSlotScene(slot);
            if (scene != null)
                EnterScene(scene, () => session.SelectSaveSlot(slot));
        }

        private void StartSelectedSlot()
        {
            EnterScene(KZSceneNames.Prologue, () => session.StartNewGameInSlot(selectedSlot));
        }

        private void EnterScene(string scene, System.Func<bool> select)
        {
            if (page == Page.Loading) return;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                error = "无法载入章节，请检查构建场景配置。";
                Show(page);
                return;
            }

            if (!select())
            {
                error = "存档无法读取，请重新选择。";
                Show(page);
                return;
            }

            PlayerPrefs.Save();
            error = null;
            loadingError=null;
            loadingScene=scene;
            loadingStarted=Time.realtimeSinceStartup;
            nextLoadLog=loadingStarted+10;
            slowLoadReported=false;
            Show(Page.Loading);
            StartCoroutine(LoadSelectedScene(scene));
        }

        private IEnumerator LoadSelectedScene(string scene)
        {
            // OpeningPending is set only by the new-slot path; loaded saves never replay the film.
            if (scene == KZSceneNames.Prologue && session.OpeningPending)
            {
                openingMovie = KZOpeningMovie.Create(menu.parent, font);
                yield return openingMovie.Play();
                // Do not count time spent watching the film as scene loading time.
                loadingError = null;
                loadingStarted = Time.realtimeSinceStartup;
                nextLoadLog = loadingStarted + 10f;
                slowLoadReported = false;
            }
            // Let the loading panel render before starting asset deserialization.
            yield return null;
            Debug.Log($"[空座载入] 请求 scene={scene} slot={selectedSlot+1}，开始异步加载。");
            try
            {
                sceneLoad=SceneManager.LoadSceneAsync(scene,LoadSceneMode.Single);
                if(sceneLoad==null)throw new System.InvalidOperationException("Unity 未返回场景加载操作。");
                sceneLoad.allowSceneActivation = !session.OpeningPending;
            }
            catch(System.Exception exception)
            {
                sceneLoad=null;
                if (openingMovie != null)
                {
                    openingMovie.gameObject.SetActive(false);
                    Destroy(openingMovie.gameObject);
                    openingMovie = null;
                }
                error="章节载入失败，请查看 Console 错误后重试。";
                if(menuListener!=null)menuListener.enabled=true;
                Debug.LogException(exception,this);
                Show(Page.NewGame);
            }
            if(sceneLoad==null)yield break;
            if (session.OpeningPending)
            {
                while (sceneLoad.progress < .9f) yield return null;
                var curtain = Box("Opening fade", menu.parent, Color.clear, Rect.zero);
                curtain.anchorMin = Vector2.zero;
                curtain.anchorMax = Vector2.one;
                curtain.offsetMin = curtain.offsetMax = Vector2.zero;
                var shade = curtain.GetComponent<Image>();
                for (float t = 0f; t < 1f;)
                {
                    t += Mathf.Min(.05f, Time.unscaledDeltaTime) / .45f;
                    shade.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, t));
                    yield return null;
                }
                sceneLoad.allowSceneActivation = true;
            }
            if(menuListener!=null)menuListener.enabled=false;
            yield return sceneLoad;
        }

        private void DrawSettings(RectTransform parent)
        {
            Button display = null;
            display = ActionButton(parent, Screen.fullScreen ? "显示模式   ·   全屏" : "显示模式   ·   窗口", 62, () =>
            {
                bool fullscreen = !Screen.fullScreen;
                Screen.fullScreen = fullscreen;
                display.GetComponentInChildren<Text>().text = fullscreen ? "显示模式   ·   全屏" : "显示模式   ·   窗口";
            });
            ActionButton(parent, "切换分辨率", 114, ChangeResolution);
            Text volume = Label(parent, "", new Rect(46, 175, 464, 30), 24, Paper);
            var sliderRect = Place("Master volume", parent, new Rect(46, 212, 320, 30));
            Box("Track", sliderRect, Muted, new Rect(0, 14, 320, 2));
            var hitArea = sliderRect.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            var handle = Box("Handle", sliderRect, Gold, new Rect(0, 0, 14, 32));
            handle.anchoredPosition = Vector2.zero;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.SetValueWithoutNotify(AudioListener.volume);
            volume.text = $"主音量   ·   {Mathf.RoundToInt(slider.value * 100)}%";
            slider.onValueChanged.AddListener(value =>
            {
                AudioListener.volume = value;
                PlayerPrefs.SetFloat(VolumeKey, value);
                volume.text = $"主音量   ·   {Mathf.RoundToInt(value * 100)}%";
            });

            string MotionLabel() => PlayerPrefs.GetInt(MotionKey, 0) == 1
                ? "降低转场动画   ·   开启" : "降低转场动画   ·   关闭";
            ActionButton(parent, MotionLabel(), 264, () =>
            {
                PlayerPrefs.SetInt(MotionKey, 1 - PlayerPrefs.GetInt(MotionKey, 0));
                PlayerPrefs.Save();
                Show(Page.Settings);
            });
        }

        internal static void ChangeResolution()
        {
            Resolution[] resolutions = Screen.resolutions;
            foreach (Resolution resolution in resolutions)
            {
                if (resolution.width < Screen.width ||
                    (resolution.width == Screen.width && resolution.height <= Screen.height)) continue;
                Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);
                return;
            }

            if (resolutions.Length > 0)
                Screen.SetResolution(resolutions[0].width, resolutions[0].height, Screen.fullScreen);
        }

        private void Back(RectTransform parent, Page target)
        {
            ActionButton(parent, "返回", 380, () =>
            {
                PlayerPrefs.Save();
                error = null;
                Show(target);
            });
        }

        internal static void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private Button ActionButton(RectTransform parent, string text, float y, UnityEngine.Events.UnityAction action)
        {
            var rect = Box(text, parent, Color.clear, new Rect(46, y, 464, 50));
            var picture = rect.GetComponent<Image>();
            picture.raycastTarget = true;
            var control = rect.gameObject.AddComponent<Button>();
            var label = Label(rect, text, new Rect(0, 0, 464, 50), 28, Color.white);
            control.targetGraphic = label;
            var colors = control.colors;
            colors.normalColor = Paper;
            colors.highlightedColor = Gold;
            colors.pressedColor = Muted;
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(.6f, .56f, .54f);
            control.colors = colors;
            control.onClick.AddListener(action);
            return control;
        }

        private Text Label(Transform parent, string value, Rect bounds, int size, Color color)
        {
            var label = Place(value, parent, bounds).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Box(string name, Transform parent, Color color, Rect bounds)
        {
            var rect = Place(name, parent, bounds);
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return rect;
        }

        private static RectTransform Place(string name, Transform parent, Rect bounds)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Vector2 anchor = parent is RectTransform && parent.GetComponent<Canvas>() == null
                ? new Vector2(0, 1) : new Vector2(.5f, .5f);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
            return rect;
        }
    }
}
