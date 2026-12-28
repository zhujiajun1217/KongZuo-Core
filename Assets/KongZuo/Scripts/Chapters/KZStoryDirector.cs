using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace KongZuo
{
    // 序章与第一章的P0剧情控制器。之后可替换成 Timeline/正式任务系统。
    [DisallowMultipleComponent]
    public sealed class KZStoryDirector : MonoBehaviour
    {
        public const string ChapterOneExitHint = "沿戏台左侧通路走到木梯顶部，对准后台工作门按 E，进入第二章《人》。";
        public static KZStoryDirector Current { get; private set; }
        public bool isPrologue = true;

        [Header("公共")]
        public KZFirstPersonPlayer player;
        public Light stageLamp;

        [Header("序章")]
        public GameObject frontDoor { get; private set; }
        public GameObject anomalyShadow;
        public GameObject programProp;

        [Header("第一章／1992残响")]
        public GameObject echo1992Group;
        public Transform echoActress;
        public Transform[] echoRoute;
        public Transform[] crowdHeads;
        public GameObject echoKey;
        public Transform echoPlayerView;
        public KZPhotoAlignmentPuzzle photoAlignment;
        internal KZInteractable StagePhotoInteraction { get; private set; }

        private KZGameSession session;
        private bool busy;
        private bool echoInProgress;
        private VideoPlayer echoMovie;
        private bool movieFinished, movieFailed;
        internal static bool ShowingEchoMovie => Current != null && Current.echoMovie != null;
        private bool dimming;
        private float lampBeforeDim;
        public float AuditoriumDarkness { get; private set; }
        private KZShenYun performer;
        private bool originalFog;
        private float originalLampIntensity;
        private Color originalAmbient;
        private KZInteractable doorAction;
        private Transform leftLeaf, rightLeaf;

        public bool IsBusy { get { return busy; } }
        internal bool PlayingMemory => echoInProgress || dimming;

        public string Objective
        {
            get
            {
                if(session==null)return "等待调查开始";
                if(isPrologue)
                {
                    if(!Has(KZFlags.Worksheet))return "查看戏楼前资产清点表";
                    if(!Has(KZFlags.Phone))return DelayedExplorationObjective("自由探索戏楼","p.phone","推开戏楼正门，到前厅办公室接听正在响的电话。");
                    if(!Has(KZFlags.Seat))return DelayedExplorationObjective("自由探索戏楼","p.seat","到观众厅探索第一排七号座位。");
                    if(!Has(KZFlags.Register))return DelayedExplorationObjective("自由探索戏楼","p.register","去售票口核对1992年的座位登记表。");
                    if(!Has(KZFlags.AnomalyStarted))
                        return DelayedExplorationObjective("自由探索戏楼",Has(KZFlags.AudienceLeft)?"p.return":"p.foyer",
                            Has(KZFlags.AudienceLeft)?"从前厅重新进入观众厅，留意第一排。":"回到前厅继续清点资料。");
                    if(!Has(KZFlags.AnomalyResolved))return "走到舞台前，靠近第一排的人影";
                    if(!Has(KZFlags.Program))return DelayedExplorationObjective("自由探索戏楼","p.program","检阅第一排七座上的纸条。");
                    return "本章调查已完成，准备进入下一章";
                }
                if(!Has(KZFlags.PhotoAligned) && !Has(KZFlags.Ritual))return DelayedExplorationObjective("自由探索戏楼","c1.ritual","到前厅查看《留座戏》宣传册。");
                if(!Has(KZFlags.PhotoAligned) && !Has(KZFlags.Photo))return DelayedExplorationObjective("自由探索戏楼","c1.photo","查看前厅的旧照片，留意照片正反面。");
                if(!Has(KZFlags.PhotoAligned) && !Has(KZFlags.Ticket))return DelayedExplorationObjective("自由探索戏楼","c1.ticket","到售票口查看同一晚留下的旧票根。");
                if(!Has(KZFlags.StagePhoto) && !Has(KZFlags.PhotoAligned))
                    return DelayedExplorationObjective("调查两张旧照片","c1.stagephoto","检视前厅长桌上的观众厅照片。");
                if(!Has(KZFlags.PhotoAligned))return DelayedExplorationObjective("自由探索戏楼","c1.align","回到观众厅，按 F 将旧照片与舞台对位。");
                if(!Has(KZFlags.WorkRecord))return DelayedExplorationObjective("自由探索戏楼","c1.record","查看前厅的场务物品记录，和旧照片核对。");
                if(!Has(KZFlags.RelicIdentified))return DelayedExplorationObjective("自由探索戏楼","c1.relic","查看七号座遗物推理记录，核对照片与场务记录。");
                if(!Has(KZFlags.EchoFinished))return DelayedExplorationObjective("自由探索戏楼","c1.echo","回到第一排七座，再次查看椅面。");
                return DelayedExplorationObjective(ChapterOneExitHint,"c1.backstage","沿舞台侧边通路到左侧木梯，查看后台工作门。");
            }
        }

        private static string DelayedExplorationObjective(string fallback,string step,string prompt)
        {
            var timer=KZExplorationHints.Current;
            return timer!=null&&timer.Timer.Step.Id==step&&!string.IsNullOrEmpty(timer.Text)?timer.Text:fallback;
        }

        private void OnEnable()
        {
            Current = this;
        }

        private void Awake()
        {
            KZMainlineTheatre.EnsureLoaded(gameObject.scene);
            session = KZGameSession.EnsureExists();
            originalLampIntensity = stageLamp == null ? 0f : stageLamp.intensity;
            originalAmbient = RenderSettings.ambientLight;
            originalFog = RenderSettings.fog;
            SetEchoEnvironment(false);
            GameObject slot = isPrologue ? anomalyShadow : (echoActress ? echoActress.gameObject : null);
            if (slot && slot.TryGetComponent(out KZShenYun actress) && actress.Prepare())
                performer = actress;
            if (isPrologue)
            {
                doorAction = KZMainlineTheatre.Entrance;
                if (!doorAction)
                {
                    Debug.LogError("Missing 2004 theatre entrance", this);
                    return;
                }
                frontDoor = doorAction.gameObject;
                leftLeaf = frontDoor.transform.Find("LeftLeaf");
                rightLeaf = frontDoor.transform.Find("RightLeaf");
                SetFrontDoorState(Has(KZFlags.Door));
            }
        }

        private void Start()
        {
            if (isPrologue)
            {
                RefreshAnomaly();
                // A save made while the title shot was playing already owns the paper.
                if (Has(KZFlags.Program) && !Has(KZFlags.PrologueDone))
                {
                    StartCoroutine(EnterFirstChapter());
                    return;
                }

                Mark(KZFlags.Worksheet);
            }
            else
            {
                if (KZChapter02Progress.HasChapterOneEvidence(session.HasFlag))
                    Mark(KZFlags.ChapterOneDone);
                if (Has(KZFlags.EchoStarted) && !Has(KZFlags.EchoFinished))
                    session.RemoveFlag(KZFlags.EchoStarted); // 中断恢复，不永久卡关
                StagePhotoInteraction = KZMainlineTheatre.EnableStagePhoto();
                Mark(KZFlags.ChapterOneStarted);
                if (player != null && session.TryConsumeTransitionPose(out Vector3 position, out Quaternion rotation))
                {
                    player.Teleport(position, rotation);
                    KZHud.Say(10); // The HUD waits until the continuous title shot releases the camera.
                }
            }
        }

        private bool Has(string flag) { return session.HasFlag(flag); }
        private void Mark(string flag)
        {
            session.TryAddFlag(flag);
            if(isPrologue&&flag==KZFlags.Worksheet)KZExplorationHints.Current?.RefreshPhone();
        }

        private bool ReadyForAnomaly()
        {
            return Has(KZFlags.Phone) && Has(KZFlags.Seat) && Has(KZFlags.Register);
        }

        public void Handle(KZInteractable item)
        {
            if (item == null || busy) return;
            switch (item.action)
            {
                case KZActionKind.Worksheet:
                    if (!KZHud.IsHeldReading) KZAudioFeedback.PlayCue(KZSoundCue.Paper);
                    KZHud.ShowEvidence(item, () => Mark(KZFlags.Worksheet));
                    break;
                case KZActionKind.FrontDoor:
                    if (!isPrologue || item != doorAction || !doorAction.enabled) break;
                    if (!Has(KZFlags.Worksheet))
                        KZHud.ShowToast("先查看手中的清点表。");
                    else
                    {
                        if (!session.TryAddFlag(KZFlags.Door)) break;
                        KZAudioFeedback.PlayCue(KZSoundCue.Door);
                        StartCoroutine(OpenFrontDoor());
                        KZHud.ShowToast("门轴发出一声沉闷的摩擦声。你进入了戏楼。");
                    }
                    break;
                case KZActionKind.Phone:
                    if (KZHud.IsModal) break;
                    KZExplorationHints.Current?.PhonePickedUp();
                    KZAudioFeedback.PlayCue(KZSoundCue.ReceiverUp);
                    KZHud.PlayPhoneCall(() =>
                    {
                        KZAudioFeedback.PlayCue(KZSoundCue.ReceiverDown);
                        session.RecordReadFile(item.DisplayName, "你拿起听筒。\n\n" + item.body);
                        Mark(KZFlags.Phone);
                    });
                    break;
                case KZActionKind.Seat07:
                    if (!isPrologue)
                    {
                        if (Has(KZFlags.RelicIdentified) && !Has(KZFlags.EchoFinished) && !busy)
                            StartCoroutine(PlayEcho());
                        else if (Has(KZFlags.EchoFinished))
                            KZHud.ShowToast("一排七座已经空了，戏楼又回到2004年。");
                        else KZHud.ShowPage(item.DisplayName, item.body);
                    }
                    else if (Has(KZFlags.AnomalyResolved) && !Has(KZFlags.Program))
                    {
                        // Aiming at the chair must still reach for and stow the paper.
                        if (programProp != null && programProp.TryGetComponent(out KZInteractable paper))
                            paper.Interact();
                    }
                    else
                    {
                        KZAudioFeedback.PlayCue(KZSoundCue.BumpWood);
                        if (!Has(KZFlags.Seat))
                        {
                            KZHud.Say(3);
                            session.RecordReadFile(item.DisplayName, item.body);
                            Mark(KZFlags.Seat);
                        }
                        else KZHud.ShowPage(item.DisplayName, item.body);
                    }
                    break;
                case KZActionKind.Register:
                    if (!KZHud.IsHeldReading) KZAudioFeedback.PlayCue(KZSoundCue.Paper);
                    KZHud.ShowEvidence(item, () => Mark(KZFlags.Register));
                    break;
                case KZActionKind.Program:
                    if (!Has(KZFlags.AnomalyResolved))
                        KZHud.ShowToast("这里暂时还没有节目单。");
                    else ShowFoundProgram(item);
                    break;
                case KZActionKind.Ritual:
                    if (!KZHud.IsHeldReading) KZAudioFeedback.PlayCue(KZSoundCue.Paper);
                    KZHud.ShowEvidence(item, () => Mark(KZFlags.Ritual));
                    break;
                case KZActionKind.OldPhoto:
                    if (!KZHud.IsHeldReading) KZAudioFeedback.PlayCue(KZSoundCue.Paper);
                    KZHud.ShowEvidence(item, () => FinishPhotoInspection(KZFlags.Photo));
                    break;
                case KZActionKind.StagePhoto:
                    KZHud.ShowEvidence(item, () => FinishPhotoInspection(KZFlags.StagePhoto));
                    break;
                case KZActionKind.Ticket:
                    if (!KZHud.IsHeldReading) KZAudioFeedback.PlayCue(KZSoundCue.Paper);
                    KZHud.ShowEvidence(item, () => Mark(KZFlags.Ticket));
                    break;
                case KZActionKind.SeatRecord:
                    if (!KZHud.IsHeldReading) KZAudioFeedback.PlayCue(KZSoundCue.Paper);
                    KZHud.ShowEvidence(item);
                    break;
                case KZActionKind.WorkRecord:
                    if (!KZHud.IsHeldReading) KZAudioFeedback.PlayCue(KZSoundCue.Paper);
                    KZHud.ShowEvidence(item, () => Mark(KZFlags.WorkRecord));
                    break;
                case KZActionKind.RelicDecision:
                    if (!Has(KZFlags.PhotoAligned) || !Has(KZFlags.WorkRecord))
                    {
                        KZHud.Say(7);
                        return;
                    }
                    if (Has(KZFlags.RelicIdentified))
                    {
                        KZHud.ShowToast("记录已经指向周明生的钥匙。回到七号座查看。");
                        return;
                    }
                    KZHud.ShowRelicChoice(() =>
                    {
                        if (session.TryAddFlag(KZFlags.RelicIdentified))
                        {
                            KZHud.ShowToast("线索吻合：周明生留下的是戏楼钥匙。回到七号座。", 6f);
                            KZHud.Say(20);
                        }
                    });
                    KZHud.Say(19);
                    break;
                case KZActionKind.BackstageDoor:
                    if (!isPrologue && Has(KZFlags.ChapterOneDone) && KZChapter02Progress.HasChapterOneEvidence(session.HasFlag))
                    {
                        KZHud.Say(22);
                        KZHud.ShowPage("后台入口", "关闭这页，进入第二章《人》。",
                            () => StartCoroutine(EnterSecondChapter()));
                    }
                    else KZHud.ShowPage(item.DisplayName,item.body);
                    break;
                case KZActionKind.Poster:
                    KZHud.ShowPage(item.DisplayName, item.body);
                    break;
            }
        }

        private void FinishPhotoInspection(string flag)
        {
            if (!session.TryAddFlag(flag) || Has(KZFlags.PhotoAligned) ||
                !Has(KZFlags.Photo) || !Has(KZFlags.StagePhoto) || !photoAlignment) return;
            StartCoroutine(StartPhotoAlignment());
        }

        private IEnumerator StartPhotoAlignment()
        {
            KZHud.Say(16, 17);
            while (KZHud.IsStoryLinePending(16) || KZHud.IsStoryLinePending(17) ||
                   KZHud.IsModal || KZHandInteraction.BlocksWorld || KZInventoryUI.IsOpen)
                yield return null;
            if (photoAlignment && !photoAlignment.IsActive) photoAlignment.ToggleAlignment();
        }

        private void ShowFoundProgram(KZInteractable paper)
        {
            if (!KZHud.IsHeldReading) KZAudioFeedback.PlayCue(KZSoundCue.Paper);
            KZHud.ShowPage(paper.DisplayName, paper.body, () =>
            {
                // The held-reading callback runs after the stow animation has committed the item.
                if (Has(KZFlags.PrologueDone)) return;
                Mark(KZFlags.Program);
                StartCoroutine(EnterFirstChapter());
            });
        }
        private void RefreshAnomaly()
        {
            bool resolved = Has(KZFlags.AnomalyResolved);
            if (anomalyShadow != null) anomalyShadow.SetActive(Has(KZFlags.AnomalyStarted) && !resolved);
            if (programProp != null) programProp.SetActive(resolved && !Has(KZFlags.Program));
        }

        public void AudienceEntered()
        {
            if (!isPrologue || busy || Has(KZFlags.AnomalyStarted)) return;
            if (Has(KZFlags.AudienceVisited) && Has(KZFlags.AudienceLeft) && ReadyForAnomaly())
                StartCoroutine(PlayAnomaly(false));
            Mark(KZFlags.AudienceVisited);
        }

        public void AudienceExited()
        {
            if (!isPrologue) return;
            if (Has(KZFlags.AudienceVisited)) Mark(KZFlags.AudienceLeft);
        }

        public void ApproachedSeat()
        {
            if (!isPrologue || busy || !Has(KZFlags.AnomalyStarted)
                || Has(KZFlags.AnomalyResolved)) return;
            StartCoroutine(PlayAnomaly(true));
        }

        // Seconds, darkness. Two voltage drops half a second apart, then power cuts.
        // Zero tangents round off the peaks. The house lights and HUD sample the same curve.
        private static readonly AnimationCurve PowerLoss = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(.055f, .47f),
            new Keyframe(.22f, 0f),
            new Keyframe(.49f, 0f),
            new Keyframe(.55f, .56f),
            new Keyframe(.735f, .025f),
            new Keyframe(.785f, .025f),
            new Keyframe(.86f, 1f));
        private static readonly AnimationCurve SteadyPowerLoss = AnimationCurve.EaseInOut(0f, 0f, .22f, 1f);
        private static readonly AnimationCurve PowerReturn = AnimationCurve.EaseInOut(0f, 1f, .39f, 0f);

        private IEnumerator PlayAnomaly(bool resolving)
        {
            busy = dimming = true;
            KZHud.BeginMemory();
            if (player != null) player.SetFreezeWalking(true);
            lampBeforeDim = stageLamp == null ? 0f : stageLamp.intensity;
            try
            {
                bool steady = PlayerPrefs.GetInt(KZBootstrapEntry.MotionKey, 0) != 0;
                yield return FadeAuditorium(steady ? SteadyPowerLoss : PowerLoss);
                // Present at least one dark frame before swapping the two world objects.
                yield return null;
                Mark(resolving ? KZFlags.AnomalyResolved : KZFlags.AnomalyStarted);
                RefreshAnomaly();
                yield return new WaitForSecondsRealtime(.22f);
                yield return FadeAuditorium(PowerReturn);
            }
            finally
            {
                EndDimming();
            }
            if (!resolving) KZHud.Say(5);
        }

        private IEnumerator FadeAuditorium(AnimationCurve curve)
        {
            float duration = curve[curve.length - 1].time;
            // Limit advances during a long frame so neither dip is skipped.
            for (float t = 0f; t < duration; t += Mathf.Min(Time.unscaledDeltaTime, .05f))
            {
                SetAuditoriumDarkness(curve.Evaluate(t));
                yield return null;
            }
            SetAuditoriumDarkness(curve.Evaluate(duration));
        }

        private void SetAuditoriumDarkness(float darkness)
        {
            AuditoriumDarkness = Mathf.Clamp01(darkness);
            if (stageLamp != null) stageLamp.intensity = lampBeforeDim * (1f - AuditoriumDarkness);
        }

        private void EndDimming()
        {
            SetAuditoriumDarkness(0f);
            if (player != null) player.SetFreezeWalking(false);
            busy = dimming = false;
        }

        private IEnumerator EnterSecondChapter()
        {
            if (busy) yield break;
            if (!Application.CanStreamedLevelBeLoaded(KZSceneNames.ChapterTwo))
            {
                KZHud.ShowToast("第二章场景未登记，请检查构建设置。");
                yield break;
            }
            busy = true;
            if (player != null) player.SetFreezeWalking(true);
            try
            {
                while (KZHud.HasPendingStoryLine) yield return null;
                KZAudioFeedback.PlayCue(KZSoundCue.Door);
                yield return KZTitleTransition.PlayChapterCard(KZSceneNames.ChapterTwo, "第二章 · 人");
            }
            finally
            {
                busy = false;
                if (player != null) player.SetFreezeWalking(false);
            }
        }
        private IEnumerator EnterFirstChapter()
        {
            busy = true;
            if (player != null) player.SetFreezeWalking(true);
            if (Application.CanStreamedLevelBeLoaded(KZSceneNames.ChapterOne))
            {
                while (KZHud.HasPendingStoryLine) yield return null;
                yield return KZTitleTransition.Play(KZSceneNames.ChapterOne, () =>
                {
                    if (player != null)
                        session.SetTransitionPose(player.transform.position, player.transform.rotation);
                    Mark(KZFlags.PrologueDone);
                });
            }
            else
            {
                busy = false;
                if (player != null) player.SetFreezeWalking(false);
                KZHud.ShowToast("第一章未加入 Build Profiles 的场景列表。");
            }
        }

        private IEnumerator PlayEcho()
        {
            if (!session.TryAddFlag(KZFlags.EchoStarted)) yield break;
            echoInProgress = true;
            KZHud.BeginMemory(preserveStoryLines: true);
            busy = true;
            if (player != null)
            {
                player.BeginObservation();
                if (echoPlayerView != null)
                    player.Teleport(echoPlayerView.position + Vector3.up * .85f, echoPlayerView.rotation);
            }
            KZAudioFeedback.PlayCue(KZSoundCue.Gong);
            if (stageLamp != null) stageLamp.intensity = 0f;
            yield return new WaitForSeconds(1.1f);

            SetEchoEnvironment(true);
            RenderSettings.fog = false;
            if (echoKey != null) echoKey.SetActive(false);
            movieFinished = false;
            var clip = Resources.Load<VideoClip>("ChapterOneEcho");
            if (clip != null) yield return PlayEchoMovie(clip);
            if (!movieFinished) yield return PlayLiveEcho();

            // 影片和现场演出共用同一套章节收尾逻辑。
            yield return FadeEchoReturn(1f);
            Restore2004(keepObservation: true);
            if (player) player.RestoreObservationPose();
            yield return FadeEchoReturn(0f);
            if (player) player.EndObservation();
            busy = false;
            Mark(KZFlags.EchoFinished);
            Mark(KZFlags.ChapterOneDone);
            KZHud.ShowPage("第一章结束 · 座",
                "灯光重新亮起，戏楼又是2004年的破败模样。\n\n" +
                "你目睹一个穿戏服的女子坐上一排七座，从椅上取走钥匙。\n" +
                "这段记忆并不说明她为何这么做。\n\n" +
                ChapterOneExitHint, () => KZHud.Say(21));
        }

        private IEnumerator PlayEchoMovie(VideoClip clip)
        {
            movieFailed = false;
            var video = echoMovie = gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.isLooping = false;
            video.waitForFirstFrame = true;
            video.renderMode = VideoRenderMode.APIOnly;
            video.audioOutputMode = VideoAudioOutputMode.Direct;
            video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            video.errorReceived += OnMovieError;
            video.loopPointReached += OnMovieEnd;
            video.clip = clip;
            video.Prepare();
            double deadline = Time.realtimeSinceStartupAsDouble + 8;
            while (!movieFailed && !video.isPrepared && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            if (!movieFailed && video.isPrepared)
            {
                video.Play();
                deadline = Time.realtimeSinceStartupAsDouble + clip.length + 8;
                while (!movieFailed && !movieFinished && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
            }
            if (!movieFailed && !movieFinished) Debug.LogWarning("第一章影片超时，切回现场演出。");
            StopEchoMovie();
        }

        private void OnMovieError(VideoPlayer video, string message)
        {
            movieFailed = true;
            Debug.LogWarning("第一章影片无法播放，切回现场演出。" + message);
        }

        private void OnMovieEnd(VideoPlayer video) => movieFinished = !movieFailed;

        private void StopEchoMovie()
        {
            if (echoMovie == null) return;
            echoMovie.errorReceived -= OnMovieError;
            echoMovie.loopPointReached -= OnMovieEnd;
            echoMovie.Stop();
            Destroy(echoMovie);
            echoMovie = null;
        }

        internal void DrawEchoMovie()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.depth = -10000;
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            GUI.DrawTexture(screen, Texture2D.blackTexture);
            if (echoMovie.texture != null)
                GUI.DrawTexture(screen, echoMovie.texture, ScaleMode.ScaleToFit, false);
        }

        private IEnumerator PlayLiveEcho()
        {
            crowdHeads = KZAudienceFit.Build(crowdHeads);
            if (performer && echoRoute != null && echoRoute.Length >= 7 && echoRoute[0] && echoRoute[1] && echoRoute[6])
            {
                echoActress.position = echoRoute[0].position;
                echoActress.rotation = Quaternion.LookRotation(echoRoute[1].position - echoActress.position);
                performer.BindKey(null, echoRoute[6].position + KZShenYun.SeatOffset);
            }
            RenderSettings.ambientLight = KZMainlineTheatre.EchoAmbientLight;
            if (stageLamp != null) stageLamp.intensity = originalLampIntensity * 2f;
            yield return new WaitForSeconds(1.3f);

            if (performer && echoRoute != null && echoRoute.Length >= 7 &&
                System.Array.TrueForAll(echoRoute, point => point != null))
            {
                // 正式剧情沿用观众席第一人称视角；排练场景的取景逻辑不接管玩家相机。
                // 保留原有观察点、鼠标环视、人物动作、观众转头及钥匙音效。
                yield return KZShenYunSequence.Echo(performer, null, echoRoute, crowdHeads, echoKey, true);
            }
            else
            {
                yield return PlayPlaceholderEcho();
            }
        }

        private IEnumerator PlayPlaceholderEcho()
        {
            if (echoActress != null && echoRoute != null && echoRoute.Length >= 2)
            {
                echoActress.position = echoRoute[0].position;
                for (int i = 1; i < echoRoute.Length; ++i)
                {
                    Vector3 from = echoRoute[i - 1].position;
                    Vector3 to = echoRoute[i].position;
                    Vector3 direction = to - from;
                    if (direction.sqrMagnitude > 0.001f)
                        echoActress.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                    float duration = Mathf.Max(0.3f, direction.magnitude / 2.1f);
                    float elapsed = 0f;
                    while (elapsed < duration)
                    {
                        elapsed += Time.deltaTime;
                        echoActress.position = Vector3.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                        yield return null;
                    }
                    echoActress.position = to;
                }
            }

            if (echoActress != null)
            {
                Vector3 start = echoActress.position;
                Vector3 sit = start + Vector3.down * .42f;
                float elapsed = 0f;
                while (elapsed < 1.2f)
                {
                    elapsed += Time.deltaTime;
                    echoActress.position = Vector3.Lerp(start, sit, Mathf.Clamp01(elapsed / 1.2f));
                    yield return null;
                }
            }

            if (crowdHeads != null && echoActress != null)
                foreach (Transform head in crowdHeads)
                    if (head != null)
                    {
                        Vector3 towards = echoActress.position + Vector3.up * 0.9f - head.position;
                        if (towards.sqrMagnitude > 0.001f)
                            head.rotation = Quaternion.LookRotation(towards, Vector3.up);
                    }

            yield return new WaitForSeconds(1.8f);
            if (echoKey != null) echoKey.SetActive(false);
            KZAudioFeedback.PlayCue(KZSoundCue.Key);
            yield return new WaitForSeconds(1.1f);
        }

        private void SetEchoEnvironment(bool playing)
        {
            if (!playing && echo1992Group != null)
                echo1992Group.SetActive(false);

            if (gameObject.scene.name == KZSceneNames.ChapterOne)
                KZMainlineTheatre.SetEcho(playing);

            if (playing && echo1992Group != null)
                echo1992Group.SetActive(true);
        }

        internal float EchoReturnBlackout { get; private set; }

        private IEnumerator FadeEchoReturn(float target)
        {
            float start = EchoReturnBlackout;
            for (float t = 0f; t < 1f;)
            {
                if (!KZPauseMenu.BlocksInput)
                {
                    t += Time.unscaledDeltaTime / .35f;
                    EchoReturnBlackout = Mathf.SmoothStep(start, target, t);
                }
                yield return null;
            }
            EchoReturnBlackout = target;
        }

        private void Restore2004(bool keepObservation = false)
        {
            StopEchoMovie();
            if (echoKey != null) echoKey.SetActive(false);
            SetEchoEnvironment(false);
            if (echoInProgress) RenderSettings.fog = originalFog;
            echoInProgress = false;
            if (stageLamp != null) stageLamp.intensity = originalLampIntensity;
            RenderSettings.ambientLight = originalAmbient;
            if (keepObservation) return;
            if (player != null) player.EndObservation();
            busy = false;
        }

        private void SetFrontDoorState(bool open)
        {
            doorAction.enabled = !open;
            SwingLeaves(open ? 90f : 0f);
        }

        private void SwingLeaves(float angle)
        {
            leftLeaf.localRotation = Quaternion.Euler(0, -angle, 0);
            rightLeaf.localRotation = Quaternion.Euler(0, angle, 0);
        }

        private IEnumerator OpenFrontDoor()
        {
            doorAction.enabled = false;
            const float duration = .85f;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                SwingLeaves(Mathf.SmoothStep(0f, 90f, elapsed / duration));
                yield return null;
            }
            SetFrontDoorState(true);
        }

        private void OnDisable()
        {
            // 场景切换、禁用或意外中断时不要遗留锁定的玩家控制。
            if (dimming)
            {
                StopAllCoroutines();
                EndDimming();
            }
            if (echoInProgress)
            {
                StopAllCoroutines();
                session.RemoveFlag(KZFlags.EchoStarted);
                Restore2004();
            }
            if (StagePhotoInteraction)
            {
                StagePhotoInteraction.enabled = false;
                StagePhotoInteraction.interactionCollider.enabled = false;
            }
            if (EchoReturnBlackout > 0f)
            {
                EchoReturnBlackout = 0f;
                if (player) player.EndObservation();
                busy = false;
            }
            if (Current == this)
            {
                if (doorAction && leftLeaf && rightLeaf) SetFrontDoorState(true);
                Current = null;
            }
        }
    }
}
