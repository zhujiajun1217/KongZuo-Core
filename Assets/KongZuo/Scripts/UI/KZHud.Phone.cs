using System;
using UnityEngine;

namespace KongZuo
{
    public sealed partial class KZHud
    {
        // Each entry corresponds to one voice clip, in conversation order.
        private static readonly (string text, float seconds, string resource)[] PhoneLines =
        {
            ("到了？", 1.4f, "Arrived"),
            ("刚到。", 1.5f, null),
            ("值钱的早搬走了，剩下的照表登记。后台烧过，木头也朽了，别乱钻。", 7.5f, "Instructions"),
            ("档案也登记？", 1.8f, null),
            ("登记数量就行。十二年前那些东西……没什么整理价值。", 6.3f, "ArchiveReply")
        };

        [Header("序章电话配音（按台词顺序）")]
        [Tooltip("0 何文斌·到了？  1 林砚·刚到。  2 何文斌·值钱的早搬走了  3 林砚·档案也登记？  4 何文斌·登记数量就行")]
        [SerializeField] private AudioClip[] phoneVoices = new AudioClip[5];

        private int phoneLineIndex = -1;
        private int phoneOpenedFrame;
        private float phoneLineAge;
        private float phoneLineDuration;
        private Action phoneCompleted;
        private AudioSource phoneVoiceSource;

        private bool PhonePlaying => phoneCompleted != null;

        internal static void PlayPhoneCall(Action onCompleted)
        {
            if (!current)
            {
                onCompleted?.Invoke();
                return;
            }
            if (current.PhonePlaying) return;

            BeginMemory(preserveStoryLines: true);
            current.phoneOpenedFrame = Time.frameCount;
            current.phoneCompleted = onCompleted;
            if (!HasPendingStoryLine) current.AdvancePhoneLine();
        }

        private void AdvancePhoneLine()
        {
            if (phoneVoiceSource)
            {
                phoneVoiceSource.Stop();
                phoneVoiceSource.clip = null;
            }
            phoneLineIndex++;
            if (phoneLineIndex >= PhoneLines.Length)
            {
                FinishPhoneCall();
                return;
            }

            phoneLineAge = 0f;
            AudioClip voice = phoneVoices != null && phoneLineIndex < phoneVoices.Length
                ? phoneVoices[phoneLineIndex] : null;
            var line = PhoneLines[phoneLineIndex];
            if (!voice && line.resource != null)
                voice = Resources.Load<AudioClip>("KZVoice/Phone/" + line.resource);
            phoneLineDuration = voice ? voice.length : line.seconds;
            if (!voice) return;

            if (!phoneVoiceSource)
            {
                phoneVoiceSource = gameObject.AddComponent<AudioSource>();
                phoneVoiceSource.playOnAwake = false;
                phoneVoiceSource.spatialBlend = 0f;
            }
            phoneVoiceSource.clip = voice;
            phoneVoiceSource.Play();
        }

        private void UpdatePhoneCall()
        {
            if (!Application.isFocused || Time.frameCount == phoneOpenedFrame) return;
            if (KZInput.ConsumeEscape())
            {
                FinishPhoneCall();
                return;
            }
            if (phoneLineIndex < 0)
            {
                UpdateStoryLine(Time.unscaledDeltaTime);
                if (!HasPendingStoryLine) AdvancePhoneLine();
                return;
            }
            phoneLineAge += Time.unscaledDeltaTime;
            bool lineFinished = phoneVoiceSource && phoneVoiceSource.clip
                ? !phoneVoiceSource.isPlaying : phoneLineAge >= phoneLineDuration;
            if (KZInput.ConsumeInteract() || lineFinished)
                AdvancePhoneLine();
        }

        private void FinishPhoneCall()
        {
            Action completed = phoneCompleted;
            CancelPhoneCall();
            blockThroughFrame = Time.frameCount + 1;
            completed?.Invoke();
        }

        private void CancelPhoneCall()
        {
            if (phoneVoiceSource)
            {
                phoneVoiceSource.Stop();
                phoneVoiceSource.clip = null;
            }
            phoneLineIndex = -1;
            phoneCompleted = null;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) PauseStoryVoice();
            if (!PhonePlaying || !phoneVoiceSource || !phoneVoiceSource.clip) return;
            if (focused) phoneVoiceSource.UnPause();
            else phoneVoiceSource.Pause();
        }

        private void DrawPhoneCall(float width, float height)
        {
            if (phoneLineIndex < 0)
            {
                if (CanShowStoryLine) DrawStoryLine(width, height);
                return;
            }
            bool voiced = phoneVoiceSource && phoneVoiceSource.clip;
            if (voiced && !phoneVoiceSource.isPlaying) return;
            float alpha = voiced ? 1f : Mathf.Clamp01(Mathf.Min(phoneLineAge / .12f, (phoneLineDuration - phoneLineAge) / .22f));
            DrawSubtitle(new Rect(width * .07f, height - 126f, width * .86f, 68f),
                PhoneLines[phoneLineIndex].text, alpha);
        }
    }
}
