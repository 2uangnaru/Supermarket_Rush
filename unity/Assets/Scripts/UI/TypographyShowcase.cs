using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    /// <summary>
    /// Live Typography Showcase & Visual QA board built on actual Supermarket Rush UI sprites.
    /// Displays all 16 required commercial UI elements, CTA consistency (PLAY/NEXT/RETRY/CONTINUE),
    /// Item Quantity & Countdown consistency (1/3 vs 10/12; 12 vs 9), Level Map nodes (1, 8, 10, 99, 999, 1024),
    /// Loading Tip & Saved Badge stroke verification, and full Vietnamese localization QA.
    /// </summary>
    public sealed class TypographyShowcase : MonoBehaviour
    {
        [SerializeField] private TypographyConfig typographyConfig;
        private TypographySystem typography;

        public static RectTransform Build(RectTransform parent, TypographySystem typography)
        {
            var root = Panel(parent, "TYPOGRAPHY_SHOWCASE", new Color32(52, 27, 68, 255));
            Stretch(root, 0, 0, 1, 1);

            var bg = Panel(root, "ShowcaseBg", new Color32(109, 51, 161, 255));
            Stretch(bg, 0, 0, 1, 1);
            var bgImg = bg.GetComponent<Image>();
            VisualSlot.Skin(bgImg, VisualIds.Background, bgImg.color);
            var scrim = Panel(root, "ShowcaseScrim", new Color32(34, 16, 48, 138));
            Stretch(scrim, 0, 0, 1, 1);

            var content = Panel(root, "ShowcaseContent", Color.clear, false);
            Stretch(content, .03f, .02f, .97f, .98f);

            // Row 0: DisplayTitle + LevelTitle
            var topBar = Panel(content, "ShowcaseHeader", Color.clear, false);
            Stretch(topBar, 0, .93f, 1, 1);
            var mainTitle = typography.CreateText(topBar, "DisplayTitle", TypographyPresetId.DisplayTitle,
                "SUPERMARKET RUSH", maxSizeOverride: 58f);
            Stretch(mainTitle.rectTransform, 0, .25f, .70f, 1f);
            var lvlPill = Panel(topBar, "LevelTitlePill", new Color32(114, 52, 138, 240));
            Stretch(lvlPill, .72f, .18f, 1f, .92f);
            SkinSliced(lvlPill.GetComponent<Image>(), VisualIds.Turn, new Color32(114, 52, 138, 240));
            var lvlTitle = typography.CreateText(lvlPill, "LevelTitle", TypographyPresetId.LevelTitle,
                "Level 24", outlineOverride: TypographyPalette.OutlinePurple, maxSizeOverride: 40f);
            Stretch(lvlTitle.rectTransform, .06f, .08f, .94f, .92f);

            // Row 1: YOU WIN! & YOU LOSE! on real ribbons
            var winRibbon = Panel(content, "WinRibbon", new Color32(215, 62, 122, 255));
            Stretch(winRibbon, .01f, .815f, .49f, .922f);
            VisualSlot.Skin(winRibbon.GetComponent<Image>(), "WIN_RIBBON", winRibbon.GetComponent<Image>().color, true);
            var winTxt = typography.CreateText(winRibbon, "VictoryText", TypographyPresetId.VictoryText,
                "YOU WIN!", maxSizeOverride: 74f);
            Stretch(winTxt.rectTransform, .14f, .30f, .86f, .84f);

            var loseRibbon = Panel(content, "LoseRibbon", new Color32(138, 62, 198, 255));
            Stretch(loseRibbon, .51f, .815f, .99f, .922f);
            VisualSlot.Skin(loseRibbon.GetComponent<Image>(), "LOSE_RIBBON", loseRibbon.GetComponent<Image>().color, true);
            var loseTxt = typography.CreateText(loseRibbon, "DefeatText", TypographyPresetId.DefeatText,
                "YOU LOSE!", maxSizeOverride: 72f);
            Stretch(loseTxt.rectTransform, .14f, .30f, .86f, .84f);

            // Row 2: Primary Buttons (PLAY, NEXT, RETRY, CONTINUE) — identical hierarchy & size
            AddButtonSample(content, typography, "PLAY", TypographyPresetId.PrimaryButton,
                TypographyPalette.OutlineGreen, .01f, .735f, .245f, .805f);
            AddButtonSample(content, typography, "NEXT", TypographyPresetId.PrimaryButton,
                TypographyPalette.OutlineGreen, .26f, .735f, .495f, .805f);
            AddButtonSample(content, typography, "RETRY", TypographyPresetId.PrimaryButton,
                TypographyPalette.OutlineGreen, .51f, .735f, .745f, .805f);
            AddButtonSample(content, typography, "CONTINUE", TypographyPresetId.PrimaryButton,
                TypographyPalette.OutlineGreen, .76f, .735f, .99f, .805f);

            // Row 3: FLASH SALE!, AMAZING!, COMBO! + Reward Number +100
            var saleBand = Panel(content, "FlashSaleBand", new Color32(255, 219, 90, 220));
            Stretch(saleBand, .01f, .655f, .50f, .725f);
            var flashTxt = typography.CreateText(saleBand, "FlashSaleText", TypographyPresetId.FlashSale,
                "FLASH SALE!", maxSizeOverride: 62f);
            Stretch(flashTxt.rectTransform, .04f, .05f, .96f, .95f);

            var comboCol = Panel(content, "ComboSamples", Color.clear, false);
            Stretch(comboCol, .52f, .655f, .99f, .725f);
            var amazingTxt = typography.CreateText(comboCol, "AmazingText", TypographyPresetId.ComboFeedback,
                "AMAZING!", maxSizeOverride: 46f);
            Stretch(amazingTxt.rectTransform, 0, .48f, .58f, 1f);
            var comboTxt = typography.CreateText(comboCol, "ComboText", TypographyPresetId.ComboFeedback,
                "COMBO!", maxSizeOverride: 44f);
            Stretch(comboTxt.rectTransform, 0, 0, .58f, .50f);
            var rewardTxt = typography.CreateText(comboCol, "RewardNumber", TypographyPresetId.RewardNumber,
                "+100", maxSizeOverride: 52f);
            Stretch(rewardTxt.rectTransform, .58f, .08f, 1f, .92f);

            // Row 4: Shopping List (1/3 vs 10/12 consistency) + Countdown (12 vs 9 consistency)
            var goalsCard = Panel(content, "GoalsSample", new Color32(255, 240, 215, 255));
            Stretch(goalsCard, .01f, .515f, .64f, .643f);
            var goalsImg = goalsCard.GetComponent<Image>();
            VisualSlot.Skin(goalsImg, VisualIds.Goals, goalsImg.color);
            var goalsTitle = typography.CreateText(goalsCard, "ShoppingListTitle", TypographyPresetId.ShoppingListTitle, "Shopping List");
            if (goalsImg.sprite != null)
            {
                typography.Apply(goalsTitle, TypographyPresetId.ShoppingListTitle,
                    outlineOverride: TypographyPalette.OutlineRed,
                    colorOverride: TypographyPalette.TextCream,
                    shadowOverride: TypographyPalette.ShadowRed,
                    outlineWidthOverride: 0.13f,
                    faceDilateOverride: 0.025f);
            }
            Stretch(goalsTitle.rectTransform, .20f, .67f, .80f, .95f);
            var tomato = SpriteSlot(goalsCard, "ITEM_01", .06f, .12f, .21f, .62f);
            var qty1 = typography.CreateText(goalsCard, "ItemQty1", TypographyPresetId.ItemQuantity, "1/3");
            Stretch(qty1.rectTransform, tomato.enabled ? .21f : .06f, .10f, .46f, .64f);
            var milk = SpriteSlot(goalsCard, "ITEM_02", .49f, .12f, .64f, .62f);
            var qty2 = typography.CreateText(goalsCard, "ItemQty2", TypographyPresetId.ItemQuantity, "10/12");
            typography.ApplyGoalStatus(qty2, true);
            Stretch(qty2.rectTransform, milk.enabled ? .64f : .49f, .10f, .94f, .64f);

            AddCounterSample(content, typography, "Turns", "12", .66f, .515f, .82f, .643f);
            AddCounterSample(content, typography, "Left", "9", .835f, .515f, .99f, .643f);

            // Row 5: Rival Warning (HUD_04_BG) + Tutorial (HOME_STATUS_CARD)
            var warnBar = Panel(content, "WarningSample", new Color32(255, 240, 215, 255));
            Stretch(warnBar, .01f, .435f, .99f, .503f);
            SkinSliced(warnBar.GetComponent<Image>(), "HUD_04_BG", warnBar.GetComponent<Image>().color);
            var warnTxt = typography.CreateText(warnBar, "WarningText", TypographyPresetId.Warning, "");
            typography.FormatRivalWarning(warnTxt, "Rival takes all red items in", "2 moves");
            Stretch(warnTxt.rectTransform, .06f, .08f, .94f, .92f);

            var tutBar = Panel(content, "TutorialSample", new Color32(255, 244, 230, 240));
            Stretch(tutBar, .01f, .365f, .99f, .426f);
            SkinSliced(tutBar.GetComponent<Image>(), "HOME_STATUS_CARD", tutBar.GetComponent<Image>().color);
            var tutTxt = typography.CreateText(tutBar, "TutorialText", TypographyPresetId.Tutorial,
                "Match below to drop items out of the red zone.");
            Stretch(tutTxt.rectTransform, .06f, .10f, .94f, .90f);

            // Row 6: Settings card + 6 Map Level Nodes (1, 8, 10, 99, 999, 1024)
            var setCard = Panel(content, "SettingsSample", new Color32(255, 240, 215, 255));
            Stretch(setCard, .01f, .215f, .38f, .354f);
            var setImg = setCard.GetComponent<Image>();
            SkinSliced(setImg, "SET_01_PANEL", setImg.color);
            var setTitle = typography.CreateText(setCard, "SettingsTitle", TypographyPresetId.ScreenTitle,
                "Settings", outlineOverride: TypographyPalette.OutlineRed, maxSizeOverride: 40f);
            if (setImg.sprite == null)
                typography.Apply(setTitle, TypographyPresetId.ScreenTitle, colorOverride: TypographyPalette.TextDarkBrown,
                    useOutlineOverride: false, useShadowOverride: false, maxSizeOverride: 40f);
            Stretch(setTitle.rectTransform, .14f, .73f, .86f, .98f);
            var setRow = typography.CreateText(setCard, "SettingsLabel", TypographyPresetId.BodyText,
                "Sound & Vibration", alignmentOverride: TextAlignmentOptions.Left, maxSizeOverride: 28f);
            Stretch(setRow.rectTransform, .10f, .38f, .90f, .67f);
            var secBtn = Panel(setCard, "SecondaryBtnSample", new Color32(36, 88, 137, 255));
            Stretch(secBtn, .14f, .10f, .86f, .35f);
            SkinSliced(secBtn.GetComponent<Image>(), "UI_BUTTON_PRIMARY", secBtn.GetComponent<Image>().color);
            var secTxt = typography.CreateText(secBtn, "SecondaryBtnText", TypographyPresetId.SecondaryButton,
                "Keep Save", outlineOverride: TypographyPalette.OutlineGreen, maxSizeOverride: 28f);
            Stretch(secTxt.rectTransform, .08f, .10f, .92f, .90f);

            var nodesRow = Panel(content, "MapNodesSample", Color.clear, false);
            Stretch(nodesRow, .40f, .225f, .99f, .348f);
            AddMapNodeSample(nodesRow, typography, 1, MapNodeState.Completed, .00f, .155f);
            AddMapNodeSample(nodesRow, typography, 8, MapNodeState.Completed, .168f, .323f);
            AddMapNodeSample(nodesRow, typography, 10, MapNodeState.Current, .336f, .491f);
            AddMapNodeSample(nodesRow, typography, 99, MapNodeState.Current, .504f, .659f);
            AddMapNodeSample(nodesRow, typography, 999, MapNodeState.Locked, .672f, .827f);
            AddMapNodeSample(nodesRow, typography, 1024, MapNodeState.Locked, .840f, 1.00f);

            // Row 7: Loading Status + LoadingTip (purple stroke) + Saved BadgeLabel (red stroke)
            var loadRow = Panel(content, "LoadingAndBadgeRow", Color.clear, false);
            Stretch(loadRow, .01f, .135f, .99f, .203f);
            var loadStatus = typography.CreateText(loadRow, "LoadingStatusSample", TypographyPresetId.GameplayLabel, "",
                outlineOverride: TypographyPalette.OutlinePurple, colorOverride: TypographyPalette.TextCream, maxSizeOverride: 34f);
            typography.FormatLoadingStatus(loadStatus, 78);
            Stretch(loadStatus.rectTransform, 0f, .05f, .28f, .95f);

            var tipPill = Panel(loadRow, "LoadingTipSample", new Color32(195, 61, 112, 240));
            Stretch(tipPill, .30f, .08f, .80f, .92f);
            SkinSliced(tipPill.GetComponent<Image>(), "LOADING_TIP_PANEL", tipPill.GetComponent<Image>().color);
            var tipLbl = typography.CreateText(tipPill, "LoadingTipText", TypographyPresetId.LoadingTip,
                "Use gravity to save items from your rival!");
            Stretch(tipLbl.rectTransform, .05f, .08f, .95f, .92f);

            var savedPill = Panel(loadRow, "SavedBadgeSample", new Color32(195, 61, 112, 255));
            Stretch(savedPill, .82f, .14f, 1.00f, .86f);
            SkinSliced(savedPill.GetComponent<Image>(), VisualIds.Turn, savedPill.GetComponent<Image>().color);
            var savedLbl = typography.CreateText(savedPill, "SavedBadgeText", TypographyPresetId.BadgeLabel, "Saved");
            Stretch(savedLbl.rectTransform, .06f, .08f, .94f, .92f);

            // Row 8: Full Vietnamese Localization QA Strip (uniform Baloo 2 ExtraBold display + Nunito body)
            var vnPanel = Panel(content, "VietnameseQAPanel", new Color32(74, 34, 96, 235));
            Stretch(vnPanel, .01f, .008f, .99f, .124f);
            var vnHeadline = typography.CreateText(vnPanel, "VietnameseHeadlineQA", TypographyPresetId.VictoryText,
                "CHIẾN THẮNG! · THẤT BẠI! · CHƠI NGAY · TIẾP TỤC · CÀI ĐẶT", maxSizeOverride: 36f);
            Stretch(vnHeadline.rectTransform, .03f, .48f, .97f, .94f);
            var vnBody = typography.CreateText(vnPanel, "VietnameseBodyQA", TypographyPresetId.LoadingTip,
                "Mục tiêu · Đối thủ sắp lấy hàng! · Số lượng 1/3", maxSizeOverride: 28f);
            Stretch(vnBody.rectTransform, .03f, .06f, .97f, .46f);

            return root;
        }

        private void Start()
        {
            var canvasGo = new GameObject("TypographyShowcaseCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = .5f;

            var safe = Panel(canvasGo.GetComponent<RectTransform>(), "SafeArea", Color.clear, false);
            Stretch(safe, 0, 0, 1, 1);
            var layout = canvasGo.AddComponent<MobileResponsiveLayout>();
            layout.ConfigureSafeArea(safe);

            typography = new TypographySystem(typographyConfig);
            Build(safe, typography);
        }

        private void OnDestroy()
        {
            typography?.Dispose();
            typography = null;
        }

        private static void AddButtonSample(RectTransform parent, TypographySystem typography, string text,
            TypographyPresetId preset, Color outline, float x0, float y0, float x1, float y1)
        {
            var btn = Panel(parent, "Btn_" + text, new Color32(76, 178, 54, 255));
            Stretch(btn, x0, y0, x1, y1);
            SkinSliced(btn.GetComponent<Image>(), "UI_BUTTON_PRIMARY", btn.GetComponent<Image>().color);
            var lbl = typography.CreateText(btn, "Label", preset, text, outlineOverride: outline, maxSizeOverride: 44f);
            Stretch(lbl.rectTransform, .08f, .14f, .92f, .88f);
        }

        private static void AddCounterSample(RectTransform parent, TypographySystem typography,
            string heading, string value, float x0, float y0, float x1, float y1)
        {
            var card = Panel(parent, "Counter_" + value, new Color32(195, 61, 112, 255));
            Stretch(card, x0, y0, x1, y1);
            SkinSliced(card.GetComponent<Image>(), VisualIds.Turn, card.GetComponent<Image>().color);
            var lbl = typography.CreateText(card, "Heading", TypographyPresetId.GameplayLabel, heading);
            Stretch(lbl.rectTransform, .08f, .54f, .92f, .90f);
            var num = typography.CreateText(card, "Value", TypographyPresetId.GameplayCounter, value);
            Stretch(num.rectTransform, .08f, .06f, .92f, .58f);
        }

        private static void AddMapNodeSample(RectTransform parent, TypographySystem typography, int levelNum,
            MapNodeState state, float x0, float x1)
        {
            var slot = Panel(parent, "Node_" + levelNum, Color.clear, false);
            Stretch(slot, x0, .06f, x1, .94f);
            string art = state == MapNodeState.Current ? "MAP_NODE_CURRENT" :
                state == MapNodeState.Completed ? "MAP_NODE_COMPLETED" : "MAP_NODE_LOCKED";
            var face = SpriteSlot(slot, art, 0, 0, 1, 1);
            if (!face.enabled)
            {
                face.enabled = true;
                face.color = state == MapNodeState.Current ? new Color32(255, 201, 36, 255) :
                    state == MapNodeState.Completed ? new Color32(99, 170, 85, 255) : new Color32(124, 120, 133, 255);
            }
            var lbl = typography.CreateText(slot, "Num", TypographyPresetId.MapLevelNumber, levelNum.ToString());
            typography.ApplyMapNodeTone(lbl, state);
            // Fixed deterministic size per digit tier (at 1080 reference, each of 6 slots is ~94px wide)
            TypographySystem.ApplyMapNodeSize(lbl, levelNum, 94f);
            Stretch(lbl.rectTransform, .12f, .24f, .88f, .90f);
        }

        private static RectTransform Panel(RectTransform parent, string name, Color color, bool image = true)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            if (image)
            {
                var img = go.AddComponent<Image>();
                img.color = color;
                img.raycastTarget = false;
            }
            return rect;
        }

        private static Image SpriteSlot(RectTransform parent, string id, float x0, float y0, float x1, float y1)
        {
            var r = Panel(parent, id, Color.clear);
            Stretch(r, x0, y0, x1, y1);
            var img = r.GetComponent<Image>();
            VisualSlot.Optional(img, id);
            return img;
        }

        private static void SkinSliced(Image img, string id, Color fallback)
        {
            VisualSlot.Skin(img, id, fallback);
            if (img.sprite != null && img.sprite.border != Vector4.zero)
            {
                img.type = Image.Type.Sliced;
                img.gameObject.AddComponent<SlicedSpriteLayout>();
            }
        }

        private static void Stretch(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2(x0, y0);
            r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }
    }
}
