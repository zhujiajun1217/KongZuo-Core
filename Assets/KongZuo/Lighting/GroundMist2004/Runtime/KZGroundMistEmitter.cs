using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KongZuo
{
    [DisallowMultipleComponent]
    public sealed class KZGroundMistEmitter : MonoBehaviour
    {
        [SerializeField] private Material mistMaterial;
        [SerializeField] private Vector3 areaSize = new Vector3(6f, 0.14f, 3f);
        [SerializeField, Min(0f)] private float floorOffset = 0.36f;
        [SerializeField, Range(0f, 1f)] private float opacity = 0.26f;
        [SerializeField, Range(0f, 15f)] private float emissionRate = 3.2f;
        [SerializeField, Range(0f, 0.6f)] private float driftSpeed = 0.13f;
        [SerializeField] private Vector2 widthRange = new Vector2(1.7f, 3.3f);
        [SerializeField] private Vector2 heightRange = new Vector2(0.35f, 0.68f);
        [SerializeField] private Vector2 lifetimeRange = new Vector2(10f, 15f);
        [SerializeField, Range(12, 160)] private int maxParticles = 90;

        private ParticleSystem particles;

        private void OnEnable()
        {
            if (!Application.isPlaying || !gameObject.scene.IsValid() ||
                gameObject.scene.name != "01_Prologue")
                return;

            if (mistMaterial == null || mistMaterial.shader == null ||
                !mistMaterial.shader.isSupported ||
                mistMaterial.shader.name == "Hidden/InternalErrorShader")
            {
                Debug.LogWarning("[KZ GroundMist] Mist material is missing or unsupported.", this);
                return;
            }

            if (particles == null)
            {
                var child = new GameObject("GroundMist_Particles");
                child.SetActive(false);
                child.layer = gameObject.layer;
                child.transform.SetParent(transform, false);
                particles = child.AddComponent<ParticleSystem>();
                var renderer = child.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = mistMaterial;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.alignment = ParticleSystemRenderSpace.View;
                renderer.sortMode = ParticleSystemSortMode.Distance;
                renderer.minParticleSize = 0f;
                renderer.maxParticleSize = 0.65f;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
                {
                    ParticleSystemVertexStream.Position,
                    ParticleSystemVertexStream.Color,
                    ParticleSystemVertexStream.UV
                });
                Configure();
                child.SetActive(true);
            }
            else
            {
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                Configure();
            }

            particles.Play(false);
        }

        private static ParticleSystem.MinMaxCurve Range(Vector2 range, float min)
        {
            float a = Mathf.Max(min, Mathf.Min(range.x, range.y));
            float b = Mathf.Max(a, Mathf.Max(range.x, range.y));
            return new ParticleSystem.MinMaxCurve(a, b);
        }

        private void Configure()
        {
            particles.transform.localPosition = new Vector3(0f, floorOffset, 0f);
            particles.transform.localRotation = Quaternion.identity;
            particles.transform.localScale = Vector3.one;

            var main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = Mathf.Max(16f, Mathf.Max(lifetimeRange.x, lifetimeRange.y) + 1f);
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.startLifetime = Range(lifetimeRange, 0.1f);
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.startSize3D = true;
            main.startSizeX = Range(widthRange, 0.05f);
            main.startSizeY = Range(heightRange, 0.05f);
            main.startSizeZ = 1f;
            main.startRotation3D = false;
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 1f, 1f, opacity * 0.55f),
                new Color(1f, 1f, 1f, opacity));
            main.maxParticles = maxParticles;

            var emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = emissionRate;
            emission.rateOverDistance = 0f;

            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(0.1f, areaSize.x),
                Mathf.Max(0.02f, areaSize.y), Mathf.Max(0.1f, areaSize.z));
            shape.position = Vector3.zero;
            shape.rotation = Vector3.zero;

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(driftSpeed * 0.65f, driftSpeed * 1.15f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.004f, 0.004f);
            velocity.z = new ParticleSystem.MinMaxCurve(-driftSpeed * 0.15f, driftSpeed * 0.25f);

            var noise = particles.noise;
            noise.enabled = true;
            noise.separateAxes = true;
            noise.strengthX = 0.12f;
            noise.strengthY = 0.025f;
            noise.strengthZ = 0.08f;
            noise.frequency = 0.24f;
            noise.scrollSpeed = 0.11f;
            noise.damping = true;
            noise.octaveCount = 1;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.22f),
                    new GradientAlphaKey(0.8f, 0.65f), new GradientAlphaKey(0f, 1f) });
            var color = particles.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = false;
            size.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.75f),
                    new Keyframe(0.55f, 1f), new Keyframe(1f, 1.12f)));
        }

        private void OnDisable()
        {
            if (particles != null)
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnDrawGizmosSelected()
        {
            var previous = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.49f, 0.70f, 0.82f, 0.8f);
            Gizmos.DrawWireCube(new Vector3(0f, floorOffset, 0f), areaSize);
            Gizmos.matrix = previous;
        }
    }
}
