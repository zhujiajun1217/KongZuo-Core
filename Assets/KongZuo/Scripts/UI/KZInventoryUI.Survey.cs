using UnityEngine;

namespace KongZuo
{
    public sealed partial class KZInventoryUI
    {
        const int SurveyTab = 3;
        string surveyMessage = "";

        void DrawSurvey(KZAssetChecklist checklist)
        {
            var session = KZGameSession.EnsureExists();
            int completed = 0;
            for (int i = 0; i < KZAssetChecklist.Names.Length; i++)
                if (KZAssetChecklist.IsComplete(session, (KZChecklistItem)i)) completed++;

            GUI.Label(new Rect(74, 233, 510, 62), "拆除前资产清点表", detailTitle);
            GUI.Label(new Rect(842, 246, 145, 40), $"{completed} / 6 项", control);
            DrawSurveyColumn(session, checklist, new Rect(74, 315, 445, 479), false);
            DrawSurveyColumn(session, checklist, new Rect(546, 315, 445, 479), true);
            GUI.Label(new Rect(78, 824, 1100, 60), string.IsNullOrEmpty(surveyMessage)
                ? "单击未清点项目，返回现场查看引导标记。" : surveyMessage, body);
        }

        void DrawSurveyColumn(KZGameSession session, KZAssetChecklist checklist, Rect rect, bool complete)
        {
            Fill(rect, new Color(.12f, .07f, .05f, .88f));
            Border(rect, Line, 1);
            GUI.Label(new Rect(rect.x + 22, rect.y + 10, rect.width - 44, 51),
                complete ? "已清点" : "未清点", detailTitle);
            Fill(new Rect(rect.x + 22, rect.y + 64, rect.width - 44, 1), KZUiTheme.Red);
            int row = 0;
            for (int i = 0; i < KZAssetChecklist.Names.Length; i++)
            {
                var item = (KZChecklistItem)i;
                if (KZAssetChecklist.IsComplete(session, item) != complete) continue;
                var area = new Rect(rect.x + 19, rect.y + 76 + row * 62, rect.width - 38, 55);
                row++;
                bool hover = !complete && area.Contains(Event.current.mousePosition);
                Fill(area, hover ? new Color(.29f, .18f, .12f, .9f) : new Color(.19f, .11f, .074f, .64f));
                var box = new Rect(area.x + 11, area.y + 15, 24, 24);
                Border(box, complete ? KZUiTheme.Gold : Line, 1);
                if (complete) Fill(new Rect(box.x + 6, box.y + 6, 12, 12), KZUiTheme.Gold);
                GUI.Label(new Rect(area.x + 48, area.y, area.width - 48, area.height), KZAssetChecklist.Name(item), control);
                if (item == KZChecklistItem.Photos)
                    GUI.Label(new Rect(area.xMax - 82, area.y, 76, area.height),
                        $"{KZAssetChecklist.PhotoCount(session)} / 2", keyLabel);
                var click = Event.current;
                if (hover && click.type == EventType.MouseDown && click.button == 0)
                {
                    click.Use();
                    if (checklist.Track(item)) Close();
                    else surveyMessage = item switch
                    {
                        KZChecklistItem.Photos => "两张旧照片随第一章调查收入背包。",
                        KZChecklistItem.Costumes when !KZAssetChecklist.CostumeRoomAccessible(session) =>
                            "戏服挂在服装间。后台开放后可以前往清点。",
                        _ => "目前无法定位 · " + KZAssetChecklist.Location(item)
                    };
                }
            }
            if (row == 0)
                GUI.Label(new Rect(rect.x + 23, rect.y + 87, rect.width - 46, 54),
                    complete ? "还没有已清点项目。" : "清点完成。", body);
        }
    }
}
