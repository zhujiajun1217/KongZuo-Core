#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class KZChapter02InteractionReview
{
    public static string LogFolder => Path.GetFullPath("Logs/Chapter02InteractionReview");

    public static void Audit()
    {
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
        var director = Object.FindFirstObjectByType<KZChapter02Director>();
        var view = director.player.GetComponentInChildren<Camera>();
        var eye = director.entry.position + Vector3.up * 1.62f;
        var report = new StringBuilder("Second chapter current scene interaction review\n");
        report.AppendLine("Entry " + director.entry.position + " / facing " + director.entry.eulerAngles);
        foreach (var id in new[] { "maintenance", "xuNote" })
        {
            var evidence = director.evidence.Single(item => item.evidenceId == id);
            var pickup = evidence.GetComponent<KZPickupItem>();
            var box = evidence.GetComponent<BoxCollider>();
            report.AppendLine(id + " position " + evidence.transform.position + " bounds " + box.bounds);
            report.AppendLine("distance " + pickup.EffectiveReach + " / visual root " + pickup.visualRoot.name);
            foreach (var renderer in pickup.Visuals)
                report.AppendLine("visual " + renderer.name + " enabled " + renderer.enabled +
                    " active " + renderer.gameObject.activeInHierarchy + " layer " + renderer.gameObject.layer);
            Vector3 direction = evidence.transform.position - eye;
            report.AppendLine("entry-view angle " + Vector3.Angle(director.entry.forward, direction));
        }
        var toolbox = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(item => item.name == "模型_侧台维修工具箱");
        Physics.SyncTransforms();
        var floor = Physics.RaycastAll(toolbox.position + Vector3.up * 2, Vector3.down, 4,
            ~0, QueryTriggerInteraction.Ignore).Where(hit => hit.normal.y > .8f &&
                hit.collider.GetComponentInParent<KZInteractable>() == null).OrderByDescending(hit => hit.point.y).First();
        report.AppendLine("Toolbox position " + toolbox.position + " / floor " + floor.point);
        var coat = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
            .Where(item => item.name.Contains("Garment") && item.bounds.center.x < -3.7f && item.bounds.center.z > 17)
            .Single();
        report.AppendLine("Coat renderer " + coat.name + " bounds " + coat.bounds);
        Directory.CreateDirectory(LogFolder);
        File.WriteAllText(Path.Combine(LogFolder, "scene-before.txt"), report.ToString());
    }
}
#endif
