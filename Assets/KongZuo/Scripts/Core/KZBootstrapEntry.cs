using UnityEngine;
using UnityEngine.SceneManagement;

namespace KongZuo
{
    public sealed class KZBootstrapEntry : MonoBehaviour
    {
        private void Start()
        {
            // Continue the saved chapter. The editor's guarded walkthrough supplies fresh progress.
            var session=KZGameSession.EnsureExists();
            if (!Application.CanStreamedLevelBeLoaded(KZSceneNames.Prologue))
            {
                Debug.LogError("[空座] 缺少序章场景；请先执行 空座/生成P0灰盒场景。");
                return;
            }
            KZBackgroundMusic.EnsurePlaying();
            bool chapterTwoStarted = session.HasFlag(KZChapter02Flags.Started);
            if (chapterTwoStarted && KZChapter02Progress.HasChapterOneEvidence(session.HasFlag))
                SceneManager.LoadScene(KZSceneNames.ChapterTwo);
            else if (chapterTwoStarted || session.HasFlag(KZFlags.PrologueDone))
                SceneManager.LoadScene(KZSceneNames.ChapterOne);
            else
                SceneManager.LoadScene(KZSceneNames.Prologue);
        }
    }
}
