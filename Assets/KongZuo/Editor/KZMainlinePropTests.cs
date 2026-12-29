using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class KZMainlinePropTests
{
    const string Key = "KZ.BlenderProps.Test";
    const string Report = "Logs/PropsPlayChecks.txt";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static IEnumerator steps;
    static double until;
    static int lastFrame;
    static KZHandInteraction Hand => KZHandInteraction.Current;
    static KZGameSession Game => KZGameSession.EnsureExists();
    static bool Ready => !KZHud.IsModal && !KZHandInteraction.BlocksWorld && !KZHandInteraction.InputBlockedThisFrame;
    static KZMainlinePropTests() => EditorApplication.playModeStateChanged += Changed;

    public static void Run()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Batch edit mode required");
        KZMainlinePropImport.Check();
        KZProgressGuard.Begin("mainline-prop-inspection");
        File.WriteAllText(Report, "Unity PlayMode · mainline props\n");
        SessionState.SetBool(Key, true);
        SessionState.SetBool(Key + ".ok", false);
        KZChapter02Debug.SetFreshProgress();
        EditorSceneManager.OpenScene(KZSceneNames.ProloguePath);
        EditorApplication.isPlaying = true;
    }

    static void Changed(PlayModeStateChange change)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (change == PlayModeStateChange.EnteredPlayMode)
        {
            steps = Inspect();
            until = EditorApplication.timeSinceStartup + 180;
            lastFrame = -1;
            EditorApplication.update += Tick;
        }
        if (change == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update -= Tick;
            KZProgressGuard.End();
            SessionState.SetBool(Key, false);
            EditorApplication.Exit(SessionState.GetBool(Key + ".ok", false) ? 0 : 1);
        }
    }

    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if (EditorApplication.timeSinceStartup > until)
                throw new TimeoutException($"{SceneManager.GetActiveScene().name} {Hand?.State} {Hand?.ActiveDefinition?.id}");
            if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (steps.MoveNext()) return;
            SessionState.SetBool(Key + ".ok", true);
        }
        catch (Exception ex) { File.AppendAllText(Report, "FAIL " + ex + "\n"); }
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
    }

    static void Check(bool valid, string msg)
    {
        if (!valid) throw new Exception(msg);
        File.AppendAllText(Report, "PASS " + msg + "\n");
    }
    static void Close() => typeof(KZHud).GetMethod("ClosePage", Private).Invoke(Object.FindFirstObjectByType<KZHud>(), null);

    static void Capture(string id)
    {
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var old=RenderTexture.active;
        try
        {
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(Hand.view,
                new UnityEngine.Rendering.RenderPipeline.StandardRequest {destination=rt});
            RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,720),0,0);
            image.Apply();
            File.WriteAllBytes("Logs/Props-" + id + ".png",image.EncodeToPNG());
            Object.Destroy(image);
        }
        finally { RenderTexture.active=old; RenderTexture.ReleaseTemporary(rt); }
    }

    static void CheckHeld(string id)
    {
        var def = Hand.catalog.Find(id);
        var r = Hand.HeldModel.GetComponentInChildren<MeshRenderer>();
        Check(KZHud.IsHeldReading && Hand.ActiveDefinition == def && r && r.enabled &&
            r.GetComponent<MeshFilter>().sharedMesh == def.inspectionModel.GetComponent<MeshFilter>().sharedMesh &&
            r.sharedMaterials.SequenceEqual(def.inspectionModel.GetComponent<MeshRenderer>().sharedMaterials) &&
            Vector3.Dot(r.transform.forward, Hand.view.transform.forward) > .99f, id + " held mesh, orientation and materials");
    }

    static IEnumerable Read(string id, bool bag = false)
    {
        while (!Ready) yield return null;
        KZPickupItem source = null;
        if (bag)
        {
            var item = Game.FindItem(id);
            Check(item != null && Hand.InspectSaved(item), id + " open inventory item");
        }
        else
        {
            source = Object.FindObjectsByType<KZPickupItem>(FindObjectsSortMode.None).Single(p => p.definition.id == id);
            var offset = new Vector3(0,.42f,-.53f);
            Object.FindFirstObjectByType<KZFirstPersonPlayer>().TeleportView(source.InteractionCollider.bounds.center + offset, Quaternion.LookRotation(-offset));
            Physics.SyncTransforms();
            if (id is "evidence.register" or "evidence.ticket" or "evidence.program" or "c2.maintenance")
            {
                yield return null;
                Capture("world-" + id);
            }
            source.interaction.Interact();
            Check(Hand.State == KZHandState.Reaching, id + " interact");
        }
        while (!Hand.IsInspecting) yield return null;
        CheckHeld(id);
        if (source) Check(source.Visuals.All(r => !r.enabled), id + " world hidden");
        if (id is "evidence.ticket" or "c2.friend" or "c2.voucher" or "evidence.workrecord")
        {
            Capture(id);
            yield return null;
        }
        if (Hand.ActiveDefinition.backImage)
        {
            typeof(KZHandInteraction).GetField("flip", Private).SetValue(Hand, 180f);
            double end = EditorApplication.timeSinceStartup + 2;
            while (EditorApplication.timeSinceStartup < end && Vector3.Dot(Hand.HeldModel.transform.forward,Hand.view.transform.forward)>-.99f) yield return null;
            Check(Hand.ShowingBack && Vector3.Dot(Hand.HeldModel.transform.forward,Hand.view.transform.forward)<-.98f, id + " turn over, forward dot " + Vector3.Dot(Hand.HeldModel.transform.forward,Hand.view.transform.forward));
            if (id == "c2.voucher") Capture("voucher-back");
            if (id == "c2.program" && bag) { KZChapter02Tests.ClickProgramDetail(Hand); Hand.PerformInspectionAction(); }
        }
        Close();
        // The program's close callback changes scenes and opens the chapter intro.
        if (id == "evidence.program" && !bag) yield break;
        while (!Ready) yield return null;
        if (!source) yield break;
        bool collect = source.definition.disposition == KZItemDisposition.Collect;
        Check(source.Visuals.All(r => r.enabled != collect) && (Game.FindItem(id)!=null) == collect, id + " stow/return");
    }

    static IEnumerator Inspect()
    {
        while (!KZHud.HasReadingPage) yield return null;
        CheckHeld("evidence.worksheet");
        Check(KZHud.LastReadBody.Contains("清点表"), "opening page");
        Capture("worksheet");
        yield return null;
        Close();
        while (!Ready) yield return null;
        Check(Game.HasFlag(KZFlags.Worksheet), "worksheet callback");
        foreach (var _ in Read("evidence.register")) yield return null;
        Game.TryAddFlag(KZFlags.AnomalyResolved);
        KZStoryDirector.Current.programProp.SetActive(true);
        foreach (var _ in Read("evidence.program")) yield return null;
        while (SceneManager.GetActiveScene().name != KZSceneNames.ChapterOne || KZTitleTransition.IsPlaying || !KZHud.HasReadingPage) yield return null;
        Check(Game.FindItem("evidence.program") != null, "program survived chapter transition");
        Close();
        foreach (string id in new[]{"ritual","oldphoto","ticket","seatrecord","workrecord"})
            foreach (var _ in Read("evidence." + id)) yield return null;
        foreach (var _ in Read("evidence.oldphoto",true)) yield return null;
        Game.TryAddFlag(KZFlags.RelicIdentified);
        Game.TryAddFlag(KZFlags.EchoFinished);
        Game.TryAddFlag(KZFlags.ChapterOneDone);
        SceneManager.LoadScene(KZSceneNames.ChapterTwo);
        while (SceneManager.GetActiveScene().name != KZSceneNames.ChapterTwo || !KZHud.HasReadingPage) yield return null;
        Close();
        while (!Ready) yield return null;
        var director = KZChapter02Director.Current;
        foreach(var _ in Read("c2.maintenance")) yield return null;
        director.Inspect(director.evidence.Single(e => e && e.evidenceId=="gate"));
        while (director.IsBusy) yield return null;
        Check(Game.HasFlag(KZChapter02Flags.Open), "key opens backstage");
        foreach(string id in new[]{"drawer","latch","cache"})
            director.Inspect(director.evidence.Single(e => e && e.evidenceId==id));
        foreach(string id in new[]{"hint","life","friend","portrait","label","xuNote","program"})
            foreach(var _ in Read("c2." + id)) yield return null;
        foreach(string id in new[]{"program","voucher","letter"})
            foreach(var _ in Read("c2." + id,true)) yield return null;
        Check(Game.Inventory.Count(i => i.id=="c2.voucher" || i.id=="c2.letter")==2,"pocket gives two distinct items");
    }

}

