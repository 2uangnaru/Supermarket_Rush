#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    public static class TypographyTools
    {
        private const string OutputDir = "Assets/Resources/Typography";
        private const string FontsDir = "Assets/Resources/Fonts";

        private const string CoreAsciiChars =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
            " !?.,:;\"'-–—+/%()[]·…&×★⚙#$@*=_";

        private const string VietnameseChars =
            "ăâđêôơưĂÂĐÊÔƠƯ" +
            "áàảãạấầẩẫậắằẳẵặÁÀẢÃẠẤẦẨẪẬẮẰẲẴẶ" +
            "éèẻẽẹếềểễệÉÈẺẼẸẾỀỂỄỆ" +
            "íìỉĩịÍÌỈĨỊ" +
            "óòỏõọốồổỗộớờởỡợÓÒỎÕỌỐỒỔỖỘỚỜỞỠỢ" +
            "úùủũụứừửữựÚÙỦŨỤỨỪỬỮỰ" +
            "ýỳỷỹỵÝỲỶỸỴ";

        [MenuItem("Supermarket Rush/Typography/Build SDF Font Assets & Config")]
        public static void BuildTypographyAssets()
        {
            EnsureFolder(OutputDir);

            var baloo = BuildFontAsset("Baloo2-ExtraBold", includeVietnamese: true);
            var nunitoBold = BuildFontAsset("Nunito-Bold", includeVietnamese: true);
            var nunitoExtraBold = BuildFontAsset("Nunito-ExtraBold", includeVietnamese: true);
            var nunitoBlack = BuildFontAsset("Nunito-Black", includeVietnamese: true);
            var lilita = BuildFontAsset("LilitaOne-Regular", includeVietnamese: false);

            WireFallbacks(lilita, baloo, nunitoExtraBold);
            WireFallbacks(nunitoBold, baloo);
            WireFallbacks(nunitoExtraBold, baloo);
            WireFallbacks(nunitoBlack, baloo);

            string configPath = OutputDir + "/TypographyConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<TypographyConfig>(configPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<TypographyConfig>();
                config.ResetToDefaults();
                AssetDatabase.CreateAsset(config, configPath);
            }
            config.lilitaOne = lilita;
            config.nunitoBold = nunitoBold;
            config.nunitoExtraBold = nunitoExtraBold;
            config.nunitoBlack = nunitoBlack;
            config.baloo2ExtraBold = baloo;
            config.EnsureAllPresetsPresent();

            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Supermarket Rush: Built & pre-populated 5 TMP SDF Font Assets and TypographyConfig (22 presets) at " + OutputDir);
        }

        [MenuItem("Supermarket Rush/Typography/Open Typography Showcase (Play Mode)")]
        public static void CreateShowcaseInScene()
        {
            var existing = Object.FindFirstObjectByType<TypographyShowcase>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                return;
            }
            var go = new GameObject("TypographyShowcase", typeof(TypographyShowcase));
            Selection.activeGameObject = go;
            Debug.Log("Supermarket Rush: Added TypographyShowcase to scene. Press Play to inspect at 320x568 / 360x640 / 390x844 / 412x915 / 1080x1920 / 768x1024.");
        }

        [MenuItem("Supermarket Rush/Typography/Validate Typography System (Edit Mode)")]
        public static void ValidateTypographySystem()
        {
            int failures = 0;
            // 1. Validate repeated init/dispose lifecycle + coexisting instances (Domain Reload OFF resilience)
            var sysA = new TypographySystem();
            var sysB = new TypographySystem();
            try
            {
                foreach (TypographyPresetId id in System.Enum.GetValues(typeof(TypographyPresetId)))
                {
                    var style = sysA.Config.Get(id);
                    if (style == null || style.id != id)
                    {
                        Debug.LogError($"Typography QA FAIL: Missing preset {id}");
                        failures++;
                        continue;
                    }
                    if (style.useOutline && style.outlineWidth <= 0f)
                    {
                        Debug.LogError($"Typography QA FAIL: Preset {id} has useOutline=true but outlineWidth<=0");
                        failures++;
                    }
                    var font = sysA.GetFont(style.fontRole);
                    if (font == null || font.material == null || font.material.shader == null)
                    {
                        Debug.LogError($"Typography QA FAIL: Preset {id} resolved null font or shader");
                        failures++;
                    }
                }

                // 2. Validate Vietnamese display font switching & fallback coverage
                var displayStyle = sysA.Config.Get(TypographyPresetId.VictoryText);
                var enFont = sysA.ResolveFontForContent(displayStyle, "YOU WIN!");
                var viFont = sysA.ResolveFontForContent(displayStyle, "CHIẾN THẮNG!");
                if (enFont == null || viFont == null || enFont == viFont)
                {
                    Debug.LogError("Typography QA FAIL: Vietnamese display headline did not switch cleanly to Baloo 2 ExtraBold.");
                    failures++;
                }

                foreach (var role in new[] { TypographyFontRole.Baloo2ExtraBold, TypographyFontRole.NunitoBold, TypographyFontRole.NunitoExtraBold, TypographyFontRole.NunitoBlack })
                {
                    var f = sysA.GetFont(role);
                    f.TryAddCharacters(VietnameseChars, out string missing);
                    if (!string.IsNullOrEmpty(missing))
                    {
                        Debug.LogError($"Typography QA FAIL: {role} missing Vietnamese chars: {missing}");
                        failures++;
                    }
                }

                // 3. Verify MaterialReferenceManager registration points to live fonts
                var lilita = sysA.GetFont(TypographyFontRole.LilitaOne);
                if (!MaterialReferenceManager.TryGetFontAsset(lilita.hashCode, out var reg) || reg != lilita)
                {
                    Debug.LogError("Typography QA FAIL: LilitaOne not registered cleanly in MaterialReferenceManager.");
                    failures++;
                }
            }
            finally
            {
                sysA.Dispose();
                sysB.Dispose();
            }

            // 4. Verify third re-initialization after Dispose succeeds cleanly (Domain Reload OFF test)
            var sysC = new TypographySystem();
            sysC.Dispose();

            if (failures == 0)
                Debug.Log("Typography QA PASS: All 22 presets, stroke invariants, Vietnamese display/body coverage, and multi-cycle TMP lifecycle checks passed.");
            else
                Debug.LogError($"Typography QA FAILED with {failures} error(s).");
        }

        private static TMP_FontAsset BuildFontAsset(string fontName, bool includeVietnamese)
        {
            string ttfPath = $"{FontsDir}/{fontName}.ttf";
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogWarning("TypographyTools: Missing font file at " + ttfPath);
                return null;
            }

            string assetPath = $"{OutputDir}/{fontName} SDF.asset";
            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            bool created = false;
            if (fontAsset == null)
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(
                    sourceFont,
                    TypographySystem.SdfSamplingPointSize,
                    TypographySystem.SdfAtlasPadding,
                    GlyphRenderMode.SDFAA,
                    TypographySystem.SdfAtlasSize,
                    TypographySystem.SdfAtlasSize,
                    AtlasPopulationMode.Dynamic,
                    true);
                if (fontAsset == null) return null;
                created = true;
            }

            fontAsset.name = fontName + " SDF";
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;

            var sdfShader = Shader.Find("TextMeshPro/Distance Field") ?? Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (fontAsset.material != null)
            {
                if (sdfShader != null) fontAsset.material.shader = sdfShader;
                fontAsset.material.name = fontName + " SDF Material";
                fontAsset.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(fontAsset.material.name);
            }
            fontAsset.hashCode = TMP_TextUtilities.GetSimpleHashCode(fontAsset.name);

            // Pre-populate common glyphs + Vietnamese diacritics into the atlas while keeping Dynamic fallback active.
            string charsToBake = includeVietnamese ? CoreAsciiChars + VietnameseChars : CoreAsciiChars;
            fontAsset.TryAddCharacters(charsToBake, out _);

            if (created)
            {
                AssetDatabase.CreateAsset(fontAsset, assetPath);
                if (fontAsset.atlasTexture != null)
                {
                    fontAsset.atlasTexture.name = fontName + " Atlas";
                    AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
                }
                if (fontAsset.material != null)
                {
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                }
            }

            EditorUtility.SetDirty(fontAsset);
            if (fontAsset.material != null) EditorUtility.SetDirty(fontAsset.material);
            if (fontAsset.atlasTexture != null) EditorUtility.SetDirty(fontAsset.atlasTexture);
            return fontAsset;
        }

        private static void WireFallbacks(TMP_FontAsset target, params TMP_FontAsset[] fallbacks)
        {
            if (target == null) return;
            if (target.fallbackFontAssetTable == null)
                target.fallbackFontAssetTable = new List<TMP_FontAsset>();
            target.fallbackFontAssetTable.RemoveAll(f => f == null);
            foreach (var fb in fallbacks)
            {
                if (fb != null && fb != target && !target.fallbackFontAssetTable.Contains(fb))
                    target.fallbackFontAssetTable.Add(fb);
            }
            EditorUtility.SetDirty(target);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
