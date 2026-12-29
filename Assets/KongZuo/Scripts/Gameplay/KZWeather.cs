using UnityEngine;

namespace KongZuo
{
    // One storm follows the shared theatre across all three gameplay scenes.
    [DisallowMultipleComponent]
    public sealed class KZWeather : MonoBehaviour
    {
        private AudioSource rain, thunder;
        private AudioLowPassFilter walls;
        private AudioClip clap, roll;
        private Light flash;
        private KZCourtyardRain courtyard;
        private float nextStrike, thunderDelay, flashTime, peak, exposure;
        private bool suppressed, distant;

        private void Awake()
        {
            rain = Source("Rain", true);
            walls = rain.gameObject.AddComponent<AudioLowPassFilter>();
            walls.lowpassResonanceQ = 1f;
            rain.clip = Load("Rain");
            thunder = Source("Thunder", false);
            clap = Load("ThunderClap");
            roll = Load("ThunderRoll");

            var lightObject = new GameObject("Lightning");
            lightObject.transform.SetParent(transform, false);
            flash = lightObject.AddComponent<Light>();
            flash.enabled = false;
            flash.type = LightType.Directional;
            flash.shadows = LightShadows.None;
            flash.color = new Color(.64f, .78f, 1f);
            var door = KZMainlineTheatre.Entrance;
            if (door) courtyard = new KZCourtyardRain(transform, door.transform.position);
            nextStrike = Random.Range(5f, 10f);
        }

        private AudioSource Source(string label, bool loop)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        private static AudioClip Load(string name)
        {
            var clip = Resources.Load<AudioClip>("KZWeather/" + name);
            if (!clip) Debug.LogError("[空座] 缺少天气音效 " + name);
            return clip;
        }

        private void LateUpdate()
        {
            var story = KZStoryDirector.Current;
            var chapterTwo = KZChapter02Director.Current;
            // Directors include fades, pauses and replays outside the visible 1992 set.
            bool echo = KZStoryDirector.DirectingEcho || (chapterTwo && chapterTwo.IsEcho) ||
                        KZMainlineTheatre.IsEchoActive;
            if (echo != suppressed) SetEcho(echo);
            if (echo || AudioListener.pause) return;

            var player = story ? story.player : chapterTwo ? chapterTwo.player : null;
            UpdateMix(player, Time.deltaTime);
            UpdateStorm(story, Time.deltaTime);
        }

        private void SetEcho(bool echo)
        {
            suppressed = echo;
            courtyard?.SetVisible(!echo);
            if (!echo)
            {
                rain.UnPause();
                return;
            }
            rain.Pause();
            rain.volume = 0f;
            thunder.Stop();
            thunderDelay = flashTime = 0f;
            flash.enabled = false;
            nextStrike = Random.Range(10f, 24f);
        }

        private void UpdateMix(KZFirstPersonPlayer player, float dt)
        {
            var door = KZMainlineTheatre.Entrance;
            float outside = player && door
                ? Mathf.InverseLerp(-3f, 1.2f, door.transform.position.z - player.transform.position.z)
                : 0f;
            exposure = Mathf.MoveTowards(exposure, outside, dt * 2f);
            walls.cutoffFrequency = Mathf.Lerp(2300f, 18000f, exposure);
            rain.volume = Mathf.MoveTowards(rain.volume, Mathf.Lerp(.13f, .26f, exposure), dt * .42f);
            if (rain.clip && !rain.isPlaying) rain.Play();
            thunder.volume = Mathf.Lerp(.34f, .56f, exposure);
        }

        private void UpdateStorm(KZStoryDirector story, float dt)
        {
            nextStrike -= dt;
            if (nextStrike <= 0f && !thunder.isPlaying)
            {
                nextStrike = Random.Range(24f, 54f);
                distant = Random.value < .55f;
                thunderDelay = distant ? Random.Range(1.6f, 3.4f) : Random.Range(.45f, 1.35f);
                if (PlayerPrefs.GetInt(KZBootstrapEntry.MotionKey, 0) == 0 &&
                    (!story || story.AuditoriumDarkness <= 0f))
                {
                    peak = (distant ? .55f : 1f) * Mathf.Lerp(.58f, 1.45f, exposure);
                    flashTime = .52f;
                    flash.enabled = true;
                    float side = Random.Range(-.65f, .65f);
                    flash.transform.rotation = Quaternion.LookRotation(new Vector3(-side, -.72f, 1f));
                    courtyard?.Strike(side);
                }
            }
            else if (thunderDelay > 0f)
            {
                thunderDelay -= dt;
                if (thunderDelay <= 0f)
                {
                    thunder.clip = distant ? roll : clap;
                    thunder.pitch = Random.Range(.93f, 1.07f);
                    if (thunder.clip) thunder.Play();
                }
            }
            if (flashTime <= 0f) return;
            float strength = Mathf.Pow(flashTime / .52f, 3f);
            flash.intensity = peak * strength;
            flashTime = Mathf.Max(0f, flashTime - dt);
            if (flashTime <= 0f) flash.enabled = false;
            courtyard?.Illuminate(flashTime > 0f ? strength : 0f);
        }

        private void OnDestroy() => courtyard?.Dispose();
    }
}
