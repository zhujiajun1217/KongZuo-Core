using UnityEngine;

namespace KongZuo
{
    public sealed partial class KZHud
    {
        // Numbers match the recording sheet. Positions are relative to each printed face, never screen pixels.
        readonly struct Detail
        {
            public readonly int number;
            public readonly string id, seenFlag;
            public readonly bool back;
            public readonly Vector2 uv;
            public Detail(int number, string id, bool back, float x, float y)
            {
                this.number = number;
                this.id = id;
                seenFlag = number == 27 ? ProgramLiningExamined : $"Inspection.{id}.{(back ? "back" : "front")}.{number}";
                this.back = back;
                uv = new Vector2(x, y);
            }
        }

        internal const string ProgramLiningExamined = "Inspection.c2.program.back.27";

        static readonly Detail[] details =
        {
            new Detail(1, "evidence.register", false, 0.864f, 0.343f),
            new Detail(2, "evidence.register", false, 0.759f, 0.658f),
            new Detail(8, "evidence.program", false, 0.680f, 0.405f),
            new Detail(9, "evidence.program", true, 0.740f, 0.884f),
            new Detail(11, "evidence.ticket", false, 0.719f, 0.642f),
            new Detail(12, "evidence.seatrecord", false, 0.505f, 0.601f),
            new Detail(13, "evidence.ritual", true, 0.490f, 0.797f),
            new Detail(14, "evidence.oldphoto", true, 0.196f, 0.613f),
            new Detail(15, "evidence.stagephoto", false, 0.550f, 0.918f),
            new Detail(24, "c2.portrait", false, 0.680f, 0.204f),
            new Detail(25, "c2.friend", false, 0.769f, 0.248f),
            new Detail(27, "c2.program", true, 0.617f, 0.757f),
            new Detail(28, "c2.life", false, 0.207f, 0.494f),
            new Detail(29, "c2.voucher", false, 0.768f, 0.428f),
            new Detail(30, "c2.letter", false, 0.169f, 0.322f),
            new Detail(34, "c2.label", true, 0.462f, 0.601f),
            new Detail(40, "c2.xuNote", false, 0.165f, 0.171f),
            new Detail(41, "c2.xuNote", false, 0.465f, 0.638f),
            new Detail(0, "evidence.workrecord", false, 0.814f, 0.296f),
            new Detail(0, "c2.hint", false, 0.510f, 0.480f),
            new Detail(0, "c2.hint", true, 0.509f, 0.377f),
            new Detail(0, "c2.maintenance", false, 0.340f, 0.500f),
        };

        Texture2D detailIcon, detailHighlight;
        string detailLine;
        float detailUntil;

        internal static void ShowInspectionNotice(string message)
        {
            if (!current) return;
            if (!IsHeldReading || current.closing)
            {
                ShowToast(message, 6f);
                return;
            }
            current.detailLine = message;
            current.detailUntil = Time.unscaledTime + 6f;
        }

        // Antialiased outline, without depending on a symbol font or an extra material.
        static Texture2D CreateDetailIcon(bool highlight = false)
        {
            const int size = 96;
            var icon = new Texture2D(size, size, TextureFormat.RGBA32, true)
                { name = "检视放大镜", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[size * size];
            var start = new Vector2(59, 59);
            var handle = new Vector2(25, 25);
            for (int i = 0; i < pixels.Length; ++i)
            {
                var p = new Vector2(i % size, size - 1 - i / size);
                float rim = Mathf.Abs(Vector2.Distance(p, new Vector2(40, 40)) - 26) - 3.4f;
                float t = Mathf.Clamp01(Vector2.Dot(p - start, handle) / handle.sqrMagnitude);
                float stem = Vector2.Distance(p, start + t * handle) - 4;
                float distance = Mathf.Min(rim, stem);
                // A faint paper-coloured edge keeps the black stroke visible over dark photographs.
                float ink = Mathf.Clamp01(.5f - distance);
                pixels[i] = highlight ? new Color(1, 1, 1, ink) : new Color(1 - ink, 1 - ink, 1 - ink,
                    Mathf.Max(ink, .34f * Mathf.Clamp01(3.5f - distance)));
            }
            icon.SetPixels32(pixels);
            icon.Apply(true, true);
            return icon;
        }

        bool DetailSubtitleVisible => IsHeldReading && heldReading && !closing && Time.unscaledTime < detailUntil;

        void DrawInspectionDetails(KZHandInteraction held, float width, float height, float scale)
        {
            if (closing || visibility <= 0 || KZPauseMenu.BlocksInput) return;
            var item = held.ActiveDefinition;
            float alpha = Ease(visibility);
            var mouse = Event.current;
            var session = KZGameSession.EnsureExists();
            if (item.id == "c2.program" && held.ShowingBack && held.HeldModel.TryGetComponent(out KZProgramLining lining))
                lining.HandleDrag(mouse, scale, session);
            if (mouse.type != EventType.Repaint && mouse.type != EventType.MouseDown) return;
            int nearest = -1;
            float best = 29f * 29f;
            for (int i = 0; i < details.Length; ++i)
            {
                var point = details[i];
                if (point.id != item.id || point.back != held.ShowingBack ||
                    !held.ProjectDetail(point.uv, out var pixel)) continue;
                float distance = (mouse.mousePosition - pixel / scale).sqrMagnitude;
                if (distance < best) { best = distance; nearest = i; }
            }
            if (nearest >= 0 && mouse.type == EventType.MouseDown && mouse.button == 0 && !KZInput.InspectDrag())
            {
                SelectDetail(held, details[nearest]);
                mouse.Use();
            }
            if (mouse.type != EventType.Repaint) return;
            var previous = GUI.color;
            for (int i = 0; i < details.Length; ++i)
            {
                var point = details[i];
                if (point.id != item.id || point.back != held.ShowingBack ||
                    !held.ProjectDetail(point.uv, out var pixel)) continue;
                if (!detailIcon) detailIcon = CreateDetailIcon();
                Vector2 center = pixel / scale;
                var rect = new Rect(center.x - 14, center.y - 14, 28, 28);
                bool hover = i == nearest;
                GUI.color = new Color(1, .96f, .84f, alpha * .79f);
                GUI.DrawTexture(rect, detailIcon);
                bool seen = session.HasFlag(point.seenFlag) ||
                    (point.number == 27 && session.HasFlag(KZChapter02Flags.Compartment));
                if (!seen)
                {
                    if (!guideGlow) guideGlow = Resources.Load<Texture2D>("KZGuideGlow");
                    float pulse = reducedMotion ? .75f : .7f + .2f * Mathf.Sin(Time.unscaledTime * 3f);
                    GUI.color = new Color(1, .73f, .31f, alpha * (hover ? 1f : pulse));
                    if (guideGlow) GUI.DrawTexture(new Rect(center.x-23, center.y-23, 46, 46), guideGlow);
                }
                if (!seen || hover)
                {
                    if (!detailHighlight) detailHighlight = CreateDetailIcon(true);
                    if (hover) rect.y -= 1.5f;
                    GUI.color = new Color(1, .95f, .76f, alpha);
                    GUI.DrawTexture(rect, detailHighlight);
                }
            }
            GUI.color = previous;
            if (CanShowStoryLine) return;
            if (DetailSubtitleVisible)
            {
                float fade = Mathf.Clamp01((detailUntil - Time.unscaledTime) / .32f);
                var area = held.SceneInspection
                    ? new Rect(width * .07f, height - 126, width * .86f, 68)
                    : new Rect(32, height - 177, width * .49f - 48, 76);
                DrawSubtitle(area, detailLine, alpha * fade);
            }
        }

        void SelectDetail(KZHandInteraction held, Detail point)
        {
            // Unnumbered clues use the existing item text, without adding new dialogue.
            var item = held.ActiveDefinition;
            if (point.number != 0)
            {
                detailUntil = 0f;
                if (point.number == 40) PlayInspectionLine(47, 40);
                else PlayInspectionLine(point.number);
            }
            else
            {
                detailLine = point.back ? item.backText : item.frontText;
                if (string.IsNullOrEmpty(detailLine)) return;
                StopStoryLines();
                detailLine = detailLine.Replace("\n", " ").Trim();
                detailUntil = Time.unscaledTime + Mathf.Max(3f, detailLine.Length * .14f);
            }
            KZGameSession.EnsureExists().TryAddFlag(point.seenFlag);
        }
    }
}
