using UnityEngine;

namespace KongZuo
{
    // Temporary prop labels keep the demo readable while final evidence art is supplied.
    public sealed class KZChapter02WorldLabel : MonoBehaviour
    {
        static Font chinese;
        void Awake()
        {
            if (chinese == null) chinese = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 42);
            var label = GetComponent<TextMesh>(); label.font = chinese;
            GetComponent<Renderer>().sharedMaterial = chinese.material;
        }
        void LateUpdate()
        {
            if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
        }
    }
}
