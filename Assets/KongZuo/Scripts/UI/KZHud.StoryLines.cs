using System.Collections.Generic;
using UnityEngine;

namespace KongZuo
{
    public sealed partial class KZHud
    {
        // Cue numbers follow the recording sheet. State belongs to this scene's HUD only.
        static readonly Dictionary<int, string> storyLines = new()
        {
            [1] = "这些名字都严重受潮，看不清了......",
            [2] = "这行被人反复描过，唯独七号空着。",
            [3] = "其他座面布满灰尘，唯独这里看上去干净一些。也许可以去售票处照旧记录核对。",
            [4] = "这里好像没有什么特别的。",
            [5] = "那是谁？",
            [6] = "靠近一点，我才能拿到",
            [7] = "再多收集一点线索吧",
            [8] = "凭空出现的节目单...怎么可能会有这种事？",
            [9] = "这里究竟发生过什么?",
            [10] = "九二年七月十七日的留座戏……或许我得再去前厅看看。",
            [11] = "“七号座未售”？可为什么她会坐在七号座上 ...",
            [12] = "“中央座位不可坐人”，看来她违反了这条规则",
            [13] = "“活人占座，死人带走”，她坐的是死人的位置？",
            [14] = "周明生，留座戏就是为他开的",
            [15] = "这张照片是在观众厅拍的...这个红色的包是...",
            [16] = "要是能找到当时拍照的位置，应该就能看清那东西放在哪儿了",
            [17] = "拿照片去对比一下位置吧。",
            [18] = "从结果来看，这张照片也指向一排七座",
            [19] = "他遗落的东西是...",
            [20] = "也许我要回到七号座再看看。",
            [21] = "我到底为什么会看到这些……唉，算了。",
            [22] = "后台那里还有东西要清点吧，去看看吧。",
            [23] = "门上锁了，先去找钥匙吧。",
            [24] = "这个人 ...跟刚刚看到的人长得好像",
            [25] = "又是她",
            [26] = "这面镜子好像跟其他的不一样。",
            [27] = "这里面好像夹着什么……拿出来看看。",
            [28] = "这应该也是她的东西，真是无处不在",
            [29] = "买了当晚的车票，她要离开临槐镇？",
            [30] = "这封信没写完，应该是写给与她合照的那名女子的",
            [31] = "“不能现在走”，是指不能离开小镇，还是别的事？",
            [32] = "嗯，那个男人应该是信里提到的承山。",
            [33] = "去找找有关他的线索吧。",
            [34] = "许承山，他是当年的木工复核",
            [35] = "什么声音？！",
            [36] = "门锁为什么突然动了",
            [37] = "那一晚的门为什么是锁住的？她后面又去到哪儿？",
            [38] = "看来，那个女人是沈芸没错了。十二年前的失踪者。",
            [39] = "我得把这门锁拍下来。",
            [40] = "芸……当年失踪的女演员也叫这名字。",
            [41] = "他还跟她约好一起去车站，可为什么又去阻拦她？",
            [43] = "我得把这门锁拍下来。",
            [44] = "沈芸的失踪，或许另有蹊跷。",
            [45] = "我得找出这一切的答案。",
            [47] = "这是许承山写给她的信。",
        };

        // This prompt follows the ray. It never interrupts or queues behind dialogue.
        bool distantPickup;
        internal static void SetDistantPickup(bool value)
        {
            if (current) current.distantPickup = value;
        }

        readonly Queue<int> followingLines = new();
        int storyLine;
        bool voiceStarted;
        bool voicePaused;
        AudioClip storyVoice;
        AudioSource storyVoiceSource;

        internal static AudioClip LoadVoice(int recording)
        {
            return Resources.Load<AudioClip>("KZVoice/" + recording.ToString("00"));
        }

        static int RecordingForLine(int line) => line switch
        {
            35 => 38,
            36 => 39,
            37 => 40,
            38 => 41,
            39 => 42,
            40 => 36,
            41 => 37,
            47 => 35,
            _ => line
        };

        void SetStoryLine(int number)
        {
            if (storyVoiceSource)
            {
                storyVoiceSource.Stop();
                storyVoiceSource.clip = null;
            }
            storyLine = number;
            lineAge = 0f;
            voiceStarted = voicePaused = false;
            storyVoice = number == 0 ? null : LoadVoice(RecordingForLine(number));
        }

        void PauseStoryVoice()
        {
            if (!voiceStarted || voicePaused) return;
            storyVoiceSource.Pause();
            voicePaused = true;
        }

        float lineAge;

        internal static void Say(int number, params int[] next)
        {
            if (!current || !storyLines.ContainsKey(number) || current.storyLine == number || current.followingLines.Contains(number)) return;
            // Requests such as "move closer" do not displace a story event.
            bool feedback = number is 4 or 6 or 7;
            if (current.storyLine != 0 && current.storyLine is not (4 or 6 or 7))
            {
                if (feedback) return;
                current.followingLines.Enqueue(number);
            }
            else
            {
                current.SetStoryLine(number);
            }
            foreach (int line in next)
                if (storyLines.ContainsKey(line) && current.storyLine != line && !current.followingLines.Contains(line))
                    current.followingLines.Enqueue(line);
            current.explorationSubtitleUntil = 0;
        }

        internal static void PlayInspectionLine(int number, params int[] next)
        {
            if (!current || !storyLines.ContainsKey(number)) return;

            current.StopStoryLines();
            current.explorationSubtitleUntil = 0;
            Say(number, next);
            if (current.CanShowStoryLine && current.storyVoice) current.StartStoryVoice();
        }

        internal static bool IsStoryLinePending(int number) =>
            current && (current.storyLine == number || current.followingLines.Contains(number));

        internal static bool HasPendingStoryLine => current && current.storyLine is not (0 or 4 or 6 or 7);

        internal static void BeginMemory(bool preserveStoryLines = false)
        {
            if (!current) return;
            if (!preserveStoryLines || !HasPendingStoryLine) current.StopStoryLines();
            current.toastUntil = current.explorationSubtitleUntil = 0;
        }

        void EndInspectionSpeech()
        {
            detailUntil = 0f;
            StopStoryLines();
        }

        void StopStoryLines()
        {
            SetStoryLine(0);
            followingLines.Clear();
        }

        bool CanShowStoryLine => storyLine != 0 && phoneLineIndex < 0 && Application.isFocused && !CaptureHidden && !KZTitleTransition.IsPlaying &&
            !KZPauseMenu.BlocksInput && !(KZChapter02Director.Current && KZChapter02Director.Current.Paused) && !KZInventoryUI.IsOpen && !journalOpen &&
            (!KZHandInteraction.BlocksWorld || (heldReading && IsHeldReading) || (storyLine == 18 && KZPhotoAlignmentPuzzle.IsAnyActive)) &&
            (!KZChapter02Director.Current || KZChapter02Director.Current.EchoBlackout <= 0f) &&
            (!KZStoryDirector.Current || KZStoryDirector.Current.AuditoriumDarkness <= 0f);

        float ReadingDuration => Mathf.Max(2.6f, storyLines[storyLine].Length * .155f);

        // Share the same E press with the world interactor and HUD, regardless of their update order.
        internal static bool TrySkipStoryLine()
        {
            if (!current || current.heldReading || !current.CanShowStoryLine || !KZInput.ConsumeInteract()) return false;
            current.AdvanceStoryLine();
            return true;
        }

        void AdvanceStoryLine()
        {
            SetStoryLine(followingLines.Count == 0 ? 0 : followingLines.Dequeue());
        }

        void UpdateStoryLine(float dt)
        {
            if (!CanShowStoryLine)
            {
                PauseStoryVoice();
                return;
            }
            if (TrySkipStoryLine()) return;
            if (storyVoice && !voiceStarted) StartStoryVoice();
            else if (voicePaused)
            {
                storyVoiceSource.UnPause();
                voicePaused = false;
            }
            if (storyVoice)
            {
                if (!storyVoiceSource.isPlaying) AdvanceStoryLine();
                return;
            }
            lineAge += dt;
            if (lineAge >= ReadingDuration) AdvanceStoryLine();
        }

        void StartStoryVoice()
        {
            if (!storyVoiceSource)
            {
                storyVoiceSource = gameObject.AddComponent<AudioSource>();
                storyVoiceSource.playOnAwake = false;
                storyVoiceSource.spatialBlend = 0f;
                storyVoiceSource.priority = 32;
            }
            storyVoiceSource.clip = storyVoice;
            storyVoiceSource.Play();
            voiceStarted = true;
        }

        void DrawStoryLine(float w, float h)
        {
            if (storyVoice && (!voiceStarted || !storyVoiceSource.isPlaying)) return;
            float fade = storyVoice ? 1f : Mathf.Clamp01(Mathf.Min(lineAge / .14f, (ReadingDuration - lineAge) / .32f));
            // Use the margin beneath the archive so choices, text and the close button stay clear.
            float bottom = visibility > 0 && !IsHeldReading ? 87f : 122f;
            DrawSubtitle(new Rect(w * .06f, h - bottom, w * .88f, 60f), storyLines[storyLine], fade);
        }
    }
}
