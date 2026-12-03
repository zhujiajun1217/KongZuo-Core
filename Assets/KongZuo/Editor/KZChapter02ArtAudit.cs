#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class KZChapter02ArtAudit
{
    public static void Run()
    {
        EditorSceneManager.OpenScene(KZSceneNames.ChapterOnePath);
        var sb=new StringBuilder();
        foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(t.name.Contains("P0_")||t.name.Contains("Door")||t.name.Contains("Makeup")||t.name.Contains("Costume")||t.name.Contains("mirror")||t.name.Contains("Mirror")||t.name.Contains("化妆")||t.name.Contains("default"))
            {
                var r=t.GetComponent<Renderer>();var c=t.GetComponent<Collider>();
                sb.AppendLine(t.name+" parent="+t.parent?.name+" p="+t.position+" scale="+t.lossyScale+(r==null?"":" bounds="+r.bounds)+(c==null?"":" collider="+c.bounds));
            }
        }
        foreach(var i in Object.FindObjectsByType<KZInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None))sb.AppendLine("INTERACT "+i.name+" "+i.action+" "+i.transform.position);
        Directory.CreateDirectory("Logs/Chapter02");File.WriteAllText("Logs/Chapter02/current-art.txt",sb.ToString());
        Debug.Log("KZ_C2_ART_AUDIT_OK");
    }
}
#endif
