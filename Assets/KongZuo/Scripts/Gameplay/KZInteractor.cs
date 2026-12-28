using UnityEngine;

namespace KongZuo
{
    [DefaultExecutionOrder(-1), DisallowMultipleComponent]
    public sealed class KZInteractor : MonoBehaviour
    {
        private const string AudienceSeatPrefix = "chinese_yoke-back_armchair_-_the_squire_armchair";
        [SerializeField] private Camera viewCamera;
        [SerializeField, Min(0.5f)] private float reach = 3.3f;
        [SerializeField] private LayerMask raycastMask = ~0;
        private KZInteractable focused;

        private bool IsOrdinaryAudienceSeat(Collider collider)
        {
            if (collider == null || !KZMainlineTheatre.IsMainlineScene(gameObject.scene.name)) return false;
            for (Transform current = collider.transform; current != null; current = current.parent)
            {
                string name = current.name;
                if (name.Length == 7 && name[0] == 'R' && name[3] == '_' && name[4] == 'S' &&
                    char.IsDigit(name[1]) && char.IsDigit(name[2]) &&
                    char.IsDigit(name[5]) && char.IsDigit(name[6]))
                    return name != "R01_S07";
                if (name.StartsWith(AudienceSeatPrefix, System.StringComparison.Ordinal))
                    return name != AudienceSeatPrefix + " (6)";
            }
            return false;
        }
        // Shared by live input and scene reachability tests. The first solid hit
        // wins: a small prop must never be selectable through a wall or table.
        public KZInteractable ResolveTarget(out RaycastHit hit,out bool outOfReach)
        {
            outOfReach=false;hit=default;
            if (viewCamera == null) return null;
            var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            if (!Physics.Raycast(ray, out hit, reach, raycastMask, QueryTriggerInteraction.Ignore)) return null;
            if (hit.collider.transform.IsChildOf(transform))
            {
                // The player capsule can cross the camera ray when looking down.
                // Ignore only our own colliders, keeping the closest world hit.
                hit = default;
                float nearestDistance = float.PositiveInfinity;
                foreach (var candidate in Physics.RaycastAll(ray, reach, raycastMask, QueryTriggerInteraction.Ignore))
                {
                    if (candidate.distance >= nearestDistance || candidate.collider.transform.IsChildOf(transform)) continue;
                    hit = candidate;
                    nearestDistance = candidate.distance;
                }
                if (hit.collider == null) return null;
            }
            var target=hit.collider.GetComponentInParent<KZInteractable>();
            if(target==null||!target.isActiveAndEnabled)return null;
            var pickup=target.GetComponent<KZPickupItem>();
            float allowed=pickup==null?target.interactionDistance:pickup.EffectiveReach;
            if(hit.distance>allowed+.001f){outOfReach=true;return null;}
            return target;
        }

        public void SetCamera(Camera camera) { viewCamera = camera; }

        private void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
        }

        private void OnDisable() { Focus(null); KZHud.SetDistantPickup(false); }

        private void Focus(KZInteractable item)
        {
            focused = item;
            KZHud.SetHint(item == null ? "" : "[E] " + item.DisplayName);
        }

        private void Update()
        {
            if (KZHud.IsModal || KZHandInteraction.BlocksWorld || KZInventoryUI.IsOpen ||
                KZHandInteraction.InputBlockedThisFrame || Cursor.lockState != CursorLockMode.Locked ||
                KZPhotoAlignmentPuzzle.IsAnyActive ||
                (KZChapter02Director.Current != null && KZChapter02Director.Current.IsBusy) ||
                (KZStoryDirector.Current != null && KZStoryDirector.Current.IsBusy))
            {
                Focus(null);
                KZHud.SetDistantPickup(false);
                return;
            }

            KZInteractable target=ResolveTarget(out var hit,out bool tooFar);
            // Let the open backstage door take the same E press before the HUD skips a spoken line.
            if (target && target.action == KZActionKind.BackstageDoor &&
                KZStoryDirector.Current && KZStoryDirector.Current.CanEnterSecondChapter && KZInput.ConsumeInteract())
            {
                target.Interact();
                return;
            }
            if (KZHud.TrySkipStoryLine()) return;
            Focus(target);
            if (KZChapter02Director.Current && KZChapter02Director.Current.CanRecordLock(viewCamera))
                KZHud.SetHint("[F] 拍摄门锁与划痕");
            bool distant = tooFar && hit.collider.GetComponentInParent<KZPickupItem>() != null;
            KZHud.SetDistantPickup(distant);
            if (tooFar)
            {
                if (!distant) KZHud.SetHint("靠近一点，再按 E 调查");
                if (KZInput.ConsumeInteract()) KZHud.Say(6);
                return;
            }
            var checklist = KZMainlineTheatre.Checklist;
            if (target == null && !tooFar && checklist != null && checklist.TryFocus(viewCamera, hit, out var surveyItem))
            {
                KZHud.SetHint("[E] 清点 · " + KZAssetChecklist.Name(surveyItem));
                if (KZInput.ConsumeInteract()) checklist.Complete(surveyItem);
                return;
            }
            if (target == null && !tooFar && hit.distance <= 2f && IsOrdinaryAudienceSeat(hit.collider))
            {
                KZHud.SetHint("[E] 查看座位");
                if (KZInput.ConsumeInteract()) KZHud.Say(4);
                return;
            }
            if (target != null && KZInput.ConsumeInteract())
                target.Interact();
        }
    }
}
