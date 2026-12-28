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
        void DrawChapterOverlay(float w,float h)
        {
            var d=KZChapter02Director.Current;if(d==null)return;
            if(d.EndingVisible)
            {
                KZUiTheme.DrawBackdrop(new Rect(0,0,w,h));
                var style=new GUIStyle(titleStyle){alignment=TextAnchor.MiddleCenter};
                GUI.Label(new Rect(80,h*.40f,w-160,80),d.data.endingLine,style);
                GUI.Label(new Rect(80,h*.57f,w-160,80),d.data.endingTitle,style);
                if (CanShowStoryLine) DrawStoryLine(w, h);
                return;
            }
            if(!d.IsEcho)return;
            if (CanShowStoryLine) DrawStoryLine(w, h);
            else if (!d.Paused && !string.IsNullOrWhiteSpace(d.Subtitle))
                DrawSubtitle(new Rect(w * .07f, h - 126, w * .86f, 68), d.Subtitle, 1f);
            if(d.Paused)
            {
                KZUiTheme.DrawBackdrop(new Rect(0,0,w,h));
                var area=new Rect(w*.5f-470,90,940,h-180);Sheet(area);
                GUI.Label(new Rect(area.x+30,area.y+30,880,40),d.SkipConfirmation?"确认跳过这段残响？":"残响已暂停 · 字幕回看",titleStyle);
                TextBody(new Rect(area.x+30,area.y+100,880,area.height-230),d.SkipConfirmation?"跳过残响，返回2004年并记录调查进度。":d.Transcript);
                if(Button(new Rect(area.x+30,area.yMax-105,400,55),"继续观看"))d.TogglePause();
                if(Button(new Rect(area.x+460,area.yMax-105,450,55),d.SkipConfirmation?"确认跳过":"跳过…"))
                {if(d.SkipConfirmation)d.ConfirmSkip();else d.RequestSkip();}
            }
        }
    }
}
