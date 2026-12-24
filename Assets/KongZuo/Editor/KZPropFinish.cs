using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;

namespace KongZuo.EditorArt
{
    // Offline finishing pass after Blender import. All runtime references remain native assets.
    public static partial class KZPropFinish
    {
        const string Art="Assets/KongZuo/Art/MainlineProps/";
        const string Finish=Art+"Finish/";
        static Material paper, ivory, brass, steel, oxblood, lacquer, leather, tape, felt;
        static readonly Dictionary<string,Texture2D> maps=new();

        public static void Bake()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run in batch edit mode");
            if (!AssetDatabase.IsValidFolder(Finish.TrimEnd('/')))
                AssetDatabase.CreateFolder(Art.TrimEnd('/'),"Finish");
            maps.Clear();
            paper=Surface("Kraft",0xb58c59,.14f);
            ivory=Surface("Pulp",0xe3c99c,.11f);
            brass=Surface("TarnishedBrass",0xd2a55f,.38f,.62f);
            steel=Surface("BrushedSteel",0xb5b3a4,.45f,.65f);
            oxblood=Surface("Enamel",0x863226,.28f,.17f);
            lacquer=Surface("BlackLacquer",0x303935,.32f);
            leather=Surface("Hide",0x713c27,.17f);
            tape=Surface("ConstructionTape",0xef9822,.23f);
            felt=Surface("Lining",0x30271f,.05f);
            // The crew's equipment is contemporary. Keep patina on the theatre relics only.
            var toolSteel=Surface("ToolSteel",0xbfc2c2,.47f,.62f,true);
            var toolIron=Surface("ToolIron",0x41484b,.36f,.48f,true);
            var toolBrass=Surface("ToolBrass",0xd2aa65,.41f,.62f,true);
            var toolPaint=Surface("ToolPaint",0x983529,.35f,.17f,true);
            var catalog=Resources.Load<KZItemCatalog>("KZHands/全局物品目录");
            foreach(var item in catalog.items.Where(x=>x && x.id!="tool.maintenance-key"))
            {
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+item.id+".asset");
                var build=new KZPropMesh();
                switch(item.id)
                {
                    case "c2.maintenance": Key(build,toolSteel,toolIron);break;
                    case "c2.life": DressingTable(build);break;
                    default:
                        float ratio=(float)item.frontImage.width/item.frontImage.height;
                        float span=item.id switch
                        {
                            "c2.friend" or "c2.label" or "evidence.oldphoto" or "evidence.register" => .22f,
                            "c2.voucher" or "evidence.ticket" => .23f,
                            "evidence.seatrecord" => .27f,
                            _ => .25f
                        };
                        Paper(build,item,new Vector2(span*Min(1,ratio),span*Min(1,1/ratio)));
                        break;
                }
                build.Write(mesh);
                EditorUtility.SetDirty(mesh);
                string path=Art+item.id+".prefab";
                using (var edit=new PrefabUtility.EditPrefabContentsScope(path))
                    edit.prefabContentsRoot.GetComponent<MeshRenderer>().sharedMaterials=build.Materials;
            }
            Toolbox(toolSteel,toolIron,toolBrass,toolPaint);
            AssetDatabase.SaveAssets();
            foreach(var d in catalog.items.Where(x=>x && x.id!="tool.maintenance-key"))
            {
                var model=d.inspectionModel;
                var mats=model.GetComponent<MeshRenderer>().sharedMaterials;
                if(model.GetComponent<MeshFilter>().sharedMesh.subMeshCount!=mats.Length ||
                   mats.Any(m=>!m || !m.shader.isSupported) ||
                   d.frontImage && !mats.Any(m=>m.mainTexture==d.frontImage) ||
                   d.backImage && !mats.Any(m=>m.mainTexture==d.backImage))
                    throw new InvalidOperationException("Missing mesh surface or print on "+d.id);
            }
        }

        static Material Surface(string name,int rgb,float smooth,float metal=0,bool clean=false)
        {
            string path=Finish+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            mat.SetFloat("_Metallic",metal);
            mat.SetFloat("_Smoothness",smooth);
            if(clean) ClearWear(mat);
            else Detail(mat,metal>0 || name=="Enamel" ? "Patina" : "Grain",Stock.Card,false);
            return mat;
        }

        static void ClearWear(Material mat)
        {
            mat.SetTexture("_DetailAlbedoMap",null);
            mat.DisableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(mat);
        }

        static Material Blank(Stock stock)
        {
            if(stock==Stock.Office) return Surface("OfficePaper",0xf4f4ee,.12f,0,true);
            var mat=Surface("Reverse"+stock,stock==Stock.Photo ? 0xe2cfac : 0xdac091,.13f);
            Detail(mat,stock.ToString(),stock,true);
            return mat;
        }

        static Material Print(string name,Stock stock,bool reverse=false)
        {
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+name+".mat");
            mat.SetFloat("_Smoothness",stock==Stock.Photo ? .32f : .10f);
            mat.color=stock is Stock.Photo or Stock.Office ? Color.white : new Color(1,.967f,.913f);
            if(stock==Stock.Office) ClearWear(mat);
            else Detail(mat,stock.ToString(),stock,reverse);
            return mat;
        }

        static void Detail(Material mat,string key,Stock stock,bool reverse)
        {
            if(!maps.TryGetValue(key,out var map))
            {
                map=WearMap(key,stock);
                maps.Add(key,map);
            }
            mat.SetTexture("_DetailAlbedoMap",map);
            mat.SetTextureScale("_DetailAlbedoMap",reverse ? new Vector2(-1,1) : Vector2.one);
            mat.SetTextureOffset("_DetailAlbedoMap",reverse ? Vector2.right : Vector2.zero);
            mat.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(mat);
        }

        // Linear detail only. The original print, front/back UVs and HUD image are independent.
        static Texture2D WearMap(string key,Stock stock)
        {
            const int n=512;
            var tex=new Texture2D(n,n,TextureFormat.RGB24,false,true);
            var pixels=new Color32[n*n];
            var rng=new System.Random(341+(int)stock);
            bool metal=key=="Patina", plain=key=="Grain";
            for(int i=0;i<pixels.Length;i++)
            {
                float x=(i%n+.5f)/n, y=(i/n+.5f)/n;
                float grain=(float)rng.NextDouble()-.5f;
                float cloud=PerlinNoise(x*7+2,y*8)-.5f, speck=PerlinNoise(x*93,y*85)-.5f;
                float edge=Min(Min(x,1-x),Min(y,1-y));
                float wear=cloud*.22f+speck*.14f+grain*.094f;
                if(metal||plain)
                {
                    wear+=.16f*(PerlinNoise(x*9,y*150)-.5f);
                    if(metal)
                    {
                        wear+=.48f*Exp(-edge*39)+cloud*.31f;
                        wear-=.85f*Clamp01((speck+cloud-.19f)*5);
                    }
                }
                else
                {
                    float d=Fold(stock,x,y)+speck*.003f+grain*.0016f;
                    float offset=(int)stock*.7f;
                    float stain=Sqrt(Sqr(x-.94f+.16f*Sin(offset))+Sqr(y-.024f-.91f*Abs(Sin(offset))))+.06f*cloud+.012f*speck;
                    if(stock==Stock.Loose || stock==Stock.Register || stock==Stock.Card)
                        wear-=.28f*Exp(-Abs(stain-.195f)*135)+.14f*Clamp01((.21f-stain)*38);
                    wear-=.33f*Exp(-Abs(d+.005f)*139);
                    wear+=.34f*Exp(-Abs(d)*292);
                    wear-=.38f*Exp(-edge*52)+.23f*Exp(-edge*11);
                    wear-=Clamp01((speck+cloud-.48f)*8)*.55f;
                    if(stock==Stock.Photo)wear*=.42f;
                }
                pixels[i]=new Color(.5f+wear*.34f,.5f+wear*.48f,.5f+wear*.61f);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            string path=Finish+key+".png";
            File.WriteAllBytes(path,tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture=false;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.anisoLevel=4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
