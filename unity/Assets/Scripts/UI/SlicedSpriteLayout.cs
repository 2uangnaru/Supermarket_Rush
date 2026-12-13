using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    internal sealed class SlicedSpriteLayout : MonoBehaviour
    {
        private Image image;

        private void Awake() => image=GetComponent<Image>();
        private void OnEnable() => ResizeBorders();
        private void OnRectTransformDimensionsChange() => ResizeBorders();

        private void ResizeBorders()
        {
            if(image==null||image.sprite==null)return;
            var rect=image.rectTransform.rect;
            if(rect.width<=0||rect.height<=0)return;

            // Shrink the caps uniformly when the bar is short or the screen is narrow.
            var source=image.sprite.rect;
            float scale=Mathf.Max(source.width/rect.width,source.height/rect.height);
            image.pixelsPerUnitMultiplier=scale/image.pixelsPerUnit;
        }
    }
}
