using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KongZuo
{
    // Only alive for the 1992 east-door performance. The bolt is the spatial reference,
    // and the story clock drives both the volume and the moving lights.
    internal sealed class KZEastDoorFire : System.IDisposable
    {
        readonly GameObject root;
        readonly Material material;
        readonly Texture3D noise;
        readonly Mesh mesh;
        readonly Light left, right;
        readonly UniversalAdditionalCameraData cameraData;
        readonly CameraOverrideOption previousDepth;
        readonly bool reduced;

        public KZEastDoorFire(Camera camera, Transform origin, Transform bolt)
        {
            var shader = Resources.Load<Shader>("EastDoorFire");
            if (!shader || !shader.isSupported)
            {
                Debug.LogError("[空座] 东门烟火着色器无法加载。");
                return;
            }
            reduced = PlayerPrefs.GetInt("KongZuo.UI.ReducedMotion", 0) == 1;
            if (camera && camera.TryGetComponent(out cameraData))
            {
                previousDepth = cameraData.requiresDepthOption;
                cameraData.requiresDepthOption = CameraOverrideOption.On;
            }

            var floor = bolt ? bolt.position : origin.position + origin.right * .15f;
            floor.y = origin.position.y;
            root = new GameObject("东门残响 · 走廊火场", typeof(MeshFilter), typeof(MeshRenderer));
            root.transform.SetPositionAndRotation(floor, Quaternion.LookRotation(-origin.right, Vector3.up));
            mesh = BuildVolume();
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            noise = Noise();
            material = new Material(shader);
            material.SetTexture("_Turbulence", noise);
            renderer.sharedMaterial = material;
            left = Bounce("木阶火光", new Vector3(1.58f, 1.07f, 2.7f));
            right = Bounce("化妆间火光", new Vector3(-1.42f, 1.19f, 1.48f));
            Sample(0f);
        }

        Light Bounce(string name, Vector3 position)
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = position;
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, .48f, .18f);
            lamp.range = 4.6f;
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        // Filtered, repeating random values. Independent channels allow the flow to
        // distort in three directions without generating new textures each frame.
        static Texture3D Noise()
        {
            const int n = 48;
            var tex = new Texture3D(n, n, n, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "EastDoorFlow" };
            var bytes = new byte[4 * n * n * n];
            new System.Random(1992).NextBytes(bytes);
            tex.SetPixelData(bytes, 0);
            tex.Apply(false, true);
            return tex;
        }

        static Mesh BuildVolume()
        {
            // A single closed box, with the camera inside it at the observation mark.
            // The remaining triangles are ember trails expanded by the vertex shader.
            const int count = 112;
            var points = new Vector3[8 + 4 * count];
            var uv = new Vector3[points.Length];
            var faces = new int[36 + count * 6];
            int[] box = { 0,2,3, 0,3,1, 4,5,7, 4,7,6, 0,4,6, 0,6,2,
                          1,3,7, 1,7,5, 0,1,5, 0,5,4, 2,6,7, 2,7,3 };
            box.CopyTo(faces, 0);
            for (int i = 0; i < 8; i++)
                points[i] = new Vector3((i & 1) == 0 ? -4 : 6, (i & 2) == 0 ? -1 : 6, (i & 4) == 0 ? -2 : 8);
            int[] quad = { 0,1,2, 1,3,2 };
            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < 4; j++)
                    uv[8 + i * 4 + j] = new Vector3((j & 1) * 2 - 1, (j & 2) - 1, i + 1);
                for (int j = 0; j < 6; j++)
                    faces[36 + i * 6 + j] = 8 + 4 * i + quad[j];
            }
            var result = new Mesh { name = "EastDoorVolume", vertices = points, triangles = faces };
            result.SetUVs(0, uv);
            result.UploadMeshData(true);
            return result;
        }

        public void Sample(float seconds)
        {
            if (!material) return;
            float t = seconds * (reduced ? .36f : 1f);
            float growth = Mathf.SmoothStep(0, 1, seconds / 21f);
            float pulse = reduced ? .06f : .26f;
            float a = 1f + pulse * (2f * Mathf.PerlinNoise(t * 5.7f, 2.3f) - 1f);
            float b = 1f + pulse * (2f * Mathf.PerlinNoise(8.4f, t * 6.3f) - 1f);
            material.SetVector("_FireClock", new Vector4(t, growth, a, b));
            left.intensity = a * (2.9f + growth);
            right.intensity = b * (2.4f + growth);
        }

        public void Dispose()
        {
            if (cameraData) cameraData.requiresDepthOption = previousDepth;
            if (root) root.SetActive(false);
            Object.Destroy(root);
            Object.Destroy(mesh);
            Object.Destroy(material);
            Object.Destroy(noise);
        }
    }
}

