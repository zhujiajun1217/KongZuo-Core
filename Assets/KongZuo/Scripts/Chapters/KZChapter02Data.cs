using System;
using UnityEngine;

namespace KongZuo
{
    [Serializable]
    public sealed class KZChapter02Document
    {
        public string id, title, location;
        [TextArea(2, 12)] public string front;
        [TextArea(2, 12)] public string back;
        public bool requiresBack;
        public string flag;
        public string positionHint;
    }

    public enum KZChapter02Motion { Pack, Enter, Approach, GrabWrist, PullAway, BlockDoor, RunToDoor, TurnLatch, Knock, Cut, HoldPose }

    [Serializable]
    public sealed class KZChapter02Beat
    {
        public string speaker;
        [TextArea] public string subtitle;
        [Min(.1f)] public float seconds = 3f;
        public KZChapter02Motion motion;
        public AudioClip audio;
    }

    [CreateAssetMenu(menuName = "空座/第二章剧情资料")]
    public sealed class KZChapter02Data : ScriptableObject
    {
        public KZChapter02Document[] documents = Array.Empty<KZChapter02Document>();
        public KZChapter02Beat[] argument = Array.Empty<KZChapter02Beat>();
        public KZChapter02Beat[] eastDoor = Array.Empty<KZChapter02Beat>();
        [Min(10)] public float gentleHintSeconds = 75;
        [Min(20)] public float preciseHintSeconds = 120;
        public float doorSoundDistance = 3;
        public string endingLine = "那一晚，门没有为她打开。";
        public string endingTitle = "《空座》· 未完待续";
        public KZChapter02Document Find(string id) => Array.Find(documents, x => x.id == id);
    }

    // These IDs use a separate namespace from the previous prototype and chapter one.
    public static class KZChapter02Flags
    {
        public const string Mirror = "C2.B2.MIRROR_INSPECTED";
        public const string Drawer = "C2.B2.DRAWER_OPEN", Latch = "C2.B2.MIRROR_LATCH_RIGHT", Cache = "C2.B2.MIRROR_CACHE_OPEN", Program = "C2.B2.PROGRAM_ACQUIRED", Compartment = "C2.B2.COMPARTMENT_OPEN";
        public static string Side(string id, bool back) => "C2.V1.SIDE." + id + (back ? ".BACK" : ".FRONT");
        public const string Started = "C2.V1.STARTED";
        public const string Key = "C2.V1.MAINT_KEY_2004";
        public const string Open = "C2.V1.BACKSTAGE_OPEN";
        public const string Portrait = "C2.V1.PORTRAIT_READ";
        public const string Identity = "C2.V1.IDENTITY_CONFIRMED";
        public const string Friend = "C2.V1.FRIEND_PHOTO_READ";
        public const string Voucher = "C2.V1.PURCHASE_PROOF_READ";
        public const string Letter = "C2.V1.UNSENT_LETTER_READ";
        public const string ArgumentStarted = "C2.V1.ARGUMENT_STARTED";
        public const string Argument = "C2.V1.ARGUMENT_DONE";
        public const string Xu = "C2.V1.XU_NOTE_READ";
        public const string Label = "C2.V1.CASE_LABEL_READ";
        public const string Linked = "C2.V1.CASE_KEY_LINKED";
        public const string Sound = "C2.V1.EAST_SOUND_PLAYED";
        public const string EastStarted = "C2.V1.EAST_STARTED";
        public const string East = "C2.V1.EAST_ECHO_DONE";
        public const string Lock = "C2.V1.LOCK_INSPECTED";
        public const string Photo = "C2.V1.EAST_PHOTO_SAVED";
        public const string Done = "C2.V1.DONE";
        public static readonly string[] Core = { Identity, Friend, Voucher, Letter, Argument, Xu, Linked };
    }

    // Pure progress rules are shared by runtime, journal and automated tests.
    public sealed class KZChapter02Progress
    {
        readonly Func<string, bool> has;
        readonly Action<string> mark;
        public KZChapter02Progress(Func<string, bool> has, Action<string> mark) { this.has = has; this.mark = mark; }
        public static bool HasChapterOneEvidence(Func<string, bool> has)
            => has(KZFlags.EchoFinished) && has(KZFlags.RelicIdentified);
        public bool CanArgument => has(KZChapter02Flags.Voucher) && has(KZChapter02Flags.Letter);
        public bool CoreReady
        {
            get { foreach (string f in KZChapter02Flags.Core) if (!has(f)) return false; return true; }
        }
        public bool CanFinish => CoreReady && has(KZChapter02Flags.East) && has(KZChapter02Flags.Lock) && has(KZChapter02Flags.Photo);
        public int CoreCount
        {
            get { int count = 0; foreach (string f in KZChapter02Flags.Core) if (has(f)) count++; return count; }
        }
        public void Reconcile()
        {
            if (has(KZChapter02Flags.Portrait) && has(KZFlags.EchoFinished)) mark(KZChapter02Flags.Identity);
            if (has(KZChapter02Flags.Label) && has(KZFlags.RelicIdentified)) mark(KZChapter02Flags.Linked);
        }
        public void Read(KZChapter02Document document, bool frontSeen, bool backSeen)
        {
            if (document == null || !frontSeen) return;
            mark("C2.V1.SIDE." + document.id + ".FRONT");
            if (backSeen) mark("C2.V1.SIDE." + document.id + ".BACK");
            if (!document.requiresBack || backSeen) mark(document.flag);
            Reconcile();
        }
    }
}
