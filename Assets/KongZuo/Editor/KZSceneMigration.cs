#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class KZSceneMigration
{
    public static string LogFolder => Path.GetFullPath("Logs/SceneMigration");
    public static readonly string[] ScenePaths = { KZSceneNames.ProloguePath, KZSceneNames.ChapterOnePath, KZSceneNames.ChapterTwoPath };

    [MenuItem("Tools/空座/迁移/整理场景并移动右侧通道钥匙")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先停止播放。");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("请先保存当前场景。");
        Directory.CreateDirectory(LogFolder);
        var report = new StringBuilder("Removed scene-only inactive prototypes after serialized-reference checks\n");
        foreach (string path in ScenePaths)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var candidates = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name.StartsWith("已移除_", StringComparison.Ordinal) ||
                    t.name.StartsWith("已停用_", StringComparison.Ordinal) || IsUnusedPrototype(t))
                .Where(t => t.parent == null || !t.parent.name.StartsWith("已移除_", StringComparison.Ordinal)).ToArray();
            foreach (var candidate in candidates)
            {
                if (candidate == null) continue;
                string reference = FindOutsideReference(scene, candidate);
                if (reference != null) { report.AppendLine("KEEP referenced " + candidate.name + " <- " + reference); continue; }
                // Source-prefab children are disabled overrides. Remove their unused
                // renderer/mesh components where Unity supports overrides, keeping GUIDs.
                if (PrefabUtility.IsPartOfPrefabInstance(candidate) &&
                    PrefabUtility.GetNearestPrefabInstanceRoot(candidate.gameObject) != candidate.gameObject)
                {
                    foreach (var renderer in candidate.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(renderer);
                    foreach (var filter in candidate.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(filter);
                    foreach (var collider in candidate.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                    report.AppendLine(scene.name + " REMOVE retired prefab mesh components " + candidate.name);
                }
                else
                {
                    report.AppendLine(scene.name + " DELETE " + candidate.name);
                    Object.DestroyImmediate(candidate.gameObject);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("保存失败 " + path);
        }
        KZChapter02ReachFix.Apply();
        AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(LogFolder, "cleanup.txt"), report.ToString());
    }

    private static bool IsUnusedPrototype(Transform t)
    {
        if (t.parent != null || PrefabUtility.IsPartOfPrefabInstance(t)) return false;
        if (t.GetComponentsInChildren<MonoBehaviour>(true).Length > 0 || t.GetComponentsInChildren<Light>(true).Length > 0) return false;
        var renderers = t.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0 || renderers.Any(r => r.enabled)) return false;
        return t.GetComponentsInChildren<Collider>(true).All(c => !c.enabled);
    }

    private static string FindOutsideReference(Scene scene, Transform candidate)
    {
        foreach (var root in scene.GetRootGameObjects())
        foreach (var component in root.GetComponentsInChildren<Component>(true))
        {
            if (component == null || component is Transform || component.transform.IsChildOf(candidate)) continue;
            var serialized = new SerializedObject(component);
            var property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                var target = property.objectReferenceValue;
                var transform = target is GameObject go ? go.transform : target is Component c ? c.transform : null;
                if (transform != null && transform.IsChildOf(candidate)) return component.name + "." + property.propertyPath;
            }
        }
        return null;
    }

    public static void Export()
    {
        Directory.CreateDirectory(LogFolder);
        string destination = Path.GetFullPath(Path.Combine("C:/Users/liuminglang/Documents/Codex/2026-11-19/c-users-liuminglang-desktop-kongzuo-core/outputs", "空座_场景迁移包_20261207"));
        Directory.CreateDirectory(destination);
        var roots = new[] { "Assets/KongZuo/Scripts", "Assets/KongZuo/Editor", "Assets/KongZuo/Scenes",
            "Assets/KongZuo/Resources", "Assets/KongZuo/Audio/Resources", "Assets/KongZuo/GlobalInteraction", "Assets/KongZuo/Chapter02",
            "Assets/KongZuo/SceneCleanup", "Assets/KongZuo/InteractionFeedback", "Assets/Settings", "Assets/glTFast-openupm" };
        var entries = roots.SelectMany(root => AssetDatabase.FindAssets("", new[] { root }))
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p)).Distinct().ToArray();
        var complete = AssetDatabase.GetDependencies(entries, true).Where(p => p.StartsWith("Assets/", StringComparison.Ordinal))
            .Where(p => !AssetDatabase.IsValidFolder(p)).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();
        if (complete.Any(IsLfsPointer))
            throw new IOException("迁移资源仍有 LFS 指针，请先下载实际资源。");
        AssetDatabase.ExportPackage(complete, Path.Combine(destination, "空座_三章完整场景迁移.unitypackage"), ExportPackageOptions.Default);
        var programRoots = new[] { "Assets/KongZuo/Scripts", "Assets/KongZuo/GlobalInteraction", "Assets/KongZuo/Resources", "Assets/KongZuo/Audio/Resources", "Assets/KongZuo/Chapter02", "Assets/KongZuo/SceneCleanup" };
        var program = programRoots.SelectMany(root => AssetDatabase.FindAssets("", new[] { root }))
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p) && !p.EndsWith(".unity", StringComparison.Ordinal)).ToArray();
        program = program.Concat(new[] { "Assets/KongZuo/Editor/KZProgressGuard.cs", "Assets/KongZuo/Editor/KZChapter02Debug.cs", "Assets/KongZuo/Editor/KZMigrationInstaller.cs" }).ToArray();
        program = AssetDatabase.GetDependencies(program, true).Where(p => p.StartsWith("Assets/", StringComparison.Ordinal))
            .Where(p => !AssetDatabase.IsValidFolder(p)).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();
        AssetDatabase.ExportPackage(program, Path.Combine(destination, "空座_程序与交互资源.unitypackage"), ExportPackageOptions.Default);
        File.WriteAllLines(Path.Combine(destination, "完整场景资源清单.txt"), complete);
        File.WriteAllLines(Path.Combine(destination, "程序资源清单.txt"), program);
        Directory.CreateDirectory(Path.Combine(destination, "配置参考"));
        foreach (string path in new[] { "ProjectSettings/ProjectVersion.txt", "ProjectSettings/EditorBuildSettings.asset", "ProjectSettings/GraphicsSettings.asset", "ProjectSettings/QualitySettings.asset", "Packages/manifest.json", "Packages/packages-lock.json" })
            File.Copy(path, Path.Combine(destination, "配置参考", Path.GetFileName(path)), true);
        Debug.Log("KZ_MIGRATION_EXPORT_OK " + destination + " full-assets=" + complete.Length + " program-assets=" + program.Length);
    }

    private static bool IsLfsPointer(string path)
    {
        if (new FileInfo(path).Length > 512) return false;
        return File.ReadAllText(path).StartsWith("version https://git-lfs.github.com/spec/v1", StringComparison.Ordinal);
    }

    public static void Audit()
    {
        Directory.CreateDirectory(LogFolder);
        var report = new StringBuilder("Scene migration object audit\n");
        foreach (string path in ScenePaths)
        {
            var scene = EditorSceneManager.OpenScene(path);
            report.AppendLine(path);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.activeSelf || root.GetComponentsInChildren<Renderer>(true).All(r => !r.enabled))
                    report.AppendLine("ROOT " + root.name + " active=" + root.activeSelf + " scripts=" + root.GetComponentsInChildren<MonoBehaviour>(true).Length);
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("已移除_", StringComparison.Ordinal) || t.name.StartsWith("已停用_", StringComparison.Ordinal))
                        report.AppendLine("RETIRED " + t.name + " prefab=" + PrefabUtility.IsPartOfPrefabInstance(t));
                    if (t.name == "H_StageStair_Right" || t.name == "H_StageStair_Left" || t.name == "K_EastLockedWorkDoor")
                        report.AppendLine("ANCHOR " + t.name + " " + t.position);
                }
            }
        }
        var deps = AssetDatabase.GetDependencies(ScenePaths, true).Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)).Distinct().ToArray();
        report.AppendLine("Scene dependencies=" + deps.Length + " bytes=" + deps.Where(File.Exists).Sum(p => new FileInfo(p).Length));
        File.WriteAllText(Path.Combine(LogFolder, "before.txt"), report.ToString());
    }
}
#endif
