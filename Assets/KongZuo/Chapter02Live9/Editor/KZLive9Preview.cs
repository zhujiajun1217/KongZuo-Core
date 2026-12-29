#if UNITY_EDITOR
using System;
using System.Linq;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class KZLive9Preview
{
    const string Active = "KZ.C2.Live9.Standalone";
    const string Menu = "Tools/空座/第二章/预览化妆间双人演出 V9";
    const string Path = "Assets/KongZuo/Chapter02Live9/Resources/KZLiveV9/";
    static double readyAt;

    // The guarded preview needs only flags. KZGameSession accepts absent files and inventory.
    [Serializable]
    sealed class PreviewProgress
    {
        public string[] flags;
    }
    static KZLive9Preview()
    {
        EditorApplication.playModeStateChanged += Changed;
    }
    static void CheckImport()
    {
        string path = Path + "KZ_Pair_Live9.fbx";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var sound = AssetDatabase.LoadAssetAtPath<AudioClip>(Path+"KZ_Dialogue_V9.wav");
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c =>
            !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase)
            && Mathf.Abs(c.frameRate - 60f) < .1f && Mathf.Abs(c.length-29.5f) < .04f);
        if (!prefab || !sound || !clip || Mathf.Abs(sound.length-29.5f) > .03f)
            throw new InvalidOperationException("V9 配音或双人动画不完整。请确认已复制整个 Chapter02Live9 文件夹，并等待 Unity 导入完成。");
        var names = AnimationUtility.GetCurveBindings(clip).Select(b=>b.propertyName).ToArray();
        foreach (var group in new[]{"V9_Cap_", "V9_Contact_", "V9_Elbow_"})
            if (!names.Any(n=>n.Contains(group)))
                throw new InvalidOperationException("缺少形变动画 " + group + "，请检查 FBX 和随包的 .meta 文件。");
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(KZSceneNames.ChapterTwoPath))
            throw new InvalidOperationException("未找到项目第二章场景 " + KZSceneNames.ChapterTwoPath);
        Debug.Log("[空座 V9] 导入检查通过。60 fps 双人动画、袖口、手部接触修正和配音均已识别。");
    }

    [MenuItem(Menu)]
    static void Start()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        CheckImport();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        KZProgressGuard.Begin("chapter2-live9-preview");
        try
        {
            SessionState.SetBool(Active,true);
            // Keep the same prerequisites as the chapter demo and enter in replay mode.
            // The overload that accepts chapter flags is private to KZChapter02Debug.
            var preview = new PreviewProgress
            {
                flags = new[]
                {
                    KZFlags.PrologueDone, KZFlags.ChapterOneDone,
                    KZFlags.EchoFinished, KZFlags.RelicIdentified,
                    KZChapter02Flags.Started, KZChapter02Flags.Open,
                    KZChapter02Flags.Voucher, KZChapter02Flags.Letter,
                    KZChapter02Flags.Argument
                }
            };
            PlayerPrefs.SetString(KZProgressGuard.SaveKey, JsonUtility.ToJson(preview));
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
            EditorApplication.isPlaying = true;
        }
        catch { Restore(); throw; }
    }
    static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Active,false)) return;
        if (state==PlayModeStateChange.EnteredEditMode) Restore();
        else if (state==PlayModeStateChange.EnteredPlayMode)
        {
            readyAt = EditorApplication.timeSinceStartup + .8;
            EditorApplication.update -= PlayOnce;
            EditorApplication.update += PlayOnce;
            var gameView=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameView != null) EditorWindow.GetWindow(gameView).Focus();
        }
        else if (state==PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= PlayOnce;
    }
    static void PlayOnce()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Active,false)) return;
        if (EditorApplication.timeSinceStartup < readyAt || !Application.isFocused) return;
        var d = KZChapter02Director.Current;
        if (!d || !d.actors || d.Progress?.CanArgument!=true || d.IsBusy || KZHud.IsModal)
        {
            if (EditorApplication.timeSinceStartup - readyAt < 12) return;
            Debug.LogError("[空座 V9] 第二章预览未能启动，请查看 Console 内场景初始化错误。");
            EditorApplication.update -= PlayOnce;
            EditorApplication.isPlaying = false;
            return;
        }
        EditorApplication.update -= PlayOnce;
        d.BeginEcho(false);
    }
    static void Restore()
    {
        EditorApplication.update -= PlayOnce;
        SessionState.SetBool(Active,false);
        KZProgressGuard.End();
    }
}
#endif
