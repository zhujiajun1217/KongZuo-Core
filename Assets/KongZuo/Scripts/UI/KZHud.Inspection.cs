using UnityEngine;

namespace KongZuo
{
    public sealed partial class KZHud
    {
        // Numbers match the recording sheet. Positions are relative to each printed face, never screen pixels.
        readonly struct Detail
        {
            public readonly int number;
            public readonly string id, line;
            public readonly bool back;
            public readonly Vector2 uv;
            public Detail(int number, string id, bool back, float x, float y, string line)
            {
                this.number = number;
                this.id = id;
                this.back = back;
                uv = new Vector2(x, y);
                this.line = line;
            }
        }

        static readonly Detail[] details =
        {
            new Detail(1, "evidence.register", false, 0.864f, 0.343f, "这些名字都严重受潮，看不清了......"),
            new Detail(2, "evidence.register", false, 0.759f, 0.658f, "这一行被人反复描过，唯独七号空着"),
            new Detail(8, "evidence.program", false, 0.680f, 0.405f, "凭空出现的节目单...怎么可能会有这种事？"),
            new Detail(9, "evidence.program", true, 0.740f, 0.884f, "这里究竟发生过什么?"),
            new Detail(11, "evidence.ticket", false, 0.719f, 0.642f, "“七号座未售”？可为什么她会坐在七号座上 ..."),
            new Detail(12, "evidence.seatrecord", false, 0.505f, 0.601f, "“中央座位不可坐人”，看来她违反了这条规则"),
            new Detail(13, "evidence.ritual", true, 0.490f, 0.797f, "“活人占座，死人带走”，她坐的是死人的位置？"),
            new Detail(14, "evidence.oldphoto", true, 0.196f, 0.613f, "周明生，留座戏就是为他开的"),
            new Detail(15, "evidence.oldphoto", false, 0.560f, 0.872f, "这张照片是在观众厅拍的...这个红色的包是..."),
            new Detail(23, "c2.portrait", false, 0.680f, 0.204f, "这个人 ...跟刚刚看到的人长得好像"),
            new Detail(24, "c2.friend", false, 0.769f, 0.248f, "又是她"),
            new Detail(26, "c2.program", true, 0.617f, 0.757f, "这里面好像夹着什么... 拿出来看看"),
            new Detail(27, "c2.life", false, 0.207f, 0.494f, "这应该也是她的东西，真是无处不在"),
            new Detail(28, "c2.voucher", false, 0.768f, 0.428f, "买了当晚的车票，她要离开临槐镇？"),
            new Detail(29, "c2.letter", false, 0.169f, 0.322f, "这封信没写完，应该是写给与她合照的那名女子的"),
            new Detail(32, "c2.label", true, 0.462f, 0.601f, "许承山，他是当年的木工复核"),
            new Detail(33, "c2.xuNote", false, 0.165f, 0.171f, "这是许承山写给她的信，芸...当年失踪的女演员也叫这个名字"),
            new Detail(34, "c2.xuNote", false, 0.465f, 0.638f, "他跟她约好一起去车站，可为什么又去阻拦她？"),
            new Detail(0, "evidence.workrecord", false, 0.814f, 0.296f, null),
            new Detail(0, "c2.hint", false, 0.510f, 0.480f, null),
            new Detail(0, "c2.hint", true, 0.509f, 0.377f, null),
            new Detail(0, "c2.maintenance", false, 0.340f, 0.500f, null),
            new Detail(0, "c2.portrait", true, 0.500f, 0.500f, null),
        };

        Texture2D detailIcon, detailHighlight;
        string detailLine;
        float detailUntil;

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
                if (hover)
                {
                    if (!detailHighlight) detailHighlight = CreateDetailIcon(true);
                    rect.y -= 1.5f;
                    GUI.color = new Color(1, .95f, .76f, alpha);
                    GUI.DrawTexture(rect, detailHighlight);
                }
            }
            GUI.color = previous;
            if (CanShowStoryLine) return;
            if (held.SceneInspection && held.HasReverse && !DetailSubtitleVisible)
                DrawSubtitle(new Rect(0, height - 57, width, 40), "F  翻面", alpha * .86f);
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
            detailLine = point.line ?? (point.back ? item.backText : item.frontText);
            if (string.IsNullOrEmpty(detailLine)) return;
            if (point.line == null) detailLine = detailLine.Replace("\n", " ").Trim();
            detailUntil = Time.unscaledTime + Mathf.Max(3f, detailLine.Length * .14f);
            if (point.number == 26 && !KZGameSession.EnsureExists().HasFlag(KZChapter02Flags.Compartment))
                held.PerformInspectionAction();
        }
    }
}
