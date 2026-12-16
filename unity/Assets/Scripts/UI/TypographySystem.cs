using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SupermarketRush.Mobile
{
    /// <summary>
    /// Centralized TextMeshPro SDF typography runtime.
    /// Loads optional baked TypographyConfig/SDF assets from Resources/Typography,
    /// or builds dynamic 90pt/9px-padding SDFAA TMP_FontAssets from Resources/Fonts TTFs
    /// with full Vietnamese fallback (Baloo 2 ExtraBold + Nunito ExtraBold) and shared
    /// SDF Material Presets (zero per-label material cloning, zero GC on counter updates).
    /// </summary>
    public sealed class TypographySystem
    {
        public const int SdfSamplingPointSize = 90;
        public const int SdfAtlasPadding = 9;
        public const int SdfAtlasSize = 1024;

        private readonly TypographyConfig config;
        private readonly Dictionary<TypographyFontRole, TMP_FontAsset> fonts =
            new Dictionary<TypographyFontRole, TMP_FontAsset>();
        private readonly List<TMP_FontAsset> runtimeFonts = new List<TMP_FontAsset>();
        private readonly Dictionary<MaterialKey, Material> sharedMaterials =
            new Dictionary<MaterialKey, Material>();
        private readonly Shader sdfShader;

        private readonly struct MaterialKey : IEquatable<MaterialKey>
        {
            private readonly int fontId;
            private readonly bool outline, shadow;
            private readonly Color32 outlineColor, shadowColor;
            private readonly int outlineW, dilate, outlineSoft, shadowX, shadowY, shadowDilate, shadowSoft;

            public MaterialKey(TMP_FontAsset font, bool useOutline, Color outlineCol, float oW, float faceDilate, float oSoft,
                bool useShadow, Color shadowCol, Vector2 sOff, float sDilate, float sSoft)
            {
                fontId = font != null ? font.GetInstanceID() : 0;
                outline = useOutline;
                shadow = useShadow;
                outlineColor = outlineCol;
                shadowColor = shadowCol;
                outlineW = Mathf.RoundToInt(oW * 1000f);
                dilate = Mathf.RoundToInt(faceDilate * 1000f);
                outlineSoft = Mathf.RoundToInt(oSoft * 1000f);
                shadowX = Mathf.RoundToInt(sOff.x * 1000f);
                shadowY = Mathf.RoundToInt(sOff.y * 1000f);
                shadowDilate = Mathf.RoundToInt(sDilate * 1000f);
                shadowSoft = Mathf.RoundToInt(sSoft * 1000f);
            }

            public bool Equals(MaterialKey o) =>
                fontId == o.fontId && outline == o.outline && shadow == o.shadow &&
                outlineColor.Equals(o.outlineColor) && shadowColor.Equals(o.shadowColor) &&
                outlineW == o.outlineW && dilate == o.dilate && outlineSoft == o.outlineSoft &&
                shadowX == o.shadowX && shadowY == o.shadowY && shadowDilate == o.shadowDilate && shadowSoft == o.shadowSoft;

            public override bool Equals(object obj) => obj is MaterialKey k && Equals(k);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = fontId;
                    h = (h * 397) ^ (outline ? 1 : 0);
                    h = (h * 397) ^ (shadow ? 1 : 0);
                    h = (h * 397) ^ outlineColor.GetHashCode();
                    h = (h * 397) ^ shadowColor.GetHashCode();
                    h = (h * 397) ^ outlineW;
                    h = (h * 397) ^ dilate;
                    h = (h * 397) ^ shadowY;
                    return h;
                }
            }
        }

        public TypographyConfig Config => config;

        public TypographySystem(TypographyConfig overrideConfig = null)
        {
            config = overrideConfig != null
                ? overrideConfig
                : Resources.Load<TypographyConfig>("Typography/TypographyConfig") ?? TypographyConfig.CreateRuntimeDefault();

            sdfShader = Shader.Find("TextMeshPro/Distance Field")
                ?? Shader.Find("TextMeshPro/Mobile/Distance Field");

            InitializeFonts();
        }

        private void InitializeFonts()
        {
            var baloo = ResolveFont(config.baloo2ExtraBold, "Typography/Baloo2-ExtraBold SDF", "Fonts/Baloo2-ExtraBold");
            var nunitoBold = ResolveFont(config.nunitoBold, "Typography/Nunito-Bold SDF", "Fonts/Nunito-Bold");
            var nunitoExtraBold = ResolveFont(config.nunitoExtraBold, "Typography/Nunito-ExtraBold SDF", "Fonts/Nunito-ExtraBold");
            var nunitoBlack = ResolveFont(config.nunitoBlack, "Typography/Nunito-Black SDF", "Fonts/Nunito-Black");
            var lilita = ResolveFont(config.lilitaOne, "Typography/LilitaOne-Regular SDF", "Fonts/LilitaOne-Regular");

            // Fallback chain for full Vietnamese & extended Latin coverage with consistent rounded silhouette
            var displayFallbacks = new List<TMP_FontAsset>();
            if (baloo != null) displayFallbacks.Add(baloo);
            if (nunitoExtraBold != null) displayFallbacks.Add(nunitoExtraBold);
            if (lilita != null && displayFallbacks.Count > 0)
                EnsureFallbacks(lilita, displayFallbacks);

            var bodyFallbacks = new List<TMP_FontAsset>();
            if (baloo != null) bodyFallbacks.Add(baloo);
            if (nunitoBold != null && bodyFallbacks.Count > 0) EnsureFallbacks(nunitoBold, bodyFallbacks);
            if (nunitoExtraBold != null && bodyFallbacks.Count > 0) EnsureFallbacks(nunitoExtraBold, bodyFallbacks);
            if (nunitoBlack != null && bodyFallbacks.Count > 0) EnsureFallbacks(nunitoBlack, bodyFallbacks);

            fonts[TypographyFontRole.LilitaOne] = lilita ?? baloo ?? nunitoBlack;
            fonts[TypographyFontRole.NunitoBold] = nunitoBold ?? nunitoExtraBold ?? baloo;
            fonts[TypographyFontRole.NunitoExtraBold] = nunitoExtraBold ?? nunitoBold ?? baloo;
            fonts[TypographyFontRole.NunitoBlack] = nunitoBlack ?? nunitoExtraBold ?? baloo;
            fonts[TypographyFontRole.Baloo2ExtraBold] = baloo ?? nunitoExtraBold ?? lilita;

            // Register resolved fonts in TMP MaterialReferenceManager so <font="..."> rich-text tags
            // resolve immediately in both dynamic-runtime and baked-asset modes without console warnings.
            foreach (var f in fonts.Values)
            {
                if (f == null) continue;
                EnsureUniqueHashCodes(f);
                if (!MaterialReferenceManager.TryGetFontAsset(f.hashCode, out _) &&
                    !MaterialReferenceManager.TryGetMaterial(f.materialHashCode, out _))
                {
                    MaterialReferenceManager.AddFontAsset(f);
                }
            }
        }

        private static void EnsureUniqueHashCodes(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null) return;
            if (!string.IsNullOrEmpty(fontAsset.name))
                fontAsset.hashCode = TMP_TextUtilities.GetSimpleHashCode(fontAsset.name);
            if (fontAsset.material != null)
            {
                if (string.IsNullOrEmpty(fontAsset.material.name) ||
                    fontAsset.material.name.StartsWith("TextMeshPro/", StringComparison.Ordinal))
                {
                    fontAsset.material.name = fontAsset.name + " Material";
                }
                fontAsset.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(fontAsset.material.name);
            }
        }

        private TMP_FontAsset ResolveFont(TMP_FontAsset assigned, string bakedResourcePath, string ttfResourcePath)
        {
            if (assigned != null) return assigned;
            var baked = Resources.Load<TMP_FontAsset>(bakedResourcePath);
            if (baked != null) return baked;

            var ttf = Resources.Load<Font>(ttfResourcePath);
            if (ttf == null) return TMP_Settings.defaultFontAsset;

            var sdf = TMP_FontAsset.CreateFontAsset(
                ttf,
                SdfSamplingPointSize,
                SdfAtlasPadding,
                GlyphRenderMode.SDFAA,
                SdfAtlasSize,
                SdfAtlasSize,
                AtlasPopulationMode.Dynamic,
                true);
            if (sdf != null)
            {
                sdf.name = ttf.name + " SDF (Runtime)";
                if (sdf.material != null)
                {
                    if (sdfShader != null) sdf.material.shader = sdfShader;
                    sdf.material.name = sdf.name + " Material";
                }
                EnsureUniqueHashCodes(sdf);
                runtimeFonts.Add(sdf);
            }
            return sdf ?? TMP_Settings.defaultFontAsset;
        }

        private static void EnsureFallbacks(TMP_FontAsset font, List<TMP_FontAsset> fallbacks)
        {
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            foreach (var fb in fallbacks)
            {
                if (fb != null && fb != font && !font.fallbackFontAssetTable.Contains(fb))
                    font.fallbackFontAssetTable.Add(fb);
            }
        }

        public TMP_FontAsset GetFont(TypographyFontRole role)
        {
            if (fonts.TryGetValue(role, out var f) && f != null) return f;
            return TMP_Settings.defaultFontAsset;
        }

        public TMP_Text CreateText(
            RectTransform parent,
            string name,
            TypographyPresetId presetId,
            string content = "",
            Color? outlineOverride = null,
            Color? colorOverride = null,
            TextAlignmentOptions? alignmentOverride = null,
            float? maxSizeOverride = null,
            bool? autoSizeOverride = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.rectTransform.SetParent(parent, false);
            tmp.raycastTarget = false;
            tmp.extraPadding = true;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            Apply(tmp, presetId, outlineOverride, colorOverride, alignmentOverride, maxSizeOverride, autoSizeOverride);
            if (!string.IsNullOrEmpty(content))
                SetText(tmp, content, presetId);
            return tmp;
        }

        public void SetText(TMP_Text text, string content, TypographyPresetId presetId)
        {
            if (text == null) return;
            var style = config.Get(presetId);
            text.text = style.uppercase && !string.IsNullOrEmpty(content) ? content.ToUpperInvariant() : (content ?? "");
        }

        public void Apply(
            TMP_Text text,
            TypographyPresetId presetId,
            Color? outlineOverride = null,
            Color? colorOverride = null,
            TextAlignmentOptions? alignmentOverride = null,
            float? maxSizeOverride = null,
            bool? autoSizeOverride = null,
            bool? useOutlineOverride = null,
            bool? useShadowOverride = null,
            Color? shadowOverride = null,
            FontStyles? fontStyleOverride = null)
        {
            if (text == null) return;
            var style = config.Get(presetId);
            var font = style.fontAssetOverride != null ? style.fontAssetOverride : GetFont(style.fontRole);
            if (font != null) text.font = font;

            text.fontStyle = fontStyleOverride ?? style.fontStyle;
            text.alignment = alignmentOverride ?? style.alignment;
            text.characterSpacing = style.characterSpacing;
            text.lineSpacing = style.lineSpacing;

            bool autoSize = autoSizeOverride ?? style.autoSize;
            float maxSize = maxSizeOverride ?? style.maxSize;
            float minSize = Mathf.Min(style.minSize, maxSize);
            text.enableAutoSizing = autoSize;
            text.fontSizeMin = minSize;
            text.fontSizeMax = maxSize;
            text.fontSize = Mathf.Clamp(style.fontSize, minSize, maxSize);

            if (style.useGradient && !colorOverride.HasValue)
            {
                text.color = Color.white;
                text.enableVertexGradient = true;
                text.colorGradient = new VertexGradient(
                    style.gradientTop, style.gradientTop,
                    style.gradientBottom, style.gradientBottom);
            }
            else
            {
                text.enableVertexGradient = false;
                text.color = colorOverride ?? style.textColor;
            }

            bool useOutline = useOutlineOverride ?? style.useOutline;
            bool useShadow = useShadowOverride ?? style.useShadow;
            Color outlineCol = outlineOverride ?? style.outlineColor;
            Color shadowCol = shadowOverride ?? style.shadowColor;

            if (font != null)
            {
                var mat = GetSharedMaterial(font, useOutline, outlineCol, style.outlineWidth, style.faceDilate,
                    style.outlineSoftness, useShadow, shadowCol, style.shadowOffset, style.shadowDilate, style.shadowSoftness);
                if (mat != null) text.fontSharedMaterial = mat;
            }

            // Optical vertical centering margin when requested (keeps RectTransform anchors clean)
            if (style.opticalOffset != Vector2.zero)
            {
                float top = style.opticalOffset.y < 0 ? -style.opticalOffset.y * 18f : 0f;
                float bot = style.opticalOffset.y > 0 ? style.opticalOffset.y * 18f : 0f;
                text.margin = new Vector4(0f, top, 0f, bot);
            }
            else
            {
                text.margin = Vector4.zero;
            }
        }

        internal void ApplyMapNodeTone(TMP_Text number, MapNodeState state)
        {
            if (number == null) return;
            switch (state)
            {
                case MapNodeState.Current:
                    Apply(number, TypographyPresetId.MapLevelNumber,
                        outlineOverride: TypographyPalette.OutlineMapCurrent,
                        colorOverride: TypographyPalette.TextWhite,
                        shadowOverride: TypographyPalette.ShadowWarm);
                    break;
                case MapNodeState.Completed:
                    Apply(number, TypographyPresetId.MapLevelNumber,
                        outlineOverride: TypographyPalette.OutlineMapCompleted,
                        colorOverride: TypographyPalette.TextCream,
                        shadowOverride: TypographyPalette.ShadowGreen);
                    break;
                default:
                    Apply(number, TypographyPresetId.MapLevelNumber,
                        outlineOverride: TypographyPalette.OutlineMapLocked,
                        colorOverride: new Color32(236, 230, 245, 255),
                        shadowOverride: TypographyPalette.ShadowNeutral);
                    break;
            }
        }

        public void ApplyGoalStatus(TMP_Text countLabel, bool completed)
        {
            if (countLabel == null) return;
            countLabel.color = completed ? TypographyPalette.TextPositive : TypographyPalette.TextDarkBrown;
        }

        public void FormatLoadingStatus(TMP_Text status, int percent)
        {
            if (status == null) return;
            // Loading text: Nunito ExtraBold; Loading percentage: Lilita One (via TMP font/size hierarchy)
            var display = GetFont(TypographyFontRole.LilitaOne);
            if (display != null)
                status.text = $"Loading… <font=\"{display.name}\"><size=114%>{percent}%</size></font>";
            else
                status.text = $"Loading… {percent}%";
        }

        public void FormatRivalWarning(TMP_Text label, string message, string highlightToken)
        {
            if (label == null) return;
            if (string.IsNullOrEmpty(highlightToken))
            {
                label.text = message ?? "";
                return;
            }
            var display = GetFont(TypographyFontRole.LilitaOne);
            if (display != null)
                label.text = $"{message} <font=\"{display.name}\"><size=118%><color=#C8232C>{highlightToken}</color></size></font>";
            else
                label.text = $"{message} {highlightToken}";
        }

        private Material GetSharedMaterial(
            TMP_FontAsset font,
            bool useOutline, Color outlineCol, float outlineW, float faceDilate, float outlineSoft,
            bool useShadow, Color shadowCol, Vector2 shadowOff, float shadowDilate, float shadowSoft)
        {
            var key = new MaterialKey(font, useOutline, outlineCol, outlineW, faceDilate, outlineSoft,
                useShadow, shadowCol, shadowOff, shadowDilate, shadowSoft);
            if (sharedMaterials.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Material baseMat = font.material;
            if (baseMat == null) return null;
            if (!useOutline && !useShadow && Mathf.Approximately(faceDilate, 0f))
            {
                sharedMaterials[key] = baseMat;
                return baseMat;
            }

            var mat = new Material(baseMat)
            {
                name = $"{font.name}_Preset_{sharedMaterials.Count}",
                hideFlags = HideFlags.DontSave
            };
            if (sdfShader != null && mat.shader != sdfShader)
                mat.shader = sdfShader;

            mat.SetFloat(ShaderUtilities.ID_FaceDilate, faceDilate);

            if (useOutline && outlineW > 0f)
            {
                mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
                mat.SetColor(ShaderUtilities.ID_OutlineColor, outlineCol);
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineW);
                mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, outlineSoft);
            }
            else
            {
                mat.DisableKeyword(ShaderUtilities.Keyword_Outline);
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
            }

            if (useShadow)
            {
                mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, shadowCol);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, shadowOff.x);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, shadowOff.y);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, shadowDilate);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, shadowSoft);
            }
            else
            {
                mat.DisableKeyword(ShaderUtilities.Keyword_Underlay);
            }

            sharedMaterials[key] = mat;
            return mat;
        }

        public void Dispose()
        {
            foreach (var kv in sharedMaterials)
            {
                if (kv.Value != null && (kv.Value.hideFlags & HideFlags.DontSave) != 0)
                    UnityEngine.Object.Destroy(kv.Value);
            }
            sharedMaterials.Clear();
            foreach (var f in runtimeFonts)
            {
                if (f != null) UnityEngine.Object.Destroy(f);
            }
            runtimeFonts.Clear();
        }
    }
}
