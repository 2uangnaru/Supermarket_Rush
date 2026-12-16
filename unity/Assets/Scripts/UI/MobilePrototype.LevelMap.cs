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
        private const string MapUnlockAnimation = "ANIM_15", MapCurrentAnimation = "ANIM_16";
        private const string MainBg = "MAIN_BG_01", MainPath = "MAP_PATH_01";
        private const string MainLogo = "MAIN_LOGO_01", MainPlay = "MAIN_PLAY_01";
        private const string MainSettings = "MAIN_SETTINGS_01", MainNav = "MAIN_NAV_01";
        private const float MapUnlockDuration = .78f;
        private static readonly Color MapPurple = new Color32(110, 53, 126, 255);
        private static readonly Color MapGreen = new Color32(99, 170, 85, 255);
        private static readonly Color MapGold = new Color32(255, 201, 36, 255);
        private static readonly Color MapGray = new Color32(124, 120, 133, 255);
        private static readonly string[] MapCharacterArt =
            { "MAIN_CHAR_IDLE", "MAIN_CHAR_WIN", "MAIN_CHAR_LOSE", "MAIN_CHAR_WIN_STREAK" };
        private static readonly string[] MapPreviewArt =
        {
            "MAIN_LIVES_01", "MAIN_COIN_01", "MAIN_DAILY_REWARD", "MAIN_EVENTS", "MAIN_SPECIAL_OFFER",
            "MAIN_SEASON_PASS", "MAIN_STARTER_PACK", "MAIN_DAILY_CHALLENGE", "MAIN_SHOP_01", "MAIN_CHALLENGE_01"
        };
        private static readonly string[] MapArt =
        {
            MainBg, MainPath, MainLogo, MainPlay, MainSettings, MainNav, "MAP_NODE_COMPLETED", "MAP_NODE_CURRENT",
            "MAP_NODE_LOCKED", "MAP_COMPLETED_ICON", "MAP_LOCK_ICON", "MAP_CURRENT_GLOW",
            "MAP_CURRENT_HIGHLIGHT", "MAP_NODE_SHADOW"
        };
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private bool mainVisualPreview;
#endif
        private enum MapPose { Idle, Win, Lose, WinStreak }

        private readonly List<MapNode> mapNodes = new List<MapNode>();
        private RectTransform mapBackdrop, mapView, mapFrame, mapViewport, mapChrome, mapNavBleed;
        private RawImage mapBackground;
        private Image mapCharacter;
        private Rect mapSafeRect;
        private Vector2 mapCanvasSize, mapSafeOrigin;
        private float mapWidth, mapUnlockElapsed, mapPoseUntil;
        private bool mapUnlockAnimating, mapResultRecorded;
        private int pendingUnlock = -1;
        private MapPose pendingMapPose, mapPose;
        private Coroutine mapMotion;

        private sealed class MapNode
        {
            public int Index;
            public RectTransform Rect;
            public CanvasGroup Group;
            public Button Button;
            public Image Face, Glow, Highlight, Badge;
            public TMP_Text Number;
            public MapNodeState? State;
            public string Animation;
        }

        private static void PrepareMapArt()
        {
            foreach (string key in MapArt) VisualSlot.Find(key);
            foreach (string key in MapCharacterArt) VisualSlot.Find(key);
        }

        private void ShowLevelMap()
        {
            CancelTutorialSearch();
            tracker?.Quit("home");
            reactionToken++;
            visualEpoch++;
            ResetVisualTransforms();
            FinishSoldOutStamps();
            SetGameplayVisible(false);
            CloseModal();
            CloseLevelMap();
            screen = "map";

            mapBackdrop = Panel(canvas.GetComponent<RectTransform>(), "MAP_BACKDROP", new Color32(249, 171, 159, 255));
            mapBackdrop.SetAsFirstSibling();
            Stretch(mapBackdrop, 0, 0, 1, 1);
            var background = Panel(mapBackdrop, MainBg, Color.clear, false);
            Stretch(background, 0, 0, 1, 1);
            mapBackground = background.gameObject.AddComponent<RawImage>();
            mapBackground.texture = VisualSlot.Find(MainBg)?.texture;
            var bleed = Resources.Load<Material>("Visuals/MainBackdropBleed");
            if (bleed != null) mapBackground.material = bleed;
            mapBackground.enabled = mapBackground.texture != null;
            mapBackground.raycastTarget = false;
            VisualSlot.Mark(mapBackground, MainBg);

            mapView = Panel(safe, "MAP_01", Color.clear, false);
            Stretch(mapView, 0, 0, 1, 1);
            VisualSlot.Mark(mapView, "MAP_01");
            mapFrame = Panel(mapView, "MAP_FRAME", Color.clear, false);
            var path = SpriteSlot(mapFrame, MainPath, 0, 0, 1, 1);
            VisualSlot.Mark(path, "MAP_PATH_01");
            mapViewport = Panel(mapFrame, "MAP_VIEWPORT", Color.clear, false);
            Stretch(mapViewport, 0, 0, 1, 1);

            int current = progress.ContinueLevel - 1;
            int saved = savedAttempt == null ? -1 : IndexOfLevel(savedAttempt.levelId);
            if (!progress.CanPlay(saved + 1)) saved = -1;
            mapUnlockAnimating = pendingUnlock == current && !feel.reducedMotion;
            pendingUnlock = -1;
            mapUnlockElapsed = 0;
            int first = LevelMapLayout.FirstIndex(current, mapUnlockAnimating && !progress.Complete);
            int last = LevelMapLayout.LastIndex(progress.Total, current);
            for (int i = first; i <= last; i++) AddMapNode(i, saved);

            mapCharacter = SpriteSlot(mapFrame, MapCharacterArt[0], 0, 0, 0, 0);
            VisualSlot.Mark(mapCharacter, "MAP_FIXED_CHARACTER");
            mapPose = MapPose.Idle;
            if (pendingMapPose != MapPose.Idle)
            {
                SetMapPose(pendingMapPose);
                mapPoseUntil = Time.unscaledTime + (mapPose == MapPose.Win ? 1.5f : 2f);
                pendingMapPose = MapPose.Idle;
            }

            mapChrome = Panel(mapView, "MAP_CHROME", Color.clear, false);
            BuildFixedMapChrome(saved, current);
            mapCanvasSize = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            ResizeLevelMap();
            if (mapUnlockAnimating) mapMotion = StartCoroutine(AnimateMapUnlock());
        }

        private void BuildFixedMapChrome(int saved, int current)
        {
            var header = Panel(mapChrome, "MAP_HEADER", Color.clear, false);
            Stretch(header, 0, 0, 1, 1);
            var logo = SpriteSlot(header, MainLogo, .027f, .923f, .321f, .995f);
            if (logo.sprite == null) VisualSlot.Skin(logo, VisualIds.Logo, Color.white, true);
            logo.enabled = logo.sprite != null;
            ModalButton(header, "MAP_SETTINGS", "Settings", .943f, .992f, () => ShowSettings("map"),
                .881f, .976f, VisualSlot.Find(MainSettings) != null ? MainSettings : VisualIds.Settings, true);

            mapNavBleed = Panel(mapBackdrop, "MAIN_NAV_BLEED", new Color32(120, 52, 188, 255));
            var nav = SpriteSlot(mapChrome, MainNav, 0, 0, 1, .102f);
            nav.enabled = true;
            nav.preserveAspect = false;
            if (nav.sprite == null) nav.color = MapPurple;
            string action = progress.Complete ? "Replay" : saved == current ? "Continue" : "Play";
            string playArt = action == "Play" && VisualSlot.Find(MainPlay) != null ? MainPlay : "UI_BUTTON_PRIMARY";
            ModalButton(mapChrome, "MAP_PLAY", action, .017f, .126f, () => SelectMapLevel(current),
                .284f, .716f, playArt, playArt == MainPlay, TypographyPresetId.PrimaryButton);
            if (saved >= 0 && saved != current)
                ModalButton(mapChrome, "MAP_CONTINUE", "Continue Level " + (saved + 1), .125f, .168f,
                    () => SelectMapLevel(saved), .292f, .708f, preset: TypographyPresetId.SecondaryButton);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (mainVisualPreview) BuildMainVisualPreview();
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void BuildMainVisualPreview()
        {
            // Only layout review. No click targets, store logic, timers, or persisted resource counts.
            SpriteSlot(mapChrome, MapPreviewArt[0], .344f, .938f, .593f, .994f);
            SpriteSlot(mapChrome, MapPreviewArt[1], .604f, .938f, .863f, .994f);
            SpriteSlot(mapFrame, MapPreviewArt[2], .012f, .801f, .183f, .888f);
            SpriteSlot(mapFrame, MapPreviewArt[3], .012f, .666f, .183f, .756f);
            SpriteSlot(mapFrame, MapPreviewArt[4], .012f, .555f, .183f, .644f);
            SpriteSlot(mapFrame, MapPreviewArt[5], .813f, .787f, .988f, .886f);
            SpriteSlot(mapFrame, MapPreviewArt[6], .813f, .669f, .988f, .772f);
            SpriteSlot(mapFrame, MapPreviewArt[7], .813f, .536f, .988f, .635f);
            SpriteSlot(mapChrome, MapPreviewArt[8], .09f, .018f, .24f, .114f);
            SpriteSlot(mapChrome, MapPreviewArt[9], .726f, .018f, .947f, .117f);
        }
#endif

        private void SetMapPose(MapPose pose)
        {
            mapPose = pose;
            mapCharacter.sprite = VisualSlot.Find(MapCharacterArt[(int)pose]);
            if (mapCharacter.sprite == null) mapCharacter.sprite = VisualSlot.Find(MapCharacterArt[0]);
            mapCharacter.enabled = mapCharacter.sprite != null;
        }

        private void RecordMapResult(Outcome outcome)
        {
            if (mapResultRecorded || outcome == Outcome.Playing || debugPlayMode) return;
            mapResultRecorded = true;
            bool cleared = progress.RecordResult(levelIndex + 1, outcome);
            if (cleared)
            {
                PlayerPrefs.SetInt(ProgressKey, progress.Cleared);
                pendingUnlock = progress.ContinueLevel - 1;
            }
            PlayerPrefs.SetInt(ProgressKey + ".streak", progress.ConsecutiveWins);
            pendingMapPose = outcome != Outcome.Win ? MapPose.Lose :
                progress.ConsecutiveWins >= 3 ? MapPose.WinStreak : MapPose.Win;
        }

        private void AddMapNode(int index, int saved)
        {
            var rect = Panel(mapViewport, "MapNode", Color.clear);
            var hit = rect.GetComponent<Image>();
            hit.raycastTarget = true;
            VisualSlot.Mark(hit, "MAP_LEVEL_" + (index + 1).ToString("00"));

            var node = new MapNode
            {
                Index = index,
                Rect = rect,
                Group = rect.gameObject.AddComponent<CanvasGroup>(),
                Button = rect.gameObject.AddComponent<Button>()
            };
            SpriteSlot(rect, "MAP_NODE_SHADOW", -.10f, -.165f, 1.10f, .375f);
            node.Glow = SpriteSlot(rect, "MAP_CURRENT_GLOW", -.22f, -.24f, 1.22f, 1.08f);
            node.Highlight = SpriteSlot(rect, "MAP_CURRENT_HIGHLIGHT", -.205f, .77f, .425f, 1.37f);
            node.Face = SpriteSlot(rect, "MAP_NODE_FACE", 0, 0, 1, 1);
            node.Number = Label(rect, "MAP_LEVEL_NUMBER", TypographyPresetId.MapLevelNumber, (index + 1).ToString());
            Stretch(node.Number.rectTransform, .14f, .24f, .86f, .92f);
            node.Badge = SpriteSlot(rect, "MAP_LEVEL_BADGE", .70f, .04f, 1.01f, .47f);
            node.Button.transition = Selectable.Transition.None;
            node.Button.onClick.AddListener(() => SelectMapLevel(index));

            if (saved == index)
            {
                var resume = Panel(rect, "MAP_SAVED_ATTEMPT", Pink);
                Stretch(resume, .17f, -.13f, .83f, .14f);
                VisualSlot.Skin(resume.GetComponent<Image>(), VisualIds.Turn, Pink);
                ModalText(resume, "MAP_RESUME_TEXT", "Saved", .05f, .95f, TypographyPresetId.BadgeLabel);
            }
            mapNodes.Add(node);
        }

        private void ApplyMapNodeState(MapNode node, MapNodeState state)
        {
            if (node.State == state) return;
            node.State = state;
            bool current = state == MapNodeState.Current;
            bool completed = state == MapNodeState.Completed;
            string art = current ? "MAP_NODE_CURRENT" : completed ? "MAP_NODE_COMPLETED" : "MAP_NODE_LOCKED";
            VisualSlot.Skin(node.Face, art, current ? MapGold : completed ? MapGreen : MapGray, true);
            VisualSlot.Mark(node.Face, art);
            node.Face.enabled = true;
            node.Glow.enabled = current && node.Glow.sprite != null;
            node.Highlight.enabled = current && node.Highlight.sprite != null;
            node.Glow.rectTransform.localScale = Vector3.one;
            node.Badge.sprite = current ? null : VisualSlot.Find(completed ? "MAP_COMPLETED_ICON" : "MAP_LOCK_ICON");
            node.Badge.enabled = node.Badge.sprite != null;
            node.Badge.rectTransform.localScale = Vector3.one;
            typography.ApplyMapNodeTone(node.Number, state);
        }

        private void SelectMapLevel(int index)
        {
            if (screen != "map" || busy || loadingView != null || !progress.CanPlay(index + 1)) return;
            StopMapMotion();
            if (savedAttempt == null || savedAttempt.levelId == catalog.levels[index].id)
            {
                StartMapLevel(index, savedAttempt != null);
                return;
            }

            screen = "confirm";
            var panel = OpenModal("MAP_DISCARD_01", 1.16f, .24f);
            var panelImg = panel.GetComponent<Image>();
            SkinPanel(panelImg, "SET_01_PANEL", Cream);
            if (panelImg.sprite != null)
                ModalText(panel, "MAP_DISCARD_TITLE", "Leave saved level?", .80f, .96f,
                    TypographyPresetId.ScreenTitle, 48f, outline: TypographyPalette.OutlineRed);
            else
                ModalText(panel, "MAP_DISCARD_TITLE", "Leave saved level?", .80f, .96f,
                    TypographyPresetId.ScreenTitle, 48f, color: TypographyPalette.TextDarkBrown,
                    useOutline: false, useShadow: false);
            ModalText(panel, "MAP_DISCARD_TEXT", "Starting another level will discard your saved attempt.", .35f, .70f,
                TypographyPresetId.BodyText, 36f);
            ModalButton(panel, "MAP_DISCARD_CANCEL", "Keep Save", .12f, .29f, NavigateBack, .11f, .48f,
                preset: TypographyPresetId.SecondaryButton);
            ModalButton(panel, "MAP_DISCARD_CONFIRM", "Start Level " + (index + 1), .12f, .29f,
                () => StartMapLevel(index), .52f, .89f, VisualIds.Turn,
                preset: TypographyPresetId.SecondaryButton, outlineOverride: TypographyPalette.OutlineRed);
        }

        private void ResizeLevelMap()
        {
            var safeRect = mapView.rect;
            var canvasSize = mapBackdrop.rect.size;
            Vector2 safeOrigin = mapBackdrop.InverseTransformPoint(mapView.TransformPoint(safeRect.min));
            if ((safeRect == mapSafeRect && canvasSize == mapCanvasSize && safeOrigin == mapSafeOrigin) ||
                safeRect.width <= 0 || safeRect.height <= 0) return;
            mapSafeRect = safeRect;
            mapCanvasSize = canvasSize;
            mapSafeOrigin = safeOrigin;

            const float aspect = (float)LevelMapLayout.ReferenceWidth / LevelMapLayout.ReferenceHeight;
            mapWidth = Mathf.Min(safeRect.width, safeRect.height * aspect);
            float height = mapWidth / aspect;
            mapFrame.anchorMin = mapFrame.anchorMax = new Vector2(.5f, 0);
            mapFrame.pivot = new Vector2(.5f, 0);
            mapFrame.anchoredPosition = new Vector2(0, Mathf.Max(0, safeRect.height - height) * .31f);
            mapFrame.sizeDelta = new Vector2(mapWidth, height);
            Stretch(mapChrome, .5f, 0, .5f, 1);
            mapChrome.offsetMin = new Vector2(-mapWidth * .5f, 0);
            mapChrome.offsetMax = new Vector2(mapWidth * .5f, 0);

            var character = mapCharacter.rectTransform;
            character.anchorMin = character.anchorMax = new Vector2(.012f, .189f);
            character.pivot = Vector2.zero;
            character.anchoredPosition = Vector2.zero;
            float characterWidth = mapWidth * .450f;
            character.sizeDelta = new Vector2(characterWidth, characterWidth * 425f / 360f);

            Stretch(mapNavBleed, 0, 0, 1, safe.anchorMin.y);
            mapNavBleed.offsetMax = new Vector2(0, 2);
            mapFrame.ForceUpdateRectTransforms();
            // Base art and path share the same reference canvas. Blank space beyond the frame
            // samples the texture edge instead of cropping the artwork or distorting its perspective.
            Vector3 corner = mapFrame.TransformPoint(mapFrame.rect.min);
            Vector3 local = mapBackdrop.InverseTransformPoint(corner);
            var backdrop = mapBackdrop.rect;
            mapBackground.uvRect = new Rect((backdrop.xMin - local.x) / mapWidth,
                (backdrop.yMin - local.y) / height, canvasSize.x / mapWidth, canvasSize.y / height);
            RenderMapNodes();
        }

        private void RenderMapNodes()
        {
            int current = progress.ContinueLevel - 1;
            bool sliding = mapUnlockAnimating && !progress.Complete;
            int completed = progress.Complete ? current : current - 1;
            float elapsed = mapUnlockElapsed;
            float slide = sliding ? Ease(.15f, .71f, elapsed) : 1;

            foreach (var node in mapNodes)
            {
                bool departing = node.Index < current + LevelMapLayout.FirstSlot;
                node.Rect.gameObject.SetActive(mapUnlockAnimating || !departing);
                if (!node.Rect.gameObject.activeSelf) continue;

                float slot = node.Index - current + (1 - slide);
                var placement = LevelMapLayout.Placement(slot);
                node.Rect.anchorMin = node.Rect.anchorMax = new Vector2((float)placement.X, (float)placement.Y);
                node.Rect.anchoredPosition = Vector2.zero;
                float diameter = (float)placement.Width * mapWidth;
                node.Rect.sizeDelta = new Vector2(diameter, diameter * .745f);
                TypographySystem.ApplyMapNodeSize(node.Number, node.Index + 1, diameter);

                float alpha = 1;
                if (departing) alpha = 1 - Ease(.16f, .29f, elapsed);
                else if (sliding && node.Index == current + LevelMapLayout.LastSlot)
                    alpha = Ease(.44f, .72f, elapsed);
                node.Group.alpha = alpha;

                var state = LevelMapLayout.State(progress, node.Index);
                if (mapUnlockAnimating)
                {
                    if (node.Index == completed && elapsed < .10f) state = MapNodeState.Current;
                    else if (sliding && node.Index == current && elapsed < .57f) state = MapNodeState.Locked;
                }
                ApplyMapNodeState(node, state);
                node.Group.blocksRaycasts = !departing && alpha >= .98f;
                node.Button.interactable = !departing && state != MapNodeState.Locked;
                node.Animation = mapUnlockAnimating ? MapUnlockAnimation : null;

                if (mapUnlockAnimating && node.Index == completed && state == MapNodeState.Completed)
                {
                    float pop = Mathf.InverseLerp(.10f, .33f, elapsed);
                    float scale = Mathf.Lerp(0, 1, pop) + .38f * Mathf.Sin(pop * Mathf.PI);
                    node.Badge.rectTransform.localScale = Vector3.one * Mathf.Max(.025f, scale);
                }
                else node.Badge.rectTransform.localScale = Vector3.one;

                float highlightAlpha = sliding && node.Index == current ? Ease(.57f, .75f, elapsed) : 1;
                node.Glow.color = node.Highlight.color = new Color(1, 1, 1, highlightAlpha);
            }
        }

        private static float Ease(float start, float end, float elapsed) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, elapsed));

        private IEnumerator AnimateMapUnlock()
        {
            for (float elapsed = 0; elapsed < MapUnlockDuration; elapsed += Time.unscaledDeltaTime)
            {
                mapUnlockElapsed = elapsed;
                RenderMapNodes();
                yield return null;
            }
            mapUnlockAnimating = false;
            mapMotion = null;
            RenderMapNodes();
        }

        private void StopMapMotion()
        {
            if (mapMotion != null)
            {
                StopCoroutine(mapMotion);
                mapMotion = null;
            }
            if (!mapUnlockAnimating) return;
            mapUnlockAnimating = false;
            RenderMapNodes();
        }

        private void TickLevelMap()
        {
            if (mapView == null) return;
            ResizeLevelMap();
            if (screen != "map" || appPaused || loadingView != null) return;

            float now = Time.unscaledTime;
            if (mapPose != MapPose.Idle && now >= mapPoseUntil) SetMapPose(MapPose.Idle);
            if (mapUnlockAnimating || progress.Complete) return;

            foreach (var node in mapNodes)
            {
                if (node.State != MapNodeState.Current) continue;
                node.Animation = feel.reducedMotion ? null : MapCurrentAnimation;
                float pulse = node.Animation == null ? 1 : 1 + .028f * Mathf.Sin(now * 2.65f);
                node.Glow.rectTransform.localScale = Vector3.one * pulse;
                break;
            }
        }

        private void CloseLevelMap()
        {
            if (mapView == null) return;
            StopMapMotion();
            mapBackdrop.gameObject.SetActive(false);
            mapView.gameObject.SetActive(false);
            Destroy(mapBackdrop.gameObject);
            Destroy(mapView.gameObject);
            mapBackdrop = mapView = mapFrame = mapViewport = mapChrome = mapNavBleed = null;
            mapBackground = null;
            mapCharacter = null;
            mapNodes.Clear();
        }
    }
}
