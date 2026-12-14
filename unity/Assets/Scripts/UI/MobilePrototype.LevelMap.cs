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
        private const string MapUnlockAnimation = "ANIM_15", MapCurrentAnimation = "ANIM_16";
        private const string MainBg = "MAIN_BG_01", MainLogo = "MAIN_LOGO_01", MainPlay = "MAIN_PLAY_01";
        private const string MainSettings = "MAIN_SETTINGS_01", MainNav = "MAIN_NAV_01";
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
            MainBg, MainLogo, MainPlay, MainSettings, MainNav, "MAP_NODE_COMPLETED", "MAP_NODE_CURRENT",
            "MAP_NODE_LOCKED", "MAP_COMPLETED_ICON", "MAP_LOCK_ICON", "MAP_CURRENT_GLOW"
        };

        [SerializeField, Min(1)] private int mapScrollRange = 10;
        [SerializeField] private bool mapAutoReturn = true;
        [SerializeField, Min(0)] private float mapReturnDelay = 5f;
        [SerializeField, Min(.05f)] private float mapReturnDuration = .38f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private bool mainVisualPreview;
#endif

        private enum MapPose { Idle, Win, Lose, WinStreak }

        private RectTransform mapBackdrop, mapView, mapFrame, mapViewport, mapContent, mapPathLayer;
        private LevelMapPath mapPath;
        private LevelMapScrollRect mapScroll;
        private readonly List<MapNode> mapNodes = new List<MapNode>();
        private LevelMapLayout.Route mapRoute;
        private double mapScrollIndex;
        private Vector2 mapSafeSize, mapViewportSize;
        private bool mapNeedsFocus, mapResultRecorded;
        private int pendingUnlock = -1, unlockInView = -1;
        private float mapLastInput, mapPoseUntil, mapPathBase;
        private MapPose pendingMapPose, mapPose;
        private Coroutine mapMotion;
        private Image mapCharacter;

        private sealed class MapNode
        {
            public int Index;
            public RectTransform Rect;
            public Image Face, Glow, Badge;
            public Text Number;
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

            mapBackdrop = Panel(canvas.GetComponent<RectTransform>(), "MAP_BACKDROP", new Color32(249, 171, 159, 255), false);
            mapBackdrop.SetAsFirstSibling();
            Stretch(mapBackdrop, 0, 0, 1, 1);
            var background = SpriteSlot(mapBackdrop, MainBg, 0, 0, 1, 1);
            if (background.sprite != null)
            {
                var fit = background.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = background.sprite.rect.width / background.sprite.rect.height;
            }

            mapView = Panel(safe, "MAP_01", Color.clear, false);
            Stretch(mapView, 0, 0, 1, 1);
            VisualSlot.Mark(mapView, "MAP_01");
            mapFrame = Panel(mapView, "MAP_FRAME", Color.clear, false);

            mapViewport = Panel(mapFrame, "MAP_VIEWPORT", Color.clear);
            Stretch(mapViewport, .415f, .172f, .761f, .777f);
            mapViewport.GetComponent<Image>().raycastTarget = true;
            mapViewport.gameObject.AddComponent<RectMask2D>();
            mapScroll = mapViewport.gameObject.AddComponent<LevelMapScrollRect>();
            mapScroll.horizontal = false;
            mapScroll.movementType = ScrollRect.MovementType.Clamped;
            mapScroll.decelerationRate = .095f;
            mapScroll.scrollSensitivity = 52;
            mapScroll.viewport = mapViewport;
            mapScroll.ManualScroll = StopMapMotion;
            mapScroll.ManualMove = ReadMapScrollIndex;
            mapContent = Panel(mapViewport, "MAP_CONTENT", Color.clear, false);
            mapContent.anchorMin = Vector2.zero;
            mapContent.anchorMax = Vector2.right;
            mapContent.pivot = new Vector2(.5f, 0);
            mapScroll.content = mapContent;

            // The trail can reach under the bottom bar while the tighter node viewport keeps
            // extra completed buttons out of the focused layout. Both share one scroll offset.
            var pathViewport = Panel(mapFrame, "MAP_PATH_VIEWPORT", Color.clear, false);
            Stretch(pathViewport, .415f, .096f, .761f, .777f);
            pathViewport.SetAsFirstSibling();
            pathViewport.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(1, 18);
            mapPathLayer = Panel(pathViewport, "MAP_PATH_01", Color.clear, false);
            Stretch(mapPathLayer, 0, 0, 1, 0);
            mapPathLayer.pivot = new Vector2(.5f, 0);
            var path = mapPathLayer;
            path.gameObject.AddComponent<CanvasRenderer>();
            mapPath = path.gameObject.AddComponent<LevelMapPath>();
            VisualSlot.Mark(mapPath, "MAP_PATH_01");
            mapScroll.onValueChanged.AddListener(_ =>
            {
                SyncMapPath();
                if (mapView.rect.size == mapSafeSize && Mathf.Abs(mapScroll.velocity.y) > .05f)
                    ReadMapScrollIndex();
            });

            int current = progress.ContinueLevel - 1;
            int saved = savedAttempt == null ? -1 : IndexOfLevel(savedAttempt.levelId);
            if (!progress.CanPlay(saved + 1)) saved = -1;
            mapRoute = LevelMapLayout.Fit(progress.Total, current, mapScrollRange, 1);
            for (int i = mapRoute.First; i <= mapRoute.Last; i++) AddMapNode(i, saved);

            mapCharacter = SpriteSlot(mapFrame, MapCharacterArt[0], 0, 0, 0, 0);
            VisualSlot.Mark(mapCharacter, "MAP_FIXED_CHARACTER");
            mapPose = MapPose.Idle;
            if (pendingMapPose != MapPose.Idle)
            {
                SetMapPose(pendingMapPose);
                mapPoseUntil = Time.unscaledTime + (mapPose == MapPose.Win ? 1.35f : mapPose == MapPose.Lose ? 1.7f : 2f);
                pendingMapPose = MapPose.Idle;
            }
            BuildFixedMapChrome(saved, current);

            unlockInView = pendingUnlock;
            pendingUnlock = -1;
            mapNeedsFocus = true;
            mapSafeSize = mapViewportSize = Vector2.zero;
            mapLastInput = Time.unscaledTime;
            Canvas.ForceUpdateCanvases();
            ResizeLevelMap();
        }

        private void BuildFixedMapChrome(int saved, int current)
        {
            var header = Panel(mapFrame, "MAP_HEADER", Color.clear, false);
            Stretch(header, 0, 0, 1, 1);
            var logo = SpriteSlot(header, MainLogo, .027f, .923f, .321f, .995f);
            if (logo.sprite == null) VisualSlot.Skin(logo, VisualIds.Logo, Color.white, true);
            logo.enabled = logo.sprite != null;
            ModalButton(header, "MAP_SETTINGS", "Settings", .943f, .992f, () => ShowSettings("map"),
                .881f, .976f, VisualSlot.Find(MainSettings) != null ? MainSettings : VisualIds.Settings, true);

            // The fixed navigation background extends underneath the system home indicator.
            var navBleed = Panel(mapBackdrop, "MAIN_NAV_BLEED", new Color32(120, 52, 188, 255));
            Stretch(navBleed, 0, 0, 1, safe.anchorMin.y);
            navBleed.offsetMax = new Vector2(0, 2);
            var nav = SpriteSlot(mapFrame, MainNav, 0, 0, 1, .102f);
            nav.enabled = true;
            nav.preserveAspect = false;
            if (nav.sprite == null) nav.color = MapPurple;
            string action = progress.Complete ? "Replay" : saved == current ? "Continue" : "Play";
            ModalButton(mapFrame, "MAP_PLAY", action, .017f, .126f, () => SelectMapLevel(current, false),
                .284f, .716f, action == "Play" && VisualSlot.Find(MainPlay) != null ? MainPlay : "UI_BUTTON_PRIMARY",
                action == "Play" && VisualSlot.Find(MainPlay) != null);
            if (saved >= 0 && saved != current)
                ModalButton(mapFrame, "MAP_CONTINUE", "Continue Level " + (saved + 1), .125f, .168f,
                    () => SelectMapLevel(saved, false), .292f, .708f);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (mainVisualPreview) BuildMainVisualPreview();
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void BuildMainVisualPreview()
        {
            // Only layout review. No click targets, store logic, timers, or persisted resource counts.
            SpriteSlot(mapFrame, MapPreviewArt[0], .344f, .938f, .593f, .994f);
            SpriteSlot(mapFrame, MapPreviewArt[1], .604f, .938f, .863f, .994f);
            SpriteSlot(mapFrame, MapPreviewArt[2], .012f, .801f, .183f, .888f);
            SpriteSlot(mapFrame, MapPreviewArt[3], .012f, .666f, .183f, .756f);
            SpriteSlot(mapFrame, MapPreviewArt[4], .012f, .555f, .183f, .644f);
            SpriteSlot(mapFrame, MapPreviewArt[5], .813f, .787f, .988f, .886f);
            SpriteSlot(mapFrame, MapPreviewArt[6], .813f, .669f, .988f, .772f);
            SpriteSlot(mapFrame, MapPreviewArt[7], .813f, .536f, .988f, .635f);
            SpriteSlot(mapFrame, MapPreviewArt[8], .09f, .018f, .24f, .114f);
            SpriteSlot(mapFrame, MapPreviewArt[9], .726f, .018f, .947f, .117f);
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
            var rect = Panel(mapContent, "MapNode", Color.clear);
            Stretch(rect, .5f, 0, .5f, 0);
            string id = "MAP_LEVEL_" + (index + 1).ToString("00");
            var hit = rect.GetComponent<Image>();
            hit.raycastTarget = true;
            VisualSlot.Mark(hit, id);

            var node = new MapNode { Index = index, Rect = rect };
            node.Glow = SpriteSlot(rect, "MAP_CURRENT_GLOW", -.17f, -.24f, 1.17f, 1.24f);
            node.Face = SpriteSlot(rect, "MAP_NODE_FACE", 0, 0, 1, 1);
            node.Number = Label(rect, "MAP_LEVEL_NUMBER", Color.white, 128);
            node.Number.text = (index + 1).ToString();
            Stretch(node.Number.rectTransform, .14f, .25f, .86f, .99f);
            node.Number.fontStyle = FontStyle.Bold;
            OutlineType(node.Number);
            node.Badge = SpriteSlot(rect, "MAP_LEVEL_BADGE", .68f, -.015f, .99f, .48f);
            var button = rect.gameObject.AddComponent<LevelMapNodeButton>();
            button.Scroll = mapScroll;
            button.transition = Selectable.Transition.None;
            button.interactable = progress.CanPlay(index + 1);
            button.onClick.AddListener(() => SelectMapLevel(index));
            ApplyMapNodeState(node, LevelMapLayout.State(progress, index));

            if (saved == index)
            {
                var resume = Panel(rect, "MAP_SAVED_ATTEMPT", Pink);
                Stretch(resume, .17f, -.13f, .83f, .14f);
                VisualSlot.Skin(resume.GetComponent<Image>(), VisualIds.Turn, Pink);
                ModalText(resume, "MAP_RESUME_TEXT", "Saved", .05f, .95f, Color.white, 35);
            }
            mapNodes.Add(node);
        }

        private static void ApplyMapNodeState(MapNode node, MapNodeState state)
        {
            bool current = state == MapNodeState.Current;
            bool completed = state == MapNodeState.Completed;
            string art = current ? "MAP_NODE_CURRENT" : completed ? "MAP_NODE_COMPLETED" : "MAP_NODE_LOCKED";
            VisualSlot.Skin(node.Face, art, current ? MapGold : completed ? MapGreen : MapGray, true);
            VisualSlot.Mark(node.Face, art);
            node.Face.enabled = true;
            node.Glow.enabled = current && node.Glow.sprite != null;
            node.Glow.rectTransform.localScale = Vector3.one;
            node.Badge.sprite = current ? null : VisualSlot.Find(completed ? "MAP_COMPLETED_ICON" : "MAP_LOCK_ICON");
            node.Badge.enabled = node.Badge.sprite != null;
            node.Badge.rectTransform.localScale = Vector3.one;
            if (node.Number.TryGetComponent<Outline>(out var outline))
                outline.effectColor = current ? new Color32(152, 63, 10, 255) :
                    completed ? new Color32(39, 91, 44, 255) : new Color32(64, 55, 77, 255);
        }

        private void SelectMapLevel(int index, bool fromNode = true)
        {
            if (screen != "map" || busy || loadingView != null ||
                (fromNode && mapScroll.Dragging) || !progress.CanPlay(index + 1)) return;
            StopMapMotion();
            if (savedAttempt == null || savedAttempt.levelId == catalog.levels[index].id)
            {
                StartMapLevel(index, savedAttempt != null);
                return;
            }

            screen = "confirm";
            mapScroll.enabled = false;
            var panel = OpenModal("MAP_DISCARD_01", 1.16f, .24f);
            SkinPanel(panel.GetComponent<Image>(), "SET_01_PANEL", Cream);
            ModalText(panel, "MAP_DISCARD_TITLE", "Leave saved level?", .80f, .96f, Color.white, 47);
            ModalText(panel, "MAP_DISCARD_TEXT", "Starting another level will discard your saved attempt.", .35f, .70f, Ink, 45);
            ModalButton(panel, "MAP_DISCARD_CANCEL", "Keep Save", .12f, .29f, NavigateBack, .11f, .48f);
            ModalButton(panel, "MAP_DISCARD_CONFIRM", "Start Level " + (index + 1), .12f, .29f,
                () => StartMapLevel(index), .52f, .89f, VisualIds.Turn);
        }

        private MapNode MapNodeAt(int index) =>
            index >= mapRoute.First && index <= mapRoute.Last ? mapNodes[index - mapRoute.First] : null;

        private void ResizeLevelMap()
        {
            var safeSize = mapView.rect.size;
            if (safeSize == mapSafeSize || safeSize.x <= 0 || safeSize.y <= 0) return;
            mapSafeSize = safeSize;
            float width = Mathf.Min(safeSize.x, safeSize.y * .60f);
            mapFrame.anchorMin = new Vector2(.5f, 0);
            mapFrame.anchorMax = new Vector2(.5f, 1);
            mapFrame.offsetMin = new Vector2(-width * .5f, 0);
            mapFrame.offsetMax = new Vector2(width * .5f, 0);
            mapViewport.ForceUpdateRectTransforms();
            mapViewportSize = mapViewport.rect.size;

            if (!mapNeedsFocus) StopMapMotion();
            int current = progress.ContinueLevel - 1;
            mapRoute = LevelMapLayout.Fit(progress.Total, current, mapScrollRange, mapViewportSize.y);
            mapContent.sizeDelta = new Vector2(0, (float)mapRoute.Height);
            mapPathBase = mapFrame.rect.height * (.172f - .096f);
            mapPathLayer.sizeDelta = new Vector2(0, (float)mapRoute.Height);
            mapPath.SetLayout(mapRoute, width * .061f);
            mapScroll.vertical = mapRoute.Travel > 0;
            foreach (var node in mapNodes)
            {
                float diameter = Mathf.Min(width * .203f, mapViewportSize.y * .206f);
                node.Rect.sizeDelta = new Vector2(diameter, diameter * .703f);
                node.Rect.anchoredPosition = new Vector2(mapViewportSize.x * ((float)LevelMapLayout.X(node.Index) - .5f),
                    (float)mapRoute.NodeY(node.Index));
            }

            var character = mapCharacter.rectTransform;
            character.anchorMin = character.anchorMax = new Vector2(.014f, .189f);
            character.pivot = Vector2.zero;
            character.anchoredPosition = Vector2.zero;
            float characterWidth = width * .444f;
            character.sizeDelta = new Vector2(characterWidth, characterWidth * 425f / 360f);

            mapContent.ForceUpdateRectTransforms();
            Canvas.ForceUpdateCanvases();

            if (!mapNeedsFocus)
            {
                SetMapPosition((float)mapRoute.ScrollTarget(mapScrollIndex));
                return;
            }
            mapNeedsFocus = false;
            if (unlockInView >= 0 && !feel.reducedMotion)
            {
                int lastPlayed = progress.Complete ? current : current - 1;
                SetMapPosition((float)mapRoute.ScrollTarget(lastPlayed));
                mapMotion = StartCoroutine(AnimateMapUnlock(lastPlayed, current));
            }
            else
            {
                unlockInView = -1;
                SetMapPosition((float)mapRoute.ScrollTarget(current));
            }
        }

        private float MapOffset => (float)mapRoute.Travel * mapScroll.verticalNormalizedPosition;

        private void SetMapPosition(float offset)
        {
            mapScroll.StopMovement();
            offset = Mathf.Clamp(offset, 0, (float)mapRoute.Travel);
            mapScrollIndex = mapRoute.IndexAtOffset(offset);
            if (mapRoute.Travel > 0) mapScroll.verticalNormalizedPosition = offset / (float)mapRoute.Travel;
            else mapContent.anchoredPosition = new Vector2(mapContent.anchoredPosition.x, 0);
            SyncMapPath();
        }

        private void ReadMapScrollIndex()
        {
            mapScrollIndex = mapRoute.IndexAtOffset(Mathf.Clamp(-mapContent.anchoredPosition.y, 0, (float)mapRoute.Travel));
        }

        private void SyncMapPath()
        {
            if (mapPathLayer != null) mapPathLayer.anchoredPosition = new Vector2(0, mapPathBase + mapContent.anchoredPosition.y);
        }

        private IEnumerator AnimateMapUnlock(int completedIndex, int currentIndex)
        {
            var finished = MapNodeAt(completedIndex);
            var next = MapNodeAt(currentIndex);
            finished.Animation = next.Animation = MapUnlockAnimation;
            ApplyMapNodeState(finished, MapNodeState.Current);
            if (finished != next) ApplyMapNodeState(next, MapNodeState.Locked);

            float from = MapOffset, to = (float)mapRoute.ScrollTarget(currentIndex);
            bool completed = false, revealed = false;
            for (float elapsed = 0; elapsed < .69f; elapsed += Time.unscaledDeltaTime)
            {
                if (elapsed >= .10f && !completed)
                {
                    ApplyMapNodeState(finished, MapNodeState.Completed);
                    completed = true;
                }
                if (completed)
                {
                    float pop = Mathf.InverseLerp(.10f, .31f, elapsed);
                    finished.Badge.rectTransform.localScale = Vector3.one * Mathf.Max(.05f,
                        Mathf.Lerp(0, 1, pop) + .34f * Mathf.Sin(pop * Mathf.PI));
                }
                SetMapPosition(Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.17f, .53f, elapsed))));
                if (elapsed >= .48f && !revealed && finished != next)
                {
                    ApplyMapNodeState(next, MapNodeState.Current);
                    revealed = true;
                }
                yield return null;
            }
            SetMapPosition(to);
            ResetMapUnlock();
            mapLastInput = Time.unscaledTime;
            mapMotion = null;
        }

        private IEnumerator ReturnMapToCurrent(float from, float to)
        {
            if (feel.reducedMotion)
            {
                SetMapPosition(to);
                yield return null;
            }
            else
            {
                for (float elapsed = 0; elapsed < mapReturnDuration; elapsed += Time.unscaledDeltaTime)
                {
                    SetMapPosition(Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, elapsed / mapReturnDuration)));
                    yield return null;
                }
                SetMapPosition(to);
            }
            mapMotion = null;
        }

        private void ResetMapUnlock()
        {
            if (unlockInView < 0) return;
            int first = progress.Complete ? unlockInView : unlockInView - 1;
            for (int i = first; i <= unlockInView; i++)
            {
                var node = MapNodeAt(i);
                if (node == null) continue;
                ApplyMapNodeState(node, LevelMapLayout.State(progress, i));
                node.Animation = null;
            }
            unlockInView = -1;
        }

        private void StopMapMotion()
        {
            if (mapMotion != null)
            {
                StopCoroutine(mapMotion);
                mapMotion = null;
            }
            ResetMapUnlock();
            if (mapScroll != null) mapScroll.StopMovement();
            mapLastInput = Time.unscaledTime;
        }

        private void TickLevelMap()
        {
            if (mapView == null) return;
            ResizeLevelMap();
            if (screen != "map" || appPaused || loadingView != null) return;

            float now = Time.unscaledTime;
            if (mapPose != MapPose.Idle && now >= mapPoseUntil) SetMapPose(MapPose.Idle);
            if (mapScroll.Interacting) mapLastInput = now;
            if (mapMotion != null) return;

            int current = progress.ContinueLevel - 1;
            var node = MapNodeAt(current);
            if (!progress.Complete)
            {
                node.Animation = feel.reducedMotion ? null : MapCurrentAnimation;
                float pulse = node.Animation == null ? 1 : 1 + .035f * Mathf.Sin(now * 3.7f);
                node.Glow.rectTransform.localScale = Vector3.one * pulse;
            }

            if (!mapAutoReturn || mapScroll.Interacting || now - mapLastInput < mapReturnDelay) return;
            float from = MapOffset, to = (float)mapRoute.ScrollTarget(current);
            if (Mathf.Abs(from - to) > 1)
                mapMotion = StartCoroutine(ReturnMapToCurrent(from, to));
        }

        private void CloseLevelMap()
        {
            if (mapView == null) return;
            StopMapMotion();
            mapBackdrop.gameObject.SetActive(false);
            mapView.gameObject.SetActive(false);
            Destroy(mapBackdrop.gameObject);
            Destroy(mapView.gameObject);
            mapBackdrop = mapView = mapFrame = mapViewport = mapContent = mapPathLayer = null;
            mapScroll = null;
            mapPath = null;
            mapCharacter = null;
            mapNodes.Clear();
        }
    }
}
