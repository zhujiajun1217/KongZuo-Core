using UnityEngine;

namespace KongZuo
{
    public enum KZActionKind
    {
        Worksheet, FrontDoor, Phone, Seat07, Register, Program,
        Ritual, OldPhoto, Ticket, SeatRecord, BackstageDoor, Poster,
        WorkRecord, RelicDecision, ChapterTwo, StagePhoto
    }

    [DisallowMultipleComponent]
    public sealed class KZInteractable : MonoBehaviour
    {
        public KZActionKind action;
        public string displayName = "调查";
        [TextArea(2, 7)] public string body = "";
        [Min(.5f)] public float interactionDistance = 3.3f;
        public Collider interactionCollider;
        [Tooltip("关闭时仍参与调查射线检测，但纸张、标牌等不会挡住角色行走。")]
        public bool blocksWalking=true;
        void OnEnable(){RefreshCollisionPolicy();}
        public void RefreshCollisionPolicy()
        {
            if(blocksWalking)return;
            var player=FindFirstObjectByType<KZFirstPersonPlayer>();if(player==null)return;
            var controller=player.GetComponent<CharacterController>();if(controller==null)return;
            foreach(var c in GetComponentsInChildren<Collider>(true))if(c.enabled&&c.gameObject.activeInHierarchy&&!c.isTrigger)Physics.IgnoreCollision(controller,c,true);
        }
        public string DisplayName { get { return string.IsNullOrWhiteSpace(displayName) ? name : displayName; } }

        public void Interact()
        {
            if(!isActiveAndEnabled || KZHandInteraction.InputBlockedThisFrame)return;
            var pickup=GetComponent<KZPickupItem>();
            if (pickup != null && pickup.keepInteractionAfterCollection && pickup.IsCollected)
            {
                KZHandInteraction.Current?.InspectAtSource(KZGameSession.EnsureExists().FindItem(pickup.definition.id));
                return;
            }
            if(pickup!=null&&pickup.CanPickup&&KZHandInteraction.Current!=null)
            {
                KZHandInteraction.Current.Pickup(pickup);
                return;
            }
            ExecuteStory();
        }
        public void ExecuteStory()
        {
            if(action==KZActionKind.ChapterTwo) { GetComponent<KZChapter02Evidence>()?.Inspect(); return; }
            if (KZStoryDirector.Current == null)
            {
                KZHud.ShowToast("本场景未安装 KZStoryDirector。");
                return;
            }
            KZStoryDirector.Current.Handle(this);
        }
    }
}
