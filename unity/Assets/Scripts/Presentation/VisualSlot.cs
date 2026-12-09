using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Presentation
{
    // Drop sprite assets into Resources/Visuals/<ID>.png (Sprite import mode).
    // IDs identify semantic slots, not fixed screen pixels.
    public sealed class VisualSlot : MonoBehaviour
    {
        [SerializeField] private string slotId;
        public string Id=>slotId;
        private static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        public static Sprite Find(string id)
        {
            if(string.IsNullOrEmpty(id))return null;
            if(!cache.TryGetValue(id,out var sprite))
            {sprite=Resources.Load<Sprite>("Visuals/"+id);cache[id]=sprite;}
            return sprite;
        }
        public static void Mark(Component node,string id)
        {
            var slot=node.GetComponent<VisualSlot>()??node.gameObject.AddComponent<VisualSlot>();
            slot.slotId=id;node.gameObject.name=id;
        }
        public static void Skin(Image image,string id,Color fallback,bool preserve=false)
        {
            var sprite=Find(id);image.sprite=sprite;image.color=sprite!=null?Color.white:fallback;
            image.preserveAspect=preserve;
        }
        public static void Optional(Image image,string id)
        {
            var sprite=Find(id);image.sprite=sprite;image.color=Color.white;
            image.preserveAspect=true;image.enabled=sprite!=null;image.raycastTarget=false;
        }
    }
}
