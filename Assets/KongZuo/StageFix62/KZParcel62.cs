using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KongZuo
{
    // Geometry is in metres, +Y up, +Z away from the body. Every sample derives
    // from the rest shape. Two independent weights follow the tied ends.
    internal sealed class KZParcel62 : IDisposable
    {
        internal Transform root;
        Mesh mesh;
        Texture2D print;
        readonly Material[] fabrics = new Material[4];
        Vector3[] rest, work, left, right, press;
        Vector3 previous = Vector3.one * -1;
        const string Path = "KZStage62/";

        internal void Create(Transform parent)
        {
            var geo = Resources.Load<TextAsset>(Path + "JinBao");
            var tex = Resources.Load<TextAsset>(Path + "MeiHua");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader || !UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline)
                shader = Shader.Find("Standard") ?? shader;
            if (!geo || !tex || !shader) throw new InvalidOperationException("缺少布包网格、织纹或 Lit 材质。");
            mesh = new Mesh { name = "梅花包袱 · 可收束布角" };
            mesh.MarkDynamic();
            using (var b = new BinaryReader(new MemoryStream(geo.bytes, false)))
            {
                if (b.ReadUInt32() != 0x32365A4B) throw new InvalidDataException("布包模型版本错误");
                int n = b.ReadInt32(), count = b.ReadInt32();
                if (n < 1 || n > 65535 || count != 4) throw new InvalidDataException();
                rest = new Vector3[n]; work = new Vector3[n];
                left = new Vector3[n]; right = new Vector3[n]; press = new Vector3[n];
                var uv = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    var p = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
                    rest[i] = p;
                    uv[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
                    left[i] = b.ReadSingle() * new Vector3(-.058f, .037f, .018f);
                    right[i] = b.ReadSingle() * new Vector3(.058f, .037f, .018f);
                    float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.03f, .135f, p.y));
                    press[i] = k * new Vector3(-p.x * .16f, -.037f, -p.z * .15f);
                }
                mesh.vertices = rest;
                mesh.uv = uv;
                mesh.subMeshCount = count;
                for (int i = 0; i < count; i++)
                {
                    int size = b.ReadInt32();
                    if (size > 300000 || size < 3 || size % 3 != 0) throw new InvalidDataException();
                    var tri = new int[size];
                    for (int j = 0; j < size; j++) tri[j] = b.ReadUInt16();
                    mesh.SetTriangles(tri, i, false);
                }
                mesh.RecalculateNormals();
                mesh.bounds = new Bounds(Vector3.zero, new Vector3(.78f, .65f, .56f));
            }
            print = new Texture2D(256, 256, TextureFormat.RGB24, true, false)
            { name = "梅花棉布", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            // MeiHua contains level 0 only. Unity creates the lower levels in Apply.
            var pixels=tex.bytes;
            if(pixels.Length!=256*256*3) throw new InvalidDataException("梅花棉布纹理尺寸不正确。");
            print.SetPixelData(pixels,0);
            print.Apply(true, true);
            Color[] colors = { Color.white, new Color32(120,45,53,255), new Color32(232,175,104,255), new Color32(178,72,59,255) };
            for (int i = 0; i < fabrics.Length; i++)
            {
                var m = fabrics[i] = new Material(shader) { name = "梅花包袱 " + i };
                m.SetColor(m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color", colors[i]);
                if (i == 0) m.SetTexture(m.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex", print);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .14f);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", .14f);
                if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0);
            }
            root = new GameObject("沈芸 · 梅花布包").transform;
            root.SetParent(parent, false);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterials = fabrics;
        }

        internal void Shape(float l, float r, float squeeze)
        {
            Vector3 state = new Vector3(l, r, squeeze);
            if ((state - previous).sqrMagnitude < .000003f) return;
            previous = state;
            for (int i = 0; i < work.Length; i++)
                work[i] = rest[i] + l * left[i] + r * right[i] + squeeze * press[i];
            mesh.SetVertices(work);
            mesh.RecalculateNormals();
        }
        // 6.3.1 | Fit the strap to the outer surface of the Pair costume.
        // Coordinates below are relative to the hips, in the same scaled frame
        // as KZPacking62. Only the two ends follow the independently rotating bag.
        const int Sections=22, Divisions=6, Last=Sections*Divisions;
        Mesh band;
        readonly Vector3[] path=new Vector3[Sections+1];
        readonly Vector3[] guide=new Vector3[Sections+1];
        readonly Vector3[] strip=new Vector3[2*(Last+1)];
        readonly Vector3[] normals=new Vector3[2*(Last+1)];

        void MakeStrap()
        {
            var obj=new GameObject("布带");
            obj.transform.SetParent(root,false);
            band=new Mesh { name="梅花包袱 · 贴肩织带 6.3.1" };
            band.MarkDynamic();
            var faces=new int[Last*12];
            var uv=new Vector2[strip.Length];
            for(int i=0;i<=Last;i++)
            {
                int j=2*i;
                uv[j]=new Vector2(0,i/(float)Last);
                uv[j+1]=new Vector2(1,i/(float)Last);
                if(i==Last) break;
                int q=i*12;
                faces[q]=j;       faces[q+1]=j+1; faces[q+2]=j+2;
                faces[q+3]=j+1;   faces[q+4]=j+3; faces[q+5]=j+2;
                faces[q+6]=j+2;   faces[q+7]=j+1; faces[q+8]=j;
                faces[q+9]=j+2;   faces[q+10]=j+3; faces[q+11]=j+1;
            }
            band.vertices=strip;
            band.uv=uv;
            band.triangles=faces;
            obj.AddComponent<MeshFilter>().sharedMesh=band;
            obj.AddComponent<MeshRenderer>().sharedMaterial=fabrics[1];
        }

        // A second spline supplies the outward direction. This keeps both edges
        // flat over the shoulder even when the parcel swings past the right hip.
        void FitStrap(Vector3 arm,Vector3 chest,Vector3 a,Vector3 e,float carry)
        {
            float u=Mathf.SmoothStep(0,1,carry), w=Mathf.Sin(carry*Mathf.PI);
            var top=arm+new Vector3(.047f,.104f,-.009f);
            top.y=Mathf.Lerp(top.y,chest.y+.2135f,.62f);
            var h=new Vector3(chest.x,0,chest.z);
            var tilt=arm-chest-new Vector3(-.185f,.102f,0);
            var mid=Vector3.Lerp(chest+new Vector3(-.095f,-.101f,.219f),
                chest+new Vector3(.046f,-.166f,.213f)-.40f*h+w*new Vector3(0,0,.017f),u);
            var low=Vector3.Lerp(Vector3.Lerp(a,mid,.43f),new Vector3(.211f,.122f,.049f),u)
                +w*new Vector3(.094f,.03f,.029f)-(1-u)*new Vector3(0,0,.011f);

            path[0]=a;
            path[1]=Vector3.Lerp(a,low,.48f)+w*new Vector3(.007f,.013f,.008f);
            path[2]=low;
            path[3]=Vector3.Lerp(Vector3.Lerp(low,mid,.55f),new Vector3(.139f,.225f,.146f),u)
                +w*new Vector3(.014f,0,.022f);
            path[4]=mid;
            path[5]=chest+Vector3.Lerp(new Vector3(-.106f,-.031f,.212f),new Vector3(-.033f,-.063f,.229f),u)-.38f*h*u;
            path[6]=chest+Vector3.Lerp(new Vector3(-.118f,.046f,.174f),new Vector3(-.088f,.036f,.193f),u)+.45f*tilt;
            path[7]=top+Vector3.Lerp(new Vector3(-.002f,-.11f,.148f),new Vector3(.016f,-.107f,.156f),u);
            path[8]=top+new Vector3(0,-.062f,.118f);
            path[9]=top+new Vector3(0,-.029f,.082f);
            path[10]=top+new Vector3(0,-.007f,.046f);
            path[11]=top;
            path[12]=top+new Vector3(0,-.006f,-.042f);
            path[13]=top+new Vector3(.003f,-.025f,-.085f);
            path[14]=top+new Vector3(.010f,-.068f,-.119f);
            path[15]=chest+new Vector3(-.085f,.064f,-.141f)+.35f*tilt;
            path[16]=chest+new Vector3(-.028f,-.018f,-.152f);
            path[17]=chest+Vector3.Lerp(new Vector3(.047f,-.132f,-.130f),new Vector3(.036f,-.135f,-.169f),u);
            path[18]=Vector3.Lerp(new Vector3(.114f,.233f,-.102f),new Vector3(.101f,.239f,-.192f),u)+.5f*h;
            path[19]=Vector3.Lerp(new Vector3(.162f,.179f,-.058f),new Vector3(.131f,.120f,-.236f),u)
                +w*new Vector3(.102f,0,.016f)+.3f*h;
            path[20]=Vector3.Lerp(new Vector3(.191f,.149f,.014f),new Vector3(.16f,.005f,-.285f),u)
                +w*new Vector3(.144f,-.033f,-.024f)+.2f*h;
            path[21]=Vector3.Lerp(path[20],e,.46f+.04f*u)+(1-u)*new Vector3(.026f,-.005f,.012f)
                +w*new Vector3(-.015f,0,-.023f);
            path[22]=e;

            Vector3 front=new Vector3(-.3f,0,1);
            guide[0]=Vector3.Lerp(front,new Vector3(1,0,-.36f),u);
            guide[1]=Vector3.Lerp(front,new Vector3(1,0,-.1f),u);
            guide[2]=Vector3.Lerp(front,new Vector3(1,0,.13f),u);
            guide[3]=Vector3.Lerp(front,new Vector3(.78f,0,.79f),u);
            guide[4]=Vector3.Lerp(front,new Vector3(.41f,0,1),u);
            guide[5]=Vector3.Lerp(new Vector3(-.33f,0,1),Vector3.forward,u);
            guide[6]=Vector3.Lerp(new Vector3(-.38f,.25f,1),new Vector3(-.25f,.23f,1),u);
            guide[7]=new Vector3(-.4f,.3f,1);
            guide[8]=new Vector3(-.35f,.53f,1);
            guide[9]=new Vector3(-.28f,1,.7f);
            guide[10]=new Vector3(-.35f,1,.36f);
            guide[11]=new Vector3(-.35f,1,0);
            guide[12]=new Vector3(-.32f,1,-.30f);
            guide[13]=new Vector3(-.25f,1,-.7f);
            guide[14]=new Vector3(-.25f,.45f,-1);
            guide[15]=new Vector3(-.3f,.16f,-1);
            guide[16]=new Vector3(-.08f,.04f,-1);
            guide[17]=new Vector3(.17f,.03f,-1);
            guide[18]=Vector3.Lerp(new Vector3(.62f,0,-1),new Vector3(.26f,0,-1),u);
            guide[19]=Vector3.Lerp(new Vector3(1,0,-.67f),new Vector3(.31f,0,-1),u);
            guide[20]=Vector3.Lerp(Vector3.right,new Vector3(.36f,0,-1),u);
            guide[21]=Vector3.Lerp(new Vector3(.85f,0,.47f),new Vector3(.42f,0,-1),u);
            guide[22]=Vector3.Lerp(new Vector3(.61f,0,.88f),new Vector3(.42f,0,-1),u);
        }

        static Vector3 SampleCurve(Vector3[] values,int i,float t,out Vector3 tangent)
        {
            Vector3 a=values[Mathf.Max(i-1,0)],b=values[i],c=values[i+1],d=values[Mathf.Min(i+2,Sections)];
            Vector3 v=c-a,m=2*a-5*b+4*c-d,h=-a+3*b-3*c+d;
            tangent=v+t*(2*m+3*t*h);
            return b+.5f*t*(v+t*(m+t*h));
        }

        internal void Strap(Vector3 shoulder, Vector3 hip, Vector3 chest, Vector3 r, Vector3 f, float size, float carry)
        {
            if(!band) MakeStrap();
            var body=Quaternion.LookRotation(f,Vector3.up);
            var inv=Quaternion.Inverse(body);
            var a=root.TransformPoint(new Vector3(-.087f,.054f,-.072f));
            var e=root.TransformPoint(new Vector3(.115f,.064f,-.054f));
            FitStrap(inv*(shoulder-hip)/size,inv*(chest-hip)/size,inv*(a-hip)/size,inv*(e-hip)/size,carry);
            // The bag and the ribbon share a parent. Convert the entire fitted
            // ribbon to bag space once per pose, without accumulating transforms.
            var toBag=root.worldToLocalMatrix*Matrix4x4.TRS(hip,body,Vector3.one*size);
            var side=Vector3.right;
            for(int n=0;n<=Last;n++)
            {
                int i=Mathf.Min(n/Divisions,Sections-1);
                float t=(n-i*Divisions)/(float)Divisions;
                var p=SampleCurve(path,i,t,out Vector3 tangent);
                var outward=SampleCurve(guide,i,t,out _);
                var across=Vector3.Cross(tangent,outward);
                if(across.sqrMagnitude>1e-10f) side=across.normalized;
                int j=n*2;
                strip[j]=toBag.MultiplyPoint3x4(p-.016f*side);
                strip[j+1]=toBag.MultiplyPoint3x4(p+.016f*side);
                normals[j]=normals[j+1]=toBag.MultiplyVector(Vector3.Cross(side,tangent)).normalized;
            }
            band.SetVertices(strip);
            band.normals=normals;
            band.RecalculateBounds();
        }

        public void Dispose()
        {
            if (root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            if (band) Object.Destroy(band);
            if (mesh) Object.Destroy(mesh);
            if (print) Object.Destroy(print);
            foreach (var m in fabrics) if (m) Object.Destroy(m);
        }
    }
}
