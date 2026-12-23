using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using KongZuo;
using Object=UnityEngine.Object;
public static class KZPropAudit
{
    public static void Check()
    {
        KZMainlinePropImport.Check();
        foreach (var path in new[]{KZSceneNames.ProloguePath,KZSceneNames.ChapterOnePath,KZSceneNames.ChapterTwoPath})
        {
            var s=EditorSceneManager.OpenScene(path);
            foreach (var t in s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="ExternalModel")){
                string label=t.parent.name;
                for(var p=t.parent.parent;p;p=p.parent)label=p.name+"/"+label;
                Debug.Log($"PROP_LOCATION {label} {t.gameObject.activeInHierarchy} {t.position} {(t.TryGetComponent<MeshFilter>(out var mf)?mf.sharedMesh.name:"group")}");
            }
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var cam=new GameObject("camera",typeof(Camera)).GetComponent<Camera>();
        cam.orthographic=true;cam.orthographicSize=2.06f;
        cam.transform.position=new Vector3(0,0,-3);
        cam.backgroundColor=new Color(.18f,.16f,.14f);cam.clearFlags=CameraClearFlags.SolidColor;
        var light=new GameObject("sun",typeof(Light)).GetComponent<Light>();
        light.type=LightType.Directional;light.intensity=1.2f;light.transform.eulerAngles=new Vector3(20,-20,0);
        var rt=new RenderTexture(2240,1792,24);cam.targetTexture=rt;
        var cat=Resources.Load<KZItemCatalog>("KZHands/全局物品目录");
        for(int side=0;side<2;side++){
            int i=0;
            var holder=new GameObject("set");
            foreach(var d in cat.items.Where(d=>d&&d.id!="tool.maintenance-key").OrderBy(d=>d.id)){
                if(side==1&&!d.backImage)continue;
                var go=Object.Instantiate(d.inspectionModel,holder.transform);
                go.transform.position=new Vector3((i%5-2)*1.02f,(1.5f-i/5)*1.02f,0);
                go.transform.localScale=Vector3.one*(.94f/go.GetComponent<Renderer>().bounds.size.magnitude*1.06f);
                go.transform.rotation=Quaternion.Euler(0,180*side,0);
                i++;
            }
            cam.Render();RenderTexture.active=rt;
            var img=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            img.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);img.Apply();
            File.WriteAllBytes("Logs/PropsSide"+side+".png",img.EncodeToPNG());
            Object.DestroyImmediate(holder);
        }
    }
}
