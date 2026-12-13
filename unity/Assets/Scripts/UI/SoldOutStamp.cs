using System;
using SupermarketRush.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    // Surface effects stay in the tile mask. The tool travels above the surface on its own layer.
    public sealed class SoldOutStamp : MonoBehaviour
    {
        private const float ImpactAt = 16f/60, LiftAt = 28f/60, SettleAt = 46f/60;
        private const float ToolScale = .96f;
        // The transparent bottom margin of BOARD_SOLD_OUT_01_StampTool is 24 px of 512.
        private const float ToolBasePivot = 24f/512;
        private static readonly Color ContactShadow = new Color32(72,30,14,255);
        private Image face, ink, imprint, tool, toolFace, impact;
        private BoardItemShadow shadow;
        private BoardTileWarp inkWarp, imprintWarp;
        private BoardLook look;
        private float elapsed, cellSide;
        private Action onImpact;

        public float RemainingDuration => enabled ? Mathf.Max(0,look.stampDuration-elapsed) : 0;

        public static SoldOutStamp Create(RectTransform tile, Image face, BoardTileWarp warp, BoardLook look, float side)
        {
            var root = new GameObject(VisualIds.SoldOutStamp, typeof(RectTransform), typeof(RectMask2D));
            var rect = root.GetComponent<RectTransform>();
            rect.SetParent(tile, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            var stamp = root.AddComponent<SoldOutStamp>();
            VisualSlot.Mark(stamp, VisualIds.SoldOutStamp);
            stamp.face = face;
            stamp.imprint = Layer(rect,VisualIds.SoldOutImprint);
            stamp.ink = Layer(rect,VisualIds.SoldOutTile);
            stamp.inkWarp = stamp.ink.gameObject.AddComponent<BoardTileWarp>();
            stamp.imprintWarp = stamp.imprint.gameObject.AddComponent<BoardTileWarp>();
            stamp.UpdateProjection(warp,look,side);
            stamp.Finish();
            stamp.enabled = false;
            return stamp;
        }

        public void UpdateProjection(BoardTileWarp warp, BoardLook settings, float side)
        {
            look = settings;
            cellSide = side;
            var inkSize = Vector2.one * cellSide * look.soldOutScale;
            imprint.rectTransform.sizeDelta = ink.rectTransform.sizeDelta = inkSize;
            warp.CopyTo(inkWarp);
            warp.CopyTo(imprintWarp);
            if (enabled && tool != null) Draw();
            else Fade(imprint,look.imprintStrength);
        }

        private static Image Layer(RectTransform parent, string id)
        {
            var layer = new GameObject(id, typeof(RectTransform), typeof(Image));
            var image = layer.GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            VisualSlot.Mark(image, id);
            VisualSlot.Optional(image, id);
            return image;
        }

        public void Show(bool soldOut)
        {
            if (soldOut)
            {
                gameObject.SetActive(true);
                return;
            }
            if (!gameObject.activeSelf) return;
            Finish();
            gameObject.SetActive(false);
        }

        public void Play(float delay, Action impactSound)
        {
            if (tool == null)
            {
                var root = (RectTransform)transform;
                var contact = new GameObject(VisualIds.SoldOutShadow,typeof(RectTransform),
                    typeof(CanvasRenderer),typeof(BoardItemShadow));
                shadow = contact.GetComponent<BoardItemShadow>();
                shadow.raycastTarget = false;
                shadow.rectTransform.SetParent(root,false);
                VisualSlot.Mark(shadow,VisualIds.SoldOutShadow);
                shadow.transform.SetAsFirstSibling();

                // Sibling of the masked surface layer so the whole tool can descend from above.
                tool = Layer((RectTransform)root.parent,VisualIds.SoldOutTool);
                tool.rectTransform.pivot = new Vector2(.5f,ToolBasePivot);
                toolFace = Layer(tool.rectTransform,"StampFace");
                toolFace.rectTransform.anchorMin = new Vector2(.23f,.035f);
                toolFace.rectTransform.anchorMax = new Vector2(.77f,.20f);
                VisualSlot.Optional(toolFace,VisualIds.SoldOutTile);
                toolFace.preserveAspect = false;
                impact = Layer(root,VisualIds.SoldOutImpact);
            }
            elapsed = -delay;
            onImpact = impactSound;
            enabled = true;
            Draw();
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= ImpactAt * look.stampDuration && onImpact != null)
            {
                onImpact();
                onImpact = null;
            }
            if (elapsed >= look.stampDuration) Finish();
            else Draw();
        }

        public void Finish()
        {
            enabled = false;
            onImpact = null;
            face.rectTransform.localScale = Vector3.one;
            face.rectTransform.anchoredPosition = Vector2.zero;
            ink.rectTransform.localScale = Vector3.one;
            Fade(ink, 1);
            Fade(imprint,look.imprintStrength);
            if (tool == null) return;
            Fade(tool, 0);
            Fade(toolFace,0);
            Fade(impact, 0);
            shadow.enabled = false;
        }

        private void Draw()
        {
            float t = elapsed / look.stampDuration;
            float drop = Mathf.InverseLerp(0, ImpactAt, t);
            float lift = Mathf.InverseLerp(LiftAt, SettleAt, t);
            float impactProgress = Mathf.InverseLerp(ImpactAt, ImpactAt + .11f, t);
            float hit = t >= ImpactAt ? 1 - impactProgress : 0;
            float settle = Mathf.InverseLerp(SettleAt, 1, t);
            float press = t >= ImpactAt ? 1 - Mathf.SmoothStep(0,1,lift) : 0;
            float compressed = 1 - look.woodCompression * press;
            float liftEase = lift * (2 - lift);
            float shake = Mathf.Sin(impactProgress * Mathf.PI * 3) * hit * hit * cellSide * .024f * look.impactStrength;
            float contactY = -.145f * cellSide * compressed;
            float reveal = t >= LiftAt ? Mathf.Lerp(.94f,1,settle) : 0;
            float risingShadow = Mathf.Clamp01(drop * 3) * (1 - liftEase);

            face.rectTransform.localScale = new Vector3(1 + look.woodCompression*.17f*press, compressed, 1);
            face.rectTransform.anchoredPosition = Vector2.right * shake;
            tool.rectTransform.sizeDelta = Vector2.one * (ToolScale * cellSide);
            tool.rectTransform.anchoredPosition = new Vector2(shake,contactY + cellSide *
                (.66f * (1 - drop * drop) + .68f * liftEase));
            Fade(tool,Mathf.Clamp01(drop*5)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1,lift))));
            Fade(toolFace,.42f*Mathf.Sin(lift*Mathf.PI));

            var shadowColor = ContactShadow;
            shadowColor.a = (.26f + .51f * drop) * risingShadow;
            shadow.enabled = shadowColor.a > 0;
            shadow.color = shadowColor;
            shadow.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(.29f,.87f,drop),Mathf.Lerp(.14f,.28f,drop))*cellSide;
            shadow.rectTransform.anchoredPosition = new Vector2(shake,contactY+.02f*cellSide);

            impact.rectTransform.sizeDelta = Vector2.one * (cellSide * Mathf.Lerp(.82f,1,impactProgress));
            impact.rectTransform.anchoredPosition = new Vector2(shake,contactY+.12f*cellSide);
            Fade(impact,look.impactStrength*hit);
            Fade(ink,reveal);
            Fade(imprint,reveal*look.imprintStrength);
        }

        private static void Fade(Image image, float alpha)
        {
            image.enabled = image.sprite != null && alpha > 0;
            image.color = new Color(1, 1, 1, alpha);
        }
    }
}
