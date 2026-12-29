using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace KongZuo
{
    [DefaultExecutionOrder(-60), DisallowMultipleComponent]
    public sealed class KZChapter02Director : MonoBehaviour
    {
        public static KZChapter02Director Current { get; private set; }
        public KZChapter02Data data;
        public KZFirstPersonPlayer player;
        public Transform entry, gatePivot, drawer, latch, cachePanel, argumentView, doorView;
        public Transform entryFocus;
        public KZChapter02Echo actors;
        public Light echoLight, hintLight;
        [SerializeField] private Transform[] realityScenery;
        public AudioSource echoAudio;
        public ParticleSystem smoke;
        KZEastDoorFire eastFire;
        AudioSource eastFireBed;
        public KZChapter02Evidence eastLock;
        public KZInteractable MirrorInteraction { get; private set; }
        KZInteractable mirrorLatch;
        Collider mirrorCollider;
        bool mirrorPlaying;
        public KZChapter02Evidence[] evidence;
        internal const string DefaultPhotoFile = "Chapter02-east-lock.png";
        public string photoFile = DefaultPhotoFile;
        public bool IsBusy => busy;
        public bool IsReplay => busy && replay;
        public float EchoBlackout { get; private set; }
        public float EastFireTime { get; private set; }
        public bool IsEcho => busy && echoRunning;
        public bool Paused { get; private set; }
        public bool SkipConfirmation { get; private set; }
        public bool EndingVisible { get; private set; }
        public string Subtitle { get; private set; } = "";
        public string Transcript { get; private set; } = "";
        public float IdleSeconds => idleSeconds;
        public KZChapter02Progress Progress => progress;
        KZGameSession session;
        KZChapter02Progress progress;
        Quaternion gateClosed;
        public Vector3 drawerOpenOffset = Vector3.back * .2f;
        public Vector3 latchOpenOffset = Vector3.right * .045f;
        Vector3 drawerClosed, latchClosed;
        Quaternion cacheClosed;
        public Vector3 cacheSlideOffset;
        Vector3 cacheClosedPosition;
        Vector3 drawerTarget, cacheTarget;
        bool mechanismsReady;
        Coroutine sequence;
        bool busy, replay, echoRunning, eastEcho, endingScheduled;
        bool gateClosedForEcho;
        AudioSource echoVoice;
        bool echoTheatreActive, fogBeforeEcho;
        Color ambientBeforeEcho;
        readonly List<Renderer> hiddenRealityRenderers = new();
        readonly List<Light> hiddenRealityLights = new();
        bool requiresChapterOne;
        float idleSeconds;
        int hintStage;
        // 东门残响观察视角：演出期间把相机平滑拉到通廊内的安全观察点，结束后由 EndObservation 精确复位。
        public float echoViewBlend = 1.2f;
        public float echoLookRange = 20f;
        Camera echoCamera;
        Vector3 echoEyeFrom;
        Quaternion echoRotFrom = Quaternion.identity;
        Vector2 echoLook;
        float echoViewT;
        bool echoViewActive;
        public string PhotoPath => Path.Combine(Application.persistentDataPath,
            KZGameSession.EnsureExists().GetPhotoFileName(photoFile));
        bool Has(string f) => session.HasFlag(f);
        void Mark(string f) => session.TryAddFlag(f);
        public bool HasProgress(string f) => session != null && Has(f);
        void Awake()
        {
            KZMainlineTheatre.EnsureLoaded(gameObject.scene);
            KZMainlineTheatre.SetEcho(false);
            Current=this; session=KZGameSession.EnsureExists();
            progress=new KZChapter02Progress(session.HasFlag,Mark);
            if(gatePivot!=null)gateClosed=gatePivot.localRotation;
            if(drawer!=null)drawerClosed=drawer.localPosition;
            if(latch!=null)latchClosed=latch.localPosition;
            if(cachePanel!=null){cacheClosed=cachePanel.localRotation;cacheClosedPosition=cachePanel.localPosition;}
        }
        void OnEnable()
        {
            Current=this;KZHandInteraction.InspectionActionRequested+=InspectionAction;
            if(session!=null)session.FlagAdded+=Progressed;
        }
        void Start()
        {
            if (!KZChapter02Progress.HasChapterOneEvidence(session.HasFlag))
            {
                requiresChapterOne = true;
                KZHud.ShowPage("请先完成第一章《座》",
                    "第二章需要七号座残响与周明生遗物的调查记录。关闭这页后，你会回到第一章，原有进度会保留。\n\n在 Unity 中单独试玩，请使用 Tools → 空座 → 第二章 → 独立试玩第二章。",
                    () =>
                    {
                        if (Application.CanStreamedLevelBeLoaded(KZSceneNames.ChapterOne))
                            UnityEngine.SceneManagement.SceneManager.LoadScene(KZSceneNames.ChapterOne);
                        else
                            KZHud.ShowToast("第一章场景未登记，请检查构建设置。");
                    });
                return;
            }
            // Started flags describe an interrupted performance, never a permanent lock.
            session.RemoveFlag(KZChapter02Flags.ArgumentStarted);session.RemoveFlag(KZChapter02Flags.EastStarted);
            ConfigureMirror();
            AddWardrobeColliders();
            Reconcile();RestoreProps();
            if (entry != null)
            {
                player.Teleport(entry.position, entry.rotation);
                if (!Has(KZChapter02Flags.Key) && entryFocus != null)
                {
                    var view = player.GetComponentInChildren<Camera>();
                    player.TeleportView(view.transform.position, Quaternion.LookRotation(entryFocus.position - view.transform.position));
                }
            }
            if(Has(KZChapter02Flags.Photo)&&!File.Exists(PhotoPath)&&!Has(KZChapter02Flags.Done))session.RemoveFlag(KZChapter02Flags.Photo);
            if(Has(KZChapter02Flags.Done)){EndingVisible=true;player.SetFreezeWalking(true);return;}
            bool firstVisit = session.TryAddFlag(KZChapter02Flags.Started);
            if (!firstVisit && Has(KZChapter02Flags.Key) && !Has(KZChapter02Flags.Done))
                KZHud.ShowToast("维修钥匙已在背包中。" + (Has(KZChapter02Flags.Open) ? "继续查看当前调查目标。" : "对准后台工作门按 E 开门。"), 7);
        }
        void ConfigureMirror()
        {
            var cue = Array.Find(evidence, item => item && item.evidenceId == "latch");
            if (!cue || !cue.TryGetComponent(out mirrorLatch)) return;
            var target = new GameObject("破镜检视");
            target.transform.SetParent(transform, true);
            target.transform.position = cue.transform.position + new Vector3(-.12f, .03f, -.31f);
            var box = target.AddComponent<BoxCollider>();
            box.size = new Vector3(.19f, .62f, .49f);
            mirrorCollider = box;
            MirrorInteraction = target.AddComponent<KZInteractable>();
            MirrorInteraction.action = KZActionKind.ChapterTwo;
            MirrorInteraction.displayName = "破镜";
            MirrorInteraction.interactionDistance = mirrorLatch.interactionDistance;
            MirrorInteraction.interactionCollider = box;
            MirrorInteraction.blocksWalking = false;
            MirrorInteraction.RefreshCollisionPolicy();
            var clue = target.AddComponent<KZChapter02Evidence>();
            clue.evidenceId = "mirror";
            clue.director = this;
            RefreshMirror();
        }

        IEnumerator InspectMirror()
        {
            mirrorPlaying = true;
            KZHud.Say(26);
            while (KZHud.IsStoryLinePending(26)) yield return null;
            Mark(KZChapter02Flags.Mirror);
            mirrorPlaying = false;
            RefreshMirror();
        }

        void RefreshMirror()
        {
            if (!mirrorLatch) return;
            bool inspected = Has(KZChapter02Flags.Mirror) || Has(KZChapter02Flags.Latch) || Has(KZChapter02Flags.Cache);
            mirrorLatch.enabled = inspected;
            var hit = mirrorLatch.interactionCollider ? mirrorLatch.interactionCollider : mirrorLatch.GetComponent<Collider>();
            if (hit) hit.enabled = inspected;
            MirrorInteraction.enabled = !inspected;
            mirrorCollider.enabled = !inspected;
            if (inspected) mirrorLatch.RefreshCollisionPolicy();
        }

        void AddWardrobeColliders()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var wardrobe in root.GetComponentsInChildren<Transform>(true))
            {
                if (wardrobe.name != "Wardrobe2004") continue;
                foreach (Transform group in wardrobe)
                {
                    if (group.name.StartsWith("衣箱", StringComparison.Ordinal))
                    {
                        foreach (var mesh in group.GetComponentsInChildren<MeshFilter>())
                        {
                            if (!mesh.sharedMesh || mesh.GetComponent<Collider>()) continue;
                            if (mesh.name is not ("乌木" or "红酸枝" or "朱漆")) continue;
                            mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
                        }
                    }
                    else if (group.Find("雕漆衣柜") is Transform cabinet &&
                             cabinet.TryGetComponent(out MeshFilter mesh) && mesh.sharedMesh && !cabinet.GetComponent<Collider>())
                    {
                        var box = cabinet.gameObject.AddComponent<BoxCollider>();
                        box.center = mesh.sharedMesh.bounds.center;
                        box.size = mesh.sharedMesh.bounds.size;
                    }
                }
                return;
            }
        }

        void Progressed(string flag){if(flag.StartsWith("C2.",StringComparison.Ordinal)){idleSeconds=0;hintStage=0;if(hintLight!=null)hintLight.enabled=false;}}
        void Reconcile()
        {
            foreach(var doc in data.documents)
                if(Has(KZChapter02Flags.Side(doc.id,false))&&(!doc.requiresBack||Has(KZChapter02Flags.Side(doc.id,true))))Mark(doc.flag);
            if(session.FindItem("c2.maintenance")!=null)Mark(KZChapter02Flags.Key);
            if(session.FindItem("c2.program")!=null)Mark(KZChapter02Flags.Program);
            progress.Reconcile();
            // A save immediately after opening the pocket still restores both independent records.
            if(Has(KZChapter02Flags.Compartment)){AddDocument("voucher");AddDocument("letter");}
        }
        void AddDocument(string id)
        {
            var doc=data.Find(id);if(doc==null)return;
            session.AddItem(new KZInventoryRecord{id="c2."+id,title=doc.title,body=doc.front,category=KZItemCategory.Evidence,sourceScene=KZSceneNames.ChapterTwo,acquiredAt=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()});
        }
        public void InspectionAction(string action)
        {
            var held=KZHandInteraction.Current;
            if(action!="c2.program.compartment"||held==null||held.ActiveDefinition==null||held.ActiveDefinition.id!="c2.program"||!held.ShowingBack)return;
            if (!Has(KZHud.ProgramLiningExamined) || Has(KZChapter02Flags.Compartment)) return;
            Mark(KZChapter02Flags.Compartment);
            AddDocument("voucher");
            AddDocument("letter");
            KZAudioFeedback.PlayCue(KZSoundCue.Paper);
            KZHud.ShowInspectionNotice("未寄出的信、购票凭证已收入背包。");
        }
        void Update()
        {
            if (requiresChapterOne || KZPauseMenu.BlocksInput) return;
            Reconcile();
            if(IsEcho)
            {
                if(KZInput.ConsumeEscape())
                {if(replay)ExitReplay();else {Paused=!Paused;SkipConfirmation=false;SetPauseAudio();}}
                if(Paused){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
                return;
            }
            if(busy||EndingVisible||KZHud.IsModal||KZHandInteraction.BlocksWorld||KZInventoryUI.IsOpen||Cursor.lockState!=CursorLockMode.Locked)return;
            idleSeconds+=Time.deltaTime;
            // Automatic exploration hints are handled by KZExplorationHints.
            if(progress.CoreReady&&eastLock!=null)
            {
                var cam=player.GetComponentInChildren<Camera>();
                if(!Has(KZChapter02Flags.Sound)&&Vector3.Distance(player.transform.position,eastLock.transform.position)<data.doorSoundDistance)
                {Mark(KZChapter02Flags.Sound);KZAudioFeedback.PlayCue(KZSoundCue.Latch);KZHud.Say(35);}
                if(Has(KZChapter02Flags.East)&&Has(KZChapter02Flags.Lock)&&!Has(KZChapter02Flags.Photo)&&KZInput.Photo())
                {
                    if(LookingAtLock(cam))sequence=StartCoroutine(RecordPhoto());
                    else KZHud.ShowToast("靠近并对准东侧工作门内侧的门锁和划痕，再按 F 记录。");
                }
            }
        }
        Transform HintTarget()
        {
            string id=!Has(KZChapter02Flags.Key)?"maintenance":!Has(KZChapter02Flags.Drawer)?"drawer":!Has(KZChapter02Flags.Cache)?"latch":!Has(KZChapter02Flags.Argument)?"redThread":!Has(KZChapter02Flags.Xu)?"xuNote":"label";
            var item=Array.Find(evidence,e=>e!=null&&e.evidenceId==id);return item==null?null:item.transform;
        }
        public string Objective
        {
            get
            {
                if(session==null)return "载入第二章";
                if(requiresChapterOne)return "返回第一章，完成七号座调查";
                if(Has(KZChapter02Flags.Done))return "第二章结束 · 未完待续";
                if(!Has(KZChapter02Flags.Key))return "前往舞台右侧通道工具箱，取得2004年临时维修钥匙";
                if(!Has(KZChapter02Flags.Open))return "打开普通后台工作区的门";
                if(!Has(KZChapter02Flags.Identity))return "核对沈芸剧照的姓名与靛蓝滚边";
                if(!Has(KZChapter02Flags.Friend))return "查看明显摆放的生活合照";
                if(!Has(KZChapter02Flags.Program))return "调查化妆台右抽屉与墙镜右侧铜扣";
                if(!Has(KZChapter02Flags.Compartment))return "背包检视旧节目册，翻至封底打开夹层";
                if(!Has(KZChapter02Flags.Voucher)||!Has(KZChapter02Flags.Letter))return "在背包分别打开购票凭证和未寄信，记录正面内容";
                if(!Has(KZChapter02Flags.Argument))return "主动调查化妆台上的旧红线";
                if(!Has(KZChapter02Flags.Xu))return session.FindItem("c2.xuNote")!=null
                    ?"在背包阅读许承山的纸条（长按 B），或到服装间再次查看工作服内袋"
                    :"调查服装间许承山工作服内袋";
                if(!Has(KZChapter02Flags.Linked))return "核对旧戏箱标签，将它与周明生的铜钥匙关联";
                if(!Has(KZChapter02Flags.East))return "前往后台通廊东端，检视工作门内侧门锁";
                if(!Has(KZChapter02Flags.Lock))return "回到2004年，再次检视门锁与旧划痕";
                if(!Has(KZChapter02Flags.Photo))return "对准真实门锁按 F，用清点相机记录";
                return "再次检视门锁，完成结案笔记";
            }
        }
        public string PreciseHint()
        {
            if(!Has(KZChapter02Flags.Key))return "从舞台上走到右侧通道，木梯顶部的维修工具箱里有2004年临时维修钥匙。";
            if(!Has(KZChapter02Flags.Open))return "用维修钥匙打开侧台到后台的普通工作门。";
            if(!Has(KZChapter02Flags.Program))return "化妆间已有主化妆台：右抽屉便签可翻面。墙镜右边铜扣向右拨，再打开小背板取出节目册；便签不是硬性前提。";
            if(!Has(KZChapter02Flags.Compartment))return "长按 B，取出旧节目册，F 翻至封底，先点击封底放大镜，再向左上拖开翘起的内衬。";
            if(!Has(KZChapter02Flags.Voucher)||!Has(KZChapter02Flags.Letter))return "背包分别取出购票凭证、未寄信；打开即记录正面内容，看完直接收纳即可。";
            if(!Has(KZChapter02Flags.Argument))return "主动检查化妆台桌角旧红线。背面路费账不是残响硬性条件。";
            if(!Has(KZChapter02Flags.Identity)||!Has(KZChapter02Flags.Friend))return "化妆间镜旁的旧剧照与生活合照，翻面确认姓名；打开检视和翻面都会自动记录。";
            if(!Has(KZChapter02Flags.Xu))return session.FindItem("c2.xuNote")!=null
                ?"许承山的纸条已在背包：长按 B 取出，打开检视即记录内容；也可以到服装间再次查看工作服内袋。"
                :"到旁边服装间，查看标有许承山名字的旧工作服内袋；纸条全文一次读完。";
            if(!Has(KZChapter02Flags.Linked))return "服装间旧戏箱外侧登记标签：读正面确认保管钥匙的人，再回顾第一章铜钥匙。第二章不开箱。";
            return "沿后台东西通廊向东，门锁在工作门朝向通廊的一面；残响后先 E 复查，再 F 拍照。";
        }
        public void Inspect(KZChapter02Evidence item)
        {
            if(item==null||busy||EndingVisible||requiresChapterOne)return;
            string id=item.evidenceId;
            if(id=="gate")
            {
                if(!Has(KZChapter02Flags.Key)){KZAudioFeedback.PlayCue(KZSoundCue.Latch);KZHud.Say(23);KZHud.ShowToast("普通维修锁。临时维修钥匙在舞台右侧通道工具箱，找到后返回这扇门。");return;}
                if(Has(KZChapter02Flags.Open)){KZHud.ShowToast("普通工作区已开放。档案室、配电室和地下楼梯仍然关闭。");return;}
                sequence=StartCoroutine(OpenGate());return;
            }
            if(id=="drawer")
            {
                if(session.TryAddFlag(KZChapter02Flags.Drawer)) KZAudioFeedback.PlayCue(KZSoundCue.Drawer);
                RestoreProps();
                KZHud.ShowToast("[木轨摩擦] 右抽屉里露出一张便签，可以拿起翻面。");return;}
            if (id == "mirror")
            {
                if (!mirrorPlaying && !Has(KZChapter02Flags.Mirror)) StartCoroutine(InspectMirror());
                return;
            }
            if(id=="latch")
            {
                if (!Has(KZChapter02Flags.Mirror) && !Has(KZChapter02Flags.Latch) && !Has(KZChapter02Flags.Cache)) return;
                if(session.TryAddFlag(KZChapter02Flags.Latch)) KZAudioFeedback.PlayCue(KZSoundCue.Latch);
                RestoreProps();
                KZHud.ShowToast("[铜扣轻响] 铜扣已经向右拨开。现在可以打开镜背小背板。");return;}
            if(id=="cache")
            {
                if(!Has(KZChapter02Flags.Latch)){KZHud.ShowToast("背板被右侧铜扣扣住，铜扣右边有擦亮的弧痕。");return;}
                if(session.TryAddFlag(KZChapter02Flags.Cache)) KZAudioFeedback.PlayCue(KZSoundCue.Drawer);
                RestoreProps();KZHud.ShowToast(Has(KZChapter02Flags.Program)?"这里只剩节目册留下的灰印。":"小背板打开，旧节目册在镜后的浅储物槽里。");return;
            }
            if(id=="redThread")
            {if(!progress.CanArgument)KZHud.ShowToast("先阅读购票凭证和未寄信的正面，记下沈芸的离镇计划。");else BeginEcho(false);return;}
            if(id=="eastLock")
            {
                if(!progress.CoreReady){KZHud.ShowToast("先核对人物身份、凭证、争执、工作服纸条和戏箱钥匙用途。");return;}
                if(!Has(KZChapter02Flags.East))
                {
                    KZHud.Say(36);
                    BeginEcho(true);
                }
                else
                {
                    session.RecordReadFile("门锁与划痕 · 2004",
                        "门锁和门把手旁留有旧划痕。那段记忆中，她曾从里面尝试开门。\n\n现有证据没有说明谁锁了门，也没有说明她最终去了哪里。");
                    Mark(KZChapter02Flags.Lock);
                    if (Has(KZChapter02Flags.Photo)) ShowConclusion();
                    else KZHud.Say(43);
                }
                return;
            }
            var doc=data.Find(id);if(doc==null){KZHud.ShowToast("此处资料未配置。");return;}
            if(!KZHud.IsHeldReading) KZAudioFeedback.PlayCue(id=="maintenance"?KZSoundCue.Key:KZSoundCue.Paper);
            KZHud.ShowPage(doc.title,doc.front);
            if (id == "life") KZHud.Say(28);
        }
        IEnumerator OpenGate()
        {
            busy=true;player.SetFreezeWalking(true);
            try
            {
                KZAudioFeedback.PlayCue(KZSoundCue.Door);
                Quaternion target=gateClosed*Quaternion.Euler(0,-100,0);
                for(float t=0;t<.75f;t+=Time.deltaTime){gatePivot.localRotation=Quaternion.Slerp(gateClosed,target,Mathf.SmoothStep(0,1,t/.75f));yield return null;}
                Mark(KZChapter02Flags.Open);RestoreProps();
            }
            finally{player.SetFreezeWalking(false);busy=false;sequence=null;}
        }
        void RestoreProps()
        {
            RestoreGatePose();
            if(drawer!=null)drawerTarget=drawerClosed+(Has(KZChapter02Flags.Drawer)?drawerOpenOffset:Vector3.zero);
            if(latch!=null)latch.localPosition=latchClosed+(Has(KZChapter02Flags.Latch)?latchOpenOffset:Vector3.zero);
            if(cachePanel!=null)
            {
                cacheTarget=cacheClosedPosition+(Has(KZChapter02Flags.Cache)?cacheSlideOffset:Vector3.zero);
                cachePanel.localRotation=cacheSlideOffset.sqrMagnitude>.000001f?cacheClosed:cacheClosed*Quaternion.Euler(0,Has(KZChapter02Flags.Cache)?100:0,0);
            }
            if(!mechanismsReady)
            {
                if(drawer!=null)drawer.localPosition=drawerTarget;
                if(cachePanel!=null)cachePanel.localPosition=cacheTarget;
                mechanismsReady=true;
            }
            foreach(var e in evidence)
            {
                if(e==null)continue;
                if(e.evidenceId=="hint")e.gameObject.SetActive(Has(KZChapter02Flags.Drawer)&&session.FindItem("c2.hint")==null);
                if(e.evidenceId=="program")e.gameObject.SetActive(Has(KZChapter02Flags.Cache)&&session.FindItem("c2.program")==null);
            }
        }
        void RestoreGatePose()
        {
            if (gatePivot == null) return;
            bool open = Has(KZChapter02Flags.Open) && !gateClosedForEcho;
            gatePivot.localRotation = gateClosed * Quaternion.Euler(0, open ? -100 : 0, 0);
        }
        public void BeginEcho(bool east)
        {
            if(busy||EndingVisible||(!east&&!progress.CanArgument)||(east&&!progress.CoreReady))return;
            eastEcho=east;replay=Has(east?KZChapter02Flags.East:KZChapter02Flags.Argument);
            if(east&&doorView!=null&&player!=null)
            {
                echoCamera=player.GetComponentInChildren<Camera>();
                if(echoCamera!=null)
                {
                    echoEyeFrom=echoCamera.transform.position;echoRotFrom=echoCamera.transform.rotation;
                    echoLook=Vector2.zero;echoViewT=0f;echoViewActive=true;
                }
            }
            sequence=StartCoroutine(PlayEcho(east));
        }
        void LateUpdate()
        {
            if(mechanismsReady)
            {
                if(drawer!=null)drawer.localPosition=Vector3.MoveTowards(drawer.localPosition,drawerTarget,Time.deltaTime*.7f);
                if(cachePanel!=null)cachePanel.localPosition=Vector3.MoveTowards(cachePanel.localPosition,cacheTarget,Time.deltaTime*.7f);
            }
            if(!echoViewActive || !echoTheatreActive || Paused)return;
            if(!IsEcho||echoCamera==null||doorView==null){echoViewActive=false;return;}
            if(echoViewT<1f)echoViewT=Mathf.Min(1f,echoViewT+Time.deltaTime/Mathf.Max(.1f,echoViewBlend));
            float ease=echoViewT*echoViewT*(3f-2f*echoViewT);
            // 保留适度观察自由：锁定光标时允许在观察点附近小幅环视。
            if(Cursor.lockState==CursorLockMode.Locked)
            {
                var look=KZInput.Look()*.03f;echoLook+=look;
                echoLook.x=Mathf.Clamp(echoLook.x,-echoLookRange,echoLookRange);
                echoLook.y=Mathf.Clamp(echoLook.y,-echoLookRange,echoLookRange);
            }
            var target=doorView.rotation*Quaternion.Euler(-echoLook.y,echoLook.x,0f);
            echoCamera.transform.position=Vector3.Lerp(echoEyeFrom,doorView.position,ease);
            echoCamera.transform.rotation=Quaternion.Slerp(echoRotFrom,target,ease);
        }
        IEnumerator PlayEcho(bool east)
        {
            KZHud.BeginMemory(preserveStoryLines: true);
            busy=echoRunning=true;Paused=SkipConfirmation=false;Transcript="";
            Mark(east?KZChapter02Flags.EastStarted:KZChapter02Flags.ArgumentStarted);
            bool complete=false;
            try
            {
                // Capture/freeze the player before switching off the current era floor.
                player.BeginObservation();
                if (east && !replay)
                    while (KZHud.HasPendingStoryLine) yield return null;
                yield return FadeEcho(1f);
                gateClosedForEcho = true;
                RestoreGatePose();
                yield return HoldEchoBlackout();
                EnterEchoTheatre();
                actors.Prepare(east, eastLock ? eastLock.transform : null);
                echoLight.transform.position=actors.transform.position+Vector3.up*2;
                echoLight.enabled=true;
                if (east)
                {
                    // Older chapter scenes still contain the single-puff placeholder.
                    if (smoke) smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    StartFireBed();
                    eastFire = new KZEastDoorFire(echoCamera, actors.eastOrigin, eastLock ? eastLock.transform : null);
                }
                yield return FadeEcho(0f);
                var live = east ? null : actors.LiveArgument;
                if (live != null)
                    while (Paused || KZHud.HasPendingStoryLine) yield return null;
                if (echoAudio) echoAudio.Play(); // 1992 底噪
                if (live != null)
                {
                    live.Play();
                    int shown = -1;
                    while (actors.LiveArgument == live && !live.Finished)
                    {
                        if (!Paused)
                        {
                            live.Tick();
                            int cue = live.CaptionIndex;
                            if (cue != shown)
                            {
                                shown = cue;
                                Subtitle = live.Caption;
                                if (Subtitle.Length > 0) Transcript += Subtitle + "\n";
                            }
                        }
                        yield return null;
                    }
                    Subtitle = "";
                }
                foreach(var beat in east?data.eastDoor:data.argument)
                {
                    // V9 already played the entire conversation. Preserve the original reflection.
                    if (live != null && beat.speaker != "林砚") continue;
                    // Empty and date-labelled beats are staging directions. Keep their time, sound and motion.
                    bool spoken = beat.speaker is "沈芸" or "许承山" or "林砚";
                    if (spoken && KZHud.HasPendingStoryLine)
                    {
                        Subtitle = "";
                        while (KZHud.HasPendingStoryLine) yield return null;
                    }
                    Subtitle = spoken ? beat.subtitle?.Trim() ?? "" : "";
                    if (Subtitle.Length > 0) Transcript += Subtitle + "\n";
                    bool reflection = !east && beat.speaker == "林砚" && !replay;
                    actors.BeginBeat(beat.motion, !beat.audio || reflection);
                    float duration = Mathf.Max(.1f, beat.seconds);
                    if (reflection)
                    {
                        KZHud.Say(31);
                        Subtitle = "";
                        while (KZHud.HasPendingStoryLine) yield return null;
                        continue;
                    }
                    bool voiced = spoken && beat.audio;
                    if (voiced) PlayEchoVoice(beat.audio);
                    else if (beat.audio && echoAudio) echoAudio.PlayOneShot(beat.audio);
                    for (float t = 0f; Paused || t < duration || (voiced && echoVoice.isPlaying);)
                    {
                        if (!Paused)
                        {
                            if (Subtitle.Length > 0 &&
                                ((voiced && !echoVoice.isPlaying) || KZInput.ConsumeInteract()))
                            {
                                Subtitle = "";
                                if (voiced) StopEchoVoice();
                            }
                            if (t < duration)
                            {
                                t += Time.deltaTime;
                                actors.Animate(beat.motion, Mathf.Clamp01(t / duration), duration);
                            }
                            if (east)
                            {
                                EastFireTime += Time.deltaTime;
                                eastFire?.Sample(EastFireTime);
                            }
                        }
                        yield return null;
                    }
                    Subtitle = "";
                    if (voiced) StopEchoVoice();
                }
                yield return FadeEcho(1f);
                RestoreEchoView();
                player.RestoreObservationPose();
                yield return FadeEcho(0f);
                complete=true;
            }
            finally{CleanupEcho();}
            if(complete)EchoSummary(east);
        }
        void EnterEchoTheatre()
        {
            if (KZMainlineTheatre.Instance == null) return;

            fogBeforeEcho = RenderSettings.fog;
            ambientBeforeEcho = RenderSettings.ambientLight;
            echoTheatreActive = true;
            KZMainlineTheatre.SetEcho(true);
            RenderSettings.fog = false;
            RenderSettings.ambientLight = KZMainlineTheatre.EchoAmbientLight;

            // Scene-local dressing overlaps the shared 1992 model. Keep the chapter's colliders
            // and leave performance objects such as the actors and east door outside these groups.
            foreach (var sceneRoot in gameObject.scene.GetRootGameObjects())
                if (sceneRoot.name == KZMainlineTheatre.BuildingName) HideRealityScenery(sceneRoot.transform);
            foreach (var root in realityScenery) HideRealityScenery(root);
        }

        void HideRealityScenery(Transform root)
        {
            if (root == null) return;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = true;
                hiddenRealityRenderers.Add(renderer);
            }
            foreach (var light in root.GetComponentsInChildren<Light>(true))
            {
                if (!light.enabled) continue;
                light.enabled = false;
                hiddenRealityLights.Add(light);
            }
        }

        void RestoreEchoTheatre()
        {
            if (!echoTheatreActive) return;
            echoTheatreActive = false;
            KZMainlineTheatre.SetEcho(false);
            RenderSettings.fog = fogBeforeEcho;
            RenderSettings.ambientLight = ambientBeforeEcho;
            foreach (var renderer in hiddenRealityRenderers)
                if (renderer != null) renderer.forceRenderingOff = false;
            hiddenRealityRenderers.Clear();
            foreach (var light in hiddenRealityLights)
                if (light != null) light.enabled = true;
            hiddenRealityLights.Clear();
        }

        IEnumerator HoldEchoBlackout()
        {
            for (float remaining = .18f; remaining > 0f;)
            {
                if (!Paused) remaining -= Time.unscaledDeltaTime;
                yield return null;
            }
        }

        IEnumerator FadeEcho(float target)
        {
            float start = EchoBlackout;
            for (float t = 0; t < 1f;)
            {
                if (!Paused)
                {
                    t += Time.unscaledDeltaTime / .32f;
                    EchoBlackout = Mathf.SmoothStep(start, target, t);
                    if (eastFireBed && eastFireBed.isPlaying)
                        eastFireBed.volume = (echoAudio ? echoAudio.volume : 1f) * .48f * (1f - EchoBlackout);
                }
                yield return null;
            }
        }

        void RestoreEchoView()
        {
            if (eastFireBed) eastFireBed.Stop();
            eastFire?.Dispose();
            eastFire = null;
            EastFireTime = 0f;
            RestoreEchoTheatre();
            gateClosedForEcho = false;
            if (session != null) RestoreGatePose();
            echoViewActive=false;
            if(actors!=null)actors.Hide();if(echoLight!=null)echoLight.enabled=false;
            if(echoAudio!=null)echoAudio.Stop();
            Subtitle = "";
        }

        void StartFireBed()
        {
            if (!eastFireBed)
            {
                eastFireBed = gameObject.AddComponent<AudioSource>();
                eastFireBed.playOnAwake = false;
                eastFireBed.loop = true;
                eastFireBed.spatialBlend = 0f;
                if (echoAudio) eastFireBed.outputAudioMixerGroup = echoAudio.outputAudioMixerGroup;
                eastFireBed.clip = Resources.Load<AudioClip>("KZMainlineSfx/EastDoorFireBed");
            }
            eastFireBed.volume = 0f;
            eastFireBed.Play();
        }

        void PlayEchoVoice(AudioClip clip)
        {
            if (!echoVoice)
            {
                echoVoice = gameObject.AddComponent<AudioSource>();
                echoVoice.playOnAwake = false;
                echoVoice.spatialBlend = 0f;
                if (echoAudio)
                {
                    echoVoice.volume = echoAudio.volume;
                    echoVoice.outputAudioMixerGroup = echoAudio.outputAudioMixerGroup;
                }
            }
            echoVoice.clip = clip;
            echoVoice.Play();
        }

        void StopEchoVoice()
        {
            if (!echoVoice) return;
            echoVoice.Stop();
            echoVoice.clip = null;
        }

        void CleanupEcho()
        {
            StopEchoVoice();
            EchoBlackout = 0f;
            RestoreEchoView();
            if(player!=null)player.EndObservation();
            Cursor.lockState=Application.isFocused?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!Application.isFocused;
            if(session!=null){session.RemoveFlag(KZChapter02Flags.ArgumentStarted);session.RemoveFlag(KZChapter02Flags.EastStarted);}
            Subtitle="";busy=echoRunning=Paused=SkipConfirmation=false;sequence=null;idleSeconds=0;
        }
        public void TogglePause(){if(!IsEcho)return;Paused=!Paused;SkipConfirmation=false;SetPauseAudio();}
        void SetPauseAudio()
        {
            if (eastFireBed)
            {
                if (Paused) eastFireBed.Pause();
                else eastFireBed.UnPause();
            }
            if (echoVoice && echoVoice.clip)
            {
                if (Paused) echoVoice.Pause();
                else echoVoice.UnPause();
            }
            if (echoAudio) { if (Paused) echoAudio.Pause(); else echoAudio.UnPause(); }
            if (actors) actors.LiveArgument?.SetPaused(Paused);
            if (smoke != null)
            {
                if (Paused) smoke.Pause();
                else if (eastEcho && echoTheatreActive && EastFireTime > 0f) smoke.Play();
            }
            Cursor.lockState = Paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = Paused;
        }
        public void RequestSkip(){if(!IsEcho)return;Paused=SkipConfirmation=true;SetPauseAudio();}
        public void ConfirmSkip()
        {
            if(!IsEcho||!SkipConfirmation)return;
            bool east=eastEcho;if(sequence!=null)StopCoroutine(sequence);CleanupEcho();EchoSummary(east);
        }
        void EchoSummary(bool east)
        {
            var flag = east ? KZChapter02Flags.East : KZChapter02Flags.Argument;
            bool first = !replay && !Has(flag);
            Mark(flag);
            replay = false;
            idleSeconds = 0f;
            if (!first) return;
            if (east) KZHud.Say(37, 38);
            else KZHud.Say(32, 33);
        }
        public void ExitReplay(){if(!IsReplay)return;if(sequence!=null)StopCoroutine(sequence);CleanupEcho();replay=false;}
        public void Interrupt(){if(sequence!=null)StopCoroutine(sequence);CleanupEcho();replay=false;RestoreProps();}
        internal bool CanRecordLock(Camera cam) => session != null && Has(KZChapter02Flags.East) &&
            Has(KZChapter02Flags.Lock) && !Has(KZChapter02Flags.Photo) && LookingAtLock(cam);

        bool LookingAtLock(Camera cam)
        {
            if (!cam || !eastLock || !eastLock.TryGetComponent(out KZInteractable target)) return false;
            var collider = target.interactionCollider;
            if (!collider) return false;
            var bounds = collider.bounds;
            var aim = new Bounds(bounds.center + Vector3.up * .14f,
                bounds.size + new Vector3(.22f, .46f, .23f));
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (!aim.IntersectRay(ray, out float distance) || distance > target.interactionDistance + .35f)
                return false;

            if (!Physics.Raycast(ray, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
                return true;
            return hit.collider.transform.IsChildOf(player.transform) ||
                   hit.collider.transform.IsChildOf(eastLock.transform) ||
                   aim.Contains(hit.point);
        }
        IEnumerator RecordPhoto()
        {
            busy=true;player.SetFreezeWalking(true);KZHud.CaptureHidden=true;yield return null;
            Texture2D image=null;RenderTexture target=null,previous=RenderTexture.active;
            Camera cam=player.GetComponentInChildren<Camera>();float aspect=cam.aspect;bool saved=false;
            try
            {
                if(!LookingAtLock(cam)||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                {
                    string obstruction=Physics.Raycast(cam.transform.position,cam.transform.forward,out var hit,eastLock.GetComponent<KZInteractable>().interactionDistance,~0,QueryTriggerInteraction.Ignore)?hit.collider.name+" @"+hit.point:"没有击中物体";
                    throw new IOException("需要对准真实门锁。视线="+obstruction+"；相机="+cam.transform.position+"；门锁="+eastLock.transform.position);
                }
                target=RenderTexture.GetTemporary(1280,720,24);cam.aspect=1280f/720;
                RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=target});RenderTexture.active=target;
                image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                File.WriteAllBytes(PhotoPath,image.EncodeToPNG());Mark(KZChapter02Flags.Photo);saved=true;
            }
            catch(Exception e){Debug.LogWarning("[第二章] 门锁照片保存失败："+e.Message);KZHud.ShowToast("照片未保存，请对准门锁再按 F 重试。");}
            finally{if(image!=null)Destroy(image);cam.aspect=aspect;RenderTexture.active=previous;if(target!=null)RenderTexture.ReleaseTemporary(target);KZHud.CaptureHidden=false;player.SetFreezeWalking(false);busy=false;sequence=null;}
            if (saved)
            {
                KZAudioFeedback.PlayCue(KZSoundCue.Paper);
                ShowConclusion();
            }
        }
        void ShowConclusion()
        {
            if(!progress.CanFinish||Has(KZChapter02Flags.Done)||endingScheduled)return;
            endingScheduled = true;
            busy = true;
            player.SetFreezeWalking(true);
            sequence = StartCoroutine(PlayConclusion());
        }

        IEnumerator PlayConclusion()
        {
            KZHud.Say(44, 45);
            yield return null;
            while (KZHud.IsStoryLinePending(44) || KZHud.IsStoryLinePending(45))
                yield return null;

            sequence = null;
            endingScheduled = false;
            busy = false;
            if (!progress.CanFinish)
            {
                player.SetFreezeWalking(false);
                yield break;
            }
            session.RecordReadFile("结案笔记 · 尚未结案","已确认：女子是沈芸。她购买了临槐到江州23:40的离镇凭证，但是否登车仍未知。许承山纸条约十一点后门会合、一同去车站。周明生铜钥匙与旧戏箱有用途关联。\n\n约20:15，她从通廊内侧尝试打开东门，当时门没有打开。门锁与旧划痕已拍照记录。\n\n未解：门为什么没有打开？她最终去了哪里？现有材料没有揭示锁门者或起火原因。");
            Mark(KZChapter02Flags.Done);
            EndingVisible = true;
        }
        public void SetHypothesis(int value)
        {
            if(value<0||value>2)return;Mark("C2.B2.HYPOTHESIS.HISTORY."+value);
            for(int i=0;i<3;i++)session.RemoveFlag("C2.V1.HYPOTHESIS."+i);
            Mark("C2.V1.HYPOTHESIS."+value);
        }
        public string JournalText()
        {
            var text=new StringBuilder("已确认的事实\n\n");
            if(Has(KZChapter02Flags.Identity))text.AppendLine("· 靛蓝滚边与姓名对应：取走钥匙的女子是沈芸。\n");
            if(Has(KZChapter02Flags.Friend))text.AppendLine("· 生活合照：沈芸与顾兰关系亲密。\n");
            if(Has(KZChapter02Flags.Voucher))text.AppendLine("· 购票凭证：1992年7月17日，临槐→江州，23:40。只证明计划，不证明登车。\n");
            if(Has(KZChapter02Flags.Argument))text.AppendLine("· 残响：抓腕、挣脱、挡门。‘现在’指什么、后来是否让开，仍待查。\n");
            if(Has(KZChapter02Flags.Xu))text.AppendLine("· 完整纸条：十一点后门碰头，一道去车站。共同离开有书面依据，是否执行未知；不能因此抹去抓腕行为。\n");
            if(Has(KZChapter02Flags.Linked))text.AppendLine("· 周明生保管旧铁锁戏箱钥匙，与第一章铜钥匙关联。第二章不进入地下。\n");
            if(Has(KZChapter02Flags.East))text.AppendLine("· 东门残响：约20:15，沈芸尝试开门求救，门没有打开。\n");
            string[] choices={"阻拦离开","时间另有安排","无法判断"};
            text.AppendLine("暂时判断（无正确答案）");
            bool any=false;for(int i=0;i<3;i++)if(Has("C2.V1.HYPOTHESIS."+i)){text.AppendLine(choices[i]+(Has(KZChapter02Flags.Xu)?"〔已修正，保留历史〕":""));any=true;}
            if(!any)text.AppendLine("尚未选择。");
            for(int i=0;i<3;i++)if(Has("C2.B2.HYPOTHESIS.HISTORY."+i))text.AppendLine("历史："+choices[i]);
            text.AppendLine("\n待解：锁门者、起火原因与沈芸最终去向，均没有确定答案。");
            if(idleSeconds>=data.preciseHintSeconds)text.AppendLine("\n位置提示："+PreciseHint());return text.ToString();
        }
        void OnApplicationFocus(bool focused){if(!focused&&IsEcho)Interrupt();}
        void OnDisable()
        {
            KZHandInteraction.InspectionActionRequested-=InspectionAction;if(session!=null)session.FlagAdded-=Progressed;
            Interrupt();endingScheduled=false;KZHud.CaptureHidden=false;EndingVisible=false;if(player!=null)player.SetFreezeWalking(false);if(Current==this)Current=null;
        }
    }
}
