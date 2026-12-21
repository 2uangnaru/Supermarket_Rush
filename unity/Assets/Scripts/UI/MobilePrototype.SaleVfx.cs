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
        private const float SaleSwellIntactDuration = 0.32f;
        private const float SaleSwellShatterDuration = 0.36f;
        private const float SaleExplosionBeatDuration = 0.06f;
        private const float SaleColumnBeamDuration = 0.22f;
        private const float SaleColumnBeamStagger = 0.025f;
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
        private static Sprite cachedSaleGlowSprite;
        private static Sprite cachedSalePopBadgeSprite;

        private RectTransform saleTagRoot, saleTagBody, saleTagFillEdge;
        private Image saleTagGlow, saleTagGray, saleTagGold, saleTagFlashOverlay, saleTagCountGoldMask;
        private SaleLiquidWaveGraphic saleLiquidFill;
        private SaleLiquidOverlayGraphic saleLiquidOverlay;
        private TMP_Text saleTagCount, saleTagCountGold;
        private bool? saleTagCountInactive;
        private bool? saleTagBrokenVisual;
        private Image saleTrailImg, saleBoardFlashImg;
        private readonly List<Image> saleSparkles = new List<Image>();
        private readonly List<Image> saleRefillStreaks = new List<Image>();
        private readonly List<GameObject> activeSaleBurstObjects = new List<GameObject>();
        private readonly List<Coroutine> saleBurstCoroutines = new List<Coroutine>();
        private Coroutine saleChargeCoroutine, saleImpactCoroutine, saleSwayCoroutine;
        private float displayedSaleFill;
        private float saleWaveSlosh;
        private int saleWaveStartTurn;
        private bool saleBurstActive;
        private bool salePopBadgeActive;

        private void BuildSaleTag(RectTransform headerPanel)
        {
            // Hanging price tag right of Shopping List, cleanly below Settings (~66-74px wide on 390x844)
            var box = GameplayHudLayout.SaleTagBox;
            saleTagRoot = Panel(headerPanel, VisualIds.SaleTracker, Color.clear, false);
            Stretch(saleTagRoot, box.X0, box.Y0, box.X1, box.Y1);
            VisualSlot.Mark(saleTagRoot, VisualIds.SaleTracker);

            // Rich golden bloom behind tag (idle charging aura + impact flash + 100% burst)
            saleTagGlow = SpriteSlot(saleTagRoot, VisualIds.VfxSaleBurst, -.56f, -.40f, 1.56f, 1.32f);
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

        private void ApplySaleWaveReset(int wavesRemaining)
        {
            if (saleTagRoot == null || !saleTagRoot.gameObject.activeSelf) return;
            int clamped = Math.Max(0, wavesRemaining);
            bool exhausted = clamped <= 0;
            bool broken = exhausted && level != null && RuleEngine.HasSale(level);
            SetSaleCountText(clamped.ToString());
            ApplySaleBodySprite(broken);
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

        private void RenderSaleTracker(bool animateCharge = false)
        {
            if (saleTagRoot == null) return;
            // Progression Display Level (1-based) governs tag visibility; RuleEngine.HasSale governs charging/VFX.
            int displayLevel = levelIndex + 1;
            bool showSaleTag = level != null && state != null && displayLevel >= SaleTagFirstDisplayLevel;
            bool hasSale = level != null && state != null && RuleEngine.HasSale(level);

            if (goals != null)
            {
                var shopBox = showSaleTag ? GameplayHudLayout.ShoppingListBox : GameplayHudLayout.ShoppingListCenteredBox;
                Stretch(goals, shopBox.X0, shopBox.Y0, shopBox.X1, shopBox.Y1);
            }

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
            bool broken = hasSale && left <= 0;

            SetSaleCountText((inactive ? 0 : left).ToString());
            ApplySaleBodySprite(broken);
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

        // Fired the exact instant the golden Match Comet hits the FLASH SALE tag:
        // flashes glow + inner white-gold gleam + pops & tilts tag + bursts 6 gold sparkles + rises gold fill IMMEDIATELY.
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
            saleBurstCoroutines.Add(StartCoroutine(SpawnSaleImpactSparkles(center, 8, 0.42f, expectedEpoch)));

            if (saleTagGlow != null) saleTagGlow.enabled = true;
            if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = true;

            const float dur = 0.40f;
            for (float t = 0f; t < dur && expectedEpoch == visualEpoch && !saleBurstActive; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float pop = Mathf.Sin(p * Mathf.PI);
                saleTagBody.localScale = Vector3.one * (1f + 0.22f * pop);
                float tilt = Mathf.Sin(p * Mathf.PI * 2f) * 9.5f * (1f - p);
                saleTagBody.localRotation = Quaternion.Euler(0f, 0f, tilt);
                if (saleTagGlow != null) saleTagGlow.color = new Color(1f, 0.88f, 0.24f, pop);
                if (saleTagFlashOverlay != null) saleTagFlashOverlay.color = new Color(1f, 0.99f, 0.90f, pop * 0.72f);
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

        private IEnumerator SaleSweep(int epoch, int wavesRemainingAfter, ItemMotion[] drops)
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
            // - Remaining waves > 0: swell 1.38x + shake -> intact energy discharge burst (2 shockwaves + 12 sparkles).
            // - Final wave (0 left): V1 mega swell 1.50x + shake -> full shatter (2 shockwaves + 12 golden shards + 16 sparkles)
            //   and immediately swaps tag to FLASH_SALE_BODY_BROKEN (Kiểu 2) swaying naturally on the pin!
            if (saleTagRoot != null && saleTagRoot.gameObject.activeSelf && saleTagBody != null)
            {
                float startFill = displayedSaleFill;
                float swellDur = finalWaveShatter ? SaleSwellShatterDuration : SaleSwellIntactDuration;
                float peakScale = finalWaveShatter ? 1.50f : 1.38f;
                float shakeAmp = (finalWaveShatter ? 10.0f : 6.2f) * Mathf.Max(0.8f, layout.CellSize / 85f);

                if (saleTagGlow != null) saleTagGlow.enabled = true;
                if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = true;

                for (float t = 0f; t < swellDur && epoch == visualEpoch; t += Time.unscaledDeltaTime)
                {
                    float p = Mathf.Clamp01(t / swellDur);
                    float easeOut = 1f - (1f - p) * (1f - p) * (1f - p);
                    SetSaleFillVisual(Mathf.Lerp(startFill, 1f, Mathf.Clamp01(p * 2.2f)), Time.unscaledTime * 8.5f, 1f);

                    float sc = Mathf.Lerp(1f, peakScale, easeOut);
                    saleTagBody.localScale = Vector3.one * sc;
                    float jitter = p * p * shakeAmp;
                    saleTagBody.anchoredPosition = new Vector2(
                        Mathf.Sin(p * Mathf.PI * 15f) * jitter,
                        Mathf.Cos(p * Mathf.PI * 13f) * jitter * 0.65f);
                    saleTagBody.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p * Mathf.PI * 11f) * (finalWaveShatter ? 8.5f : 5.5f) * p);

                    if (saleTagGlow != null)
                        saleTagGlow.color = new Color(1f, 0.88f, 0.26f, Mathf.Lerp(0.55f, 1f, p));
                    if (saleTagFlashOverlay != null)
                        saleTagFlashOverlay.color = new Color(1f, 0.99f, 0.92f, Mathf.Pow(p, 1.8f) * (finalWaveShatter ? 0.94f : 0.78f));
                    yield return null;
                }

                if (epoch == visualEpoch)
                {
                    saleTagBody.anchoredPosition = Vector2.zero;
                    Vector3 blastCenter = saleTagRoot.position;
                    saleBurstCoroutines.Add(StartCoroutine(PlaySaleExplosionVfx(blastCenter, finalWaveShatter, epoch)));
                    TriggerBoardShake(finalWaveShatter ? 6.2f : 4.0f, 0.24f, epoch);

                    if (finalWaveShatter)
                    {
                        // Instantly crack/chip into Kiểu 2 broken remnant with muted "0" swinging boldly from the blast!
                        SetSaleFillVisual(0f);
                        SetSaleCountText("0");
                        ApplySaleBodySprite(true);
                        saleTagGray.color = SaleExhaustedTint;
                        ApplySaleCountStyle(true);
                        saleTagBody.localScale = Vector3.one;
                        if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = false;
                        saleSwayCoroutine = StartCoroutine(AnimateSalePendulumSway(22f, 1.45f, epoch));
                    }
                    else
                    {
                        // Intact energy discharge: elastic recoil pop + lively sway (tag never disappears!)
                        SetSaleFillVisual(1f);
                        if (saleTagFlashOverlay != null) saleTagFlashOverlay.enabled = false;
                        saleSwayCoroutine = StartCoroutine(AnimateSaleRecoilAndSway(peakScale, epoch));
                    }

                    // Crisp 0.06s beat right at detonation before launching Opt 1 column beams directly into the board!
                    for (float bt = 0f; bt < SaleExplosionBeatDuration && epoch == visualEpoch; bt += Time.unscaledDeltaTime)
                        yield return null;
                }
            }

            // === Phase C (Opt 1 - Chùm tia cột): Fan of sleek golden-peach energy arcs directly to target columns ===
            var targetCols = new List<int>(level.columns);
            if (drops != null)
            {
                for (int k = 0; k < drops.Length; k++)
                {
                    int col = drops[k].To % level.columns;
                    if (col >= 0 && col < level.columns && !targetCols.Contains(col))
                        targetCols.Add(col);
                }
            }
            if (targetCols.Count == 0) targetCols.Add(level.columns / 2);
            // Sort right-to-left so columns closest to the top-right FLASH SALE tag ignite first!
            targetCols.Sort((a, b) => b.CompareTo(a));

            Vector3 boardLeft = tileImages[0].rectTransform.position;
            Vector3 boardRight = tileImages[level.columns - 1].rectTransform.position;
            Vector3 boardCenterTop = (boardLeft + boardRight) * 0.5f;
            float unitPx = layout.CellSize * canvas.scaleFactor;
            Vector3 origin = saleTagRoot != null && saleTagRoot.gameObject.activeSelf
                ? saleTagRoot.position
                : boardCenterTop + Vector3.up * (unitPx * 1.4f);

            if (flightLayer != null && epoch == visualEpoch)
            {
                const int dotsPerBeam = 8;
                var orbSp = GetSaleOrbSprite();
                var glowSp = GetSaleGlowSprite();
                int beamCount = targetCols.Count;
                var beamDots = new Image[beamCount, dotsPerBeam];
                var colBlooms = new Image[beamCount];
                var targets = new Vector3[beamCount];
                var controls = new Vector3[beamCount];
                var createdBeams = new List<GameObject>(beamCount * (dotsPerBeam + 1));

                for (int b = 0; b < beamCount; b++)
                {
                    int col = targetCols[b];
                    Vector3 dst = tileImages[col].rectTransform.position + Vector3.up * (unitPx * 0.44f);
                    targets[b] = dst;
                    float archLift = unitPx * (0.28f + 0.10f * b);
                    controls[b] = new Vector3(
                        Mathf.Lerp(origin.x, dst.x, 0.46f),
                        Mathf.Max(origin.y, dst.y) + archLift * 0.25f - (origin.y - dst.y) * 0.16f,
                        origin.z);

                    for (int d = 0; d < dotsPerBeam; d++)
                    {
                        var r = Panel(flightLayer, "SaleColBeam_" + b + "_" + d, Color.white);
                        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                        var img = r.GetComponent<Image>();
                        img.sprite = orbSp;
                        img.preserveAspect = true;
                        img.enabled = false;
                        r.SetAsLastSibling();
                        beamDots[b, d] = img;
                        createdBeams.Add(r.gameObject);
                        activeSaleBurstObjects.Add(r.gameObject);
                    }

                    var br = Panel(flightLayer, "SaleColBloom_" + b, Color.clear);
                    br.anchorMin = br.anchorMax = br.pivot = new Vector2(.5f, .5f);
                    br.position = dst;
                    var bImg = br.GetComponent<Image>();
                    bImg.sprite = glowSp;
                    bImg.preserveAspect = true;
                    bImg.enabled = false;
                    br.SetAsLastSibling();
                    colBlooms[b] = bImg;
                    createdBeams.Add(br.gameObject);
                    activeSaleBurstObjects.Add(br.gameObject);
                }

                float totalBeamTime = SaleColumnBeamDuration + Mathf.Min(3, beamCount - 1) * SaleColumnBeamStagger;
                float stagger = beamCount > 1 ? Mathf.Min(SaleColumnBeamStagger, 0.08f / (beamCount - 1)) : 0f;

                for (float t = 0f; t < totalBeamTime && epoch == visualEpoch; t += Time.unscaledDeltaTime)
                {
                    float overallP = Mathf.Clamp01(t / totalBeamTime);
                    if (saleTagGlow != null && saleTagGlow.enabled)
                        saleTagGlow.color = new Color(1f, 0.90f, 0.45f, (1f - overallP) * 0.85f);

                    for (int b = 0; b < beamCount; b++)
                    {
                        float delay = b * stagger;
                        float p = Mathf.Clamp01((t - delay) / SaleColumnBeamDuration);
                        if (p <= 0f) continue;

                        float ease = 1f - (1f - p) * (1f - p); // snappy fast launch into column
                        float headFade = p > 0.84f ? Mathf.Clamp01((1f - p) / 0.16f) : Mathf.Clamp01(p * 7f);

                        for (int d = 0; d < dotsPerBeam; d++)
                        {
                            var img = beamDots[b, d];
                            if (img == null) continue;
                            float frac = (float)d / (dotsPerBeam - 1);
                            float lag = Mathf.Clamp01(ease - frac * 0.34f);
                            if (lag <= 0.001f || headFade <= 0.01f)
                            {
                                img.enabled = false;
                                continue;
                            }
                            img.enabled = true;
                            img.rectTransform.position = QuadraticBezier(origin, controls[b], targets[b], lag);
                            float sz = layout.CellSize * (d == 0 ? 0.56f : Mathf.Lerp(0.42f, 0.16f, frac));
                            img.rectTransform.sizeDelta = new Vector2(sz, sz);
                            Color colTint = d == 0
                                ? new Color(1f, 0.99f, 0.92f, headFade)
                                : Color.Lerp(new Color(1f, 0.88f, 0.32f, headFade * 0.92f),
                                             new Color(0.98f, 0.62f, 0.78f, headFade * 0.55f), frac);
                            img.color = colTint;
                        }

                        var bloom = colBlooms[b];
                        if (bloom != null)
                        {
                            if (p >= 0.70f)
                            {
                                float ip = Mathf.Clamp01((p - 0.70f) / 0.30f);
                                bloom.enabled = true;
                                float bSz = layout.CellSize * Mathf.Lerp(0.65f, 1.85f, 1f - (1f - ip) * (1f - ip));
                                bloom.rectTransform.sizeDelta = new Vector2(bSz, bSz);
                                bloom.color = new Color(1f, 0.96f, 0.74f, Mathf.Sin(ip * Mathf.PI) * 0.95f);
                            }
                            else
                            {
                                bloom.enabled = false;
                            }
                        }
                    }

                    yield return null;
                }

                foreach (var go in createdBeams)
                {
                    if (go != null)
                    {
                        activeSaleBurstObjects.Remove(go);
                        Destroy(go);
                    }
                }
                if (saleTagGlow != null) saleTagGlow.enabled = false;
            }

            // === Phase C.2 (Parallel): Warm Gold-Coral-Pink Supermarket "FLASH SALE!" Pop Badge ===
            // Runs IN PARALLEL with item drop (does NOT block!) so items fall the instant the beams hit!
            if (epoch == visualEpoch && flightLayer != null)
            {
                saleBurstCoroutines.Add(StartCoroutine(PlaySalePopBadge(epoch, sweepDuration)));
            }
        }

        private IEnumerator PlaySalePopBadge(int expectedEpoch, float duration)
        {
            if (flightLayer == null || tileImages.Count == 0 || duration <= 0f) yield break;

            if (saleBanner == null)
            {
                saleBanner = Panel(flightLayer, VisualIds.SaleSweep, Color.white);
                saleBanner.anchorMin = saleBanner.anchorMax = saleBanner.pivot = new Vector2(.5f, .5f);
                VisualSlot.Mark(saleBanner, VisualIds.SaleSweep);
                var img = saleBanner.GetComponent<Image>();
                img.sprite = GetSalePopBadgeSprite();
                img.preserveAspect = true;
                img.color = Color.white;
                var caption = Label(saleBanner, "SaleSweepText", TypographyPresetId.FlashSale,
                    "FLASH SALE!",
                    outline: new Color32(131, 24, 67, 255),
                    color: TypographyPalette.TextWhite,
                    maxSize: 52f);
                typography.Apply(caption, TypographyPresetId.FlashSale,
                    outlineOverride: new Color32(131, 24, 67, 255),
                    colorOverride: TypographyPalette.TextWhite,
                    shadowOverride: new Color32(92, 16, 48, 170),
                    outlineWidthOverride: 0.24f,
                    faceDilateOverride: 0.08f,
                    maxSizeOverride: 52f);
                Stretch(caption.rectTransform, 0.08f, 0.14f, 0.92f, 0.88f);
            }
            else
            {
                // Ensure existing banner uses the cohesive Opt 1 warm supermarket pill art
                var img = saleBanner.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = GetSalePopBadgeSprite();
                    img.preserveAspect = true;
                }
                var caption = saleBanner.GetComponentInChildren<TMP_Text>();
                if (caption != null) caption.text = "FLASH SALE!";
            }

            var bannerImg = saleBanner.GetComponent<Image>();
            var bannerLabel = saleBanner.GetComponentInChildren<TMP_Text>();
            float bannerW = layout.CellSize * Mathf.Min(Mathf.Max(level.columns * 0.72f, 2.8f), 3.65f);
            saleBanner.sizeDelta = new Vector2(bannerW, bannerW * (96f / 320f));

            Vector3 boardLeft = tileImages[0].rectTransform.position;
            Vector3 boardRight = tileImages[level.columns - 1].rectTransform.position;
            Vector3 centerPos = (boardLeft + boardRight) * 0.5f + Vector3.down * (layout.CellSize * canvas.scaleFactor * 0.12f);

            salePopBadgeActive = true;
            saleBanner.gameObject.SetActive(true);
            saleBanner.SetAsLastSibling();

            for (float elapsed = 0f; elapsed < duration && expectedEpoch == visualEpoch; elapsed += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(elapsed / duration);
                float inP = Mathf.Clamp01(p / 0.22f);
                float outP = Mathf.Clamp01((1f - p) / 0.24f);
                float alpha = Mathf.Min(inP, outP);

                float q = inP - 1f;
                float popBack = 1f + 2.1f * q * q * q + 1.1f * q * q;
                float sc = p < 0.22f
                    ? Mathf.Lerp(0.45f, 1f, popBack)
                    : (p > 0.76f ? Mathf.Lerp(1f, 0.88f, 1f - outP) : 1f + Mathf.Sin(p * Mathf.PI) * 0.05f);

                float lift = Mathf.Lerp(-8f, 6f, p) * canvas.scaleFactor;
                saleBanner.position = centerPos + new Vector3(0f, lift, 0f);
                saleBanner.localScale = Vector3.one * sc;

                if (bannerImg != null) bannerImg.color = new Color(1f, 1f, 1f, alpha);
                if (bannerLabel != null) bannerLabel.alpha = alpha;
                yield return null;
            }

            salePopBadgeActive = false;
            if (saleBanner != null)
            {
                saleBanner.localScale = Vector3.one;
                saleBanner.gameObject.SetActive(false);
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
            var ringRect = Panel(flightLayer, "SaleLandRing", new Color(1f, 0.94f, 0.56f, 0.92f));
            ringRect.anchorMin = ringRect.anchorMax = ringRect.pivot = new Vector2(.5f, .5f);
            ringRect.position = center;
            var ringImg = ringRect.GetComponent<Image>();
            ringImg.sprite = GetSaleRingSprite();
            ringRect.SetAsLastSibling();
            activeSaleBurstObjects.Add(ringRect.gameObject);

            const int sparkCount = 4;
            var sparks = new Image[sparkCount];
            var orbSp = GetSaleOrbSprite();
            for (int i = 0; i < sparkCount; i++)
            {
                var r = Panel(flightLayer, "SaleLandSpark_" + i, new Color(1f, 0.98f, 0.82f, 1f));
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                r.position = center;
                var img = r.GetComponent<Image>();
                img.sprite = orbSp;
                img.preserveAspect = true;
                r.SetAsLastSibling();
                sparks[i] = img;
                activeSaleBurstObjects.Add(r.gameObject);
            }

            const float dur = 0.28f;
            float spread = layout.CellSize * canvas.scaleFactor * 0.54f;
            float sparkBase = layout.CellSize * 0.28f;

            for (float t = 0f; t < dur && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p);
                float a = Mathf.Clamp01(1f - p);

                if (ringImg != null)
                {
                    float rSz = layout.CellSize * Mathf.Lerp(0.28f, 1.12f, ease);
                    ringImg.rectTransform.sizeDelta = new Vector2(rSz, rSz);
                    ringImg.color = new Color(1f, 0.90f, 0.34f, a * 0.90f);
                }

                for (int i = 0; i < sparkCount; i++)
                {
                    if (sparks[i] == null) continue;
                    float ang = (i / (float)sparkCount) * Mathf.PI * 2f + 0.55f;
                    float dist = spread * (0.18f + 0.82f * ease);
                    sparks[i].rectTransform.position = center + new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
                    float sz = sparkBase * Mathf.Lerp(1.1f, 0.25f, p);
                    sparks[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                    sparks[i].color = i % 2 == 0 ? new Color(1f, 0.99f, 0.88f, a) : new Color(1f, 0.82f, 0.24f, a);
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
            var ringRect = Panel(flightLayer, "SaleImpactRing", new Color(1f, 0.96f, 0.68f, 0.95f));
            ringRect.anchorMin = ringRect.anchorMax = ringRect.pivot = new Vector2(.5f, .5f);
            ringRect.position = center;
            var ringImg = ringRect.GetComponent<Image>();
            ringImg.sprite = GetSaleRingSprite();
            ringRect.SetAsLastSibling();
            activeSaleBurstObjects.Add(ringRect.gameObject);

            var imgs = new Image[count];
            float spread = layout.CellSize * canvas.scaleFactor * 0.95f;
            float baseSz = layout.CellSize * 0.48f;
            var orbSp = GetSaleOrbSprite();
            for (int i = 0; i < count; i++)
            {
                var r = Panel(flightLayer, "SaleImpactSpark_" + i, Gold);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                var img = r.GetComponent<Image>();
                img.sprite = i % 2 == 0 ? orbSp : (VisualSlot.Find(VisualIds.VfxSaleSparkle) ?? orbSp);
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
                    float rSz = layout.CellSize * Mathf.Lerp(0.55f, 2.05f, ease);
                    ringImg.rectTransform.sizeDelta = new Vector2(rSz, rSz);
                    ringImg.color = new Color(1f, 0.96f, 0.72f, a * 0.92f);
                }
                for (int i = 0; i < count; i++)
                {
                    if (imgs[i] == null) continue;
                    float ang = (i / (float)count) * Mathf.PI * 2f + 0.32f;
                    float dist = spread * (0.28f + 0.72f * ease);
                    imgs[i].rectTransform.position = center + new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
                    float sz = baseSz * Mathf.Lerp(1.22f, 0.35f, p);
                    imgs[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                    imgs[i].color = i % 2 == 0 ? new Color(1f, 0.99f, 0.88f, a) : new Color(1f, 0.78f, 0.16f, a);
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

        // V1 Full Explosion VFX:
        // - Always spawns 2 expanding golden-white shockwave rings + radiant center flash + 12/14 star-sparkles.
        // - When shatterShards == true (final wave -> Kiểu 2 broken tag), also launches 10 tumbling golden shards with gravity!
        private IEnumerator PlaySaleExplosionVfx(Vector3 center, bool shatterShards, int expectedEpoch)
        {
            if (flightLayer == null) yield break;
            var created = new List<GameObject>();
            var ringSprite = GetSaleRingSprite();
            var shardSprite = shatterShards ? GetSaleShardSprite() : null;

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

            // Blinding core flash + Double shockwave rings
            var flashBall = MakeObj("SaleBlastFlash", GetSaleOrbSprite(), new Color(1f, 0.99f, 0.90f, 1f));
            var ring1 = MakeObj("SaleBlastRing1", ringSprite, new Color(1f, 0.99f, 0.84f, 1f));
            var ring2 = MakeObj("SaleBlastRing2", ringSprite, new Color(1f, 0.74f, 0.12f, 0.96f));

            // Outward sparkling star burst
            int sparkCount = shatterShards ? 16 : 12;
            var sparks = new Image[sparkCount];
            var sparkAng = new float[sparkCount];
            var sparkDist = new float[sparkCount];
            var sparkSize = new float[sparkCount];
            float unitPx = layout.CellSize * canvas.scaleFactor;
            var orbSp = GetSaleOrbSprite();
            for (int i = 0; i < sparkCount; i++)
            {
                sparkAng[i] = (i / (float)sparkCount) * Mathf.PI * 2f + (i % 2 == 0 ? 0.08f : -0.08f);
                sparkDist[i] = unitPx * (shatterShards ? (1.35f + (i % 4) * 0.34f) : (1.10f + (i % 3) * 0.28f));
                sparkSize[i] = layout.CellSize * (0.46f + (i % 3) * 0.14f);
                var spImg = MakeObj("SaleBlastSpark_" + i, i % 2 == 0 ? orbSp : (VisualSlot.Find(VisualIds.VfxSaleSparkle) ?? orbSp), Gold);
                sparks[i] = spImg;
            }

            // 12 Bold High-Contrast Tumbling Golden Shards (only on final wave V1 shatter!)
            int shardCount = shatterShards ? 12 : 0;
            var shards = new Image[shardCount];
            var shardVx = new float[shardCount];
            var shardVy = new float[shardCount];
            var shardSpin = new float[shardCount];
            var shardW = new float[shardCount];
            var shardH = new float[shardCount];
            var shardCol = new Color[shardCount];
            for (int i = 0; i < shardCount; i++)
            {
                float ang = (i / (float)shardCount) * Mathf.PI * 2f + 0.12f;
                float spd = unitPx * (1.75f + (i % 3) * 0.65f);
                // Bias velocity slightly left so shards near the right phone bezel fan clearly across the visible HUD!
                shardVx[i] = Mathf.Cos(ang) * spd - unitPx * 0.42f;
                shardVy[i] = Mathf.Sin(ang) * spd + unitPx * 0.60f;
                shardSpin[i] = (i % 2 == 0 ? 1f : -1f) * (380f + (i % 4) * 150f);
                shardW[i] = layout.CellSize * (0.34f + (i % 3) * 0.12f);
                shardH[i] = layout.CellSize * (0.26f + ((i + 1) % 3) * 0.10f);
                shardCol[i] = i % 3 == 0
                    ? new Color(1f, 0.98f, 0.80f, 1f)
                    : (i % 3 == 1 ? new Color(1f, 0.88f, 0.28f, 1f) : new Color(1f, 0.74f, 0.16f, 1f));
                shards[i] = MakeObj("SaleBlastShard_" + i, shardSprite, shardCol[i]);
                shards[i].rectTransform.sizeDelta = new Vector2(shardW[i], shardH[i]);
            }

            const float dur = 0.76f;
            float gravity = unitPx * 3.2f;
            float maxRing1 = layout.CellSize * (shatterShards ? 4.20f : 3.50f);
            float maxRing2 = layout.CellSize * (shatterShards ? 3.05f : 2.50f);

            for (float t = 0f; t < dur && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / dur);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p);
                float a = Mathf.Clamp01(1f - p * p);

                // Core flash ball (first 0.24s)
                if (flashBall != null)
                {
                    if (p < 0.36f)
                    {
                        float fp = p / 0.36f;
                        float fsz = layout.CellSize * Mathf.Lerp(1.05f, 2.75f, 1f - (1f - fp) * (1f - fp));
                        flashBall.rectTransform.sizeDelta = new Vector2(fsz, fsz);
                        flashBall.color = new Color(1f, 0.99f, 0.88f, Mathf.Sin(fp * Mathf.PI));
                    }
                    else
                    {
                        flashBall.enabled = false;
                    }
                }

                // Double shockwave rings
                if (ring1 != null)
                {
                    float r1 = Mathf.Lerp(layout.CellSize * 0.72f, maxRing1, ease);
                    ring1.rectTransform.sizeDelta = new Vector2(r1, r1);
                    ring1.color = new Color(1f, 0.98f, 0.78f, a * 0.96f);
                }

                if (ring2 != null)
                {
                    float p2 = Mathf.Clamp01(p * 1.22f - 0.08f);
                    float e2 = 1f - (1f - p2) * (1f - p2) * (1f - p2);
                    float r2 = Mathf.Lerp(layout.CellSize * 0.45f, maxRing2, e2);
                    ring2.rectTransform.sizeDelta = new Vector2(r2, r2);
                    ring2.color = new Color(1f, 0.78f, 0.18f, a * 0.88f * (p2 > 0f ? 1f : 0f));
                }

                // Outward sparkling stars
                for (int i = 0; i < sparkCount; i++)
                {
                    if (sparks[i] == null) continue;
                    float dist = Mathf.Lerp(unitPx * 0.32f, sparkDist[i], ease);
                    sparks[i].rectTransform.position = center + new Vector3(Mathf.Cos(sparkAng[i]) * dist, Mathf.Sin(sparkAng[i]) * dist, 0f);
                    float sz = sparkSize[i] * (1f - p * 0.55f);
                    sparks[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                    sparks[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 180f : -180f) * p);
                    sparks[i].color = i % 2 == 0 ? new Color(1f, 0.99f, 0.88f, a) : new Color(1f, 0.82f, 0.24f, a);
                }

                // Gravity-tumbling golden shards
                for (int i = 0; i < shardCount; i++)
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
                    // Thick, unmistakable glowing shockwave ring band centered at r = 0.80
                    float band = Mathf.Clamp01(1f - Mathf.Abs(r - 0.80f) / 0.18f);
                    float alpha = Mathf.Pow(band, 0.75f);
                    px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedSaleRingSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return cachedSaleRingSprite;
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
                    // Glossy bright golden crystal shard with warm amber-gold edge (no muddy brown!)
                    float d = Mathf.Abs(u) * 0.86f + Mathf.Abs(v + u * 0.18f) * 1.06f;
                    float alpha = Mathf.Clamp01((0.94f - d) / 0.08f);
                    bool rim = d > 0.76f;
                    byte r = rim ? (byte)228 : (byte)255;
                    byte g = rim ? (byte)138 : (byte)Mathf.RoundToInt(Mathf.Lerp(232f, 255f, Mathf.Clamp01(1f - d)));
                    byte b = rim ? (byte)24 : (byte)Mathf.RoundToInt(Mathf.Lerp(186f, 250f, Mathf.Clamp01(1f - d)));
                    px[y * sz + x] = new Color32(r, g, b, (byte)Mathf.RoundToInt(alpha * 255f));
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

        private static Sprite GetSalePopBadgeSprite()
        {
            if (cachedSalePopBadgeSprite != null) return cachedSalePopBadgeSprite;
            const int w = 320, h = 96;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            float halfW = (w - 1) * 0.5f, halfH = (h - 1) * 0.5f;
            float innerHalfW = halfW - 44f;
            float pillR = 40f;
            float borderW = 6f;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1); // 0 bottom -> 1 top
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - halfW) - innerHalfW);
                    float dy = y - halfH;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    // Soft warm plum drop shadow slightly below pill
                    float sdy = (y + 3.5f) - halfH;
                    float sd = Mathf.Sqrt(dx * dx + sdy * sdy);
                    float shadowA = Mathf.Clamp01((pillR + 4.5f - sd) / 5.5f) * 0.30f;

                    float outerA = Mathf.Clamp01((pillR - d) / 1.8f);
                    if (outerA <= 0.001f)
                    {
                        px[y * w + x] = new Color32(74, 18, 52, (byte)Mathf.RoundToInt(shadowA * 255f));
                        continue;
                    }

                    // Crisp cream-white border matching Shopping List & Level Badge
                    float innerMask = Mathf.Clamp01((pillR - borderW - d) / 1.6f);
                    // Vertical Supermarket Gold -> Coral -> Rose-Pink gradient (top v=1 -> bottom v=0)
                    Color topCol = new Color(0.992f, 0.878f, 0.278f, 1f); // #FDE047
                    Color midCol = new Color(0.984f, 0.573f, 0.235f, 1f); // #FB923C
                    Color botCol = new Color(0.925f, 0.282f, 0.600f, 1f); // #EC4899
                    Color fill = v > 0.52f
                        ? Color.Lerp(midCol, topCol, Mathf.Clamp01((v - 0.52f) / 0.48f))
                        : Color.Lerp(botCol, midCol, Mathf.Clamp01(v / 0.52f));

                    // Glossy top sheen highlight inside upper third
                    float gloss = Mathf.Clamp01((v - 0.62f) / 0.24f) * Mathf.Clamp01((pillR - borderW - 4f - d) / 6f) * 0.34f;
                    fill = Color.Lerp(fill, Color.white, gloss);

                    Color borderCol = new Color(1f, 0.984f, 0.922f, 1f); // #FFFBEB
                    Color c = Color.Lerp(borderCol, fill, innerMask);
                    px[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt(c.r * 255f),
                        (byte)Mathf.RoundToInt(c.g * 255f),
                        (byte)Mathf.RoundToInt(c.b * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Max(outerA, shadowA) * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedSalePopBadgeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return cachedSalePopBadgeSprite;
        }

        private void ShowSaleRefillStreaks(ItemMotion[] drops, float progress)
        {
            if (drops == null || drops.Length == 0 || flightLayer == null) return;
            var cols = new List<int>(level.columns);
            for (int k = 0; k < drops.Length; k++)
            {
                int col = drops[k].To % level.columns;
                if (!cols.Contains(col)) cols.Add(col);
            }

            while (saleRefillStreaks.Count < cols.Count)
            {
                var st = Panel(flightLayer, VisualIds.VfxSaleStreak + "_" + saleRefillStreaks.Count, Color.white);
                st.anchorMin = st.anchorMax = st.pivot = new Vector2(.5f, .5f);
                var img = st.GetComponent<Image>();
                VisualSlot.Skin(img, VisualIds.VfxSaleStreak, new Color(1f, 0.92f, 0.55f, 0.65f), false);
                img.enabled = false;
                saleRefillStreaks.Add(img);
            }

            float alpha = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI) * 0.26f;
            for (int i = 0; i < saleRefillStreaks.Count; i++)
            {
                var img = saleRefillStreaks[i];
                if (i >= cols.Count || alpha <= 0.01f || img.sprite == null)
                {
                    img.enabled = false;
                    continue;
                }
                int col = cols[i];
                int topCell = col;
                int botCell = (level.rows - 1) * level.columns + col;
                Vector3 topPos = tileImages[topCell].rectTransform.position;
                Vector3 botPos = tileImages[botCell].rectTransform.position;
                img.enabled = true;
                img.rectTransform.position = Vector3.Lerp(topPos, botPos, 0.35f);
                img.rectTransform.sizeDelta = new Vector2(layout.CellSize * 0.65f, layout.CellSize * Math.Min(level.rows, 3.2f));
                img.color = new Color(1f, 0.94f, 0.60f, alpha);
            }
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
}
