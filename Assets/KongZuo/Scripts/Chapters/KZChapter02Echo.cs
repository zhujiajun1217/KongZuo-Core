using UnityEngine;

namespace KongZuo
{
    // Explicit temporary actors. Animation can be replaced without changing story flags.
    public sealed class KZChapter02Echo : MonoBehaviour
    {
        public Transform shen, xu, shenWrist, xuHand, bag;
        public Transform argumentOrigin, eastOrigin;
        Vector3 fromShen, fromXu, wristLocal, handLocal;
        bool atDoor;
        public void Prepare(bool east)
        {
            atDoor = east;
            transform.SetPositionAndRotation((east ? eastOrigin : argumentOrigin).position,
                (east ? eastOrigin : argumentOrigin).rotation);
            gameObject.SetActive(true);
            shen.localPosition = east ? new Vector3(-3, 0, 0) : new Vector3(-.7f, 0, 0);
            xu.localPosition = new Vector3(1.2f, 0, -1.4f);
            xu.gameObject.SetActive(!east);
            wristLocal = new Vector3(.32f, 1.05f, 0);
            handLocal = new Vector3(-.32f, 1.05f, 0);
            shenWrist.localPosition = wristLocal; xuHand.localPosition = handLocal;
            bag.gameObject.SetActive(!east);
        }
        public void BeginBeat(KZChapter02Motion motion)
        { fromShen = shen.localPosition; fromXu = xu.localPosition; }
        public void Animate(KZChapter02Motion motion, float t)
        {
            float u = Mathf.SmoothStep(0, 1, t);
            switch (motion)
            {
                case KZChapter02Motion.Pack:
                    bag.position = shen.position + transform.forward * (.2f + Mathf.Sin(t * Mathf.PI) * .05f) + Vector3.up * .9f;
                    break;
                case KZChapter02Motion.Enter:
                case KZChapter02Motion.Approach:
                    xu.localPosition = Vector3.Lerp(fromXu, new Vector3(-.05f, 0, -.1f), u); break;
                case KZChapter02Motion.GrabWrist:
                    xu.localPosition = Vector3.Lerp(fromXu, new Vector3(-.05f, 0, -.1f), u);
                    xuHand.position = Vector3.Lerp(xu.TransformPoint(handLocal), shenWrist.position, u); break;
                case KZChapter02Motion.PullAway:
                    shen.localPosition = Vector3.Lerp(fromShen, new Vector3(-1.05f, 0, .15f), u);
                    shenWrist.localPosition = Vector3.Lerp(wristLocal, new Vector3(-.12f, 1.2f, .08f), u);
                    xuHand.localPosition = Vector3.Lerp(xuHand.localPosition, handLocal, u); break;
                case KZChapter02Motion.BlockDoor:
                    xu.localPosition = Vector3.Lerp(fromXu, new Vector3(.2f, 0, -1.25f), u); break;
                case KZChapter02Motion.RunToDoor:
                    shen.localPosition = Vector3.Lerp(fromShen, new Vector3(-.55f, 0, 0), u); break;
                case KZChapter02Motion.TurnLatch:
                    shenWrist.localPosition = new Vector3(.4f, 1.05f, Mathf.Sin(t * Mathf.PI * 4) * .05f); break;
                case KZChapter02Motion.Knock:
                    shenWrist.localPosition = new Vector3(.4f, 1.35f, Mathf.Sin(t * Mathf.PI * 8) * .09f); break;
            }
        }
        public void Hide() { gameObject.SetActive(false); }
    }
}
