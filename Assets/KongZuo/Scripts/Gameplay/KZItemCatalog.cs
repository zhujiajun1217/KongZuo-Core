using System;
using UnityEngine;
namespace KongZuo
{
    [CreateAssetMenu(menuName="空座/全局交互/物品目录")]
    public sealed class KZItemCatalog : ScriptableObject
    {
        public KZItemDefinition[] items=Array.Empty<KZItemDefinition>();
        public KZItemDefinition Find(string id)=>Array.Find(items,x=>x!=null&&x.id==id);
    }
}
