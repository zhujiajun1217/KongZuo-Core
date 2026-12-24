using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KongZuo.EditorArt
{
    // One mesh per pickup, with shared vertices on curved surfaces and hard edges on seams.
    internal sealed class KZPropMesh
    {
        readonly List<Vector3> points = new();
        readonly List<Vector2> uv = new();
        readonly Dictionary<Material,List<int>> parts = new();
        public Matrix4x4 basis = Matrix4x4.identity;
        public Material[] Materials => parts.Keys.ToArray();

        public int Add(Vector3 point, float u, float v)
        {
            points.Add(basis.MultiplyPoint3x4(point));
            uv.Add(new Vector2(u,v));
            return points.Count-1;
        }

        public void Quad(Material mat, int a, int b, int c, int d)
        {
            if (!parts.TryGetValue(mat,out var t)) parts.Add(mat,t=new List<int>());
            t.Add(a); t.Add(b); t.Add(c);
            t.Add(a); t.Add(c); t.Add(d);
        }

        public void Face(Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Quad(mat,Add(a,0,0),Add(b,0,1),Add(c,1,1),Add(d,1,0));
        }

        // Chamfer all twelve edges with a rounded-box projection.
        public void Box(Material mat, Vector3 center, Vector3 size, float bevel=0, float roll=0)
        {
            var rotation=Quaternion.Euler(0,0,roll);
            var h=size*.5f;
            float r=Min(bevel,Min(h.x,Min(h.y,h.z))*.92f);
            int n=r>0 ? 3 : 1;
            float Coord(int k,float span) => k==0 ? -span : k==n ? span : k==1 ? -span+r : span-r;
            for(int axis=0;axis<3;axis++)
            for(int sign=-1;sign<=1;sign+=2)
            {
                int x=(axis+1)%3, y=(axis+2)%3;
                for(int j=0;j<=n;j++)
                for(int i=0;i<=n;i++)
                {
                    Vector3 p=Vector3.zero;
                    p[axis]=sign*h[axis]; p[x]=sign*Coord(i,h[x]); p[y]=Coord(j,h[y]);
                    var inner=h-Vector3.one*r;
                    var q=Vector3.Min(inner,Vector3.Max(-inner,p));
                    p=q+(p-q).normalized*r;
                    int k=Add(center+rotation*p, p[x]/size[x]+.5f, p[y]/size[y]+.5f);
                    if(i*j!=0) Quad(mat,k-n-2,k-n-1,k,k-1);
                }
            }
        }

        // Lathed sleeves, pins, washers and open key bows. Both ends can be hollow.
        public void Tube(Material mat, Vector3 a, Vector3 b, float radius, float hole=0, int steps=16)
        {
            var axis=(b-a).normalized;
            var x=Vector3.Cross(axis,Abs(axis.y)>.9f ? Vector3.right : Vector3.up).normalized;
            var y=Vector3.Cross(axis,x);
            float bevel=Min((radius-hole)*.19f,Vector3.Distance(a,b)*.21f);
            var ring=new [] { a+axis*bevel,b-axis*bevel,b,b,a,a,a+axis*bevel };
            var radii=new [] { radius,radius,radius-bevel,hole,hole,radius-bevel,radius };
            for(int i=0;i<=steps;i++)
            {
                float u=i/(float)steps, angle=2*PI*u;
                Vector3 radial=x*Cos(angle)+y*Sin(angle);
                for(int j=0;j<ring.Length;j++)
                {
                    int k=Add(ring[j]+radial*radii[j],u,j/6f);
                    if(i==0||j==0||hole==0&&j==4)continue;
                    if(hole==0 && (j==3||j==5))
                    {
                        if(!parts.TryGetValue(mat,out var t)) parts.Add(mat,t=new List<int>());
                        t.Add(k-8);t.Add(j==3?k-1:k);t.Add(j==3?k:k-7);
                    }
                    else Quad(mat,k-8,k-1,k,k-7);
                }
            }
        }

        public void Write(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0,uv);
            mesh.subMeshCount=parts.Count;
            int index=0;
            foreach(var triangles in parts.Values) mesh.SetTriangles(triangles,index++);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }
    }
}
