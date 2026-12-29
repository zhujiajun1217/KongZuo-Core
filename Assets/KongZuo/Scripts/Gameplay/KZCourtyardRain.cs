using UnityEngine;
using UnityEngine.Rendering;

namespace KongZuo
{
    // The front steps and the hall share a collider. Use the door plane to keep
    // the entire rainfall volume outside, even while looking out from the foyer.
    internal sealed class KZCourtyardRain
    {
        private readonly GameObject root;
        private readonly Material drops, rings, lightning;
        private readonly LineRenderer[] bolt = new LineRenderer[3];
        private static readonly int Storm = Shader.PropertyToID("_KZStorm");
        private float strikeSide;

        internal KZCourtyardRain(Transform parent, Vector3 threshold)
        {
            var shader = Resources.Load<Shader>("KZCourtyardRain");
            if (!shader)
            {
                Debug.LogError("[空座] 缺少庭院雨幕着色器");
                return;
            }
            root = new GameObject("Courtyard");
            root.transform.SetParent(parent, false);
            root.transform.position = threshold;
            drops = new Material(shader);
            rings = new Material(shader);
            rings.SetFloat("_Shape", 1f);
            lightning = new Material(shader);
            lightning.SetFloat("_Shape", 2f);
            SpawnRain(false);
            SpawnRain(true);
            for (int i = 0; i < bolt.Length; i++)
            {
                var line = new GameObject("Bolt").AddComponent<LineRenderer>();
                line.transform.SetParent(root.transform, false);
                line.enabled = false;
                line.useWorldSpace = false;
                line.sharedMaterial = lightning;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.startWidth = i == 0 ? .32f : .15f;
                line.endWidth = i == 0 ? .09f : .012f;
                line.positionCount = i == 0 ? 50 : 13;
                bolt[i] = line;
            }
            Illuminate(0f);
        }

        private void SpawnRain(bool ripple)
        {
            var host = new GameObject(ripple ? "Ripples" : "Rainfall");
            host.transform.SetParent(root.transform, false);
            host.transform.localPosition = new Vector3(0f, ripple ? .018f : 10f, ripple ? -5.5f : -7.2f);
            var particles = host.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.duration = 1f;
            main.loop = main.prewarm = true;
            main.startSpeed = 0f;
            main.startLifetime = ripple ? .32f : .85f;
            main.maxParticles = ripple ? 200 : 7200;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(.57f, .72f, .86f, .18f), new Color(.77f, .87f, 1f, .48f));
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, .002f, ripple ? 10f : 14f);
            var emission = particles.emission;
            emission.rateOverTime = ripple ? 550f : 8200f;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ripple ? rings : drops;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (ripple)
            {
                renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                main.startSize = new ParticleSystem.MinMaxCurve(.08f, .21f);
                var size = particles.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .15f, 1f, 1f));
                var fade = particles.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) };
                fade.color = gradient;
            }
            else
            {
                renderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                main.startSize3D = true;
                main.startSizeX = new ParticleSystem.MinMaxCurve(.008f, .017f);
                main.startSizeY = new ParticleSystem.MinMaxCurve(.14f, .34f);
                main.startRotation = .082f;
                var velocity = particles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.x = 1f;
                velocity.y = -12f;
                velocity.z = 0f;
            }
            particles.Play();
        }

        internal void Strike(float side)
        {
            if (!root) return;
            strikeSide = side;
            for (int i = 0; i < bolt.Length; i++)
            {
                var line = bolt[i];
                Vector3 p = i == 0 ? new Vector3(side * 28f, 31f, -28f) : bolt[0].GetPosition(12 + i * 6);
                float drift = i == 0 ? Random.Range(-.12f, .12f) : i == 1 ? .52f : -.52f;
                for (int j = 0; j < line.positionCount; j++)
                {
                    line.SetPosition(j, p);
                    p += new Vector3(drift + Random.Range(-.62f, .62f), -.64f, Random.Range(-.35f, .35f));
                }
                line.enabled = true;
            }
        }

        internal void Illuminate(float value)
        {
            if (!root) return;
            // The street backdrop has its own lighting shader and ignores scene lights.
            Shader.SetGlobalVector(Storm, new Vector4(1f, value, strikeSide, 0f));
            if (value < .05f)
                foreach (var line in bolt) line.enabled = false;
        }

        internal void SetVisible(bool visible)
        {
            if (!root) return;
            Illuminate(0f);
            if (!visible) Shader.SetGlobalVector(Storm, Vector4.zero);
            root.SetActive(visible);
        }

        internal void Dispose()
        {
            Shader.SetGlobalVector(Storm, Vector4.zero);
            Object.Destroy(drops);
            Object.Destroy(rings);
            Object.Destroy(lightning);
        }
    }
}
