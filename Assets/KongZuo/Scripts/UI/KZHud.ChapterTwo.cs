using UnityEngine;

namespace KongZuo
{
    public sealed partial class KZHud
    {
        static bool ChapterModal => KZChapter02Director.Current!=null &&
            (KZChapter02Director.Current.Paused||KZChapter02Director.Current.EndingVisible);
        void DrawChapterHypothesis(Rect r)
        {
            var director=KZChapter02Director.Current;if(director==null)return;
            string[] choices={"阻拦离开","时间另有安排","无法判断"};
            for(int i=0;i<3;i++)if(Button(new Rect(r.x+i*r.width/3,r.y,r.width/3-5,48),choices[i]))director.SetHypothesis(i);
        }
        const int FireWidth = 96, FireHeight = 256;
        Texture2D fire;
        Color32[] firePixels;
        int fireFrame = -1;

        void DrawEastFire(float w, float h, float seconds)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (fire == null)
            {
                fire = new Texture2D(FireWidth, FireHeight, TextureFormat.RGBA32, false)
                    { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                firePixels = new Color32[FireWidth * FireHeight];
            }
            int frame = Mathf.FloorToInt(seconds * 24f);
            if (frame != fireFrame)
            {
                fireFrame = frame;
                float t = frame / 24f * (reducedMotion ? .45f : 1f);
                for (int y = 0; y < FireHeight; ++y)
                {
                    float v = y / (FireHeight - 1f);
                    float drift = v * 5f - t * 1.8f;
                    float sway = .12f * Mathf.Sin(12f * v - t * 3f);
                    for (int x = 0; x < FireWidth; ++x)
                    {
                        float u = x / (FireWidth - 1f);
                        float warp = Mathf.PerlinNoise(u * 4f + sway, drift + 24f);
                        float curl = Mathf.PerlinNoise(u * 10f + warp * 2f, drift * 1.6f + 35f);
                        float detail = Mathf.PerlinNoise(u * 23f + curl, drift * 3f + 60f);
                        float heat = .96f * u - .92f * v + .85f * (warp - .5f)
                            + .75f * (curl - .5f) + .34f * (detail - .5f) - .13f;
                        float glow = u * u * (1f - v);
                        float alpha = (.32f * glow + .72f * Mathf.SmoothStep(0f, 1f, (heat + .06f) * 5f))
                            * Mathf.Clamp01(u * 5f) * Mathf.Clamp01((1f - v) * 6f);
                        firePixels[y * FireWidth + x] = new Color(1f,
                            Mathf.Clamp(.14f + heat, .14f, .92f), Mathf.Max(.025f, heat - .43f), alpha);
                    }
                }
                fire.SetPixels32(firePixels);
                fire.Apply(false);
            }
            Color saved = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, reducedMotion ? .55f : .9f, seconds / 1.2f));
            float width = Mathf.Min(w * .23f, h * .39f);
            GUI.DrawTexture(new Rect(w - width, 0, width, h), fire);
            GUI.color = saved;
        }

        void DrawChapterOverlay(float w,float h)
        {
            var d=KZChapter02Director.Current;if(d==null)return;
            if(d.EndingVisible)
            {
                KZUiTheme.DrawBackdrop(new Rect(0,0,w,h));
                var style=new GUIStyle(titleStyle){alignment=TextAnchor.MiddleCenter};
                GUI.Label(new Rect(80,h*.40f,w-160,80),d.data.endingLine,style);
                GUI.Label(new Rect(80,h*.57f,w-160,80),d.data.endingTitle,style);return;
            }
            if(!d.IsEcho)return;
            if (d.EastFireTime > 0f) DrawEastFire(w, h, d.EastFireTime);
            if(!string.IsNullOrEmpty(d.Subtitle))
            {
                Rect r=new Rect(w*.5f-490,h-185,980,94);Fill(r,KZUiTheme.Panel);
                GUI.Label(new Rect(r.x+22,r.y+15,r.width-44,r.height-20),d.Subtitle,bodyStyle);
            }
            GUI.Label(new Rect(28,h-72,1000,40),"1992年残响 · 临时人物演出，正式动作与配音待制作 · Esc 暂停／重播退出",smallStyle);
            if(d.Paused)
            {
                KZUiTheme.DrawBackdrop(new Rect(0,0,w,h));
                var area=new Rect(w*.5f-470,90,940,h-180);Sheet(area);
                GUI.Label(new Rect(area.x+30,area.y+30,880,40),d.SkipConfirmation?"确认跳过这段残响？":"残响已暂停 · 字幕回看",titleStyle);
                TextBody(new Rect(area.x+30,area.y+100,880,area.height-230),d.SkipConfirmation?"跳过后将展示关键动作摘要。阅读摘要并返回2004年后，才记录残响完成。":d.Transcript);
                if(Button(new Rect(area.x+30,area.yMax-105,400,55),"继续观看"))d.TogglePause();
                if(Button(new Rect(area.x+460,area.yMax-105,450,55),d.SkipConfirmation?"确认跳过并阅读摘要":"跳过…"))
                {if(d.SkipConfirmation)d.ConfirmSkip();else d.RequestSkip();}
            }
        }
    }
}
