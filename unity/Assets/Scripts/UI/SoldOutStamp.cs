using System;
using SupermarketRush.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    // All animation lives inside the tile's fixed bounds. The input rect never moves.
    public sealed class SoldOutStamp : MonoBehaviour
    {
        private const float ImpactAt = 12f/45, LiftAt = 20f/45, SettleAt = 35f/45;
        private Image face, ink, imprint, tool, toolFace, impact, shadow, dust;
        private BoardTileWarp inkWarp, imprintWarp;
        private BoardLook look;
        private Vector2 restingInkSize;
        private float elapsed, cellSide;
        private Action onImpact;
        private bool revealOnImpact;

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
            stamp.imprint = stamp.Layer(VisualIds.SoldOutImprint, 0);
            stamp.ink = stamp.Layer(VisualIds.SoldOutTile, 0);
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
            restingInkSize = Vector2.one * cellSide * look.soldOutScale;
            foreach (var image in new[] { imprint, ink })
            {
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
                rect.sizeDelta = restingInkSize;
            }
            warp.CopyTo(inkWarp);
            warp.CopyTo(imprintWarp);
            if (!enabled) Fade(imprint,look.imprintStrength);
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

        public void Play(float delay, Action impactSound) => Begin(-delay,impactSound,false);

        public void PlayAtContact() => Begin(ImpactAt*look.stampDuration,null,true);

        private void Begin(float start,Action impactSound,bool showInkOnImpact)
        {
            if (tool == null)
            {
                shadow = Layer(VisualIds.SoldOutShadow, .13f);
                tool = Layer(VisualIds.SoldOutTool, .13f);
                toolFace = Layer("StampFace", .25f);
                toolFace.rectTransform.SetParent(tool.rectTransform,false);
                toolFace.rectTransform.anchorMin = new Vector2(.23f,.035f);
                toolFace.rectTransform.anchorMax = new Vector2(.77f,.20f);
                VisualSlot.Optional(toolFace,VisualIds.SoldOutTile);
                toolFace.preserveAspect = false;
                impact = Layer(VisualIds.SoldOutImpact, .08f);
                dust = Layer(VisualIds.SoldOutDust, .12f);
            }
            elapsed = start;
            revealOnImpact = showInkOnImpact;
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
            Fade(shadow, 0);
            Fade(dust, 0);
        }

        private void Draw()
        {
            float t = elapsed / look.stampDuration;
            if (revealOnImpact) t = Mathf.Max(ImpactAt,t);
            float drop = Mathf.InverseLerp(0, ImpactAt, t);
            float lift = Mathf.InverseLerp(LiftAt, SettleAt, t);
            float impactProgress = Mathf.InverseLerp(ImpactAt, LiftAt, t);
            float hit = t >= ImpactAt ? 1 - impactProgress : 0;
            float settle = Mathf.InverseLerp(SettleAt, 1, t);
            float press = t >= ImpactAt ? .84f * hit + .16f * (1 - settle) : 0;
            float liftEase = 1 - (1 - lift) * (1 - lift);
            float shake = Mathf.Sin(impactProgress * Mathf.PI * 4) * hit * cellSide * .012f * look.impactStrength;
            float shadowAlpha = t < 0 ? 0 : .66f * drop * drop * (1 - liftEase);
            float inkAlpha = t >= (revealOnImpact ? ImpactAt : LiftAt) ? Mathf.Lerp(.91f,1,settle) : 0;

            face.rectTransform.localScale = new Vector3(1 + look.woodCompression*.2f*press, 1 - look.woodCompression*press, 1);
            face.rectTransform.anchoredPosition = Vector2.right * shake;
            tool.rectTransform.anchoredPosition = new Vector2(shake,cellSide *
                (.10f + .56f * (1-drop*drop) + .58f * liftEase));
            Fade(tool,Mathf.Clamp01(drop*4)*(1-lift));
            Fade(toolFace,.54f*Mathf.Sin(lift*Mathf.PI));
            Fade(impact,look.impactStrength*hit);
            Fade(shadow,shadowAlpha);
            Fade(dust,t>=ImpactAt ? .27f*look.impactStrength*(1-Mathf.InverseLerp(ImpactAt,.57f,t)) : 0);
            Fade(ink,inkAlpha);
            Fade(imprint,inkAlpha*look.imprintStrength);
            ink.rectTransform.localScale = Vector3.one * Mathf.Lerp(.983f,1,settle);
        }

        private static void Fade(Image image, float alpha)
        {
            image.enabled = image.sprite != null && alpha > 0;
            image.color = new Color(1, 1, 1, alpha);
        }
    }
}
