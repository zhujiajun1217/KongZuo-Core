using UnityEngine;

namespace KongZuo
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class KZFirstPersonPlayer : MonoBehaviour
    {
        [SerializeField] private Transform eye;
        [SerializeField, Min(0f)] private float walkSpeed = 3.5f;
        [SerializeField, Min(1f)] private float sprintMultiplier = 1.35f;
        [SerializeField, Min(0f)] private float sensitivity = 1f;
        // Zero means the previous instantaneous movement/aiming behaviour.
        [SerializeField, Min(0f)] private float moveAcceleration = 0f;
        [SerializeField, Range(0f, 0.2f)] private float lookSmoothTime = 0f;
        [SerializeField] private float gravity = -19.6f;

        private CharacterController controller;
        private float distanceToStep = .35f;
        private float lastContact = float.NegativeInfinity;
        private int lastContactFrame = -2;
        private float nextImpact;
        private bool movingController;
        private float pitch;
        private float verticalSpeed;
        private bool freezeWalking, observing, beforeObservationFrozen;
        private Vector3 observationPosition;
        private Quaternion observationRotation;
        private float observationYaw;
        public void BeginObservation()
        {
            if(observing)return;
            observing=true;beforeObservationFrozen=freezeWalking;
            observationPosition=eye.position;observationRotation=eye.rotation;observationYaw=transform.eulerAngles.y;
            SetFreezeWalking(true);
        }
        public void EndObservation()
        {
            if(!observing)return;
            RestoreObservationPose();
            observing=false;
            SetFreezeWalking(beforeObservationFrozen);
        }
        internal void RestoreObservationPose()
        {
            if (observing) TeleportView(observationPosition, observationRotation);
        }
        private Vector3 horizontalVelocity;
        private Vector2 smoothLook;
        private Vector2 lookVelocity;
        private Vector3 standingEyeLocalPosition;

        public void SetCameraPivot(Transform pivot)
        {
            eye = pivot;
            if (eye != null) standingEyeLocalPosition = eye.localPosition;
        }
        public void SetFreezeWalking(bool frozen)
        {
            freezeWalking = frozen;
            if (frozen) horizontalVelocity = Vector3.zero;
        }

        public void Teleport(Vector3 position, Quaternion facing)
        {
            if (controller == null) controller = GetComponent<CharacterController>();
            bool wasEnabled = controller.enabled;
            if (wasEnabled) controller.enabled = false;
            transform.SetPositionAndRotation(position, facing);
            if (wasEnabled) controller.enabled = true;
            // Unity resets IgnoreCollision pairs when the controller is disabled
            // for a scene/observation teleport. Restore small-prop interaction policy.
            if(wasEnabled)
                foreach(var item in FindObjectsByType<KZInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    if(!item.blocksWalking)item.RefreshCollisionPolicy();
            distanceToStep = .35f;
            lastContact = float.NegativeInfinity;
            lastContactFrame = -2;
            nextImpact = 0f;
            pitch = 0f;
            verticalSpeed = 0f;
            horizontalVelocity = Vector3.zero;
            smoothLook = Vector2.zero;
            lookVelocity = Vector2.zero;
            if (eye != null)
            {
                eye.localPosition = standingEyeLocalPosition;
                eye.localRotation = Quaternion.identity;
            }
        }

        public void TeleportView(Vector3 cameraPosition, Quaternion cameraRotation)
        {
            if (eye == null)
            {
                Teleport(cameraPosition, cameraRotation);
                return;
            }
            Vector3 forward = cameraRotation * Vector3.forward;
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            float viewPitch = -Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            Quaternion bodyRotation = Quaternion.Euler(0f, yaw, 0f);
            // Cinematic animation changes eye.localPosition; use the authored eye offset.
            Vector3 rootPosition = cameraPosition - bodyRotation *
                Vector3.Scale(transform.lossyScale, standingEyeLocalPosition);
            Teleport(rootPosition, bodyRotation);
            pitch = Mathf.Clamp(viewPitch, -82f, 82f);
            eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (eye == null)
            {
                Camera cameraChild = GetComponentInChildren<Camera>();
                if (cameraChild != null) eye = cameraChild.transform;
            }
            if (eye != null) standingEyeLocalPosition = eye.localPosition;
        }

        private void Start()
        {
            KZGameSession.EnsureExists();
            if (KZMainlineTheatre.IsMainlineScene(gameObject.scene.name))
            {
                if (GetComponent<KZPauseMenu>() == null) gameObject.AddComponent<KZPauseMenu>();
                // All scene Awake calls have run. Chapter one has no authored audio component.
                if (!KZAudioFeedback.Current)
                {
                    var host = new GameObject("KZ_AudioFeedback");
                    host.transform.SetParent(transform, false);
                    host.AddComponent<KZAudioFeedback>();
                }
            }
            SetCursor(true);
        }

        private void OnDisable() { SetCursor(false); }

        private void OnApplicationFocus(bool focused)
        {
            // Losing focus should never leave a locked, invisible cursor behind.
            if (!focused) SetCursor(false);
        }

        private void Update()
        {
            // Modal windows consume E/Esc. The player must not also unlock the cursor
            // on the same frame a journal or page closes.
            if (KZHud.IsModal || KZHandInteraction.BlocksWorld || KZInventoryUI.IsOpen ||
                KZHandInteraction.InputBlockedThisFrame) return;

            if (!KZMainlineTheatre.IsMainlineScene(gameObject.scene.name) &&
                !KZPhotoAlignmentPuzzle.IsAnyActive && KZInput.ConsumeEscape())
                SetCursor(Cursor.lockState != CursorLockMode.Locked);
            else if (Cursor.lockState != CursorLockMode.Locked && KZInput.Click()) SetCursor(true);

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                horizontalVelocity = Vector3.zero;
                smoothLook = Vector2.zero;
                lookVelocity = Vector2.zero;
                return;
            }

            Vector2 look = KZInput.Look() * sensitivity;
            if (lookSmoothTime > 0f)
                look = Vector2.SmoothDamp(smoothLook, look, ref lookVelocity,
                    lookSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            smoothLook = look;

            ApplyLook(look);

            // Era changes can temporarily remove the floor under the player.
            // Observation freezes the body and gravity as well as walking.
            if (observing) { verticalSpeed = 0f; horizontalVelocity = Vector3.zero; return; }

            if (controller == null || !controller.enabled) return;

            Vector3 desired = Vector3.zero;
            if (!freezeWalking)
            {
                Vector2 axis = KZInput.Move();
                Vector3 direction = transform.right * axis.x + transform.forward * axis.y;
                float speed = walkSpeed * (KZInput.SprintHeld() ? sprintMultiplier : 1f);
                desired = direction * speed;
            }

            horizontalVelocity = moveAcceleration <= 0f
                ? desired
                : Vector3.MoveTowards(horizontalVelocity, desired, moveAcceleration * Time.deltaTime);
            if (freezeWalking) horizontalVelocity = Vector3.zero;

            // Still apply gravity while walking is locked so actors cannot float.
            if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -1.5f;
            verticalSpeed += gravity * Time.deltaTime;
            MoveWithFeedback(Time.deltaTime);
        }

        private void MoveWithFeedback(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            Vector3 before = transform.position;
            movingController = !freezeWalking && horizontalVelocity.sqrMagnitude > .01f;
            controller.Move((horizontalVelocity + Vector3.up * verticalSpeed) * deltaTime);
            movingController = false;

            Vector3 travel = transform.position - before;
            travel.y = 0f;
            if (!controller.isGrounded || horizontalVelocity.sqrMagnitude < .01f ||
                travel.magnitude < .15f * deltaTime)
            {
                distanceToStep = .35f;
                return;
            }
            distanceToStep -= travel.magnitude;
            if (distanceToStep > 0f) return;
            distanceToStep = 1.52f;
            var story = KZStoryDirector.Current;
            // The courtyard and hall share one floor collider. The hinge parent stays at the threshold.
            bool outside = story && story.isPrologue && story.frontDoor &&
                           transform.position.z < story.frontDoor.transform.position.z;
            if (KZAudioFeedback.Current)
                KZAudioFeedback.Current.PlayStep(outside, horizontalVelocity.magnitude > walkSpeed + .1f);
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!movingController || !KZAudioFeedback.Current || Mathf.Abs(hit.normal.y) > .45f ||
                Vector3.Dot(horizontalVelocity, hit.normal) > -.75f) return;

            // Move reports the same surface every frame, sometimes through adjacent colliders.
            float now = Time.time;
            bool newContact = Time.frameCount > lastContactFrame + 1 && now - lastContact > .16f;
            lastContactFrame = Time.frameCount;
            lastContact = now;
            if (!newContact || now < nextImpact) return;
            nextImpact = now + .42f;

            string label = hit.collider.name;
            if (hit.transform.parent) label += hit.transform.parent.name;
            var cue = KZSoundCue.BumpSolid;
            if (label.Contains("铁") || label.Contains("金属") || label.Contains("铜") || label.Contains("Metal"))
                cue = KZSoundCue.BumpMetal;
            else if (label.Contains("木") || label.Contains("桌") || label.Contains("椅") ||
                     label.Contains("座") || label.Contains("门") || label.Contains("柜") ||
                     label.Contains("箱") || label.Contains("Wood"))
                cue = KZSoundCue.BumpWood;
            KZAudioFeedback.PlayCue(cue);
        }

        private void ApplyLook(Vector2 look)
        {
            // Horizontal observation look is unbounded; vertical pitch stays comfortable.
            transform.Rotate(Vector3.up, look.x, Space.Self);
            pitch = Mathf.Clamp(pitch - look.y, -82f, 82f);
            if (eye != null) eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
