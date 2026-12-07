#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// 试玩/自动测试期间的正式存档保护。
// 开始时把正式进度备份到磁盘；结束（或编辑器崩溃后的下一次启动）时恢复。
// 这样“独立试玩第二章”或回归测试在中途被杀死时，也不会把测试进度留在正式存档里。
public static class KZProgressGuard
{
    public const string SaveKey = "KongZuo.P0.Progress.v1";
    static string Folder => Path.Combine("Logs", "ProgressGuard");
    static string Marker => Path.Combine(Folder, "active-guard.txt");
    static string BackupFile => Path.Combine(Folder, "backup-latest.json");

    public static void Begin(string tag)
    {
        RestoreIfOrphaned();
        if (SessionState.GetBool("KZ.Guard.Active", false))
            throw new System.InvalidOperationException("请先结束当前隔离试玩或测试，再启动新的流程。");
        Directory.CreateDirectory(Folder);
        File.WriteAllText(BackupFile, PlayerPrefs.GetString(SaveKey, ""));
        File.WriteAllText(Marker, tag + "\n" + (PlayerPrefs.HasKey(SaveKey) ? "1" : "0"));
        SessionState.SetString("KZ.Guard.Backup", PlayerPrefs.GetString(SaveKey, ""));
        SessionState.SetBool("KZ.Guard.Had", PlayerPrefs.HasKey(SaveKey));
        SessionState.SetBool("KZ.Guard.Active", true);
    }

    public static void End()
    {
        if (!SessionState.GetBool("KZ.Guard.Active", false)) return;
        if (SessionState.GetBool("KZ.Guard.Had", false))
            PlayerPrefs.SetString(SaveKey, SessionState.GetString("KZ.Guard.Backup", ""));
        else PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        SessionState.SetBool("KZ.Guard.Active", false);
        if (File.Exists(Marker)) File.Delete(Marker);
    }

    // 编辑器启动或脚本重载时调用。上一次会话若带着未恢复的备份退出（崩溃/被杀），
    // 这里把正式存档还原回去。同一会话内的域重载（Active 仍为 true）不会触发。
    public static void RestoreIfOrphaned()
    {
        if (!File.Exists(Marker)) return;
        if (SessionState.GetBool("KZ.Guard.Active", false)) return;
        string[] lines = File.ReadAllLines(Marker);
        string had = lines.Length > 1 ? lines[1] : "0";
        string backup = File.Exists(BackupFile) ? File.ReadAllText(BackupFile) : "";
        if (had == "1") PlayerPrefs.SetString(SaveKey, backup); else PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        File.Delete(Marker);
        Debug.LogWarning("[空座] 检测到上次试玩/测试未正常恢复存档，已从 " + Folder + " 还原正式进度。");
    }
}

[InitializeOnLoad]
internal static class KZProgressGuardInit
{
    static KZProgressGuardInit() => KZProgressGuard.RestoreIfOrphaned();
}
#endif
