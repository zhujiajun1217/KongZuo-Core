using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KongZuo
{
    public static class KZSharedTheatre
    {
        private static AsyncOperation load;
        public static Transform Root { get; private set; }
        public static bool IsLoading => load != null && !load.isDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Root = null;
            load = null;
        }

        public static IEnumerator EnsureLoaded()
        {
            if (Root != null) yield break;

            Scene scene = SceneManager.GetSceneByName(KZSceneNames.SharedTheatre);
            if (scene.isLoaded)
            {
                KeepTheatre(scene);
                yield break;
            }

            if (load == null)
            {
                if (!Application.CanStreamedLevelBeLoaded(KZSceneNames.SharedTheatre))
                {
                    Debug.LogError("[KongZuo] SharedTheatre is missing from the build scene list.");
                    yield break;
                }

                SceneManager.sceneLoaded += OnSceneLoaded;
                load = SceneManager.LoadSceneAsync(KZSceneNames.SharedTheatre, LoadSceneMode.Additive);
            }

            yield return load;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != KZSceneNames.SharedTheatre) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            KeepTheatre(scene);
        }

        private static void KeepTheatre(Scene scene)
        {
            GameObject[] scenery = scene.GetRootGameObjects();
            var host = new GameObject("KZ_SharedTheatre");
            Object.DontDestroyOnLoad(host);
            Root = host.transform;
            foreach (GameObject item in scenery)
            {
                Object.DontDestroyOnLoad(item);
                item.transform.SetParent(Root, true);
            }
        }
    }
}
