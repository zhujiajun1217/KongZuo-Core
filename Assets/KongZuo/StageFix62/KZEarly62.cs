using UnityEngine;

namespace KongZuo
{
    // The player's normal Update and the original clip always see the unmodified pose.
    [DefaultExecutionOrder(-30200),DisallowMultipleComponent]
    internal sealed class KZEarly62 : MonoBehaviour
    {
        Camera saved;
        Vector3 position;
        Quaternion rotation;
        float lens;
        internal readonly KZPose62 body = new KZPose62();
        internal static KZEarly62 Get(GameObject host)
        {
            var early=host.GetComponent<KZEarly62>();
            return early ? early : host.AddComponent<KZEarly62>();
        }
        internal void Capture(Camera cam)
        {
            if(saved) Release();
            saved=cam;
            position=cam.transform.localPosition;
            rotation=cam.transform.localRotation;
            lens=cam.fieldOfView;
        }
        internal void Release()
        {
            if (!saved) return;
            saved.transform.localPosition=position;
            saved.transform.localRotation=rotation;
            saved.fieldOfView=lens;
            saved=null;
        }
        void Update() { Release(); body.Restore(); }
        void OnDisable() { Release(); body.Restore(); }
    }
}
