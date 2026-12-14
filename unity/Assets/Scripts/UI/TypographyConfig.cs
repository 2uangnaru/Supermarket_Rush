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
        MapLevelNumber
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

        // Outline Colors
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

        // Soft 2.5D Shadow Tints (never harsh pure black)
        public static readonly Color ShadowWarm = new Color32(62, 27, 15, 168);
        public static readonly Color ShadowPurple = new Color32(52, 20, 56, 168);
        public static readonly Color ShadowGreen = new Color32(22, 58, 28, 160);
        public static readonly Color ShadowRed = new Color32(96, 18, 28, 160);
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
        public float minSize = 16f;
        public float maxSize = 48f;
        public bool autoSize = true;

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
        [Range(0f, 0.3f)] public float outlineSoftness = 0.04f;

        [Header("SDF 2.5D Underlay Shadow")]
        public bool useShadow;
        public Color shadowColor = new Color32(52, 20, 56, 160);
        public Vector2 shadowOffset = new Vector2(0f, -0.35f);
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
        [Header("Primary & Secondary SDF Font Assets (optional pre-baked overrides)")]
        public TMP_FontAsset lilitaOne;
        public TMP_FontAsset nunitoBold;
        public TMP_FontAsset nunitoExtraBold;
        public TMP_FontAsset nunitoBlack;
        public TMP_FontAsset baloo2ExtraBold;

        [Header("Centralized Typography Presets (20 roles)")]
        public TypographyStyle[] presets;

        private Dictionary<TypographyPresetId, TypographyStyle> lookup;

        public TypographyStyle Get(TypographyPresetId id)
        {
            if (presets == null || presets.Length == 0) presets = BuildDefaultPresets();
            if (lookup == null || lookup.Count != presets.Length)
            {
                lookup = new Dictionary<TypographyPresetId, TypographyStyle>(presets.Length);
                foreach (var p in presets)
                    if (p != null) lookup[p.id] = p;
            }
            return lookup.TryGetValue(id, out var style) ? style : presets[0];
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
            return new[]
            {
                // 1. DisplayTitle — Main Screen / App Title fallback
                Make(TypographyPresetId.DisplayTitle, TypographyFontRole.LilitaOne, 70, 26, 76,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlinePurple, outlineW: 0.17f, dilate: 0.05f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.42f), shadowDilate: 0.20f, shadowSoft: 0.20f,
                    charSpace: 1.5f, lineSpace: -6f),

                // 2. ScreenTitle — Modal & Screen Headers (Settings, Leave saved level?)
                Make(TypographyPresetId.ScreenTitle, TypographyFontRole.LilitaOne, 56, 22, 62,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlinePurple, outlineW: 0.15f, dilate: 0.04f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.34f), shadowDilate: 0.15f, shadowSoft: 0.18f,
                    charSpace: 1.0f, opticalY: 0.02f),

                // 3. PrimaryButton — PLAY, NEXT LEVEL, RETRY, RESTART, CONTINUE
                Make(TypographyPresetId.PrimaryButton, TypographyFontRole.LilitaOne, 58, 22, 64,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineGreen, outlineW: 0.16f, dilate: 0.045f,
                    shadow: TypographyPalette.ShadowGreen, shadowOff: new Vector2(0f, -0.36f), shadowDilate: 0.16f, shadowSoft: 0.16f,
                    charSpace: 1.8f, opticalY: 0.03f, upper: true),

                // 4. SecondaryButton — Keep Save, Map, Debug Controls
                Make(TypographyPresetId.SecondaryButton, TypographyFontRole.NunitoExtraBold, 42, 16, 48,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineNeutral, outlineW: 0.12f, dilate: 0.03f,
                    shadow: TypographyPalette.ShadowNeutral, shadowOff: new Vector2(0f, -0.28f), shadowDilate: 0.12f, shadowSoft: 0.16f,
                    charSpace: 0.6f, opticalY: 0.02f),

                // 5. LevelTitle — Level 24 / Debug Level Banner
                Make(TypographyPresetId.LevelTitle, TypographyFontRole.LilitaOne, 50, 18, 58,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlinePurple, outlineW: 0.15f, dilate: 0.04f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.30f), shadowDilate: 0.14f, shadowSoft: 0.16f,
                    charSpace: 1.0f),

                // 6. GameplayCounter — Turns / Moves number (12)
                Make(TypographyPresetId.GameplayCounter, TypographyFontRole.LilitaOne, 60, 22, 72,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineRed, outlineW: 0.16f, dilate: 0.05f,
                    shadow: TypographyPalette.ShadowRed, shadowOff: new Vector2(0f, -0.32f), shadowDilate: 0.15f, shadowSoft: 0.16f,
                    charSpace: 1.0f, opticalY: 0.02f),

                // 7. GameplayLabel — Turns heading / HUD pill labels
                Make(TypographyPresetId.GameplayLabel, TypographyFontRole.NunitoExtraBold, 28, 12, 32,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineRed, outlineW: 0.10f, dilate: 0.02f,
                    shadow: TypographyPalette.ShadowRed, shadowOff: new Vector2(0f, -0.22f), shadowDilate: 0.08f, shadowSoft: 0.15f,
                    charSpace: 0.4f),

                // 8. ShoppingListTitle — "Goals" / "Mục tiêu"
                Make(TypographyPresetId.ShoppingListTitle, TypographyFontRole.NunitoExtraBold, 36, 14, 42,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineRed, outlineW: 0.10f, dilate: 0.02f,
                    shadow: TypographyPalette.ShadowRed, shadowOff: new Vector2(0f, -0.20f), shadowDilate: 0.08f, shadowSoft: 0.15f,
                    charSpace: 0.5f),

                // 9. ItemQuantity — "0/6", "1/3" (clean dark brown on cream, NO outline/shadow)
                Make(TypographyPresetId.ItemQuantity, TypographyFontRole.NunitoBlack, 42, 16, 48,
                    TypographyPalette.TextDarkBrown,
                    charSpace: 0.5f),

                // 10. Timer — Timed rival countdown / Loading %
                Make(TypographyPresetId.Timer, TypographyFontRole.LilitaOne, 60, 20, 72,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineRed, outlineW: 0.16f, dilate: 0.045f,
                    shadow: TypographyPalette.ShadowRed, shadowOff: new Vector2(0f, -0.34f), shadowDilate: 0.15f, shadowSoft: 0.18f,
                    charSpace: 1.0f),

                // 11. Warning — Rival Warning label on warm cream HUD_04_BG (strong dark-crimson contrast, clean)
                Make(TypographyPresetId.Warning, TypographyFontRole.NunitoExtraBold, 34, 14, 40,
                    TypographyPalette.OutlineRed,
                    charSpace: 0.2f),

                // 12. Tutorial — Tutorial instructions on warm cream panel (clean, NO outline/shadow)
                Make(TypographyPresetId.Tutorial, TypographyFontRole.NunitoBold, 34, 14, 40,
                    TypographyPalette.TextDarkBrown,
                    charSpace: 0.1f, lineSpace: -2f),

                // 13. BodyText — Settings labels, modal descriptions, Win/Lose summary on cream panels
                Make(TypographyPresetId.BodyText, TypographyFontRole.NunitoBold, 36, 14, 44,
                    TypographyPalette.TextDarkBrown,
                    charSpace: 0.1f, lineSpace: -2f),

                // 14. SmallLabel — Saved pill, Flash Sale tracker pill, subtle HUD captions
                Make(TypographyPresetId.SmallLabel, TypographyFontRole.NunitoExtraBold, 26, 12, 30,
                    TypographyPalette.TextDarkBrown,
                    charSpace: 0.3f),

                // 15. ComboFeedback — NICE!, AMAZING!, COMBO!, NICE SAVE!, SHOPPING FEVER!
                Make(TypographyPresetId.ComboFeedback, TypographyFontRole.LilitaOne, 84, 28, 100,
                    TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextGold, gradBot: TypographyPalette.TextWarmGold,
                    outline: TypographyPalette.OutlineBrown, outlineW: 0.23f, dilate: 0.075f,
                    shadow: TypographyPalette.ShadowWarm, shadowOff: new Vector2(0f, -0.52f), shadowDilate: 0.26f, shadowSoft: 0.22f,
                    charSpace: 2.0f, upper: true),

                // 16. FlashSale — FLASH SALE! banner
                Make(TypographyPresetId.FlashSale, TypographyFontRole.LilitaOne, 92, 30, 104,
                    TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextGold, gradBot: TypographyPalette.TextWarmGold,
                    outline: TypographyPalette.OutlineBrown, outlineW: 0.24f, dilate: 0.08f,
                    shadow: TypographyPalette.ShadowWarm, shadowOff: new Vector2(0f, -0.54f), shadowDilate: 0.28f, shadowSoft: 0.22f,
                    charSpace: 2.2f, upper: true),

                // 17. VictoryText — YOU WIN! on pink ribbon
                Make(TypographyPresetId.VictoryText, TypographyFontRole.LilitaOne, 112, 36, 126,
                    TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextGold, gradBot: TypographyPalette.TextWarmGold,
                    outline: TypographyPalette.OutlineBrown, outlineW: 0.25f, dilate: 0.08f,
                    shadow: TypographyPalette.ShadowWarm, shadowOff: new Vector2(0f, -0.58f), shadowDilate: 0.30f, shadowSoft: 0.24f,
                    charSpace: 2.0f, opticalY: 0.02f),

                // 18. DefeatText — YOU LOSE! on purple ribbon (restrained cream, not celebratory gold)
                Make(TypographyPresetId.DefeatText, TypographyFontRole.LilitaOne, 108, 36, 122,
                    TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextWhite, gradBot: TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlinePurple, outlineW: 0.22f, dilate: 0.07f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.52f), shadowDilate: 0.26f, shadowSoft: 0.22f,
                    charSpace: 1.8f, opticalY: 0.02f),

                // 19. RewardNumber — +100, +50
                Make(TypographyPresetId.RewardNumber, TypographyFontRole.LilitaOne, 56, 22, 64,
                    TypographyPalette.TextWhite,
                    gradTop: TypographyPalette.TextGold, gradBot: TypographyPalette.TextWarmGold,
                    outline: TypographyPalette.OutlineBrown, outlineW: 0.20f, dilate: 0.06f,
                    shadow: TypographyPalette.ShadowWarm, shadowOff: new Vector2(0f, -0.44f), shadowDilate: 0.22f, shadowSoft: 0.20f,
                    charSpace: 1.2f),

                // 20. MapLevelNumber — Level Map node numbers (1..1024)
                Make(TypographyPresetId.MapLevelNumber, TypographyFontRole.LilitaOne, 48, 16, 68,
                    TypographyPalette.TextCream,
                    outline: TypographyPalette.OutlineMapCurrent, outlineW: 0.16f, dilate: 0.05f,
                    shadow: TypographyPalette.ShadowPurple, shadowOff: new Vector2(0f, -0.36f), shadowDilate: 0.18f, shadowSoft: 0.18f,
                    charSpace: 0.5f, opticalY: 0.02f)
            };
        }

        private static TypographyStyle Make(
            TypographyPresetId id, TypographyFontRole role,
            float size, float minSize, float maxSize, Color color,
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
                autoSize = true,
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
                shadowOffset = shadowOff ?? new Vector2(0f, -0.32f),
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
