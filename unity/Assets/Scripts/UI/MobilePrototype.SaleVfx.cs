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
        private const float SaleChargeDuration = 0.24f;
        private const float SaleFullChargeDuration = 0.36f;
        private const float SaleTrailDuration = 0.38f;
        private static readonly Color SaleExhaustedTint = new Color32(150, 148, 158, 255);
        private static readonly Color SaleUnchargedCountColor = new Color32(232, 230, 240, 255);
        private static readonly Color SaleUnchargedOutlineColor = new Color32(76, 74, 90, 255);
        private static readonly Color SaleUnchargedShadowColor = new Color32(44, 42, 54, 150);
        private static readonly Color SaleInactiveCountColor = new Color32(168, 165, 176, 255);
        private static readonly Color SaleInactiveOutlineColor = new Color32(82, 79, 92, 255);
        private static readonly Color SaleInactiveShadowColor = new Color32(52, 50, 60, 140);

        private RectTransform saleTagRoot, saleTagFillEdge;
        private Image saleTagGlow, saleTagGray, saleTagGold, saleTagEdgeImg, saleTagCountGoldMask;
        private TMP_Text saleTagCount, saleTagCountGold;
        private bool? saleTagCountInactive;
        private Image saleTrailImg;
        private readonly List<Image> saleSparkles = new List<Image>();
        private readonly List<Image> saleRefillStreaks = new List<Image>();
        private Coroutine saleChargeCoroutine;
        private float displayedSaleFill;
        private int saleWaveStartTurn;

        private void BuildSaleTag(RectTransform headerPanel)
        {
            // Hanging price tag right of Shopping List, cleanly below Settings (~66-74px wide on 390x844)
            var box = GameplayHudLayout.SaleTagBox;
            saleTagRoot = Panel(headerPanel, VisualIds.SaleTracker, Color.clear, false);
            Stretch(saleTagRoot, box.X0, box.Y0, box.X1, box.Y1);
            VisualSlot.Mark(saleTagRoot, VisualIds.SaleTracker);

            // Soft golden glow behind tag (Phase B/C only)
            saleTagGlow = SpriteSlot(saleTagRoot, VisualIds.VfxSaleBurst, -.38f, -.25f, 1.38f, 1.18f);
            saleTagGlow.preserveAspect = true;
            saleTagGlow.color = new Color(1f, 0.90f, 0.45f, 0f);
            saleTagGlow.enabled = false;

            // Aspect-locked container matching 316x447 (0.7069) so gray, gold, mask, and count share exact coordinates
            var body = Panel(saleTagRoot, "SaleTagAspect", Color.clear, false);
            Stretch(body, 0f, 0f, 1f, 1f);
            var fitter = body.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = GameplayHudLayout.SaleTagAspect;

            // Layer 1: Gray base body (rope + "FLASH SALE" baked in)
            saleTagGray = Panel(body, VisualIds.SaleBodyGray, new Color32(190, 190, 198, 255)).GetComponent<Image>();
            Stretch(saleTagGray.rectTransform, 0f, 0f, 1f, 1f);
            VisualSlot.Mark(saleTagGray, VisualIds.SaleBodyGray);
            VisualSlot.Skin(saleTagGray, VisualIds.SaleBodyGray, saleTagGray.color);
            saleTagGray.preserveAspect = false;

            // Layer 2: Gold energy fill revealed smoothly bottom-to-top over the exact registered sprite
            saleTagGold = Panel(body, VisualIds.SaleBodyGold, Gold).GetComponent<Image>();
            Stretch(saleTagGold.rectTransform, 0f, 0f, 1f, 1f);
            VisualSlot.Mark(saleTagGold, VisualIds.SaleBodyGold);
            VisualSlot.Skin(saleTagGold, VisualIds.SaleBodyGold, Gold);
            saleTagGold.type = Image.Type.Filled;
            saleTagGold.fillMethod = Image.FillMethod.Vertical;
            saleTagGold.fillOrigin = (int)Image.OriginVertical.Bottom;
            saleTagGold.fillAmount = 0f;

            // Layer 3: Silhouette-masked thin bright highlight at the rising gold edge (FLASH_SALE_MASK + FLASH_SALE_FILL_EDGE)
            var maskRect = Panel(body, VisualIds.SaleMask, Color.white);
            Stretch(maskRect, 0f, 0f, 1f, 1f);
            var maskImg = maskRect.GetComponent<Image>();
            VisualSlot.Mark(maskImg, VisualIds.SaleMask);
            VisualSlot.Skin(maskImg, VisualIds.SaleMask, Color.white);
            var mask = maskRect.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            saleTagFillEdge = Panel(maskRect, VisualIds.SaleFillEdge, new Color(1f, 0.96f, 0.72f, 0.92f));
            saleTagEdgeImg = saleTagFillEdge.GetComponent<Image>();
            VisualSlot.Mark(saleTagEdgeImg, VisualIds.SaleFillEdge);
            VisualSlot.Skin(saleTagEdgeImg, VisualIds.SaleFillEdge, new Color(1f, 0.96f, 0.72f, 0.92f));
            saleTagFillEdge.gameObject.SetActive(false);

            // Layer 4A: Monochrome gray base count ("2", "1", "0") centered in lower body — calm & readable at 0% energy
            saleTagCount = Label(body, "SaleTagCount", TypographyPresetId.GameplayCounter, "0",
                outline: SaleUnchargedOutlineColor);
            saleTagCountInactive = null;
            ApplySaleCountStyle(inactive: false);
            Stretch(saleTagCount.rectTransform, .12f, .07f, .88f, .42f);

            // Layer 4B: Vivid red-outlined count clipped bottom-to-top in lockstep with saleTagGold fillAmount
            var countMaskRect = Panel(body, "SaleTagCountGoldMask", Color.white);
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
            SetSaleCountText(clamped.ToString());
            saleTagGray.color = exhausted ? SaleExhaustedTint : Color.white;
            ApplySaleCountStyle(exhausted);
            if (saleTagGlow != null) saleTagGlow.enabled = false;
            saleTagRoot.localScale = Vector3.one;
            SetSaleFillVisual(0f);
        }

        private void ResetSaleVfxState()
        {
            if (saleChargeCoroutine != null)
            {
                StopCoroutine(saleChargeCoroutine);
                saleChargeCoroutine = null;
            }
            if (saleTagRoot != null) saleTagRoot.localScale = Vector3.one;
            if (saleTagGlow != null) saleTagGlow.enabled = false;
            if (saleTrailImg != null) saleTrailImg.enabled = false;
            foreach (var sp in saleSparkles) if (sp != null) sp.enabled = false;
            foreach (var st in saleRefillStreaks) if (st != null) st.enabled = false;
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

        private float ComputeSaleChargeProgress()
        {
            if (level == null || state == null || !RuleEngine.HasSale(level)) return 0f;
            int left = RuleEngine.SaleWavesLeft(level, state);
            if (left <= 0) return 0f;

            int waveIdx = state.NextSaleWave;
            if (waveIdx < 0 || waveIdx >= level.saleWaves.Length) return 0f;
            int targetTurn = level.saleWaves[waveIdx].turn;
            int startTurn = Math.Min(saleWaveStartTurn, targetTurn - 1);
            int span = Math.Max(1, targetTurn - startTurn);
            int done = Mathf.Clamp(state.Turn - startTurn, 0, span);
            return Mathf.Clamp01((float)done / span);
        }

        private void SetSaleFillVisual(float progress)
        {
            displayedSaleFill = Mathf.Clamp01(progress);
            if (saleTagGold == null) return;

            if (displayedSaleFill <= 0.001f)
            {
                saleTagGold.fillAmount = 0f;
                if (saleTagCountGoldMask != null) saleTagCountGoldMask.fillAmount = 0f;
                if (saleTagCountGold != null) saleTagCountGold.gameObject.SetActive(false);
                if (saleTagFillEdge != null) saleTagFillEdge.gameObject.SetActive(false);
                return;
            }

            float v = Mathf.Lerp(SaleMaskBottomV, SaleMaskTopV, displayedSaleFill);
            float fillV = displayedSaleFill >= 0.999f ? 1f : v;
            saleTagGold.fillAmount = fillV;
            if (saleTagCountGoldMask != null) saleTagCountGoldMask.fillAmount = fillV;
            if (saleTagCountGold != null && !saleTagCountGold.gameObject.activeSelf)
                saleTagCountGold.gameObject.SetActive(true);

            if (saleTagFillEdge != null)
            {
                bool showEdge = displayedSaleFill > 0.02f && displayedSaleFill < 0.97f;
                saleTagFillEdge.gameObject.SetActive(showEdge);
                if (showEdge)
                {
                    float halfH = 0.022f;
                    Stretch(saleTagFillEdge, 0.04f, Mathf.Clamp01(v - halfH), 0.96f, Mathf.Clamp01(v + halfH));
                }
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

            if (saleChargeCoroutine != null)
            {
                StopCoroutine(saleChargeCoroutine);
                saleChargeCoroutine = null;
            }

            int left = hasSale ? RuleEngine.SaleWavesLeft(level, state) : 0;
            bool inactive = !hasSale || left <= 0;

            SetSaleCountText((inactive ? 0 : left).ToString());
            saleTagGray.color = inactive ? SaleExhaustedTint : Color.white;
            ApplySaleCountStyle(inactive);

            if (inactive)
            {
                if (saleTagGlow != null) saleTagGlow.enabled = false;
                saleTagRoot.localScale = Vector3.one;
                SetSaleFillVisual(0f);
                return;
            }

            float targetProgress = ComputeSaleChargeProgress();
            if (animateCharge && !feel.reducedMotion && Mathf.Abs(targetProgress - displayedSaleFill) > 0.005f)
            {
                saleChargeCoroutine = StartCoroutine(AnimateSaleCharge(displayedSaleFill, targetProgress, SaleChargeDuration, visualEpoch));
            }
            else
            {
                SetSaleFillVisual(targetProgress);
            }
        }

        private IEnumerator AnimateSaleCharge(float from, float to, float duration, int expectedEpoch)
        {
            for (float elapsed = 0f; elapsed < duration && expectedEpoch == visualEpoch; elapsed += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p); // ease-out cubic
                SetSaleFillVisual(Mathf.Lerp(from, to, ease));
                yield return null;
            }
            if (expectedEpoch == visualEpoch) SetSaleFillVisual(to);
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

            while (saleSparkles.Count < 4 && flightLayer != null)
            {
                var sp = Panel(flightLayer, VisualIds.VfxSaleSparkle + "_" + saleSparkles.Count, Color.white);
                sp.anchorMin = sp.anchorMax = sp.pivot = new Vector2(.5f, .5f);
                var img = sp.GetComponent<Image>();
                VisualSlot.Skin(img, VisualIds.VfxSaleSparkle, Gold, true);
                img.enabled = false;
                saleSparkles.Add(img);
            }
        }

        private IEnumerator SaleSweep(int epoch)
        {
            if (level == null || !RuleEngine.HasSale(level)) yield break;
            float sweepDuration = feel.Duration(VisualIds.SaleSweep);
            if (sweepDuration <= 0f || tileImages.Count == 0) yield break;

            activeAnimationId = VisualIds.SaleSweep;
            EnsureSaleVfxPool();

            // Phase B: Full Charge (fill -> 100%, gentle bounce 1.08x + golden bloom glow)
            if (saleTagRoot != null && saleTagRoot.gameObject.activeSelf)
            {
                float startFill = displayedSaleFill;
                if (saleTagGlow != null && saleTagGlow.sprite != null)
                    saleTagGlow.enabled = true;

                for (float t = 0f; t < SaleFullChargeDuration && epoch == visualEpoch; t += Time.unscaledDeltaTime)
                {
                    float p = Mathf.Clamp01(t / SaleFullChargeDuration);
                    SetSaleFillVisual(Mathf.Lerp(startFill, 1f, Mathf.Clamp01(p * 1.25f)));
                    float bounce = 1f + 0.105f * Mathf.Sin(p * Mathf.PI);
                    saleTagRoot.localScale = Vector3.one * bounce;
                    if (saleTagGlow != null)
                        saleTagGlow.color = new Color(1f, 0.90f, 0.45f, Mathf.Sin(p * Mathf.PI) * 0.90f);
                    yield return null;
                }
                SetSaleFillVisual(1f);
                saleTagRoot.localScale = Vector3.one;
            }

            // Phase C.1: Energy Trail launches directly from the FLASH SALE tag along a curved arc to the board
            Vector3 boardLeft = tileImages[0].rectTransform.position;
            Vector3 boardRight = tileImages[level.columns - 1].rectTransform.position;
            Vector3 boardCenterTop = (boardLeft + boardRight) * 0.5f;
            Vector3 origin = saleTagRoot != null && saleTagRoot.gameObject.activeSelf
                ? saleTagRoot.position
                : boardCenterTop + Vector3.up * (layout.CellSize * canvas.scaleFactor * 1.4f);
            Vector3 target = Vector3.Lerp(boardLeft, boardCenterTop, 0.35f);
            Vector3 control = new Vector3(
                Mathf.Lerp(origin.x, target.x, 0.30f),
                Mathf.Min(origin.y, target.y) + (origin.y - target.y) * 0.58f,
                origin.z);

            if (saleTrailImg != null && epoch == visualEpoch)
            {
                saleTrailImg.enabled = true;
                saleTrailImg.rectTransform.SetAsLastSibling();
                float trailWidth = layout.CellSize * 2.2f;
                saleTrailImg.rectTransform.sizeDelta = new Vector2(trailWidth, trailWidth * 0.28f);

                for (int i = 0; i < saleSparkles.Count; i++)
                {
                    saleSparkles[i].enabled = saleSparkles[i].sprite != null;
                    saleSparkles[i].rectTransform.sizeDelta = Vector2.one * (layout.CellSize * (0.34f + 0.08f * (i % 2)));
                    saleSparkles[i].rectTransform.SetAsLastSibling();
                }

                for (float t = 0f; t < SaleTrailDuration && epoch == visualEpoch; t += Time.unscaledDeltaTime)
                {
                    float p = Mathf.Clamp01(t / SaleTrailDuration);
                    float ease = p * p * (3f - 2f * p);
                    Vector3 pos = QuadraticBezier(origin, control, target, ease);
                    Vector3 tangent = QuadraticBezierTangent(origin, control, target, ease);
                    float angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;

                    saleTrailImg.rectTransform.position = pos;
                    saleTrailImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                    float alpha = Mathf.Clamp01(Mathf.Min(p * 4f, (1f - p) * 3.5f));
                    saleTrailImg.color = new Color(1f, 0.95f, 0.70f, alpha);

                    if (saleTagGlow != null && saleTagGlow.enabled)
                        saleTagGlow.color = new Color(1f, 0.90f, 0.45f, (1f - p) * 0.65f);

                    for (int i = 0; i < saleSparkles.Count; i++)
                    {
                        float lag = Mathf.Clamp01(ease - (i + 1) * 0.08f);
                        Vector3 spPos = QuadraticBezier(origin, control, target, lag);
                        float jitter = (i % 2 == 0 ? 1f : -1f) * layout.CellSize * canvas.scaleFactor * 0.14f;
                        saleSparkles[i].rectTransform.position = spPos + new Vector3(0f, jitter * (1f - p), 0f);
                        saleSparkles[i].color = new Color(1f, 0.96f, 0.72f, alpha * 0.85f);
                    }
                    yield return null;
                }

                saleTrailImg.enabled = false;
                foreach (var sp in saleSparkles) sp.enabled = false;
                if (saleTagGlow != null) saleTagGlow.enabled = false;
            }

            // Phase C.2: "FLASH SALE!" sweep art emerges from the trail impact and sweeps across the board
            if (saleBanner == null)
            {
                saleBanner = Panel(flightLayer, VisualIds.SaleSweep, Color.clear);
                saleBanner.anchorMin = saleBanner.anchorMax = saleBanner.pivot = new Vector2(.5f, .5f);
                VisualSlot.Mark(saleBanner, VisualIds.SaleSweep);
                var img = saleBanner.GetComponent<Image>();
                VisualSlot.Skin(img, VisualIds.VfxSaleSweepText, new Color32(255, 219, 90, 220), true);
                var caption = Label(saleBanner, "SaleSweepText", TypographyPresetId.FlashSale,
                    img.sprite != null ? "" : "FLASH SALE!", maxSize: 88f);
                Stretch(caption.rectTransform, 0f, 0f, 1f, 1f);
            }

            var bannerImg = saleBanner.GetComponent<Image>();
            var bannerLabel = saleBanner.GetComponentInChildren<TMP_Text>();
            float bannerW = layout.CellSize * Mathf.Min(level.columns, 3.6f);
            saleBanner.sizeDelta = new Vector2(bannerW, bannerW * (229f / 499f));

            Vector3 span = level.columns > 1 ? (boardRight - boardLeft) : Vector3.right * layout.CellSize * canvas.scaleFactor;
            Vector3 from = boardLeft - span * 0.35f;
            Vector3 to = boardRight + span * 0.45f;
            saleBanner.gameObject.SetActive(true);
            saleBanner.SetAsLastSibling();

            for (float elapsed = 0f; elapsed < sweepDuration && epoch == visualEpoch; elapsed += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(elapsed / sweepDuration);
                float alpha = Mathf.Clamp01(Mathf.Min(p * 6.5f, (1f - p) * 6.5f));
                float scale = (p > 0.26f && p < 0.74f)
                    ? 1.06f + 0.04f * Mathf.Sin(((p - 0.26f) / 0.48f) * Mathf.PI)
                    : Mathf.Lerp(0.80f, 1.06f, Mathf.Sin(p * Mathf.PI));
                saleBanner.position = Vector3.Lerp(from, to, SaleSweepHoldProgress(p));
                saleBanner.localScale = Vector3.one * scale;
                var c = bannerImg.color; c.a = alpha; bannerImg.color = c;
                if (bannerLabel != null) bannerLabel.alpha = alpha;
                yield return null;
            }

            saleBanner.localScale = Vector3.one;
            saleBanner.gameObject.SetActive(false);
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

            float alpha = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI) * 0.52f;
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
}
