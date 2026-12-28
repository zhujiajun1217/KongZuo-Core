using System;
using System.Collections.Generic;
using UnityEngine;

namespace KongZuo
{
    // Public story APIs stay compatible with the existing directors.
    [DisallowMultipleComponent]
    public sealed partial class KZHud : MonoBehaviour
    {
        public string chapterName = "调查记录";
        private static KZHud current;
        private static string hint = "";
        private string explorationSubtitle = "";
        private float explorationSubtitleUntil;
        public static string LastReadBody { get; private set; } = "";
        public static bool HasReadingPage => current!=null&&current.pageTitle!=null;
        public static bool Busy => IsModal;
        public static bool IsHeldReading => KZHandInteraction.Current!=null&&KZHandInteraction.Current.IsInspecting;
        internal static void ShowExplorationSubtitle(string text)
        {
            if (current == null || string.IsNullOrWhiteSpace(text)) return;
            current.explorationSubtitle = text;
            current.explorationSubtitleUntil = Time.unscaledTime + 3f;
        }
        public static void CancelHeldReading()
        {
            if(current==null||!current.heldReading)return;
            current.EndInspectionSpeech();
            current.heldReading=false;current.pageTitle=null;current.pageClosed=null;current.afterClose=null;
            current.closing=false;current.visibility=0;current.renderDocument=false;current.blockThroughFrame=Time.frameCount+1;
            current.RestoreCursor();
        }
        bool heldReading;
        private bool ShowStowHint => heldReading && pageTitle != null && !closing && IsHeldReading &&
            !KZHandInteraction.Current.PresentingWorksheet && KZHandInteraction.Current.StowsOnClose;

        private string toast = "", pageTitle;
        private Action pageClosed, relicSolved, afterClose;
        private bool journalOpen, relicOpen, closing;
        private int relicChoice, pageOpenedFrame = -1, relicOpenedFrame = -1;
        private string relicFeedback = "";
        private Vector2 scroll, listScroll;
        private float toastUntil, toastStart, visibility, contentAge = 1f;
        private float hintVisibility;
        private int blockThroughFrame = -1, journalTab, selectedFile;
        private bool cursorCaptured, oldCursorVisible;
        private CursorLockMode oldCursorLock;
        private bool showLocationHint, reducedMotion;
        private int textSize = 19;
        private string renderedTitle = "", renderedBody = "";
        private bool renderDocument, renderRelic;
        private static IReadOnlyList<KZGameSession.ReadFile> Files => KZGameSession.EnsureExists().ReadFiles;

        public static bool InputBlockedThisFrame => current!=null&&Time.frameCount<=current.blockThroughFrame;
        public static bool CaptureHidden;
        internal static void RefreshMotionPreference()
        {
            if (current != null) current.reducedMotion = PlayerPrefs.GetInt(KZBootstrapEntry.MotionKey, 0) == 1;
        }

        public static bool IsModal => KZPauseMenu.BlocksInput || HasOtherModal;
        internal static bool HasOtherModal => ChapterModal || KZTitleTransition.IsPlaying ||
            KZStoryDirector.DirectingEcho || (current != null &&
            (current.PhonePlaying || current.pageTitle != null || current.journalOpen || current.relicOpen ||
             current.closing || current.visibility > 0f || Time.frameCount <= current.blockThroughFrame));

        private void Awake()
        {
            current = this;
            if(GetComponent<KZExplorationHints>()==null)gameObject.AddComponent<KZExplorationHints>();
            reducedMotion = PlayerPrefs.GetInt("KongZuo.UI.ReducedMotion", 0) == 1;
            textSize = Mathf.Clamp(PlayerPrefs.GetInt("KongZuo.UI.TextSize", 19), 17, 25);
        }
        private void OnDisable()
        {
            CancelPhoneCall();
            StopStoryLines();
            RestoreCursor();
        }
        private void OnDestroy()
        {
            RestoreCursor();
            if (detailIcon != null) Destroy(detailIcon);
            if (detailHighlight != null) Destroy(detailHighlight);
            if (current == this) { current = null; hint = ""; }
        }
        private void CaptureCursor()
        {
            if (!cursorCaptured)
            {
                oldCursorLock = Cursor.lockState;
                oldCursorVisible = Cursor.visible;
                cursorCaptured = true;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        private void RestoreCursor()
        {
            if (!cursorCaptured) return;
            Cursor.lockState = Application.isFocused ? oldCursorLock : CursorLockMode.None;
            Cursor.visible = Application.isFocused ? oldCursorVisible : true;
            cursorCaptured = false;
        }
        public static void SetHint(string value) { hint = value ?? ""; }
        public static void ShowToast(string text, float seconds = 5f)
        {
            if (current == null) { Debug.Log("[空座] " + text); return; }
            current.toast = text ?? "";
            current.toastStart = Time.unscaledTime;
            current.toastUntil = Time.unscaledTime + Mathf.Max(.6f, seconds);
        }
        // The 2004 scene uses direct investigation without the hand rig's pickup component.
        private KZItemDefinition pageEvidence;
        private bool showReverse;

        public static void ShowEvidence(KZInteractable source, Action onClose = null)
        {
            ShowPage(source.DisplayName, source.body, onClose);
            if (current == null || current.heldReading) return;
            var catalog = Resources.Load<KZItemCatalog>("KZHands/全局物品目录");
            if (catalog == null) return;
            current.pageEvidence = catalog.Find("evidence." + source.action.ToString().ToLowerInvariant());
            current.showReverse = source.action == KZActionKind.Ritual;
        }

        public static void ShowPage(string title, string body, Action onClose = null)
        {
            if (current == null)
            {
                Debug.Log("[空座] " + title + ": " + body);
                onClose?.Invoke();
                return;
            }
            string safeTitle = title ?? "资料检阅";
            string safeBody = body ?? "";
            LastReadBody=safeBody;
            current.heldReading=IsHeldReading;
            current.detailUntil = 0;
            if (IsHeldReading && KZHandInteraction.Current.SceneInspection) current.toastUntil = 0;
            current.journalOpen = current.relicOpen = false;
            current.pageEvidence = null;
            current.pageTitle = safeTitle;
            current.pageClosed = () =>
            {
                KZGameSession.EnsureExists().RecordReadFile(safeTitle, safeBody);
                onClose?.Invoke();
            };
            current.renderedTitle = safeTitle; current.renderedBody = safeBody;
            current.renderDocument = true; current.renderRelic = false;
            current.pageOpenedFrame = Time.frameCount;
            current.Open();
        }
        public static void ShowRelicChoice(Action onSolved)
        {
            if (current == null) { Debug.LogWarning("缺少 KZHud。"); return; }
            current.pageTitle = null; current.pageClosed = null; current.journalOpen = false;
            current.relicOpen = true; current.relicChoice = 0; current.relicSolved = onSolved;
            current.relicFeedback = "根据场务物品记录与旧照片，判断七号座留下的东西。";
            current.renderDocument = false; current.renderRelic = true;
            current.relicOpenedFrame = Time.frameCount;
            current.Open();
        }
        private void Open()
        {
            // If a close callback was queued, a newer modal must not discard it.
            Action pending = afterClose;
            afterClose = null; closing = false;
            scroll = listScroll = Vector2.zero; contentAge = 0;
            pending?.Invoke();
        }
        private void ClosePage()
        {
            if (closing) return;
            if (heldReading) EndInspectionSpeech();
            var callback = pageClosed;
            pageClosed = null; pageTitle = null;
            BeginClose(callback);
        }
        private void BeginClose(Action callback = null)
        {
            if (closing) return;
            journalOpen = relicOpen = false; closing = true; afterClose = callback;
            blockThroughFrame = Time.frameCount + 1;
        }
        private void CompleteClose()
        {
            var callback = afterClose; afterClose = null; closing = false;
            blockThroughFrame = Time.frameCount + 1;
            RestoreCursor();
            if(heldReading)
            {
                heldReading=false;
                if(KZHandInteraction.FinishReading(callback))return;
            }
            callback?.Invoke();
        }
        private void OpenJournal()
        {
            journalOpen = true; renderDocument = renderRelic = false;
            journalTab = 0; selectedFile = Mathf.Clamp(selectedFile, 0, Mathf.Max(0, Files.Count - 1));
            showLocationHint = false; Open();
            KZAudioFeedback.PlayCue(KZSoundCue.Paper);
        }
        private void LateUpdate()
        {
            if (current == this && Application.isFocused &&
                (pageTitle != null || journalOpen || relicOpen))
                CaptureCursor();
        }

        private void Update()
        {
            if (KZPauseMenu.BlocksInput)
            {
                PauseStoryVoice();
                return;
            }
            if (PhonePlaying)
            {
                UpdatePhoneCall();
                return;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (DetailSubtitleVisible && CanShowStoryLine) detailUntil += Time.unscaledDeltaTime;
            UpdateStoryLine(Time.unscaledDeltaTime);
            contentAge += dt;
            bool active = pageTitle != null || journalOpen || relicOpen;
            float duration = reducedMotion ? .10f : (closing ? .22f : .38f);
            visibility = Mathf.MoveTowards(visibility, active && !closing ? 1f : 0f, dt / duration);
            hintVisibility = Mathf.MoveTowards(hintVisibility,
                !IsModal && !string.IsNullOrWhiteSpace(hint) ? 1f : 0f, dt * 7f);
            if (closing)
            {
                // Consume input for the whole exit, so it cannot interact with the world.
                KZInput.ConsumeInteract(); KZInput.ConsumeEscape();
                if (visibility <= 0f) CompleteClose();
                return;
            }
            if (KZTitleTransition.IsPlaying || KZStoryDirector.DirectingEcho) return;
            if (pageTitle != null)
            {
                if (Time.frameCount != pageOpenedFrame && (KZInput.ConsumeInteract() || KZInput.ConsumeEscape())) ClosePage();
                return;
            }
            if (relicOpen)
            {
                if (Time.frameCount == relicOpenedFrame) return;
                if (KZInput.ConsumeInteract() || KZInput.ConsumeEscape()) { relicSolved = null; BeginClose(); return; }
                for (int i = 0; i < 3; i++) if (KZInput.Number(i)) relicChoice = i + 1;
                if (KZInput.Confirm()) SubmitRelic();
                return;
            }
            if (journalOpen)
            {
                if (KZInput.Journal() || KZInput.ConsumeInteract() || KZInput.ConsumeEscape()) BeginClose();
                return;
            }
            if (Time.frameCount <= blockThroughFrame || KZHandInteraction.BlocksWorld || KZInventoryUI.IsOpen || KZPhotoAlignmentPuzzle.IsAnyActive ||
                (KZChapter02Director.Current != null && KZChapter02Director.Current.IsBusy) ||
                (KZStoryDirector.Current != null && KZStoryDirector.Current.IsBusy)) return;
            if (KZInput.Journal()) OpenJournal();
        }
        private void SubmitRelic()
        {
            if (closing) return;
            if (relicChoice == 0) relicFeedback = "先选择一件遗物，再提交核对。";
            else if (relicChoice != 1)
            {
                relicFeedback = "与场务记录不符。再核对物品的保管人。";
                KZAudioFeedback.PlayCue(KZSoundCue.PuzzleFailure);
            }
            else
            {
                var callback = relicSolved; relicSolved = null;
                KZAudioFeedback.PlayCue(KZSoundCue.PuzzleSuccess); BeginClose(callback);
            }
        }
        private void SwitchContent() { scroll = Vector2.zero; contentAge = 0f; }
        private string Objective => KZChapter02Director.Current!=null ? KZChapter02Director.Current.Objective : KZStoryDirector.Current == null ? "等待调查开始" : KZStoryDirector.Current.Objective;
        private string LocationHint()
        {
            if(KZChapter02Director.Current!=null)return KZChapter02Director.Current.PreciseHint();
            var s = KZGameSession.EnsureExists();
            if (KZStoryDirector.Current == null) return "按当前目标查看场景内可调查的物件。";
            if (KZStoryDirector.Current.isPrologue)
            {
                if (!s.HasFlag(KZFlags.Worksheet)) return "先阅读入场时的资产清点表。";
                if (!s.HasFlag(KZFlags.Door)) return "回到戏楼正门，靠近旧木门按 E。";
                if (!s.HasFlag(KZFlags.Phone)) return "办公室在前厅侧间。找到桌上的红色电话，靠近按 E。";
                if (!s.HasFlag(KZFlags.Seat)) return "进入观众厅，走到第一排中央的七号座。";
                if (!s.HasFlag(KZFlags.Register)) return "去前厅售票口，查看资料台上的1992年登记表。";
                if (!s.HasFlag(KZFlags.AnomalyStarted)) return "先离开观众厅到前厅，再走回观众厅。";
                if (!s.HasFlag(KZFlags.AnomalyResolved)) return "走到舞台前，靠近第一排的人影。";
                return "走近第一排七座，按 E 检阅椅面上的纸条。";
            }
            if (s.HasFlag(KZFlags.ChapterOneDone) && KZChapter02Progress.HasChapterOneEvidence(s.HasFlag))
                return KZStoryDirector.ChapterOneExitHint;
            if (!s.HasFlag(KZFlags.Ritual) || !s.HasFlag(KZFlags.Photo)) return "查看办公室门旁长桌上的旧宣传册和旧合照。";
            if (!s.HasFlag(KZFlags.Ticket)) return "售票资料台前沿有一张残缺票根。";
            if (!s.HasFlag(KZFlags.PhotoAligned)) return "带着照片回到观众厅后方，按 F 对照台口立柱、右侧梯和第一排。";
            if (!s.HasFlag(KZFlags.WorkRecord)) return "售票资料台前沿的深色笔记本，就是周明生的场务物品记录。";
            if (!s.HasFlag(KZFlags.RelicIdentified)) return "在售票资料台查看遗物推理记录，把照片与场务记录联系起来。";
            if (!s.HasFlag(KZFlags.EchoFinished)) return "回第一排七号座调查，把钥匙与座位关联。";
            return KZStoryDirector.ChapterOneExitHint;
        }
        private static string CollectedClues()
        {
            if(KZChapter02Director.Current!=null)return KZChapter02Director.Current.JournalText();
            KZGameSession s = KZGameSession.EnsureExists();
            string result = "";
            if (s.HasFlag(KZFlags.Worksheet)) result += "• 资产清点表：明早施工，今晚务必完成。\n\n";
            if (s.HasFlag(KZFlags.Phone)) result += "• 电话：何文斌提醒后台危险，只登记数量。\n\n";
            if (s.HasFlag(KZFlags.Seat)) result += "• 第一排七座：椅面比其他位置干净。\n\n";
            if (s.HasFlag(KZFlags.Register)) result += "• 1992座位登记表：一排七座——空。\n\n";
            if (s.HasFlag(KZFlags.Program)) result += "• 节目单：1992年7月17日，周明生留座戏。\n\n";
            if (s.HasFlag(KZFlags.Ritual)) result += "• 留座戏：亡者留座，戏散前不得取遗物。\n\n";
            if (s.HasFlag(KZFlags.Photo)) result += "• 旧合照背面：周明生，1972—1992。\n\n";
            if (s.HasFlag(KZFlags.Ticket)) result += "• 票根：残缺记录显示七号座未售。\n\n";
            if (s.HasFlag(KZFlags.PhotoAligned)) result += "• 照片对位：立柱与侧梯吻合，中央留出了七号座。\n\n";
            if (s.HasFlag(KZFlags.WorkRecord)) result += "• 场务物品记录：周明生保管过戏楼钥匙。\n\n";
            if (s.HasFlag(KZFlags.RelicIdentified)) result += "• 遗物推理：七号座留下的是钥匙串。\n\n";
            if (s.HasFlag(KZFlags.EchoFinished)) result += "• 残响：女子在空座坐下，拿走钥匙。\n\n";
            return result.Length == 0 ? "暂时没有记录。" : result;
        }

    }
}
