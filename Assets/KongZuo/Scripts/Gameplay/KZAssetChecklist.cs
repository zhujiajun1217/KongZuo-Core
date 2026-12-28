using System;
using System.Collections.Generic;
using UnityEngine;

namespace KongZuo
{
    internal enum KZChecklistItem { Costumes, Tapes, PerformanceRecords, Photos, Instruments, Archives }

    // Optional survey progress belongs to the current save slot. Tracking is a temporary HUD choice.
    internal sealed class KZAssetChecklist
    {
        internal static readonly string[] Names = { "戏服", "磁带", "演出资料", "旧照片", "乐器", "历史档案" };
        internal static readonly string[] Locations =
        {
            "服装间后排衣架", "二楼放映室的双盘放映机", "二楼东廊窗边的单箱",
            "第一章的两张旧照片", "舞台右侧靠墙的单箱", "舞台左侧的叠箱"
        };

        private const string OldPhoto = "evidence.oldphoto";
        private const string StagePhoto = "evidence.stagephoto";
        private const string CrateName = "杉木戏箱·待运";
        private const float SurveyReach = 2.4f;

        private readonly struct Target
        {
            public readonly KZChecklistItem Item;
            public readonly Renderer Model;

            public Target(KZChecklistItem item, Renderer model)
            {
                Item = item;
                Model = model;
            }
        }

        private readonly List<Target> targets = new();
        private readonly Transform reality;
        private KZChecklistItem? tracked;
        private KZPickupItem[] photoTargets = Array.Empty<KZPickupItem>();
        private int photoScene = -1;

        internal static string Name(KZChecklistItem item) => Names[(int)item];
        internal static string Location(KZChecklistItem item) => Locations[(int)item];

        internal KZAssetChecklist(Transform reality)
        {
            this.reality = reality;
            Bind(KZChecklistItem.Costumes, reality.Find(
                "长明戏楼·停业/Lane2004/后架·凤帔彩褶与龙靠/凤帔"));
            Bind(KZChecklistItem.Tapes, reality.Find(
                KZMainlineTheatre.BuildingName + "/第二层/长明戏楼·二楼茶座与放映室/放映室·机房/弧光放映机·双盘"));

            // The prefabs reuse the same crate name. Distinguish their authored local placements.
            var gallery = reality.Find("清场与残损/二楼·停业清场");
            BindCrate(gallery, KZChecklistItem.PerformanceRecords, new Vector3(9.274f, 0f, -1.71f));

            var stage = reality.Find("KZ_StageCrates");
            BindCrate(stage, KZChecklistItem.Instruments, new Vector3(5.814f, .93f, 9.147f));
            BindCrate(stage, KZChecklistItem.Archives, new Vector3(-5.744f, .93f, 8.74f));
            BindCrate(stage, KZChecklistItem.Archives, new Vector3(-5.74f, 1.685f, 8.741f));
        }

        private void Bind(KZChecklistItem item, Transform anchor)
        {
            if (anchor && anchor.TryGetComponent<Renderer>(out var model))
                targets.Add(new Target(item, model));
            else
                Debug.LogWarning($"[空座] 清点位置未绑定：{Name(item)}");
        }

        private void BindCrate(Transform parent, KZChecklistItem item, Vector3 localPosition)
        {
            if (parent)
            {
                foreach (Transform child in parent)
                {
                    if (child.name != CrateName || (child.localPosition - localPosition).sqrMagnitude > .04f) continue;
                    Bind(item, child);
                    return;
                }
            }
            Bind(item, null);
        }

        private static string Flag(KZChecklistItem item) => "SURVEY." + item.ToString().ToUpperInvariant();

        internal static int PhotoCount(KZGameSession session)
            => (session.FindItem(OldPhoto) != null ? 1 : 0) + (session.FindItem(StagePhoto) != null ? 1 : 0);

        internal static bool IsComplete(KZGameSession session, KZChecklistItem item)
            => item == KZChecklistItem.Photos ? PhotoCount(session) == 2 : session.HasFlag(Flag(item));

        internal void Complete(KZChecklistItem item)
        {
            if (item == KZChecklistItem.Photos || !KZGameSession.EnsureExists().TryAddFlag(Flag(item))) return;
            if (tracked == item) tracked = null;
            KZAudioFeedback.PlayCue(KZSoundCue.Paper);
            KZHud.ShowExplorationSubtitle("已清点 · " + Name(item));
        }

        internal bool Track(KZChecklistItem item)
        {
            tracked = null;
            if (IsComplete(KZGameSession.EnsureExists(), item)) return false;
            if (item == KZChecklistItem.Photos) photoScene = -1;
            tracked = item;
            return TryGuideTarget(out _, out _);
        }

        internal bool TryGuideTarget(out KZChecklistItem item, out Vector3 point)
        {
            item = tracked.GetValueOrDefault();
            point = default;
            if (!tracked.HasValue || !reality.gameObject.activeInHierarchy) return false;
            var session = KZGameSession.EnsureExists();
            if (IsComplete(session, item))
            {
                tracked = null;
                return false;
            }

            if (item == KZChecklistItem.Costumes && !CostumeRoomAccessible(session))
                return false;

            if (item == KZChecklistItem.Photos)
            {
                int currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
                if (photoScene != currentScene)
                {
                    photoScene = currentScene;
                    photoTargets = UnityEngine.Object.FindObjectsByType<KZPickupItem>(FindObjectsSortMode.None);
                }
                foreach (var photo in photoTargets)
                {
                    if (!photo || !photo.isActiveAndEnabled || !photo.definition ||
                        photo.definition.id is not (OldPhoto or StagePhoto) ||
                        !photo.interaction || !photo.interaction.isActiveAndEnabled || !photo.CanPickup) continue;
                    var collider = photo.InteractionCollider;
                    if (!collider || !collider.enabled) continue;
                    point = collider.bounds.center;
                    return true;
                }
                return false;
            }

            foreach (var target in targets)
            {
                if (target.Item != item || !Visible(target.Model)) continue;
                point = target.Model.bounds.center;
                return true;
            }
            return false;
        }

        internal static bool CostumeRoomAccessible(KZGameSession session)
            => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == KZSceneNames.ChapterTwo &&
                session.HasFlag(KZChapter02Flags.Open);

        private static bool Visible(Renderer model)
            => model && model.enabled && !model.forceRenderingOff && model.gameObject.activeInHierarchy;

        // Respect the existing solid ray hit and leave the theatre's collision geometry untouched.
        internal bool TryFocus(Camera camera, RaycastHit solid, out KZChecklistItem item)
        {
            item = default;
            if (!camera || !reality.gameObject.activeInHierarchy) return false;
            var session = KZGameSession.EnsureExists();
            var eye = camera.transform;
            float nearest = SurveyReach;
            bool found = false;
            foreach (var target in targets)
            {
                var model = target.Model;
                if (!Visible(model) || IsComplete(session, target.Item)) continue;
                if (target.Item == KZChecklistItem.Costumes)
                {
                    if (!CostumeRoomAccessible(session)) continue;
                    if (solid.collider && solid.collider.name == "CostumeRoom_RearRack" &&
                        solid.collider.bounds.Contains(model.bounds.center) && solid.distance <= nearest)
                    {
                        nearest = solid.distance;
                        item = target.Item;
                        found = true;
                    }
                    continue;
                }
                var local = model.worldToLocalMatrix;
                var direction = local.MultiplyVector(eye.forward);
                var ray = new Ray(local.MultiplyPoint3x4(eye.position), direction);
                if (!model.localBounds.IntersectRay(ray, out float distance)) continue;
                // Ray normalizes its direction in local space, so compare in world metres.
                var hit = model.localToWorldMatrix.MultiplyPoint3x4(ray.GetPoint(distance));
                distance = Vector3.Distance(eye.position, hit);
                if (distance > nearest) continue;
                if (solid.collider && solid.distance + .06f < distance &&
                    !solid.collider.transform.IsChildOf(model.transform)) continue;
                nearest = distance;
                item = target.Item;
                found = true;
            }
            return found;
        }
    }
}
