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
        private const float ToolScale = 1.07f;
        // Highest opaque texel across the 11 poses, measured from the contact pivot.
        private const float PoseHeadHeight = .616f, TrayClearance = .19f;
        private const float PosePivotY = .29f;
        private const int FrameSide = 512, AtlasColumns = 4, PressFrame = 5, FrameCount = 11;
        private static Sprite[] poses;

        // Share one texture across all cells and load it before the first impact.
        internal static void Preload()
        {
            if (poses != null) return;
            var atlas = Resources.Load<Texture2D>("Visuals/" + VisualIds.SoldOutPoses);
            poses = atlas == null ? Array.Empty<Sprite>() : new Sprite[FrameCount];
            for (int i = 0; i < poses.Length; i++)
            {
                int x = (i % AtlasColumns) * FrameSide;
                int y = atlas.height - (i / AtlasColumns + 1) * FrameSide;
                poses[i] = Sprite.Create(atlas, new Rect(x, y, FrameSide, FrameSide),
                    new Vector2(.5f, PosePivotY), 100, 0, SpriteMeshType.FullRect);
            }
        }
        private static readonly Color ContactShadow = new Color32(72,30,14,255);
        private Image face, ink, imprint, tool, impact;
        private BoardItemShadow shadow;
        private BoardTileWarp inkWarp, imprintWarp;
        private BoardLook look;
        private float elapsed, cellSide, flightCeiling;
        private Action onImpact;

        public float RemainingDuration => enabled ? Mathf.Max(0,look.stampDuration-elapsed) : 0;

        public static SoldOutStamp Create(RectTransform tile, Image face, BoardTileWarp warp, BoardLook look,
            float side, float trayTop)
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
            stamp.UpdateProjection(warp,look,side,trayTop);
            stamp.Finish();
            stamp.enabled = false;
            return stamp;
        }

        public void UpdateProjection(BoardTileWarp warp, BoardLook settings, float side, float trayTop)
        {
            look = settings;
            cellSide = side;
            float tileY = ((RectTransform)transform.parent).anchoredPosition.y;
            flightCeiling = trayTop - tileY + TrayClearance * side;
            var inkSize = Vector2.one * cellSide * look.soldOutScale;
            imprint.rectTransform.sizeDelta = ink.rectTransform.sizeDelta = inkSize;
            warp.CopyTo(inkWarp);
            warp.CopyTo(imprintWarp);
            if (enabled && tool != null) Draw();
            else Fade(imprint,look.imprintStrength);
        }

        private static Image Layer(RectTransform parent, string id, bool loadSprite = true)
        {
            var layer = new GameObject(id, typeof(RectTransform), typeof(Image));
            var image = layer.GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            VisualSlot.Mark(image, id);
            if (loadSprite) VisualSlot.Optional(image, id);
            image.raycastTarget = false;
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
                Preload();
                bool hasPoseAtlas = poses.Length != 0;
                tool = Layer((RectTransform)root.parent,VisualIds.SoldOutTool, !hasPoseAtlas);
                tool.rectTransform.pivot = new Vector2(.5f, hasPoseAtlas ? PosePivotY : 24f/512);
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
            imprint.rectTransform.localScale = ink.rectTransform.localScale = Vector3.one;
            imprint.rectTransform.anchoredPosition = ink.rectTransform.anchoredPosition = Vector2.zero;
            Fade(ink, 1);
            Fade(imprint,look.imprintStrength);
            if (tool == null) return;
            Fade(tool, 0);
            Fade(impact, 0);
            shadow.enabled = false;
        }

        private void OnDisable()
        {
            // Hiding the board also cancels the flight of the sibling tool.
            if (!gameObject.activeInHierarchy && face != null) Finish();
        }

        private void Draw()
        {
            float t = elapsed / look.stampDuration;
            float drop = Mathf.InverseLerp(0, ImpactAt, t);
            float lift = Mathf.InverseLerp(LiftAt, SettleAt, t);
            float impactProgress = Mathf.InverseLerp(ImpactAt, ImpactAt + .17f, t);
            float hit = t >= ImpactAt ? 1 - impactProgress : 0;
            float dropEase = drop * drop;
            float liftEase = lift * (2 - lift);
            float pressIn = Mathf.InverseLerp(ImpactAt - .008f, ImpactAt + .022f, t);
            float press = pressIn * (1 - Mathf.SmoothStep(0, 1, lift));
            float compressed = 1 - look.woodCompression * press;
            float shake = Mathf.Sin(impactProgress * Mathf.PI * 3) * hit * hit *
                cellSide * .029f * look.impactStrength;
            // Atlas origin is the centre of the contact plane, not the bottom of the silhouette.
            float contactY = (poses.Length == 0 ? -.145f : -.035f) * cellSide * compressed;
            float reveal = t >= LiftAt ? Mathf.Lerp(.85f, 1, Mathf.Clamp01(lift * 2)) : 0;
            float offsetX = cellSide * (.085f * (1 - dropEase) + .135f * liftEase);
            float departure = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.91f, 1, lift));
            // Limit each endpoint before easing the flight to keep the top row clear of the HUD.
            float toolSide = ToolScale * cellSide;
            float head = poses.Length == 0 ? .91f : PoseHeadHeight;
            float travelLimit = Mathf.Max(0, flightCeiling - head * toolSide - contactY);
            float approachHeight = Mathf.Min(.58f * cellSide, travelLimit);
            float liftHeight = Mathf.Min(.65f * cellSide, travelLimit);

            var woodScale = new Vector3(1 + look.woodCompression * .17f * press, compressed, 1);
            face.rectTransform.localScale = woodScale;
            imprint.rectTransform.localScale = ink.rectTransform.localScale = woodScale;
            face.rectTransform.anchoredPosition = Vector2.right * shake;
            imprint.rectTransform.anchoredPosition = ink.rectTransform.anchoredPosition = Vector2.right * shake;
            tool.rectTransform.sizeDelta = Vector2.one * toolSide;
            tool.rectTransform.anchoredPosition = new Vector2(shake + offsetX,
                contactY + approachHeight * (1 - dropEase) + liftHeight * liftEase);
            if (poses.Length != 0)
            {
                int pose = Mathf.RoundToInt((drop + lift) * PressFrame);
                if (tool.sprite != poses[pose]) tool.sprite = poses[pose];
            }
            Fade(tool,t < 0 ? 0 : 1 - departure);

            var shadowColor = ContactShadow;
            shadowColor.a = (.18f + .76f * dropEase) * (1 - liftEase);
            if (t < 0) shadowColor.a = 0;
            shadow.enabled = shadowColor.a > 0;
            shadow.color = shadowColor;
            float proximity = dropEase * (1 - liftEase);
            shadow.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(.35f, .94f, proximity),
                Mathf.Lerp(.20f, .37f, proximity)) * cellSide;
            shadow.rectTransform.anchoredPosition = new Vector2(shake + offsetX * .44f, contactY);

            impact.rectTransform.sizeDelta = Vector2.one * (cellSide * Mathf.Lerp(1.055f, 1.15f, impactProgress));
            impact.rectTransform.anchoredPosition = new Vector2(shake, contactY - .105f * cellSide);
            Fade(impact,Mathf.Min(1, look.impactStrength * 1.28f) * hit);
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
