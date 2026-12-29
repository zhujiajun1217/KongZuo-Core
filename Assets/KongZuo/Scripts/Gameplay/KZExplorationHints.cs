using System;
using UnityEngine;

namespace KongZuo
{
    public readonly struct KZHintStep
    {
        public readonly string Id, Text;
        public readonly float Delay;
        public KZHintStep(string id, float delay, string text) { Id=id;Delay=delay;Text=text; }
    }

    // Timers follow the next unresolved task, not arbitrary clicks or unrelated flags.
    public sealed class KZHintTimer
    {
        public KZHintStep Step { get; private set; }
        public float Elapsed { get; private set; }
        public string Text => !string.IsNullOrEmpty(Step.Id) && Elapsed>=Step.Delay ? Step.Text : "";
        public void Advance(KZHintStep step,float seconds,bool exploring)
        {
            if(Step.Id!=step.Id){Step=step;Elapsed=0;}
            else Step=step;
            if(exploring&&!string.IsNullOrEmpty(step.Id))Elapsed+=Mathf.Max(0,seconds);
        }
    }

    public static class KZExplorationHintRules
    {
        public static KZHintStep Resolve(string scene, Func<string,bool> has,bool inFoyer=false)
        {
            KZHintStep H(string id,float delay,string text)=>new KZHintStep(id,delay,text);
            if(scene==KZSceneNames.Prologue)
            {
                if(!has(KZFlags.Worksheet))return default;
                if(!has(KZFlags.Phone))return H("p.phone",15,has(KZFlags.Door)?"接听前厅办公室里响起的电话。":"推开正门，接听前厅办公室里响起的电话。");
                if(!has(KZFlags.Seat))return H("p.seat",0,"到观众厅探索");
                if(!has(KZFlags.Register))return H("p.register",60,"去售票口核对1992年的座位登记表。");
                if(!has(KZFlags.AnomalyStarted))
                    return has(KZFlags.AudienceLeft)||inFoyer
                        ?H("p.return",30,"从前厅重新进入观众厅，留意第一排。")
                        :H("p.foyer",30,"先回前厅看看。");
                if(!has(KZFlags.AnomalyResolved))return H("p.approach",20,"走到舞台前，靠近第一排的人影。");
                if(!has(KZFlags.Program))return H("p.program",20,"走近第一排七座，按 E 检阅椅面上的纸条。");
                return default;
            }
            if(scene==KZSceneNames.ChapterOne)
            {
                if(!has(KZFlags.PhotoAligned) && !has(KZFlags.Ritual))return H("c1.ritual",120,"到前厅查看《留座戏》宣传册。");
                if(!has(KZFlags.PhotoAligned) && !has(KZFlags.Photo))return H("c1.photo",20,"查看前厅的旧照片，留意照片正反面。");
                if(!has(KZFlags.PhotoAligned) && !has(KZFlags.Ticket))return H("c1.ticket",30,"到售票口查看同一晚留下的旧票根。");
                if(!has(KZFlags.StagePhoto) && !has(KZFlags.PhotoAligned))return H("c1.stagephoto",20,"查看前厅长桌上的观众厅照片。");
                if(!has(KZFlags.PhotoAligned))return H("c1.align",30,"回到观众厅，按 F 将旧照片与舞台对位。");
                if(!has(KZFlags.WorkRecord))return H("c1.record",0,"查看前厅的场务物品记录，和旧照片核对。");
                if(!has(KZFlags.RelicIdentified))return H("c1.relic",0,"查看七号座遗物推理记录，核对照片与场务记录。");
                if(!has(KZFlags.EchoFinished))return H("c1.echo",30,"回到第一排七座，再次查看椅面。");
                return H("c1.backstage",30,"沿舞台侧边通路到左侧木梯，查看后台工作门。");
            }
            if(scene!=KZSceneNames.ChapterTwo||!KZChapter02Progress.HasChapterOneEvidence(has)||has(KZChapter02Flags.Done))return default;
            if(!has(KZChapter02Flags.Key))return H("c2.key",90,"查看舞台右侧通道的维修工具箱。");
            if(!has(KZChapter02Flags.Open))return H("c2.open",30,"带上维修钥匙，返回左侧台口的后台工作门。");
            if(!has(KZChapter02Flags.Identity))return H("c2.portrait",90,"查看化妆间桌上的旧剧照，核对人物身份。");
            if(!has(KZChapter02Flags.Friend))return H("c2.friend",45,"查看化妆间桌上的生活合照。");
            if(!has(KZChapter02Flags.Program))
            {
                if(!has(KZChapter02Flags.Drawer))return H("c2.drawer",60,"查看化妆台右侧抽屉。");
                if(!has(KZChapter02Flags.Side("hint",true))&&!has(KZChapter02Flags.Cache))return H("c2.note",20,"查看抽屉便签的背面，留意镜背的说明。");
                if(!has(KZChapter02Flags.Mirror) && !has(KZChapter02Flags.Latch))return H("c2.mirror",45,"先调查化妆台上的破镜。");
                if(!has(KZChapter02Flags.Latch))return H("c2.latch",45,"检查镜子右侧的铜扣。");
                if(!has(KZChapter02Flags.Cache))return H("c2.cache",20,"铜扣已拨开，拉开镜后的木质背板。");
                return H("c2.program",20,"查看镜后滑匣里的旧节目册。");
            }
            if(!has(KZChapter02Flags.Compartment))return H("c2.compartment",45,"从背包取出节目册，翻到封底检查夹层。");
            if(!has(KZChapter02Flags.Voucher))return H("c2.voucher",30,"在背包里阅读购票凭证。");
            if(!has(KZChapter02Flags.Letter))return H("c2.letter",30,"在背包里阅读未寄出的信。");
            if(!has(KZChapter02Flags.Argument))return H("c2.thread",45,"查看化妆台桌面的旧红线。");
            if(!has(KZChapter02Flags.Xu))return H("c2.xu",90,"到服装间查看许承山工作服内袋的纸条。");
            if(!has(KZChapter02Flags.Linked))return H("c2.label",60,"查看服装间旧戏箱的钥匙登记标签。");
            if(!has(KZChapter02Flags.East))return H("c2.east",60,"沿后台通廊前往东侧工作门，查看门锁。");
            if(!has(KZChapter02Flags.Lock))return H("c2.lock",20,"回到2004年后，再次查看门锁和旧划痕。");
            if(!has(KZChapter02Flags.Photo))return H("c2.photo",30,"对准门锁与划痕，按 F 拍照记录。");
            return H("c2.finish",20,"再次查看门锁，整理这次调查的记录。");
        }
    }

    [DefaultExecutionOrder(100)]
    public sealed class KZExplorationHints : MonoBehaviour
    {
        public static KZExplorationHints Current { get; private set; }
        public readonly KZHintTimer Timer=new KZHintTimer();
        public string Text=>Timer.Text;
        public float Opacity { get; private set; }
        bool phonePickedUp;
        void Awake(){Current=this;}
        void OnDestroy(){if(Current==this){Current=null;KZAudioFeedback.SetPhoneRinging(false);}}
        public void PhonePickedUp(){phonePickedUp=true;KZAudioFeedback.SetPhoneRinging(false);}
        public void RefreshPhone()
        {
            var story=KZStoryDirector.Current;
            var session=KZGameSession.Instance;
            bool ring=story&&story.isPrologue&&session&&session.HasFlag(KZFlags.Worksheet)&&!session.HasFlag(KZFlags.Phone)&&!phonePickedUp;
            KZAudioFeedback.SetPhoneRinging(ring);
        }
        BoxCollider audience;
        Camera guideCamera;
        KZInteractable target;
        string targetStep;
        bool exploring;

        void Start()
        {
            if(gameObject.scene.name!=KZSceneNames.Prologue)return;
            foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var trigger in root.GetComponentsInChildren<KZStoryTrigger>(true))
            {
                if(trigger.zone==KZZone.Audience)audience=trigger.GetComponent<BoxCollider>();
            }
        }

        bool InFoyer()
        {
            var story=KZStoryDirector.Current;
            if(!audience||!story||!story.player)return false;
            var point=audience.transform.InverseTransformPoint(story.player.transform.position)-audience.center;
            return point.z < -audience.size.z*.5f+.25f;
        }

        bool ShowEntranceGuide(string step, KZFirstPersonPlayer player, KZGameSession session)
        {
            if (!audience || !player) return false;
            // A completed first visit stays complete even when the player steps back out.
            if (step != "p.return" && session.HasFlag(KZFlags.AudienceVisited)) return false;
            var entrance = audience.transform.TransformPoint(audience.center + Vector3.back * (audience.size.z * .5f));
            var inward = audience.transform.forward;
            var capsule = player.GetComponent<CharacterController>();
            var position = player.transform.position;
            if (capsule && capsule.enabled)
            {
                var bounds = capsule.bounds;
                position = bounds.center;
                // The audience trigger fires when the leading edge of the player crosses the plane.
                float radius = Mathf.Abs(inward.x)*bounds.extents.x + Mathf.Abs(inward.y)*bounds.extents.y +
                    Mathf.Abs(inward.z)*bounds.extents.z;
                return Vector3.Dot(position - entrance, inward) + radius < 0f;
            }
            return Vector3.Dot(position - entrance, inward) < 0f;
        }

        KZInteractable FindTarget(string step)
        {
            KZActionKind action;
            switch(step)
            {
                case "p.door": return KZMainlineTheatre.Entrance;
                case "p.phone": action=KZActionKind.Phone;break;
                case "c1.echo": action=KZActionKind.Seat07;break;
                case "p.register": action=KZActionKind.Register;break;
                case "p.program": action=KZActionKind.Program;break;
                case "c1.ritual": action=KZActionKind.Ritual;break;
                case "c1.photo": action=KZActionKind.OldPhoto;break;
                case "c1.stagephoto": return KZStoryDirector.Current?.StagePhotoInteraction;
                case "c1.ticket": action=KZActionKind.Ticket;break;
                case "c1.record": action=KZActionKind.WorkRecord;break;
                case "c1.relic": action=KZActionKind.RelicDecision;break;
                case "c1.backstage": action=KZActionKind.BackstageDoor;break;
                default:
                    var chapter=KZChapter02Director.Current;
                    if(!chapter||chapter.evidence==null)return null;
                    string id=step switch
                    {
                        "c2.key"=>"maintenance", "c2.open"=>"gate",
                        "c2.portrait"=>"portrait", "c2.friend"=>"friend",
                        "c2.drawer"=>"drawer", "c2.note"=>"hint", "c2.mirror"=>"mirror", "c2.latch"=>"latch",
                        "c2.cache"=>"cache", "c2.program"=>"program", "c2.thread"=>"redThread",
                        "c2.xu"=>"xuNote", "c2.label"=>"label",
                        "c2.east" or "c2.lock" or "c2.photo" or "c2.finish"=>"eastLock",
                        _=>null
                    };
                    if(id=="mirror")return chapter.MirrorInteraction;
                    if(id==null)return null;
                    foreach(var item in chapter.evidence)
                        if(item&&item.evidenceId==id)return item.GetComponent<KZInteractable>();
                    return null;
            }
            foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var item in root.GetComponentsInChildren<KZInteractable>(true))
                if(item.action==action)return item;
            return null;
        }

        readonly Vector3[] deskRoute = new Vector3[4];

        internal bool TryGroundRoute(out Vector3[] route, out int first, out Camera camera)
        {
            route = null;
            first = 0;
            camera = guideCamera;
            if (!exploring || !guideCamera) return false;
            string step = Timer.Step.Id;
            if (step is "c1.record" or "c1.relic")
            {
                if (targetStep != step) { targetStep = step; target = FindTarget(step); }
                if (!target) return false;
                var eye = guideCamera.transform.position;
                var desk = target.transform.position;
                deskRoute[0] = new Vector3(0f, 0f, -3f);
                deskRoute[1] = new Vector3(0f, 0f, -11f);
                deskRoute[2] = new Vector3(desk.x, 0f, -13f);
                deskRoute[3] = new Vector3(desk.x, 0f, desk.z + .65f);
                first = eye.z > -2.2f ? 0 : eye.z > -10.3f ? 1 : eye.z > -12.4f ? 2 : 3;
                route = deskRoute;
                return true;
            }
            return false;
        }

        public bool TryGuide(out Vector3 viewport,out bool inventory)
        {
            viewport=default;
            inventory=false;
            if(!exploring||Opacity<=0||string.IsNullOrEmpty(Text))return false;
            var session=KZGameSession.Instance;
            var story=KZStoryDirector.Current;
            var chapter=KZChapter02Director.Current;
            var player=story?story.player:chapter?chapter.player:null;
            if(!session||!player)return false;
            if(!guideCamera)guideCamera=player.GetComponentInChildren<Camera>();
            if(!guideCamera||!guideCamera.isActiveAndEnabled)return false;

            string step=Timer.Step.Id;
            if(step=="p.phone"&&!session.HasFlag(KZFlags.Door))step="p.door";
            inventory=step=="c2.compartment"||step=="c2.voucher"||step=="c2.letter"||
                (step=="c2.note"&&session.FindItem("c2.hint")!=null)||
                (step=="c2.xu"&&session.FindItem("c2.xuNote")!=null);
            if(inventory)return true;

            Vector3 point;
            if(TryGroundRoute(out var route, out int first, out _))
                point = route[first] + Vector3.up * .2f;
            else if (step is "p.seat" or "p.approach" or "p.program" or "p.return")
            {
                if (!ShowEntranceGuide(step, player, session)) return false;
                var threshold = audience.center + Vector3.back * (audience.size.z * .5f + .35f);
                point = audience.transform.TransformPoint(threshold);
            }
            else if(step=="p.foyer")
            {
                if(!audience)return false;
                // Cross the same threshold used by the story trigger in either direction.
                float z=-audience.size.z*.5f-1.5f;
                point=audience.transform.TransformPoint(audience.center+Vector3.forward*z);
            }
            else if(step=="c1.align")
            {
                var puzzle=story?story.photoAlignment:null;
                if(!puzzle||!puzzle.referenceView)return false;
                point=puzzle.referenceView.position;
                if(Vector3.Distance(guideCamera.transform.position,point)<=puzzle.maxViewDistance)
                    point=guideCamera.transform.position+puzzle.referenceView.forward*5;
            }
            else
            {
                if(targetStep!=step){targetStep=step;target=FindTarget(step);}
                if(!target||!target.isActiveAndEnabled)return false;
                var box=target.interactionCollider;
                if(!box)box=target.GetComponent<Collider>();
                point=box&&box.enabled&&box.gameObject.activeInHierarchy?box.bounds.center:target.transform.position;
            }
            viewport=guideCamera.WorldToViewportPoint(point);
            return true;
        }

        void Update()
        {
            RefreshPhone();
            var session=KZGameSession.Instance;if(!session)return;
            var story=KZStoryDirector.Current;var chapter=KZChapter02Director.Current;
            bool foyer=story&&story.isPrologue&&InFoyer();
            if(foyer&&session.HasFlag(KZFlags.Phone)&&session.HasFlag(KZFlags.Seat)&&session.HasFlag(KZFlags.Register))
                story.AudienceExited();
            var step=KZExplorationHintRules.Resolve(gameObject.scene.name,session.HasFlag,foyer);
            exploring=Application.isFocused&&Time.timeScale>0&&Cursor.lockState==CursorLockMode.Locked&&
                !KZHud.IsModal&&!KZInventoryUI.IsOpen&&!KZHandInteraction.BlocksWorld&&
                !KZHandInteraction.InputBlockedThisFrame&&!KZPhotoAlignmentPuzzle.IsAnyActive&&
                !(story&&story.IsBusy)&&!(chapter&&(chapter.IsBusy||chapter.EndingVisible));
            string previous=Timer.Step.Id;
            Timer.Advance(step,Time.deltaTime,exploring);
            if(previous!=step.Id)Opacity=0;
            Opacity=Mathf.MoveTowards(Opacity,!string.IsNullOrEmpty(Text)&&exploring?1:0,Time.unscaledDeltaTime*2);
        }
    }
}
