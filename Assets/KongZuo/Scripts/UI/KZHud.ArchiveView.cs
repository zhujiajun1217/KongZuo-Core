using UnityEngine;

namespace KongZuo
{
    public sealed partial class KZHud
    {
        private GUIStyle bodyStyle, titleStyle, smallStyle, buttonStyle, sectionStyle, explorationSubtitleStyle;
        private static readonly Color Ink = KZUiTheme.Ink;
        private static readonly Color Muted = KZUiTheme.Muted;
        private static readonly Color Red = KZUiTheme.Red;
        private static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t,3); }
        private void PrepareStyles()
        {
            if (bodyStyle == null)
            {
                bodyStyle = new GUIStyle(GUI.skin.label) { font=KZUiTheme.Serif, wordWrap=true, richText=false };
                titleStyle = new GUIStyle(bodyStyle) { fontSize=34 };
                smallStyle = new GUIStyle(bodyStyle) { fontSize=15 };
                sectionStyle = new GUIStyle(bodyStyle) { fontSize=19 };
                buttonStyle = new GUIStyle(GUIStyle.none) { font=KZUiTheme.Serif, fontSize=18, alignment=TextAnchor.MiddleLeft,
                    padding=new RectOffset(12,8,0,0), wordWrap=true, richText=false };
                buttonStyle.normal.textColor=Ink; buttonStyle.hover.textColor=Color.white;
                buttonStyle.active.textColor=Ink; buttonStyle.focused.textColor=Ink;
                bodyStyle.normal.textColor=Ink; titleStyle.normal.textColor=Ink;
                smallStyle.normal.textColor=Muted; sectionStyle.normal.textColor=Ink;
            }
            bodyStyle.fontSize=textSize;
        }
        private static void Fill(Rect r, Color c)
        {
            var old=GUI.color;GUI.color*=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        }
        private void Sheet(Rect r)
        {
            Fill(new Rect(r.x+10,r.y+14,r.width,r.height),new Color(0,0,0,.48f));
            Fill(r,KZUiTheme.Panel);
            Fill(new Rect(r.x,r.y,4,r.height),Red);
            Fill(new Rect(r.x+18,r.y+18,r.width-36,1),new Color(.42f,.39f,.30f,.35f));
            Fill(new Rect(r.x+18,r.yMax-18,r.width-36,1),new Color(.42f,.39f,.30f,.22f));
            Fill(new Rect(r.xMax-28,r.y+24,10,38),new Color(.30f,.12f,.10f,.6f));
        }
        private bool Button(Rect r,string text,bool selected=false)
        {
            bool hovered = GUI.enabled && r.Contains(Event.current.mousePosition);
            Fill(r, selected ? new Color(.28f,.17f,.12f)
                : hovered ? new Color(.23f,.14f,.10f) : new Color(.16f,.10f,.075f));
            if(selected)Fill(new Rect(r.x,r.y,3,r.height),KZUiTheme.Gold);
            return GUI.Button(r,text,buttonStyle);
        }
        private void TextBody(Rect r,string text)
        {
            float h=Mathf.Max(r.height,bodyStyle.CalcHeight(new GUIContent(text??""),r.width-25)+24);
            scroll=GUI.BeginScrollView(r,scroll,new Rect(0,0,r.width-22,h));
            GUI.Label(new Rect(0,0,r.width-30,h),text??"",bodyStyle);
            GUI.EndScrollView();
        }
        void DrawGuide(KZExplorationHints hints,float w,float h)
        {
            if(Event.current.type!=EventType.Repaint||!hints.TryGuide(out var view,out bool inventory))return;
            if (!guideGlow) guideGlow = Resources.Load<Texture2D>("KZGuideGlow");
            if (hints.TryGroundRoute(out var route, out int first, out var camera))
                DrawGroundRoute(route, first, camera, w, h);
            if(inventory)
            {
                Fill(new Rect(44,134,150,34),KZUiTheme.Panel);
                GUI.Label(new Rect(55,136,136,30),"B  打开背包",sectionStyle);
                return;
            }

            DrawGuideMarker(view, w, h);
        }

        private void DrawGuideMarker(Vector3 view, float w, float h)
        {
            if (!guideGlow) guideGlow = Resources.Load<Texture2D>("KZGuideGlow");
            var center=new Vector2(w,h)*.5f;
            var offset=new Vector2((view.x-.5f)*w,(.5f-view.y)*h);
            bool visible=view.z>0&&Mathf.Abs(offset.x)<center.x-40&&Mathf.Abs(offset.y)<center.y-80;
            // Perspective reverses the horizontal projection behind the camera.
            if(view.z<=0)offset=view.x>.5f?Vector2.left:Vector2.right;
            var pos=visible?center+offset+Vector2.up*30:center+offset.normalized*135;
            float angle=visible?45:Mathf.Atan2(offset.y,offset.x)*Mathf.Rad2Deg;
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(pos,Quaternion.Euler(0,0,angle),Vector3.one);
            var gold=new Color(1,.82f,.45f);
            var shadow=new Color(.12f,.06f,.03f,.9f);
            if (guideGlow)
            {
                var tint = GUI.color;
                float radius = visible ? 24f : 19f;
                float pulse = .54f + .14f * Mathf.Sin(Time.unscaledTime * 2.8f);
                GUI.color = tint * new Color(1f, .72f, .36f, pulse);
                GUI.DrawTexture(new Rect(-radius, -radius, 2f * radius, 2f * radius), guideGlow);
                GUI.color = tint;
            }
            if(visible)
            {
                Fill(new Rect(-10,-10,20,20),shadow);
                Fill(new Rect(-8,-8,16,16),gold);
                Fill(new Rect(-5,-5,10,10),shadow);
            }
            else
            {
                for(int sign=-1;sign<=1;sign+=2)
                {
                    GUI.matrix=old*Matrix4x4.TRS(pos,Quaternion.Euler(0,0,angle+sign*40),Vector3.one);
                    Fill(new Rect(-20,-4,23,8),shadow);
                    Fill(new Rect(-18,-2,19,4),gold);
                }
            }
            GUI.matrix=old;
        }

        Texture2D guideGlow;

        void DrawGroundRoute(Vector3[] route, int first, Camera camera, float w, float h)
        {
            var previous = GUI.color;
            if (!guideGlow) return;
            float travelled = 0f;
            var origin = camera.transform.position;
            origin.y = 0f;
            for (int i = first; i < route.Length; i++)
            {
                var endpoint = route[i];
                float length = Vector3.Distance(origin, endpoint);
                int dots = Mathf.CeilToInt(length / .42f);
                for (int dot = 1; dot <= dots; dot++)
                {
                    var point = Vector3.Lerp(origin, endpoint, (float)dot / dots) + Vector3.up * .12f;
                    var view = camera.WorldToViewportPoint(point);
                    if (view.z < .5f || view.x < 0f || view.x > 1f || view.y < 0f || view.y > 1f) continue;
                    if (Physics.Linecast(camera.transform.position, point, out var hit, ~0, QueryTriggerInteraction.Ignore) &&
                        !hit.collider.transform.IsChildOf(camera.transform.root) && Vector3.Distance(hit.point, point) > .2f)
                        continue;
                    float distance = travelled + length * dot / dots;
                    float crest = Mathf.Pow(.5f + .5f * Mathf.Cos(distance * 2.8f - Time.unscaledTime * 3.2f), 3f);
                    float size = Mathf.Clamp((54f + 18f * crest) / view.z, 4f, 22f);
                    GUI.color = previous * new Color(1f, .73f + .18f * crest, .38f, .52f + .45f * crest);
                    GUI.DrawTexture(new Rect(view.x * w - size * .5f, (1f - view.y) * h - size * .3f,
                        size, size * .6f), guideGlow);
                }
                travelled += length;
                origin = endpoint;
            }
            GUI.color = previous;
        }

        private void OnGUI()
        {
            if(CaptureHidden)return;
            if(current!=this||KZTitleTransition.IsPlaying)return;
            PrepareStyles();
            Matrix4x4 previous=GUI.matrix;Color color=GUI.color;bool enabled=GUI.enabled;
            // Scale the whole layout uniformly, including scroll and button hit regions.
            float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f);
            scale=Mathf.Max(.25f,scale);
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            try
            {
                if (PhonePlaying)
                {
                    DrawPhoneCall(w, h);
                    return;
                }
                // Cover baked light, emissive materials and the sky during the swap.
                var story = KZStoryDirector.Current;
                if (story != null && story.AuditoriumDarkness > 0f)
                    Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, story.AuditoriumDarkness));
                if (story && story.EchoReturnBlackout > 0f)
                {
                    Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, story.EchoReturnBlackout));
                    return;
                }
                if (story && story.PlayingMemory)
                {
                    if (CanShowStoryLine) DrawStoryLine(w, h);
                    return;
                }
                var chapter = KZChapter02Director.Current;
                if (chapter && (chapter.IsEcho || chapter.EndingVisible))
                {
                    DrawChapterOverlay(w,h);
                    if (chapter.EchoBlackout > 0f && !chapter.Paused)
                        Fill(new Rect(0,0,w,h),new Color(0,0,0,chapter.EchoBlackout));
                    return;
                }
                var held = heldReading && IsHeldReading ? KZHandInteraction.Current : null;
                if (held != null && held.SceneInspection)
                {
                    DrawInspectionDetails(held, w, h, scale);
                    if (CanShowStoryLine) DrawStoryLine(w, h);
                    DrawInspectionControls(w, h);
                    return;
                }
                bool speaking = CanShowStoryLine;
                bool exploring = CanShowExplorationSubtitle;
                bool tooFar = distantPickup && !IsModal && !KZInventoryUI.IsOpen;
                bool showHints = !speaking && !exploring && !tooFar && !DetailSubtitleVisible;
                if(visibility<.05f && !KZHandInteraction.BlocksWorld && !KZInventoryUI.IsOpen && !ChapterModal)
                {
                    Fill(new Rect(28,26,3,70),Red);
                    GUI.Label(new Rect(45,24,560,28),chapterName,sectionStyle);
                    var exploration=KZExplorationHints.Current;
                    bool surveyGuide = showHints && DrawSurveyGuide(w, h);
                    if(showHints&&exploration!=null&&exploration.Opacity>0&&!string.IsNullOrEmpty(exploration.Text))
                    {
                        GUI.color=new Color(1,1,1,exploration.Opacity);
                        if (!surveyGuide) DrawGuide(exploration,w,h);
                        GUI.Label(new Rect(45,55,620,75),"提示  ·  "+exploration.Text,sectionStyle);
                        GUI.color=color;
                    }
                    if(showHints&&hintVisibility>0)
                    {
                        GUI.color=new Color(1,1,1,hintVisibility);
                        var hintRect=new Rect(w*.5f-230,h-130,460,42);
                        Fill(hintRect,KZUiTheme.Panel);
                        GUI.Label(new Rect(hintRect.x+18,hintRect.y+9,430,30),hint,sectionStyle);
                        GUI.color=color;
                    }
                    GUI.Label(new Rect(w*.5f-7,h*.5f-13,20,25),"·",sectionStyle);
                    string photoControl = KZChapter02Director.Current != null ? "F 翻面 / 记录门锁" : "F 照片对位";
                    if (showHints) GUI.Label(new Rect(30,h-32,w-60,24),"WASD 移动   ·   E 调查   ·   "+photoControl+"   ·   长按 B 背包   ·   Tab 调查笔记",smallStyle);
                }
                if(visibility>0)
                {
                    float a=Ease(visibility);
                    bool holding=IsHeldReading;
                    if(holding)
                        Fill(new Rect(w*.51f,0,w*.49f,h),new Color(.08f,.04f,.025f,a*.30f));
                    else
                        KZUiTheme.DrawBackdrop(new Rect(0,0,w,h),a);
                    GUI.color=new Color(1,1,1,a);
                    GUI.enabled=enabled&&!closing&&visibility>.55f;
                    float rw=holding?Mathf.Min(660,w*.46f):Mathf.Min(1120,w-80),rh=Mathf.Min(710,h-100);
                    float left=holding?w-rw-30:Mathf.Min(w*.09f,(w-rw)*.5f);
                    Rect area=new Rect(left,(h-rh)*.5f+(reducedMotion?0:(1-a)*22),rw,rh);
                    Sheet(area);
                    GUI.Label(new Rect(area.x+34,area.y+28,650,24),"长明戏楼  /  调查档案",smallStyle);
                    GUI.Label(new Rect(area.x+34,area.y+61,rw-230,44),renderDocument?"资料检阅":renderRelic?"遗物核对":"林砚的调查笔记",titleStyle);
                    if(Button(new Rect(area.xMax-154,area.y+35,118,38),"收起  ×")) RequestClose();
                    Fill(new Rect(area.x+32,area.y+116,rw-64,1),new Color(.48f,.42f,.31f,.35f));
                    if(renderDocument) DrawDocument(area);
                    else if(renderRelic) DrawRelic(area);
                    else DrawJournal(area);
                    GUI.Label(new Rect(area.x+34,area.yMax-48,rw-50,25),holding?"右键拖动检视 · R 复位":"滚轮翻阅 · E / Esc 收起"+(!renderDocument&&!renderRelic?" · Tab 返回现场":""),smallStyle);
                    if(!holding&&Button(new Rect(area.xMax-254,area.yMax-58,108,30),textSize>=23?"标准字号":"大字阅读"))
                    {textSize=textSize>=23?19:24;PlayerPrefs.SetInt("KongZuo.UI.TextSize",textSize);}
                    if(!holding&&Button(new Rect(area.xMax-136,area.yMax-58,104,30),reducedMotion?"弱动效":"标准动效"))
                    {reducedMotion=!reducedMotion;PlayerPrefs.SetInt("KongZuo.UI.ReducedMotion",reducedMotion?1:0);}
                    GUI.color=color;GUI.enabled=enabled;
                }
                // Inventory documents keep the archive beside their inspection hotspots.
                if (held != null)
                    DrawInspectionDetails(held, w, h, scale);
                if (speaking) DrawStoryLine(w,h);
                else if (exploring) DrawExplorationSubtitle(w,h);
                else if (tooFar) DrawSubtitle(new Rect(0, h - 112, w, 48), storyLines[6], 1f);
                if(showHints && Time.unscaledTime<toastUntil&&!string.IsNullOrEmpty(toast))
                {
                    float a=Mathf.Min(Mathf.Clamp01((Time.unscaledTime-toastStart)/.18f),Mathf.Clamp01((toastUntil-Time.unscaledTime)/.35f));
                    GUI.color=new Color(1,1,1,a);
                    Rect r=new Rect(w*.5f-420,h-90+(reducedMotion?0:(1-a)*8),840,48);
                    Fill(r,KZUiTheme.Panel);
                    Fill(new Rect(r.x,r.y,3,r.height),Red);
                    GUI.Label(new Rect(r.x+18,r.y+8,r.width-36,r.height-10),toast,sectionStyle);
                }
                if (held) DrawInspectionControls(w, h);
            }
            finally {GUI.matrix=previous;GUI.color=color;GUI.enabled=enabled;}
        }
        private void DrawInspectionControls(float width, float height)
        {
            if (closing || pageTitle == null || KZPauseMenu.BlocksInput) return;
            DrawSubtitle(new Rect(0f, height - 46f, width, 36f), "F 翻面  ·  E / Esc 退出", Ease(visibility));
        }

        private bool DrawSurveyGuide(float w, float h)
        {
            var checklist = KZMainlineTheatre.Checklist;
            var camera = KZHandInteraction.Current ? KZHandInteraction.Current.view : null;
            if (Event.current.type != EventType.Repaint || !camera || checklist == null ||
                !checklist.TryGuideTarget(out var item, out var point)) return false;
            DrawGuideMarker(camera.WorldToViewportPoint(point), w, h);
            GUI.Label(new Rect(45, 85, 620, 29), "清点 · " + KZAssetChecklist.Name(item) + " / " +
                KZAssetChecklist.Location(item), sectionStyle);
            return true;
        }

        private bool CanShowExplorationSubtitle => !string.IsNullOrEmpty(explorationSubtitle) &&
            Time.unscaledTime < explorationSubtitleUntil && !IsModal && !KZInventoryUI.IsOpen;

        private void DrawExplorationSubtitle(float width,float height)
        {
            float alpha = Mathf.Clamp01((explorationSubtitleUntil - Time.unscaledTime) / .3f);
            DrawSubtitle(new Rect(width * .17f, height - 112f, width * .66f, 48f), explorationSubtitle, alpha);
        }

        private void DrawSubtitle(Rect rect, string line, float alpha)
        {
            Color old=GUI.color;
            GUI.color=new Color(1,1,1,alpha);
            explorationSubtitleStyle ??= new GUIStyle(sectionStyle){alignment=TextAnchor.MiddleCenter,fontSize=23};
            explorationSubtitleStyle.normal.textColor=Color.black;
            GUI.Label(new Rect(rect.x+1,rect.y+2,rect.width,rect.height),line,explorationSubtitleStyle);
            explorationSubtitleStyle.normal.textColor=KZUiTheme.Ink;
            GUI.Label(rect,line,explorationSubtitleStyle);
            GUI.color=old;
        }

        private void RequestClose()
        {
            if(renderDocument)ClosePage();
            else {relicSolved=null;BeginClose();}
        }
        private void DrawDocument(Rect area)
        {
            float a=reducedMotion?1:Ease(contentAge/.24f);
            Color old=GUI.color;GUI.color*=new Color(1,1,1,a);
            GUI.Label(new Rect(area.x+38,area.y+140,area.width-76,64),renderedTitle,titleStyle);
            if (!heldReading && pageEvidence != null && pageEvidence.frontImage != null)
            {
                bool paired = pageEvidence.backImage != null;
                var print = paired && showReverse ? pageEvidence.backImage : pageEvidence.frontImage;
                float split = area.width * .57f;
                var paper = new Rect(area.x+38, area.y+201, split-56, area.height-282);
                GUI.DrawTexture(paper, print, ScaleMode.ScaleToFit);
                if (paired && Button(new Rect(area.xMax-158, area.y+143, 120, 36), showReverse ? "查看正面" : "查看背面"))
                    showReverse = !showReverse;
                TextBody(new Rect(area.x+split+10, paper.y, area.width-split-48, paper.height), renderedBody);
                GUI.color=old;
                return;
            }
            var item=IsHeldReading?KZHandInteraction.Current.ActiveDefinition:null;
            string displayed=item!=null && !KZHandInteraction.Current.PresentingWorksheet ? item.frontText : renderedBody;
            if(item!=null&&KZHandInteraction.Current.ShowingBack&&!string.IsNullOrWhiteSpace(item.backText))displayed=item.backText;
            bool showBackImage = item != null && KZHandInteraction.Current.ShowingBack && item.backImage;
            Texture2D image = item == null ? null : showBackImage ? item.backImage : item.frontImage;
            float imageHeight=image!=null?Mathf.Min(180,area.height*.25f):0;
            if(image!=null)
            {
                var imageRect=new Rect(area.x+38,area.y+205,area.width-76,imageHeight);
                if(item.imageIsAtlas)
                {
                    Rect uv = showBackImage ? item.backUV : item.frontUV;
                    Vector2 size=new Vector2(image.width*uv.width,image.height*uv.height);
                    if(size.x>0&&size.y>0)
                    {
                        size*=Mathf.Min(imageRect.width/size.x,imageRect.height/size.y);
                        GUI.DrawTextureWithTexCoords(new Rect(imageRect.center-size/2,size),image,uv);
                    }
                }
                else GUI.DrawTexture(imageRect,image,ScaleMode.ScaleToFit);
            }
            float controls=item!=null&&item.explicitRead?94:0;
            TextBody(new Rect(area.x+38,area.y+211+imageHeight,area.width-76,area.height-291-imageHeight-controls),displayed);
            if(controls>0)
            {
                bool back=KZHandInteraction.Current.ShowingBack;
                bool hasBack=!string.IsNullOrWhiteSpace(item.backText);
                string status=back
                    ?(hasBack?"背面内容已自动记录 · F 翻回正面":"背面没有额外内容，正面内容已记录。")
                    :(hasBack?"正面内容已自动记录 · F 翻面可查看背面":"正面内容已自动记录。");
                GUI.Label(new Rect(area.x+38,area.yMax-166,area.width-76,38),status,smallStyle);
            }
            GUI.color=old;
        }
        private void DrawJournal(Rect area)
        {
            float x=area.x+34,y=area.y+140,nav=218;
            if(Button(new Rect(x,y,nav,48),"证据摘要",journalTab==0)){journalTab=0;SwitchContent();}
            if(Button(new Rect(x,y+58,nav,48),"已读资料  /  "+Files.Count,journalTab==1)){journalTab=1;SwitchContent();}
            if(Button(new Rect(x,y+116,nav,48),"当前目标与提示",journalTab==2)){journalTab=2;SwitchContent();}
            Fill(new Rect(x+nav+23,y,1,area.height-220),new Color(.35f,.32f,.25f,.3f));
            Rect content=new Rect(x+nav+47,y,area.width-nav-116,area.height-220);
            if(journalTab==1)
            {
                float lw=Mathf.Min(225,content.width*.34f);
                listScroll=GUI.BeginScrollView(new Rect(content.x,content.y,lw,content.height),listScroll,
                    new Rect(0,0,lw-20,Mathf.Max(content.height,Files.Count*62)));
                for(int i=0;i<Files.Count;i++)
                    if(Button(new Rect(0,i*62,lw-23,54),Files[i].title,selectedFile==i)){selectedFile=i;SwitchContent();}
                GUI.EndScrollView();
                Rect read=new Rect(content.x+lw+22,content.y,content.width-lw-22,content.height);
                float alpha=reducedMotion?1:Ease(contentAge/.22f);
                var old=GUI.color;GUI.color*=new Color(1,1,1,alpha);
                if(Files.Count==0)GUI.Label(read,"还没有读过的文件。\n在现场查看资料后，可以回到这里重读。",bodyStyle);
                else
                {
                    selectedFile=Mathf.Clamp(selectedFile,0,Files.Count-1);
                    GUI.Label(new Rect(read.x,read.y,read.width,66),Files[selectedFile].title,sectionStyle);
                    TextBody(new Rect(read.x,read.y+72,read.width,read.height-72),Files[selectedFile].body);
                }
                GUI.color=old;
            }
            else if(journalTab==2)
            {
                GUI.Label(new Rect(content.x,content.y,content.width,30),"当前目标",sectionStyle);
                GUI.Label(new Rect(content.x,content.y+52,content.width,100),Objective,bodyStyle);
                if(Button(new Rect(content.x,content.y+168,230,44),showLocationHint?"收起位置提示":"需要一点提示？")){showLocationHint=!showLocationHint;SwitchContent();}
                if(showLocationHint)
                {
                    var old=GUI.color;GUI.color*=new Color(1,1,1,reducedMotion?1:Ease(contentAge/.25f));
                    TextBody(new Rect(content.x,content.y+240,content.width,content.height-240),LocationHint());GUI.color=old;
                }
            }
            else
            {
                var old = GUI.color;
                GUI.color *= new Color(1, 1, 1, reducedMotion ? 1 : Ease(contentAge / .22f));
                TextBody(new Rect(content.x,content.y,content.width,content.height-(KZChapter02Director.Current!=null?70:0)), CollectedClues());
                if(KZChapter02Director.Current!=null)DrawChapterHypothesis(new Rect(content.x,content.yMax-60,content.width,52));
                GUI.color = old;
            }
        }
        private void DrawRelic(Rect area)
        {
            float x=area.x+38,y=area.y+145;
            GUI.Label(new Rect(x,y,area.width-76,54),"七号座上留下的，究竟是什么？",bodyStyle);
            string[] names={"钥匙串","旧工牌","铜哨"};
            for(int i=0;i<3;i++)
                if(Button(new Rect(x,y+80+i*60,area.width-76,48),(i+1)+".  "+names[i]+(relicChoice==i+1?"    / 已选":""),relicChoice==i+1))relicChoice=i+1;
            GUI.Label(new Rect(x,y+279,area.width-76,82),relicFeedback,bodyStyle);
            if(Button(new Rect(x,y+374,225,44),"提交核对  /  Enter"))SubmitRelic();
            GUI.Label(new Rect(x+250,y+383,area.width-360,50),"数字 1 / 2 / 3 也可选择",smallStyle);
        }
    }
}
