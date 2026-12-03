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
    [Serializable] sealed class Progress { public string[] flags; public Read[] files; public KZInventoryRecord[] inventory; }
    [Serializable] sealed class Read { public string title,body; }
    static KZChapter02Debug(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("Tools/空座/第二章/独立试玩第二章（退出恢复原进度）")]
    public static void StartDemo()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        SessionState.SetString(Key+"Save",PlayerPrefs.GetString(Save,""));SessionState.SetBool(Key+"Had",PlayerPrefs.HasKey(Save));SessionState.SetBool(Key,true);
        PlayerPrefs.SetString(Save,JsonUtility.ToJson(new Progress{flags=new[]{KZFlags.PrologueDone,KZFlags.ChapterOneDone,KZFlags.EchoFinished,KZFlags.RelicIdentified},files=Array.Empty<Read>(),inventory=Array.Empty<KZInventoryRecord>()}));PlayerPrefs.Save();
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))
        {
            var demo=UnityEngine.Object.FindFirstObjectByType<KZChapter02Director>();
            if(demo!=null)demo.photoFile="Chapter02-demo-east-lock.png";
        }
        if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool(Key,false))return;
        if(SessionState.GetBool(Key+"Had",false))PlayerPrefs.SetString(Save,SessionState.GetString(Key+"Save",""));else PlayerPrefs.DeleteKey(Save);
        PlayerPrefs.Save();SessionState.SetBool(Key,false);
    }
}
#endif
