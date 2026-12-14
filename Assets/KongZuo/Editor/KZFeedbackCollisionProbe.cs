#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
public sealed class KZFeedbackCollisionProbe : MonoBehaviour
{
    public readonly Dictionary<string,string> contacts=new Dictionary<string,string>();
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if(hit.normal.y>.75f)return;
        string key=hit.collider.GetInstanceID()+":"+Vector3Int.RoundToInt(hit.normal*10);
        contacts[key]=KZInteractionFeedbackFix.Hierarchy(hit.collider.transform)+" point="+hit.point.ToString("F4")+" normal="+hit.normal.ToString("F4");
    }
}
#endif
