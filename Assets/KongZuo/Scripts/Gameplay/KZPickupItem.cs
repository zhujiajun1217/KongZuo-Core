using UnityEngine;

namespace KongZuo
{
    [DisallowMultipleComponent]
    public sealed class KZPickupItem : MonoBehaviour
    {
        public KZItemDefinition definition;
        [Tooltip("独立外观根，不移动交互碰撞或剧情锚点。")] public Transform visualRoot;
        public Transform leftGrip, rightGrip;
        [Min(.3f)] public float reachDistance=1.3f;
        public KZInteractable interaction;
        [Tooltip("功能道具完成收纳后触发；背包重读不会触发。")] public UnityEngine.Events.UnityEvent onCollected;
        public bool IsCollected => definition!=null && KZGameSession.EnsureExists().FindItem(definition.id)!=null;
        public bool CanPickup => definition!=null && !IsCollected &&
            (interaction==null||interaction.action!=KZActionKind.Program||KZGameSession.EnsureExists().HasFlag(KZFlags.AnomalyResolved));
        void Start()
        {
            if (IsCollected) ApplyCollected();
        }
        public Renderer[] Visuals => visualRoot!=null ? visualRoot.GetComponentsInChildren<Renderer>(true) :
            GetComponentsInChildren<Renderer>(true);
        public void ApplyCollected()
        {
            foreach(var renderer in Visuals)renderer.enabled=false;
            foreach(var collider in GetComponentsInChildren<Collider>(true))
                if(collider.GetComponentInParent<KZPickupItem>()==this)collider.enabled=false;
            if(interaction!=null)interaction.enabled=false;
        }
    }
}
