using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        private const int SaleTagFirstDisplayLevel = 4;
        // Measured white-body V bounds of T2 FLASH_SALE_MASK.png (316x447: y=90..423 => Unity bottom-up V=0.0537..0.7987)
        private const float SaleMaskBottomV = 0.0537f;
        private const float SaleMaskTopV = 0.7987f;
        private const float SaleChargeDuration = 0.30f;
        private const float SaleSwellIntactDuration = 0.30f;
        private const float SaleSwellShatterDuration = 0.32f;
        private const float SaleExplosionBeatDuration = 0.04f;
        private const float SaleColumnBeamDuration = 0.24f;
        private const float SaleColumnBeamStagger = 0.030f;
        private static readonly Color SaleExhaustedTint = new Color32(150, 148, 158, 255);
        private static readonly Color SaleUnchargedCountColor = new Color32(232, 230, 240, 255);
        private static readonly Color SaleUnchargedOutlineColor = new Color32(76, 74, 90, 255);
        private static readonly Color SaleUnchargedShadowColor = new Color32(44, 42, 54, 150);
        private static readonly Color SaleInactiveCountColor = new Color32(168, 165, 176, 255);
        private static readonly Color SaleInactiveOutlineColor = new Color32(82, 79, 92, 255);
        private static readonly Color SaleInactiveShadowColor = new Color32(52, 50, 60, 140);

        private static Sprite cachedSaleRingSprite;
        private static Sprite cachedSaleShardSprite;
        private static Sprite cachedSaleOrbSprite;
        private static Sprite cachedSaleStarSprite;
        private static Sprite cachedSaleGlowSprite;
        private static Sprite cachedSaleBoxSprite;
        private static Sprite cachedSaleCrackStage1Sprite;
        private static Sprite cachedSaleCrackStage2Sprite;
        private static Sprite cachedSaleCrackGlowStage1Sprite;
        private static Sprite cachedSaleCrackGlowStage2Sprite;

        private RectTransform saleTagRoot, saleTagBody, saleTagFillEdge;
        private Image saleTagGlow, saleTagGray, saleTagGold, saleTagCrackOverlay, saleTagCrackGlow, saleTagFlashOverlay, saleTagCountGoldMask;
        private SaleLiquidWaveGraphic saleLiquidFill;
        private SaleLiquidOverlayGraphic saleLiquidOverlay;
        private TMP_Text saleTagCount, saleTagCountGold;
        private bool? saleTagCountInactive;
        private bool? saleTagBrokenVisual;
        private int saleTagDamageStage = -1;
        private Image saleTrailImg, saleBoardFlashImg;
        private readonly List<Image> saleSparkles = new List<Image>();
        private readonly List<Image> saleRefillStreaks = new List<Image>();
        private readonly List<GameObject> activeSaleBurstObjects = new List<GameObject>();
        private readonly List<Coroutine> saleBurstCoroutines = new List<Coroutine>();
        private Coroutine saleChargeCoroutine, saleImpactCoroutine, saleSwayCoroutine;
        private float displayedSaleFill;
        private float saleWaveSlosh;
        private int saleWaveStartTurn;
        private float pendingSaleResonanceProgress = -1f;
        private bool saleBurstActive;
        private bool salePopBadgeActive;

        private void BuildSaleTag(RectTransform headerPanel)
        {
            // Hanging price tag right of Shopping List, cleanly below Settings (~66-74px wide on 390x844)
            var box = GameplayHudLayout.SaleTagBox;
            saleTagRoot = Panel(headerPanel, VisualIds.SaleTracker, Color.clear, false);
            Stretch(saleTagRoot, box.X0, box.Y0, box.X1, box.Y1);
            VisualSlot.Mark(saleTagRoot, VisualIds.SaleTracker);

            // Tight, clean golden halo behind tag (never bleeds into Settings or Shopping List)
            saleTagGlow = SpriteSlot(saleTagRoot, VisualIds.VfxSaleBurst, -.24f, -.16f, 1.24f, 1.12f);
            saleTagGlow.sprite = GetSaleGlowSprite();
            saleTagGlow.preserveAspect = true;
            saleTagGlow.color = new Color(1f, 0.86f, 0.22f, 0f);
            saleTagGlow.enabled = false;

            // Aspect-locked frame matching 316x447 (0.7069); child saleTagBody is free from AspectRatioFitter
            // so anchoredPosition pressure shake, mega-swell scale, and top-pin pendulum sway all animate unblocked!
            var aspectBox = Panel(saleTagRoot, "SaleTagAspect", Color.clear, false);
            Stretch(aspectBox, 0f, 0f, 1f, 1f);
            var fitter = aspectBox.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = GameplayHudLayout.SaleTagAspect;

            saleTagBody = Panel(aspectBox, "SaleTagMotion", Color.clear, false);
            saleTagBody.pivot = new Vector2(0.5f, 0.78f);
            Stretch(saleTagBody, 0f, 0f, 1f, 1f);

            // Layer 1: Gray base body (swaps to FLASH_SALE_BODY_BROKEN Kiểu 2 when last wave shatters)
            saleTagGray = Panel(saleTagBody, VisualIds.SaleBodyGray, new Color32(190, 190, 198, 255)).GetComponent<Image>();
            Stretch(saleTagGray.rectTransform, 0f, 0f, 1f, 1f);
            VisualSlot.Mark(saleTagGray, VisualIds.SaleBodyGray);
            VisualSlot.Skin(saleTagGray, VisualIds.SaleBodyGray, saleTagGray.color);
            saleTagGray.preserveAspect = false;
            saleTagBrokenVisual = false;

            // Layer 2: Gold energy fill — real animated wavy liquid mesh sampling FLASH_SALE_BODY_GOLD.png directly!
            saleTagGold = Panel(saleTagBody, VisualIds.SaleBodyGold, Gold).GetComponent<Image>();
            Stretch(saleTagGold.rectTransform, 0f, 0f, 1f, 1f);
            VisualSlot.Mark(saleTagGold, VisualIds.SaleBodyGold);
            VisualSlot.Skin(saleTagGold, VisualIds.SaleBodyGold, Gold);
            saleTagGold.type = Image.Type.Filled;
            saleTagGold.fillMethod = Image.FillMethod.Vertical;
            saleTagGold.fillOrigin = (int)Image.OriginVertical.Bottom;
            saleTagGold.fillAmount = 0f;

            var liquidFillRect = Panel(saleTagBody, "SaleLiquidWaveFill", Color.clear, false);
            Stretch(liquidFillRect, 0f, 0f, 1f, 1f);
            liquidFillRect.gameObject.AddComponent<CanvasRenderer>();
            saleLiquidFill = liquidFillRect.gameObject.AddComponent<SaleLiquidWaveGraphic>();
            saleLiquidFill.color = Color.white;
            saleLiquidFill.raycastTarget = false;
            saleLiquidFill.SetSprite(saleTagGold.sprite);
            if (saleTagGold.sprite != null) saleTagGold.enabled = false; // SaleLiquidWaveGraphic renders the exact gold sprite with real sinusoidal waves!

            // Layer 3: Silhouette-masked back slosh wave, glossy wavy foam crest, diagonal shimmer, rising bubbles & pressure flash
            var maskRect = Panel(saleTagBody, VisualIds.SaleMask, Color.white);
            Stretch(maskRect, 0f, 0f, 1f, 1f);
            var maskImg = maskRect.GetComponent<Image>();
            VisualSlot.Mark(maskImg, VisualIds.SaleMask);
            VisualSlot.Skin(maskImg, VisualIds.SaleMask, Color.white);
            var mask = maskRect.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var liquidFxRect = Panel(maskRect, VisualIds.SaleFillEdge, Color.clear, false);
            Stretch(liquidFxRect, 0f, 0f, 1f, 1f);
            VisualSlot.Mark(liquidFxRect, VisualIds.SaleFillEdge);
            liquidFxRect.gameObject.AddComponent<CanvasRenderer>();
            saleLiquidOverlay = liquidFxRect.gameObject.AddComponent<SaleLiquidOverlayGraphic>();
            saleLiquidOverlay.color = Color.white;
            saleLiquidOverlay.raycastTarget = false;
            saleTagFillEdge = liquidFxRect;

            // Progressive realistic beveled fractures matching FLASH_SALE_BODY_BROKEN.png (Stage 1 light crack / Stage 2 deep crack)
            var crackRect = Panel(maskRect, "SaleTagCrackOverlay", Color.white);
            Stretch(crackRect, 0f, 0f, 1f, 1f);
            saleTagCrackOverlay = crackRect.GetComponent<Image>();
            saleTagCrackOverlay.preserveAspect = false;
            saleTagCrackOverlay.raycastTarget = false;
            saleTagCrackOverlay.enabled = false;

            // Golden molten glow shining through the fractures strictly below the rising liquid waterline
            var crackGlowRect = Panel(maskRect, "SaleTagCrackGlow", new Color(1f, 0.94f, 0.56f, 0.92f));
            Stretch(crackGlowRect, 0f, 0f, 1f, 1f);
            saleTagCrackGlow = crackGlowRect.GetComponent<Image>();
            saleTagCrackGlow.preserveAspect = false;
            saleTagCrackGlow.raycastTarget = false;
            saleTagCrackGlow.type = Image.Type.Filled;
            saleTagCrackGlow.fillMethod = Image.FillMethod.Vertical;
            saleTagCrackGlow.fillOrigin = (int)Image.OriginVertical.Bottom;
            saleTagCrackGlow.fillAmount = 0f;
            saleTagCrackGlow.enabled = false;

            var flashRect = Panel(maskRect, "SaleTagFlashOverlay", new Color(1f, 0.98f, 0.86f, 0f));
            Stretch(flashRect, 0f, 0f, 1f, 1f);
            saleTagFlashOverlay = flashRect.GetComponent<Image>();
            saleTagFlashOverlay.enabled = false;

            // Layer 4A: Monochrome gray base count ("2", "1", "0") centered in lower body — calm & readable at 0% energy
            saleTagCount = Label(saleTagBody, "SaleTagCount", TypographyPresetId.GameplayCounter, "0",
                outline: SaleUnchargedOutlineColor);
            saleTagCountInactive = null;
            ApplySaleCountStyle(inactive: false);
            Stretch(saleTagCount.rectTransform, .12f, .07f, .88f, .42f);

            // Layer 4B: Vivid red-outlined count clipped bottom-to-top in lockstep with saleTagGold fillAmount
            var countMaskRect = Panel(saleTagBody, "SaleTagCountGoldMask", Color.white);
            Stretch(countMaskRect, 0f, 0f, 1f, 1f);
            saleTagCountGoldMask = countMaskRect.GetComponent<Image>();
            VisualSlot.Skin(saleTagCountGoldMask, VisualIds.SaleMask, Color.white);
            saleTagCountGoldMask.type = Image.Type.Filled;
            saleTagCountGoldMask.fillMethod = Image.FillMethod.Vertical;
            saleTagCountGoldMask.fillOrigin = (int)Image.OriginVertical.Bottom;
            saleTagCountGoldMask.fillAmount = 0f;
            var countMask = countMaskRect.gameObject.AddComponent<Mask>();
            countMask.showMaskGraphic = false;

            saleTagCountGold = Label(countMaskRect, "SaleTagCountGold", TypographyPresetId.GameplayCounter, "0",
                outline: TypographyPalette.OutlineRed);
            typography.Apply(saleTagCountGold, TypographyPresetId.GameplayCounter,
                outlineOverride: TypographyPalette.OutlineRed,
                colorOverride: TypographyPalette.TextWhite,
                shadowOverride: TypographyPalette.ShadowRed,
                outlineWidthOverride: 0.21f,
                faceDilateOverride: 0.06f,
                maxSizeOverride: 62f);
            saleTagCountGold.maskable = true;
            Stretch(saleTagCountGold.rectTransform, .12f, .07f, .88f, .42f);
            saleTagCountGold.gameObject.SetActive(false);

            saleTagRoot.gameObject.SetActive(false);
        }

        private void ApplySaleBodySprite(bool broken)
        {
            if (saleTagGray == null) return;
            if (saleTagBrokenVisual.HasValue && saleTagBrokenVisual.Value == broken) return;
            saleTagBrokenVisual = broken;
            string slotId = broken && VisualSlot.Find(VisualIds.SaleBodyBroken) != null
                ? VisualIds.SaleBodyBroken
                : VisualIds.SaleBodyGray;
            VisualSlot.Skin(saleTagGray, slotId, new Color32(190, 190, 198, 255));
            saleTagGray.preserveAspect = false;
        }

        private void ApplySaleCountStyle(bool inactive)
        {
            if (saleTagCount == null) return;
            if (saleTagCountInactive.HasValue && saleTagCountInactive.Value == inactive) return;
            saleTagCountInactive = inactive;

            if (inactive)
            {
                typography.Apply(saleTagCount, TypographyPresetId.GameplayCounter,
                    outlineOverride: SaleInactiveOutlineColor,
                    colorOverride: SaleInactiveCountColor,
                    shadowOverride: SaleInactiveShadowColor,
                    outlineWidthOverride: 0.17f,
                    faceDilateOverride: 0.02f,
                    maxSizeOverride: 62f);
            }
            else
            {
                // Calm silver-white base count when uncharged; vivid red-outlined saleTagCountGold reveals over it as energy rises.
                typography.Apply(saleTagCount, TypographyPresetId.GameplayCounter,
                    outlineOverride: SaleUnchargedOutlineColor,
                    colorOverride: SaleUnchargedCountColor,
                    shadowOverride: SaleUnchargedShadowColor,
                    outlineWidthOverride: 0.20f,
                    faceDilateOverride: 0.05f,
                    maxSizeOverride: 62f);
            }
        }

        private void SetSaleCountText(string text)
        {
            if (saleTagCount != null) saleTagCount.text = text;
            if (saleTagCountGold != null) saleTagCountGold.text = text;
        }

        private int ComputeSaleDamageStage(int wavesRemaining)
        {
            if (level == null || !RuleEngine.HasSale(level) || level.saleWaves == null || level.saleWaves.Length == 0)
                return 0;
            int total = level.saleWaves.Length;
            if (wavesRemaining <= 0) return 3; // Final broken Kiểu 2 (FLASH_SALE_BODY_BROKEN)
            int used = Math.Max(0, total - wavesRemaining);
            if (used <= 0) return 0; // Intact
            if (total >= 3 && used >= 2) return 2; // Deep full-width fracture before final shatter
            return 1; // Light right-side fracture
        }

        private void ApplySaleDamageVisual(int wavesRemaining)
        {
            int stage = ComputeSaleDamageStage(wavesRemaining);
            bool broken = stage >= 3;
            ApplySaleBodySprite(broken);

            if (saleTagDamageStage == stage) return;
            saleTagDamageStage = stage;

            if (saleTagCrackOverlay != null)
            {
                if (stage == 1 || stage == 2)
                {
                    saleTagCrackOverlay.sprite = GetSaleCrackSprite(stage);
                    saleTagCrackOverlay.color = Color.white;
                    saleTagCrackOverlay.enabled = true;
                }
                else
                {
                    saleTagCrackOverlay.enabled = false;
                }
            }

            if (saleTagCrackGlow != null)
            {
                if (stage == 1 || stage == 2)
                {
                    saleTagCrackGlow.sprite = GetSaleCrackGlowSprite(stage);
                    saleTagCrackGlow.enabled = displayedSaleFill > 0.05f;
                }
                else
                {
                    saleTagCrackGlow.enabled = false;
                    saleTagCrackGlow.fillAmount = 0f;
                }
            }
        }

        private void ApplySaleWaveReset(int wavesRemaining)
        {
            if (saleTagRoot == null || !saleTagRoot.gameObject.activeSelf) return;
            int clamped = Math.Max(0, wavesRemaining);
            bool exhausted = clamped <= 0;
            bool broken = exhausted && level != null && RuleEngine.HasSale(level);
            SetSaleCountText(clamped.ToString());
            ApplySaleDamageVisual(clamped);
            saleTagGray.color = exhausted ? SaleExhaustedTint : Color.white;
            ApplySaleCountStyle(exhausted);
            if (saleTagGlow != null) saleTagGlow.enabled = false;
            if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = false;
            if (saleTagBody != null)
            {
                saleTagBody.localScale = Vector3.one;
                saleTagBody.anchoredPosition = Vector2.zero;
                if (!broken) saleTagBody.localRotation = Quaternion.identity;
            }
            saleTagRoot.localScale = Vector3.one;
            SetSaleFillVisual(0f);
        }

        private void ResetSaleVfxState(bool clearActiveEffects = true)
        {
            if (saleTrailImg != null) saleTrailImg.enabled = false;
            if (saleBoardFlashImg != null) saleBoardFlashImg.enabled = false;
            foreach (var sp in saleSparkles) if (sp != null) sp.enabled = false;
            foreach (var st in saleRefillStreaks) if (st != null) st.enabled = false;
            if (!clearActiveEffects) return;

            saleBurstActive = false;
            salePopBadgeActive = false;
            pendingSaleResonanceProgress = -1f;
            if (saleBanner != null) saleBanner.gameObject.SetActive(false);
            if (saleChargeCoroutine != null) { StopCoroutine(saleChargeCoroutine); saleChargeCoroutine = null; }
            if (saleImpactCoroutine != null) { StopCoroutine(saleImpactCoroutine); saleImpactCoroutine = null; }
            if (saleSwayCoroutine != null) { StopCoroutine(saleSwayCoroutine); saleSwayCoroutine = null; }
            foreach (var c in saleBurstCoroutines) if (c != null) StopCoroutine(c);
            saleBurstCoroutines.Clear();
            if (saleTagRoot != null) saleTagRoot.localScale = Vector3.one;
            if (saleTagBody != null)
            {
                saleTagBody.localScale = Vector3.one;
                saleTagBody.localRotation = Quaternion.identity;
                saleTagBody.anchoredPosition = Vector2.zero;
            }
            if (saleTagGlow != null) saleTagGlow.enabled = false;
            if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = false;
            foreach (var go in activeSaleBurstObjects) if (go != null) Destroy(go);
            activeSaleBurstObjects.Clear();
        }

        private void SyncSaleWaveStartTurn(bool resetToLevelStart)
        {
            if (level == null || state == null || !RuleEngine.HasSale(level))
            {
                saleWaveStartTurn = 0;
                displayedSaleFill = 0f;
                return;
            }
            if (resetToLevelStart || state.NextSaleWave <= 0)
            {
                saleWaveStartTurn = 0;
                if (resetToLevelStart) displayedSaleFill = 0f;
            }
            else
            {
                int prevIdx = Math.Min(state.NextSaleWave - 1, level.saleWaves.Length - 1);
                saleWaveStartTurn = Math.Min(state.Turn, level.saleWaves[prevIdx].turn);
            }
        }

        private float ComputeSaleChargeProgressFor(State targetState)
        {
            if (level == null || targetState == null || !RuleEngine.HasSale(level)) return 0f;
            int left = RuleEngine.SaleWavesLeft(level, targetState);
            if (left <= 0) return 0f;

            int waveIdx = targetState.NextSaleWave;
            if (waveIdx < 0 || waveIdx >= level.saleWaves.Length) return 0f;
            int targetTurn = level.saleWaves[waveIdx].turn;
            int startTurn = Math.Min(saleWaveStartTurn, targetTurn - 1);
            int span = Math.Max(1, targetTurn - startTurn);
            int done = Mathf.Clamp(targetState.Turn - startTurn, 0, span);
            return Mathf.Clamp01((float)done / span);
        }

        private float ComputeSaleChargeProgress() => ComputeSaleChargeProgressFor(state);

        private bool IsSaleOneMoveAway()
        {
            if (level == null || state == null || !RuleEngine.HasSale(level)) return false;
            int left = RuleEngine.SaleWavesLeft(level, state);
            if (left <= 0) return false;
            int waveIdx = state.NextSaleWave;
            if (waveIdx < 0 || waveIdx >= level.saleWaves.Length) return false;
            return (level.saleWaves[waveIdx].turn - state.Turn) <= 1;
        }

        private void SetSaleFillVisual(float progress, float wavePhase = 0f, float sloshBoost = 0f)
        {
            displayedSaleFill = Mathf.Clamp01(progress);
            if (saleTagGold == null && saleLiquidFill == null) return;

            if (displayedSaleFill <= 0.001f)
            {
                if (saleTagGold != null) saleTagGold.fillAmount = 0f;
                if (saleLiquidFill != null) saleLiquidFill.SetWave(0f, 0f, 0f);
                if (saleLiquidOverlay != null) saleLiquidOverlay.SetWave(0f, 0f, 0f, 0f, false);
                if (saleTagCrackGlow != null) { saleTagCrackGlow.fillAmount = 0f; saleTagCrackGlow.enabled = false; }
                if (saleTagCountGoldMask != null) saleTagCountGoldMask.fillAmount = 0f;
                if (saleTagCountGold != null) saleTagCountGold.gameObject.SetActive(false);
                return;
            }

            float v = Mathf.Lerp(SaleMaskBottomV, SaleMaskTopV, displayedSaleFill);
            float fillV = displayedSaleFill >= 0.999f ? 1f : v;
            if (saleTagGold != null && saleTagGold.enabled) saleTagGold.fillAmount = fillV;

            bool animateWave = !feel.reducedMotion && displayedSaleFill > 0.02f && displayedSaleFill < 0.992f;
            float waveAmp = animateWave ? (0.015f + Mathf.Clamp01(sloshBoost) * 0.016f) : 0f;
            float phase = animateWave ? wavePhase : 0f;
            if (saleLiquidFill != null) saleLiquidFill.SetWave(fillV, waveAmp, phase);
            if (saleLiquidOverlay != null) saleLiquidOverlay.SetWave(fillV, waveAmp, phase, Time.unscaledTime, animateWave);

            if (saleTagCrackGlow != null)
            {
                bool showCrackGlow = (saleTagDamageStage == 1 || saleTagDamageStage == 2) && displayedSaleFill > 0.05f;
                saleTagCrackGlow.enabled = showCrackGlow;
                if (showCrackGlow)
                {
                    saleTagCrackGlow.fillAmount = fillV;
                    float glowA = Mathf.Lerp(0.45f, saleTagDamageStage >= 2 ? 0.98f : 0.80f, displayedSaleFill);
                    saleTagCrackGlow.color = new Color(1f, 0.95f, 0.62f, glowA);
                }
            }

            if (saleTagCountGoldMask != null) saleTagCountGoldMask.fillAmount = fillV;
            if (saleTagCountGold != null && !saleTagCountGold.gameObject.activeSelf)
                saleTagCountGold.gameObject.SetActive(true);
        }

        // Living golden liquid wave + moving diagonal shimmer + rising bubbles + warm aura while partially charged.
        // Completely static at 0%, exhausted/broken, or when Reduced Motion is enabled.
        private void TickSaleTagIdle()
        {
            if (saleTagRoot == null || !saleTagRoot.gameObject.activeSelf) return;

            if (saleWaveSlosh > 0f)
                saleWaveSlosh = Mathf.Max(0f, saleWaveSlosh - Time.unscaledDeltaTime * 1.15f);

            bool hasLiquid = screen == "game" && modal == null && loadingView == null &&
                !feel.reducedMotion && !saleBurstActive &&
                displayedSaleFill > 0.02f && displayedSaleFill < 0.992f &&
                level != null && state != null && RuleEngine.HasSale(level) && RuleEngine.SaleWavesLeft(level, state) > 0;

            if (hasLiquid && saleChargeCoroutine == null)
            {
                // Keep the liquid surface & shimmer alive smoothly at all times (calm 3.2 rad/s rolling swell!)
                SetSaleFillVisual(displayedSaleFill, Time.unscaledTime * 3.2f, saleWaveSlosh);
            }

            bool activeIdle = hasLiquid && !busy && saleImpactCoroutine == null && saleChargeCoroutine == null;
            if (!activeIdle)
            {
                if (!saleBurstActive && saleImpactCoroutine == null && saleChargeCoroutine == null && saleTagGlow != null && saleTagGlow.enabled)
                    saleTagGlow.enabled = false;
                if (!saleBurstActive && saleImpactCoroutine == null && saleSwayCoroutine == null && saleTagBody != null)
                {
                    if (saleTagBody.localScale != Vector3.one) saleTagBody.localScale = Vector3.one;
                    if (saleTagBody.localRotation != Quaternion.identity) saleTagBody.localRotation = Quaternion.identity;
                }
                return;
            }

            bool readyNextMove = IsSaleOneMoveAway();
            float now = Time.unscaledTime;
            float speed = readyNextMove ? 3.0f : 2.2f;
            float wave = 0.5f + 0.5f * Mathf.Sin(now * speed);

            // Warm golden aura behind tag (matches the HTML demo: steady upright tag, glowing & breathing gently!)
            if (saleTagGlow != null)
            {
                saleTagGlow.enabled = true;
                float minA = readyNextMove ? 0.42f : 0.24f;
                float maxA = readyNextMove ? 0.78f : 0.48f;
                saleTagGlow.color = new Color(1f, 0.85f, 0.22f, Mathf.Lerp(minA, maxA, wave));
            }

            if (saleTagBody != null && saleSwayCoroutine == null)
            {
                float breathAmp = readyNextMove ? 0.032f : 0.016f;
                saleTagBody.localScale = Vector3.one * (1f + breathAmp * wave);
                saleTagBody.localRotation = Quaternion.identity; // Stay upright & calm — let the liquid inside move!
            }
        }

        private void UpdateSaleRowLayout()
        {
            if (goals == null || header == null) return;
            int displayLevel = levelIndex + 1;
            bool showSaleTag = level != null && state != null && displayLevel >= SaleTagFirstDisplayLevel;
            UpdateSaleRowLayout(showSaleTag);
        }

        private void UpdateSaleRowLayout(bool showSaleTag)
        {
            if (goals == null) return;
            if (!showSaleTag)
            {
                var centered = GameplayHudLayout.ShoppingListCenteredBox;
                Stretch(goals, centered.X0, centered.Y0, centered.X1, centered.Y1);
                return;
            }
            float hw = header != null ? header.rect.width : 0f;
            float hh = header != null ? header.rect.height : 0f;
            GameplayHudLayout.ComputeSaleRowPair(hw, hh, out var shopBox, out var saleBox);
            Stretch(goals, shopBox.X0, shopBox.Y0, shopBox.X1, shopBox.Y1);
            if (saleTagRoot != null)
                Stretch(saleTagRoot, saleBox.X0, saleBox.Y0, saleBox.X1, saleBox.Y1);
        }

        private void RenderSaleTracker(bool animateCharge = false)
        {
            if (saleTagRoot == null) return;
            // Progression Display Level (1-based) governs tag visibility; RuleEngine.HasSale governs charging/VFX.
            int displayLevel = levelIndex + 1;
            bool showSaleTag = level != null && state != null && displayLevel >= SaleTagFirstDisplayLevel;
            bool hasSale = level != null && state != null && RuleEngine.HasSale(level);

            UpdateSaleRowLayout(showSaleTag);

            if (!showSaleTag)
            {
                ResetSaleVfxState();
                SetSaleFillVisual(0f);
                saleTagRoot.gameObject.SetActive(false);
                return;
            }

            saleTagRoot.gameObject.SetActive(true);

            int left = hasSale ? RuleEngine.SaleWavesLeft(level, state) : 0;
            bool inactive = !hasSale || left <= 0;

            SetSaleCountText((inactive ? 0 : left).ToString());
            ApplySaleDamageVisual(hasSale ? left : 0);
            saleTagGray.color = inactive ? SaleExhaustedTint : Color.white;
            ApplySaleCountStyle(inactive);

            if (inactive)
            {
                if (saleChargeCoroutine != null) { StopCoroutine(saleChargeCoroutine); saleChargeCoroutine = null; }
                if (saleTagGlow != null) saleTagGlow.enabled = false;
                if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = false;
                if (saleTagBody != null && saleSwayCoroutine == null)
                {
                    saleTagBody.localScale = Vector3.one;
                    saleTagBody.localRotation = Quaternion.identity;
                    saleTagBody.anchoredPosition = Vector2.zero;
                }
                saleTagRoot.localScale = Vector3.one;
                SetSaleFillVisual(0f);
                return;
            }

            float targetProgress = ComputeSaleChargeProgress();
            if (animateCharge && !feel.reducedMotion)
            {
                // If the Match Comet already triggered immediate fill rise to targetProgress, let it finish smoothly!
                if (Mathf.Abs(targetProgress - displayedSaleFill) > 0.008f && saleChargeCoroutine == null)
                    saleChargeCoroutine = StartCoroutine(AnimateSaleCharge(displayedSaleFill, targetProgress, SaleChargeDuration, visualEpoch));
            }
            else
            {
                if (saleChargeCoroutine != null) { StopCoroutine(saleChargeCoroutine); saleChargeCoroutine = null; }
                SetSaleFillVisual(targetProgress);
            }
        }

        // Quiet in-place fill fallback (Reduced Motion)
        private void TriggerSaleChargeQuiet(float targetProgress, int expectedEpoch)
        {
            if (expectedEpoch != visualEpoch || saleTagRoot == null || !saleTagRoot.gameObject.activeSelf) return;
            if (saleBurstActive) return;

            saleWaveSlosh = 0.65f;
            if (saleChargeCoroutine != null) StopCoroutine(saleChargeCoroutine);
            if (targetProgress > displayedSaleFill + 0.004f)
                saleChargeCoroutine = StartCoroutine(AnimateSaleCharge(displayedSaleFill, targetProgress, SaleChargeDuration, expectedEpoch));
        }

        // Cách 2 (Nổ cộng hưởng tại tem): triggered in exact lockstep when Shopping List items land (zero competing flight!)
        private void TriggerSaleChargeResonance(float targetProgress, int expectedEpoch)
        {
            if (expectedEpoch != visualEpoch || saleTagRoot == null || !saleTagRoot.gameObject.activeSelf) return;
            if (saleBurstActive) return;

            saleWaveSlosh = 1f;
            if (saleChargeCoroutine != null) StopCoroutine(saleChargeCoroutine);
            if (targetProgress > displayedSaleFill + 0.004f)
                saleChargeCoroutine = StartCoroutine(AnimateSaleCharge(displayedSaleFill, targetProgress, SaleChargeDuration, expectedEpoch));

            if (saleImpactCoroutine != null) StopCoroutine(saleImpactCoroutine);
            saleImpactCoroutine = StartCoroutine(AnimateSaleImpactFeedback(expectedEpoch));
        }

        // Option A: Solid tapered high-contrast orange-gold ribbon flight (used for off-goal Match -> Tag charge!)
        private IEnumerator AnimateSaleRibbonFlight(Vector3 fromWorld, Vector3 toWorld, float duration,
            bool curveLeft, int expectedEpoch, Action onArrive)
        {
            if (flightLayer == null || duration <= 0f)
            {
                onArrive?.Invoke();
                yield break;
            }

            var ribRect = Panel(flightLayer, "SaleChargeRibbon", Color.clear, false);
            Stretch(ribRect, 0f, 0f, 1f, 1f);
            ribRect.gameObject.AddComponent<CanvasRenderer>();
            var ribbon = ribRect.gameObject.AddComponent<SaleRibbonGraphic>();
            ribbon.raycastTarget = false;
            ribRect.SetAsLastSibling();
            activeSaleBurstObjects.Add(ribRect.gameObject);

            var headRect = Panel(flightLayer, "SaleChargeRibbonHead", Color.white);
            headRect.anchorMin = headRect.anchorMax = headRect.pivot = new Vector2(.5f, .5f);
            var headImg = headRect.GetComponent<Image>();
            headImg.sprite = GetSaleStarSprite();
            headImg.preserveAspect = true;
            headRect.SetAsLastSibling();
            activeSaleBurstObjects.Add(headRect.gameObject);

            Vector2 p0 = flightLayer.InverseTransformPoint(fromWorld);
            Vector2 p2 = flightLayer.InverseTransformPoint(toWorld);
            float bend = layout.CellSize * (curveLeft ? -0.58f : 0.62f);
            Vector2 p1 = new Vector2((p0.x + p2.x) * 0.5f + bend, (p0.y + p2.y) * 0.5f);

            float maxWidth = Mathf.Max(5.5f, layout.CellSize * 0.11f);
            float rimPad = Mathf.Max(3.2f, layout.CellSize * 0.055f);
            float headSz = layout.CellSize * 0.42f;
            Color32 rimCol = new Color32(234, 88, 12, 240);
            Color32 coreCol = new Color32(255, 253, 240, 255);

            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float ease = p < 0.5f ? 2f * p * p : 1f - Mathf.Pow(-2f * p + 2f, 2f) * 0.5f;
                float fade = Mathf.Clamp01(Mathf.Min(p * 7f, (1f - p) * 6f));

                float uStart = Mathf.Max(0f, ease - 0.36f);
                ribbon.SetRibbon(p0, p1, p2, uStart, ease, maxWidth, rimPad, rimCol, coreCol, fade);

                Vector2 headLocal = SaleRibbonGraphic.EvalBezier(p0, p1, p2, ease);
                headRect.anchoredPosition = headLocal;
                headRect.sizeDelta = new Vector2(headSz, headSz);
                headRect.localRotation = Quaternion.Euler(0f, 0f, p * 210f);
                headImg.color = new Color(1f, 1f, 1f, fade);
                yield return null;
            }

            if (ribRect != null)
            {
                activeSaleBurstObjects.Remove(ribRect.gameObject);
                Destroy(ribRect.gameObject);
            }
            if (headRect != null)
            {
                activeSaleBurstObjects.Remove(headRect.gameObject);
                Destroy(headRect.gameObject);
            }
            if (expectedEpoch == visualEpoch) onArrive?.Invoke();
        }

        // Fired the exact instant the golden Match Ribbon hits the FLASH SALE tag:
        // flashes glow + inner white-gold gleam + pops & tilts tag + bursts crisp stars + rises gold fill IMMEDIATELY.
        private void TriggerSaleChargeImpact(float targetProgress, int expectedEpoch)
        {
            if (expectedEpoch != visualEpoch || saleTagRoot == null || !saleTagRoot.gameObject.activeSelf) return;
            if (saleBurstActive) return;

            saleWaveSlosh = 1f;
            if (saleChargeCoroutine != null) StopCoroutine(saleChargeCoroutine);
            if (targetProgress > displayedSaleFill + 0.004f)
                saleChargeCoroutine = StartCoroutine(AnimateSaleCharge(displayedSaleFill, targetProgress, SaleChargeDuration, expectedEpoch));

            if (saleImpactCoroutine != null) StopCoroutine(saleImpactCoroutine);
            saleImpactCoroutine = StartCoroutine(AnimateSaleImpactFeedback(expectedEpoch));
        }

        private IEnumerator AnimateSaleImpactFeedback(int expectedEpoch)
        {
            if (saleTagBody == null) { saleImpactCoroutine = null; yield break; }
            Vector3 center = saleTagRoot.position;
            saleBurstCoroutines.Add(StartCoroutine(SpawnSaleImpactSparkles(center, 5, 0.32f, expectedEpoch)));

            if (saleTagGlow != null) saleTagGlow.enabled = true;
            if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = true;

            const float dur = 0.34f;
            for (float t = 0f; t < dur && expectedEpoch == visualEpoch && !saleBurstActive; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float pop = Mathf.Sin(p * Mathf.PI);
                saleTagBody.localScale = Vector3.one * (1f + 0.16f * pop);
                float tilt = Mathf.Sin(p * Mathf.PI * 2f) * 7.5f * (1f - p);
                saleTagBody.localRotation = Quaternion.Euler(0f, 0f, tilt);
                if (saleTagGlow != null) saleTagGlow.color = new Color(1f, 0.88f, 0.24f, pop * 0.52f);
                if (saleTagFlashOverlay != null) saleTagFlashOverlay.color = new Color(1f, 0.99f, 0.90f, pop * 0.54f);
                yield return null;
            }

            if (!saleBurstActive && saleTagBody != null)
            {
                saleTagBody.localScale = Vector3.one;
                saleTagBody.localRotation = Quaternion.identity;
            }
            if (!saleBurstActive && saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = false;
            saleImpactCoroutine = null;
        }

        private IEnumerator AnimateSaleCharge(float from, float to, float duration, int expectedEpoch)
        {
            for (float elapsed = 0f; elapsed < duration && expectedEpoch == visualEpoch; elapsed += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p); // ease-out cubic
                SetSaleFillVisual(Mathf.Lerp(from, to, ease), Time.unscaledTime * 6.5f, 1f - p * 0.25f);
                yield return null;
            }
            if (expectedEpoch == visualEpoch) SetSaleFillVisual(to, Time.unscaledTime * 4.8f, saleWaveSlosh);
            saleChargeCoroutine = null;
        }

        private void EnsureSaleVfxPool()
        {
            if (saleTrailImg == null && flightLayer != null)
            {
                var tr = Panel(flightLayer, VisualIds.VfxSaleTrail, Color.white);
                tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(.5f, .5f);
                saleTrailImg = tr.GetComponent<Image>();
                VisualSlot.Mark(saleTrailImg, VisualIds.VfxSaleTrail);
                VisualSlot.Skin(saleTrailImg, VisualIds.VfxSaleTrail, Gold, true);
                saleTrailImg.enabled = false;
            }

            if (saleBoardFlashImg == null && flightLayer != null)
            {
                var bf = Panel(flightLayer, "SaleBoardEntryFlash", new Color(1f, 0.96f, 0.72f, 0f));
                bf.anchorMin = bf.anchorMax = bf.pivot = new Vector2(.5f, .5f);
                saleBoardFlashImg = bf.GetComponent<Image>();
                saleBoardFlashImg.sprite = GetSaleGlowSprite();
                saleBoardFlashImg.preserveAspect = true;
                saleBoardFlashImg.enabled = false;
            }

            while (saleSparkles.Count < 8 && flightLayer != null)
            {
                int idx = saleSparkles.Count;
                var sp = Panel(flightLayer, VisualIds.VfxSaleSparkle + "_" + idx, Color.white);
                sp.anchorMin = sp.anchorMax = sp.pivot = new Vector2(.5f, .5f);
                var img = sp.GetComponent<Image>();
                img.sprite = (idx == 0 || idx % 2 == 0) ? GetSaleOrbSprite() : (VisualSlot.Find(VisualIds.VfxSaleSparkle) ?? GetSaleOrbSprite());
                img.preserveAspect = true;
                img.enabled = false;
                saleSparkles.Add(img);
            }
        }

        private IEnumerator SaleSweep(int epoch, int wavesRemainingAfter, ItemMotion[] drops, float pedestalHoldAfterSweep = 0.65f)
        {
            if (level == null || !RuleEngine.HasSale(level)) yield break;
            float sweepDuration = feel.Duration(VisualIds.SaleSweep);
            if (sweepDuration <= 0f || tileImages.Count == 0) yield break;

            activeAnimationId = VisualIds.SaleSweep;
            EnsureSaleVfxPool();
            saleBurstActive = true;
            if (saleChargeCoroutine != null) { StopCoroutine(saleChargeCoroutine); saleChargeCoroutine = null; }
            if (saleImpactCoroutine != null) { StopCoroutine(saleImpactCoroutine); saleImpactCoroutine = null; }
            if (saleSwayCoroutine != null) { StopCoroutine(saleSwayCoroutine); saleSwayCoroutine = null; }

            bool finalWaveShatter = wavesRemainingAfter <= 0;

            // === Phase B: Snappy Big Swell -> Explosive Burst ===
            // === Phase B (Option A): Anticipatory Squash + Contracting Implosion Ring -> Crisp High-Contrast BOOM ===
            if (saleTagRoot != null && saleTagRoot.gameObject.activeSelf && saleTagBody != null)
            {
                float startFill = displayedSaleFill;
                float swellDur = finalWaveShatter ? SaleSwellShatterDuration : SaleSwellIntactDuration;
                float peakScale = finalWaveShatter ? 1.34f : 1.26f;
                float shakeAmp = (finalWaveShatter ? 5.2f : 3.6f) * Mathf.Max(0.8f, layout.CellSize / 85f);

                if (saleTagGlow != null) saleTagGlow.enabled = true;
                if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = true;

                // Contracting vivid orange-gold implosion ring builds crisp visual tension before BOOM!
                Image implodeRing = null;
                if (flightLayer != null)
                {
                    var ir = Panel(flightLayer, "SaleImplodeRing", new Color(1f, 1f, 1f, 0f));
                    ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(.5f, .5f);
                    ir.position = saleTagRoot.position;
                    implodeRing = ir.GetComponent<Image>();
                    implodeRing.sprite = GetSaleRingSprite();
                    ir.SetAsLastSibling();
                    activeSaleBurstObjects.Add(ir.gameObject);
                }

                for (float t = 0f; t < swellDur && epoch == visualEpoch; t += Time.unscaledDeltaTime)
                {
                    float p = Mathf.Clamp01(t / swellDur);
                    SetSaleFillVisual(Mathf.Lerp(startFill, 1f, Mathf.Clamp01(p * 2.2f)), Time.unscaledTime * 8.5f, 1f);

                    // Anticipatory slight squash-in (0..0.22) then punchy swell out (0.22..1.0)
                    float sc;
                    if (p < 0.22f)
                    {
                        sc = Mathf.Lerp(1f, 0.90f, p / 0.22f);
                    }
                    else
                    {
                        float sp = (p - 0.22f) / 0.78f;
                        float easeOut = 1f - (1f - sp) * (1f - sp) * (1f - sp);
                        sc = Mathf.Lerp(0.90f, peakScale, easeOut);
                    }
                    saleTagBody.localScale = Vector3.one * sc;
                    float jitter = p * p * shakeAmp;
                    saleTagBody.anchoredPosition = new Vector2(
                        Mathf.Sin(p * Mathf.PI * 14f) * jitter,
                        Mathf.Cos(p * Mathf.PI * 12f) * jitter * 0.65f);
                    saleTagBody.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p * Mathf.PI * 10f) * (finalWaveShatter ? 6.5f : 4.2f) * p);

                    if (implodeRing != null)
                    {
                        float ip = Mathf.Clamp01((p - 0.12f) / 0.88f);
                        float iEase = 1f - (1f - ip) * (1f - ip) * (1f - ip);
                        float rSz = layout.CellSize * Mathf.Lerp(1.85f, 0.36f, iEase);
                        implodeRing.rectTransform.sizeDelta = new Vector2(rSz, rSz);
                        implodeRing.color = new Color(1f, 1f, 1f, ip * 0.88f);
                    }

                    if (saleTagGlow != null)
                        saleTagGlow.color = new Color(1f, 0.86f, 0.24f, Mathf.Lerp(0.24f, 0.56f, p));
                    if (saleTagFlashOverlay != null)
                        saleTagFlashOverlay.color = new Color(1f, 0.99f, 0.92f, Mathf.Pow(p, 1.8f) * (finalWaveShatter ? 0.72f : 0.56f));
                    yield return null;
                }

                if (implodeRing != null)
                {
                    activeSaleBurstObjects.Remove(implodeRing.gameObject);
                    Destroy(implodeRing.gameObject);
                }

                if (epoch == visualEpoch)
                {
                    saleTagBody.anchoredPosition = Vector2.zero;
                    Vector3 blastCenter = saleTagRoot.position;
                    int nextStage = ComputeSaleDamageStage(wavesRemainingAfter);
                    int shardCount = finalWaveShatter ? 9 : (nextStage >= 2 ? 6 : 4);
                    saleBurstCoroutines.Add(StartCoroutine(PlaySaleExplosionVfx(blastCenter, shardCount, finalWaveShatter, epoch)));
                    TriggerBoardShake(finalWaveShatter ? 4.8f : (nextStage >= 2 ? 3.5f : 2.6f), 0.18f, epoch);

                    if (finalWaveShatter)
                    {
                        // Final wave: crack & shatter into Kiểu 2 broken remnant with muted "0" swinging boldly from the blast!
                        SetSaleFillVisual(0f);
                        SetSaleCountText("0");
                        ApplySaleDamageVisual(0);
                        saleTagGray.color = SaleExhaustedTint;
                        ApplySaleCountStyle(true);
                        saleTagBody.localScale = Vector3.one;
                        if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = false;
                        saleSwayCoroutine = StartCoroutine(AnimateSalePendulumSway(22f, 1.45f, epoch));
                    }
                    else
                    {
                        // Multi-wave progressive damage: immediately reveal Stage 1/2 realistic bevel crack + chip shards + recoil sway!
                        SetSaleFillVisual(0f);
                        SetSaleCountText(wavesRemainingAfter.ToString());
                        ApplySaleDamageVisual(wavesRemainingAfter);
                        if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = false;
                        saleSwayCoroutine = StartCoroutine(AnimateSaleRecoilAndSway(peakScale, epoch));
                    }

                    // Crisp 0.09s beat right at detonation so eyes clearly register the shatter before tracking the ribbons down!
                    for (float bt = 0f; bt < SaleExplosionBeatDuration && epoch == visualEpoch; bt += Time.unscaledDeltaTime)
                        yield return null;
                }
            }

            // === Phase C (Option 2 - Hộp quà siêu thị): Keep the cream board 100% clean (no orange boxes!) ===
            // Immediately hands off to staggered glossy pink-gold Supermarket Sale Boxes dropping & popping open!
            if (saleTagGlow != null) saleTagGlow.enabled = false;
            if (saleBanner != null) saleBanner.gameObject.SetActive(false);
            if (saleBoardFlashImg != null) saleBoardFlashImg.enabled = false;
            salePopBadgeActive = false;
        }

        private void SpawnSaleBoxPopBurst(int cellIdx, int expectedEpoch)
        {
            if (feel.reducedMotion || flightLayer == null || cellIdx < 0 || cellIdx >= tileImages.Count) return;
            saleBurstCoroutines.Add(StartCoroutine(AnimateSaleBoxPopBurst(tileImages[cellIdx].rectTransform.position, expectedEpoch)));
        }

        private IEnumerator AnimateSaleBoxPopBurst(Vector3 center, int expectedEpoch)
        {
            if (flightLayer == null) yield break;
            // Pastel supermarket pop burst: 5 glossy rose-pink/gold/cream stars + 2 cute tumbling lid flaps!
            const int starCount = 5;
            var stars = new Image[starCount];
            var starSp = GetSaleStarSprite();
            Color[] pastelCols =
            {
                new Color(1f, 0.99f, 0.90f, 1f),
                new Color(1f, 0.85f, 0.25f, 1f),
                new Color(0.98f, 0.56f, 0.74f, 1f),
                new Color(1f, 0.94f, 0.76f, 1f),
                new Color(0.99f, 0.70f, 0.42f, 1f)
            };
            for (int i = 0; i < starCount; i++)
            {
                var r = Panel(flightLayer, "SaleBoxStar_" + i, pastelCols[i]);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                r.position = center;
                var img = r.GetComponent<Image>();
                img.sprite = starSp;
                img.preserveAspect = true;
                r.SetAsLastSibling();
                stars[i] = img;
                activeSaleBurstObjects.Add(r.gameObject);
            }

            // Two cute pink-gold box lid flaps popping outward left & right with gravity
            var flaps = new Image[2];
            var shardSp = GetSaleShardSprite();
            for (int f = 0; f < 2; f++)
            {
                var r = Panel(flightLayer, "SaleBoxFlap_" + f, new Color(0.97f, 0.66f, 0.78f, 1f));
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                r.position = center + Vector3.up * (layout.CellSize * canvas.scaleFactor * 0.14f);
                r.sizeDelta = new Vector2(layout.CellSize * 0.32f, layout.CellSize * 0.18f);
                var img = r.GetComponent<Image>();
                img.sprite = shardSp;
                img.preserveAspect = false;
                r.SetAsLastSibling();
                flaps[f] = img;
                activeSaleBurstObjects.Add(r.gameObject);
            }

            const float dur = 0.34f;
            float unitPx = layout.CellSize * canvas.scaleFactor;
            float spread = unitPx * 0.60f;
            float starBase = layout.CellSize * 0.34f;
            float angleOff = (center.x * 0.03f + center.y * 0.02f) % 6.28f;
            float grav = unitPx * 2.8f;

            for (float t = 0f; t < dur && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p);
                float a = Mathf.Clamp01(1f - p * p);

                for (int i = 0; i < starCount; i++)
                {
                    if (stars[i] == null) continue;
                    float ang = (i / (float)starCount) * Mathf.PI * 2f + angleOff;
                    float dist = spread * (0.18f + 0.82f * ease);
                    stars[i].rectTransform.position = center + new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
                    float sz = starBase * Mathf.Lerp(1.12f, 0.28f, p);
                    stars[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                    stars[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 150f : -150f) * p);
                    Color c = pastelCols[i];
                    c.a = a;
                    stars[i].color = c;
                }

                for (int f = 0; f < 2; f++)
                {
                    if (flaps[f] == null) continue;
                    float dirX = f == 0 ? -1f : 1f;
                    float dx = dirX * unitPx * 0.72f * t * 2.2f;
                    float dy = unitPx * 1.15f * t - 0.5f * grav * t * t;
                    flaps[f].rectTransform.position = center + new Vector3(dx, dy + unitPx * 0.14f, 0f);
                    flaps[f].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -dirX * (25f + p * 220f));
                    flaps[f].color = new Color(0.98f, 0.68f, 0.80f, a);
                }
                yield return null;
            }

            for (int i = 0; i < starCount; i++)
            {
                if (stars[i] != null)
                {
                    activeSaleBurstObjects.Remove(stars[i].gameObject);
                    Destroy(stars[i].gameObject);
                }
            }
            for (int f = 0; f < 2; f++)
            {
                if (flaps[f] != null)
                {
                    activeSaleBurstObjects.Remove(flaps[f].gameObject);
                    Destroy(flaps[f].gameObject);
                }
            }
        }

        private void SpawnSaleFreshItemFlash(int cellIdx, int expectedEpoch)
        {
            if (feel.reducedMotion || flightLayer == null || cellIdx < 0 || cellIdx >= tileImages.Count) return;
            saleBurstCoroutines.Add(StartCoroutine(AnimateSaleFreshItemFlash(tileImages[cellIdx].rectTransform.position, expectedEpoch)));
        }

        private IEnumerator AnimateSaleFreshItemFlash(Vector3 center, int expectedEpoch)
        {
            if (flightLayer == null) yield break;
            var r = Panel(flightLayer, "SaleFreshFlash", new Color(1f, 0.99f, 0.88f, 0f));
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.position = center;
            var img = r.GetComponent<Image>();
            img.sprite = GetSaleOrbSprite();
            img.preserveAspect = true;
            r.SetAsLastSibling();
            activeSaleBurstObjects.Add(r.gameObject);

            const float dur = 0.22f;
            for (float t = 0f; t < dur && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float a = Mathf.Sin(p * Mathf.PI) * 0.82f;
                float sz = layout.CellSize * Mathf.Lerp(0.76f, 0.96f, p);
                r.sizeDelta = new Vector2(sz, sz);
                img.color = new Color(1f, 0.99f, 0.86f, a);
                yield return null;
            }

            if (r != null)
            {
                activeSaleBurstObjects.Remove(r.gameObject);
                Destroy(r.gameObject);
            }
        }

        private void SpawnSaleLandingBurst(int cellIdx, int expectedEpoch)
        {
            if (feel.reducedMotion || flightLayer == null || cellIdx < 0 || cellIdx >= tileImages.Count) return;
            Vector3 pos = tileImages[cellIdx].rectTransform.position;
            saleBurstCoroutines.Add(StartCoroutine(AnimateSaleLandingBurst(pos, expectedEpoch)));
        }

        private IEnumerator AnimateSaleLandingBurst(Vector3 center, int expectedEpoch)
        {
            if (flightLayer == null) yield break;
            // Option A High-Contrast Landing Pop: tight crisp orange-rimmed ring + 4 orange-rimmed 4-point stars!
            var ringRect = Panel(flightLayer, "SaleLandRing", Color.white);
            ringRect.anchorMin = ringRect.anchorMax = ringRect.pivot = new Vector2(.5f, .5f);
            ringRect.position = center;
            var ringImg = ringRect.GetComponent<Image>();
            ringImg.sprite = GetSaleRingSprite();
            ringRect.SetAsLastSibling();
            activeSaleBurstObjects.Add(ringRect.gameObject);

            const int sparkCount = 4;
            var sparks = new Image[sparkCount];
            var starSp = GetSaleStarSprite();
            for (int i = 0; i < sparkCount; i++)
            {
                var r = Panel(flightLayer, "SaleLandStar_" + i, Color.white);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                r.position = center;
                var img = r.GetComponent<Image>();
                img.sprite = starSp;
                img.preserveAspect = true;
                r.SetAsLastSibling();
                sparks[i] = img;
                activeSaleBurstObjects.Add(r.gameObject);
            }

            const float dur = 0.30f;
            float spread = layout.CellSize * canvas.scaleFactor * 0.54f;
            float sparkBase = layout.CellSize * 0.34f;
            float angleOffset = (center.x * 0.03f + center.y * 0.02f) % 6.28f;

            for (float t = 0f; t < dur && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p);
                float a = Mathf.Clamp01(1f - p);

                if (ringImg != null)
                {
                    float rSz = layout.CellSize * Mathf.Lerp(0.28f, 1.12f, ease);
                    ringImg.rectTransform.sizeDelta = new Vector2(rSz, rSz);
                    ringImg.color = new Color(1f, 1f, 1f, a * 0.90f);
                }

                for (int i = 0; i < sparkCount; i++)
                {
                    if (sparks[i] == null) continue;
                    float ang = (i / (float)sparkCount) * Mathf.PI * 2f + angleOffset;
                    float dist = spread * (0.20f + 0.80f * ease);
                    sparks[i].rectTransform.position = center + new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
                    float sz = sparkBase * Mathf.Lerp(1.08f, 0.30f, p);
                    sparks[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                    sparks[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 130f : -130f) * p);
                    sparks[i].color = new Color(1f, 1f, 1f, a);
                }
                yield return null;
            }

            if (ringRect != null)
            {
                activeSaleBurstObjects.Remove(ringRect.gameObject);
                Destroy(ringRect.gameObject);
            }
            for (int i = 0; i < sparkCount; i++)
            {
                if (sparks[i] != null)
                {
                    activeSaleBurstObjects.Remove(sparks[i].gameObject);
                    Destroy(sparks[i].gameObject);
                }
            }
        }

        private IEnumerator AnimateSaleRecoilAndSway(float fromScale, int expectedEpoch)
        {
            const float dur = 0.56f;
            for (float t = 0f; t < dur && expectedEpoch == visualEpoch && saleTagBody != null; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float sc = p < 0.28f
                    ? Mathf.Lerp(fromScale, 0.91f, p / 0.28f)
                    : Mathf.Lerp(0.91f, 1f, 1f - Mathf.Pow(1f - (p - 0.28f) / 0.72f, 2f));
                float tilt = Mathf.Sin(p * Mathf.PI * 3f) * 9.5f * (1f - p);
                saleTagBody.localScale = Vector3.one * sc;
                saleTagBody.localRotation = Quaternion.Euler(0f, 0f, tilt);
                yield return null;
            }
            if (saleTagBody != null)
            {
                saleTagBody.localScale = Vector3.one;
                saleTagBody.localRotation = Quaternion.identity;
            }
            saleSwayCoroutine = null;
        }

        private IEnumerator AnimateSalePendulumSway(float maxDeg, float duration, int expectedEpoch)
        {
            for (float t = 0f; t < duration && expectedEpoch == visualEpoch && saleTagBody != null; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float angle = Mathf.Sin(t * 11f) * maxDeg * Mathf.Exp(-t * 2.1f) * (1f - p * 0.25f);
                saleTagBody.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            if (saleTagBody != null) saleTagBody.localRotation = Quaternion.identity;
            saleSwayCoroutine = null;
        }

        private IEnumerator SpawnSaleImpactSparkles(Vector3 center, int count, float duration, int expectedEpoch)
        {
            if (flightLayer == null || duration <= 0f) yield break;
            var ringRect = Panel(flightLayer, "SaleImpactRing", new Color(1f, 0.96f, 0.74f, 0.82f));
            ringRect.anchorMin = ringRect.anchorMax = ringRect.pivot = new Vector2(.5f, .5f);
            ringRect.position = center;
            var ringImg = ringRect.GetComponent<Image>();
            ringImg.sprite = GetSaleRingSprite();
            ringRect.SetAsLastSibling();
            activeSaleBurstObjects.Add(ringRect.gameObject);

            var imgs = new Image[count];
            float spread = layout.CellSize * canvas.scaleFactor * 0.62f;
            float baseSz = layout.CellSize * 0.26f;
            var starSp = GetSaleStarSprite();
            for (int i = 0; i < count; i++)
            {
                var r = Panel(flightLayer, "SaleImpactSpark_" + i, Gold);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                var img = r.GetComponent<Image>();
                img.sprite = starSp;
                img.preserveAspect = true;
                img.rectTransform.SetAsLastSibling();
                imgs[i] = img;
                activeSaleBurstObjects.Add(r.gameObject);
            }

            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p);
                float a = Mathf.Clamp01(1f - p * p);
                if (ringImg != null)
                {
                    float rSz = layout.CellSize * Mathf.Lerp(0.38f, 1.18f, ease);
                    ringImg.rectTransform.sizeDelta = new Vector2(rSz, rSz);
                    ringImg.color = new Color(1f, 0.96f, 0.78f, a * 0.76f);
                }
                for (int i = 0; i < count; i++)
                {
                    if (imgs[i] == null) continue;
                    float ang = (i / (float)count) * Mathf.PI * 2f + 0.32f;
                    float dist = spread * (0.25f + 0.75f * ease);
                    imgs[i].rectTransform.position = center + new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
                    float sz = baseSz * Mathf.Lerp(1.10f, 0.28f, p);
                    imgs[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                    imgs[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, p * 90f);
                    imgs[i].color = i % 2 == 0 ? new Color(1f, 0.99f, 0.92f, a) : new Color(1f, 0.86f, 0.26f, a);
                }
                yield return null;
            }

            if (ringRect != null)
            {
                activeSaleBurstObjects.Remove(ringRect.gameObject);
                Destroy(ringRect.gameObject);
            }
            for (int i = 0; i < count; i++)
            {
                if (imgs[i] != null)
                {
                    activeSaleBurstObjects.Remove(imgs[i].gameObject);
                    Destroy(imgs[i].gameObject);
                }
            }
        }

        // V1 Crisp Tight Explosion VFX (localized strictly around tag — zero washout into Shopping List / Rival!):
        // - Single razor-crisp thin shockwave ring + sharp 4-point star flash + 6/8 small star sparkles.
        // - Progressive sleek golden shards (3 light crack -> 5 deep crack -> 8 final V1 shatter)!
        private IEnumerator PlaySaleExplosionVfx(Vector3 center, int shardCount, bool isFinalShatter, int expectedEpoch)
        {
            if (flightLayer == null) yield break;
            var created = new List<GameObject>();
            var ringSprite = GetSaleRingSprite();
            var starSprite = GetSaleStarSprite();
            var shardSprite = shardCount > 0 ? GetSaleShardSprite() : null;

            Image MakeObj(string name, Sprite sp, Color col)
            {
                var r = Panel(flightLayer, name, col);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                var img = r.GetComponent<Image>();
                if (sp != null) img.sprite = sp;
                img.color = col;
                img.rectTransform.position = center;
                img.rectTransform.SetAsLastSibling();
                created.Add(r.gameObject);
                activeSaleBurstObjects.Add(r.gameObject);
                return img;
            }

            // Sharp 4-point star twinkle + single tight shockwave ring (zero muddy second halo!)
            var flashStar = MakeObj("SaleBlastStar", starSprite, new Color(1f, 0.99f, 0.92f, 1f));
            var ring1 = MakeObj("SaleBlastRing1", ringSprite, new Color(1f, 0.98f, 0.82f, 0.90f));

            // Crisp small 4-point sparkling stars
            int sparkCount = isFinalShatter ? 8 : 6;
            var sparks = new Image[sparkCount];
            var sparkAng = new float[sparkCount];
            var sparkDist = new float[sparkCount];
            var sparkSize = new float[sparkCount];
            float unitPx = layout.CellSize * canvas.scaleFactor;
            for (int i = 0; i < sparkCount; i++)
            {
                sparkAng[i] = (i / (float)sparkCount) * Mathf.PI * 2f + (i % 2 == 0 ? 0.12f : -0.12f);
                sparkDist[i] = unitPx * (isFinalShatter ? (0.72f + (i % 3) * 0.18f) : (0.58f + (i % 3) * 0.14f));
                sparkSize[i] = layout.CellSize * (0.24f + (i % 3) * 0.06f);
                sparks[i] = MakeObj("SaleBlastSpark_" + i, starSprite, Gold);
            }

            // High-contrast Option A shards (vivid gold fill + crisp burnt-orange outline #9A3412)
            int actualShards = Math.Max(0, shardCount);
            float shardSizeScale = isFinalShatter ? 0.88f : (actualShards >= 6 ? 0.78f : 0.68f);
            var shards = new Image[actualShards];
            var shardVx = new float[actualShards];
            var shardVy = new float[actualShards];
            var shardSpin = new float[actualShards];
            var shardW = new float[actualShards];
            var shardH = new float[actualShards];
            var shardCol = new Color[actualShards];
            for (int i = 0; i < actualShards; i++)
            {
                float ang = (i / (float)Math.Max(1, actualShards)) * Mathf.PI * 2f + 0.22f;
                float spd = unitPx * ((isFinalShatter ? 1.40f : 1.12f) + (i % 3) * 0.36f);
                shardVx[i] = Mathf.Cos(ang) * spd - unitPx * 0.34f;
                shardVy[i] = Mathf.Sin(ang) * spd + unitPx * 0.48f;
                shardSpin[i] = (i % 2 == 0 ? 1f : -1f) * (440f + (i % 3) * 140f);
                shardW[i] = layout.CellSize * (0.32f + (i % 3) * 0.08f) * shardSizeScale;
                shardH[i] = layout.CellSize * (0.24f + ((i + 1) % 3) * 0.07f) * shardSizeScale;
                shardCol[i] = Color.white;
                shards[i] = MakeObj("SaleBlastShard_" + i, shardSprite, Color.white);
                shards[i].rectTransform.sizeDelta = new Vector2(shardW[i], shardH[i]);
            }

            const float dur = 0.58f;
            float gravity = unitPx * 3.1f;
            float maxRing1 = layout.CellSize * (isFinalShatter ? 2.15f : 1.72f);

            for (float t = 0f; t < dur && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p);
                float a = Mathf.Clamp01(1f - p * p);

                // Crisp orange-outlined 4-point star flash (first 0.17s, stays tightly over the tag!)
                if (flashStar != null)
                {
                    if (p < 0.30f)
                    {
                        float fp = p / 0.30f;
                        float fsz = layout.CellSize * Mathf.Lerp(0.60f, 1.38f, 1f - (1f - fp) * (1f - fp));
                        flashStar.rectTransform.sizeDelta = new Vector2(fsz, fsz);
                        flashStar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, fp * 45f);
                        flashStar.color = new Color(1f, 1f, 1f, Mathf.Sin(fp * Mathf.PI));
                    }
                    else
                    {
                        flashStar.enabled = false;
                    }
                }

                // Tight high-contrast orange-rimmed shockwave ring
                if (ring1 != null)
                {
                    float r1 = Mathf.Lerp(layout.CellSize * 0.50f, maxRing1, ease);
                    ring1.rectTransform.sizeDelta = new Vector2(r1, r1);
                    ring1.color = new Color(1f, 1f, 1f, a * 0.94f);
                }

                // Outward crisp orange-outlined stars
                for (int i = 0; i < sparkCount; i++)
                {
                    if (sparks[i] == null) continue;
                    float dist = Mathf.Lerp(unitPx * 0.22f, sparkDist[i], ease);
                    sparks[i].rectTransform.position = center + new Vector3(Mathf.Cos(sparkAng[i]) * dist, Mathf.Sin(sparkAng[i]) * dist, 0f);
                    float sz = sparkSize[i] * (1.15f - p * 0.65f);
                    sparks[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                    sparks[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 150f : -150f) * p);
                    sparks[i].color = new Color(1f, 1f, 1f, a);
                }

                // Gravity-tumbling sleek golden shards
                for (int i = 0; i < actualShards; i++)
                {
                    if (shards[i] == null) continue;
                    float dx = shardVx[i] * t;
                    float dy = shardVy[i] * t - 0.5f * gravity * t * t;
                    shards[i].rectTransform.position = center + new Vector3(dx, dy, 0f);
                    shards[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, shardSpin[i] * t);
                    Color sc = shardCol[i];
                    sc.a = a;
                    shards[i].color = sc;
                }

                yield return null;
            }

            foreach (var go in created)
            {
                if (go != null)
                {
                    activeSaleBurstObjects.Remove(go);
                    Destroy(go);
                }
            }
        }

        private static Sprite GetSaleRingSprite()
        {
            if (cachedSaleRingSprite != null) return cachedSaleRingSprite;
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // High-contrast Option A ring: vivid Orange-Red outer rim (#EA580C) wrapping bright White-Gold core (#FFFDF0)
                    float dist = Mathf.Abs(r - 0.82f);
                    float outerA = Mathf.Clamp01((0.115f - dist) / 0.025f);
                    float coreMask = Mathf.Clamp01((0.048f - dist) / 0.020f);
                    if (outerA <= 0.004f) continue;
                    Color rim = new Color(0.918f, 0.345f, 0.047f, 1f);  // #EA580C
                    Color core = new Color(1f, 0.992f, 0.922f, 1f);     // #FFFDEB
                    Color c = Color.Lerp(rim, core, coreMask);
                    px[y * sz + x] = new Color32(
                        (byte)Mathf.RoundToInt(c.r * 255f),
                        (byte)Mathf.RoundToInt(c.g * 255f),
                        (byte)Mathf.RoundToInt(c.b * 255f),
                        (byte)Mathf.RoundToInt(outerA * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedSaleRingSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return cachedSaleRingSprite;
        }

        private static Sprite GetSaleStarSprite()
        {
            if (cachedSaleStarSprite != null) return cachedSaleStarSprite;
            const int sz = 96;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float ax = Mathf.Abs((x - half) / half);
                    float ay = Mathf.Abs((y - half) / half);
                    // High-contrast Option A 4-point star: vivid Orange-Red outline (#EA580C) framing bright White-Gold jewel core!
                    float starDist = Mathf.Pow(ax, 0.54f) + Mathf.Pow(ay, 0.54f);
                    float outerA = Mathf.Clamp01((0.96f - starDist) / 0.10f);
                    if (outerA <= 0.004f) continue;
                    float coreMask = Mathf.Clamp01((0.72f - starDist) / 0.10f);
                    Color rim = new Color(0.918f, 0.345f, 0.047f, 1f);  // #EA580C
                    Color core = new Color(1f, 0.992f, 0.922f, 1f);     // #FFFDEB
                    Color c = Color.Lerp(rim, core, coreMask);
                    px[y * sz + x] = new Color32(
                        (byte)Mathf.RoundToInt(c.r * 255f),
                        (byte)Mathf.RoundToInt(c.g * 255f),
                        (byte)Mathf.RoundToInt(c.b * 255f),
                        (byte)Mathf.RoundToInt(outerA * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedSaleStarSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return cachedSaleStarSprite;
        }

        private static Sprite GetSaleShardSprite()
        {
            if (cachedSaleShardSprite != null) return cachedSaleShardSprite;
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float u = (x - half) / half, v = (y - half) / half;
                    // High-contrast golden crystal shard with crisp deep burnt-orange outline (#9A3412) so every shard pops on bright ceiling!
                    float d = Mathf.Abs(u) * 0.86f + Mathf.Abs(v + u * 0.18f) * 1.06f;
                    float alpha = Mathf.Clamp01((0.94f - d) / 0.07f);
                    if (alpha <= 0.004f) continue;
                    float innerMask = Mathf.Clamp01((0.70f - d) / 0.08f);
                    Color rim = new Color(0.604f, 0.204f, 0.071f, 1f); // #9A3412
                    Color fill = Color.Lerp(new Color(0.980f, 0.780f, 0.120f, 1f), new Color(1f, 0.976f, 0.780f, 1f), Mathf.Clamp01(1f - d));
                    Color c = Color.Lerp(rim, fill, innerMask);
                    px[y * sz + x] = new Color32(
                        (byte)Mathf.RoundToInt(c.r * 255f),
                        (byte)Mathf.RoundToInt(c.g * 255f),
                        (byte)Mathf.RoundToInt(c.b * 255f),
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedSaleShardSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return cachedSaleShardSprite;
        }

        private static Sprite GetSaleOrbSprite()
        {
            if (cachedSaleOrbSprite != null) return cachedSaleOrbSprite;
            const int sz = 96;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Solid white-hot core (r < 0.42) surrounded by a vivid glowing halo (0.42..1.0)
                    float core = Mathf.Clamp01((0.46f - r) / 0.18f);
                    float halo = Mathf.Clamp01(1f - r);
                    float alpha = Mathf.Clamp01(core + halo * halo * 0.88f);
                    byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(210f, 255f, core));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(90f, 248f, core));
                    px[y * sz + x] = new Color32(255, g, b, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedSaleOrbSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return cachedSaleOrbSprite;
        }

        private static Sprite GetSaleGlowSprite()
        {
            if (cachedSaleGlowSprite != null) return cachedSaleGlowSprite;
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Rich radial golden-amber bloom that stays bold and visible behind the tag on bright backgrounds
                    float falloff = Mathf.Clamp01(1f - r);
                    float alpha = Mathf.Pow(falloff, 1.45f);
                    px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedSaleGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return cachedSaleGlowSprite;
        }

        // Option 2 Glossy 3D Pastel Supermarket Sale Gift Box sprite (192x192):
        // Peach-pink & cream rounded body matching the board frame + warm golden ribbon cross & top bow!
        private static Sprite GetSaleBoxSprite()
        {
            if (cachedSaleBoxSprite != null) return cachedSaleBoxSprite;
            const int sz = 192;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;

            // Unity bottom-up y: 0=bottom, 191=top
            static float RoundedBoxSdf(float px0, float py0, float cx, float cy, float hw, float hh, float r)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(px0 - cx) - (hw - r));
                float dy = Mathf.Max(0f, Mathf.Abs(py0 - cy) - (hh - r));
                return Mathf.Sqrt(dx * dx + dy * dy) - r;
            }

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    Color col = Color.clear;

                    // 1) Soft plum contact shadow under box
                    float shDx = (x - half) / 62f;
                    float shDy = (y - 24f) / 14f;
                    float shD = Mathf.Sqrt(shDx * shDx + shDy * shDy);
                    if (shD < 1f)
                    {
                        float shA = Mathf.Pow(1f - shD, 1.4f) * 0.30f;
                        col = new Color(0.45f, 0.16f, 0.34f, shA);
                    }

                    // 2) Main pastel pink-cream box body (y: 26..132, x: 34..158)
                    float bodyD = RoundedBoxSdf(x, y, half, 78f, 60f, 52f, 16f);
                    float bodyA = Mathf.Clamp01((-bodyD) / 2.2f);
                    if (bodyA > 0.004f)
                    {
                        float v = Mathf.Clamp01((y - 26f) / 104f);
                        float borderMask = Mathf.Clamp01((-bodyD - 5.5f) / 2.0f);
                        Color rim = new Color(0.745f, 0.282f, 0.471f, 1f); // #BE4878
                        Color fill = Color.Lerp(
                            new Color(0.910f, 0.424f, 0.604f, 1f), // #E86C9A bottom
                            new Color(0.996f, 0.855f, 0.898f, 1f), // #FEDAE5 soft upper
                            v);
                        // Soft lid overhang shadow right under lid bottom (y ~ 110..124)
                        float lidSh = Mathf.Clamp01((y - 106f) / 16f) * 0.20f;
                        fill = Color.Lerp(fill, rim, lidSh);

                        // Warm gold vertical & horizontal ribbon across body
                        float ribV = Mathf.Clamp01((13.5f - Mathf.Abs(x - half)) / 2.0f);
                        float ribH = Mathf.Clamp01((12.5f - Mathf.Abs(y - 76f)) / 2.0f);
                        float ribM = Mathf.Max(ribV, ribH);
                        if (ribM > 0.01f)
                        {
                            float hi = Mathf.Clamp01((6.5f - Mathf.Min(Mathf.Abs(x - half), Mathf.Abs(y - 76f))) / 4.5f);
                            Color goldRib = Color.Lerp(new Color(0.960f, 0.720f, 0.070f, 1f), new Color(1f, 0.960f, 0.620f, 1f), hi);
                            fill = Color.Lerp(fill, goldRib, ribM);
                        }

                        Color c = Color.Lerp(rim, fill, borderMask);
                        c.a = bodyA;
                        float outA = c.a + col.a * (1f - c.a);
                        col = outA > 1e-4f
                            ? new Color((c.r * c.a + col.r * col.a * (1f - c.a)) / outA,
                                        (c.g * c.a + col.g * col.a * (1f - c.a)) / outA,
                                        (c.b * c.a + col.b * col.a * (1f - c.a)) / outA, outA)
                            : Color.clear;
                    }

                    // 3) Slightly wider glossy rounded box lid (y: 114..152, x: 26..166)
                    float lidD = RoundedBoxSdf(x, y, half, 133f, 67f, 19f, 11f);
                    float lidA = Mathf.Clamp01((-lidD) / 2.0f);
                    if (lidA > 0.004f)
                    {
                        float lv = Mathf.Clamp01((y - 114f) / 38f);
                        float borderMask = Mathf.Clamp01((-lidD - 5.0f) / 1.8f);
                        Color rim = new Color(0.745f, 0.282f, 0.471f, 1f);
                        Color fill = Color.Lerp(
                            new Color(0.965f, 0.600f, 0.745f, 1f),
                            new Color(1f, 0.945f, 0.875f, 1f), // #FFF1DF warm cream highlight top!
                            lv);
                        // Glossy top-left highlight pill
                        float gloss = Mathf.Clamp01((lv - 0.55f) / 0.35f) * Mathf.Clamp01((52f - Mathf.Abs(x - 64f)) / 24f) * 0.45f;
                        fill = Color.Lerp(fill, Color.white, gloss);

                        // Gold ribbon continuing up across lid
                        float ribV = Mathf.Clamp01((14.5f - Mathf.Abs(x - half)) / 2.0f);
                        if (ribV > 0.01f)
                        {
                            float hi = Mathf.Clamp01((7f - Mathf.Abs(x - half)) / 5f);
                            Color goldRib = Color.Lerp(new Color(0.960f, 0.720f, 0.070f, 1f), new Color(1f, 0.970f, 0.680f, 1f), hi);
                            fill = Color.Lerp(fill, goldRib, ribV);
                        }

                        Color c = Color.Lerp(rim, fill, borderMask);
                        c.a = lidA;
                        float outA = c.a + col.a * (1f - c.a);
                        col = outA > 1e-4f
                            ? new Color((c.r * c.a + col.r * col.a * (1f - c.a)) / outA,
                                        (c.g * c.a + col.g * col.a * (1f - c.a)) / outA,
                                        (c.b * c.a + col.b * col.a * (1f - c.a)) / outA, outA)
                            : Color.clear;
                    }

                    // 4) Cute sculpted 2-loop golden ribbon bow on top of lid (y: 148..182)
                    float lx = (x - (half - 20f));
                    float ly = (y - 163f);
                    float lRotX = lx * 0.92f + ly * 0.38f, lRotY = -lx * 0.38f + ly * 0.92f;
                    float leftBow = Mathf.Sqrt((lRotX * lRotX) / (23f * 23f) + (lRotY * lRotY) / (13f * 13f));

                    float rx = (x - (half + 20f));
                    float ry = (y - 163f);
                    float rRotX = rx * 0.92f - ry * 0.38f, rRotY = rx * 0.38f + ry * 0.92f;
                    float rightBow = Mathf.Sqrt((rRotX * rRotX) / (23f * 23f) + (rRotY * rRotY) / (13f * 13f));

                    float knotD = Mathf.Sqrt(((x - half) * (x - half) + (y - 157f) * (y - 157f))) / 12.5f;
                    float bowD = Mathf.Min(Mathf.Min(leftBow, rightBow), knotD);
                    float bowA = Mathf.Clamp01((1.0f - bowD) / 0.14f);
                    if (bowA > 0.004f)
                    {
                        float innerBow = Mathf.Clamp01((0.76f - bowD) / 0.16f);
                        Color bowRim = new Color(0.760f, 0.450f, 0.040f, 1f);
                        Color bowFill = Color.Lerp(new Color(0.985f, 0.800f, 0.120f, 1f), new Color(1f, 0.985f, 0.780f, 1f), innerBow);
                        Color c = Color.Lerp(bowRim, bowFill, innerBow);
                        c.a = bowA;
                        float outA = c.a + col.a * (1f - c.a);
                        col = outA > 1e-4f
                            ? new Color((c.r * c.a + col.r * col.a * (1f - c.a)) / outA,
                                        (c.g * c.a + col.g * col.a * (1f - c.a)) / outA,
                                        (c.b * c.a + col.b * col.a * (1f - c.a)) / outA, outA)
                            : Color.clear;
                    }

                    if (col.a <= 0.004f) continue;
                    px[y * sz + x] = new Color32(
                        (byte)Mathf.RoundToInt(col.r * 255f),
                        (byte)Mathf.RoundToInt(col.g * 255f),
                        (byte)Mathf.RoundToInt(col.b * 255f),
                        (byte)Mathf.RoundToInt(col.a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedSaleBoxSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return cachedSaleBoxSprite;
        }

        // Builds realistic beveled ceramic/glass fracture sprites (316x447) tracing the EXACT jagged fracture contour
        // measured from FLASH_SALE_BODY_BROKEN.png so Stage 1 -> Stage 2 -> Stage 3 (broken) transitions seamlessly!
        private static Sprite GetSaleCrackSprite(int stage)
        {
            if (stage == 1 && cachedSaleCrackStage1Sprite != null) return cachedSaleCrackStage1Sprite;
            if (stage >= 2 && cachedSaleCrackStage2Sprite != null) return cachedSaleCrackStage2Sprite;
            var sp = BuildSaleCrackTexture(stage, glowMode: false);
            if (stage == 1) cachedSaleCrackStage1Sprite = sp;
            else cachedSaleCrackStage2Sprite = sp;
            return sp;
        }

        private static Sprite GetSaleCrackGlowSprite(int stage)
        {
            if (stage == 1 && cachedSaleCrackGlowStage1Sprite != null) return cachedSaleCrackGlowStage1Sprite;
            if (stage >= 2 && cachedSaleCrackGlowStage2Sprite != null) return cachedSaleCrackGlowStage2Sprite;
            var sp = BuildSaleCrackTexture(stage, glowMode: true);
            if (stage == 1) cachedSaleCrackGlowStage1Sprite = sp;
            else cachedSaleCrackGlowStage2Sprite = sp;
            return sp;
        }

        private static Sprite BuildSaleCrackTexture(int stage, bool glowMode)
        {
            const int w = 316, h = 447;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];

            // Coordinates in top-down PNG space matching FLASH_SALE_BODY_BROKEN.png (converted to Unity bottom-up y = h - 1 - yImg):
            // Stage 1: right-side jagged fracture creeping inward + upper right Y-branch
            var segs = new List<Vector4>
            {
                // Right rim inward jagged line (x1, y1, x2, y2) with width scale stored separately
                new Vector4(289f, 281f, 269f, 290f),
                new Vector4(269f, 290f, 254f, 333f),
                new Vector4(254f, 333f, 239f, 342f),
                new Vector4(239f, 342f, 224f, 386f),
                // Right upper realistic Y-branch
                new Vector4(254f, 333f, 208f, 314f),
                new Vector4(208f, 314f, 180f, 330f),
                new Vector4(208f, 314f, 196f, 286f)
            };
            var widths = new List<float> { 3.1f, 2.9f, 2.7f, 2.4f, 2.4f, 1.8f, 1.7f };

            if (stage >= 2)
            {
                // Stage 2: extends across the full jagged bottom break contour of FLASH_SALE_BODY_BROKEN.png + left Y-branch!
                segs.Add(new Vector4(224f, 386f, 180f, 402f)); widths.Add(2.7f);
                segs.Add(new Vector4(180f, 402f, 150f, 385f)); widths.Add(2.6f);
                segs.Add(new Vector4(150f, 385f, 120f, 408f)); widths.Add(2.6f);
                segs.Add(new Vector4(120f, 408f, 90f, 386f));  widths.Add(2.7f);
                segs.Add(new Vector4(90f, 386f, 60f, 410f));   widths.Add(2.8f);
                segs.Add(new Vector4(60f, 410f, 27f, 376f));   widths.Add(3.0f);
                // Left upper realistic Y-branch matching FLASH_SALE_BODY_BROKEN.png
                segs.Add(new Vector4(90f, 386f, 82f, 345f));   widths.Add(2.4f);
                segs.Add(new Vector4(82f, 345f, 44f, 316f));   widths.Add(1.9f);
                segs.Add(new Vector4(82f, 345f, 100f, 296f));  widths.Add(1.8f);
            }

            static float DistToSeg(float px0, float py0, Vector4 s)
            {
                float vx = s.z - s.x, vy = s.w - s.y;
                float wx = px0 - s.x, wy = py0 - s.y;
                float len2 = vx * vx + vy * vy;
                float t = len2 > 1e-4f ? Mathf.Clamp01((wx * vx + wy * vy) / len2) : 0f;
                float dx = px0 - (s.x + t * vx);
                float dy = py0 - (s.y + t * vy);
                return Mathf.Sqrt(dx * dx + dy * dy);
            }

            // Restrict rasterization to vertical fracture band (yImg 272..424) for instant zero-lag generation
            int yMinImg = 272, yMaxImg = 424;
            for (int yImg = yMinImg; yImg <= yMaxImg; yImg++)
            {
                int yUnity = h - 1 - yImg;
                int rowOff = yUnity * w;
                for (int x = 22; x <= 294; x++)
                {
                    float minCore = 999f;
                    float minHi = 999f;
                    float bestW = 2.5f;
                    for (int s = 0; s < segs.Count; s++)
                    {
                        float d = DistToSeg(x, yImg, segs[s]);
                        if (d < minCore) { minCore = d; bestW = widths[s]; }
                        if (!glowMode)
                        {
                            // Bevel highlight offset slightly down-right (+2.2, +2.0 in top-down space) matching FLASH_SALE_BODY_BROKEN.png
                            float dh = DistToSeg(x - 2.2f, yImg - 2.0f, segs[s]);
                            if (dh < minHi) minHi = dh;
                        }
                    }

                    if (glowMode)
                    {
                        if (minCore > 10f) continue;
                        float halo = Mathf.Clamp01(1f - minCore / 9.5f);
                        float core = Mathf.Clamp01((bestW + 1.2f - minCore) / 2.2f);
                        float a = Mathf.Clamp01(core * 0.95f + halo * halo * 0.65f);
                        if (a <= 0.004f) continue;
                        byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(218f, 255f, core));
                        byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(92f, 236f, core));
                        px[rowOff + x] = new Color32(255, g, b, (byte)Mathf.RoundToInt(a * 255f));
                    }
                    else
                    {
                        if (minCore > 7f && minHi > 5f) continue;
                        float coreA = Mathf.Clamp01((bestW - minCore) / 1.35f);
                        float hiA = Mathf.Clamp01((bestW * 0.78f - minHi) / 1.25f) * 0.88f;
                        float shadowA = Mathf.Clamp01((bestW + 2.2f - minCore) / 2.4f) * 0.28f;

                        // Composite crisp white-silver bevel highlight behind dark charcoal-plum fracture core
                        Color col = new Color(0.22f, 0.20f, 0.27f, shadowA);
                        if (hiA > 0.01f)
                        {
                            Color hiCol = new Color(0.96f, 0.96f, 0.99f, hiA);
                            float outA = hiCol.a + col.a * (1f - hiCol.a);
                            col = outA > 1e-4f
                                ? new Color(
                                    (hiCol.r * hiCol.a + col.r * col.a * (1f - hiCol.a)) / outA,
                                    (hiCol.g * hiCol.a + col.g * col.a * (1f - hiCol.a)) / outA,
                                    (hiCol.b * hiCol.a + col.b * col.a * (1f - hiCol.a)) / outA,
                                    outA)
                                : Color.clear;
                        }
                        if (coreA > 0.01f)
                        {
                            // Exact dark slate-plum crack core matching FLASH_SALE_BODY_BROKEN.png (#363344)
                            Color coreCol = new Color(0.21f, 0.20f, 0.27f, coreA);
                            float outA = coreCol.a + col.a * (1f - coreCol.a);
                            col = outA > 1e-4f
                                ? new Color(
                                    (coreCol.r * coreCol.a + col.r * col.a * (1f - coreCol.a)) / outA,
                                    (coreCol.g * coreCol.a + col.g * col.a * (1f - coreCol.a)) / outA,
                                    (coreCol.b * coreCol.a + col.b * col.a * (1f - coreCol.a)) / outA,
                                    outA)
                                : Color.clear;
                        }
                        if (col.a <= 0.004f) continue;
                        px[rowOff + x] = new Color32(
                            (byte)Mathf.RoundToInt(col.r * 255f),
                            (byte)Mathf.RoundToInt(col.g * 255f),
                            (byte)Mathf.RoundToInt(col.b * 255f),
                            (byte)Mathf.RoundToInt(col.a * 255f));
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private void ShowSaleRefillStreaks(ItemMotion[] drops, float progress)
        {
            // V1 Clean Crisp Feel: omit muddy vertical yellow refill columns so items & 4-point landing stars read razor-sharp.
            HideSaleRefillStreaks();
        }

        private void HideSaleRefillStreaks()
        {
            foreach (var st in saleRefillStreaks) if (st != null) st.enabled = false;
        }

        private static float SaleSweepHoldProgress(float p)
        {
            p = Mathf.Clamp01(p);
            if (p < 0.28f)
            {
                float u = p / 0.28f;
                float easeOut = 1f - (1f - u) * (1f - u) * (1f - u);
                return Mathf.Lerp(0f, 0.45f, easeOut);
            }
            if (p < 0.72f)
            {
                float u = (p - 0.28f) / 0.44f;
                return Mathf.Lerp(0.45f, 0.55f, u);
            }
            float exitU = (p - 0.72f) / 0.28f;
            float easeIn = exitU * exitU * exitU;
            return Mathf.Lerp(0.55f, 1f, easeIn);
        }

        private static Vector3 QuadraticBezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        private static Vector3 QuadraticBezierTangent(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            return 2f * (1f - t) * (b - a) + 2f * t * (c - b);
        }
    }

    // Textured sinusoidal liquid fill graphic: renders FLASH_SALE_BODY_GOLD.png cut by a real traveling wave surface
    // instead of a flat horizontal Image.Type.Filled line.
    public sealed class SaleLiquidWaveGraphic : MaskableGraphic
    {
        private const int Segments = 28;
        private Sprite sprite;
        private float fillV, waveAmp, phase;

        public override Texture mainTexture => sprite != null && sprite.texture != null ? sprite.texture : s_WhiteTexture;

        public void SetSprite(Sprite value)
        {
            sprite = value;
            SetAllDirty();
        }

        public void SetWave(float targetFillV, float amplitude, float wavePhase)
        {
            fillV = Mathf.Clamp01(targetFillV);
            waveAmp = amplitude;
            phase = wavePhase;
            SetVerticesDirty();
        }

        internal static float EvaluateWaveV(float u, float baseV, float amp, float ph)
        {
            if (amp <= 0.0001f || baseV <= 0.001f || baseV >= 0.999f) return baseV;
            // Smooth single rolling liquid swell (no choppy jagged double-peaks across the narrow tag!)
            float w = 0.78f * Mathf.Sin(u * 3.8f + ph) + 0.22f * Mathf.Sin(u * 6.2f - ph * 0.75f);
            return Mathf.Clamp01(baseV + amp * w);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (fillV <= 0.001f || sprite == null) return;

            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0.5f || rect.height <= 0.5f) return;

            Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            Color32 col = color;

            if (fillV >= 0.999f || waveAmp <= 0.0001f)
            {
                float topY = rect.yMin + rect.height * fillV;
                float topV = Mathf.Lerp(uv.y, uv.w, fillV);
                vh.AddVert(new Vector3(rect.xMin, rect.yMin), col, new Vector2(uv.x, uv.y));
                vh.AddVert(new Vector3(rect.xMin, topY), col, new Vector2(uv.x, topV));
                vh.AddVert(new Vector3(rect.xMax, topY), col, new Vector2(uv.z, topV));
                vh.AddVert(new Vector3(rect.xMax, rect.yMin), col, new Vector2(uv.z, uv.y));
                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(0, 2, 3);
                return;
            }

            for (int i = 0; i <= Segments; i++)
            {
                float u = (float)i / Segments;
                float x = rect.xMin + rect.width * u;
                float vTop = EvaluateWaveV(u, fillV, waveAmp, phase);
                float yTop = rect.yMin + rect.height * vTop;
                float texU = Mathf.Lerp(uv.x, uv.z, u);
                float texVTop = Mathf.Lerp(uv.y, uv.w, vTop);

                vh.AddVert(new Vector3(x, rect.yMin), col, new Vector2(texU, uv.y));
                vh.AddVert(new Vector3(x, yTop), col, new Vector2(texU, texVTop));

                if (i > 0)
                {
                    int b0 = (i - 1) * 2;
                    int t0 = b0 + 1;
                    int b1 = i * 2;
                    int t1 = b1 + 1;
                    vh.AddTriangle(b0, t0, t1);
                    vh.AddTriangle(b0, t1, b1);
                }
            }
        }
    }

    // Masked inside FLASH_SALE_MASK: adds 3D back-wave slosh depth, crisp glossy cream-white curved meniscus foam,
    // moving diagonal glass shimmer sweep, and tiny gently rising bubbles inside the filled liquid.
    public sealed class SaleLiquidOverlayGraphic : MaskableGraphic
    {
        private const int Segments = 28;
        private float fillV, waveAmp, phase, timeSec;
        private bool animated;

        public void SetWave(float targetFillV, float amplitude, float wavePhase, float nowSec, bool isAnimated)
        {
            fillV = Mathf.Clamp01(targetFillV);
            waveAmp = amplitude;
            phase = wavePhase;
            timeSec = nowSec;
            animated = isAnimated;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!animated || fillV <= 0.03f || fillV >= 0.985f) return;

            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0.5f || rect.height <= 0.5f) return;

            // Stay strictly inside the glossy inner glass cavity (u = 0.12..0.88, v >= 0.085) with smooth wall feathering
            const float uMin = 0.12f, uMax = 0.88f, vMin = 0.085f;
            float backPhase = -phase * 0.72f + 2.1f;

            // 1. Subtle warm-amber back slosh crest strictly inside the cavity walls (gentle 3D liquid depth)
            Color32 backTopCol = new Color32(255, 194, 42, 92);
            Color32 backBotCol = new Color32(245, 152, 14, 0);
            for (int i = 0; i < Segments; i++)
            {
                float s0 = (float)i / Segments, s1 = (float)(i + 1) / Segments;
                float u0 = Mathf.Lerp(uMin, uMax, s0), u1 = Mathf.Lerp(uMin, uMax, s1);
                float f0 = SaleLiquidWaveGraphic.EvaluateWaveV(u0, fillV, waveAmp, phase);
                float f1 = SaleLiquidWaveGraphic.EvaluateWaveV(u1, fillV, waveAmp, phase);
                float b0 = Mathf.Max(f0, SaleLiquidWaveGraphic.EvaluateWaveV(u0, fillV + 0.005f, waveAmp * 0.85f, backPhase));
                float b1 = Mathf.Max(f1, SaleLiquidWaveGraphic.EvaluateWaveV(u1, fillV + 0.005f, waveAmp * 0.85f, backPhase));
                if (b0 <= f0 + 0.0004f && b1 <= f1 + 0.0004f) continue;

                float e0 = Mathf.Sin(s0 * Mathf.PI), e1 = Mathf.Sin(s1 * Mathf.PI);
                float x0 = rect.xMin + rect.width * u0, x1 = rect.xMin + rect.width * u1;
                AddQuad(vh,
                    new Vector2(x0, rect.yMin + rect.height * f0),
                    new Vector2(x0, rect.yMin + rect.height * b0),
                    new Vector2(x1, rect.yMin + rect.height * b1),
                    new Vector2(x1, rect.yMin + rect.height * f1),
                    backBotCol, WithAlpha(backTopCol, e0), WithAlpha(backTopCol, e1), backBotCol);
            }

            // 2. Sleek diagonal glass shimmer sweeping smoothly inside the filled golden cavity
            float sweepCycle = (timeSec * 0.42f) % 1.85f;
            if (sweepCycle < 1.0f)
            {
                float cx = Mathf.Lerp(-0.25f, 1.25f, sweepCycle);
                float halfBand = 0.13f;
                Color32 shPeak = new Color32(255, 252, 224, 68);
                for (int i = 0; i < Segments; i++)
                {
                    float s0 = (float)i / Segments, s1 = (float)(i + 1) / Segments;
                    float u0 = Mathf.Lerp(uMin, uMax, s0), u1 = Mathf.Lerp(uMin, uMax, s1);
                    float f0 = SaleLiquidWaveGraphic.EvaluateWaveV(u0, fillV, waveAmp, phase);
                    float f1 = SaleLiquidWaveGraphic.EvaluateWaveV(u1, fillV, waveAmp, phase);
                    if (f0 <= vMin + 0.01f && f1 <= vMin + 0.01f) continue;

                    float e0 = Mathf.Sin(s0 * Mathf.PI), e1 = Mathf.Sin(s1 * Mathf.PI);
                    float x0 = rect.xMin + rect.width * u0, x1 = rect.xMin + rect.width * u1;
                    float yBot = rect.yMin + rect.height * vMin;
                    float yTop0 = rect.yMin + rect.height * Mathf.Max(vMin, f0);
                    float yTop1 = rect.yMin + rect.height * Mathf.Max(vMin, f1);

                    float aBot0 = ShimmerAlpha(u0, vMin, cx, halfBand) * e0;
                    float aBot1 = ShimmerAlpha(u1, vMin, cx, halfBand) * e1;
                    float aTop0 = ShimmerAlpha(u0, f0, cx, halfBand) * e0;
                    float aTop1 = ShimmerAlpha(u1, f1, cx, halfBand) * e1;
                    if (aBot0 + aBot1 + aTop0 + aTop1 <= 0.01f) continue;

                    AddQuad(vh,
                        new Vector2(x0, yBot), new Vector2(x0, yTop0), new Vector2(x1, yTop1), new Vector2(x1, yBot),
                        WithAlpha(shPeak, aBot0), WithAlpha(shPeak, aTop0), WithAlpha(shPeak, aTop1), WithAlpha(shPeak, aBot1));
                }
            }

            // 3. Soft feathered golden surface sheen strictly inside the cavity walls
            float glowH = rect.height * 0.024f;
            Color32 glowTop = new Color32(255, 244, 156, 108);
            Color32 glowBot = new Color32(255, 206, 56, 0);
            for (int i = 0; i < Segments; i++)
            {
                float s0 = (float)i / Segments, s1 = (float)(i + 1) / Segments;
                float u0 = Mathf.Lerp(uMin, uMax, s0), u1 = Mathf.Lerp(uMin, uMax, s1);
                float e0 = Mathf.Sin(s0 * Mathf.PI), e1 = Mathf.Sin(s1 * Mathf.PI);
                float x0 = rect.xMin + rect.width * u0, x1 = rect.xMin + rect.width * u1;
                float y0 = rect.yMin + rect.height * SaleLiquidWaveGraphic.EvaluateWaveV(u0, fillV, waveAmp, phase);
                float y1 = rect.yMin + rect.height * SaleLiquidWaveGraphic.EvaluateWaveV(u1, fillV, waveAmp, phase);

                AddQuad(vh,
                    new Vector2(x0, y0 - glowH), new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(x1, y1 - glowH),
                    glowBot, WithAlpha(glowTop, e0), WithAlpha(glowTop, e1), glowBot);
            }

            // 4. Four tiny softly rising bubbles strictly inside the inner golden liquid
            float[] bubbleU = { 0.28f, 0.46f, 0.62f, 0.74f };
            float[] bubbleSpd = { 0.30f, 0.24f, 0.34f, 0.27f };
            float[] bubbleOff = { 0.00f, 0.37f, 0.64f, 0.85f };
            float[] bubbleR = { 0.024f, 0.020f, 0.027f, 0.019f };
            for (int b = 0; b < 4; b++)
            {
                float progress = (timeSec * bubbleSpd[b] + bubbleOff[b]) % 1f;
                float u = bubbleU[b] + Mathf.Sin(progress * Mathf.PI * 2f + b) * 0.018f;
                float maxV = SaleLiquidWaveGraphic.EvaluateWaveV(u, fillV, waveAmp, phase) - 0.03f;
                if (maxV <= 0.12f) continue;
                float v = Mathf.Lerp(0.10f, maxV, progress);
                float fade = Mathf.Sin(progress * Mathf.PI);
                float cx = rect.xMin + rect.width * u;
                float cy = rect.yMin + rect.height * v;
                float rad = rect.width * bubbleR[b] * (0.75f + 0.30f * progress);
                AddDisc(vh, cx, cy, rad, new Color32(255, 252, 224, (byte)Mathf.RoundToInt(fade * 130f)));
            }
        }

        private static float ShimmerAlpha(float u, float v, float cx, float halfBand)
        {
            float diag = u - v * 0.55f;
            float d = Mathf.Abs(diag - cx) / halfBand;
            if (d >= 1f) return 0f;
            float s = 1f - d;
            return s * s;
        }

        private static Color32 WithAlpha(Color32 baseCol, float factor)
        {
            return new Color32(baseCol.r, baseCol.g, baseCol.b, (byte)Mathf.RoundToInt(baseCol.a * Mathf.Clamp01(factor)));
        }

        private static void AddQuad(VertexHelper vh, Vector2 bl, Vector2 tl, Vector2 tr, Vector2 br,
            Color32 cbl, Color32 ctl, Color32 ctr, Color32 cbr)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(bl, cbl, Vector2.zero);
            vh.AddVert(tl, ctl, Vector2.zero);
            vh.AddVert(tr, ctr, Vector2.zero);
            vh.AddVert(br, cbr, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddDisc(VertexHelper vh, float cx, float cy, float r, Color32 col)
        {
            const int sides = 8;
            int center = vh.currentVertCount;
            vh.AddVert(new Vector3(cx, cy), col, Vector2.zero);
            Color32 rim = new Color32(col.r, col.g, col.b, (byte)(col.a / 2));
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                vh.AddVert(new Vector3(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r), rim, Vector2.zero);
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                vh.AddTriangle(center, center + 1 + i, center + 1 + next);
            }
        }
    }

    // Continuous 2-pass Quadratic Bezier tapered ribbon (vivid Orange-Red contrast rim + blinding White-Gold inner core)
    // so energy arcs read razor-sharp even across bright pastel white-lavender supermarket ceilings!
    public sealed class SaleRibbonGraphic : MaskableGraphic
    {
        private Vector2 p0, p1, p2;
        private float uStart, uEnd, maxHalfW, rimPad, alpha;
        private Color32 rimColor, coreColor;
        private bool visible;

        public void SetRibbon(Vector2 a, Vector2 b, Vector2 c, float startU, float endU,
            float widthPx, float rimPadPx, Color32 rimCol, Color32 coreCol, float aFactor)
        {
            p0 = a; p1 = b; p2 = c;
            uStart = Mathf.Clamp01(startU);
            uEnd = Mathf.Clamp01(endU);
            maxHalfW = Mathf.Max(1f, widthPx * 0.5f);
            rimPad = Mathf.Max(0f, rimPadPx);
            rimColor = rimCol;
            coreColor = coreCol;
            alpha = Mathf.Clamp01(aFactor);
            visible = alpha > 0.01f && (uEnd - uStart) > 0.004f;
            SetVerticesDirty();
        }

        public static Vector2 EvalBezier(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float inv = 1f - t;
            return inv * inv * a + 2f * inv * t * b + t * t * c;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!visible) return;
            const int segs = 14;
            var pts = new Vector2[segs + 1];
            var norms = new Vector2[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float u = Mathf.Lerp(uStart, uEnd, (float)i / segs);
                pts[i] = EvalBezier(p0, p1, p2, u);
            }
            for (int i = 0; i <= segs; i++)
            {
                Vector2 tan = i == 0 ? (pts[1] - pts[0])
                    : (i == segs ? (pts[segs] - pts[segs - 1]) : (pts[i + 1] - pts[i - 1]));
                if (tan.sqrMagnitude < 1e-5f) tan = Vector2.right;
                tan.Normalize();
                norms[i] = new Vector2(-tan.y, tan.x);
            }

            // Pass 1: Vivid Orange-Red outer rim
            AddStrip(vh, pts, norms, maxHalfW + rimPad, 0.25f, new Color32(rimColor.r, rimColor.g, rimColor.b,
                (byte)Mathf.RoundToInt(rimColor.a * alpha)));
            // Pass 2: Blinding White-Gold inner core
            AddStrip(vh, pts, norms, maxHalfW, 0.14f, new Color32(coreColor.r, coreColor.g, coreColor.b,
                (byte)Mathf.RoundToInt(coreColor.a * alpha)));
        }

        private static void AddStrip(VertexHelper vh, Vector2[] pts, Vector2[] norms, float halfW, float tailFrac, Color32 col)
        {
            int n = pts.Length;
            int baseIdx = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                float hw = halfW * Mathf.Lerp(tailFrac, 1f, f);
                // Taper softly at the very leading tip so it seats smoothly under the star head
                if (f > 0.92f) hw *= Mathf.Lerp(1f, 0.65f, (f - 0.92f) / 0.08f);
                Color32 c = new Color32(col.r, col.g, col.b, (byte)Mathf.RoundToInt(col.a * Mathf.Lerp(0.15f, 1f, f)));
                vh.AddVert(pts[i] - norms[i] * hw, c, Vector2.zero);
                vh.AddVert(pts[i] + norms[i] * hw, c, Vector2.zero);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int v0 = baseIdx + i * 2;
                vh.AddTriangle(v0, v0 + 1, v0 + 3);
                vh.AddTriangle(v0, v0 + 3, v0 + 2);
            }
        }
    }

    // Crisp 3-layer zigzag FLASH lightning bolt (vivid Orange-Red outer rim + Gold mid + blinding White core)
    // striking directly from the FLASH SALE tag onto each target SOLD OUT cell!
    public sealed class SaleZapGraphic : MaskableGraphic
    {
        private Vector2 pStart, pEnd;
        private float progress, widthPx, jagScale, alpha;
        private bool visible;

        public void SetZap(Vector2 start, Vector2 end, float drawProg, float wPx, float jag, float a)
        {
            pStart = start;
            pEnd = end;
            progress = Mathf.Clamp01(drawProg);
            widthPx = Mathf.Max(2f, wPx);
            jagScale = jag;
            alpha = Mathf.Clamp01(a);
            visible = alpha > 0.01f && progress > 0.02f;
            SetVerticesDirty();
        }

        public void ClearZap()
        {
            if (!visible) return;
            visible = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!visible) return;

            Vector2 d = pEnd - pStart;
            Vector2 perp = new Vector2(-d.y, d.x) * (0.085f * jagScale);
            var full = new[]
            {
                pStart,
                Vector2.Lerp(pStart, pEnd, 0.34f) + perp,
                Vector2.Lerp(pStart, pEnd, 0.67f) - perp * 0.92f,
                pEnd
            };

            // Clip polyline smoothly at current draw progress (0..1 -> 3 segments)
            float scaled = progress * 3f;
            var pts = new List<Vector2>(4) { full[0] };
            for (int i = 0; i < 3; i++)
            {
                if (scaled >= i + 1f) pts.Add(full[i + 1]);
                else if (scaled > i) { pts.Add(Vector2.Lerp(full[i], full[i + 1], scaled - i)); break; }
            }
            if (pts.Count < 2) return;

            // 3 crisp stacked passes: Orange-Red glow rim -> Gold mid -> Razor White core
            AddPolyline(vh, pts, widthPx * 0.56f, new Color32(234, 88, 12, (byte)Mathf.RoundToInt(238f * alpha)));
            AddPolyline(vh, pts, widthPx * 0.34f, new Color32(250, 204, 21, (byte)Mathf.RoundToInt(250f * alpha)));
            AddPolyline(vh, pts, widthPx * 0.16f, new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha)));
        }

        private static void AddPolyline(VertexHelper vh, List<Vector2> pts, float halfW, Color32 col)
        {
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                Vector2 dir = b - a;
                if (dir.sqrMagnitude < 1e-4f) continue;
                dir.Normalize();
                Vector2 n = new Vector2(-dir.y, dir.x) * halfW;
                Vector2 ext = dir * (halfW * 0.45f); // clean miter overlap at zigzag joints
                int idx = vh.currentVertCount;
                vh.AddVert(a - ext - n, col, Vector2.zero);
                vh.AddVert(a - ext + n, col, Vector2.zero);
                vh.AddVert(b + ext + n, col, Vector2.zero);
                vh.AddVert(b + ext - n, col, Vector2.zero);
                vh.AddTriangle(idx, idx + 1, idx + 2);
                vh.AddTriangle(idx, idx + 2, idx + 3);
            }
        }
    }
}
