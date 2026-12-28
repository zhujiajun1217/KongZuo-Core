#if UNITY_EDITOR
using System;
using System.Linq;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class KZChapter02Debug
{
    const string Key="KZ.C2.ManualDemo", Save="KongZuo.P0.Progress.v1";
    const string EastPreviewKey = "KZ.C2.EastDoorPreview";
    static double startEastPreviewAt;
    [Serializable] sealed class Progress { public string[] flags; public Read[] files; public KZInventoryRecord[] inventory; }
    [Serializable] sealed class Read { public string title,body; }
    static KZChapter02Debug(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("Tools/空座/第二章/独立试玩第二章（退出恢复原进度）")]
    public static void StartDemo()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        KZProgressGuard.Begin("standalone-chapter2");SessionState.SetBool(Key,true);
        SetStandaloneProgress();
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);EditorApplication.isPlaying=true;
    }

    [MenuItem("Tools/空座/第二章/预览东门残响 #F8")]
    public static void PreviewEastDoor()
    {
        if (EditorApplication.isPlaying)
        {
            if (!SessionState.GetBool(EastPreviewKey, false)) return;
            KZChapter02Director.Current?.ExitReplay();
            startEastPreviewAt = EditorApplication.timeSinceStartup + .6;
            FocusGameView();
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        KZProgressGuard.Begin("east-door-preview");
        try
        {
            SessionState.SetBool(Key, true);
            SessionState.SetBool(EastPreviewKey, true);
            SetStandaloneProgress(KZChapter02Flags.Core.Concat(new[]
            {
                KZChapter02Flags.Started, KZChapter02Flags.Open, KZChapter02Flags.East
            }));
            EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
            FocusGameView();
            EditorApplication.isPlaying = true;
        }
        catch
        {
            StopDemo();
            throw;
        }
    }

    static void FocusGameView()
    {
        var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (type != null) EditorWindow.GetWindow(type).Focus();
    }

    static void UpdateEastPreview()
    {
        var demo = KZChapter02Director.Current;
        if (demo == null || !demo.doorView || !demo.player || demo.Progress?.CoreReady != true)
        {
            EditorApplication.update -= UpdateEastPreview;
            Debug.LogError("[空座] 东门预览缺少第二章导演、观察点或试玩进度。");
            return;
        }
        if (demo.IsBusy || !Application.isFocused)
        {
            startEastPreviewAt = EditorApplication.timeSinceStartup + 1.5;
            return;
        }
        if (EditorApplication.timeSinceStartup < startEastPreviewAt || KZHud.IsModal) return;
        demo.player.TeleportView(demo.doorView.position, demo.doorView.rotation);
        demo.BeginEcho(true);
        if (demo.IsEcho) Debug.Log("[空座] 正在预览第二章东门火场残响。");
    }

    [MenuItem("Tools/空座/连续试玩/从序章开始（退出恢复正式进度）")]
    public static void StartFromPrologue()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        KZProgressGuard.Begin("prologue-through-chapter2");
        SessionState.SetBool(Key, true);
        SetFreshProgress();
        EditorSceneManager.OpenScene(KZSceneNames.BootstrapPath);
        EditorApplication.isPlaying = true;
    }

    internal static void SetFreshProgress()
    {
        PlayerPrefs.SetString(Save, JsonUtility.ToJson(new Progress
        {
            flags = Array.Empty<string>(),
            files = Array.Empty<Read>(),
            inventory = Array.Empty<KZInventoryRecord>()
        }));
        PlayerPrefs.Save();
    }
    internal static void SetStandaloneProgress() => SetStandaloneProgress(Array.Empty<string>());

    static void SetStandaloneProgress(System.Collections.Generic.IEnumerable<string> chapterTwoFlags)
    {
        PlayerPrefs.SetString(Save, JsonUtility.ToJson(new Progress
        {
            flags = new[] { KZFlags.PrologueDone, KZFlags.ChapterOneDone, KZFlags.EchoFinished, KZFlags.RelicIdentified }
                .Concat(chapterTwoFlags).ToArray(),
            files = Array.Empty<Read>(),
            inventory = Array.Empty<KZInventoryRecord>()
        }));
        PlayerPrefs.Save();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))
        {
            var demo=UnityEngine.Object.FindFirstObjectByType<KZChapter02Director>();
            if(demo!=null)demo.photoFile="Chapter02-demo-east-lock.png";
            if (SessionState.GetBool(EastPreviewKey, false))
            {
                startEastPreviewAt = EditorApplication.timeSinceStartup + 1.5;
                EditorApplication.update += UpdateEastPreview;
                FocusGameView();
            }
        }
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool(Key,false))return;
        StopDemo();
    }

    static void StopDemo()
    {
        EditorApplication.update -= UpdateEastPreview;
        KZProgressGuard.End();
        SessionState.SetBool(EastPreviewKey, false);
        SessionState.SetBool(Key, false);
    }
}
#endif
