using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KongZuo.EditorArt
{
    public static partial class KZPropFinish
    {
        // Dimensions below are in millimetres in the original asset's local axes.
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z)*.001f;

        static void Key(KZPropMesh m, Material steel, Material iron)
        {
            m.Tube(steel,V(-79,0,-6),V(-79,0,6),.043f,.025f,48);
            m.Tube(iron,V(-79,0,-6.3f),V(-79,0,6.3f),.029f,.026f,48);
            m.Box(steel,V(-34,0,0),V(48,44,12),.004f);
            m.Box(steel,V(-9,0,0),V(10,48,14),.002f);
            m.Box(steel,V(56,7,0),V(132,19,9),.002f);
            // Alternating depths leave real gaps in the bitting.
            float[] depths={14,10,19,12,8,17,10,15,6};
            for(int i=0;i<depths.Length;i++)
            {
                float d=depths[i];
                m.Box(steel,V(2+i*14,-1-d/2,0),V(14,d+2,8.8f),.0012f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(iron,V(55,6,s*4.5f),V(122,4,.5f),.0002f);
                m.Box(steel,V(54,11,s*4.6f),V(116,2,1.4f),.0005f);
            }
            // Overlapping, slightly skewed construction tape around the neck.
            for(int i=0;i<3;i++)
                m.Box(tape,V(-48+11*i,0,0),V(15,49+i,15+i),.002f,i==1?4:-3);
            m.Box(iron,V(-32,0,-8.6f),V(3,48,.5f),0,4);
        }

        static void DressingTable(KZPropMesh m)
        {
            // A lacquered eyebrow pencil case, brass clasp, hinge, and worn raised trim.
            m.Box(leather,V(-122,0,1),V(180,61,32),.008f);
            m.Box(brass,V(-122,0,-11),V(180,61,3),.001f);
            m.Box(lacquer,V(-122,0,-16),V(181,62,9),.004f);
            m.Box(brass,V(-122,0,-20.6f),V(161,46,1),.0004f);
            m.Box(oxblood,V(-122,0,-21.2f),V(158,43,1),.0004f);
            m.Box(brass,V(-122,-31,-10),V(21,6,14),.002f);
            for(int s=-1;s<=1;s+=2)
            {
                m.Tube(brass,V(-122+s*60-9,31,-10),V(-122+s*60+9,31,-10),.003f);
                for(int t=-1;t<=1;t+=2)
                    m.Tube(brass,V(-122+s*72,15*t,-22),V(-122+s*72,15*t,-20),.002f);
            }
            m.Box(brass,V(-122,0,-22),V(14,14,1),0,45);
            m.Box(lacquer,V(-122,0,-22.7f),V(9,9,1),0,45);
            // Preserve both complete prints, with separate page blocks and cloth spines.
            void Volume(string face,float width,float height,float x,float y,float angle)
            {
                m.basis=Matrix4x4.TRS(V(x,y,0),Quaternion.Euler(0,0,angle),Vector3.one);
                m.Box(leather,V(0,0,15),V(width+5,height+5,5),.002f);
                for(int i=0;i<6;i++)
                    m.Box(i%2==0?paper:ivory,V(i%2,0,10-i*5),V(width-2,height-3,5),.0006f);
                m.Box(oxblood,V(-width/2-1,0,0),V(6,height+5,35),.002f);
                float w=width/2,h=height/2;
                m.Face(Print(face,Stock.Card),V(-w,-h,-18),V(-w,h,-18),V(w,h,-18),V(w,-h,-18));
                m.Box(paper,V(0,0,-17.2f),V(width,height,1.2f),.0005f);
                m.basis=Matrix4x4.identity;
            }
            Volume("c2.life_map",108,146,36,9,-4);
            Volume("c2.life_front",121,92,159,-9,6);
        }

        static void Toolbox(Material steel, Material iron, Material brass, Material oxblood)
        {
            var scene=EditorSceneManager.OpenScene(KZSceneNames.ChapterTwoPath);
            var root=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true))
                .Single(x=>x.name=="模型_侧台维修工具箱");
            // Keep the three scene transforms and all interaction anchors in place.
            KZPropMesh Build(string name)
            {
                var t=root.Find(name);
                return new KZPropMesh {basis=Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale).inverse};
            }
            void Save(string name,string file,KZPropMesh data)
            {
                var t=root.Find(name);
                string path=Finish+file+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!mesh) { mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path); }
                data.Write(mesh);
                EditorUtility.SetDirty(mesh);
                t.GetComponent<MeshFilter>().sharedMesh=mesh;
                t.GetComponent<MeshRenderer>().sharedMaterials=data.Materials;
            }

            var body=Build("箱体");
            body.Box(oxblood,V(0,-35,0),V(400,370,250),.012f);
            body.Box(iron,V(0,-209,0),V(405,22,255),.004f);
            body.Box(iron,V(0,148,0),V(406,13,255),.003f);
            body.Box(felt,V(0,158,0),V(391,12,243),.002f);
            for(int s=-1;s<=1;s+=2)
            {
                body.Box(oxblood,V(195*s,183,0),V(10,68,248),.003f);
                body.Box(oxblood,V(0,183,120*s),V(390,68,10),.003f);
                body.Box(iron,V(196*s,218,0),V(15,8,248),.002f);
                body.Box(iron,V(0,218,121*s),V(384,8,13),.002f);
                body.Box(iron,V(184*s,-29,-125),V(24,352,8),.002f);
                body.Box(iron,V(200*s,-30,-110),V(7,350,25),.002f);
                body.Box(iron,V(201*s,-28,110),V(7,350,25),.002f);
                for(int i=0;i<5;i++)
                {
                    float y=-191+i*80;
                    body.Tube(steel,V(184*s,y,-133),V(184*s,y,-128),.0045f);
                    body.Tube(steel,V(207*s,y,-109),V(202*s,y,-109),.0045f);
                }
                // Draw catches and pivot pins.
                body.Box(iron,V(s*115,183,-128),V(41,63,8),.004f);
                body.Box(brass,V(s*115,182,-135),V(28,42,8),.003f);
                body.Tube(steel,V(s*115-19,202,-138),V(s*115+19,202,-138),.005f);
                body.Tube(iron,V(s*115-32,215,112),V(s*115+32,215,112),.009f);
            }
            for(int i=0;i<3;i++)
            {
                float y=-138+i*105;
                body.Box(iron,V(0,y,-126),V(328,100,5),.002f);
                body.Box(oxblood,V(0,y,-130),V(322,92,8),.004f);
                for(int s=-1;s<=1;s+=2)
                {
                    body.Box(iron,V(s*70,y,-139),V(20,29,14),.003f);
                    body.Tube(steel,V(s*70,y,-140),V(s*70,y,-162),.006f);
                }
                body.Tube(iron,V(-78,y,-159),V(78,y,-159),.009f);
                body.Tube(leather,V(-59,y,-159),V(59,y,-159),.011f);
            }
            // Raised insert under the collectible key. Leave it empty after pickup.
            body.Box(iron,V(0,195,0),V(175,62,101),.004f);
            body.Box(leather,V(0,230,0),V(170,16,98),.006f);
            for(int s=-1;s<=1;s+=2)
                body.Box(iron,V(94*s,187,0),V(5,50,227),.002f);
            for(int i=0;i<3;i++)
            {
                float x=112+i*28;
                body.Tube(steel,V(x,181,-92),V(x,181,42),.004f);
                body.Tube(i==1?oxblood:lacquer,V(x,181,12),V(x,181,96),.013f);
                body.Tube(brass,V(x,181,9),V(x,181,20),.012f);
                body.Box(steel,V(x,181,-93),V(11,3,16),.001f);
            }
            body.Tube(steel,V(-145,173,-62),V(-145,187,-62),.030f,.019f,24);
            body.Box(steel,V(-145,180,7),V(19,11,121),.003f);
            body.Box(iron,V(-145,186,7),V(9,2,85),.0006f);
            for(int s=-1;s<=1;s+=2)
                body.Box(steel,V(-145+17*s,180,79),V(14,12,40),.003f);
            body.Box(steel,V(-145,180,63),V(45,13,18),.003f);
            Save("箱体","Cabinet",body);

            var lid=Build("掀开的箱盖");
            var handle=Build("提手");
            var hinge=Matrix4x4.TRS(V(0,215,111),Quaternion.Euler(-65,0,0),Vector3.one);
            lid.basis*=hinge;
            handle.basis*=hinge;
            lid.Box(oxblood,V(0,0,118),V(402,22,237),.006f);
            lid.Box(iron,V(0,11,118),V(378,5,210),.002f);
            lid.Box(leather,V(0,14,118),V(363,4,198),.001f);
            for(int s=-1;s<=1;s+=2)
            {
                lid.Box(iron,V(194*s,8,118),V(12,14,229),.003f);
                lid.Box(brass,V(115*s,11,227),V(36,15,12),.002f);
                handle.Box(iron,V(81*s,-16,119),V(31,11,51),.003f);
                handle.Tube(steel,V(81*s,-17,119),V(81*s,-56,119),.008f);
            }
            for(int i=0;i<6;i++)
            {
                float x=-134+54*i;
                lid.Tube(steel,V(x,26,43),V(x,26,179-i*7),.008f);
                lid.Tube(steel,V(x,26,176-i*7),V(x+30,26,176-i*7),.008f);
            }
            lid.Box(lacquer,V(0,34,107),V(339,7,36),.003f);
            for(int i=0;i<7;i++)
                lid.Tube(brass,V(-162+54*i,35,107),V(-162+54*i,40,107),.004f);
            handle.Tube(iron,V(-88,-54,119),V(88,-54,119),.010f);
            handle.Tube(lacquer,V(-70,-54,119),V(70,-54,119),.015f);
            Save("掀开的箱盖","Lid",lid);
            Save("提手","Handle",handle);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
