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
        private const float ProgressRelayDuration = 0.24f;
        private const float ProgressSmoothDuration = 0.24f;
        private const float RivalBoltDuration = 0.32f;
        private const float SaleSparkFlightDuration = 0.48f;
        private const float BeatAfterSwap = 0.045f;
        private const float BeatBeforeCascade = 0.055f;
        private const float BeatBeforeRivalGrab = 0.18f;

        private static readonly Color PlayerBoltGlow = new Color(0.28f, 0.84f, 1f, 1f);
        private static readonly Color PlayerBoltCore = new Color(0.95f, 0.99f, 1f, 1f);
        private static readonly Color RivalBoltGlow = new Color(0.88f, 0.33f, 0.84f, 1f);
        private static readonly Color RivalBoltCore = new Color(1f, 0.90f, 0.98f, 1f);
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

        private void UpdateProgressCart(bool isRival, float ratio)
        {
            var cart = isRival ? rivalCart : playerCart;
            if (cart == null) return;
            float clamped = Mathf.Clamp01(ratio);
            // Only show the shopping trolley once actual progress exists (> 0%) so empty bars stay 100% clean
            // with zero pre-offset cart and zero Avatar overlap.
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
            // Track the leading tip of TrackInterior in VersusRow space (Player 0.195..0.422, Rival 0.805..0.578),
            // clamped strictly so P2 round badge clears BOTH Avatar rims at low % AND stays cleanly separated from VS at 100%.
            // (At 100%: Player right edge 0.378 + 0.039 = 0.417 < VS 0.425; Rival left edge 0.622 - 0.039 = 0.583 > VS 0.575.)
            float tipX = isRival ? Mathf.Lerp(0.805f, 0.578f, clamped) : Mathf.Lerp(0.195f, 0.422f, clamped);
            float cx = isRival ? Mathf.Clamp(tipX, 0.622f, 0.758f) : Mathf.Clamp(tipX, 0.242f, 0.378f);
            const float halfW = 0.039f;
            Stretch(cart.rectTransform, cx - halfW, 0.27f, cx + halfW, 0.73f);
        }

        private void SetPlayerFillVisual(float ratio)
        {
            displayedPlayerFill = Mathf.Clamp01(ratio);
            if (playerFillImage != null && playerFillImage.sprite != null)
            {
                playerFillImage.fillAmount = displayedPlayerFill;
            }
            else if (playerFill != null)
            {
                Stretch(playerFill, 0f, 0f, displayedPlayerFill, 1f);
            }
            UpdateProgressCart(isRival: false, displayedPlayerFill);
        }

        private void SetRivalFillVisual(float ratio)
        {
            displayedRivalFill = Mathf.Clamp01(ratio);
            if (rivalFillImage != null && rivalFillImage.sprite != null)
            {
                rivalFillImage.fillAmount = displayedRivalFill;
            }
            else if (rivalFill != null)
            {
                Stretch(rivalFill, 1f - displayedRivalFill, 0f, 1f, 1f);
            }
            UpdateProgressCart(isRival: true, displayedRivalFill);
        }

        private void SmoothPlayerFillTo(float targetRatio, int expectedEpoch)
        {
            float clamped = Mathf.Clamp01(targetRatio);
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
            float clamped = Mathf.Clamp01(targetRatio);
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

        private Vector3 GetProgressTipPosition(RectTransform fill, bool isRival)
        {
            var cart = isRival ? rivalCart : playerCart;
            if (cart != null && cart.enabled) return cart.rectTransform.position;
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
            float ratio = isRival ? displayedRivalFill : displayedPlayerFill;
            float t = isRival
                ? Mathf.Clamp(1f - ratio, 0.06f, 0.94f)
                : Mathf.Clamp(ratio, 0.06f, 0.94f);
            return new Vector3(Mathf.Lerp(leftX, rightX, t), y, barCorners[0].z);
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

        // Option 1 (Consolidated Relay): N matched goal items arrive into Shopping List ->
        // Shopping List pulses cleanly and fires ONE single crisp blue energy bolt into Player Progress tip,
        // smoothly gliding the blue bar right as the bolt impacts.
        private void TriggerOption1ProgressRelay(CollectionFlight[] flights, float targetPlayerRatio, int expectedEpoch)
        {
            if (feel.reducedMotion || flights == null || flights.Length == 0 || flightLayer == null)
            {
                SetPlayerFillVisual(targetPlayerRatio);
                return;
            }

            var hitItems = new HashSet<char>();
            Vector3 originSum = Vector3.zero;
            int originCount = 0;
            foreach (var f in flights)
            {
                if (!hitItems.Add(f.Item)) continue;
                if (goalSlots.TryGetValue(f.Item, out var slot) && slot.Slot != null)
                {
                    TrackPulse(PulseRectScale(slot.Slot, 1.18f, 0.22f, expectedEpoch));
                    originSum += slot.Slot.position;
                    originCount++;
                }
            }
            if (originCount == 0)
            {
                SmoothPlayerFillTo(targetPlayerRatio, expectedEpoch);
                return;
            }

            Vector3 origin = originSum / originCount;
            Vector3 target = GetProgressTipPosition(playerFill, isRival: false);
            TrackPulse(AnimateSingleEnergyBolt(origin, target, ProgressRelayDuration, PlayerBoltGlow, PlayerBoltCore,
                curveLeft: true, expectedEpoch, onArrive: () =>
                {
                    SmoothPlayerFillTo(targetPlayerRatio, expectedEpoch);
                    Vector3 liveTip = GetProgressTipPosition(playerFill, isRival: false);
                    var glow = EnsureTipGlow(ref playerTipGlow, "PlayerTipGlow", PlayerBoltGlow);
                    if (glow != null) TrackPulse(PulseImpactGlow(glow, liveTip, PlayerBoltGlow, 0.28f, expectedEpoch));
                    if (playerAvatar != null) TrackPulse(PulseRectScale(playerAvatar.rectTransform, 1.10f, 0.24f, expectedEpoch));
                    if (playerCart != null && targetPlayerRatio > 0.001f) TrackPulse(HopCart(playerCart, isRival: false, expectedEpoch));
                    vsClashTime = Time.unscaledTime;
                }));
        }

        // Same clean "ONE single bolt" rule when Rival grabs items -> purple-pink energy into Rival Progress tip,
        // smoothly gliding the Rival bar right on impact.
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
            Vector3 target = GetProgressTipPosition(rivalFill, isRival: true);
            TrackPulse(AnimateSingleEnergyBolt(origin, target, RivalBoltDuration, RivalBoltGlow, RivalBoltCore,
                curveLeft: false, expectedEpoch, onArrive: () =>
                {
                    SmoothRivalFillTo(targetRivalRatio, expectedEpoch);
                    Vector3 liveTip = GetProgressTipPosition(rivalFill, isRival: true);
                    var glow = EnsureTipGlow(ref rivalTipGlow, "RivalTipGlow", RivalBoltGlow);
                    if (glow != null) TrackPulse(PulseImpactGlow(glow, liveTip, RivalBoltGlow, 0.30f, expectedEpoch));
                    if (rivalAvatar != null) TrackPulse(PulseRectScale(rivalAvatar.rectTransform, 1.10f, 0.24f, expectedEpoch));
                    if (rivalCart != null && targetRivalRatio > 0.001f) TrackPulse(HopCart(rivalCart, isRival: true, expectedEpoch));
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
            if (cart != null)
            {
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;
            }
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
