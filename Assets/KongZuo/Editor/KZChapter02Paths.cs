#if UNITY_EDITOR
using System.IO;
public static class KZChapter02Paths
{
    public static string Report(string name){Directory.CreateDirectory("Logs/Chapter02");return Path.GetFullPath("Logs/Chapter02/"+name);}
}
#endif
