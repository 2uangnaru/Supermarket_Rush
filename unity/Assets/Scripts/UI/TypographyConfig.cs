using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SupermarketRush.Mobile
{
    public enum TypographyPresetId
    {
        DisplayTitle,
        ScreenTitle,
        PrimaryButton,
        SecondaryButton,
        LevelTitle,
        GameplayCounter,
        GameplayLabel,
        ShoppingListTitle,
        ItemQuantity,
        Timer,
        Warning,
        Tutorial,
        BodyText,
        SmallLabel,
        ComboFeedback,
        FlashSale,
        VictoryText,
        DefeatText,
        RewardNumber,
        MapLevelNumber,
        LoadingTip,
        BadgeLabel
    }

    public enum TypographyFontRole
    {
        LilitaOne,
        NunitoBold,
        NunitoExtraBold,
        NunitoBlack,
        Baloo2ExtraBold
    }

    public static class TypographyPalette
    {
        // Main Text Colors
        public static readonly Color TextCream = Hex(0xFFF5DC);
        public static readonly Color TextWhite = Hex(0xFFFFFF);
        public static readonly Color TextDarkBrown = Hex(0x4B2B20);
        public static readonly Color TextSoftBrown = Hex(0x79503D);
        public static readonly Color TextGold = Hex(0xFFE16B);
        public static readonly Color TextWarmGold = Hex(0xFFC14D);
        public static readonly Color TextPositive = Hex(0x378A32);
        public static readonly Color TextWarning = Hex(0xE34A45);
        public static readonly Color TextDisabled = Hex(0x9B929D);

        // Outline Colors (same hue family as surface, never harsh pure black)
        public static readonly Color OutlineBrown = Hex(0x693919);
        public static readonly Color OutlinePurple = Hex(0x632566);
        public static readonly Color OutlineRed = Hex(0x9D252C);
        public static readonly Color OutlineGreen = Hex(0x28632F);
        public static readonly Color OutlineBlue = Hex(0x245889);
        public static readonly Color OutlineNeutral = Hex(0x513B45);

        // Map Node Outlines (matched to node state art)
        public static readonly Color OutlineMapCurrent = Hex(0xA43F09);
        public static readonly Color OutlineMapCompleted = Hex(0x225230);
        public static readonly Color OutlineMapLocked = Hex(0x3F374D);

        // Soft 2.5D Shadow Tints (directional light consistent with 3D UI art)
        public static readonly Color ShadowWarm = new Color32(62, 27, 15, 168);
        public static readonly Color ShadowPurple = new Color32(52, 20, 56, 168);
        public static readonly Color ShadowGreen = new Color32(22, 58, 28, 160);
        public static readonly Color ShadowRed = new Color32(96, 18, 28, 160);
        public static readonly Color ShadowBlue = new Color32(18, 44, 78, 160);
        public static readonly Color ShadowNeutral = new Color32(48, 30, 44, 155);

        private static Color Hex(int rgb)
        {
            return new Color32(
                (byte)((rgb >> 16) & 0xFF),
                (byte)((rgb >> 8) & 0xFF),
                (byte)(rgb & 0xFF),
                255);
        }
    }

    [Serializable]
    public sealed class TypographyStyle
    {
        public TypographyPresetId id;
        public TypographyFontRole fontRole = TypographyFontRole.NunitoBold;
        public TMP_FontAsset fontAssetOverride;
        public FontStyles fontStyle = FontStyles.Normal;

        [Header("Size (1080x1920 reference)")]
        public float fontSize = 42f;
        public float minSize = 24f;
        public float maxSize = 42f;
        public bool autoSize = false;

        [Header("Color & Gradient")]
        public Color textColor = Color.white;
        public bool useGradient;
        public Color gradientTop = Color.white;
        public Color gradientBottom = Color.white;

        [Header("SDF Outline (atlas 90pt / pad 9)")]
        public bool useOutline;
        public Color outlineColor = new Color32(81, 59, 69, 255);
        [Range(0f, 0.4f)] public float outlineWidth;
        [Range(-0.2f, 0.25f)] public float faceDilate;
        [Range(0f, 0.3f)] public float outlineSoftness = 0.035f;

        [Header("SDF 2.5D Underlay Shadow")]
        public bool useShadow;
        public Color shadowColor = new Color32(52, 20, 56, 160);
        public Vector2 shadowOffset = new Vector2(0f, -0.32f);
        [Range(-0.2f, 0.5f)] public float shadowDilate = 0.16f;
        [Range(0f, 1f)] public float shadowSoftness = 0.18f;

        [Header("Spacing & Optical Alignment")]
        public float characterSpacing;
        public float lineSpacing;
        public TextAlignmentOptions alignment = TextAlignmentOptions.Center;
        public Vector2 opticalOffset;
        public bool uppercase;

        public TypographyStyle Clone() => (TypographyStyle)MemberwiseClone();
    }

    [CreateAssetMenu(fileName = "TypographyConfig", menuName = "Supermarket Rush/Typography Config")]
    public sealed class TypographyConfig : ScriptableObject
    {
        [Header("Primary & Secondary SDF Font Assets (pre-baked overrides)")]
        public TMP_FontAsset lilitaOne;
        public TMP_FontAsset nunitoBold;
        public TMP_FontAsset nunitoExtraBold;
        public TMP_FontAsset nunitoBlack;
        public TMP_FontAsset baloo2ExtraBold;

        [Header("Centralized Typography Presets (22 roles)")]
        public TypographyStyle[] presets;

        private Dictionary<TypographyPresetId, TypographyStyle> lookup;
        private static Dictionary<TypographyPresetId, TypographyStyle> defaultLookup;

        public TypographyStyle Get(TypographyPresetId id)
        {
            if (presets == null || presets.Length == 0) presets = BuildDefaultPresets();
            if (lookup == null || lookup.Count != presets.Length)
            {
                lookup = new Dictionary<TypographyPresetId, TypographyStyle>(presets.Length);
                foreach (var p in presets)
                    if (p != null) lookup[p.id] = p;
            }
            if (lookup.TryGetValue(id, out var style) && style != null)
                return style;
            return GetDefaultPreset(id);
        }

        public static TypographyStyle GetDefaultPreset(TypographyPresetId id)
        {
            if (defaultLookup == null)
            {
                var all = BuildDefaultPresets();
                defaultLookup = new Dictionary<TypographyPresetId, TypographyStyle>(all.Length);
                foreach (var p in all) defaultLookup[p.id] = p;
            }
            return defaultLookup.TryGetValue(id, out var style) ? style : BuildDefaultPresets()[0];
        }

        public void EnsureAllPresetsPresent()
        {
            var defaults = BuildDefaultPresets();
            if (presets == null || presets.Length == 0)
            {
                presets = defaults;
                lookup = null;
                return;
            }
            var existing = new Dictionary<TypographyPresetId, TypographyStyle>(presets.Length);
            foreach (var p in presets)
                if (p != null) existing[p.id] = p;

            bool changed = existing.Count != defaults.Length;
            var merged = new TypographyStyle[defaults.Length];
            for (int i = 0; i < defaults.Length; i++)
            {
                var id = defaults[i].id;
                merged[i] = existing.TryGetValue(id, out var kept) ? kept : defaults[i];
            }
            if (changed || presets.Length != merged.Length)
            {
                presets = merged;
                lookup = null;
            }
        }

        public void ResetToDefaults()
        {
            presets = BuildDefaultPresets();
            lookup = null;
        }

        public static TypographyConfig CreateRuntimeDefault()
        {
            var cfg = CreateInstance<TypographyConfig>();
            cfg.hideFlags = HideFlags.DontSave;
            cfg.presets = BuildDefaultPresets();
            return cfg;
        }

        public static TypographyStyle[] BuildDefaultPresets()
        {
            // Font-sizing policy (Section 3):
            // - Consistent / narrow-capped (maxSize == fontSize, narrow safety floor for compact 320px/tablet):
            //   PrimaryButton, SecondaryButton, GameplayCounter, GameplayLabel, ItemQuantity, Timer,
            //   ShoppingListTitle, LevelTitle, ScreenTitle, DisplayTitle, RewardNumber, SmallLabel, BadgeLabel.
            //   Because maxSize == fontSize, short strings ("PLAY", "9", "1/3") NEVER balloon larger than
            //   medium strings ("RETRY", "10", "10/12").
            // - Deterministic perspective fixed size (autoSize = false): MapLevelNumber
            //   (1-2 digits share exact size per node scale; 3-4 digits step down deterministically).
            // - Adaptive auto-size (wider safe floor for long/localized/dynamic copy):
            //   Tutorial, BodyText, Warning, LoadingTip, ComboFeedback, FlashSale, VictoryText, DefeatText.
            return new[]
            {
                // 1. DisplayTitle — Main Screen / App Title fallback
                Make(TypographyPresetId.DisplayTitle, TypographyFontRole.LilitaOne,
                    size: 66, minSize: 34, maxSize: 66, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlinePurple, outlineW: 0.17f, dilate: 0.05f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.40f), shadowDilate: 0.18f, shadowSoft: 0.20f,
                    charSpace: 1.4f, lineSpace: -6f),

                // 2. ScreenTitle — Modal & Screen Headers (Settings, Confirm)
                Make(TypographyPresetId.ScreenTitle, TypographyFontRole.LilitaOne,
                    size: 52, minSize: 28, maxSize: 52, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlinePurple, outlineW: 0.15f, dilate: 0.04f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.32f), shadowDilate: 0.14f, shadowSoft: 0.18f,
                    charSpace: 1.0f, opticalY: 0.02f),

                // 3. PrimaryButton — PLAY, NEXT, NEXT LEVEL, RETRY, RESTART, CONTINUE (uniform CTA ceiling 48)
                Make(TypographyPresetId.PrimaryButton, TypographyFontRole.LilitaOne,
                    size: 48, minSize: 32, maxSize: 48, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineGreen, outlineW: 0.16f, dilate: 0.045f,
                    shadow: TypographyPalette.ShadowGreen, shadowOff: new Vector2(0f, -0.34f), shadowDilate: 0.15f, shadowSoft: 0.16f,
                    charSpace: 1.6f, opticalY: 0.03f, upper: true),

                // 4. SecondaryButton — Keep Save, Continue Level X, Debug Controls
                Make(TypographyPresetId.SecondaryButton, TypographyFontRole.NunitoExtraBold,
                    size: 32, minSize: 22, maxSize: 34, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineBlue, outlineW: 0.12f, dilate: 0.03f,
                    shadow: TypographyPalette.ShadowBlue, shadowOff: new Vector2(0f, -0.24f), shadowDilate: 0.11f, shadowSoft: 0.16f,
                    charSpace: 0.5f, opticalY: 0.02f),

                // 5. LevelTitle — Level 24 / Gameplay header fallback
                Make(TypographyPresetId.LevelTitle, TypographyFontRole.LilitaOne,
                    size: 44, minSize: 26, maxSize: 46, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlinePurple, outlineW: 0.15f, dilate: 0.04f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.28f), shadowDilate: 0.14f, shadowSoft: 0.16f,
                    charSpace: 0.9f),

                // 6. GameplayCounter — Turns / Moves counter (consistent across 1..99, no jump 10->9)
                Make(TypographyPresetId.GameplayCounter, TypographyFontRole.LilitaOne,
                    size: 42, minSize: 28, maxSize: 42, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineRed, outlineW: 0.16f, dilate: 0.045f,
                    shadow: TypographyPalette.ShadowRed, shadowOff: new Vector2(0f, -0.30f), shadowDilate: 0.14f, shadowSoft: 0.16f,
                    charSpace: 0.8f, opticalY: 0.02f),

                // 7. GameplayLabel — Turns heading / Loading status
                Make(TypographyPresetId.GameplayLabel, TypographyFontRole.NunitoExtraBold,
                    size: 24, minSize: 16, maxSize: 26, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineRed, outlineW: 0.12f, dilate: 0.025f,
                    shadow: TypographyPalette.ShadowRed, shadowOff: new Vector2(0f, -0.22f), shadowDilate: 0.09f, shadowSoft: 0.15f,
                    charSpace: 0.4f),

                // 8. ShoppingListTitle — Default DarkBrown clean for cream fallback; pink HUD_03 tab overrides to Cream + OutlineRed
                Make(TypographyPresetId.ShoppingListTitle, TypographyFontRole.NunitoExtraBold,
                    size: 30, minSize: 20, maxSize: 32, autoSize: true,
                    color: TypographyPalette.TextDarkBrown,
                    charSpace: 0.4f),

                // 9. ItemQuantity — "0/6", "1/3", "10/12" (consistent ceiling 40 => ~18px on 390x844, DarkBrown, NO outline/shadow)
                Make(TypographyPresetId.ItemQuantity, TypographyFontRole.NunitoBlack,
                    size: 40, minSize: 26, maxSize: 40, autoSize: true,
                    color: TypographyPalette.TextDarkBrown,
                    charSpace: 0.4f),

                // 10. Timer — Timed rival countdown (consistent ceiling 44, no jump 10->9)
                Make(TypographyPresetId.Timer, TypographyFontRole.LilitaOne,
                    size: 44, minSize: 28, maxSize: 44, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineRed, outlineW: 0.16f, dilate: 0.045f,
                    shadow: TypographyPalette.ShadowRed, shadowOff: new Vector2(0f, -0.32f), shadowDilate: 0.14f, shadowSoft: 0.18f,
                    charSpace: 0.8f),

                // 11. Warning — Rival Warning bar on warm cream HUD_04_BG (adaptive for long multi-event/localized warnings)
                Make(TypographyPresetId.Warning, TypographyFontRole.NunitoExtraBold,
                    size: 30, minSize: 15, maxSize: 34, autoSize: true,
                    color: TypographyPalette.OutlineRed,
                    charSpace: 0.2f),

                // 12. Tutorial — Clean dark brown on warm cream card (adaptive for long localized cues, NO outline/shadow)
                Make(TypographyPresetId.Tutorial, TypographyFontRole.NunitoBold,
                    size: 30, minSize: 16, maxSize: 34, autoSize: true,
                    color: TypographyPalette.TextDarkBrown,
                    charSpace: 0.1f, lineSpace: -2f),

                // 13. BodyText — Settings labels, modal descriptions, Win/Lose summary on cream panels
                Make(TypographyPresetId.BodyText, TypographyFontRole.NunitoBold,
                    size: 34, minSize: 18, maxSize: 38, autoSize: true,
                    color: TypographyPalette.TextDarkBrown,
                    charSpace: 0.1f, lineSpace: -2f),

                // 14. SmallLabel — Flash Sale gold pill, footer status, avatar status captions (clean, NO outline/shadow)
                Make(TypographyPresetId.SmallLabel, TypographyFontRole.NunitoExtraBold,
                    size: 24, minSize: 15, maxSize: 26, autoSize: true,
                    color: TypographyPalette.TextDarkBrown,
                    charSpace: 0.25f),

                // 15. ComboFeedback — NICE!, GREAT!, AMAZING!, COMBO!, NICE SAVE!
                Make(TypographyPresetId.ComboFeedback, TypographyFontRole.LilitaOne,
                    size: 84, minSize: 34, maxSize: 96, autoSize: true,
                    color: TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextGold, gradBot: TypographyPalette.TextWarmGold,
                    outline: TypographyPalette.OutlineBrown, outlineW: 0.23f, dilate: 0.075f,
                    shadow: TypographyPalette.ShadowWarm, shadowOff: new Vector2(0f, -0.50f), shadowDilate: 0.24f, shadowSoft: 0.22f,
                    charSpace: 1.8f, upper: true),

                // 16. FlashSale — FLASH SALE! sweep banner
                Make(TypographyPresetId.FlashSale, TypographyFontRole.LilitaOne,
                    size: 88, minSize: 36, maxSize: 100, autoSize: true,
                    color: TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextGold, gradBot: TypographyPalette.TextWarmGold,
                    outline: TypographyPalette.OutlineBrown, outlineW: 0.24f, dilate: 0.08f,
                    shadow: TypographyPalette.ShadowWarm, shadowOff: new Vector2(0f, -0.52f), shadowDilate: 0.26f, shadowSoft: 0.22f,
                    charSpace: 2.0f, upper: true),

                // 17. VictoryText — YOU WIN! on pink ribbon
                Make(TypographyPresetId.VictoryText, TypographyFontRole.LilitaOne,
                    size: 108, minSize: 42, maxSize: 120, autoSize: true,
                    color: TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextGold, gradBot: TypographyPalette.TextWarmGold,
                    outline: TypographyPalette.OutlineBrown, outlineW: 0.25f, dilate: 0.08f,
                    shadow: TypographyPalette.ShadowWarm, shadowOff: new Vector2(0f, -0.56f), shadowDilate: 0.28f, shadowSoft: 0.24f,
                    charSpace: 1.8f, opticalY: 0.02f),

                // 18. DefeatText — YOU LOSE! on purple ribbon (restrained cream, not celebratory gold)
                Make(TypographyPresetId.DefeatText, TypographyFontRole.LilitaOne,
                    size: 104, minSize: 42, maxSize: 116, autoSize: true,
                    color: TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextWhite, gradBot: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlinePurple, outlineW: 0.22f, dilate: 0.07f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.50f), shadowDilate: 0.24f, shadowSoft: 0.22f,
                    charSpace: 1.6f, opticalY: 0.02f),

                // 19. RewardNumber — +100, +50
                Make(TypographyPresetId.RewardNumber, TypographyFontRole.LilitaOne,
                    size: 52, minSize: 32, maxSize: 52, autoSize: true,
                    color: TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextGold, gradBot: TypographyPalette.TextWarmGold,
                    outline: TypographyPalette.OutlineBrown, outlineW: 0.20f, dilate: 0.06f,
                    shadow: TypographyPalette.ShadowWarm, shadowOff: new Vector2(0f, -0.42f), shadowDilate: 0.20f, shadowSoft: 0.20f,
                    charSpace: 1.0f),

                // 20. MapLevelNumber — Deterministic perspective sizing (autoSize = false; sized per node diameter & digit tier)
                Make(TypographyPresetId.MapLevelNumber, TypographyFontRole.LilitaOne,
                    size: 46, minSize: 16, maxSize: 64, autoSize: false,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineMapCurrent, outlineW: 0.16f, dilate: 0.05f,
                    shadow: TypographyPalette.ShadowWarm, shadowOff: new Vector2(0f, -0.34f), shadowDilate: 0.16f, shadowSoft: 0.18f,
                    charSpace: 0.5f, opticalY: 0.02f),

                // 21. LoadingTip — Dedicated preset for Loading tip bar (real purple stroke + soft shadow, never mutates Tutorial)
                Make(TypographyPresetId.LoadingTip, TypographyFontRole.NunitoBold,
                    size: 30, minSize: 17, maxSize: 34, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlinePurple, outlineW: 0.13f, dilate: 0.025f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.22f), shadowDilate: 0.10f, shadowSoft: 0.16f,
                    charSpace: 0.2f),

                // 22. BadgeLabel — Dedicated preset for colored pill badges ("Saved" on red/pink pill, real stroke + soft shadow)
                Make(TypographyPresetId.BadgeLabel, TypographyFontRole.NunitoExtraBold,
                    size: 24, minSize: 14, maxSize: 26, autoSize: true,
                    color: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineRed, outlineW: 0.13f, dilate: 0.025f,
                    shadow: TypographyPalette.ShadowRed, shadowOff: new Vector2(0f, -0.20f), shadowDilate: 0.10f, shadowSoft: 0.15f,
                    charSpace: 0.3f)
            };
        }

        private static TypographyStyle Make(
            TypographyPresetId id, TypographyFontRole role,
            float size, float minSize, float maxSize, bool autoSize, Color color,
            Color? gradTop = null, Color? gradBot = null,
            Color? outline = null, float outlineW = 0f, float dilate = 0f,
            Color? shadow = null, Vector2? shadowOff = null, float shadowDilate = 0.16f, float shadowSoft = 0.18f,
            float charSpace = 0f, float lineSpace = 0f, float opticalY = 0f, bool upper = false)
        {
            return new TypographyStyle
            {
                id = id,
                fontRole = role,
                fontStyle = FontStyles.Normal,
                fontSize = size,
                minSize = minSize,
                maxSize = maxSize,
                autoSize = autoSize,
                textColor = color,
                useGradient = gradTop.HasValue && gradBot.HasValue,
                gradientTop = gradTop ?? color,
                gradientBottom = gradBot ?? color,
                useOutline = outline.HasValue && outlineW > 0f,
                outlineColor = outline ?? TypographyPalette.OutlineNeutral,
                outlineWidth = outlineW,
                faceDilate = dilate,
                outlineSoftness = 0.035f,
                useShadow = shadow.HasValue,
                shadowColor = shadow ?? TypographyPalette.ShadowNeutral,
                shadowOffset = shadowOff ?? new Vector2(0f, -0.30f),
                shadowDilate = shadowDilate,
                shadowSoftness = shadowSoft,
                characterSpacing = charSpace,
                lineSpacing = lineSpace,
                alignment = TextAlignmentOptions.Center,
                opticalOffset = new Vector2(0f, opticalY),
                uppercase = upper
            };
        }
    }
}
