using System;
using UnityEngine;

namespace KongZuo
{
    [DefaultExecutionOrder(-120)]
    public sealed class KZInventoryUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        float heldTime;
        bool keyLatched;
        CursorLockMode oldLock;
        bool oldVisible;
        int category;
        Vector2 scroll;
        GUIStyle title,body,button;
        public void Open()
        {
            if(IsOpen||KZHandInteraction.BlocksWorld||KZHud.IsModal||KZPhotoAlignmentPuzzle.IsAnyActive)return;
            if(KZStoryDirector.Current!=null&&KZStoryDirector.Current.IsBusy)return;
            if(KZChapter02Director.Current!=null&&(KZChapter02Director.Current.IsBusy||KZChapter02Director.Current.EndingVisible))return;
            oldLock=Cursor.lockState;oldVisible=Cursor.visible;
            IsOpen=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;scroll=Vector2.zero;
        }
        public void Close()
        {
            if(!IsOpen)return;
            IsOpen=false;Cursor.lockState=Application.isFocused?oldLock:CursorLockMode.None;
            Cursor.visible=Application.isFocused?oldVisible:true;
            heldTime=0;keyLatched=true;
        }
        void Update()
        {
            if (KZPauseMenu.BlocksInput) return;
            if(IsOpen){if(KZInput.ConsumeEscape())Close();return;}
            if(!KZInput.BagHeld()){heldTime=0;keyLatched=false;return;}
            if(keyLatched||KZHud.IsModal||KZHandInteraction.BlocksWorld||KZPhotoAlignmentPuzzle.IsAnyActive)return;
            heldTime+=Time.unscaledDeltaTime;
            if(heldTime>=.45f){keyLatched=true;Open();}
        }
        void OnDisable(){Close();IsOpen=false;}
        void OnApplicationFocus(bool focus){if(!focus)Close();}
        void Styles()
        {
            if(title!=null)return;
            title=new GUIStyle(GUI.skin.label){fontSize=29,fontStyle=FontStyle.Bold,wordWrap=true};title.normal.textColor=new Color(.86f,.76f,.57f);
            body=new GUIStyle(GUI.skin.label){fontSize=19,wordWrap=true};body.normal.textColor=new Color(.83f,.81f,.74f);
            button=new GUIStyle(GUI.skin.button){fontSize=19,wordWrap=true,padding=new RectOffset(16,16,12,12)};
        }
        void OnGUI()
        {
            if(!IsOpen)return;Styles();
            var old=GUI.matrix;float scale=Mathf.Max(.4f,Mathf.Min(Screen.width/1280f,Screen.height/800f));
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            var color=GUI.color;GUI.color=new Color(.025f,.03f,.025f,.96f);GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);GUI.color=color;
            GUILayout.BeginArea(new Rect(70,50,w-140,h-100));
            GUILayout.Label("林砚的随身背包",title);
            GUILayout.Label("已收纳物品跨章节保存。重新取出仅回顾资料，不重复触发剧情。",body);GUILayout.Space(20);
            string[] filters={"全部","剧情证物","照片","钥匙","工具"};
            category=GUILayout.Toolbar(category,filters,button);GUILayout.Space(18);
            scroll=GUILayout.BeginScrollView(scroll);
            int count=0;KZInventoryRecord selected=null;
            foreach(var item in KZGameSession.EnsureExists().Inventory)
            {
                if(category>0&&(int)item.category!=category-1)continue;
                count++;
                if(GUILayout.Button(item.title+"  ·  已收纳\n来源："+item.sourceScene+"    [取出检视]",button))selected=item;
                GUILayout.Space(10);
            }
            if(count==0)GUILayout.Label("这里还没有物品。可收集的证物在阅读后自动收入背包；登记簿等固定资料会放回原位。",body);
            GUILayout.EndScrollView();
            if(GUILayout.Button("Esc  合上背包",button))Close();
            GUILayout.EndArea();GUI.matrix=old;
            if(selected!=null){Close();KZHandInteraction.Current?.InspectSaved(selected);}
        }
    }
}
