#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class KZChapter02ReachFix
{
    private const string NameplateTexture = "Assets/KongZuo/SceneCleanup/XuchengshanNameplate.png";
    private const string NameplateMaterial = "Assets/KongZuo/SceneCleanup/XuchengshanNameplate.mat";

    [MenuItem("Tools/空座/修复/第二章钥匙和工作服调查范围")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("先停止播放。");
        for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)throw new Exception("请先保存场景，避免覆盖未保存编辑。");
        var setup=EditorSceneManager.GetSceneManagerSetup();
        var scene=EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
        var director = Object.FindFirstObjectByType<KZChapter02Director>();
        var key = director.evidence.Single(e => e.evidenceId == "maintenance");
        var note = director.evidence.Single(e => e.evidenceId == "xuNote");
        ConfigureToolbox(key);
        ConfigureCoatPocket(note);
        PlaceToolboxAboveFloor(director, key);

        var oldTag = Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .SingleOrDefault(tag => tag.name == "标识_许承山工作服");
        if (oldTag != null)
        {
            CreateCoatNameplate(oldTag.transform.parent, oldTag.transform.position);
            Object.DestroyImmediate(oldTag.gameObject);
        }
        foreach (var label in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                     .Where(label => label.name.StartsWith("美术资源状态_", StringComparison.Ordinal)))
            Object.DestroyImmediate(label.gameObject);
        BindCoatNameplate(note);

        var pickup = key.GetComponent<KZPickupItem>();
        pickup.definition.grip=KZGripStyle.RightRing;
        pickup.definition.rightGrip=new Vector3(0,.04f,0);
        pickup.definition.inspectEuler=new Vector3(-75,0,0);
        EditorUtility.SetDirty(pickup.definition);
        KZChapter02EchoViewSetup.Build(director);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Directory.CreateDirectory(KZChapter02ReachAudit.LogFolder);
        File.WriteAllText(KZChapter02ReachAudit.LogFolder+"/fix.txt",
            "Toolbox: above the stage floor, focused on first entry, 2.2m reach. Coat: 2.3m reach, 64x136x48cm hitbox including shoulders and nameplate. Collected pocket note stays readable from the coat.\n");
        if(setup.Any(s=>!string.IsNullOrEmpty(s.path)))EditorSceneManager.RestoreSceneManagerSetup(setup);
    }

    internal static void ConfigureToolbox(KZChapter02Evidence key)
    {
        SetInteractionBox(key, 2.2f, new Vector3(.42f, .22f, .32f), new Vector3(0, -.055f, .015f));
    }

    internal static void ConfigureCoatPocket(KZChapter02Evidence note)
    {
        // Include the hanging nameplate and shoulders so normal collision
        // adjustment at the rack cannot move a stable view off a tiny label.
        SetInteractionBox(note, 2.3f, new Vector3(.64f, 1.36f, .48f), new Vector3(0, .31f, .065f));
        var pickup = note.GetComponent<KZPickupItem>();
        pickup.keepInteractionAfterCollection = true;
        note.GetComponent<KZInteractable>().displayName = "许承山工作服内袋（查看纸条）";
        EditorUtility.SetDirty(pickup);
    }

    private static void PlaceToolboxAboveFloor(KZChapter02Director director, KZChapter02Evidence key)
    {
        var toolbox = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(item => item.name == "模型_侧台维修工具箱");
        var body = toolbox.Find("箱体");
        if (body == null) throw new InvalidOperationException("工具箱缺少箱体。");
        Physics.SyncTransforms();
        // Use the current theatre's visible right backstage stairs as the anchor.
        var platform = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(item => item.name == "与舞台翼板连接的平台" && item.parent.name == "右侧演员登台阶梯")
            .GetComponent<Renderer>().bounds;
        var point = platform.center + Vector3.back * .60f + Vector3.left * .28f;
        var floorHits = Physics.RaycastAll(point + Vector3.up * 2, Vector3.down, 4, ~0, QueryTriggerInteraction.Ignore)
            .Where(hit => hit.normal.y > .8f && hit.point.y < 1.1f &&
                hit.collider.GetComponentInParent<KZInteractable>() == null)
            .OrderByDescending(hit => hit.point.y).ToArray();
        if (floorHits.Length == 0) throw new InvalidOperationException("侧台工具箱下方缺少真实楼板。");
        float floor = floorHits[0].point.y;
        toolbox.position = new Vector3(point.x, floor + .24f, point.z);
        body.localScale = new Vector3(.40f, .44f, .25f);
        var lid = toolbox.Find("掀开的箱盖");
        if (lid != null) lid.localPosition = new Vector3(0, .29f, .13f);
        var handle = toolbox.Find("提手");
        if (handle != null) handle.localPosition = new Vector3(0, .30f, .16f);
        key.transform.position = toolbox.position + Vector3.up * .245f;
        // The chapter still begins at its left entry. The objective guides the
        // player across the visible stage to the right passage.
        director.entryFocus = null;
        EditorUtility.SetDirty(director);
        EditorUtility.SetDirty(toolbox);
        EditorUtility.SetDirty(key.transform);
    }

    private static void BindCoatNameplate(KZChapter02Evidence note)
    {
        var plate = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(item => item.name == "姓名牌_许承山");
        plate.SetParent(note.transform, true);
        var collider = plate.GetComponent<BoxCollider>();
        if (collider == null) collider = plate.gameObject.AddComponent<BoxCollider>();
        collider.size = new Vector3(1f, 1f, .025f);
        collider.center = Vector3.zero;
        EditorUtility.SetDirty(plate);
    }

    private static void SetInteractionBox(KZChapter02Evidence evidence, float reach, Vector3 size, Vector3 center)
    {
        var interaction = evidence.GetComponent<KZInteractable>();
        var pickup = evidence.GetComponent<KZPickupItem>();
        var collider = evidence.GetComponent<BoxCollider>();
        interaction.interactionCollider = collider;
        interaction.interactionDistance = reach;
        interaction.blocksWalking = false;
        pickup.reachDistance = reach;
        collider.size = size;
        collider.center = center;
        EditorUtility.SetDirty(interaction);
        EditorUtility.SetDirty(pickup);
        EditorUtility.SetDirty(collider);
    }

    internal static void CreateCoatNameplate(Transform coat, Vector3 position)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(NameplateTexture);
        if (texture == null)
            throw new InvalidOperationException("找不到许承山姓名牌贴图。");

        var material = AssetDatabase.LoadAssetAtPath<Material>(NameplateMaterial);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetTexture("_BaseMap", texture);
            AssetDatabase.CreateAsset(material, NameplateMaterial);
        }

        var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
        plate.name = "姓名牌_许承山";
        Object.DestroyImmediate(plate.GetComponent<Collider>());
        plate.transform.SetPositionAndRotation(position, Quaternion.identity);
        plate.transform.localScale = new Vector3(.24f, .09f, 1f);
        plate.transform.SetParent(coat, true);
        var renderer = plate.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public static void ApplyThenTest(){Apply();KZChapter02ReachPlayTests.Run();}
}
#endif
