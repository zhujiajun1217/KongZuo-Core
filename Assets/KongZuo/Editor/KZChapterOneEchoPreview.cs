#if UNITY_EDITOR
using System;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class KZChapterOneEchoPreview
{
    private const string MenuPath = "Tools/空座/第一章/直接播放观众厅残响";
    private const string PreviewKey = "KZ.ChapterOneEchoPreview";
    private const string OldSceneKey = PreviewKey + ".Scene";
    private static double startDeadline;

    static KZChapterOneEchoPreview()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem(MenuPath, true)]
    private static bool CanStart() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(MenuPath)]
    public static void Start()
    {
        if (!CanStart() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string previousScene = SceneManager.GetActiveScene().path;
        KZProgressGuard.Begin(PreviewKey);
        try
        {
            KZChapter02Debug.SetFreshProgress();
            // Set only the prerequisites for the existing seat interaction.
            PlayerPrefs.SetString(KZProgressGuard.SaveKey, JsonUtility.ToJson(new PreviewProgress()));
            PlayerPrefs.Save();
            SessionState.SetString(OldSceneKey, previousScene);
            SessionState.SetBool(PreviewKey, true);
            EditorSceneManager.OpenScene(KZSceneNames.ChapterOnePath);
            EditorApplication.isPlaying = true;
        }
        catch
        {
            RestoreProgress();
            throw;
        }
    }

    [Serializable]
    private sealed class PreviewProgress
    {
        public string[] flags = { KZFlags.ChapterOneStarted, KZFlags.RelicIdentified };
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(PreviewKey, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameView != null) EditorWindow.GetWindow(gameView).Focus();
            startDeadline = EditorApplication.timeSinceStartup + 15;
            EditorApplication.update += StartEcho;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            string previousScene = SessionState.GetString(OldSceneKey, "");
            RestoreProgress();
            if (!string.IsNullOrEmpty(previousScene) && previousScene != KZSceneNames.ChapterOnePath)
                EditorSceneManager.OpenScene(previousScene);
        }
    }

    private static void StartEcho()
    {
        var story = KZStoryDirector.Current;
        if (story != null && !story.isPrologue && !KZHud.IsModal)
        {
            foreach (var item in UnityEngine.Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None))
            {
                if (item.action != KZActionKind.Seat07 || !item.isActiveAndEnabled) continue;
                story.Handle(item);
                if (story.IsBusy)
                {
                    EditorApplication.update -= StartEcho;
                    return;
                }
                break;
            }
        }
        if (EditorApplication.timeSinceStartup < startDeadline) return;
        EditorApplication.update -= StartEcho;
        Debug.LogError("无法启动第一章残响：请检查第一章场景的七号座交互。");
        EditorApplication.isPlaying = false;
    }

    private static void RestoreProgress()
    {
        EditorApplication.update -= StartEcho;
        KZProgressGuard.End();
        SessionState.EraseBool(PreviewKey);
        SessionState.EraseString(OldSceneKey);
    }
}
#endif
