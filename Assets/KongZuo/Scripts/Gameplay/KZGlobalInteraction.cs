using UnityEngine;
using UnityEngine.SceneManagement;

namespace KongZuo
{
    // Scene-agnostic entry. Uses the existing player, camera, HUD and session.
    public static class KZGlobalInteraction
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;
            Configure(SceneManager.GetActiveScene());
        }
        static void Loaded(Scene s,LoadSceneMode mode)=>Configure(s);
        public static void Configure(Scene scene)
        {
            foreach(var root in scene.GetRootGameObjects())
            foreach(var player in root.GetComponentsInChildren<KZFirstPersonPlayer>(true))
            {
                var camera=player.GetComponentInChildren<Camera>(true);if(camera==null)continue;
                if(player.GetComponent<KZHandInteraction>()==null)
                {
                    var prefab=Resources.Load<GameObject>("KZHands/第一人称临时骨骼手臂");
                    if(prefab==null){Debug.LogWarning("[空座] 尚未安装全局手持资源。");continue;}
                    var rig=Object.Instantiate(prefab,camera.transform);
                    var driver=player.gameObject.AddComponent<KZHandInteraction>();
                    driver.view=camera;driver.hands=rig.GetComponent<KZFirstPersonHands>();
                    driver.catalog=Resources.Load<KZItemCatalog>("KZHands/全局物品目录");
                    driver.InitializeView();
                }
                if(player.GetComponent<KZInventoryUI>()==null)player.gameObject.AddComponent<KZInventoryUI>();
            }
        }
    }
}
