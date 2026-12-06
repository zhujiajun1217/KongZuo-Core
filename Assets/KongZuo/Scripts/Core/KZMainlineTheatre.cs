using UnityEngine;
using UnityEngine.SceneManagement;

namespace KongZuo
{
    internal static class KZMainlineTheatre
    {
        internal const string PrefabName = "KZ_MainlineTheatre";
        internal static GameObject Instance { get; private set; }
        private static GameObject reality;
        private static GameObject echo;

        internal static void EnsureLoaded(Scene scene)
        {
            if (scene.name != KZSceneNames.Prologue && scene.name != KZSceneNames.ChapterOne)
                return;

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
            Object.DontDestroyOnLoad(Instance);
            SceneManager.sceneLoaded += ReleaseOutsideMainline;
        }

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
            if (mode != LoadSceneMode.Single ||
                scene.name == KZSceneNames.Prologue || scene.name == KZSceneNames.ChapterOne)
                return;

            SceneManager.sceneLoaded -= ReleaseOutsideMainline;
            if (Instance != null)
            {
                Instance.SetActive(false);
                Object.Destroy(Instance);
            }
            Instance = null;
            reality = null;
            echo = null;
        }
    }
}
