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

        [MenuItem("Supermarket Rush/Typography/Build SDF Font Assets & Config")]
        public static void BuildTypographyAssets()
        {
            EnsureFolder(OutputDir);

            var baloo = BuildFontAsset("Baloo2-ExtraBold");
            var nunitoBold = BuildFontAsset("Nunito-Bold");
            var nunitoExtraBold = BuildFontAsset("Nunito-ExtraBold");
            var nunitoBlack = BuildFontAsset("Nunito-Black");
            var lilita = BuildFontAsset("LilitaOne-Regular");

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
            if (config.presets == null || config.presets.Length == 0)
                config.ResetToDefaults();

            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Supermarket Rush: Built TMP SDF Font Assets and TypographyConfig at " + OutputDir);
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
            Debug.Log("Supermarket Rush: Added TypographyShowcase to scene. Press Play to inspect at 320x568 / 390x844 / 412x915 / 1080x1920 / Tablet.");
        }

        private static TMP_FontAsset BuildFontAsset(string fontName)
        {
            string ttfPath = $"{FontsDir}/{fontName}.ttf";
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogWarning("TypographyTools: Missing font file at " + ttfPath);
                return null;
            }

            string assetPath = $"{OutputDir}/{fontName} SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                TypographySystem.SdfSamplingPointSize,
                TypographySystem.SdfAtlasPadding,
                GlyphRenderMode.SDFAA,
                TypographySystem.SdfAtlasSize,
                TypographySystem.SdfAtlasSize,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null) return null;
            fontAsset.name = fontName + " SDF";

            var sdfShader = Shader.Find("TextMeshPro/Distance Field") ?? Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (fontAsset.material != null && sdfShader != null)
                fontAsset.material.shader = sdfShader;

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = fontName + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontName + " SDF Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                fontAsset.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(fontAsset.material.name);
            }
            fontAsset.hashCode = TMP_TextUtilities.GetSimpleHashCode(fontAsset.name);
            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        private static void WireFallbacks(TMP_FontAsset target, params TMP_FontAsset[] fallbacks)
        {
            if (target == null) return;
            if (target.fallbackFontAssetTable == null)
                target.fallbackFontAssetTable = new List<TMP_FontAsset>();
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
