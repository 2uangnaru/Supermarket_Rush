using System;
using SupermarketRush.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    // All animation lives inside the tile's fixed bounds. The input rect never moves.
    public sealed class SoldOutStamp : MonoBehaviour
    {
        private const float ImpactAt = .12f, LiftAt = .20f, SettleAt = .35f;
        public const float Duration = .45f;
        private Image face, ink, tool, impact, shadow, dust;
        private float elapsed;
        private Action onImpact;

        public static SoldOutStamp Create(RectTransform tile, Image face)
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
            stamp.ink = stamp.Layer(VisualIds.SoldOutTile, .13f);
            stamp.enabled = false;
            return stamp;
        }

        private Image Layer(string id, float inset)
        {
            var layer = new GameObject(id, typeof(RectTransform), typeof(Image));
            var image = layer.GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.one * inset;
            rect.anchorMax = Vector2.one * (1 - inset);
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
                shadow = Layer(VisualIds.SoldOutShadow, .13f);
                tool = Layer(VisualIds.SoldOutTool, .13f);
                impact = Layer(VisualIds.SoldOutImpact, .05f);
                dust = Layer(VisualIds.SoldOutDust, .12f);
            }
            elapsed = -delay;
            onImpact = impactSound;
            enabled = true;
            Draw();
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= ImpactAt && onImpact != null)
            {
                onImpact();
                onImpact = null;
            }
            if (elapsed >= Duration) Finish();
            else Draw();
        }

        public void Finish()
        {
            enabled = false;
            onImpact = null;
            face.rectTransform.localScale = Vector3.one;
            ink.rectTransform.localScale = Vector3.one;
            Fade(ink, 1);
            if (tool == null) return;
            Fade(tool, 0);
            Fade(impact, 0);
            Fade(shadow, 0);
            Fade(dust, 0);
        }

        private void Draw()
        {
            float drop = Mathf.InverseLerp(0, ImpactAt, elapsed);
            float lift = Mathf.InverseLerp(LiftAt, SettleAt, elapsed);
            float rebound = Mathf.InverseLerp(ImpactAt, LiftAt, elapsed);
            float press = elapsed >= ImpactAt ? 1 - rebound : 0;
            float inkSettle = Mathf.InverseLerp(LiftAt, Duration, elapsed);
            float height = ((RectTransform)transform).rect.height;

            face.rectTransform.localScale = new Vector3(1 + .01f * press, 1 - .04f * press, 1);
            tool.rectTransform.anchoredPosition = Vector2.up * height *
                (.13f + .46f * (1 - drop * drop) + .45f * lift);
            Fade(tool, Mathf.Clamp01(drop * 4) * (1 - lift));
            Fade(impact, .85f * press);
            Fade(shadow, .75f * press);
            Fade(dust, elapsed >= ImpactAt ? .42f * (1 - Mathf.InverseLerp(ImpactAt, .28f, elapsed)) : 0);
            Fade(ink, elapsed >= LiftAt ? Mathf.Lerp(.7f, 1, inkSettle) : 0);
            ink.rectTransform.localScale = Vector3.one * Mathf.Lerp(.97f, 1, inkSettle);
        }

        private static void Fade(Image image, float alpha)
        {
            image.enabled = image.sprite != null && alpha > 0;
            image.color = new Color(1, 1, 1, alpha);
        }
    }
}
