#if UNITY_EDITOR
using System;
using System.Linq;
using System.IO;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class KZMigrationInstaller
{
    public static void ValidateImport()
    {
        RegisterScenes();
        var report = new StringBuilder("Imported Unity package static scene validation\n");
        foreach (string path in new[] { KZSceneNames.ProloguePath, KZSceneNames.ChapterOnePath, KZSceneNames.ChapterTwoPath })
        {
            var scene = EditorSceneManager.OpenScene(path);
            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                    throw new InvalidOperationException("Missing script after import " + t.name);
                foreach (var renderer in t.GetComponents<Renderer>())
                    if (renderer.sharedMaterials.Any(material => material == null || material.shader == null || !material.shader.isSupported))
                        throw new InvalidOperationException("Missing/unsupported material after import " + t.name);
            }
            var players = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<KZFirstPersonPlayer>(true)).ToArray();
            if (players.Length != 1) throw new InvalidOperationException("Expected one player after import " + path);
            var driver = players[0].GetComponent<KZHandInteraction>();
            if (driver == null || driver.catalog == null || driver.hands == null) throw new InvalidOperationException("Missing global interaction references " + path);
            var chapter = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<KZChapter02Director>(true)).FirstOrDefault();
            if (chapter != null)
            {
                if (chapter.gatePivot == null || chapter.doorView == null || chapter.data == null || chapter.eastLock == null)
                    throw new InvalidOperationException("Missing serialized chapter references");
                var key = chapter.evidence.Single(item => item.evidenceId == "maintenance");
                if (key.transform.position.x < 7f) throw new InvalidOperationException("Imported key is not in the right stage passage");
                report.AppendLine("PASS right passage key " + key.transform.position);
            }
            report.AppendLine("PASS scene, player, global interaction and materials " + path);
        }
        if (Resources.Load<AudioClip>("KZBackgroundMusic") == null || Resources.Load<TextAsset>("KongZuoTitle/TitleCamera") == null)
            throw new InvalidOperationException("Missing dynamically loaded audio/title resources");
        report.AppendLine("PASS dynamic Resources assets");
        Directory.CreateDirectory("Logs/SceneMigration");
        File.WriteAllText("Logs/SceneMigration/import-validation.txt", report.ToString());
        Debug.Log("KZ_MIGRATION_IMPORT_OK");
    }

    [MenuItem("Tools/空座/迁移/登记导入的三章场景")]
    public static void RegisterScenes()
    {
        var paths = new[] { KZSceneNames.BootstrapPath, KZSceneNames.ProloguePath, KZSceneNames.ChapterOnePath, KZSceneNames.ChapterTwoPath };
        if (paths.Any(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null))
            throw new InvalidOperationException("请先导入三章完整场景迁移包，再登记场景。");
        var scenes = EditorBuildSettings.scenes.Where(scene => !paths.Contains(scene.path)).ToList();
        scenes.InsertRange(0, paths.Select(path => new EditorBuildSettingsScene(path, true)));
        EditorBuildSettings.scenes = scenes.ToArray();
        if (GraphicsSettings.defaultRenderPipeline == null)
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pipeline != null) GraphicsSettings.defaultRenderPipeline = pipeline;
        }
        Debug.Log("空座场景登记完成。可用 Tools/空座/连续试玩/从序章开始，或打开00_Bootstrap续玩。");
    }
}
#endif
