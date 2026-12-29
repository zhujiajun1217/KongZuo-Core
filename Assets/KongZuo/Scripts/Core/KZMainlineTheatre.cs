using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KongZuo
{
    public static class KZMainlineTheatre
    {
        internal const string PrefabName = "KZ_MainlineTheatre";
        internal static GameObject Instance { get; private set; }
        private static GameObject reality;
        private static GameObject echo;
        internal static KZAssetChecklist Checklist { get; private set; }
        private static readonly List<Collider> chapterTwoColliders = new();
        private static readonly List<GameObject> chapterTwoBackstage = new();

        internal static readonly Color EchoAmbientLight = new(.60f, .40f, .26f);

        internal const string BuildingName = "KZ_OperaHouse_P0_V03_From11_Integrated";

        public static IEnumerable<GameObject> ChapterTwoBackstageGroups(GameObject theatre)
        {
            Transform building = theatre.transform.Find("Reality2004/" + BuildingName);
            if (building == null) yield break;

            foreach (Transform floor in building)
            foreach (Transform group in floor)
                if (group.name == "05_Backstage" || group.name == "06_RearRooms" ||
                    group.name == "KZ_PATCH_02_05_06_BACKSTAGE_AND_AISLE_V1")
                    yield return group.gameObject;
        }

        private static void UseChapterTwoLayout(GameObject theatre)
        {
            Transform realityRoot = theatre.transform.Find("Reality2004");
            if (realityRoot == null) return;

            // Keep the physical props that are only present in the shared theatre.
            Transform stageCrates = realityRoot.Find("KZ_StageCrates");
            Transform dressingRoom = realityRoot.Find("后台化妆间·待拆");
            var foyer = realityRoot.Find("长明戏楼·停业/前厅 · 清点未毕");
            var officeDesk = foyer?.Find("办公室·原案/办公室木桌（装饰）");
            var ticketDesk = foyer?.Find("售票处·原案/售票资料台（装饰）");
            var upperFloor = realityRoot.Find(BuildingName + "/第二层");
            foreach (Collider collider in theatre.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.enabled) continue;
                if ((officeDesk != null && collider.transform.IsChildOf(officeDesk)) ||
                    (ticketDesk != null && collider.transform.IsChildOf(ticketDesk)) ||
                    (dressingRoom != null && collider.transform.IsChildOf(dressingRoom)) ||
                    (stageCrates != null && collider.transform.IsChildOf(stageCrates)) ||
                    (upperFloor != null && collider.transform.IsChildOf(upperFloor))) continue;
                chapterTwoColliders.Add(collider);
                collider.enabled = false;
            }

            foreach (GameObject group in ChapterTwoBackstageGroups(theatre))
            {
                if (!group.activeSelf) continue;
                chapterTwoBackstage.Add(group);
                group.SetActive(false);
            }
        }

        private static void RestoreSharedLayout()
        {
            foreach (Collider collider in chapterTwoColliders)
                if (collider != null) collider.enabled = true;
            chapterTwoColliders.Clear();
            foreach (GameObject group in chapterTwoBackstage)
                if (group != null) group.SetActive(true);
            chapterTwoBackstage.Clear();
        }

        internal static bool IsMainlineScene(string name)
        {
            return name == KZSceneNames.Prologue || name == KZSceneNames.ChapterOne ||
                   name == KZSceneNames.ChapterTwo;
        }

        internal static void EnsureLoaded(Scene scene)
        {
            if (!IsMainlineScene(scene.name)) return;
            RestoreSharedLayout();

            GameObject authored = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != PrefabName) continue;
                authored = root;
                break;
            }

            if (Instance != null)
            {
                if (authored != null && authored != Instance)
                {
                    authored.SetActive(false);
                    Object.Destroy(authored);
                }
                ApplySceneLayout(scene);
                return;
            }

            Instance = authored;
            if (Instance == null)
            {
                GameObject prefab = Resources.Load<GameObject>("KZMainlineTheatre");
                if (prefab == null)
                {
                    Debug.LogError("Missing Resources/KZMainlineTheatre prefab.");
                    return;
                }
                Instance = Object.Instantiate(prefab);
                Instance.name = PrefabName;
            }

            reality = Instance.transform.Find("Reality2004").gameObject;
            echo = Instance.transform.Find("Echo1992").gameObject;
            Checklist = new KZAssetChecklist(reality.transform);
            Entrance = System.Array.Find(reality.GetComponentsInChildren<KZInteractable>(true),
                item => item.action == KZActionKind.FrontDoor);
            // Direct chapter loads bypass the prologue. Keep the entrance open there.
            if (Entrance && scene.name != KZSceneNames.Prologue)
            {
                Entrance.transform.Find("LeftLeaf").localRotation = Quaternion.Euler(0, -90, 0);
                Entrance.transform.Find("RightLeaf").localRotation = Quaternion.Euler(0, 90, 0);
            }
            Object.DontDestroyOnLoad(Instance);
            var weather = new GameObject("KZ_Weather2004");
            weather.transform.SetParent(Instance.transform, false);
            weather.AddComponent<KZWeather>();
            SceneManager.sceneLoaded -= ReleaseOutsideMainline;
            SceneManager.sceneLoaded += ReleaseOutsideMainline;
            ApplySceneLayout(scene);
        }

        private static Transform StagePhoto => reality ? reality.transform.Find("1992留座戏现场照") : null;

        private static void ApplySceneLayout(Scene scene)
        {
            var photo = StagePhoto;
            if (photo) photo.gameObject.SetActive(scene.name != KZSceneNames.Prologue);
            if (scene.name == KZSceneNames.ChapterTwo) UseChapterTwoLayout(Instance);
        }

        internal static KZInteractable Entrance { get; private set; }

        internal static KZInteractable EnableStagePhoto()
        {
            var photo = StagePhoto;
            if (!photo) return null;
            if (!photo.TryGetComponent(out KZInteractable interaction))
            {
                var definition = Resources.Load<KZItemDefinition>("KZStagePhoto/StagePhoto");
                if (!definition || !photo.TryGetComponent(out MeshFilter paper) || !paper.sharedMesh) return null;
                var collider = photo.gameObject.AddComponent<BoxCollider>();
                var bounds = paper.sharedMesh.bounds;
                collider.center = bounds.center;
                collider.size = new Vector3(bounds.size.x, bounds.size.y, .035f);
                interaction = photo.gameObject.AddComponent<KZInteractable>();
                interaction.action = KZActionKind.StagePhoto;
                interaction.displayName = definition.title;
                interaction.body = definition.frontText;
                interaction.blocksWalking = false;
                interaction.interactionCollider = collider;
                var pickup = photo.gameObject.AddComponent<KZPickupItem>();
                pickup.definition = definition;
                pickup.interaction = interaction;
                pickup.visualRoot = photo;
            }
            if (photo.TryGetComponent(out KZPickupItem collected) && collected.IsCollected)
            {
                collected.ApplyCollected();
                return interaction;
            }
            interaction.enabled = true;
            interaction.interactionCollider.enabled = true;
            interaction.RefreshCollisionPolicy();
            return interaction;
        }

        internal static bool IsEchoActive => echo != null && echo.activeInHierarchy;

        internal static void SetEcho(bool playing)
        {
            if (Instance == null) return;
            if (playing)
            {
                reality.SetActive(false);
                echo.SetActive(true);
            }
            else
            {
                echo.SetActive(false);
                reality.SetActive(true);
            }
        }

        private static void ReleaseOutsideMainline(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || IsMainlineScene(scene.name)) return;

            SceneManager.sceneLoaded -= ReleaseOutsideMainline;
            RestoreSharedLayout();
            if (Instance != null)
            {
                Instance.SetActive(false);
                Object.Destroy(Instance);
            }
            Entrance = null;
            Checklist = null;
            Instance = null;
            reality = null;
            echo = null;
        }
    }
}
