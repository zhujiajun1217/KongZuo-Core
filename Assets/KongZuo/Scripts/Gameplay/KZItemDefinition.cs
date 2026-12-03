using System;
using UnityEngine;

namespace KongZuo
{
    public enum KZItemCategory { Evidence, Photograph, Key, Tool }
    public enum KZGripStyle { LeftPinch, RightRing, TwoHands, RightHandle }
    public enum KZItemDisposition { ReturnToScene, Collect }

    [CreateAssetMenu(menuName = "空座/全局交互/物品定义")]
    public sealed class KZItemDefinition : ScriptableObject
    {
        public string id, title;
        public KZItemCategory category;
        public KZGripStyle grip;
        public KZItemDisposition disposition;
        [Tooltip("仅模型预制体，不含剧情脚本。")] public GameObject inspectionModel;
        [Tooltip("检视尺寸：最长边，米。")] [Range(.05f,.7f)] public float longestSide = .28f;
        public Vector3 inspectPosition = new Vector3(-.12f,-.09f,.46f);
        public Vector3 inspectEuler = new Vector3(70,0,0);
        [Tooltip("检视时相机坐标系中的手腕偏移，单位米；不随翻面扭转手臂。")]
        public Vector3 leftGrip = new Vector3(-.09f,-.07f,-.025f);
        public Vector3 rightGrip = new Vector3(.09f,-.07f,-.025f);
        public Vector3 leftHandEuler, rightHandEuler;
        [Range(0,1)] public float fingerCurl = .55f;
        [Min(.1f)] public float reachSeconds=.45f, liftSeconds=.55f, stowSeconds=.5f;
        public Texture2D frontImage, backImage;
        [TextArea(2,12)] public string frontText, backText;
        public bool allowRotate=true;
        public bool explicitRead;
        public string frontReadFlag, backReadFlag, inspectionAction;
        public bool imageIsAtlas;
        public Rect frontUV=new Rect(0,.5f,1,.5f), backUV=new Rect(0,0,1,.5f);
    }

    [Serializable]
    public sealed class KZInventoryRecord
    {
        public string id, title, body, sourceScene;
        public KZItemCategory category;
        public long acquiredAt;
    }
}
