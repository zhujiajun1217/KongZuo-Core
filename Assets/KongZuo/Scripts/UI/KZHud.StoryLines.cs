using System.Collections.Generic;
using UnityEngine;

namespace KongZuo
{
    public sealed partial class KZHud
    {
        // Cue numbers follow the recording sheet. State belongs to this scene's HUD only.
        static readonly Dictionary<int, string> storyLines = new()
        {
            [5] = "那是谁？",
            [6] = "靠近一点，我才能拿到",
            [7] = "再多收集一点线索吧",
            [10] = "九二年7月17日的留作戏...或许我得再去前厅看看",
            [16] = "要是能找到当时拍照的位置，应该就能看清那东西放在哪儿了",
            [17] = "拿照片去比对一下位置吧",
            [18] = "从结果来看，这张照片也指向一排七座",
            [19] = "他遗落的东西是...",
            [20] = "也许我要回七号座再看看",
            [21] = "我到底为什么会看到这些...算了，后台那里还有东西要清点，去看看吧",
            [35] = "什么声音？！",
            [36] = "门锁为什么突然动了",
            [37] = "那晚的门为什么是锁住的，她后面又去了哪？",
            [38] = "看来，那个女人是沈芸没错了，12年前的失踪者",
            [39] = "我得把这门锁拍下来。沈芸的失踪，或许另有蹊跷，我得找出这一切的答案",
        };

        // This prompt follows the ray. It never interrupts or queues behind dialogue.
        bool distantPickup;
        internal static void SetDistantPickup(bool value)
        {
            if (current) current.distantPickup = value;
        }

        readonly Queue<int> followingLines = new();
        int storyLine;
        float lineAge;

        internal static void Say(int number, int next = 0)
        {
            if (!current || current.storyLine == number || current.followingLines.Contains(number)) return;
            // Requests such as "move closer" do not displace a story event.
            bool feedback = number is 6 or 7;
            if (current.storyLine != 0 && current.storyLine is not (6 or 7))
            {
                if (feedback) return;
                current.followingLines.Enqueue(number);
            }
            else
            {
                current.storyLine = number;
                current.lineAge = 0;
            }
            if (next != 0 && current.storyLine != next && !current.followingLines.Contains(next))
                current.followingLines.Enqueue(next);
            current.explorationSubtitleUntil = 0;
        }

        internal static bool HasPendingStoryLine => current && current.storyLine is not (0 or 6 or 7);

        internal static void BeginMemory(bool preserveStoryLines = false)
        {
            if (!current) return;
            if (!preserveStoryLines || !HasPendingStoryLine) current.StopStoryLines();
            current.toastUntil = current.explorationSubtitleUntil = 0;
        }

        void StopStoryLines()
        {
            storyLine = 0;
            followingLines.Clear();
        }

        bool CanShowStoryLine => storyLine != 0 && !CaptureHidden && !KZTitleTransition.IsPlaying &&
            !KZPauseMenu.BlocksInput && !ChapterModal && !KZInventoryUI.IsOpen && !journalOpen &&
            (!KZHandInteraction.BlocksWorld || (heldReading && IsHeldReading)) &&
            (!KZChapter02Director.Current || KZChapter02Director.Current.EchoBlackout <= 0f) &&
            (!KZStoryDirector.Current || KZStoryDirector.Current.AuditoriumDarkness <= 0f);

        float LineDuration => Mathf.Max(2.6f, storyLines[storyLine].Length * .155f);

        void UpdateStoryLine(float dt)
        {
            if (!CanShowStoryLine) return;
            lineAge += dt;
            if (lineAge < LineDuration) return;
            storyLine = followingLines.Count == 0 ? 0 : followingLines.Dequeue();
            lineAge = 0;
        }

        void DrawStoryLine(float w, float h)
        {
            float fade = Mathf.Clamp01(Mathf.Min(lineAge / .14f, (LineDuration - lineAge) / .32f));
            // Use the margin beneath the archive so choices, text and the close button stay clear.
            float bottom = visibility > 0 && !IsHeldReading ? 87f : 122f;
            DrawSubtitle(new Rect(w * .06f, h - bottom, w * .88f, 60f), storyLines[storyLine], fade);
        }
    }
}
