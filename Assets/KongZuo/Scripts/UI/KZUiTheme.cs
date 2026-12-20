using UnityEngine;

namespace KongZuo
{
    internal static class KZUiTheme
    {
        public static readonly Color Ink = new Color(.87f, .81f, .71f);
        public static readonly Color Muted = new Color(.70f, .62f, .53f);
        public static readonly Color Red = new Color(.58f, .26f, .19f);
        public static readonly Color Gold = new Color(.80f, .65f, .46f);
        public static readonly Color Panel = new Color(.12f, .075f, .055f, .96f);
        static Font serif;
        static bool fontsChecked;
        static Texture2D background;

        public static Font Serif
        {
            get
            {
                if (fontsChecked) return serif;
                fontsChecked = true;
                var installed = Font.GetOSInstalledFontNames();
                foreach (string name in new[] { "SimSun", "Songti SC", "Noto Serif CJK SC" })
                {
                    if (System.Array.IndexOf(installed, name) < 0) continue;
                    serif = Font.CreateDynamicFontFromOSFont(name, 28);
                    break;
                }
                return serif;
            }
        }

        public static void DrawBackdrop(Rect area, float opacity = 1f)
        {
            if (background == null) background = Resources.Load<Texture2D>("KZInventory/PerformerBackground");
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, opacity);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            if (background != null)
            {
                GUI.color = new Color(1, 1, 1, opacity);
                GUI.DrawTexture(area, background, ScaleMode.ScaleToFit);
            }
            GUI.color = old;
        }
    }
}
