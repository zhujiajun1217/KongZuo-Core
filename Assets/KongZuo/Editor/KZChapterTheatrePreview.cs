using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class KZChapterTheatrePreview
{
    private const string PrefabPath = "Assets/KongZuo/Resources/KZMainlineTheatre.prefab";
    private static GameObject preview;

    static KZChapterTheatrePreview()
    {
        EditorApplication.delayCall += Refresh;
        EditorSceneManager.sceneOpened += (_, _) => Refresh();
        EditorSceneManager.sceneClosed += _ => Refresh();
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += RemovePreview;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
            RemovePreview();
        else if (state == PlayModeStateChange.EnteredEditMode)
            Refresh();
    }

    private static void Refresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        Scene chapter = SceneManager.GetSceneByPath(KZSceneNames.ChapterOnePath);
        if (!chapter.isLoaded) chapter = SceneManager.GetSceneByPath(KZSceneNames.ChapterTwoPath);
        Scene prologue = SceneManager.GetSceneByPath(KZSceneNames.ProloguePath);
        if (!chapter.isLoaded || prologue.isLoaded)
        {
            RemovePreview();
            return;
        }

        if (preview != null && preview.scene == chapter) return;
        RemovePreview();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) return;

        preview = Object.Instantiate(prefab);
        preview.name = "KZ_MainlineTheatre (Editor Preview)";
        preview.hideFlags = HideFlags.DontSaveInEditor | HideFlags.NotEditable;
        if (chapter.name == KZSceneNames.ChapterTwo)
        {
            // The chapter supplies its own shell with open backstage doorways.
            var building = preview.transform.Find("Reality2004/KZ_OperaHouse_P0_V03_From11_Integrated");
            if (building != null)
                foreach (var collider in building.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
            foreach (GameObject group in KZMainlineTheatre.ChapterTwoBackstageGroups(preview))
                group.SetActive(false);
        }
        SceneManager.MoveGameObjectToScene(preview, chapter);
        SceneView.RepaintAll();
    }

    private static void RemovePreview()
    {
        if (preview != null)
            Object.DestroyImmediate(preview);
        preview = null;
    }
}

