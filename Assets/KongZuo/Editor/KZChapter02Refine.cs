#if UNITY_EDITOR
// Compatibility entry for old batch scripts. The current binding pass uses real
// stage/door/model anchors and keeps existing completed scene edits.
public static class KZChapter02Refine
{
    public static void RefineThenPlay(){Run();KZChapter02Tests.CommandLine();}
    public static void Run(){KZSceneObjectCleanup.Apply();}
}
#endif
