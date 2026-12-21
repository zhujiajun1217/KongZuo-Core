using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class KZArtIntegrationAudit
{
    public static void Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KongZuo/Resources/KZMainlineTheatre.prefab");
        Require(prefab, "Shared theatre failed to load");
        var reality = prefab.transform.Find("Reality2004");
        var echo = prefab.transform.Find("Echo1992");
        Require(reality && echo, "Missing theatre era roots");
        Require(reality.GetComponentsInChildren<Transform>(true).Any(t => t.name == "后台化妆间·待拆"),
            "2004 dressing room is absent from the playable theatre");
        Require(echo.GetComponentsInChildren<Transform>(true).Any(t => t.name == "后台化妆间"),
            "1992 dressing room is absent from the playable theatre");

        var audience = Resources.Load<GameObject>("KZCH01Audience/Wong");
        Require(audience, "Audience Resources model failed to load");
        foreach (var suffix in new[] { "Head", "L_Thigh", "R_Thigh", "L_Calf", "R_Calf", "L_Foot", "R_Foot" })
            Require(audience.GetComponentsInChildren<Transform>(true).Any(t => t.name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)),
                "Audience bone is missing: " + suffix);

        Require(audience.GetComponentsInChildren<Transform>(true).Any(t => t.name.EndsWith("Pelvis", StringComparison.OrdinalIgnoreCase) || t.name.EndsWith("Hips", StringComparison.OrdinalIgnoreCase)), "Audience pelvis/hips bone is missing");

        var scene = EditorSceneManager.NewPreviewScene();
        var anchor = new GameObject("AudienceFitAudit");
        SceneManager.MoveGameObjectToScene(anchor, scene);
        try
        {
            var oldHead = new GameObject("OldHead").transform;
            oldHead.SetParent(anchor.transform, false);
            var heads = KongZuo.KZAudienceFit.Build(new[] { oldHead });
            Require(heads.Length == 1 && heads[0] && heads[0] != oldHead, "Audience pose fitting failed");
            Require(!oldHead.gameObject.activeSelf, "Placeholder audience remained visible");
            var fitted = anchor.transform.Find("KZ_Wong_Seated");
            Require(fitted, "Seated audience instance is missing");
            Require(fitted.GetComponentsInChildren<Renderer>(true).All(r => r.bounds.size.sqrMagnitude > 0),
                "Audience model has empty renderer bounds");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }

        var actress = Resources.Load<GameObject>("ShenYun/ShenYun");
        Require(actress, "Actress dependency failed to load");
        var clips = Resources.LoadAll<AnimationClip>("ShenYun/ShenYun");
        Require(clips.Count(c => !c.name.StartsWith("__preview__")) >= 4, "Actress animation takes are missing");
        foreach (var name in new[] { "01_Prologue", "02_Chapter01", "03_Chapter02" })
        {
            var opened = EditorSceneManager.OpenScene("Assets/KongZuo/Scenes/" + name + ".unity", OpenSceneMode.Single);
            int missing = opened.GetRootGameObjects().Sum(root =>
                root.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));
            Require(missing == 0, name + " has missing script components: " + missing);
            if (name != "03_Chapter02")
                Require(opened.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<KongZuo.KZShenYun>(true)).Any(),
                    name + " has no authored performer binding");
            Debug.Log("ART_INTEGRATION_SCENE_OK " + name);
        }
        Debug.Log("ART_INTEGRATION_AUDIT_PASS: both dressing-room eras, audience skeleton and seating fit, actor animations, three scene script bindings.");
    }

    static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException("ART_INTEGRATION_AUDIT_FAIL: " + message);
    }
}
