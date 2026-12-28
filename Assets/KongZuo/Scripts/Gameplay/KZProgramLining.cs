using UnityEngine;

namespace KongZuo
{
    // The lining and its contents share the hand model's transform and overlay-camera layer.
    public sealed class KZProgramLining : MonoBehaviour
    {
        static readonly Vector2 Corner = new(.82f, .82f);
        static readonly Vector2 Hinge = new(.24f, .34f);
        const int Columns = 12;
        KZHandInteraction hand;
        Vector3 size;
        Mesh flap;
        readonly Vector3[] vertices = new Vector3[(Columns + 1) * 2];
        readonly System.Collections.Generic.List<Mesh> meshes = new();
        readonly System.Collections.Generic.List<Material> materials = new();
        Transform ticket, letter;
        float peel, extractionAge = -1f;
        bool dragging, opened;

        Vector3 Face(float u, float v, float depth) =>
            new((.5f-u)*size.x, (.5f-v)*size.y, size.z*.5f + depth*size.x);

        internal void Initialize(KZHandInteraction owner, Vector3 bounds)
        {
            hand = owner;
            size = bounds;
            opened = KZGameSession.EnsureExists().HasFlag(KZChapter02Flags.Compartment);
            Quad("封底夹层", null, new Color(.21f,.15f,.10f), Hinge, Corner, .002f);
            ticket = Document("c2.voucher", new Vector2(.29f,.42f), new Vector2(.68f,.60f), .005f);
            letter = Document("c2.letter", new Vector2(.36f,.52f), new Vector2(.76f,.75f), .007f);
            flap = Surface("可撕内衬", owner.ActiveDefinition.backImage, new Color(.95f,.87f,.72f)).sharedMesh;
            var uv = new Vector2[vertices.Length];
            var indices = new int[Columns*6];
            for (int i=0; i<=Columns; i++)
            {
                float u = Mathf.Lerp(Hinge.x,Corner.x,i/(float)Columns);
                uv[2*i] = new Vector2(u,1-Hinge.y);
                uv[2*i+1] = new Vector2(u,1-Corner.y);
                if (i==Columns) break;
                int k=i*6, v=i*2;
                indices[k]=v; indices[k+1]=v+2; indices[k+2]=v+1;
                indices[k+3]=v+1; indices[k+4]=v+2; indices[k+5]=v+3;
            }
            peel = opened ? 1 : 0;
            UpdateFlap();
            flap.uv=uv;
            flap.triangles=indices;
            if (opened) SetPapersVisible(false);
        }

        MeshFilter Surface(string label, Texture texture, Color tint)
        {
            var go=new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.layer=gameObject.layer;
            go.transform.SetParent(transform,false);
            var mesh=new Mesh {name=label};
            meshes.Add(mesh);
            var filter=go.GetComponent<MeshFilter>();
            filter.sharedMesh=mesh;
            var material=new Material(Shader.Find("Sprites/Default")) {mainTexture=texture, color=tint};
            materials.Add(material);
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.sortingOrder=meshes.Count;
            return filter;
        }

        Transform Quad(string label, Texture texture, Color color, Vector2 min, Vector2 max, float depth)
        {
            var filter=Surface(label,texture,color);
            var mesh=filter.sharedMesh;
            mesh.vertices=new[]{Face(min.x,min.y,depth),Face(max.x,min.y,depth),Face(min.x,max.y,depth),Face(max.x,max.y,depth)};
            mesh.uv=new[]{Vector2.up,Vector2.one,Vector2.zero,Vector2.right};
            mesh.triangles=new[]{0,1,2,2,1,3};
            return filter.transform;
        }

        Transform Document(string id, Vector2 min, Vector2 max, float depth)
        {
            var item=hand.catalog.Find(id);
            return Quad(item.title,item.frontImage,Color.white,min,max,depth);
        }

        void UpdateFlap()
        {
            for (int i=0;i<=Columns;i++)
            {
                float t=i/(float)Columns;
                float angle=peel*Mathf.PI*(.65f+.30f*t);
                float u=Hinge.x+(Corner.x-Hinge.x)*t*Mathf.Cos(angle);
                float z=.012f+t*(Corner.x-Hinge.x)*Mathf.Sin(angle);
                vertices[i*2]=Face(u,Hinge.y-.10f*t*peel,z);
                vertices[i*2+1]=Face(u,Corner.y-.14f*t*peel,z+.012f*t*t);
            }
            flap.vertices=vertices;
            flap.RecalculateBounds();
        }

        internal void HandleDrag(Event e, float scale, KZGameSession session)
        {
            if (opened || !session.HasFlag(KZHud.ProgramLiningExamined) || !hand.ProjectDetail(Corner,out var start) || !hand.ProjectDetail(Hinge,out var end)) return;
            start/=scale; end/=scale;
            if (e.type==EventType.Repaint)
                GUI.Box(new Rect(start.x-77,start.y+12,154,28),dragging ? "向左上拖动" : "拖动撕开 ↖");
            if (DragInput(e.rawType, e.button, e.mousePosition, start, end, session))
                e.Use();
        }

        bool DragInput(EventType type, int button, Vector2 position, Vector2 start, Vector2 end, KZGameSession session)
        {
            if (opened || button!=0) return false;
            if (type==EventType.MouseDown && (position-start).sqrMagnitude<=24f*24f)
            {
                dragging=true;
                return true;
            }
            if (!dragging) return false;
            if (type==EventType.MouseUp)
            {
                dragging=false;
                return true;
            }
            if (type!=EventType.MouseDrag) return false;
            var axis=end-start;
            peel=Mathf.Clamp01(Vector2.Dot(position-start,axis)/Mathf.Max(1,axis.sqrMagnitude));
            UpdateFlap();
            if (peel>=.86f)
            {
                hand.PerformInspectionAction();
                opened=session.HasFlag(KZChapter02Flags.Compartment);
                if (opened)
                {
                    peel=1;
                    dragging=false;
                    extractionAge=0;
                    UpdateFlap();
                }
            }
            return true;
        }

        void LateUpdate()
        {
            if (!hand || !hand.IsInspecting || !hand.ShowingBack || KZPauseMenu.BlocksInput) dragging=false;
            if (!opened && !dragging && peel>0)
            {
                peel=Mathf.MoveTowards(peel,0,Time.unscaledDeltaTime*3);
                UpdateFlap();
            }
            if (extractionAge<0 || KZPauseMenu.BlocksInput) return;
            extractionAge+=Time.unscaledDeltaTime;
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(extractionAge/.85f));
            ticket.localPosition=new Vector3(.17f*t,.34f*t,.10f*t)*size.x;
            letter.localPosition=new Vector3(-.08f*t,.18f*t,.15f*t)*size.x;
            if (extractionAge>=1.4f) { SetPapersVisible(false); extractionAge=-1; }
        }

        void SetPapersVisible(bool value)
        {
            ticket.gameObject.SetActive(value);
            letter.gameObject.SetActive(value);
        }

        void OnDestroy()
        {
            foreach(var mesh in meshes) if(mesh) Destroy(mesh);
            foreach(var mat in materials) if(mat) Destroy(mat);
        }
    }
}
