using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SupermarketRush.Mobile
{
    /// <summary>
    /// Centralized TextMeshPro SDF typography runtime.
    /// - Loads pre-baked TypographyConfig/SDF assets from Resources/Typography when available,
    ///   or builds pooled 90pt/9px-padding SDFAA TMP_FontAssets from Resources/Fonts TTFs.
    /// - Safe across Play Mode restarts (Domain Reload ON or OFF) and coexisting instances
    ///   (MobilePrototype + TypographyShowcase) with zero duplicate MaterialReferenceManager keys
    ///   and zero destroyed-reference collisions.
    /// - Switches Vietnamese display headlines uniformly to Baloo 2 ExtraBold (preserving exact
    ///   SDF outline, shadow, and gradient) so a single headline never mixes two fonts.
    /// - Caches shared SDF Material presets by parameter key (fontSharedMaterial; zero material cloning).
    /// </summary>
    public sealed class TypographySystem
    {
        public const int SdfSamplingPointSize = 90;
        public const int SdfAtlasPadding = 9;
        public const int SdfAtlasSize = 1024;

        private const float DefaultOverrideOutlineWidth = 0.13f;
        private const float DefaultOverrideFaceDilate = 0.025f;
        private static readonly Vector2 DefaultOverrideShadowOffset = new Vector2(0f, -0.22f);

        private static readonly Dictionary<string, TMP_FontAsset> RuntimeFontPool =
            new Dictionary<string, TMP_FontAsset>();
        private static int runtimeFontGeneration;

        private readonly TypographyConfig config;
        private readonly Dictionary<TypographyFontRole, TMP_FontAsset> fonts =
            new Dictionary<TypographyFontRole, TMP_FontAsset>();
        private readonly Dictionary<MaterialKey, Material> sharedMaterials =
            new Dictionary<MaterialKey, Material>();
        private readonly Shader sdfShader;
        private bool disposed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPool()
        {
            RuntimeFontPool.Clear();
            runtimeFontGeneration = 0;
        }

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
        public int SharedMaterialCount => sharedMaterials.Count;

        public TypographySystem(TypographyConfig overrideConfig = null)
        {
            config = overrideConfig != null
                ? overrideConfig
                : Resources.Load<TypographyConfig>("Typography/TypographyConfig") ?? TypographyConfig.CreateRuntimeDefault();
            config.EnsureAllPresetsPresent();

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

            // Fallback chain for full Vietnamese & extended Latin coverage
            var displayFallbacks = new List<TMP_FontAsset>();
            if (IsFontAlive(baloo)) displayFallbacks.Add(baloo);
            if (IsFontAlive(nunitoExtraBold)) displayFallbacks.Add(nunitoExtraBold);
            if (IsFontAlive(lilita) && displayFallbacks.Count > 0)
                EnsureFallbacks(lilita, displayFallbacks);

            var bodyFallbacks = new List<TMP_FontAsset>();
            if (IsFontAlive(baloo)) bodyFallbacks.Add(baloo);
            if (IsFontAlive(nunitoBold) && bodyFallbacks.Count > 0) EnsureFallbacks(nunitoBold, bodyFallbacks);
            if (IsFontAlive(nunitoExtraBold) && bodyFallbacks.Count > 0) EnsureFallbacks(nunitoExtraBold, bodyFallbacks);
            if (IsFontAlive(nunitoBlack) && bodyFallbacks.Count > 0) EnsureFallbacks(nunitoBlack, bodyFallbacks);

            fonts[TypographyFontRole.LilitaOne] = FirstAlive(lilita, baloo, nunitoBlack);
            fonts[TypographyFontRole.NunitoBold] = FirstAlive(nunitoBold, nunitoExtraBold, baloo);
            fonts[TypographyFontRole.NunitoExtraBold] = FirstAlive(nunitoExtraBold, nunitoBold, baloo);
            fonts[TypographyFontRole.NunitoBlack] = FirstAlive(nunitoBlack, nunitoExtraBold, baloo);
            fonts[TypographyFontRole.Baloo2ExtraBold] = FirstAlive(baloo, nunitoExtraBold, lilita);

            // Deduplicate before registering into TMP MaterialReferenceManager.
            var registered = new HashSet<TMP_FontAsset>();
            foreach (var f in fonts.Values)
            {
                if (IsFontAlive(f) && registered.Add(f))
                    RegisterFontInManager(f);
            }
        }

        private static bool IsFontAlive(TMP_FontAsset fontAsset)
        {
            return fontAsset != null && fontAsset.material != null && fontAsset.material.shader != null;
        }

        private static TMP_FontAsset FirstAlive(params TMP_FontAsset[] candidates)
        {
            foreach (var c in candidates)
                if (IsFontAlive(c)) return c;
            return TMP_Settings.defaultFontAsset;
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

        private static void RegisterFontInManager(TMP_FontAsset fontAsset)
        {
            if (!IsFontAlive(fontAsset)) return;
            EnsureUniqueHashCodes(fontAsset);

            bool hasFontSlot = MaterialReferenceManager.TryGetFontAsset(fontAsset.hashCode, out var existingFont);
            bool hasMatSlot = MaterialReferenceManager.TryGetMaterial(fontAsset.materialHashCode, out var existingMat);

            // Already registered and pointing to the exact live font & material.
            if (hasFontSlot && existingFont == fontAsset && (!hasMatSlot || existingMat == fontAsset.material))
                return;

            // If either slot is held by a destroyed or different asset (e.g., Domain Reload OFF after external unload),
            // assign a fresh runtime generation name so MaterialReferenceManager resolves to the live asset.
            if (hasFontSlot || hasMatSlot)
            {
                string baseName = fontAsset.name;
                int guard = 0;
                do
                {
                    runtimeFontGeneration++;
                    guard++;
                    fontAsset.name = $"{baseName}_r{runtimeFontGeneration}";
                    fontAsset.material.name = fontAsset.name + " Material";
                    EnsureUniqueHashCodes(fontAsset);
                    hasFontSlot = MaterialReferenceManager.TryGetFontAsset(fontAsset.hashCode, out _);
                    hasMatSlot = MaterialReferenceManager.TryGetMaterial(fontAsset.materialHashCode, out _);
                } while ((hasFontSlot || hasMatSlot) && guard < 32);
            }

            if (!MaterialReferenceManager.TryGetFontAsset(fontAsset.hashCode, out _) &&
                !MaterialReferenceManager.TryGetMaterial(fontAsset.materialHashCode, out _))
            {
                MaterialReferenceManager.AddFontAsset(fontAsset);
            }
        }

        private TMP_FontAsset ResolveFont(TMP_FontAsset assigned, string bakedResourcePath, string ttfResourcePath)
        {
            if (IsFontAlive(assigned)) return assigned;

            var baked = Resources.Load<TMP_FontAsset>(bakedResourcePath);
            if (IsFontAlive(baked)) return baked;

            if (RuntimeFontPool.TryGetValue(ttfResourcePath, out var pooled) && IsFontAlive(pooled))
                return pooled;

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
                sdf.hideFlags = HideFlags.DontSave;
                sdf.name = ttf.name + " SDF (Runtime)";
                if (sdf.material != null)
                {
                    sdf.material.hideFlags = HideFlags.DontSave;
                    if (sdfShader != null) sdf.material.shader = sdfShader;
                    sdf.material.name = sdf.name + " Material";
                }
                if (sdf.atlasTexture != null)
                    sdf.atlasTexture.hideFlags = HideFlags.DontSave;
                EnsureUniqueHashCodes(sdf);
                RuntimeFontPool[ttfResourcePath] = sdf;
            }
            return IsFontAlive(sdf) ? sdf : TMP_Settings.defaultFontAsset;
        }

        private static void EnsureFallbacks(TMP_FontAsset font, List<TMP_FontAsset> fallbacks)
        {
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            font.fallbackFontAssetTable.RemoveAll(f => f == null);
            foreach (var fb in fallbacks)
            {
                if (IsFontAlive(fb) && fb != font && !font.fallbackFontAssetTable.Contains(fb))
                    font.fallbackFontAssetTable.Add(fb);
            }
        }

        public TMP_FontAsset GetFont(TypographyFontRole role)
        {
            if (fonts.TryGetValue(role, out var f) && IsFontAlive(f)) return f;
            return TMP_Settings.defaultFontAsset;
        }

        /// <summary>
        /// Returns Baloo 2 ExtraBold for Vietnamese/extended-Latin display text when Lilita One
        /// lacks native glyphs, keeping weight, baseline, stroke, and shadow 100% uniform within a headline.
        /// </summary>
        public TMP_FontAsset ResolveFontForContent(TypographyStyle style, string content)
        {
            var baseFont = IsFontAlive(style.fontAssetOverride)
                ? style.fontAssetOverride
                : GetFont(style.fontRole);

            if (style.fontRole == TypographyFontRole.LilitaOne &&
                !string.IsNullOrEmpty(content) &&
                RequiresVietnameseDisplayFont(baseFont, content))
            {
                var localized = GetFont(TypographyFontRole.Baloo2ExtraBold);
                if (IsFontAlive(localized)) return localized;
            }
            return baseFont;
        }

        public static bool RequiresVietnameseDisplayFont(TMP_FontAsset primaryFont, string content)
        {
            if (string.IsNullOrEmpty(content)) return false;
            bool inTag = false;
            for (int i = 0; i < content.Length; i++)
            {
                char ch = content[i];
                if (ch == '<') { inTag = true; continue; }
                if (ch == '>') { inTag = false; continue; }
                if (inTag || ch <= 0x00FF) continue;
                // Any non-Latin-1 character (Vietnamese diacritics: Ă, Đ, Ơ, Ư, Ế, Ộ, …) outside Lilita One's native glyphs.
                if (ch == '…' || ch == '–' || ch == '—' || ch == '·' || ch == '×') continue;
                if (primaryFont == null || !primaryFont.HasCharacter(ch, false, false))
                    return true;
            }
            return false;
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
            Apply(tmp, presetId, outlineOverride, colorOverride, alignmentOverride, maxSizeOverride, autoSizeOverride,
                contentHint: content);
            if (!string.IsNullOrEmpty(content))
                SetText(tmp, content, presetId);
            return tmp;
        }

        public void SetText(TMP_Text text, string content, TypographyPresetId presetId)
        {
            if (text == null) return;
            var style = config.Get(presetId);
            string formatted = style.uppercase && !string.IsNullOrEmpty(content)
                ? content.ToUpperInvariant()
                : (content ?? "");
            // If a display label switches to Vietnamese/extended Latin, switch the whole label cleanly to Baloo 2 ExtraBold
            // while preserving the exact same preset outline/shadow/gradient material.
            if (style.fontRole == TypographyFontRole.LilitaOne)
            {
                var desired = ResolveFontForContent(style, formatted);
                if (IsFontAlive(desired) && text.font != desired)
                {
                    text.font = desired;
                    var mat = GetSharedMaterial(desired, style.useOutline, style.outlineColor, style.outlineWidth,
                        style.faceDilate, style.outlineSoftness, style.useShadow, style.shadowColor,
                        style.shadowOffset, style.shadowDilate, style.shadowSoftness);
                    if (mat != null) text.fontSharedMaterial = mat;
                }
            }
            text.text = formatted;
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
            FontStyles? fontStyleOverride = null,
            float? outlineWidthOverride = null,
            float? faceDilateOverride = null,
            Vector2? shadowOffsetOverride = null,
            string contentHint = null)
        {
            if (text == null) return;
            var style = config.Get(presetId);
            string probe = contentHint ?? text.text;
            var font = ResolveFontForContent(style, probe);
            if (IsFontAlive(font)) text.font = font;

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

            // Guard against silent no-op overrides (Section 4 Issue C):
            // Passing an outlineOverride color or useOutlineOverride = true ALWAYS produces a visible stroke.
            bool useOutline = useOutlineOverride ?? (style.useOutline || outlineOverride.HasValue || (outlineWidthOverride.HasValue && outlineWidthOverride.Value > 0f));
            float outlineW = outlineWidthOverride ?? style.outlineWidth;
            float faceDilate = faceDilateOverride ?? style.faceDilate;
            if (useOutline && outlineW <= 0f)
            {
                outlineW = DefaultOverrideOutlineWidth;
                if (faceDilate <= 0f) faceDilate = DefaultOverrideFaceDilate;
            }

            bool useShadow = useShadowOverride ?? (style.useShadow || shadowOverride.HasValue || shadowOffsetOverride.HasValue);
            Vector2 shadowOff = shadowOffsetOverride ?? style.shadowOffset;
            if (useShadow && shadowOff == Vector2.zero)
                shadowOff = DefaultOverrideShadowOffset;

            Color outlineCol = outlineOverride ?? style.outlineColor;
            Color shadowCol = shadowOverride ?? style.shadowColor;

            if (IsFontAlive(font))
            {
                var mat = GetSharedMaterial(font, useOutline, outlineCol, outlineW, faceDilate,
                    style.outlineSoftness, useShadow, shadowCol, shadowOff, style.shadowDilate, style.shadowSoftness);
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
                        colorOverride: new Color32(238, 232, 248, 255),
                        shadowOverride: TypographyPalette.ShadowNeutral);
                    break;
            }
        }

        /// <summary>
        /// Deterministic perspective sizing for Level Map node numbers (Section 3):
        /// 1-2 digits (1..99) share the exact same font size at a given node diameter;
        /// 3 digits (100..999) and 4+ digits (1000+) step down cleanly so numbers never touch node rims.
        /// </summary>
        public static void ApplyMapNodeSize(TMP_Text number, int levelNumber, float nodeDiameter)
        {
            if (number == null || nodeDiameter <= 0f) return;
            float ratio = levelNumber >= 1000 ? 0.28f : levelNumber >= 100 ? 0.34f : 0.42f;
            float size = Mathf.Clamp(nodeDiameter * ratio, 14f, 64f);
            number.enableAutoSizing = false;
            number.fontSize = size;
        }

        public void ApplyGoalStatus(TMP_Text countLabel, bool completed)
        {
            if (countLabel == null) return;
            countLabel.color = completed ? TypographyPalette.TextPositive : TypographyPalette.TextDarkBrown;
        }

        public void FormatLoadingStatus(TMP_Text status, int percent)
        {
            if (status == null) return;
            var display = GetFont(TypographyFontRole.LilitaOne);
            if (IsFontAlive(display) && MaterialReferenceManager.TryGetFontAsset(display.hashCode, out var reg) && reg == display)
                status.text = $"Loading… <font=\"{display.name}\"><size=114%>{percent}%</size></font>";
            else
                status.text = $"Loading… <size=114%>{percent}%</size>";
        }

        public void FormatRivalWarning(TMP_Text label, string message, string highlightToken)
        {
            if (label == null) return;
            if (string.IsNullOrEmpty(highlightToken))
            {
                label.text = message ?? "";
                return;
            }
            var displayRole = RequiresVietnameseDisplayFont(GetFont(TypographyFontRole.LilitaOne), highlightToken)
                ? TypographyFontRole.Baloo2ExtraBold
                : TypographyFontRole.LilitaOne;
            var display = GetFont(displayRole);
            if (IsFontAlive(display) && MaterialReferenceManager.TryGetFontAsset(display.hashCode, out var reg) && reg == display)
                label.text = $"{message} <font=\"{display.name}\"><size=114%><color=#C8232C>{highlightToken}</color></size></font>";
            else
                label.text = $"{message} <size=114%><color=#C8232C>{highlightToken}</color></size>";
        }

        private Material GetSharedMaterial(
            TMP_FontAsset font,
            bool useOutline, Color outlineCol, float outlineW, float faceDilate, float outlineSoft,
            bool useShadow, Color shadowCol, Vector2 shadowOff, float shadowDilate, float shadowSoft)
        {
            if (disposed || !IsFontAlive(font)) return null;
            var key = new MaterialKey(font, useOutline, outlineCol, outlineW, faceDilate, outlineSoft,
                useShadow, shadowCol, shadowOff, shadowDilate, shadowSoft);
            if (sharedMaterials.TryGetValue(key, out var cached) && cached != null && cached.shader != null)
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
            if (disposed) return;
            disposed = true;
            foreach (var kv in sharedMaterials)
            {
                if (kv.Value != null && (kv.Value.hideFlags & HideFlags.DontSave) != 0)
                    UnityEngine.Object.Destroy(kv.Value);
            }
            sharedMaterials.Clear();
            // Pooled runtime TMP_FontAssets stay alive in RuntimeFontPool (at most 5 assets, HideFlags.DontSave)
            // so MaterialReferenceManager never retains destroyed references across Play Mode restarts (Domain Reload OFF)
            // or coexisting TypographyShowcase / MobilePrototype instances.
        }
    }
}
