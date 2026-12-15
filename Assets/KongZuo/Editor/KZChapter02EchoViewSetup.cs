#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// 在东侧通廊内计算一个能完整看到“沈芸跑向东门→拧门闩→敲门→门未开”的安全观察点，
// 写入场景并赋给导演的 doorView（序列化 Transform）。幂等：重复运行会复用同名对象并重算位置。
public static class KZChapter02EchoViewSetup
{
    public static string LogFolder => Path.GetFullPath("Logs/Chapter02EchoView");
    const string ViewName = "观察点_东门残响";

    [MenuItem("Tools/空座/修复/第二章东门残响观察点")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.Exception("先停止播放。");
        var setup = EditorSceneManager.GetSceneManagerSetup();
        var scene = EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
        var director = Object.FindFirstObjectByType<KZChapter02Director>();
        var view = Build(director);
        EditorUtility.SetDirty(view);
        EditorUtility.SetDirty(director);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        if (setup.Any(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
    }

    // 场景已打开时直接构建；由 KZChapter02ReachFix.Apply 一并调用。
    internal static Transform Build(KZChapter02Director director)
    {
        var actors = director.actors;
        var east = actors.eastOrigin;
        var eastLock = director.eastLock;
        var camera = director.player.GetComponentInChildren<Camera>();
        var door = eastLock.GetComponent<Collider>().bounds.center + Vector3.up * 1.1f;
        var runStart = east.TransformPoint(-3f, 0f, 0f);
        var mid = east.TransformPoint(-1.8f, .9f, 0f);
        var latch = east.TransformPoint(.4f, 1.05f, 0f);
        var knock = east.TransformPoint(.4f, 1.35f, 0f);
        float near = camera.nearClipPlane;
        float halfFov = Mathf.Atan(Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * camera.aspect) * Mathf.Rad2Deg;

        var report = new StringBuilder("East echo vantage setup\n");
        report.AppendLine($"door={door} runStart={runStart} latch={latch} knock={knock} near={near} halfFov={halfFov:F1}");
        var forward = Vector3.ProjectOnPlane(runStart - door, Vector3.up).normalized;
        var right = Quaternion.LookRotation(forward) * Vector3.right;
        var aim = (latch + knock + door) / 3f;

        Vector3 chosen = default; Quaternion chosenRot = default; bool found = false;
        foreach (float distance in new[] { 5.2f, 4.6f, 4f, 3.4f, 2.8f })
        {
            if (found) break;
            foreach (float side in new[] { 1.1f, .8f, -.8f, -1.1f, .4f, -.4f, 0f })
            {
                if (found) break;
                foreach (float height in new[] { 1.62f, 1.5f })
                {
                    if (found) break;
                    var probe = door + forward * distance + right * side;
                    var floor = Physics.RaycastAll(probe + Vector3.up * 3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore)
                        .Where(h => h.normal.y > .8f && !h.collider.GetComponentInParent<KZInteractable>())
                        .OrderByDescending(h => h.point.y).FirstOrDefault();
                    if (floor.collider == null) continue;
                    var pos = floor.point + Vector3.up * height;
                    if (!SelfClear(pos)) continue;
                    var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(aim - pos, Vector3.up).normalized, Vector3.up);
                    if (!Sees(pos, rot, door, halfFov) || !Sees(pos, rot, runStart, halfFov) ||
                        !Sees(pos, rot, mid, halfFov) || !Sees(pos, rot, latch, halfFov) ||
                        !Sees(pos, rot, knock, halfFov)) continue;
                    if (DistanceToSegment(pos, runStart, door) < 1f) continue;
                    chosen = pos; chosenRot = rot; found = true;
                    report.AppendLine($"chosen distance={distance} side={side} height={height}");
                }
            }
        }
        if (!found)
        {
            Directory.CreateDirectory(LogFolder);
            File.WriteAllText(Path.Combine(LogFolder, "setup.txt"), report.ToString());
            throw new System.InvalidOperationException("东门通廊内没有满足取景与净空要求的观察点，详见 Logs/Chapter02EchoView/setup.txt。");
        }

        var view = director.doorView != null && director.doorView.name == ViewName ? director.doorView : null;
        if (view == null)
        {
            var old = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == ViewName);
            view = old != null ? old : new GameObject(ViewName).transform;
        }
        view.SetPositionAndRotation(chosen, chosenRot);
        director.doorView = view;
        report.AppendLine($"view pos={chosen} rot={chosenRot.eulerAngles}");
        Directory.CreateDirectory(LogFolder);
        File.WriteAllText(Path.Combine(LogFolder, "setup.txt"), report.ToString());
        return view;
    }

    // 观察点自身不能嵌进墙体或道具；贴近地板/道具但不遮挡取景的小物件允许存在。
    static bool SelfClear(Vector3 pos)
    {
        foreach (var col in Physics.OverlapSphere(pos, .22f, ~0, QueryTriggerInteraction.Ignore))
            if (!col.GetComponentInParent<KZInteractable>() && col.GetComponentInParent<KZFirstPersonPlayer>() == null)
                return false;
        return true;
    }

    static bool Sees(Vector3 eye, Quaternion rot, Vector3 target, float halfFov)
    {
        var delta = target - eye;
        float dist = delta.magnitude;
        if (Vector3.Angle(rot * Vector3.forward, delta) > halfFov * .9f) return false;
        if (Physics.Raycast(eye, delta, out var hit, dist, ~0, QueryTriggerInteraction.Ignore) &&
            hit.distance < dist - .35f) return false;
        return true;
    }

    static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        var pa = Vector3.ProjectOnPlane(a, Vector3.up); var pb = Vector3.ProjectOnPlane(b, Vector3.up);
        var p = Vector3.ProjectOnPlane(point, Vector3.up);
        var ab = pb - pa;
        float t = Mathf.Clamp01(Vector3.Dot(p - pa, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
        return Vector3.Distance(p, pa + ab * t);
    }
}
#endif
