using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace KongZuo
{
    // The two eras share the player's original view. During the approach the
    // background plate instead follows the moving lens, one frame at a time.
    internal sealed class KZSeat07Dissolve
    {
        readonly Camera eye;
        readonly GameObject screen;
        readonly Material blend;
        readonly Mesh quad;
        RenderTexture still, playerView;
        Vector4 playerOrigin;

        internal KZSeat07Dissolve(Camera camera)
        {
            eye = camera;
            var shader = Resources.Load<Shader>("Seat07Dissolve");
            if (!eye || !shader || !shader.isSupported) return;
            blend = new Material(shader);
            quad = new Mesh { name = "Seat07 dissolve" };
            quad.vertices = new[] { new Vector3(-1,-1), new Vector3(-1,1), new Vector3(1,1), new Vector3(1,-1) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            screen = new GameObject("Seat07_Dissolve", typeof(MeshFilter), typeof(MeshRenderer));
            screen.transform.SetParent(eye.transform, false);
            screen.transform.localPosition = Vector3.forward * (eye.nearClipPlane + .1f);
            screen.GetComponent<MeshFilter>().sharedMesh = quad;
            var renderer = screen.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.allowOcclusionWhenDynamic = false;
            renderer.sharedMaterial = blend;
            screen.SetActive(false);
        }

        internal void Capture(Vector3 origin, bool local = false, bool showYear = false)
        {
            if (!screen || !eye) return;
            screen.SetActive(false);
            var point = eye.WorldToViewportPoint(origin);
            var target = eye.targetTexture;
            var active = RenderTexture.active;
            float aspect = eye.aspect;
            int width = Mathf.Clamp(eye.pixelWidth, 960, 2560);
            int height = Mathf.Max(1, Mathf.RoundToInt(width / aspect));
            if (!still) still = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            try
            {
                eye.targetTexture = still;
                eye.Render();
            }
            finally
            {
                eye.targetTexture = target;
                RenderTexture.active = active;
            }
            blend.SetTexture("_Still", still);
            if (showYear) blend.SetTexture("_Year", Resources.Load<Texture2D>("Seat07Year"));
            blend.SetFloat("_ShowYear", showYear ? 1f : 0f);
            Vector4 center = new Vector4(Mathf.Clamp01(point.x), Mathf.Clamp01(point.y), aspect, local ? 1f : 0f);
            if (showYear) playerOrigin = center;
            blend.SetVector("_Origin", center);
            blend.SetFloat("_Progress", 0f);
            screen.SetActive(true);
        }

        internal IEnumerator Reveal(float duration, bool keepPlayerView = false)
        {
            if (!screen || !still) yield break;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                blend.SetFloat("_Progress", t / duration);
                yield return null;
            }
            if (keepPlayerView)
            {
                playerView = still;
                still = null;
            }
            Clear();
        }

        internal void RevealActor(Renderer[] parts, Vector3 origin, float amount)
        {
            if (!screen || !eye) return;
            if (amount >= 1f)
            {
                Clear();
                return;
            }
            // Render only the moving background into the reusable texture.
            // Never toggle the rig or its animation while taking the plate.
            foreach (var part in parts) part.forceRenderingOff = true;
            try { Capture(origin, local: true); }
            finally
            {
                foreach (var part in parts) part.forceRenderingOff = false;
            }
            blend.SetFloat("_Progress", amount);
        }

        internal void ReturnToPlayer(float amount)
        {
            if (!screen || !playerView) return;
            blend.SetTexture("_Still", playerView);
            blend.SetVector("_Origin", playerOrigin);
            blend.SetFloat("_ShowYear", 0f);
            blend.SetFloat("_Progress", 1f - Mathf.Clamp01(amount));
            screen.SetActive(true);
        }

        void Clear()
        {
            if (screen) screen.SetActive(false);
            if (blend) blend.SetTexture("_Still", null);
            if (still) RenderTexture.ReleaseTemporary(still);
            still = null;
        }

        internal void Release()
        {
            Clear();
            if (playerView) RenderTexture.ReleaseTemporary(playerView);
            playerView = null;
            if (screen) Object.Destroy(screen);
            if (quad) Object.Destroy(quad);
            if (blend) Object.Destroy(blend);
        }
    }
}
