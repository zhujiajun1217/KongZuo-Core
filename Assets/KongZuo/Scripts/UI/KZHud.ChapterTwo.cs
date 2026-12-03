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
                Fill(new Rect(0,0,w,h),new Color(.015f,.018f,.017f,1));
                var style=new GUIStyle(titleStyle){alignment=TextAnchor.MiddleCenter};
                GUI.Label(new Rect(80,h*.40f,w-160,80),d.data.endingLine,style);
                GUI.Label(new Rect(80,h*.57f,w-160,80),d.data.endingTitle,style);return;
            }
            if(!d.IsEcho)return;
            if(!string.IsNullOrEmpty(d.Subtitle))
            {
                Rect r=new Rect(w*.5f-490,h-185,980,94);Fill(r,new Color(.015f,.018f,.017f,.93f));
                GUI.Label(new Rect(r.x+22,r.y+15,r.width-44,r.height-20),d.Subtitle,bodyStyle);
            }
            GUI.Label(new Rect(28,h-72,1000,40),"1992年残响 · 临时人物演出，正式动作与配音待制作 · Esc 暂停／重播退出",smallStyle);
            if(d.Paused)
            {
                Fill(new Rect(0,0,w,h),new Color(.01f,.015f,.012f,.92f));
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
