using UnityEngine;

namespace KongZuo
{
    [DisallowMultipleComponent]
    public sealed class KZChapter02Evidence : MonoBehaviour
    {
        [Header("剧情证物（碰撞箱名称为中文）")]
        public string evidenceId;
        public KZChapter02Director director;
        public void Inspect()
        {
            if (director != null) director.Inspect(this);
        }
    }
}
