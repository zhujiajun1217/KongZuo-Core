using System.Collections.Generic;
using UnityEngine;

namespace KongZuo
{
    [DefaultExecutionOrder(-120)]
    public sealed partial class KZInventoryUI : MonoBehaviour
    {
        const float Width = 1672, Height = 941;
        const int PageSize = 6;
        static readonly string[] Filters = { "全部", "证物", "道具", "资产清点" };
        static readonly Color Line = new Color(.52f, .36f, .25f, .42f);
        readonly List<KZInventoryRecord> items = new List<KZInventoryRecord>();

        public static bool IsOpen { get; private set; }
        float heldTime;
        bool keyLatched, oldVisible;
        CursorLockMode oldLock;
        int lastCard = -1;
        int category, page, selection = -1;
        Vector2 detailScroll;
        GUIStyle title, tab, cardTitle, detailTitle, body, control, keyLabel;

        int PageCount => Mathf.Max(1, (items.Count + PageSize - 1) / PageSize);
        KZInventoryRecord Selected => selection >= 0 && selection < items.Count ? items[selection] : null;

        public void Open()
        {
            if (IsOpen || KZHandInteraction.BlocksWorld || KZHud.IsModal || KZPhotoAlignmentPuzzle.IsAnyActive) return;
            if (KZStoryDirector.Current != null && KZStoryDirector.Current.IsBusy) return;
            if (KZChapter02Director.Current != null &&
                (KZChapter02Director.Current.IsBusy || KZChapter02Director.Current.EndingVisible)) return;
            oldLock = Cursor.lockState;
            oldVisible = Cursor.visible;
            IsOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (category == SurveyTab && KZMainlineTheatre.Checklist == null) category = 0;
            surveyMessage = "";
            RefreshItems();
            SelectFirstOnPage();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Cursor.lockState = Application.isFocused ? oldLock : CursorLockMode.None;
            Cursor.visible = Application.isFocused ? oldVisible : true;
            heldTime = 0;
            keyLatched = true;
        }

        void Update()
        {
            if (KZPauseMenu.BlocksInput) return;
            if (IsOpen)
            {
                if (KZInput.ConsumeEscape()) Close();
                return;
            }
            if (!KZInput.BagHeld()) { heldTime = 0; keyLatched = false; return; }
            if (keyLatched || KZHud.IsModal || KZHandInteraction.BlocksWorld || KZPhotoAlignmentPuzzle.IsAnyActive) return;
            heldTime += Time.unscaledDeltaTime;
            if (heldTime >= .45f) { keyLatched = true; Open(); }
        }

        void OnDisable() => Close();
        void OnApplicationFocus(bool focus) { if (!focus) Close(); }

        void RefreshItems()
        {
            items.Clear();
            foreach (var item in KZGameSession.EnsureExists().Inventory)
            {
                bool tool = item.category == KZItemCategory.Tool || item.category == KZItemCategory.Key;
                if (category == 0 || category == (tool ? 2 : 1)) items.Add(item);
            }
            page = Mathf.Clamp(page, 0, PageCount - 1);
        }

        void Select(int index)
        {
            lastCard = -1;
            selection = index;
            detailScroll = Vector2.zero;
        }

        void SelectFirstOnPage() => Select(items.Count == 0 ? -1 : page * PageSize);

        void InspectSelection()
        {
            var item = Selected;
            if (item == null) return;
            Close();
            KZHandInteraction.Current?.InspectSaved(item);
        }

        GUIStyle Text(int size, TextAnchor anchor, bool wrap = false)
        {
            var style = new GUIStyle(GUIStyle.none) {
                font = KZUiTheme.Serif, fontSize = size, alignment = anchor, wordWrap = wrap, clipping = TextClipping.Clip
            };
            style.normal.textColor = KZUiTheme.Ink;
            return style;
        }

        void PrepareStyles()
        {
            if (title != null) return;
            title = Text(84, TextAnchor.MiddleLeft);
            tab = Text(36, TextAnchor.MiddleCenter);
            cardTitle = Text(27, TextAnchor.MiddleCenter, true);
            detailTitle = Text(41, TextAnchor.MiddleLeft);
            body = Text(28, TextAnchor.UpperLeft, true);
            control = Text(27, TextAnchor.MiddleLeft);
            keyLabel = Text(22, TextAnchor.MiddleCenter);
        }

        static void Fill(Rect rect, Color color) =>
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);

        static void Border(Rect r, Color color, float width)
        {
            Fill(new Rect(r.x, r.y, r.width, width), color);
            Fill(new Rect(r.x, r.yMax - width, r.width, width), color);
            Fill(new Rect(r.x, r.y, width, r.height), color);
            Fill(new Rect(r.xMax - width, r.y, width, r.height), color);
        }

        void OnGUI()
        {
            if (!IsOpen || Screen.width == 0 || Screen.height == 0) return;
            PrepareStyles();
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            var oldDepth = GUI.depth;
            var oldEnabled = GUI.enabled;
            GUI.depth = -100;
            GUI.color = Color.white;
            try
            {
                float scale = Mathf.Min(Screen.width / Width, Screen.height / Height);
                var origin = new Vector3((Screen.width - Width * scale) / 2, (Screen.height - Height * scale) / 2, 0);
                GUI.matrix = Matrix4x4.identity;
                KZUiTheme.DrawBackdrop(new Rect(0, 0, Screen.width, Screen.height));
                GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1));

                GUI.Label(new Rect(63, 36, 400, 97), "背包", title);
                DrawTabs();
                if (category == SurveyTab && KZMainlineTheatre.Checklist is { } checklist)
                {
                    DrawSurvey(checklist);
                }
                else
                {
                    for (int i = 0; i < PageSize; i++) DrawCard(i);
                    DrawDetails();
                    DrawPages();

                    GUI.enabled = oldEnabled && Selected != null;
                    DrawControl(77, "左键双击", "检视", 118);
                }
                GUI.enabled = oldEnabled;
                if (DrawControl(1480, "Esc", "返回", 57)) Close();
            }
            finally
            {
                GUI.enabled = oldEnabled;
                GUI.depth = oldDepth;
                GUI.color = oldColor;
                GUI.matrix = oldMatrix;
            }
        }

        void DrawTabs()
        {
            Fill(new Rect(74, 211, 893, 1), Line);
            for (int i = 0; i < Filters.Length; i++)
            {
                if (i == SurveyTab && KZMainlineTheatre.Checklist == null) continue;
                var rect = new Rect(74 + i * 184, 148, i == SurveyTab ? 188 : 118, 61);
                GUI.Label(rect, Filters[i], tab);
                if (category == i) Fill(new Rect(rect.x, 210, rect.width, 5), KZUiTheme.Red);
                if (!GUI.Button(rect, GUIContent.none, GUIStyle.none) || category == i) continue;
                category = i;
                surveyMessage = "";
                page = 0;
                RefreshItems();
                SelectFirstOnPage();
            }
        }

        void DrawCard(int slot)
        {
            int index = page * PageSize + slot;
            var rect = new Rect(72 + slot % 3 * 303, 252 + slot / 3 * 293, 284, 265);
            bool available = index < items.Count;
            bool hovered = available && rect.Contains(Event.current.mousePosition);
            bool selected = index == selection;
            Fill(rect, new Color(.18f, .11f, .08f, available ? .50f : .28f));
            Border(rect, selected ? KZUiTheme.Gold : hovered ? KZUiTheme.Ink : Line, selected ? 2 : 1);
            if (!available) return;

            var item = items[index];
            var preview = new Rect(rect.x + 18, rect.y + 16, rect.width - 36, 181);
            var definition = KZHandInteraction.Current?.catalog?.Find(item.id);
            if (definition != null && definition.frontImage != null)
            {
                var uv = definition.imageIsAtlas ? definition.frontUV : new Rect(0, 0, 1, 1);
                var texture = definition.frontImage;
                var size = new Vector2(texture.width * uv.width, texture.height * uv.height);
                if (size.x > 0 && size.y > 0)
                {
                    size *= Mathf.Min(preview.width / size.x, preview.height / size.y);
                    GUI.DrawTextureWithTexCoords(new Rect(preview.center - size / 2, size), texture, uv);
                }
            }
            else
            {
                string type = item.category == KZItemCategory.Photograph ? "照片" :
                    item.category == KZItemCategory.Key ? "钥匙" :
                    item.category == KZItemCategory.Tool ? "道具" : "证物";
                var mark = new Rect(preview.center.x - 46, preview.center.y - 37, 92, 74);
                Border(mark, Line, 1);
                GUI.Label(mark, type, cardTitle);
            }
            GUI.Label(new Rect(rect.x + 12, rect.yMax - 64, rect.width - 24, 61), item.title, cardTitle);
            var click = Event.current;
            if (hovered && click.type == EventType.MouseDown && click.button == 0)
            {
                bool inspect = click.clickCount == 2 && lastCard == index;
                Select(index);
                lastCard = index;
                click.Use();
                if (inspect) InspectSelection();
            }
        }

        void DrawDetails()
        {
            var item = Selected;
            if (item == null)
            {
                GUI.Label(new Rect(1105, 660, 470, 115), category == 0 ? "背包里还没有物品。" : "这一类还没有物品。", body);
                return;
            }
            Fill(new Rect(1070, 566, 540, 246), new Color(.09f, .055f, .042f, .36f));
            var heading = new Rect(1105, 575, 482, 63);
            var titleContent = new GUIContent(item.title);
            detailTitle.fontSize = 41;
            while (detailTitle.fontSize > 24 && detailTitle.CalcSize(titleContent).x > heading.width) detailTitle.fontSize--;
            GUI.Label(heading, titleContent, detailTitle);
            Fill(new Rect(1105, 643, 478, 1), KZUiTheme.Red);

            var description = new GUIContent(string.IsNullOrWhiteSpace(item.body) ? "鼠标左键双击物品检视。" : item.body);
            var area = new Rect(1110, 667, 473, 125);
            float textWidth = area.width - 20;
            var content = new Rect(0, 0, textWidth, Mathf.Max(area.height, body.CalcHeight(description, textWidth)));
            detailScroll = GUI.BeginScrollView(area, detailScroll, content);
            GUI.Label(content, description, body);
            GUI.EndScrollView();
        }

        void DrawPages()
        {
            if (PageCount <= 1) return;
            GUI.Label(new Rect(469, 854, 110, 49), (page + 1) + " / " + PageCount, cardTitle);
            if (page > 0 && DrawPageButton(new Rect(400, 854, 64, 49), "‹")) page--;
            else if (page + 1 < PageCount && DrawPageButton(new Rect(584, 854, 64, 49), "›")) page++;
            else return;
            SelectFirstOnPage();
        }

        bool DrawPageButton(Rect rect, string label)
        {
            GUI.Label(rect, label, tab);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        bool DrawControl(float x, string key, string label, float keyWidth)
        {
            var rect = new Rect(x, 863, keyWidth, 34);
            Border(rect, GUI.enabled ? KZUiTheme.Ink : Line, 1);
            GUI.Label(rect, key, keyLabel);
            GUI.Label(new Rect(rect.xMax + 16, 851, 82, 57), label, control);
            return key == "Esc" && GUI.Button(new Rect(x, 851, keyWidth + 98, 57), GUIContent.none, GUIStyle.none);
        }
    }
}
