using UnityEngine;

namespace KongZuo
{
    // Projects the authored stage landmarks into the same viewport as the 1992 photograph.
    public sealed class KZPhotoAlignmentPuzzle : MonoBehaviour
    {
        public Camera viewCamera;
        public Transform referenceView;
        public Transform[] landmarks;
        [Min(0.1f)] public float maxViewDistance = .6f;
        [Range(.002f, .2f)] public float maxViewportError = .012f;
        [Min(.5f)] public float requiredHoldSeconds = 1.5f;
        public LayerMask occlusionMask = ~0;
        [Range(.5f,45)] public float maxAngleDegrees=2;
        [Min(.01f)] public float maxHeightDifference=.18f;
        public bool showAssistance=true;
        public float Progress => requiredHoldSeconds>0?Mathf.Clamp01(hold/requiredHoldSeconds):0;
        float presentation;

        private KZGameSession session;
        private bool active;
        private float hold;
        private float worstError;
        private string feedback = "";
        public static bool IsAnyActive { get; private set; }
        public bool IsActive=>active;
        public void ToggleAlignment()
        {
            if(session==null)session=KZGameSession.EnsureExists();
            if(session.HasFlag(KZFlags.PhotoAligned))return;
            if(!session.HasFlag(KZFlags.Photo)||!session.HasFlag(KZFlags.Ticket))return;
            if(KZHud.IsModal||KZHandInteraction.BlocksWorld||KZInventoryUI.IsOpen)return;
            active=!active;IsAnyActive=active;hold=0;presentation=0;
            if(active)KZHandInteraction.Current?.BeginPhotoReference();
            else KZHandInteraction.Current?.EndPhotoReference();
            feedback=active?"自由移动与转动视角，让舞台立柱和侧梯与旧照片吻合。":"";
        }

        private void Awake()
        {
            session = KZGameSession.EnsureExists();
            if (viewCamera == null) viewCamera = FindFirstObjectByType<Camera>();
        }

        private void OnDisable()
        {
            active = false;
            IsAnyActive = false;
            KZHandInteraction.Current?.EndPhotoReference();
        }

        private void Update()
        {
            if (session.HasFlag(KZFlags.PhotoAligned)) return;
            if (!session.HasFlag(KZFlags.Photo) || !session.HasFlag(KZFlags.Ticket)) return;
            if (KZStoryDirector.Current == null || KZStoryDirector.Current.isPrologue ||
                KZStoryDirector.Current.IsBusy || KZHud.IsModal || KZHandInteraction.BlocksWorld || KZInventoryUI.IsOpen) return;

            if (KZInput.Photo())
            {
                ToggleAlignment();
            }
            if (!active) return;
            presentation=Mathf.MoveTowards(presentation,1,Time.deltaTime*3);
            if (KZInput.ConsumeEscape())
            {
                active = false;
                IsAnyActive = false;
                hold = 0f;
                KZHandInteraction.Current?.EndPhotoReference();
                return;
            }

            bool match = Matches(out worstError);
            if (match) hold += Time.deltaTime;
            else hold = 0; // Every landmark must stay aligned continuously.
            feedback = match ? "三个地标已精确重合，稳住视角 " + requiredHoldSeconds.ToString("0.0") + " 秒。" : AlignmentHint();
            if (hold < requiredHoldSeconds) return;
            active = false;
            IsAnyActive = false;
            session.TryAddFlag(KZFlags.PhotoAligned);
            KZHandInteraction.Current?.EndPhotoReference();
            KZHud.ShowPage("旧照片对位完成",
                "舞台两侧立柱与侧梯的位置吻合。照片里被留出的中央座位，正是第一排七座。");
            KZAudioFeedback.PlayCue(KZSoundCue.PuzzleSuccess);
        }

        public bool Matches(out float maxError)
        {
            maxError = float.PositiveInfinity;
            if (viewCamera == null || referenceView == null || landmarks == null || landmarks.Length < 3)
                return false;
            if (Vector3.Distance(viewCamera.transform.position, referenceView.position) > maxViewDistance)
                return false;
            if(Mathf.Abs(viewCamera.transform.position.y-referenceView.position.y)>maxHeightDifference)return false;
            if(Quaternion.Angle(viewCamera.transform.rotation,referenceView.rotation)>maxAngleDegrees)return false;
            float tanHalf = Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * .5f);
            maxError = 0f;
            foreach (Transform landmark in landmarks)
            {
                if (landmark == null) { maxError=float.PositiveInfinity; return false; }
                Vector3 local = Quaternion.Inverse(referenceView.rotation) *
                    (landmark.position - referenceView.position);
                Vector3 actual = viewCamera.WorldToViewportPoint(landmark.position);
                if (local.z <= 0f || actual.z <= 0f) return false;
                Vector2 target = new Vector2(
                    .5f + local.x / (2f * local.z * tanHalf * viewCamera.aspect),
                    .5f + local.y / (2f * local.z * tanHalf));
                if (target.x <= .02f || target.x >= .98f ||
                    target.y <= .02f || target.y >= .98f ||
                    actual.x <= .02f || actual.x >= .98f ||
                    actual.y <= .02f || actual.y >= .98f) return false;
                Vector3 ray=landmark.position-viewCamera.transform.position;
                foreach(var hit in Physics.RaycastAll(viewCamera.transform.position,ray.normalized,
                    Mathf.Max(0,ray.magnitude-.35f),occlusionMask,QueryTriggerInteraction.Ignore))
                {
                    // Exempt only the player's own capsule, never walls or scenery.
                    if(hit.collider.GetComponentInParent<KZFirstPersonPlayer>()!=null)continue;
                    maxError=float.PositiveInfinity;return false;
                }
                maxError = Mathf.Max(maxError, Vector2.Distance(target, actual));
            }
            return maxError <= maxViewportError;
        }

        string AlignmentHint()
        {
            if(Vector3.Distance(viewCamera.transform.position,referenceView.position)>maxViewDistance)
                return "拍摄位置还不对。到观众厅后方，左右小步调整站位。";
            if(Mathf.Abs(viewCamera.transform.position.y-referenceView.position.y)>maxHeightDifference)
                return "拍摄高度不符，请回到观众厅地面。";
            if(Quaternion.Angle(viewCamera.transform.rotation,referenceView.rotation)>maxAngleDegrees)
                return "缓慢转动视角，让左右立柱和右侧台阶同时靠近照片标记。";
            return float.IsPositiveInfinity(worstError)?"有地标不在视野内或被遮挡，请调整站位。":
                "最大偏差 "+(worstError*100).ToString("0.0")+"% · 三处都要进入"+(maxViewportError*100).ToString("0.0")+"%以内，偏离会重新计时。";
        }

        private GUIStyle alignmentText;
        private void OnGUI()
        {
            if (!active || viewCamera == null || referenceView == null || landmarks == null) return;
            Color previous=GUI.color;GUI.color=new Color(1,1,1,presentation);
            if (alignmentText == null)
            {
                alignmentText = new GUIStyle(GUI.skin.label) { font = KZUiTheme.Serif, fontSize = 18, wordWrap = true };
                alignmentText.normal.textColor = KZUiTheme.Ink;
            }
            float width = Mathf.Max(100, Mathf.Min(620, Screen.width - 36));
            GUI.DrawTexture(new Rect(18, 138, width, 102), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, KZUiTheme.Panel, 0, 0);
            GUI.DrawTexture(new Rect(18, 138, 3, 102), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, KZUiTheme.Red, 0, 0);
            GUI.Label(new Rect(36, 149, width - 36, 65), "1992 年旧照片对位  ·  WASD 移动 / 鼠标观察 / F 或 Esc 退出\n" + feedback, alignmentText);
            GUI.DrawTexture(new Rect(36, 222, (width - 36) * Progress, 3), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, KZUiTheme.Gold, 0, 0);
            GUI.color=previous;
            if(!showAssistance)return;
            foreach (Transform landmark in landmarks)
            {
                if (landmark == null) continue;
                Vector3 local = Quaternion.Inverse(referenceView.rotation) *
                    (landmark.position - referenceView.position);
                if (local.z <= 0f) continue;
                float tanHalf = Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * .5f);
                float x = .5f + local.x / (2f * local.z * tanHalf * viewCamera.aspect);
                float y = .5f + local.y / (2f * local.z * tanHalf);
                if (x > 0f && x < 1f && y > 0f && y < 1f)
                    GUI.Box(new Rect(x * Screen.width - 12f,
                        (1f - y) * Screen.height - 12f, 24f, 24f), "+");
                Vector3 actual = viewCamera.WorldToViewportPoint(landmark.position);
                if (actual.z > 0f && actual.x > 0f && actual.x < 1f &&
                    actual.y > 0f && actual.y < 1f)
                    GUI.Label(new Rect(actual.x * Screen.width - 9f,
                        (1f - actual.y) * Screen.height - 10f, 24f, 24f), "●");
            }
        }
    }
}
