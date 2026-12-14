#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class KZSideCurtainRemoval
{
    const string MeshGuid = "a64fae5837da99f418f07da61f21d532";
    const string RetiredName = "已移除_左右侧台帘片_无剧情用途";

    [MenuItem("Tools/空座/场景清理/移除左右侧台红色帘片")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请先停止播放。");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("请先保存当前场景。");
        string logs = Path.GetFullPath("Logs/SideCurtainRemoval");
        string backup = Path.Combine(logs, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(backup);
        var report = new StringBuilder("Remove paired decorative side curtains; source assets and GUIDs unchanged.\n");
        try
        {
            foreach (string path in KZInteractionFeedbackFix.Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path);
                var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(f => f.gameObject.scene == scene && f.sharedMesh != null &&
                        AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(f.sharedMesh)) == MeshGuid).ToArray();
                if (filters.Length != 1) throw new Exception(path + ": expected exactly one paired curtain mesh, found " + filters.Length);
                var filter = filters[0];
                var target = filter.gameObject;
                if (target.GetComponentsInChildren<MonoBehaviour>(true).Length != 0 || target.transform.childCount != 0)
                    throw new Exception(path + ": target has unexpected scripts or descendants; preserve it.");
                // Importers duplicate vertices at hard normals/UV seams; use topology and bounds instead.
                if (filter.sharedMesh.triangles.Length != 72 ||
                    Vector3.Distance(filter.sharedMesh.bounds.size, new Vector3(17.57f, 1.2f, 1.08f)) > .02f)
                    throw new Exception(path + ": curtain geometry changed; manual review required.");
                // Confirm no story component stores a reference to this decorative object.
                foreach (var script in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var so = new SerializedObject(script);
                    var property = so.GetIterator();
                    while (property.Next(true))
                        if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue != null &&
                            (property.objectReferenceValue == target ||
                             property.objectReferenceValue is Component component && component.gameObject == target))
                            throw new Exception(path + ": referenced by " + script.name + "." + property.propertyPath);
                }
                int interactions = Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None).Length;
                File.Copy(path, Path.Combine(backup, Path.GetFileName(path)), false);
                // An instance override retires both panels without unpacking/rebuilding the building prefab.
                target.SetActive(false);
                target.name = RetiredName;
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Cannot save " + path);
                EditorSceneManager.OpenScene(path);
                var restored = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(f => f.sharedMesh != null && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(f.sharedMesh)) == MeshGuid);
                if (restored.gameObject.activeSelf || restored.name != RetiredName)
                    throw new Exception(path + ": retirement did not survive scene reload.");
                if (Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None).Length != interactions)
                    throw new Exception(path + ": active story interactions changed.");
                report.AppendLine("PASS " + path + ": both panels hidden, interaction count preserved, scene reload verified.");
            }
            report.AppendLine("Backup: " + backup);
            report.AppendLine("No PlayMode or manual visual verification performed.");
        }
        finally
        {
            File.WriteAllText(Path.Combine(logs, "result.txt"), report.ToString(), Encoding.UTF8);
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
        Debug.Log(report.ToString());
    }

    public static void CommandLine()
    {
        try { Apply(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
#endif
