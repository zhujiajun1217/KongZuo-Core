using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KongZuo
{
    [DisallowMultipleComponent]
    public sealed class KZAuditoriumLightingRig : MonoBehaviour
    {
        [SerializeField] private Texture2D stageCookie;
        [SerializeField] private Light seatFocus;
        [SerializeField] private Color realityStageColor = new Color(0.67f, 0.81f, 1f);
        [SerializeField] private Color echoStageColor = new Color(1f, 0.72f, 0.42f);
        [SerializeField] private Color realitySeatColor = new Color(0.73f, 0.83f, 0.92f);
        [SerializeField] private Color echoSeatColor = new Color(1f, 0.76f, 0.48f);
        [SerializeField] private float stageOuterAngle = 100f;
        [SerializeField] private float stageInnerAngle = 70f;
        [SerializeField] private float transitionSeconds = 1.15f;
        [SerializeField] private float anomalySeatIntensity = 3f;
        [SerializeField] private float echoSeatIntensity = 2f;
        [SerializeField] private string seatAnchorName = "D_Row01Seat07";
        [SerializeField] private float focusHeight = 2.5f;
        [SerializeField] private float focusStagewardOffset = 0.55f;
        [SerializeField] private string stageAnchorName = "P0_StageCentre";
        [SerializeField] private float realityKeyMultiplier = 4.5f;
        [SerializeField] private float echoKeyMultiplier = 3.5f;
        [SerializeField] private float realityWallMultiplier = 0.30f;
        [SerializeField] private float echoWallMultiplier = 1.15f;
        [SerializeField] private float keyHeight = 3.8f;
        [SerializeField] private float keyDistance = 4.2f;
        [SerializeField] private float keySpacing = 3.2f;

        private sealed class LightState
        {
            public readonly Light lamp;
            public readonly Color color;
            public readonly float intensity;
            public readonly Texture cookie;
            public readonly float outer;
            public readonly float inner;
            public readonly bool temperature;
            public readonly Vector3 position;
            public readonly Quaternion rotation;

            public LightState(Light source)
            {
                lamp = source;
                color = source.color;
                intensity = source.intensity;
                cookie = source.cookie;
                outer = source.spotAngle;
                inner = source.innerSpotAngle;
                temperature = source.useColorTemperature;
                position = source.transform.position;
                rotation = source.transform.rotation;
            }

            public void Restore(bool restoreIntensity, bool restoreTransform)
            {
                if (lamp == null) return;
                lamp.color = color;
                if (restoreIntensity) lamp.intensity = intensity;
                lamp.cookie = cookie;
                if (lamp.type == LightType.Spot)
                {
                    lamp.spotAngle = outer;
                    lamp.innerSpotAngle = inner;
                }
                lamp.useColorTemperature = temperature;
                if (restoreTransform)
                    lamp.transform.SetPositionAndRotation(position, rotation);
            }
        }

        private KZStoryDirector director;
        private Light stage;
        private LightState stageState;
        private readonly List<LightState> keys = new List<LightState>();
        private readonly List<LightState> walls = new List<LightState>();
        private Transform seat;
        private Transform stageAnchor;
        private float baseStageIntensity;
        private float echoBlend;
        private float anomalyBlend;
        private float nextSearch;
        private float firstAttempt;
        private bool initialized;
        private bool bindingWarning;
        private bool assetWarning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallInitialScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                Install(SceneManager.GetSceneAt(i), LoadSceneMode.Single);
        }

        private static void Install(Scene scene, LoadSceneMode mode)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            if (scene.name != KZSceneNames.Prologue && scene.name != KZSceneNames.ChapterOne) return;

            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<KZAuditoriumLightingRig>(true) != null) return;

            GameObject prefab = Resources.Load<GameObject>("KongZuoLighting/KZ_AuditoriumLighting");
            if (prefab == null || prefab.GetComponent<KZAuditoriumLightingRig>() == null)
            {
                Debug.LogError("KZ_AuditoriumLighting: required Resources prefab or controller is missing.");
                return;
            }

            GameObject instance = Instantiate(prefab);
            instance.name = prefab.name;
            if (instance.scene != scene)
                SceneManager.MoveGameObjectToScene(instance, scene);
        }

        private void OnEnable()
        {
            firstAttempt = Time.unscaledTime;
            nextSearch = 0f;
            bindingWarning = false;
        }

        private Transform FindAnchor(string anchorName)
        {
            Transform result = null;
            if (string.IsNullOrEmpty(anchorName)) return null;
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (Transform candidate in root.GetComponentsInChildren<Transform>(false))
                {
                    if (candidate.name != anchorName) continue;
                    if (result != null) return null;
                    result = candidate;
                }
            }
            return result;
        }

        private KZStoryDirector FindDirector()
        {
            KZStoryDirector result = null;
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (KZStoryDirector candidate in root.GetComponentsInChildren<KZStoryDirector>(false))
                {
                    if (!candidate.isActiveAndEnabled || candidate.stageLamp == null ||
                        candidate.stageLamp.type != LightType.Spot) continue;
                    if (result != null) return null;
                    result = candidate;
                }
            }
            return result;
        }

        private bool Initialize()
        {
            if (seatFocus == null || stageCookie == null)
            {
                if (!assetWarning)
                {
                    Debug.LogError("KZ_AuditoriumLighting: prefab light or stage cookie is not assigned.", this);
                    assetWarning = true;
                }
                return false;
            }

            director = FindDirector();
            if (director == null)
            {
                if (!bindingWarning && Time.unscaledTime - firstAttempt > 2f)
                {
                    Debug.LogWarning("KZ_AuditoriumLighting: cannot find one active story director with its stage light.", this);
                    bindingWarning = true;
                }
                return false;
            }

            stage = director.stageLamp;
            stageState = new LightState(stage);
            baseStageIntensity = stage.intensity > 0.001f ? stage.intensity : 1.7f;
            stageAnchor = FindAnchor(stageAnchorName);
            seat = FindAnchor(seatAnchorName);
            keys.Clear();
            walls.Clear();

            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (Light candidate in root.GetComponentsInChildren<Light>(false))
                {
                    if (candidate == stage || candidate == seatFocus ||
                        !candidate.isActiveAndEnabled) continue;

                    if (stageAnchor != null && candidate.transform.root != stageAnchor.root) continue;

                    if (candidate.type == LightType.Spot &&
                        (candidate.name == "Stage_Key_Left" || candidate.name == "Stage_Key_Right"))
                        keys.Add(new LightState(candidate));
                    else if (candidate.type == LightType.Point && candidate.name == "Wall_Lantern")
                        walls.Add(new LightState(candidate));
                }
            }

            if (keys.Count != 2)
                Debug.LogWarning("KZ_AuditoriumLighting: expected two active model stage lights; only found " + keys.Count + ".", this);

            stage.useColorTemperature = false;
            stage.cookie = stageCookie;
            stage.spotAngle = Mathf.Clamp(stageOuterAngle, 1f, 179f);
            stage.innerSpotAngle = Mathf.Clamp(stageInnerAngle, 0f, stage.spotAngle);

            if (stageAnchor != null)
            {
                Vector3 centre = stageAnchor.position;
                Aim(stage, centre + Vector3.up * 0.65f);

                if (seat != null)
                {
                    Vector3 audienceDirection = Vector3.ProjectOnPlane(seat.position - centre, Vector3.up);
                    if (audienceDirection.sqrMagnitude > 0.01f)
                    {
                        audienceDirection.Normalize();
                        Vector3 side = Vector3.Cross(audienceDirection, Vector3.up).normalized;
                        foreach (LightState state in keys)
                        {
                            float sign = state.lamp.name == "Stage_Key_Left" ? -1f : 1f;
                            state.lamp.transform.position = centre
                                + audienceDirection * Mathf.Max(1f, keyDistance)
                                + side * sign * Mathf.Max(0.5f, keySpacing)
                                + Vector3.up * Mathf.Max(1f, keyHeight);
                            Aim(state.lamp, centre);
                        }
                    }
                }
            }

            foreach (LightState state in keys)
            {
                state.lamp.useColorTemperature = false;
                state.lamp.spotAngle = 65f;
                state.lamp.innerSpotAngle = 42f;
            }

            seatFocus.enabled = false;
            initialized = true;
            return true;
        }

        private static void Aim(Light lamp, Vector3 target)
        {
            Vector3 direction = target - lamp.transform.position;
            if (direction.sqrMagnitude < 0.0001f) return;
            Vector3 up = Mathf.Abs(Vector3.Dot(direction.normalized, Vector3.up)) > 0.99f
                ? Vector3.forward : Vector3.up;
            lamp.transform.rotation = Quaternion.LookRotation(direction, up);
        }

        private void LateUpdate()
        {
            if (!initialized)
            {
                if (Time.unscaledTime < nextSearch) return;
                nextSearch = Time.unscaledTime + 0.5f;
                if (!Initialize()) return;
            }

            if (director == null || !director.isActiveAndEnabled || stage == null)
            {
                Restore();
                firstAttempt = Time.unscaledTime;
                return;
            }

            bool echo = !director.isPrologue && director.echo1992Group != null &&
                        director.echo1992Group.activeInHierarchy;
            KZGameSession session = KZGameSession.Instance;
            bool anomaly = director.isPrologue && session != null &&
                           session.HasFlag(KZFlags.AnomalyStarted) &&
                           !session.HasFlag(KZFlags.AnomalyResolved);
            float step = Time.deltaTime / Mathf.Max(0.05f, transitionSeconds);
            echoBlend = Mathf.MoveTowards(echoBlend, echo ? 1f : 0f, step);
            anomalyBlend = Mathf.MoveTowards(anomalyBlend, anomaly ? 1f : 0f, step);

            Color stageColor = Color.Lerp(realityStageColor, echoStageColor, echoBlend);
            stage.color = stageColor;

            float envelope = stage.isActiveAndEnabled
                ? Mathf.Clamp(stage.intensity / baseStageIntensity, 0f, 3f) : 0f;
            float keyMultiplier = Mathf.Max(0f, Mathf.Lerp(realityKeyMultiplier, echoKeyMultiplier, echoBlend));
            float wallMultiplier = Mathf.Max(0f, Mathf.Lerp(realityWallMultiplier, echoWallMultiplier, echoBlend));

            foreach (LightState state in keys)
            {
                if (state.lamp == null) continue;
                state.lamp.color = stageColor;
                state.lamp.intensity = state.intensity * keyMultiplier * envelope;
            }

            foreach (LightState state in walls)
                if (state.lamp != null) state.lamp.intensity = state.intensity * wallMultiplier;

            if (seat == null && (echo || anomaly) && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 1f;
                seat = FindAnchor(seatAnchorName);
            }

            if (seat == null || !seat.gameObject.activeInHierarchy)
            {
                seatFocus.enabled = false;
                return;
            }

            Vector3 target = seat.position;
            Vector3 stageward = Vector3.ProjectOnPlane(
                (stageAnchor != null ? stageAnchor.position : stage.transform.position) - target, Vector3.up);
            if (stageward.sqrMagnitude > 0.001f) stageward.Normalize();
            seatFocus.transform.position = target + Vector3.up * Mathf.Max(0.5f, focusHeight)
                + stageward * focusStagewardOffset;
            Aim(seatFocus, target);
            seatFocus.color = Color.Lerp(realitySeatColor, echoSeatColor, echoBlend);
            seatFocus.intensity = envelope > 0.001f
                ? Mathf.Max(0f, anomalySeatIntensity) * anomalyBlend
                  + Mathf.Max(0f, echoSeatIntensity) * echoBlend : 0f;
            seatFocus.enabled = seatFocus.intensity > 0.001f;
        }

        private void Restore()
        {
            if (!initialized) return;
            if (seatFocus != null) seatFocus.enabled = false;
            if (stageState != null) stageState.Restore(false, true);
            foreach (LightState state in keys) state.Restore(true, true);
            foreach (LightState state in walls) state.Restore(true, false);
            keys.Clear();
            walls.Clear();
            stageState = null;
            initialized = false;
            echoBlend = 0f;
            anomalyBlend = 0f;
            nextSearch = 0f;
        }

        private void OnDisable()
        {
            Restore();
        }
    }
}
