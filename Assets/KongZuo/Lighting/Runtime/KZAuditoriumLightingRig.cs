using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KongZuo
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1000)]
    public sealed class KZAuditoriumLightingRig : MonoBehaviour
    {
        [SerializeField] private Texture2D stageCookie;
        [SerializeField] private Light seatFocus;
        [SerializeField] private Color realityStageColor = new Color(0.80f, 0.87f, 1f);
        [SerializeField] private Color echoStageColor = new Color(1f, 0.72f, 0.42f);
        [SerializeField] private Color realitySeatColor = new Color(0.82f, 0.89f, 1f);
        [SerializeField] private Color echoSeatColor = new Color(1f, 0.76f, 0.48f);
        [SerializeField] private float stageOuterAngle = 40f;
        [SerializeField] private float stageInnerAngle = 24f;
        [SerializeField] private float transitionSeconds = 0.8f;
        [SerializeField] private float anomalySeatIntensity = 4.5f;
        [SerializeField] private float echoSeatIntensity = 2f;
        [SerializeField] private string seatAnchorName = "D_Row01Seat07";
        [SerializeField] private float focusHeight = 2.5f;
        [SerializeField] private float focusStagewardOffset = 0.55f;
        [SerializeField] private string stageAnchorName = "P0_StageCentre";
        [SerializeField] private float realityKeyMultiplier = 12f;
        [SerializeField] private float echoKeyMultiplier = 3.5f;
        [SerializeField] private float realityWallMultiplier = 0f;
        [SerializeField] private float echoWallMultiplier = 1.15f;
        [SerializeField] private float keyHeight = 3.6f;
        [SerializeField] private float keyDistance = 2.3f;
        [SerializeField] private float keySpacing = 3.2f;

        [SerializeField] private float realityCentreFillIntensity = 8f;
        [SerializeField] private float realityAudienceFillIntensity = 5.5f;
        [SerializeField] private float realityRearFillIntensity = 4f;


        private sealed class LightState
        {
            public Light lamp;
            public bool enabled;
            public float intensity;
            public Color color;
            public bool temperature;
            public LightState(Light l)
            {
                lamp = l;
                enabled = l.enabled;
                intensity = l.intensity;
                color = l.color;
                temperature = l.useColorTemperature;
            }
            public void Restore()
            {
                if (lamp == null) return;
                lamp.intensity = intensity;
                lamp.color = color;
                lamp.useColorTemperature = temperature;
                lamp.enabled = enabled;
            }
        }

        private sealed class PaperState
        {
            public Renderer renderer;
            public int slot;
            public MaterialPropertyBlock before;
            public MaterialPropertyBlock off;
        }

        private readonly Dictionary<Light, LightState> walls = new Dictionary<Light, LightState>();
        private readonly Dictionary<Light, LightState> oldKeys = new Dictionary<Light, LightState>();
        private readonly List<PaperState> paper = new List<PaperState>();
        private readonly List<Light> owned = new List<Light>();
        private readonly HashSet<Renderer> inspected = new HashSet<Renderer>();
        private readonly HashSet<Light> bakedWalls = new HashSet<Light>();
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColor = Shader.PropertyToID("_Color");
        private KZStoryDirector director;
        private Transform theatre;
        private Transform stagePoint;
        private Transform seatPoint;
        private Light left, right, centre, front, rear, focus;
        private LightState storyColorState;
        private Vector3 stagePosition, audienceDirection;
        private bool ready, paperOff, paperApplied, warned, reported;
        private float nextScan, blend, anomalyBlend;
        private string placement = "waiting";
        private int badPaper, litWalls;
        private int targetLayers = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallInitial()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                Install(SceneManager.GetSceneAt(i), LoadSceneMode.Single);
        }

        private static bool Supported(Scene s)
        {
            return s.IsValid() && s.isLoaded &&
                   KZMainlineTheatre.IsMainlineScene(s.name);
        }

        private static void Install(Scene s, LoadSceneMode mode)
        {
            if (!Supported(s)) return;
            foreach (GameObject r in s.GetRootGameObjects())
                foreach (KZAuditoriumLightingRig rig in r.GetComponentsInChildren<KZAuditoriumLightingRig>(false))
                    if (rig.isActiveAndEnabled) return;

            GameObject prefab = Resources.Load<GameObject>("KongZuoLighting/KZ_AuditoriumLighting");
            GameObject obj;
            if (prefab != null && prefab.GetComponent<KZAuditoriumLightingRig>() != null)
            {
                obj = Instantiate(prefab);
                obj.name = "KZ_AuditoriumLighting";
                if (obj.scene != s) SceneManager.MoveGameObjectToScene(obj, s);
                obj.SetActive(true);
                obj.GetComponent<KZAuditoriumLightingRig>().enabled = true;
            }
            else
            {
                obj = new GameObject("KZ_AuditoriumLighting");
                SceneManager.MoveGameObjectToScene(obj, s);
                obj.AddComponent<KZAuditoriumLightingRig>();
                Debug.LogWarning("[KZ Lighting V4] Resources prefab missing; using runtime defaults.");
            }
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            nextScan = 0f;
            if (seatFocus != null) seatFocus.enabled = false;
        }

        private static string Compact(string value)
        {
            return value.Replace("_", "").Replace(" ", "").Replace("-", "").ToLowerInvariant();
        }

        private static bool WallName(string name)
        {
            string n = Compact(name);
            return n.StartsWith("walllantern") || n.StartsWith("walllamp") ||
                   n.Contains("wallsconce") || n.StartsWith("壁灯") || n.StartsWith("墙灯") ||
                   n == "03auditoriumwarmlight";
        }

        private static bool UnderWall(Transform t)
        {
            for (; t != null; t = t.parent)
                if (WallName(t.name)) return true;
            return false;
        }

        private static bool LanternPaper(Material m)
        {
            if (m == null) return false;
            string n = Compact(m.name);
            return n.Contains("lanternpaper") || n.Contains("lanternshade") ||
                   n.Contains("lanternglass") || n.Contains("lanternbulb") ||
                   n.Contains("壁灯灯罩") || n.Contains("墙灯灯罩");
        }

        private static Transform UniqueAnchor(List<Transform> all, Transform scope, string name)
        {
            Transform answer = null;
            foreach (Transform t in all)
            {
                if (t.name != name || (scope != null && !t.IsChildOf(scope) && t != scope)) continue;
                // An inactive authoring anchor is valid. Coincident duplicates
                // describe the same location; spatially distinct duplicates do not.
                if (answer != null && Vector3.Distance(answer.position, t.position) > 0.08f)
                    return null;
                if (answer == null || t.gameObject.activeInHierarchy) answer = t;
            }
            return answer;
        }

        private static bool IsTheatre(Transform t)
        {
            return t.name.StartsWith("KZ_OperaHouse", StringComparison.OrdinalIgnoreCase);
        }

        private static Transform FindTheatre(List<Transform> all, string stageName, string seatName)
        {
            Transform candidate = null;
            int best = -1;
            bool tie = false;
            foreach (Transform t in all)
            {
                if (!IsTheatre(t) || !t.gameObject.activeInHierarchy) continue;
                // Avoid treating a nested import group as a second theatre.
                bool nested = false;
                for (Transform p = t.parent; p != null; p = p.parent)
                    if (IsTheatre(p)) { nested = true; break; }
                if (nested) continue;
                int score = 0;
                if (UniqueAnchor(all, t, stageName) != null) score += 3;
                if (UniqueAnchor(all, t, seatName) != null) score += 3;
                if (UniqueAnchor(all, t, "04_Stage") != null) score += 2;
                if (UniqueAnchor(all, t, "03_Auditorium") != null) score += 2;
                if (score > best) { best = score; candidate = t; tie = false; }
                else if (score == best) tie = true;
            }
            return tie || best < 2 ? null : candidate;
        }

        private static bool InScope(Transform t, Transform scope)
        {
            return scope == null || t == scope || t.IsChildOf(scope);
        }

        private void Scan()
        {
            if (!Supported(gameObject.scene)) return;
            var all = new List<Transform>();
            var lights = new List<Light>();
            var renderers = new List<Renderer>();
            var directors = new List<KZStoryDirector>();
            foreach (GameObject r in gameObject.scene.GetRootGameObjects())
            {
                all.AddRange(r.GetComponentsInChildren<Transform>(true));
                lights.AddRange(r.GetComponentsInChildren<Light>(true));
                renderers.AddRange(r.GetComponentsInChildren<Renderer>(true));
                foreach (KZStoryDirector d in r.GetComponentsInChildren<KZStoryDirector>(false))
                    if (d.isActiveAndEnabled) directors.Add(d);
            }

            GameObject sharedTheatre = KZMainlineTheatre.Instance;
            List<Transform> sharedTransforms = null;
            if (sharedTheatre != null)
            {
                sharedTransforms = new List<Transform>(sharedTheatre.GetComponentsInChildren<Transform>(true));
                all.AddRange(sharedTransforms);
                lights.AddRange(sharedTheatre.GetComponentsInChildren<Light>(true));
                renderers.AddRange(sharedTheatre.GetComponentsInChildren<Renderer>(true));
            }

            director = directors.Count == 1 ? directors[0] : null;
            Light narrativeLamp = director != null ? director.stageLamp : null;
            if (storyColorState != null && storyColorState.lamp != narrativeLamp)
            {
                RestoreStoryColor();
                storyColorState = null;
            }
            if (narrativeLamp != null && storyColorState == null)
                storyColorState = new LightState(narrativeLamp);

            Transform found = FindTheatre(sharedTransforms ?? all, stageAnchorName, seatAnchorName);
            if (ready && theatre != null && (!theatre.gameObject.activeInHierarchy || found != theatre))
                ClearLayout();
            theatre = found;
            stagePoint = UniqueAnchor(all, theatre, stageAnchorName);
            seatPoint = UniqueAnchor(all, theatre, seatAnchorName);

            // The wall-light pass intentionally runs even if both anchors are absent.
            foreach (Light l in lights)
            {
                if (l == null || l == narrativeLamp || l == seatFocus || owned.Contains(l) ||
                    (l.type != LightType.Point && l.type != LightType.Spot)) continue;
                bool named = WallName(l.name);
                if (!named && (!InScope(l.transform, theatre) || !UnderWall(l.transform))) continue;
                if (!walls.ContainsKey(l)) walls.Add(l, new LightState(l));
                if (l.bakingOutput.isBaked) bakedWalls.Add(l);
            }

            badPaper = 0;
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                bool seen = inspected.Contains(r);
                for (int slot = 0; slot < mats.Length; slot++)
                {
                    Material m = mats[slot];
                    if (!LanternPaper(m)) continue;
                    if (m.shader == null || !m.shader.isSupported ||
                        m.shader.name == "Hidden/InternalErrorShader") badPaper++;
                    if (seen) continue;
                    var before = new MaterialPropertyBlock();
                    var off = new MaterialPropertyBlock();
                    r.GetPropertyBlock(before, slot);
                    r.GetPropertyBlock(off, slot);
                    if (off.isEmpty) r.GetPropertyBlock(off);
                    if (m.HasProperty(Emission)) off.SetColor(Emission, Color.black);
                    // Dim the actual paper as well; do not change its shader,
                    // textures, GUID, or the shared asset.
                    int prop = m.HasProperty(BaseColor) ? BaseColor : LegacyColor;
                    if (m.HasProperty(prop))
                    {
                        Color c = m.GetColor(prop);
                        off.SetColor(prop, new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, c.a));
                    }
                    paper.Add(new PaperState { renderer = r, slot = slot, before = before, off = off });
                    paperApplied = false;
                }
                inspected.Add(r);
            }

            if (!ready) TryLayout(all, lights, renderers);

            if (ready)
                foreach (Light l in lights)
                {
                    if (l == null || l == narrativeLamp || owned.Contains(l) ||
                        l == seatFocus || l.type != LightType.Spot ||
                        !InScope(l.transform, theatre)) continue;
                    if (!IsKey(l.name)) continue;
                    if (!oldKeys.ContainsKey(l)) oldKeys.Add(l, new LightState(l));
                }

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!reported)
            {
                reported = true;
                Debug.Log("[KZ Lighting V4] scene=" + gameObject.scene.name +
                    "; model=" + (theatre != null ? theatre.name : "not unique") +
                    "; stage=" + (stagePoint != null ? stagePoint.position.ToString("F2") : "missing") +
                    "; seat=" + (seatPoint != null ? seatPoint.position.ToString("F2") : "missing") +
                    "; wallLights=" + walls.Count + "; paperSlots=" + paper.Count +
                    "; badPaperShaders=" + badPaper + "; bakedWallLights=" + bakedWalls.Count +
                    "; placed=" + owned.Count + "; placement=" + placement +
                    "; URP Additional Lights=" + (urp != null ? urp.additionalLightsRenderingMode.ToString() : "not URP"),
                    this);
            }
            if (!ready && !warned)
            {
                warned = true;
                Debug.LogWarning("[KZ Lighting V4] No verified stage placement yet. Wall control remains active. Check P0_StageCentre / D_Row01Seat07 and model root.", this);
            }
        }

        private static bool IsKey(string n)
        {
            string c = Compact(n);
            return c == "stagekeyleft" || c == "stagekeyright";
        }

        private void TryLayout(List<Transform> all, List<Light> lights, List<Renderer> renderers)
        {
            Vector3 stage;
            Vector3 toward;
            Vector3 firstRow;
            if (stagePoint != null && seatPoint != null)
            {
                stage = stagePoint.position;
                firstRow = seatPoint.position;
                toward = Vector3.ProjectOnPlane(firstRow - stage, Vector3.up);
                placement = "authoring anchors";
            }
            else if (theatre != null &&
                     theatre.name.StartsWith("KZ_OperaHouse_P0_V03_FULL", StringComparison.OrdinalIgnoreCase) &&
                     UniqueAnchor(all, theatre, "03_Auditorium") != null &&
                     UniqueAnchor(all, theatre, "04_Stage") != null)
            {
                // Archived V03 FULL layout: stage=(0,.9,7.5), seat=(0,.59,2.4).
                // Permit this fallback only if two live original wall lights
                // agree with the archived left/right coordinate system.
                bool l = false, r = false;
                foreach (Light lamp in lights)
                {
                    if (lamp == null || !lamp.gameObject.activeInHierarchy ||
                        !InScope(lamp.transform, theatre) || !WallName(lamp.name)) continue;
                    Vector3 p = theatre.InverseTransformPoint(lamp.transform.position);
                    if (Mathf.Abs(p.y - 3.45f) > 0.8f || p.z < -9.5f || p.z > 4.2f) continue;
                    if (Mathf.Abs(p.x + 9.1f) < 1.0f) l = true;
                    if (Mathf.Abs(p.x - 9.1f) < 1.0f) r = true;
                }
                if (!l || !r) return;
                stage = stagePoint != null ? stagePoint.position :
                    theatre.TransformPoint(new Vector3(0f, 0.9f, 7.5f));
                firstRow = seatPoint != null ? seatPoint.position :
                    theatre.TransformPoint(new Vector3(0f, 0.59f, 2.4f));
                toward = Vector3.ProjectOnPlane(firstRow - stage, Vector3.up);
                placement = "verified archived V03 layout";
            }
            else
            {
                // If the seat marker is absent, stage lighting can still work
                // from the stage marker and existing key-lamp positions.
                if (stagePoint == null) return;
                Light l = null, r = null;
                int lc = 0, rc = 0;
                foreach (Light lamp in lights)
                {
                    if (lamp == null || !InScope(lamp.transform, theatre) ||
                        !lamp.gameObject.activeInHierarchy || lamp.type != LightType.Spot) continue;
                    if (Compact(lamp.name) == "stagekeyleft") { l = lamp; lc++; }
                    if (Compact(lamp.name) == "stagekeyright") { r = lamp; rc++; }
                }
                if (lc != 1 || rc != 1) return;
                stage = stagePoint.position;
                toward = Vector3.ProjectOnPlane((l.transform.position + r.transform.position) * 0.5f - stage, Vector3.up);
                if (toward.magnitude < 1.5f || toward.magnitude > 12f) return;
                firstRow = stage + toward.normalized * 5.1f - Vector3.up * 0.3f;
                placement = "stage anchor and existing key positions";
            }

            float depth = toward.magnitude;
            if (depth < 1.5f || depth > 15f || Mathf.Abs(firstRow.y - stage.y) > 3.5f) return;
            stagePosition = stage;
            audienceDirection = toward / depth;
            Vector3 side = Vector3.Cross(audienceDirection, Vector3.up).normalized;

            // Match the actual receiving render layers, without a uint-to-int
            // implicit conversion and without editing pipeline assets.
            uint mask = 0u;
            foreach (Renderer r in renderers)
                if (r != null && r.gameObject.activeInHierarchy && InScope(r.transform, theatre) &&
                    (r.bounds.center - stage).sqrMagnitude < 400f)
                    mask |= r.renderingLayerMask;
            targetLayers = mask != 0u ? unchecked((int)mask) : 1;

            float h = Mathf.Clamp(keyHeight, 2.8f, 4.2f);
            float d = Mathf.Clamp(keyDistance, 1.8f, 3.2f);
            float spacing = Mathf.Clamp(keySpacing, 2.5f, 4.2f);
            Vector3 target = stage + Vector3.up * 0.25f;
            left = Spot("Stage_Key_Left_V4", stage + audienceDirection * d - side * spacing + Vector3.up * h, target, 12f, 58f, 38f);
            right = Spot("Stage_Key_Right_V4", stage + audienceDirection * d + side * spacing + Vector3.up * h, target, 12f, 58f, 38f);
            centre = Spot("Stage_Centre_Fill", stage + audienceDirection * 1.1f + Vector3.up * 3f, target, 7.5f, 48f, 30f);
            Vector3 frontTarget = firstRow + audienceDirection * Mathf.Clamp(depth * 0.45f, 1.5f, 3f);
            Vector3 rearTarget = firstRow + audienceDirection * Mathf.Clamp(depth * 1.45f, 4f, 8f);
            front = Spot("Auditorium_Soft_Fill", frontTarget + Vector3.up * 3.3f, frontTarget, 9f, 105f, 70f);
            rear = Spot("Auditorium_Rear_Fill", rearTarget + Vector3.up * 3.5f, rearTarget, 9f, 105f, 70f);
            if (seatPoint != null) MakeFocus();
            ready = true;
            Debug.Log("[KZ Lighting V4] steady lights placed: " + placement +
                      "; stage " + stage.ToString("F2") + "; renderMask=" + targetLayers, this);
        }

        private Light Spot(string name, Vector3 position, Vector3 target, float range, float outer, float inner)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(transform, false);
            g.transform.position = position;
            Vector3 forward = (target - position).normalized;
            Vector3 up = Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.98f ? Vector3.forward : Vector3.up;
            g.transform.rotation = Quaternion.LookRotation(forward, up);
            Light l = g.AddComponent<Light>();
            l.type = LightType.Spot;
            l.useColorTemperature = false;
            l.range = range;
            l.spotAngle = outer;
            l.innerSpotAngle = inner;
            l.shadows = LightShadows.None;
            l.cookie = null;
            l.cullingMask = ~0;
            l.renderingLayerMask = targetLayers;
            l.intensity = 0f;
            l.enabled = false;
            owned.Add(l);
            return l;
        }

        private void MakeFocus()
        {
            if (seatPoint == null || focus != null) return;
            Vector3 target = seatPoint.position + Vector3.up * 0.30f;
            Vector3 pos = seatPoint.position - audienceDirection * Mathf.Clamp(focusStagewardOffset, 0f, 1f)
                + Vector3.up * Mathf.Clamp(focusHeight, 2f, 3.5f);
            focus = Spot("Seat07_Focus_V4", pos, target, 5f, 52f, 32f);
        }

        private void Apply(Light l, Color color, float intensity)
        {
            if (l == null) return;
            l.color = color;
            float darkness = director != null ? director.AuditoriumDarkness : 0f;
            l.intensity = Mathf.Max(0f, intensity) * (1f - darkness);
            l.enabled = l.intensity > 0.001f;
        }

        private void ApplyPaper(bool off)
        {
            if (paperApplied && paperOff == off) return;
            foreach (PaperState p in paper)
            {
                if (p.renderer == null) continue;
                p.renderer.SetPropertyBlock(off ? p.off : (p.before.isEmpty ? null : p.before), p.slot);
            }
            paperOff = off;
            paperApplied = true;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || !Supported(gameObject.scene)) return;
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 1.5f;
                Scan();
            }

            bool echo = KZMainlineTheatre.IsEchoActive ||
                        (director != null && !director.isPrologue && director.echo1992Group != null &&
                         director.echo1992Group.activeInHierarchy);
            KZGameSession session = KZGameSession.Instance;
            bool anomaly = director != null && director.isPrologue && session != null &&
                           session.HasFlag(KZFlags.AnomalyStarted) &&
                           !session.HasFlag(KZFlags.AnomalyResolved);
            float step = Time.unscaledDeltaTime / Mathf.Max(0.05f, transitionSeconds);
            blend = Mathf.MoveTowards(blend, echo ? 1f : 0f, step);
            anomalyBlend = Mathf.MoveTowards(anomalyBlend, anomaly ? 1f : 0f, step);

            // No anchor or prefab reference is required to extinguish the old
            // wall lights. No old material asset is overwritten.
            litWalls = 0;
            foreach (LightState state in walls.Values)
            {
                if (state.lamp == null) continue;
                state.lamp.intensity = Mathf.Max(0f, state.intensity) * blend * Mathf.Max(0f, echoWallMultiplier);
                state.lamp.enabled = state.enabled && state.lamp.intensity > 0.001f;
                if (state.lamp.enabled) litWalls++;
            }
            ApplyPaper(!echo);
            if (storyColorState != null && storyColorState.lamp != null)
            {
                storyColorState.lamp.useColorTemperature = false;
                storyColorState.lamp.color = Color.Lerp(realityStageColor, echoStageColor, blend);
            }
            if (seatFocus != null) seatFocus.enabled = false;

            if (!ready) return;
            foreach (LightState state in oldKeys.Values)
                if (state.lamp != null) state.lamp.enabled = false;

            Color stage = Color.Lerp(realityStageColor, echoStageColor, blend);
            Color house = Color.Lerp(new Color(.83f, .89f, .97f), new Color(1f, .8f, .58f), blend);
            // Moderate settings: previous V3's 43.2 intensity would be too high
            // once binding actually works. Do not follow narrative lamp power.
            float key = Mathf.Lerp(Mathf.Clamp(realityKeyMultiplier, 8f, 16f) * 1.4f,
                                   Mathf.Clamp(echoKeyMultiplier, 0f, 8f) * 1.4f, blend);
            Apply(left, stage, key);
            Apply(right, stage, key);
            Apply(centre, stage, Mathf.Lerp(Mathf.Clamp(realityCentreFillIntensity, 4f, 10f), 3.5f, blend));
            Apply(front, house, Mathf.Lerp(Mathf.Clamp(realityAudienceFillIntensity, 3f, 7f), 3.5f, blend));
            Apply(rear, house, Mathf.Lerp(Mathf.Clamp(realityRearFillIntensity, 2.5f, 6f), 2.8f, blend));
            if (focus == null && seatPoint != null) MakeFocus();
            Apply(focus, Color.Lerp(realitySeatColor, echoSeatColor, blend),
                Mathf.Max(0f, anomalySeatIntensity) * anomalyBlend + Mathf.Max(0f, echoSeatIntensity) * blend);
        }

        private void RestoreStoryColor()
        {
            if (storyColorState == null || storyColorState.lamp == null) return;
            storyColorState.lamp.color = storyColorState.color;
            storyColorState.lamp.useColorTemperature = storyColorState.temperature;
        }

        private void ClearLayout()
        {
            foreach (LightState s in oldKeys.Values) s.Restore();
            oldKeys.Clear();
            foreach (Light l in owned)
            {
                if (l == null) continue;
                l.enabled = false;
                l.gameObject.SetActive(false);
                Destroy(l.gameObject);
            }
            owned.Clear();
            left = right = centre = front = rear = focus = null;
            ready = false;
            placement = "waiting";
        }

        private void OnDisable()
        {
            if (!Application.isPlaying) return;
            ClearLayout();
            foreach (LightState s in walls.Values) s.Restore();
            walls.Clear();
            foreach (PaperState p in paper)
                if (p.renderer != null)
                    p.renderer.SetPropertyBlock(p.before.isEmpty ? null : p.before, p.slot);
            paper.Clear();
            inspected.Clear();
            bakedWalls.Clear();
            RestoreStoryColor();
            storyColorState = null;
            paperApplied = false;
            reported = warned = false;
            blend = anomalyBlend = 0f;
        }
    }
}
