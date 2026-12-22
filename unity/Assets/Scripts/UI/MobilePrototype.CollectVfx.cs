using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        private const int PopSparklesPerCell = 5;
        private const int RelayTrailDots = 5;
        private const float CollectStaggerPerItem = 0.042f;
        private const float NonGoalPopDuration = 0.28f;
        private const float ProgressRelayDuration = 0.30f;
        private const float ProgressSmoothDuration = 0.24f;
        private const float RivalBoltDuration = 0.34f;
        private const float SaleSparkFlightDuration = 0.48f;
        private const float BeatAfterSwap = 0.045f;
        private const float BeatBeforeCascade = 0.055f;
        private const float BeatBeforeRivalGrab = 0.18f;

        private static readonly Color PlayerBoltGlow = new Color(0.10f, 0.72f, 1f, 1f);
        private static readonly Color PlayerBoltCore = new Color(0.95f, 0.99f, 1f, 1f);
        private static readonly Color32 PlayerRibbonRim = new Color32(13, 123, 230, 245);
        private static readonly Color32 PlayerRibbonCore = new Color32(242, 253, 255, 255);
        private static readonly Color RivalBoltGlow = new Color(0.84f, 0.28f, 0.96f, 1f);
        private static readonly Color RivalBoltCore = new Color(1f, 0.92f, 0.99f, 1f);
        private static readonly Color32 RivalRibbonRim = new Color32(155, 36, 216, 245);
        private static readonly Color32 RivalRibbonCore = new Color32(255, 242, 253, 255);
        private static Sprite cachedPlayerStarSprite, cachedRivalStarSprite, cachedSheenSprite;
        private static readonly Color SaleSparkGlow = new Color(1f, 0.84f, 0.28f, 1f);
        private static readonly Color GoalPopColor = new Color(1f, 0.89f, 0.36f, 1f);
        private static readonly Color NonGoalPopColor = new Color(1f, 0.65f, 0.80f, 1f);
        private static readonly Color NonGoalPopCore = new Color(1f, 0.96f, 0.88f, 1f);

        private readonly List<Image> popSparklePool = new List<Image>();
        private readonly List<GameObject> activeRelayObjects = new List<GameObject>();
        private readonly List<Coroutine> collectPulseCoroutines = new List<Coroutine>();
        private Image playerTipGlow, rivalTipGlow;
        private readonly Vector3[] barCorners = new Vector3[4];
        private float displayedPlayerFill, displayedRivalFill;
        private Coroutine playerFillCoroutine, rivalFillCoroutine, boardShakeCoroutine;
        private Coroutine playerCartHopCoroutine, rivalCartHopCoroutine;
        private Vector2 boardShakeOffset;

        private Image GetPopSparkle(int index)
        {
            while (popSparklePool.Count <= index)
            {
                var r = Panel(flightLayer, "PopSparkle_" + popSparklePool.Count, Color.white);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                var img = r.GetComponent<Image>();
                VisualSlot.Skin(img, VisualIds.VfxSaleSparkle, Color.white, true);
                img.enabled = false;
                popSparklePool.Add(img);
            }
            return popSparklePool[index];
        }

        private Image EnsureTipGlow(ref Image slot, string name, Color tint)
        {
            if (slot == null && flightLayer != null)
            {
                var r = Panel(flightLayer, name, tint);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                slot = r.GetComponent<Image>();
                VisualSlot.Skin(slot, VisualIds.VfxSaleBurst, tint, true);
                slot.enabled = false;
            }
            return slot;
        }

        private void ResetCollectVfx(bool clearPulses)
        {
            foreach (var img in popSparklePool) if (img != null) img.enabled = false;
            if (!clearPulses) return;

            foreach (var c in collectPulseCoroutines) if (c != null) StopCoroutine(c);
            collectPulseCoroutines.Clear();
            if (playerFillCoroutine != null) { StopCoroutine(playerFillCoroutine); playerFillCoroutine = null; }
            if (rivalFillCoroutine != null) { StopCoroutine(rivalFillCoroutine); rivalFillCoroutine = null; }
            if (playerCartHopCoroutine != null) { StopCoroutine(playerCartHopCoroutine); playerCartHopCoroutine = null; }
            if (rivalCartHopCoroutine != null) { StopCoroutine(rivalCartHopCoroutine); rivalCartHopCoroutine = null; }
            if (boardShakeCoroutine != null) { StopCoroutine(boardShakeCoroutine); boardShakeCoroutine = null; }
            ClearBoardShakeOffset();
            foreach (var go in activeRelayObjects) if (go != null) Destroy(go);
            activeRelayObjects.Clear();
            if (playerTipGlow != null) playerTipGlow.enabled = false;
            if (rivalTipGlow != null) rivalTipGlow.enabled = false;
            if (playerAvatar != null) playerAvatar.rectTransform.localScale = Vector3.one;
            if (rivalAvatar != null) rivalAvatar.rectTransform.localScale = Vector3.one;
            ResetCartTransform(playerCart);
            ResetCartTransform(rivalCart);
            foreach (var kv in goalSlots) if (kv.Value.Slot != null) kv.Value.Slot.localScale = Vector3.one;
        }

        private static void ResetCartTransform(Image cart)
        {
            if (cart == null) return;
            cart.rectTransform.localScale = Vector3.one;
            cart.rectTransform.localRotation = Quaternion.identity;
            cart.rectTransform.anchoredPosition = Vector2.zero;
        }

        private void ClearBoardShakeOffset()
        {
            if (board != null && boardShakeOffset != Vector2.zero)
            {
                board.anchoredPosition -= boardShakeOffset;
                boardShakeOffset = Vector2.zero;
            }
        }

        private static int CartFillTier(float ratio)
        {
            if (ratio <= 0.001f) return 0;
            if (ratio < 0.45f) return 1;
            if (ratio < 0.85f) return 2;
            return 3;
        }

        // Exact TrackInterior X bounds in VersusRow normalized coordinates (HUD_12: 0.110..0.442, interior: 0.085..0.930).
        private const float PlayerTrackMinX = 0.110f + 0.085f * (0.442f - 0.110f); // 0.13822f
        private const float PlayerTrackMaxX = 0.110f + 0.930f * (0.442f - 0.110f); // 0.41876f
        private const float CartBoxY0 = 0.267f;
        private const float CartBoxY1 = 0.727f; // center 0.497 matches HUD_12/HUD_13 (0.239..0.730) inner slot centerline

        private float GetVersusRowAspect()
        {
            var versusRect = playerCart != null
                ? playerCart.rectTransform.parent as RectTransform
                : (playerFill != null && playerFill.parent != null ? playerFill.parent.parent as RectTransform : null);
            if (versusRect != null && versusRect.rect.height > 1f && versusRect.rect.width > 1f)
                return Mathf.Clamp(versusRect.rect.width / versusRect.rect.height, 3.8f, 12.0f);
            return 6.8f;
        }

        // Computes aspect-aware [minCx..maxCx] for the Player P2 badge (Rival is exact mirror 1-x) so every screen
        // from 3:4 iPad/Foldable (aspect ~10.1) to 9:16/9:20/9:22 phones (aspect ~4.6..7.9) guarantees:
        // 1) Zero Avatar rim overlap at 1%, 2) Zero dark gap on Avatar side, 3) Zero colored tail past badge at 100%,
        // and 4) Clean separation from opaque VS letters even during peak 1.20x hop.
        private void ComputePlayerProgressBounds(out float minCx, out float maxCx, out float boxHalfW, out float minFill)
        {
            float aspect = GetVersusRowAspect();
            float avatarSlotW = Mathf.Min(0.220f, 1.055f / aspect);
            float avatarRight = 0.110f + 0.470f * avatarSlotW;

            float cartHeight = CartBoxY1 - CartBoxY0; // 0.460
            float badgeSpriteW = cartHeight / aspect;
            float badgeVisR = badgeSpriteW * 0.406f; // opaque circle 24..232 of 256
            boxHalfW = Mathf.Max(0.039f, badgeSpriteW * 0.54f);

            float vsSpriteW = Mathf.Min(0.172f, (0.82f * GameplayHudLayout.VsBadgeAspect) / aspect);
            float vsOpaqueLeft = 0.500f - 0.369f * vsSpriteW; // opaque letters 31..208 of 240

            minCx = avatarRight + badgeVisR + 0.006f;
            float coverCapCx = PlayerTrackMaxX - badgeVisR * 0.72f;
            float clearVsCx = vsOpaqueLeft - badgeVisR * 1.12f - 0.008f;
            maxCx = Mathf.Max(minCx + 0.04f, Mathf.Min(coverCapCx, clearVsCx));
            minFill = Mathf.Clamp((minCx - PlayerTrackMinX) / (PlayerTrackMaxX - PlayerTrackMinX), 0.14f, 0.52f);
        }

        private float VisualFillAmount(float logicalRatio)
        {
            float clamped = Mathf.Clamp01(logicalRatio);
            if (clamped <= 0.001f) return 0f;
            ComputePlayerProgressBounds(out _, out _, out _, out float minFill);
            return Mathf.Lerp(minFill, 1.00f, clamped);
        }

        private void RefreshProgressVisualsForLayout()
        {
            if (playerFill == null && rivalFill == null) return;
            SetPlayerFillVisual(displayedPlayerFill);
            SetRivalFillVisual(displayedRivalFill);
        }

        private void UpdateProgressCart(bool isRival, float ratio)
        {
            var cart = isRival ? rivalCart : playerCart;
            if (cart == null) return;
            float clamped = Mathf.Clamp01(ratio);
            // Only show the shopping badge once actual progress exists (> 0%) so empty bars stay 100% clean.
            if (clamped <= 0.001f)
            {
                cart.enabled = false;
                if (isRival) rivalCartTier = -1;
                else playerCartTier = -1;
                return;
            }
            int tier = CartFillTier(clamped);
            ref int cachedTier = ref (isRival ? ref rivalCartTier : ref playerCartTier);
            if (cachedTier != tier || !cart.enabled)
            {
                cachedTier = tier;
                string id = VisualIds.ProgressCart(isRival, tier);
                VisualSlot.Optional(cart, id);
                VisualSlot.Mark(cart, id);
            }
            ComputePlayerProgressBounds(out float minCx, out float maxCx, out float halfW, out _);
            float playerCx = Mathf.Lerp(minCx, maxCx, clamped);
            float cx = isRival ? (1f - playerCx) : playerCx;
            Stretch(cart.rectTransform, cx - halfW, CartBoxY0, cx + halfW, CartBoxY1);
        }

        private void SetPlayerFillVisual(float ratio)
        {
            displayedPlayerFill = Mathf.Clamp01(ratio);
            float visFill = VisualFillAmount(displayedPlayerFill);
            if (playerFillImage != null && playerFillImage.sprite != null)
            {
                playerFillImage.fillAmount = visFill;
            }
            else if (playerFill != null)
            {
                Stretch(playerFill, 0f, 0f, visFill, 1f);
            }
            UpdateProgressCart(isRival: false, displayedPlayerFill);
        }

        private void SetRivalFillVisual(float ratio)
        {
            displayedRivalFill = Mathf.Clamp01(ratio);
            float visFill = VisualFillAmount(displayedRivalFill);
            if (rivalFillImage != null && rivalFillImage.sprite != null)
            {
                rivalFillImage.fillAmount = visFill;
            }
            else if (rivalFill != null)
            {
                Stretch(rivalFill, 1f - visFill, 0f, 1f, 1f);
            }
            UpdateProgressCart(isRival: true, displayedRivalFill);
        }

        private void SmoothPlayerFillTo(float targetRatio, int expectedEpoch)
        {
            if (expectedEpoch != visualEpoch) return;
            // Progress within a level is strictly non-decreasing; guard against delayed cascade/pre-sale ribbons regressing the bar.
            float clamped = Mathf.Max(displayedPlayerFill, Mathf.Clamp01(targetRatio));
            if (feel.reducedMotion || Mathf.Abs(clamped - displayedPlayerFill) < 0.001f)
            {
                SetPlayerFillVisual(clamped);
                return;
            }
            if (playerFillCoroutine != null) StopCoroutine(playerFillCoroutine);
            playerFillCoroutine = StartCoroutine(AnimateBarFill(true, displayedPlayerFill, clamped, ProgressSmoothDuration, expectedEpoch));
        }

        private void SmoothRivalFillTo(float targetRatio, int expectedEpoch)
        {
            if (expectedEpoch != visualEpoch) return;
            float clamped = Mathf.Max(displayedRivalFill, Mathf.Clamp01(targetRatio));
            if (feel.reducedMotion || Mathf.Abs(clamped - displayedRivalFill) < 0.001f)
            {
                SetRivalFillVisual(clamped);
                return;
            }
            if (rivalFillCoroutine != null) StopCoroutine(rivalFillCoroutine);
            rivalFillCoroutine = StartCoroutine(AnimateBarFill(false, displayedRivalFill, clamped, ProgressSmoothDuration, expectedEpoch));
        }

        private IEnumerator AnimateBarFill(bool isPlayer, float from, float to, float duration, int expectedEpoch)
        {
            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p); // ease-out cubic
                float val = Mathf.Lerp(from, to, ease);
                if (isPlayer) SetPlayerFillVisual(val);
                else SetRivalFillVisual(val);
                yield return null;
            }
            if (expectedEpoch != visualEpoch) yield break;
            if (isPlayer)
            {
                SetPlayerFillVisual(to);
                playerFillCoroutine = null;
            }
            else
            {
                SetRivalFillVisual(to);
                rivalFillCoroutine = null;
            }
        }

        private void TriggerBoardShake(float amplitudePx, float duration, int expectedEpoch)
        {
            if (feel.reducedMotion || board == null || amplitudePx <= 0f || duration <= 0f) return;
            if (boardShakeCoroutine != null) { StopCoroutine(boardShakeCoroutine); ClearBoardShakeOffset(); }
            boardShakeCoroutine = StartCoroutine(AnimateBoardShake(amplitudePx, duration, expectedEpoch));
        }

        private IEnumerator AnimateBoardShake(float amplitudePx, float duration, int expectedEpoch)
        {
            ClearBoardShakeOffset();
            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float damp = (1f - p) * (1f - p);
                float angle = p * Mathf.PI * 5f;
                Vector2 next = new Vector2(Mathf.Sin(angle) * amplitudePx * damp, Mathf.Cos(angle * 1.3f) * amplitudePx * 0.6f * damp);
                board.anchoredPosition += (next - boardShakeOffset);
                boardShakeOffset = next;
                yield return null;
            }
            ClearBoardShakeOffset();
            boardShakeCoroutine = null;
        }

        private Vector3 GetProgressTipAtRatio(RectTransform fill, bool isRival, float ratio)
        {
            if (fill == null)
                return isRival && rivalAvatar != null
                    ? rivalAvatar.rectTransform.position
                    : (playerAvatar != null ? playerAvatar.rectTransform.position : Vector3.zero);
            var track = fill.parent as RectTransform;
            if (track == null) return fill.position;
            track.GetWorldCorners(barCorners);
            float y = (barCorners[0].y + barCorners[1].y) * 0.5f;
            float leftX = barCorners[0].x;
            float rightX = barCorners[2].x;
            float clamped = Mathf.Clamp01(ratio);
            ComputePlayerProgressBounds(out float minCx, out float maxCx, out _, out _);
            float playerCx = Mathf.Lerp(minCx, maxCx, clamped);
            float normInTrack = Mathf.Clamp01((playerCx - PlayerTrackMinX) / (PlayerTrackMaxX - PlayerTrackMinX));
            float t = isRival ? (1f - normInTrack) : normInTrack;
            return new Vector3(Mathf.Lerp(leftX, rightX, t), y, barCorners[0].z);
        }

        private Vector3 GetProgressTipPosition(RectTransform fill, bool isRival)
        {
            var cart = isRival ? rivalCart : playerCart;
            if (cart != null && cart.enabled) return cart.rectTransform.position;
            return GetProgressTipAtRatio(fill, isRival, isRival ? displayedRivalFill : displayedPlayerFill);
        }

        private void UpdatePopBursts(int[] cells, HashSet<int> goalCellSet, float elapsed, float popDuration)
        {
            if (flightLayer == null || cells == null || cells.Length == 0 || popDuration <= 0f) return;
            float spread = layout.CellSize * canvas.scaleFactor * 0.48f;
            float dotBase = layout.CellSize * 0.34f;
            int poolIdx = 0;

            for (int cIdx = 0; cIdx < cells.Length; cIdx++)
            {
                int cell = cells[cIdx];
                bool isGoal = goalCellSet != null && goalCellSet.Contains(cell);
                float cellDelay = Mathf.Min(0.08f, cIdx * 0.022f);
                float p = Mathf.Clamp01((elapsed - cellDelay) / popDuration);
                Vector3 center = tileImages[cell].rectTransform.position;

                for (int s = 0; s < PopSparklesPerCell; s++)
                {
                    var img = GetPopSparkle(poolIdx++);
                    if (p <= 0.005f || p >= 0.995f)
                    {
                        img.enabled = false;
                        continue;
                    }
                    float ease = 1f - (1f - p) * (1f - p) * (1f - p);
                    float ang = (s / (float)PopSparklesPerCell) * Mathf.PI * 2f + cIdx * 0.55f;
                    float dist = spread * (0.18f + 0.82f * ease);
                    img.enabled = true;
                    img.rectTransform.SetAsLastSibling();
                    img.rectTransform.position = center + new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
                    float sz = dotBase * Mathf.Lerp(1.05f, 0.28f, p);
                    img.rectTransform.sizeDelta = new Vector2(sz, sz);
                    Color baseCol = isGoal
                        ? (s % 2 == 0 ? GoalPopColor : PlayerBoltCore)
                        : (s % 2 == 0 ? NonGoalPopColor : NonGoalPopCore);
                    baseCol.a = (1f - p) * (isGoal ? 0.92f : 0.88f);
                    img.color = baseCol;
                }
            }
            for (int i = poolIdx; i < popSparklePool.Count; i++)
                if (popSparklePool[i] != null) popSparklePool[i].enabled = false;
        }

        private void MoveFlightCurved(int index, CollectionFlight f, float p, int staggerIndex)
        {
            var r = flightPool[index];
            Vector3 from = groceryImages[f.Cell].rectTransform.position;
            Vector3 to = goalSlots[f.Item].Slot.position;
            float arcSide = layout.CellSize * canvas.scaleFactor * (0.55f + 0.14f * (staggerIndex % 3));
            float dir = (staggerIndex % 2 == 0) ? -1f : 0.45f;
            Vector3 ctrl = new Vector3(Mathf.Lerp(from.x, to.x, 0.34f) + dir * arcSide * 0.5f, Mathf.Lerp(from.y, to.y, 0.58f), from.z);
            float ease = p < 0.5f ? 2f * p * p : 1f - Mathf.Pow(-2f * p + 2f, 2f) * 0.5f;
            r.position = QuadraticBezier(from, ctrl, to, ease);
            float popScale = p < 0.22f
                ? Mathf.Lerp(0.92f, 1.14f, p / 0.22f)
                : Mathf.Lerp(1.14f, 0.42f, (p - 0.22f) / 0.78f);
            r.localScale = Vector3.one * popScale;
        }

        // V1 High-Contrast Tapered Ribbon Relay: each collected Shopping List slot fires a crisp outlined Sky-Blue ribbon
        // into the Player Progress tip, landing with live-tracking sparks, bar sheen, and P2 badge hop.
        private void TriggerOption1ProgressRelay(CollectionFlight[] flights, float targetPlayerRatio, int expectedEpoch)
        {
            if (feel.reducedMotion || flights == null || flights.Length == 0 || flightLayer == null)
            {
                SetPlayerFillVisual(targetPlayerRatio);
                return;
            }

            var hitItems = new HashSet<char>();
            var origins = new List<Vector3>(4);
            foreach (var f in flights)
            {
                if (!hitItems.Add(f.Item)) continue;
                if (goalSlots.TryGetValue(f.Item, out var slot) && slot.Slot != null)
                {
                    TrackPulse(PulseRectScale(slot.Slot, 1.18f, 0.22f, expectedEpoch));
                    origins.Add(slot.Slot.position);
                }
            }
            if (origins.Count == 0)
            {
                SmoothPlayerFillTo(targetPlayerRatio, expectedEpoch);
                return;
            }

            float aimRatio = displayedPlayerFill <= 0.001f ? targetPlayerRatio * 0.55f : Mathf.Lerp(displayedPlayerFill, targetPlayerRatio, 0.55f);
            Vector3 target = GetProgressTipAtRatio(playerFill, isRival: false, aimRatio);

            for (int k = 0; k < origins.Count; k++)
            {
                bool isLast = k == origins.Count - 1;
                float delay = k * 0.045f;
                TrackPulse(AnimateProgressRibbonFlight(origins[k], target, ProgressRelayDuration, delay,
                    isRival: false, expectedEpoch, onArrive: () =>
                    {
                        if (!isLast) return;
                        SmoothPlayerFillTo(targetPlayerRatio, expectedEpoch);
                        TrackPulse(AnimateProgressImpact(isRival: false, PlayerBoltGlow, expectedEpoch));
                        TrackPulse(AnimateBarSheen(playerFill, isRival: false, expectedEpoch));
                        if (playerAvatar != null) TrackPulse(PulseRectScale(playerAvatar.rectTransform, 1.10f, 0.24f, expectedEpoch));
                        TriggerCartHop(isRival: false, targetPlayerRatio, expectedEpoch);
                        vsClashTime = Time.unscaledTime;
                    }));
            }
        }

        // Unified V1 Ribbon for Rival AI grabs -> high-contrast Orchid-Purple ribbon into Rival Progress tip
        // with live-tracking sparks, bar sheen, and P2 badge hop.
        private void TriggerRivalSingleBolt(int[] cells, float targetRivalRatio, int expectedEpoch)
        {
            if (feel.reducedMotion || cells == null || cells.Length == 0 || flightLayer == null)
            {
                SetRivalFillVisual(targetRivalRatio);
                return;
            }
            Vector3 origin = Vector3.zero;
            for (int i = 0; i < cells.Length; i++) origin += tileImages[cells[i]].rectTransform.position;
            origin /= cells.Length;
            float aimRatio = displayedRivalFill <= 0.001f ? targetRivalRatio * 0.55f : Mathf.Lerp(displayedRivalFill, targetRivalRatio, 0.55f);
            Vector3 target = GetProgressTipAtRatio(rivalFill, isRival: true, aimRatio);
            TrackPulse(AnimateProgressRibbonFlight(origin, target, RivalBoltDuration, 0f,
                isRival: true, expectedEpoch, onArrive: () =>
                {
                    SmoothRivalFillTo(targetRivalRatio, expectedEpoch);
                    TrackPulse(AnimateProgressImpact(isRival: true, RivalBoltGlow, expectedEpoch));
                    TrackPulse(AnimateBarSheen(rivalFill, isRival: true, expectedEpoch));
                    if (rivalAvatar != null) TrackPulse(PulseRectScale(rivalAvatar.rectTransform, 1.10f, 0.24f, expectedEpoch));
                    TriggerCartHop(isRival: true, targetRivalRatio, expectedEpoch);
                    vsClashTime = Time.unscaledTime;
                }));
        }

        private void TriggerRivalMissCue(int expectedEpoch)
        {
            if (feel.reducedMotion) return;
            if (rivalAvatar != null) TrackPulse(ShakeRectHorizontal(rivalAvatar.rectTransform, 6f, 0.28f, expectedEpoch));
            if (playerAvatar != null) TrackPulse(PulseRectScale(playerAvatar.rectTransform, 1.11f, 0.26f, expectedEpoch));
        }

        private void LaunchSaleChargeSpark(int[] cells, float targetSaleProgress, int expectedEpoch)
        {
            if (feel.reducedMotion || flightLayer == null || cells == null || cells.Length == 0) return;
            if (saleTagRoot == null || !saleTagRoot.gameObject.activeSelf) return;
            if (level == null || state == null || !RuleEngine.HasSale(level) || RuleEngine.SaleWavesLeft(level, state) <= 0) return;

            Vector3 mid = Vector3.zero;
            for (int i = 0; i < cells.Length; i++) mid += tileImages[cells[i]].rectTransform.position;
            mid /= cells.Length;
            // Option A: Solid tapered high-contrast orange-gold ribbon + outlined 4-point star head (reads razor-sharp on bright pastel BG!)
            TrackPulse(AnimateSaleRibbonFlight(mid, saleTagRoot.position, SaleSparkFlightDuration,
                curveLeft: true, expectedEpoch, onArrive: () =>
                {
                    TriggerSaleChargeImpact(targetSaleProgress, expectedEpoch);
                }));
        }

        private void TrackPulse(IEnumerator routine)
        {
            if (routine == null) return;
            collectPulseCoroutines.Add(StartCoroutine(routine));
        }

        private IEnumerator AnimateSingleEnergyBolt(Vector3 from, Vector3 to, float duration, Color glowColor,
            Color coreColor, bool curveLeft, int expectedEpoch, Action onArrive, float sizeScale = 1f, int dotCount = RelayTrailDots, bool useSolidOrb = false)
        {
            if (flightLayer == null || duration <= 0f) yield break;
            int count = Mathf.Max(2, dotCount);
            var dots = new Image[count];
            Sprite orbSprite = useSolidOrb ? GetSaleOrbSprite() : null;
            Sprite headSprite = useSolidOrb ? GetSaleStarSprite() : null;
            for (int i = 0; i < count; i++)
            {
                var r = Panel(flightLayer, "EnergyBoltDot_" + i, glowColor);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                var img = r.GetComponent<Image>();
                if (i == 0 && headSprite != null)
                {
                    img.sprite = headSprite;
                    img.preserveAspect = true;
                }
                else if (orbSprite != null)
                {
                    img.sprite = orbSprite;
                    img.preserveAspect = true;
                }
                else
                {
                    VisualSlot.Skin(img, VisualIds.VfxSaleSparkle, glowColor, true);
                }
                img.rectTransform.SetAsLastSibling();
                dots[i] = img;
                activeRelayObjects.Add(r.gameObject);
            }

            float bend = layout.CellSize * canvas.scaleFactor * (curveLeft ? -0.52f : 0.62f);
            Vector3 ctrl = new Vector3((from.x + to.x) * 0.5f + bend, (from.y + to.y) * 0.5f, from.z);
            float baseSz = layout.CellSize * 0.54f * sizeScale;
            float lagStep = (useSolidOrb ? 0.36f : 0.275f) / count;

            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float ease = p < 0.5f ? 2f * p * p : 1f - Mathf.Pow(-2f * p + 2f, 2f) * 0.5f;
                float fade = Mathf.Clamp01(Mathf.Min(p * 8f, (1f - p) * 7f));
                for (int i = 0; i < count; i++)
                {
                    float tp = Mathf.Clamp01(ease - i * lagStep);
                    dots[i].rectTransform.position = QuadraticBezier(from, ctrl, to, tp);
                    float frac = (float)i / count;
                    float sz = baseSz * (i == 0 ? 1.24f : (1f - frac * 0.70f));
                    dots[i].rectTransform.sizeDelta = new Vector2(sz, sz);
                    Color c = i == 0 ? coreColor : glowColor;
                    c.a = fade * (i == 0 ? 1f : (1f - frac * 0.72f));
                    dots[i].color = c;
                }
                yield return null;
            }

            for (int i = 0; i < count; i++)
            {
                if (dots[i] != null)
                {
                    activeRelayObjects.Remove(dots[i].gameObject);
                    Destroy(dots[i].gameObject);
                }
            }

            if (expectedEpoch == visualEpoch && onArrive != null) onArrive();
        }

        private void TriggerCartHop(bool isRival, float targetRatio, int expectedEpoch)
        {
            var cart = isRival ? rivalCart : playerCart;
            if (cart == null || targetRatio <= 0.001f || expectedEpoch != visualEpoch) return;
            ref Coroutine slot = ref (isRival ? ref rivalCartHopCoroutine : ref playerCartHopCoroutine);
            if (slot != null) StopCoroutine(slot);
            slot = StartCoroutine(HopCart(cart, isRival, expectedEpoch));
        }

        private IEnumerator HopCart(Image cart, bool isRival, int expectedEpoch)
        {
            if (cart == null) yield break;
            var rt = cart.rectTransform;
            float duration = 0.34f;
            float tiltSign = isRival ? 1f : -1f;
            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float arc = Mathf.Sin(p * Mathf.PI);
                float scale = 1f + 0.20f * arc;
                float tilt = tiltSign * 8.5f * Mathf.Sin(p * Mathf.PI * 1.5f) * (1f - p);
                rt.localScale = Vector3.one * scale;
                rt.localRotation = Quaternion.Euler(0f, 0f, tilt);
                yield return null;
            }
            if (expectedEpoch != visualEpoch) yield break;
            if (cart != null)
            {
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;
            }
            if (isRival) rivalCartHopCoroutine = null;
            else playerCartHopCoroutine = null;
        }

        private IEnumerator PulseRectScale(RectTransform target, float peakScale, float duration, int expectedEpoch)
        {
            if (target == null || duration <= 0f) yield break;
            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float s = 1f + (peakScale - 1f) * Mathf.Sin(p * Mathf.PI);
                target.localScale = Vector3.one * s;
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }

        private IEnumerator ShakeRectHorizontal(RectTransform target, float amplitudePx, float duration, int expectedEpoch)
        {
            if (target == null || duration <= 0f) yield break;
            Vector2 origin = target.anchoredPosition;
            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float damp = 1f - p;
                target.anchoredPosition = origin + new Vector2(Mathf.Sin(p * Mathf.PI * 5f) * amplitudePx * damp, 0f);
                yield return null;
            }
            if (target != null) target.anchoredPosition = origin;
        }

        private static Sprite GetProgressStarSprite(bool isRival)
        {
            ref Sprite slot = ref (isRival ? ref cachedRivalStarSprite : ref cachedPlayerStarSprite);
            if (slot != null) return slot;
            const int sz = 96;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            Color rim = isRival ? new Color(0.608f, 0.141f, 0.847f, 1f) : new Color(0.051f, 0.482f, 0.902f, 1f);
            Color core = isRival ? new Color(1f, 0.95f, 0.99f, 1f) : new Color(0.95f, 0.996f, 1f, 1f);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float ax = Mathf.Abs((x - half) / half);
                    float ay = Mathf.Abs((y - half) / half);
                    float starDist = Mathf.Pow(ax, 0.54f) + Mathf.Pow(ay, 0.54f);
                    float outerA = Mathf.Clamp01((0.96f - starDist) / 0.10f);
                    if (outerA <= 0.004f) continue;
                    float coreMask = Mathf.Clamp01((0.70f - starDist) / 0.10f);
                    Color c = Color.Lerp(rim, core, coreMask);
                    c.a = outerA;
                    px[y * sz + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            slot = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return slot;
        }

        private static Sprite GetBarSheenSprite()
        {
            if (cachedSheenSprite != null) return cachedSheenSprite;
            const int w = 64, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float slant = (y / (float)(h - 1) - 0.5f) * 0.28f;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1) + slant;
                    float d = Mathf.Abs(u - 0.5f) / 0.36f;
                    float a = Mathf.Clamp01(1f - d * d);
                    a = a * a;
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedSheenSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return cachedSheenSprite;
        }

        private IEnumerator AnimateProgressRibbonFlight(Vector3 fromWorld, Vector3 toWorld, float duration, float delay,
            bool isRival, int expectedEpoch, Action onArrive)
        {
            if (delay > 0f)
            {
                for (float d = 0f; d < delay && expectedEpoch == visualEpoch; d += Time.unscaledDeltaTime)
                    yield return null;
                if (expectedEpoch != visualEpoch) yield break;
            }
            if (flightLayer == null || duration <= 0f)
            {
                onArrive?.Invoke();
                yield break;
            }

            var ribRect = Panel(flightLayer, isRival ? "RivalProgressRibbon" : "PlayerProgressRibbon", Color.clear, false);
            Stretch(ribRect, 0f, 0f, 1f, 1f);
            ribRect.gameObject.AddComponent<CanvasRenderer>();
            var ribbon = ribRect.gameObject.AddComponent<SaleRibbonGraphic>();
            ribbon.raycastTarget = false;
            ribRect.SetAsLastSibling();
            activeRelayObjects.Add(ribRect.gameObject);

            var headRect = Panel(flightLayer, isRival ? "RivalRibbonHead" : "PlayerRibbonHead", Color.white);
            headRect.anchorMin = headRect.anchorMax = headRect.pivot = new Vector2(.5f, .5f);
            var headImg = headRect.GetComponent<Image>();
            headImg.sprite = GetProgressStarSprite(isRival);
            headImg.preserveAspect = true;
            headRect.SetAsLastSibling();
            activeRelayObjects.Add(headRect.gameObject);

            Vector2 p0 = flightLayer.InverseTransformPoint(fromWorld);
            Vector2 p2 = flightLayer.InverseTransformPoint(toWorld);
            Vector2 delta = p2 - p0;
            float dist = delta.magnitude;
            // Smart proportional curve: stays compact on short vertical drops (never shoots over Player Avatar!)
            // and glides cleanly inward on diagonal sweeps.
            float bendMag = Mathf.Min(layout.CellSize * 0.36f, dist * 0.24f);
            float bendDir = isRival ? 0.65f : (delta.x >= 0f ? -0.52f : 0.72f);
            Vector2 p1 = (p0 + p2) * 0.5f + new Vector2(bendMag * bendDir, -Mathf.Min(10f, dist * 0.08f));

            float maxWidth = Mathf.Max(5.2f, layout.CellSize * 0.105f);
            float rimPad = Mathf.Max(3.0f, layout.CellSize * 0.052f);
            float headSz = layout.CellSize * 0.40f;
            Color32 rimCol = isRival ? RivalRibbonRim : PlayerRibbonRim;
            Color32 coreCol = isRival ? RivalRibbonCore : PlayerRibbonCore;

            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float ease = p < 0.5f ? 2f * p * p : 1f - Mathf.Pow(-2f * p + 2f, 2f) * 0.5f;
                float fade = Mathf.Clamp01(Mathf.Min(p * 7.5f, (1f - p) * 6.5f));

                float uStart = Mathf.Max(0f, ease - 0.42f);
                ribbon.SetRibbon(p0, p1, p2, uStart, ease, maxWidth, rimPad, rimCol, coreCol, fade);

                Vector2 headLocal = SaleRibbonGraphic.EvalBezier(p0, p1, p2, ease);
                headRect.anchoredPosition = headLocal;
                headRect.sizeDelta = new Vector2(headSz, headSz);
                headRect.localRotation = Quaternion.Euler(0f, 0f, p * (isRival ? -230f : 230f));
                headImg.color = new Color(1f, 1f, 1f, fade);
                yield return null;
            }

            if (ribRect != null) { activeRelayObjects.Remove(ribRect.gameObject); Destroy(ribRect.gameObject); }
            if (headRect != null) { activeRelayObjects.Remove(headRect.gameObject); Destroy(headRect.gameObject); }
            if (expectedEpoch == visualEpoch) onArrive?.Invoke();
        }

        private IEnumerator AnimateProgressImpact(bool isRival, Color tint, int expectedEpoch)
        {
            if (flightLayer == null) yield break;
            var glow = isRival
                ? EnsureTipGlow(ref rivalTipGlow, "RivalTipGlow", tint)
                : EnsureTipGlow(ref playerTipGlow, "PlayerTipGlow", tint);
            var fill = isRival ? rivalFill : playerFill;

            const int sparkCount = 5;
            var sparks = new Image[sparkCount];
            var angles = new float[sparkCount];
            var dists = new float[sparkCount];
            var starSp = GetProgressStarSprite(isRival);
            for (int i = 0; i < sparkCount; i++)
            {
                var r = Panel(flightLayer, (isRival ? "RivalImpactStar_" : "PlayerImpactStar_") + i, Color.white);
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
                var img = r.GetComponent<Image>();
                img.sprite = starSp;
                img.preserveAspect = true;
                r.SetAsLastSibling();
                sparks[i] = img;
                angles[i] = (i / (float)sparkCount) * Mathf.PI * 2f + (isRival ? -0.35f : 0.35f);
                dists[i] = layout.CellSize * canvas.scaleFactor * (0.30f + (i % 2) * 0.14f);
                activeRelayObjects.Add(r.gameObject);
            }

            if (glow != null)
            {
                glow.enabled = true;
                glow.rectTransform.SetAsLastSibling();
            }

            const float duration = 0.30f;
            float baseGlowSz = layout.CellSize * 0.92f;
            float baseSparkSz = layout.CellSize * 0.26f;

            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float ease = 1f - (1f - p) * (1f - p) * (1f - p);
                // Track live moving P2 badge position so the burst never lags behind!
                Vector3 livePos = GetProgressTipPosition(fill, isRival);

                if (glow != null)
                {
                    glow.rectTransform.position = livePos;
                    float gSz = baseGlowSz * Mathf.Lerp(0.45f, 1.32f, ease);
                    glow.rectTransform.sizeDelta = new Vector2(gSz, gSz);
                    var gc = tint;
                    gc.a = Mathf.Sin(p * Mathf.PI) * 0.88f;
                    glow.color = gc;
                }

                for (int i = 0; i < sparkCount; i++)
                {
                    if (sparks[i] == null) continue;
                    float d = dists[i] * ease;
                    sparks[i].rectTransform.position = livePos + new Vector3(Mathf.Cos(angles[i]) * d, Mathf.Sin(angles[i]) * d, 0f);
                    float sSz = baseSparkSz * (1f - p * 0.45f) * (i % 2 == 0 ? 1.12f : 0.88f);
                    sparks[i].rectTransform.sizeDelta = new Vector2(sSz, sSz);
                    sparks[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, p * 140f);
                    sparks[i].color = new Color(1f, 1f, 1f, 1f - p);
                }
                yield return null;
            }

            if (glow != null) glow.enabled = false;
            for (int i = 0; i < sparkCount; i++)
            {
                if (sparks[i] != null)
                {
                    activeRelayObjects.Remove(sparks[i].gameObject);
                    Destroy(sparks[i].gameObject);
                }
            }
        }

        private IEnumerator AnimateBarSheen(RectTransform fill, bool isRival, int expectedEpoch)
        {
            if (fill == null || fill.parent == null) yield break;
            var track = fill.parent as RectTransform;
            if (track == null) yield break;

            var maskRect = Panel(track, "BarSheenClip", Color.clear, false);
            Stretch(maskRect, 0f, 0f, 1f, 1f);
            maskRect.gameObject.AddComponent<RectMask2D>();
            maskRect.SetAsLastSibling();
            activeRelayObjects.Add(maskRect.gameObject);

            var sheenRect = Panel(maskRect, "BarSheen", Color.white);
            var sheenImg = sheenRect.GetComponent<Image>();
            sheenImg.sprite = GetBarSheenSprite();
            sheenImg.preserveAspect = false;

            const float duration = 0.34f;
            const float widthNorm = 0.42f;
            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float ease = 1f - (1f - p) * (1f - p);
                float fillAmt = VisualFillAmount(isRival ? displayedRivalFill : displayedPlayerFill);
                if (fillAmt <= 0.01f) { sheenImg.color = Color.clear; yield return null; continue; }

                // Clip strictly to the filled portion of TrackInterior so sheen never spills onto the empty dark track.
                if (isRival) Stretch(maskRect, 1f - fillAmt, 0f, 1f, 1f);
                else Stretch(maskRect, 0f, 0f, fillAmt, 1f);
                float x0 = isRival
                    ? Mathf.Lerp(1.05f, -widthNorm, ease)
                    : Mathf.Lerp(-widthNorm, 1.05f, ease);
                Stretch(sheenRect, x0, 0f, x0 + widthNorm, 1f);
                float alpha = Mathf.Sin(p * Mathf.PI) * 0.85f;
                sheenImg.color = new Color(1f, 1f, 1f, alpha);
                yield return null;
            }

            if (maskRect != null)
            {
                activeRelayObjects.Remove(maskRect.gameObject);
                Destroy(maskRect.gameObject);
            }
        }

        private IEnumerator PulseImpactGlow(Image glow, Vector3 pos, Color tint, float duration, int expectedEpoch)
        {
            if (glow == null || duration <= 0f) yield break;
            glow.enabled = true;
            glow.rectTransform.SetAsLastSibling();
            glow.rectTransform.position = pos;
            float baseSize = layout.CellSize * 1.05f;
            for (float t = 0f; t < duration && expectedEpoch == visualEpoch; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                float sz = baseSize * Mathf.Lerp(0.45f, 1.40f, 1f - (1f - p) * (1f - p));
                glow.rectTransform.sizeDelta = new Vector2(sz, sz);
                var c = tint;
                c.a = Mathf.Sin(p * Mathf.PI) * 0.92f;
                glow.color = c;
                yield return null;
            }
            glow.enabled = false;
        }
    }
}
