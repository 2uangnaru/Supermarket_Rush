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
        private const string MainBg = "MAIN_CHECKOUT_BG";
        private const string CompletedBasket = "MAP_BASKET_COMPLETED_SHARED", BasketShadow = "MAP_BASKET_SHADOW";
        private const string CheckIcon = "MAP_COMPLETED_ICON", LockIcon = "MAP_LOCK_ICON", CurrentGlow = "MAP_CURRENT_GLOW";
        private const string CheckoutScan = "FX_CHECKOUT_SCAN", CheckoutSpark = "FX_CHECKOUT_SPARK";
        private const string DispatchTrail = "FX_DISPATCH_TRAIL";
        private const string MainLogo = "MAIN_LOGO_01", MainPlay = "MAIN_PLAY_01";
        private const string MainSettings = "MAIN_SETTINGS_01", MainNav = "MAIN_NAV_01";
        private const float CompleteEnd = .33f, DispatchEnd = .88f, AdvanceEnd = 1.71f, UnlockEnd = 2.10f;
        private const float DispatchWindup = .095f;
        private static readonly Color MapPurple = new Color32(110, 53, 126, 255);
        private static readonly Color MapNumberColor = new Color32(78, 14, 110, 255);
        private static readonly Color MapLockedNumberColor = new Color32(104, 60, 124, 255);
        private static readonly Color MapNumberOutline = new Color32(255, 244, 223, 160);
        private static readonly Color MapLockedNumberOutline = new Color32(238, 220, 214, 96);
        private static readonly Color MapNumberShadow = new Color32(76, 37, 95, 56);
        private static readonly Color MapLockedNumberShadow = new Color32(76, 37, 95, 42);
        private static readonly Color MapLockedLabelColor = new Color(.84f, .84f, .87f, 1);
        private static readonly (string Current, string Locked, string Label)[] DifficultyBasketArt =
        {
            ("MAP_BASKET_CURRENT_NORMAL", "MAP_BASKET_LOCKED_NORMAL", "MAP_DIFFICULTY_BADGE_NORMAL"),
            ("MAP_BASKET_CURRENT_HARD", "MAP_BASKET_LOCKED_HARD", "MAP_DIFFICULTY_BADGE_HARD"),
            ("MAP_BASKET_CURRENT_SUPER_HARD", "MAP_BASKET_LOCKED_SUPER_HARD", "MAP_DIFFICULTY_BADGE_SUPER_HARD")
        };
        private static readonly string[] MapCharacterArt =
            { "MAIN_CHAR_IDLE", "MAIN_CHAR_WIN", "MAIN_CHAR_LOSE", "MAIN_CHAR_WIN_STREAK" };
        private static readonly string[] MapPreviewArt =
        {
            "MAIN_LIVES_01", "MAIN_COIN_01", "MAIN_DAILY_REWARD", "MAIN_EVENTS", "MAIN_SPECIAL_OFFER",
            "MAIN_SEASON_PASS", "MAIN_STARTER_PACK", "MAIN_DAILY_CHALLENGE", "MAIN_SHOP_01", "MAIN_CHALLENGE_01"
        };
        private static readonly string[] MapArt =
        {
            MainBg, MainLogo, MainPlay, MainSettings, MainNav,
            CompletedBasket, BasketShadow, CheckIcon, LockIcon, CurrentGlow,
            CheckoutScan, CheckoutSpark, DispatchTrail
        };
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private bool mainVisualPreview;
#endif
        private enum MapPose { Idle = 0, Win = 1, Lose = 2, WinStreak = 3 }
        private string MainCharacterStateKey => ProgressKey + ".character-state";

        private readonly List<MapNode> mapNodes = new List<MapNode>();
        private RectTransform mapBackdrop, mapView, mapFrame, mapViewport, mapChrome, mapNav, mapNavBleed, mapPlay, mapLogo, mapSettings, mapCoinPill;
        private TMPro.TMP_Text mapCoins;
        private RawImage mapBackground;
        private CheckoutBeltGraphic mapBeltSurface;
        private Image mapCharacter;
        private Material mapRimMaterial, mapHaloMaterial, mapLockedMaterial;
        private Font mapNumberFont;
        private Rect mapSafeRect;
        private Vector2 mapCanvasSize, mapSafeOrigin;
        private float mapWidth, mapUnlockElapsed;
        private bool mapUnlockAnimating, mapResultRecorded;
        private LevelCatalog pendingCheckoutCatalog;
        private int pendingCheckoutIndex = -1;
        private int departingMapIndex = -1;
        private Coroutine mapMotion;

        private sealed class MapNode
        {
            public int Index;
            public LevelDifficulty Difficulty;
            public RectTransform Rect;
            public CanvasGroup Group;
            public Button Button;
            public Image Face, Glow, Halo, Badge, DifficultyLabel, PreviousFace, Scan, Spark, Trail, Ground;
            public Text Number;
            public Outline NumberStroke;
            public Shadow NumberShadow;
            public MapNodeState? State;
        }

        private static void PrepareMapArt()
        {
            foreach (string key in MapArt) VisualSlot.Find(key);
            foreach (var art in DifficultyBasketArt)
            {
                VisualSlot.Find(art.Current);
                VisualSlot.Find(art.Locked);
                VisualSlot.Find(art.Label);
            }
            foreach (string key in MapCharacterArt) VisualSlot.Find(key);
            PrepareSharedNavArt();
        }

        private void ShowLevelMap()
        {
            ERCloseView();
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
            var surface = Panel(mapFrame, "MAP_CHECKOUT_SLATS", Color.clear, false);
            Stretch(surface, 0, 0, 1, 1);
            mapBeltSurface = surface.gameObject.AddComponent<CheckoutBeltGraphic>();
            mapBeltSurface.Bind(mapBackground.texture);
            VisualSlot.Mark(mapBeltSurface, "MAP_CHECKOUT_SLATS");
            mapViewport = Panel(mapFrame, "MAP_VIEWPORT", Color.clear, false);
            Stretch(mapViewport, 0, 0, 1, 1);
            mapViewport.gameObject.AddComponent<RectMask2D>();

            int current = progress.ContinueLevel - 1;
            int completedIndex = progress.Complete ? current : current - 1;
            mapUnlockAnimating = !feel.reducedMotion && completedIndex >= 0 && pendingCheckoutCatalog == catalog &&
                pendingCheckoutIndex == completedIndex;
            departingMapIndex = mapUnlockAnimating ? completedIndex : -1;
            ClearPendingCheckout();
            mapUnlockElapsed = 0;
            int last = LevelMapLayout.LastIndex(progress.Total, current);
            if (!progress.Complete)
            {
                for (int i = last; i >= current; i--)
                    AddMapNode(i, mapUnlockAnimating && i == current ? MapNodeState.Locked : (MapNodeState?)null);
            }
            if (mapUnlockAnimating) AddMapNode(departingMapIndex, MapNodeState.Current);

            mapCharacter = SpriteSlot(mapFrame, MapCharacterArt[0], 0, 0, 0, 0);
            VisualSlot.Mark(mapCharacter, "MAP_FIXED_CHARACTER");
            int savedPose = PlayerPrefs.GetInt(MainCharacterStateKey, (int)MapPose.Idle);
            SetMapPose(savedPose >= (int)MapPose.Idle && savedPose <= (int)MapPose.WinStreak
                ? (MapPose)savedPose : MapPose.Idle);

            mapChrome = Panel(mapView, "MAP_CHROME", Color.clear, false);
            BuildFixedMapChrome(current);
            mapCanvasSize = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            ResizeLevelMap();
            if (mapUnlockAnimating && loadingView == null) mapMotion = StartCoroutine(AnimateMapUnlock());
        }

        private void BuildFixedMapChrome(int current)
        {
            var header = Panel(mapChrome, "MAP_HEADER", Color.clear, false);
            Stretch(header, 0, 0, 1, 1);
            var logo = SpriteSlot(header, MainLogo, .027f, .923f, .321f, .995f);
            if (logo.sprite == null) VisualSlot.Skin(logo, VisualIds.Logo, Color.white, true);
            logo.enabled = logo.sprite != null;
            mapLogo = logo.rectTransform;
            ModalButton(header, "MAP_SETTINGS", "Settings", .943f, .992f, () => ShowSettings("map"),
                .865f, .978f, VisualSlot.Find(MainSettings) != null ? MainSettings : VisualIds.Settings, true);
            mapSettings = header.Find("MAP_SETTINGS") as RectTransform;
            mapCoins = CoinsOn ? CoinPill(header, VisualIds.MapCoins, Coins(wallet.Balance)) : null;
            mapCoinPill = mapCoins != null ? (RectTransform)mapCoins.transform.parent : null;

            mapNav = Panel(mapChrome, MainNav, Color.clear, false);
            Stretch(mapNav, 0, 0, 1, .102f);
            VisualSlot.Mark(mapNav, MainNav);
            BuildSharedBottomNav(
                mapNav,
                SharedNavScreen.Home,
                "MAIN_NAV_BG",
                "MAIN_NAV_BLEED",
                out mapNavBleed,
                "ER_NAV_MAP_SHOP",
                "MAIN_NAV_HOME",
                "ER_NAV_MAP_CHALLENGE",
                null,
                null,
                ShowEndlessLobby);

            string action = progress.Complete ? "Replay" : "Play";
            string playArt = action == "Play" && VisualSlot.Find(MainPlay) != null ? MainPlay : "UI_BUTTON_PRIMARY";
            ModalButton(mapChrome, "MAP_PLAY", action, .118f, .210f, () => SelectMapLevel(current),
                .284f, .716f, playArt, playArt == MainPlay, TypographyPresetId.PrimaryButton);
            mapPlay = mapChrome.Find("MAP_PLAY") as RectTransform;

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
            // Shop/Challenge icons now belong to the persistent map navigation.
        }
#endif

        private void SetMapPose(MapPose pose)
        {
            mapCharacter.sprite = VisualSlot.Find(MapCharacterArt[(int)pose]);
            if (mapCharacter.sprite == null) mapCharacter.sprite = VisualSlot.Find(MapCharacterArt[0]);
            mapCharacter.enabled = mapCharacter.sprite != null;
        }

        private void RecordMapResult(Outcome outcome)
        {
            if (mapResultRecorded || outcome == Outcome.Playing || debugPlayMode) return;
            mapResultRecorded = true;
            bool cleared = progress.RecordResult(levelIndex + 1, outcome);
            poseBeforeResult = PlayerPrefs.GetInt(MainCharacterStateKey, (int)MapPose.Idle);
            if (cleared)
            {
                PlayerPrefs.SetInt(ProgressKey, progress.Cleared);
                pendingCheckoutCatalog = catalog;
                pendingCheckoutIndex = levelIndex;
                PayWin();
            }
            PlayerPrefs.SetInt(ProgressKey + ".streak", progress.ConsecutiveWins);
            var pose = outcome == Outcome.Lose ? MapPose.Lose :
                progress.ConsecutiveWins >= 3 ? MapPose.WinStreak : MapPose.Win;
            PlayerPrefs.SetInt(MainCharacterStateKey, (int)pose);
            PlayerPrefs.Save();
        }

        // Undo on the lose screen: the attempt goes on, so nothing of the loss stays saved.
        private void TakeBackLoss()
        {
            mapResultRecorded = false;
            progress.RevertLoss();
            PlayerPrefs.SetInt(ProgressKey + ".streak", progress.ConsecutiveWins);
            PlayerPrefs.SetInt(MainCharacterStateKey, poseBeforeResult);
            PlayerPrefs.Save();
        }

        private void ClearPendingCheckout()
        {
            pendingCheckoutCatalog = null;
            pendingCheckoutIndex = -1;
        }

        private void AddMapNode(int index, MapNodeState? previousState)
        {
            var rect = Panel(mapViewport, "MapNode", Color.clear);
            var hit = rect.GetComponent<Image>();
            hit.raycastTarget = true;
            VisualSlot.Mark(hit, "MAP_LEVEL_" + (index + 1).ToString("00"));

            var node = new MapNode
            {
                Index = index,
                Difficulty = catalog.levels[index].GetDifficulty(),
                Rect = rect,
                Group = rect.gameObject.AddComponent<CanvasGroup>(),
                Button = rect.gameObject.AddComponent<Button>()
            };
            rect.pivot = new Vector2(.5f, LevelMapLayout.BasketPivotY);
            node.Ground = SpriteSlot(rect, BasketShadow, .123f, -.006f, .877f, .160f);
            node.Ground.preserveAspect = false;
            bool dispatching = previousState == MapNodeState.Current;
            if (dispatching)
            {
                node.Trail = SpriteSlot(rect, DispatchTrail, -1.00f, -.34f, .64f, 1.30f);
                node.Trail.rectTransform.pivot = new Vector2(1, .5f);
            }

            if (mapHaloMaterial == null) mapHaloMaterial = Resources.Load<Material>("Visuals/CheckoutBasketHalo");
            if (mapRimMaterial == null) mapRimMaterial = Resources.Load<Material>("Visuals/CheckoutBasketRim");
            if (mapLockedMaterial == null) mapLockedMaterial = Resources.Load<Material>("Visuals/CheckoutBasketLocked");
            node.Halo = SpriteSlot(rect, CurrentGlow, 0, 0, 1, 1);
            node.Halo.material = mapHaloMaterial;
            VisualSlot.Mark(node.Halo, "MAP_CURRENT_HALO");
            node.Face = SpriteSlot(rect, "MAP_BASKET_FACE", 0, 0, 1, 1);
            if (previousState.HasValue)
            {
                node.PreviousFace = SpriteSlot(rect, BasketArt(node.Difficulty, previousState.Value), 0, 0, 1, 1);
                if (previousState == MapNodeState.Locked) node.PreviousFace.material = mapLockedMaterial;
            }
            node.Glow = SpriteSlot(rect, CurrentGlow, 0, 0, 1, 1);
            node.Glow.material = mapRimMaterial;
            if (mapNumberFont == null) mapNumberFont = Resources.Load<Font>("Fonts/LilitaOne-Regular");
            node.Number = CheckoutNumberLabel(rect, "MAP_LEVEL_NUMBER", MapNumberColor, 168);
            if (mapNumberFont != null) node.Number.font = mapNumberFont;
            node.Number.text = (index + 1).ToString();
            Stretch(node.Number.rectTransform, .234f, .281f, .766f, .613f);
            node.Number.fontStyle = mapNumberFont != null ? FontStyle.Normal : FontStyle.Bold;
            node.NumberStroke = node.Number.gameObject.AddComponent<Outline>();
            node.NumberStroke.effectColor = MapNumberOutline;
            node.NumberShadow = node.Number.gameObject.AddComponent<Shadow>();
            node.NumberShadow.effectColor = MapNumberShadow;
            node.DifficultyLabel = SpriteSlot(rect, DifficultyBasketArt[(int)node.Difficulty].Label, .205f, .075f, .765f, .284f);
            node.Badge = SpriteSlot(rect, "MAP_LEVEL_BADGE", .753f, .13f, .983f, .36f);
            if (dispatching)
                node.Scan = SpriteSlot(rect, CheckoutScan, -.08f, -.08f, 1.08f, 1.08f);
            if (previousState.HasValue)
                node.Spark = SpriteSlot(rect, CheckoutSpark, .54f, .38f, 1.05f, .89f);
            node.Button.transition = Selectable.Transition.None;
            node.Button.onClick.AddListener(() => SelectMapLevel(index));

            mapNodes.Add(node);
        }

        // Checkout basket number (approved Checkout Conveyor: Lilita One purple on the cream plate, legacy Text with
        // Outline and Shadow). Kept as on main when the Gameplay UI typography moved other labels to TMP presets; moving
        // this number to the TMP MapLevelNumber preset is a separate visual change for the UI owner to review.
        private Text CheckoutNumberLabel(RectTransform parent, string name, Color color, int maxSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var text = go.GetComponent<Text>(); text.rectTransform.SetParent(parent, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.color = color; text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 10; text.resizeTextMaxSize = maxSize;
            text.fontSize = maxSize; text.raycastTarget = false;
            return text;
        }

        private static string BasketArt(LevelDifficulty difficulty, MapNodeState state)
        {
            if (state == MapNodeState.Completed) return CompletedBasket;
            var art = DifficultyBasketArt[(int)difficulty];
            return state == MapNodeState.Current ? art.Current : art.Locked;
        }

        private void ApplyMapNodeState(MapNode node, MapNodeState state)
        {
            if (node.State == state) return;
            node.State = state;
            bool completed = state == MapNodeState.Completed;
            string art = BasketArt(node.Difficulty, state);
            node.Face.sprite = VisualSlot.Find(art);
            node.Face.enabled = node.Face.sprite != null;
            node.Face.material = state == MapNodeState.Locked ? mapLockedMaterial : null;
            VisualSlot.Mark(node.Face, art);
            if (completed) Stretch(node.Badge.rectTransform, .710f, .50f, .954f, .744f);
            else Stretch(node.Badge.rectTransform, .753f, .13f, .983f, .36f);
            node.Badge.sprite = VisualSlot.Find(completed ? CheckIcon : LockIcon);
            node.Badge.rectTransform.localScale = Vector3.one;
        }

        private void SelectMapLevel(int index)
        {
            if (screen != "map" || busy || loadingView != null || !progress.CanPlay(index + 1)) return;
            StopMapMotion();
            StartMapLevel(index);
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
            character.anchorMin = character.anchorMax = new Vector2(LevelMapLayout.ShopperX, LevelMapLayout.ShopperY);
            character.pivot = Vector2.zero;
            character.anchoredPosition = Vector2.zero;
            float characterWidth = mapWidth * LevelMapLayout.ShopperWidth;
            character.sizeDelta = new Vector2(characterWidth, characterWidth * 425f / 360f);

            if (mapNav != null)
            {
                // Shared Basic 1 footer height matches Endless Lobby 1:1 (zero layout jump across tabs).
                mapNav.anchorMin = new Vector2(0f, 0f);
                mapNav.anchorMax = new Vector2(1f, 0f);
                mapNav.pivot = new Vector2(.5f, 0f);
                mapNav.anchoredPosition = Vector2.zero;
                mapNav.sizeDelta = new Vector2(0f, mapWidth * SharedNavHeightRatio);
            }
            if (mapPlay != null)
            {
                // Seated cleanly above the shared footer, clear of both the nav bar and the Current basket.
                mapPlay.anchorMin = new Vector2(.284f, 0f);
                mapPlay.anchorMax = new Vector2(.716f, 0f);
                mapPlay.pivot = new Vector2(.5f, 0f);
                mapPlay.anchoredPosition = new Vector2(0f, mapWidth * (SharedNavHeightRatio + .026f));
                mapPlay.sizeDelta = new Vector2(0f, mapWidth * .165f);
            }
            if (mapLogo != null)
            {
                mapLogo.anchorMin = new Vector2(.027f, 1f);
                mapLogo.anchorMax = new Vector2(.321f, 1f);
                mapLogo.pivot = new Vector2(.5f, 1f);
                mapLogo.anchoredPosition = new Vector2(0f, -mapWidth * .0089f);
                mapLogo.sizeDelta = new Vector2(0f, mapWidth * .1280f);
            }
            if (mapSettings != null)
            {
                mapSettings.anchorMin = new Vector2(.865f, 1f);
                mapSettings.anchorMax = new Vector2(.978f, 1f);
                mapSettings.pivot = new Vector2(.5f, 1f);
                mapSettings.anchoredPosition = new Vector2(0f, -mapWidth * .0142f);
                mapSettings.sizeDelta = new Vector2(0f, mapWidth * .1026f);
            }
            if (mapCoinPill != null)
            {
                // Where the MAIN_COIN_01 preview sat: left of Settings, on the same centre line.
                mapCoinPill.anchorMin = new Vector2(.585f, 1f);
                mapCoinPill.anchorMax = new Vector2(.843f, 1f);
                mapCoinPill.pivot = new Vector2(.5f, 1f);
                mapCoinPill.anchoredPosition = new Vector2(0f, -mapWidth * .0220f);
                mapCoinPill.sizeDelta = new Vector2(0f, mapWidth * .0870f);
            }
            if (mapNavBleed != null)
            {
                // Bleed downward strictly matching mapNav width so 3:4 tablets with a Home Indicator
                // never get stray purple side strips outside the centered bottom bar.
                float bottomBleed = safeOrigin.y - mapBackdrop.rect.yMin;
                bool showBleed = bottomBleed > .5f;
                mapNavBleed.gameObject.SetActive(showBleed);
                if (showBleed)
                {
                    mapNavBleed.anchorMin = new Vector2(0f, 0f);
                    mapNavBleed.anchorMax = new Vector2(1f, 0f);
                    mapNavBleed.pivot = new Vector2(.5f, 1f);
                    mapNavBleed.anchoredPosition = new Vector2(0f, 2f);
                    mapNavBleed.sizeDelta = new Vector2(0f, bottomBleed + 4f);
                }
            }
            mapFrame.ForceUpdateRectTransforms();
            // The conveyor is part of the fixed backdrop. Blank space beyond the frame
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
            bool animating = mapUnlockAnimating;
            float elapsed = mapUnlockElapsed;
            float advance = animating ? Ease(DispatchEnd, AdvanceEnd, elapsed) : 1;
            float advanceOpacity = animating && !progress.Complete
                ? Ease(DispatchEnd, 1.03f, elapsed) * (1 - Ease(1.58f, AdvanceEnd, elapsed))
                : 0;
            mapBeltSurface.Present(advance, advanceOpacity);
            float launch = Mathf.InverseLerp(CompleteEnd + DispatchWindup, DispatchEnd, elapsed);
            float travel = launch * (.72f + .28f * launch);

            foreach (var node in mapNodes)
            {
                bool departing = node.Index == departingMapIndex;
                bool arriving = animating && !departing && node.Index == current + LevelMapLayout.LastSlot;
                float opacity = departing ? 1 - Ease(.77f, 1, travel) : arriving ? Ease(.74f, .98f, advance) : 1;
                node.Rect.gameObject.SetActive(opacity > 0);
                if (opacity <= 0) continue;

                var placement = departing
                    ? LevelMapLayout.Dispatch(travel, Mathf.Sin(Mathf.PI *
                        Mathf.InverseLerp(CompleteEnd, CompleteEnd + DispatchWindup, elapsed)))
                    : LevelMapLayout.Placement(node.Index - current + 1 - advance);
                node.Rect.anchorMin = node.Rect.anchorMax = new Vector2((float)placement.X, (float)placement.Y);
                node.Rect.anchoredPosition = Vector2.zero;
                float width = (float)placement.Width * mapWidth;
                node.Rect.sizeDelta = Vector2.one * width;
                node.Group.alpha = opacity;
                float stroke = Mathf.Max(.8f, width * .010f);
                node.NumberStroke.effectDistance = new Vector2(stroke, -stroke);
                node.NumberShadow.effectDistance = new Vector2(stroke * .30f, -stroke * .95f);
                node.Ground.color = new Color(.77f, .65f, .90f, departing ? .94f * (1 - Ease(.25f, .62f, travel)) : .94f);

                bool unlocking = animating && !departing && node.Index == current;
                float reveal = departing ? Ease(.07f, .24f, elapsed) :
                    unlocking ? Ease(AdvanceEnd, 1.96f, elapsed) : 1;
                var state = departing ? (reveal > 0 ? MapNodeState.Completed : MapNodeState.Current) :
                    unlocking && reveal <= 0 ? MapNodeState.Locked : LevelMapLayout.State(progress, node.Index);
                ApplyMapNodeState(node, state);

                // Lower the visual prominence of locked baskets without fading their food or lock icon.
                // The same contrast blends back during the existing unlock crossfade.
                float lockedWeight = state == MapNodeState.Locked ? 1 : unlocking ? 1 - reveal : 0;
                node.Number.color = Color.Lerp(MapNumberColor, MapLockedNumberColor, lockedWeight);
                node.NumberStroke.effectColor = Color.Lerp(MapNumberOutline, MapLockedNumberOutline, lockedWeight);
                node.NumberShadow.effectColor = Color.Lerp(MapNumberShadow, MapLockedNumberShadow, lockedWeight);
                node.DifficultyLabel.color = Color.Lerp(Color.white, MapLockedLabelColor, lockedWeight);

                if (node.PreviousFace != null) SetMapOpacity(node.PreviousFace, 1 - reveal);
                float badgeOpacity = state == MapNodeState.Locked ? 1 :
                    departing && state == MapNodeState.Completed ? Ease(.11f, .23f, elapsed) :
                    unlocking ? 1 - Ease(AdvanceEnd, 1.89f, elapsed) : 0;
                SetMapOpacity(node.Badge, badgeOpacity);
                if (departing)
                {
                    float pop = Mathf.InverseLerp(.10f, .28f, elapsed);
                    node.Badge.rectTransform.localScale = Vector3.one * (pop + .46f * Mathf.Sin(pop * Mathf.PI));
                    float scan = Mathf.InverseLerp(.015f, .30f, elapsed);
                    node.Scan.rectTransform.anchoredPosition = new Vector2(0, Mathf.Lerp(-.21f, .20f, scan) * width);
                    SetMapOpacity(node.Scan, Mathf.Pow(Mathf.Max(0, Mathf.Sin(scan * Mathf.PI)), .75f));
                    float sparkle = MapFlash(.074f, .16f, .315f, elapsed);
                    node.Spark.rectTransform.localScale = Vector3.one * Mathf.Lerp(.77f, 1f, sparkle);
                    SetMapOpacity(node.Spark, sparkle);
                    node.Trail.rectTransform.localScale = new Vector3(Mathf.Lerp(.57f, 1.12f, travel), 1, 1);
                    SetMapOpacity(node.Trail, .94f * Ease(.25f, .55f, travel) * (1 - Ease(.79f, .99f, travel)));
                }
                else if (node.Spark != null)
                {
                    SetMapOpacity(node.Spark, unlocking ? .75f * MapFlash(1.76f, 1.86f, UnlockEnd, elapsed) : 0);
                }

                float glow = unlocking ? Ease(1.76f, UnlockEnd, elapsed) :
                    departing ? 1 - Ease(.05f, .22f, elapsed) : state == MapNodeState.Current ? 1 : 0;
                SetMapGlow(node, glow, 1);
                node.Button.interactable = !animating && state == MapNodeState.Current;
                node.Group.blocksRaycasts = node.Button.interactable;
            }
        }

        private static void SetMapGlow(MapNode node, float intensity, float pulse)
        {
            SetMapOpacity(node.Glow, .99f * intensity * Mathf.Lerp(.97f, 1, pulse));
            SetMapOpacity(node.Halo, .97f * intensity * pulse);
        }

        private static void SetMapOpacity(Image image, float opacity)
        {
            image.enabled = opacity > .002f && image.sprite != null;
            image.color = new Color(1, 1, 1, opacity);
        }

        private static float Ease(float start, float end, float elapsed) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, elapsed));

        private static float MapFlash(float start, float peak, float end, float elapsed) =>
            Ease(start, peak, elapsed) * (1 - Ease(peak, end, elapsed));

        private IEnumerator AnimateMapUnlock()
        {
            float end = progress.Complete ? DispatchEnd : UnlockEnd;
            for (float elapsed = 0; elapsed < end; elapsed += Time.unscaledDeltaTime)
            {
                mapUnlockElapsed = elapsed;
                RenderMapNodes();
                yield return null;
            }
            mapMotion = null;
            FinishMapUnlock();
        }

        private void StopMapMotion()
        {
            if (mapMotion != null)
            {
                StopCoroutine(mapMotion);
                mapMotion = null;
            }
            if (!mapUnlockAnimating) return;
            FinishMapUnlock();
        }

        private void FinishMapUnlock()
        {
            mapUnlockAnimating = false;
            if (departingMapIndex >= 0)
            {
                // The departing basket is created last and drawn in front of the row.
                var departed = mapNodes[mapNodes.Count - 1];
                departed.Rect.gameObject.SetActive(false);
                Destroy(departed.Rect.gameObject);
                mapNodes.RemoveAt(mapNodes.Count - 1);
                departingMapIndex = -1;
            }
            RenderMapNodes();
        }

        private void TickLevelMap()
        {
            if (mapView == null) return;
            ResizeLevelMap();
            if (screen != "map" || appPaused || loadingView != null) return;

            float now = Time.unscaledTime;
            if (mapUnlockAnimating || progress.Complete) return;

            foreach (var node in mapNodes)
            {
                if (node.State != MapNodeState.Current) continue;
                float pulse = feel.reducedMotion ? 1 : .92f + .08f * Mathf.Sin(now * 1.60f);
                SetMapGlow(node, 1, pulse);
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
            mapBackdrop = mapView = mapFrame = mapViewport = mapChrome = mapNav = mapNavBleed = mapPlay = mapLogo = mapSettings = mapCoinPill = null;
            mapCoins = null;
            mapBackground = null;
            mapBeltSurface = null;
            mapCharacter = null;
            mapNodes.Clear();
        }
    }
}
