#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class KZChapter02LiveInputTests
{
    private const string TestKey = "KZ.Chapter02.LiveInput";
    private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static Keyboard keyboard;
    private static Mouse mouse;
    private static InputSettings testInputSettings;
    private static InputSettings originalInputSettings;
    private static StringBuilder report;
    private static bool passed;
    private static KZChapter02Director director;
    private static KZHandInteraction hands;
    private static KZGameSession session;

    static KZChapter02LiveInputTests() { EditorApplication.playModeStateChanged += Changed; }

    public static void ApplyAndRun()
    {
        KZChapter02ReachFix.Apply();
        KZProgressGuard.Begin("chapter2-live-input");
        Directory.CreateDirectory(KZChapter02InteractionReview.LogFolder);
        File.WriteAllText(Path.Combine(KZChapter02InteractionReview.LogFolder, "progress-before-test.json"),
            PlayerPrefs.GetString(KZProgressGuard.SaveKey, ""));
        SessionState.SetBool(TestKey, true);
        KZChapter02Debug.SetStandaloneProgress();
        EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
        var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        EditorWindow.GetWindow(gameViewType).Focus();
        EditorApplication.isPlaying = true;
    }

    private static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(TestKey, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            EditorWindow.GetWindow(gameViewType).Focus();
            originalInputSettings = InputSystem.settings;
            testInputSettings = Object.Instantiate(originalInputSettings);
            testInputSettings.hideFlags = HideFlags.HideAndDontSave;
            testInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            testInputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = testInputSettings;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            director = KZChapter02Director.Current;
            hands = KZHandInteraction.Current;
            session = KZGameSession.EnsureExists();
            report = new StringBuilder("Chapter02 actual Update / keyboard and mouse events / visible entry state\n");
            director.StartCoroutine(Execute());
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            KZProgressGuard.End();
            SessionState.SetBool(TestKey, false);
            EditorApplication.Exit(SessionState.GetBool(TestKey + "Pass", false) ? 0 : 1);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        report.AppendLine("PASS " + message);
        File.WriteAllText(Path.Combine(KZChapter02InteractionReview.LogFolder, "live-input.txt"), report.ToString());
    }

    private static IEnumerator Tap(Key key)
    {
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    private static IEnumerator WaitUntil(Func<bool> condition, string failure, float timeout = 12)
    {
        float end = Time.realtimeSinceStartup + timeout;
        var states = new System.Collections.Generic.List<string>();
        string last = null;
        while (!condition())
        {
            string state = hands.State + " focused=" + Application.isFocused + " page=" + KZHud.HasReadingPage;
            if (last != state) { states.Add(state); last = state; }
            if (Time.realtimeSinceStartup > end) throw new TimeoutException(failure +
                " / cursor=" + Cursor.lockState + " modal=" + KZHud.IsModal + " hands=" + hands.State +
                " hint=" + Hint + " transitions=" + string.Join(" -> ", states) + SelectorDetails());
            yield return null;
        }
    }

    private static KZChapter02Evidence Evidence(string id) => director.evidence.Single(item => item.evidenceId == id);
    private static string SelectorDetails()
    {
        var selected = director.player.GetComponent<KZInteractor>().ResolveTarget(out var hit, out bool far);
        return " selected=" + selected?.name + " hit=" + hit.collider?.name + " far=" + far +
            " eye=" + hands.view.transform.position + " forward=" + hands.view.transform.forward;
    }
    private static string Hint => (string)typeof(KZHud).GetField("hint", Private).GetValue(null);
    private static void Aim(Vector3 eye, Vector3 point)
    {
        director.player.TeleportView(eye, Quaternion.LookRotation(point - eye));
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Physics.SyncTransforms();
    }

    private static void Capture(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(KZChapter02InteractionReview.LogFolder, name + ".png"));
    }

    private static IEnumerator ClickGame()
    {
        InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState());
        yield return null;
    }

    private static void CheckKeyPixels()
    {
        var camera = hands.view;
        var target = RenderTexture.GetTemporary(1280, 720, 24);
        var previous = RenderTexture.active;
        Texture2D image = null;
        var keyRenderers = Evidence("maintenance").GetComponent<KZPickupItem>().Visuals;
        try
        {
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,
                new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            var visible = image.GetPixels32();
            File.WriteAllBytes(Path.Combine(KZChapter02InteractionReview.LogFolder, "entry-key-camera.png"), image.EncodeToPNG());
            foreach (var renderer in keyRenderers) renderer.enabled = false;
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,
                new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            var hidden = image.GetPixels32();
            int changed = visible.Where((pixel, index) => Mathf.Abs(pixel.r - hidden[index].r) +
                Mathf.Abs(pixel.g - hidden[index].g) + Mathf.Abs(pixel.b - hidden[index].b) > 15).Count();
            Check(changed > 40, "key actually renders in the initial camera, changed pixels=" + changed);
        }
        finally
        {
            foreach (var renderer in keyRenderers) renderer.enabled = true;
            if (image != null) Object.Destroy(image);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }
    }

    private static IEnumerator CrossStage(Vector3 destination)
    {
        var player = director.player;
        var controller = player.GetComponent<CharacterController>();
        player.enabled = false;
        try
        {
            for (int step = 0; step < 650; step++)
            {
                var delta = Vector3.ProjectOnPlane(destination - player.transform.position, Vector3.up);
                if (delta.magnitude < .12f) yield break;
                controller.Move(delta.normalized * Mathf.Min(.06f, delta.magnitude) + Vector3.down * .04f);
                Physics.SyncTransforms();
                if (step % 10 == 0) yield return null;
            }
            throw new InvalidOperationException("Side-stage walking blocked at " + player.transform.position);
        }
        finally { player.enabled = true; }
    }

    private static IEnumerator Scenario()
    {
        Directory.CreateDirectory(KZChapter02InteractionReview.LogFolder);
        yield return WaitUntil(() => KZHud.HasReadingPage, "chapter two introduction did not open");
        Check(KZHud.LastReadBody.Contains("工具箱"), "introduction still describes the maintenance key step");
        yield return Tap(Key.E);
        yield return WaitUntil(() => !KZHud.IsModal, "E did not close the chapter introduction");
        yield return ClickGame();
        yield return null;
        var key = Evidence("maintenance");
        Check(!session.HasFlag(KZChapter02Flags.Key) && session.FindItem("c2.maintenance") == null,
            "fresh chapter entry requires obtaining the key");
        Check(key.GetComponent<KZPickupItem>().Visuals.All(item => item.enabled && item.gameObject.activeInHierarchy),
            "fresh entry keeps the key visible");
        Check(key.transform.position.x > 7f && director.Objective.Contains("右侧"),
            "chapter objective locates the key at the right stage passage");
        yield return CrossStage(new Vector3(key.transform.position.x - .6f, director.entry.position.y, key.transform.position.z - .6f));
        Aim(hands.view.transform.position, key.transform.position);
        yield return null;
        Check(hands.view.WorldToViewportPoint(key.transform.position).z > 0 &&
            Vector2.Distance(hands.view.WorldToViewportPoint(key.transform.position), new Vector2(.5f, .5f)) < .12f,
            "toolbox key is visible at the right passage after crossing the stage");
        yield return WaitUntil(() => Hint.Contains("维修钥匙"), "right passage Update did not show the key E hint");
        CheckKeyPixels();
        Capture("entry-with-hud");
        yield return null;
        yield return Tap(Key.E);
        yield return WaitUntil(() => hands.IsInspecting && KZHud.HasReadingPage, "E did not start key reach and inspection");
        Check(session.FindItem("c2.maintenance") == null, "key is not granted before closing the reading");
        yield return Tap(Key.E);
        yield return WaitUntil(() => hands.State == KZHandState.Idle && !KZHud.IsModal, "key stow did not finish");
        yield return WaitUntil(() => session.FindItem("c2.maintenance") != null && director.HasProgress(KZChapter02Flags.Key),
            "key inventory or objective did not advance after E-close");
        Check(session.FindItem("c2.maintenance") != null && director.HasProgress(KZChapter02Flags.Key),
            "E-close stows key and advances the work-gate objective");
        Check(!key.GetComponent<Collider>().enabled && key.GetComponent<KZPickupItem>().Visuals.All(item => !item.enabled),
            "only collected key disappears and its progress persists");
        var gate = Evidence("gate");
        yield return CrossStage(director.entry.position);
        var gateEye = hands.view.transform.position;
        Aim(gateEye, gate.GetComponent<Collider>().bounds.center);
        yield return null;
        yield return WaitUntil(() => Hint.Contains("工作门"), "work gate E hint missing");
        yield return Tap(Key.E);
        yield return WaitUntil(() => director.HasProgress(KZChapter02Flags.Open) && !director.IsBusy, "key did not open backstage work gate");
        Check(true, "actual E input completes the key-to-door process");

        var note = Evidence("xuNote");
        var coatEye = new Vector3(-3.85f, 1.70f, 16.30f);
        foreach (var offset in new[] { new Vector3(0, .48f, .04f), new Vector3(.2f, .20f, .04f), new Vector3(0, -.14f, .04f) })
        {
            Aim(coatEye, note.transform.position + offset);
            yield return null;
            yield return null;
            yield return WaitUntil(() => Hint.Contains("许承山工作服"), "no actual Update hint on coat target " + offset, 3);
            Check(true, "actual crosshair E hint covers coat area " + offset);
        }
        var plate = GameObject.Find("姓名牌_许承山").transform;
        Aim(coatEye, plate.position);
        yield return null;
        yield return null;
        yield return WaitUntil(() => Hint.Contains("许承山工作服"), "nameplate has no linked E target", 3);
        Check(true, "nameplate itself selects the linked coat pocket");
        yield return Tap(Key.E);
        yield return WaitUntil(() => hands.IsInspecting && hands.ActiveDefinition.id == "c2.xuNote",
            "E on coat did not open meeting note");
        Check(session.HasFlag(KZChapter02Flags.Side("xuNote", false)),
            "opening the note inspection records its front without Enter");
        yield return Tap(Key.E);
        yield return WaitUntil(() => hands.State == KZHandState.Idle && !KZHud.IsModal, "meeting note did not stow");
        Check(session.FindItem("c2.xuNote") != null, "work coat E interaction collects the note");
        Aim(coatEye, note.transform.position + new Vector3(0, .4f, 0));
        yield return null;
        yield return WaitUntil(() => Hint.Contains("许承山工作服"), "coat hint disappears after note collection");
        yield return Tap(Key.E);
        yield return WaitUntil(() => hands.IsInspecting && hands.ActiveDefinition.id == "c2.xuNote",
            "coat cannot reopen already collected note");
        Check(true, "collected note remains readable from its coat");
        yield return Tap(Key.E);
        yield return WaitUntil(() => hands.State == KZHandState.Idle && !KZHud.IsModal, "repeat note reading did not close");
        // Verify an intervening wall still blocks the real selector.
        Aim(coatEye, note.transform.position);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = Vector3.Lerp(coatEye, note.transform.position, .45f);
        wall.transform.localScale = Vector3.one * .4f;
        Physics.SyncTransforms();
        yield return null;
        Check(!Hint.Contains("许承山工作服"), "solid obstruction suppresses coat hint");
        Object.Destroy(wall);
    }

    private static IEnumerator Execute()
    {
        var stack = new System.Collections.Generic.Stack<IEnumerator>();
        stack.Push(Scenario());
        while (stack.Count > 0)
        {
            object next = null;
            bool moved = false;
            try
            {
                moved = stack.Peek().MoveNext();
                if (moved) next = stack.Peek().Current;
            }
            catch (Exception error)
            {
                report.AppendLine("FAIL " + error);
                break;
            }
            if (!moved) { stack.Pop(); continue; }
            if (next is IEnumerator nested) { stack.Push(nested); continue; }
            yield return next;
        }
        passed = stack.Count == 0;
        report.AppendLine(passed ? "LIVE_INPUT_PASS" : "LIVE_INPUT_FAIL");
        File.WriteAllText(Path.Combine(KZChapter02InteractionReview.LogFolder, "live-input.txt"), report.ToString());
        SessionState.SetBool(TestKey + "Pass", passed);
        KZProgressGuard.End();
        try
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            if (originalInputSettings != null) InputSystem.settings = originalInputSettings;
            if (testInputSettings != null && InputSystem.settings != testInputSettings) Object.Destroy(testInputSettings);
        }
        finally { EditorApplication.isPlaying = false; }
    }
}
#endif
