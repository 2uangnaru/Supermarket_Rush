using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        // Shared Basic 1 (Clean Divider Bar) • P5 Adaptive Theme bottom navigation
        // Approved 29/12/2026: unified 3-tab footer (Shop / Home / Challenge) with zero layout jump
        // between Home (Checkout Map) and Challenge (Endless Rush Lobby), and redesigned 3D icons.
        private const float SharedNavHeightRatio = 0.182f;
        private const string NavIconShop = "NAV_ICON_SHOP_01";
        private const string NavIconHome = "NAV_ICON_HOME_01";
        private const string NavIconChallenge = "NAV_ICON_CHALLENGE_01";

        private enum SharedNavScreen { Shop = 0, Home = 1, Challenge = 2 }

        private readonly struct SharedNavPalette
        {
            public readonly Color32 Top, Mid, Bottom, TopBorder, Bleed, Divider, ActiveTopLine, ActiveTint, ActiveText, IdleText, TextOutline, TextShadow;
            public SharedNavPalette(
                Color32 top, Color32 mid, Color32 bottom, Color32 topBorder, Color32 bleed,
                Color32 divider, Color32 activeTopLine, Color32 activeTint,
                Color32 activeText, Color32 idleText, Color32 textOutline, Color32 textShadow)
            {
                Top = top; Mid = mid; Bottom = bottom; TopBorder = topBorder; Bleed = bleed;
                Divider = divider; ActiveTopLine = activeTopLine; ActiveTint = activeTint;
                ActiveText = activeText; IdleText = idleText; TextOutline = textOutline; TextShadow = textShadow;
            }
        }

        private static readonly SharedNavPalette NavThemeHome = new SharedNavPalette(
            top: new Color32(115, 50, 130, 255),        // #733282 Warm Berry Plum
            mid: new Color32(86, 33, 105, 255),         // #562169
            bottom: new Color32(65, 22, 82, 255),       // #411652
            topBorder: new Color32(168, 92, 186, 150),  // Subtle harmonized plum bevel (no harsh white seam)
            bleed: new Color32(65, 22, 82, 255),
            divider: new Color32(255, 224, 240, 38),
            activeTopLine: new Color32(255, 221, 102, 255), // Clean warm gold active bar
            activeTint: new Color32(255, 232, 168, 255),
            activeText: new Color32(255, 244, 176, 255),    // #FFF4B0
            idleText: new Color32(255, 236, 246, 214),
            textOutline: new Color32(63, 20, 100, 255),
            textShadow: new Color32(34, 6, 61, 180));

        private static readonly SharedNavPalette NavThemeChallenge = new SharedNavPalette(
            top: new Color32(13, 130, 128, 255),        // #0D8280 Deep Endless Teal
            mid: new Color32(8, 95, 97, 255),           // #085F61
            bottom: new Color32(5, 71, 74, 255),        // #05474A
            topBorder: new Color32(36, 172, 168, 150),  // Subtle harmonized teal bevel
            bleed: new Color32(5, 71, 74, 255),
            divider: new Color32(210, 255, 248, 38),
            activeTopLine: new Color32(255, 217, 90, 255),  // #FFD95A
            activeTint: new Color32(255, 224, 112, 255),
            activeText: new Color32(255, 243, 168, 255),    // #FFF3A8
            idleText: new Color32(222, 255, 250, 214),
            textOutline: new Color32(5, 73, 73, 255),
            textShadow: new Color32(2, 42, 42, 185));

        private static readonly SharedNavPalette NavThemeShop = new SharedNavPalette(
            top: new Color32(201, 62, 120, 255),        // #C93E78 Strawberry Rose
            mid: new Color32(158, 38, 91, 255),         // #9E265B
            bottom: new Color32(125, 26, 70, 255),      // #7D1A46
            topBorder: new Color32(236, 118, 168, 155), // Subtle harmonized berry bevel
            bleed: new Color32(125, 26, 70, 255),
            divider: new Color32(255, 232, 240, 42),
            activeTopLine: new Color32(255, 230, 143, 255),
            activeTint: new Color32(255, 236, 168, 255),
            activeText: new Color32(255, 246, 186, 255),
            idleText: new Color32(255, 235, 242, 214),
            textOutline: new Color32(94, 16, 52, 255),
            textShadow: new Color32(52, 8, 28, 180));

        private static readonly Dictionary<SharedNavScreen, Sprite> navBgSpriteCache = new Dictionary<SharedNavScreen, Sprite>();
        private static Sprite navActiveFadeSprite;

        private static SharedNavPalette GetSharedNavPalette(SharedNavScreen mode)
        {
            switch (mode)
            {
                case SharedNavScreen.Challenge: return NavThemeChallenge;
                case SharedNavScreen.Shop: return NavThemeShop;
                default: return NavThemeHome;
            }
        }

        private static void PrepareSharedNavArt()
        {
            VisualSlot.Find(NavIconShop);
            VisualSlot.Find(NavIconHome);
            VisualSlot.Find(NavIconChallenge);
        }

        private static Sprite GetNavGradientSprite(SharedNavScreen mode)
        {
            if (navBgSpriteCache.TryGetValue(mode, out var cached) && cached != null) return cached;
            var p = GetSharedNavPalette(mode);
            const int h = 64;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false)
            {
                name = "NAV_GRAD_" + mode,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[2 * h];
            for (int y = 0; y < h; y++)
            {
                // y=0 is bottom, y=h-1 is top
                float t = y / (float)(h - 1);
                Color c = t < 0.40f
                    ? Color.Lerp(p.Bottom, p.Mid, t / 0.40f)
                    : Color.Lerp(p.Mid, p.Top, (t - 0.40f) / 0.60f);
                Color32 c32 = c;
                px[y * 2] = c32;
                px[y * 2 + 1] = c32;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(.5f, .5f), 100);
            sprite.name = tex.name;
            navBgSpriteCache[mode] = sprite;
            return sprite;
        }

        private static Sprite GetNavActiveFadeSprite()
        {
            if (navActiveFadeSprite != null) return navActiveFadeSprite;
            const int h = 64;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false)
            {
                name = "NAV_ACTIVE_FADE",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[2 * h];
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                // Bright gentle highlight near top (0.28 alpha), fading smoothly toward bottom (0.04 alpha)
                byte a = (byte)Mathf.RoundToInt(Mathf.Lerp(0.04f, 0.28f, t * t) * 255f);
                var c = new Color32(255, 255, 255, a);
                px[y * 2] = c;
                px[y * 2 + 1] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            navActiveFadeSprite = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(.5f, .5f), 100);
            navActiveFadeSprite.name = tex.name;
            return navActiveFadeSprite;
        }

        private void BuildSharedBottomNav(
            RectTransform navRoot,
            SharedNavScreen activeScreen,
            string baseId,
            string bleedId,
            out RectTransform bleedRect,
            string shopId,
            string homeId,
            string challengeId,
            Action onShop,
            Action onHome,
            Action onChallenge)
        {
            var palette = GetSharedNavPalette(activeScreen);

            // Base vertical gradient background
            var bgRect = Panel(navRoot, baseId, Color.white);
            Stretch(bgRect, 0, 0, 1, 1);
            var bgImg = bgRect.GetComponent<Image>();
            bgImg.sprite = GetNavGradientSprite(activeScreen);
            bgImg.type = Image.Type.Simple;
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;
            VisualSlot.Mark(bgImg, baseId);

            // Bottom safe-area bleed matching the exact bottom edge color
            bleedRect = Panel(navRoot, bleedId, palette.Bleed);
            bleedRect.GetComponent<Image>().raycastTarget = false;
            VisualSlot.Mark(bleedRect, bleedId);
            bleedRect.gameObject.SetActive(false);

            // Subtle top highlight edge (blends naturally with the bar without looking like a broken white strip)
            var topRim = Panel(navRoot, "NAV_TOP_RIM", palette.TopBorder);
            Stretch(topRim, 0f, .978f, 1f, 1f);
            topRim.GetComponent<Image>().raycastTarget = false;

            // Subtle vertical dividers separating the 3 equal columns
            var div1 = Panel(navRoot, "NAV_DIVIDER_1", palette.Divider);
            Stretch(div1, 1f / 3f - .0015f, .08f, 1f / 3f + .0015f, .94f);
            div1.GetComponent<Image>().raycastTarget = false;

            var div2 = Panel(navRoot, "NAV_DIVIDER_2", palette.Divider);
            Stretch(div2, 2f / 3f - .0015f, .08f, 2f / 3f + .0015f, .94f);
            div2.GetComponent<Image>().raycastTarget = false;

            BuildSharedNavTab(navRoot, shopId, NavIconShop, "ER_NAV_SHOP_ICON_01", "Shop",
                0f, 1f / 3f, activeScreen == SharedNavScreen.Shop, palette, onShop);
            BuildSharedNavTab(navRoot, homeId, NavIconHome, null, "Home",
                1f / 3f, 2f / 3f, activeScreen == SharedNavScreen.Home, palette, onHome);
            BuildSharedNavTab(navRoot, challengeId, NavIconChallenge, "ER_NAV_CHALLENGE_ICON_01", "Challenge",
                2f / 3f, 1f, activeScreen == SharedNavScreen.Challenge, palette, onChallenge);
        }

        private void BuildSharedNavTab(
            RectTransform parent,
            string id,
            string iconAsset,
            string fallbackAsset,
            string label,
            float left,
            float right,
            bool active,
            SharedNavPalette palette,
            Action action)
        {
            var tabRect = Panel(parent, id, Color.clear);
            Stretch(tabRect, left, 0f, right, 1f);
            var hitImg = tabRect.GetComponent<Image>();
            hitImg.raycastTarget = action != null;
            VisualSlot.Mark(hitImg, id);

            if (active)
            {
                var glowRect = Panel(tabRect, id + "_ACTIVE_BG", palette.ActiveTint);
                Stretch(glowRect, 0f, 0f, 1f, .98f);
                var glowImg = glowRect.GetComponent<Image>();
                glowImg.sprite = GetNavActiveFadeSprite();
                glowImg.type = Image.Type.Simple;
                glowImg.preserveAspect = false;
                glowImg.raycastTarget = false;

                var topBar = Panel(tabRect, id + "_ACTIVE_LINE", palette.ActiveTopLine);
                Stretch(topBar, .20f, .935f, .80f, 1f);
                var topBarImg = topBar.GetComponent<Image>();
                topBarImg.sprite = ERRoundedSprite();
                topBarImg.type = Image.Type.Sliced;
                topBarImg.pixelsPerUnitMultiplier = 2f;
                topBarImg.raycastTarget = false;
            }

            // Borderless 3D Clay icon sized generously so it stays crisp and grounded in the tab
            float iconX0 = active ? .10f : .15f;
            float iconX1 = active ? .90f : .85f;
            float iconY0 = active ? .33f : .32f;
            float iconY1 = active ? .92f : .85f;
            string resolvedAsset = VisualSlot.Find(iconAsset) != null ? iconAsset : fallbackAsset;
            var iconRect = Panel(tabRect, id + "_ICON", Color.clear);
            Stretch(iconRect, iconX0, iconY0, iconX1, iconY1);
            var iconImg = iconRect.GetComponent<Image>();
            if (!string.IsNullOrEmpty(resolvedAsset))
                VisualSlot.Skin(iconImg, resolvedAsset, Color.clear, true);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            if (iconImg.sprite != null)
            {
                iconImg.enabled = true;
                float alpha = active ? 1f : (action == null ? 0.78f : 0.88f);
                iconImg.color = new Color(1f, 1f, 1f, alpha);
            }
            VisualSlot.Mark(iconImg, id + "_ICON");

            // Title-case TMP caption cleanly separated below icon
            float labelMax = active ? 36f : 31f;
            var caption = Label(tabRect, id + "_LABEL", TypographyPresetId.PrimaryButton, label,
                palette.TextOutline, active ? palette.ActiveText : palette.IdleText, maxSize: labelMax);
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.overflowMode = TextOverflowModes.Ellipsis;
            Stretch(caption.rectTransform, .05f, .05f, .95f, active ? .35f : .33f);
            typography.Apply(caption, TypographyPresetId.PrimaryButton,
                outlineOverride: palette.TextOutline,
                colorOverride: active ? palette.ActiveText : palette.IdleText,
                maxSizeOverride: labelMax,
                useOutlineOverride: active,
                useShadowOverride: active,
                shadowOverride: palette.TextShadow,
                outlineWidthOverride: active ? 0.16f : 0.10f,
                faceDilateOverride: active ? 0.04f : 0.01f,
                shadowOffsetOverride: new Vector2(0f, -0.26f),
                contentHint: label);
            caption.text = label;
            caption.raycastTarget = false;
            VisualSlot.Mark(caption, id + "_LABEL");

            if (action != null)
            {
                var button = tabRect.gameObject.AddComponent<Button>();
                button.targetGraphic = hitImg;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() =>
                {
                    if (!busy && !erBusy && loadingView == null && !appPaused && appFocused)
                        action();
                });
            }
        }
    }
}
