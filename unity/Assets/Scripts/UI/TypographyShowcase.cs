using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    /// <summary>
    /// Live Typography Showcase built on actual Supermarket Rush UI sprites (Section 23).
    /// Displays all 16 required commercial UI typography elements plus multi-digit map nodes
    /// and Vietnamese localization fallback verification on real panels, buttons, ribbons, and HUD.
    /// </summary>
    public sealed class TypographyShowcase : MonoBehaviour
    {
        [SerializeField] private TypographyConfig typographyConfig;

        public static RectTransform Build(RectTransform parent, TypographySystem typography)
        {
            var root = Panel(parent, "TYPOGRAPHY_SHOWCASE", new Color32(52, 27, 68, 255));
            Stretch(root, 0, 0, 1, 1);

            var bg = Panel(root, "ShowcaseBg", new Color32(109, 51, 161, 255));
            Stretch(bg, 0, 0, 1, 1);
            var bgImg = bg.GetComponent<Image>();
            VisualSlot.Skin(bgImg, VisualIds.Background, bgImg.color);
            var scrim = Panel(root, "ShowcaseScrim", new Color32(34, 16, 48, 128));
            Stretch(scrim, 0, 0, 1, 1);

            var content = Panel(root, "ShowcaseContent", Color.clear, false);
            Stretch(content, .03f, .02f, .97f, .98f);

            // Header: DisplayTitle + LevelTitle
            var topBar = Panel(content, "ShowcaseHeader", Color.clear, false);
            Stretch(topBar, 0, .92f, 1, 1);
            var mainTitle = typography.CreateText(topBar, "DisplayTitle", TypographyPresetId.DisplayTitle,
                "SUPERMARKET RUSH", maxSizeOverride: 64f);
            Stretch(mainTitle.rectTransform, 0, .38f, .72f, 1f);
            var lvlPill = Panel(topBar, "LevelTitlePill", new Color32(114, 52, 138, 240));
            Stretch(lvlPill, .73f, .24f, 1f, .92f);
            SkinSliced(lvlPill.GetComponent<Image>(), VisualIds.Turn, new Color32(114, 52, 138, 240));
            var lvlTitle = typography.CreateText(lvlPill, "LevelTitle", TypographyPresetId.LevelTitle,
                "Level 24", outlineOverride: TypographyPalette.OutlinePurple, maxSizeOverride: 44f);
            Stretch(lvlTitle.rectTransform, .06f, .08f, .94f, .92f);

            // Row 1: YOU WIN! & YOU LOSE! on real ribbons
            var winRibbon = Panel(content, "WinRibbon", new Color32(215, 62, 122, 255));
            Stretch(winRibbon, .01f, .785f, .49f, .91f);
            VisualSlot.Skin(winRibbon.GetComponent<Image>(), "WIN_RIBBON", winRibbon.GetComponent<Image>().color, true);
            var winTxt = typography.CreateText(winRibbon, "VictoryText", TypographyPresetId.VictoryText,
                "YOU WIN!", maxSizeOverride: 78f);
            Stretch(winTxt.rectTransform, .14f, .30f, .86f, .84f);

            var loseRibbon = Panel(content, "LoseRibbon", new Color32(138, 62, 198, 255));
            Stretch(loseRibbon, .51f, .785f, .99f, .91f);
            VisualSlot.Skin(loseRibbon.GetComponent<Image>(), "LOSE_RIBBON", loseRibbon.GetComponent<Image>().color, true);
            var loseTxt = typography.CreateText(loseRibbon, "DefeatText", TypographyPresetId.DefeatText,
                "YOU LOSE!", maxSizeOverride: 76f);
            Stretch(loseTxt.rectTransform, .14f, .30f, .86f, .84f);

            // Row 2: Primary Buttons (PLAY, NEXT, RETRY) on real UI_BUTTON_PRIMARY
            AddButtonSample(content, typography, "PLAY", TypographyPresetId.PrimaryButton,
                TypographyPalette.OutlineGreen, .01f, .695f, .325f, .775f);
            AddButtonSample(content, typography, "NEXT", TypographyPresetId.PrimaryButton,
                TypographyPalette.OutlineGreen, .342f, .695f, .658f, .775f);
            AddButtonSample(content, typography, "RETRY", TypographyPresetId.PrimaryButton,
                TypographyPalette.OutlineGreen, .675f, .695f, .99f, .775f);

            // Row 3: FLASH SALE!, AMAZING!, COMBO! + Reward Number +100
            var saleBand = Panel(content, "FlashSaleBand", new Color32(255, 219, 90, 220));
            Stretch(saleBand, .01f, .605f, .52f, .683f);
            var flashTxt = typography.CreateText(saleBand, "FlashSaleText", TypographyPresetId.FlashSale,
                "FLASH SALE!", maxSizeOverride: 66f);
            Stretch(flashTxt.rectTransform, .04f, .05f, .96f, .95f);

            var comboCol = Panel(content, "ComboSamples", Color.clear, false);
            Stretch(comboCol, .54f, .605f, .99f, .683f);
            var amazingTxt = typography.CreateText(comboCol, "AmazingText", TypographyPresetId.ComboFeedback,
                "AMAZING!", maxSizeOverride: 50f);
            Stretch(amazingTxt.rectTransform, 0, .48f, .58f, 1f);
            var comboTxt = typography.CreateText(comboCol, "ComboText", TypographyPresetId.ComboFeedback,
                "COMBO!", maxSizeOverride: 46f);
            Stretch(comboTxt.rectTransform, 0, 0, .58f, .50f);
            var rewardTxt = typography.CreateText(comboCol, "RewardNumber", TypographyPresetId.RewardNumber,
                "+100", maxSizeOverride: 56f);
            Stretch(rewardTxt.rectTransform, .58f, .08f, 1f, .92f);

            // Row 4: Shopping List (HUD_03) + Item Quantity 1/3 + Countdown 12 (HUD_10)
            var goalsCard = Panel(content, "GoalsSample", new Color32(255, 240, 215, 255));
            Stretch(goalsCard, .01f, .455f, .68f, .592f);
            VisualSlot.Skin(goalsCard.GetComponent<Image>(), VisualIds.Goals, goalsCard.GetComponent<Image>().color);
            var goalsTitle = typography.CreateText(goalsCard, "ShoppingListTitle", TypographyPresetId.ShoppingListTitle,
                "Shopping List", maxSizeOverride: 34f);
            Stretch(goalsTitle.rectTransform, .20f, .67f, .80f, .95f);
            var tomato = SpriteSlot(goalsCard, "ITEM_01", .08f, .12f, .24f, .62f);
            var qty1 = typography.CreateText(goalsCard, "ItemQty1", TypographyPresetId.ItemQuantity, "1/3", maxSizeOverride: 42f);
            Stretch(qty1.rectTransform, tomato.enabled ? .24f : .08f, .10f, .47f, .64f);
            var milk = SpriteSlot(goalsCard, "ITEM_02", .51f, .12f, .67f, .62f);
            var qty2 = typography.CreateText(goalsCard, "ItemQty2", TypographyPresetId.ItemQuantity, "4/4", maxSizeOverride: 42f);
            typography.ApplyGoalStatus(qty2, true);
            Stretch(qty2.rectTransform, milk.enabled ? .67f : .51f, .10f, .92f, .64f);

            var turnCard = Panel(content, "CountdownSample", new Color32(195, 61, 112, 255));
            Stretch(turnCard, .71f, .455f, .99f, .592f);
            SkinSliced(turnCard.GetComponent<Image>(), VisualIds.Turn, turnCard.GetComponent<Image>().color);
            var turnLbl = typography.CreateText(turnCard, "GameplayLabel", TypographyPresetId.GameplayLabel,
                "Turns", maxSizeOverride: 28f);
            Stretch(turnLbl.rectTransform, .08f, .56f, .92f, .90f);
            var turnNum = typography.CreateText(turnCard, "Countdown12", TypographyPresetId.GameplayCounter,
                "12", maxSizeOverride: 62f);
            Stretch(turnNum.rectTransform, .08f, .06f, .92f, .60f);

            // Row 5: Rival Warning (HUD_04_BG) + Tutorial (HOME_STATUS_CARD)
            var warnBar = Panel(content, "WarningSample", new Color32(255, 240, 215, 255));
            Stretch(warnBar, .01f, .365f, .99f, .442f);
            SkinSliced(warnBar.GetComponent<Image>(), "HUD_04_BG", warnBar.GetComponent<Image>().color);
            var warnTxt = typography.CreateText(warnBar, "WarningText", TypographyPresetId.Warning, "", maxSizeOverride: 34f);
            typography.FormatRivalWarning(warnTxt, "Rival takes all red items in", "2 moves");
            Stretch(warnTxt.rectTransform, .06f, .08f, .94f, .92f);

            var tutBar = Panel(content, "TutorialSample", new Color32(255, 244, 230, 240));
            Stretch(tutBar, .01f, .285f, .99f, .355f);
            SkinSliced(tutBar.GetComponent<Image>(), "HOME_STATUS_CARD", tutBar.GetComponent<Image>().color);
            var tutTxt = typography.CreateText(tutBar, "TutorialText", TypographyPresetId.Tutorial,
                "Match below to drop items out of the red zone.", maxSizeOverride: 34f);
            Stretch(tutTxt.rectTransform, .06f, .10f, .94f, .90f);

            // Row 6: Settings panel sample + Map Level Nodes (1, 12, 105, 1024 across states)
            var setCard = Panel(content, "SettingsSample", new Color32(255, 240, 215, 255));
            Stretch(setCard, .01f, .115f, .46f, .275f);
            SkinSliced(setCard.GetComponent<Image>(), "SET_01_PANEL", setCard.GetComponent<Image>().color);
            var setTitle = typography.CreateText(setCard, "SettingsTitle", TypographyPresetId.ScreenTitle,
                "Settings", maxSizeOverride: 44f);
            Stretch(setTitle.rectTransform, .16f, .74f, .84f, .98f);
            var setRow = typography.CreateText(setCard, "SettingsLabel", TypographyPresetId.BodyText,
                "Sound & Vibration", alignmentOverride: TextAlignmentOptions.Left, maxSizeOverride: 30f);
            Stretch(setRow.rectTransform, .12f, .36f, .88f, .66f);
            var secBtn = Panel(setCard, "SecondaryBtnSample", new Color32(36, 88, 137, 255));
            Stretch(secBtn, .16f, .10f, .84f, .34f);
            SkinSliced(secBtn.GetComponent<Image>(), "UI_BUTTON_PRIMARY", secBtn.GetComponent<Image>().color);
            var secTxt = typography.CreateText(secBtn, "SecondaryBtnText", TypographyPresetId.SecondaryButton,
                "Keep Save", outlineOverride: TypographyPalette.OutlineGreen, maxSizeOverride: 32f);
            Stretch(secTxt.rectTransform, .08f, .10f, .92f, .90f);

            var nodesRow = Panel(content, "MapNodesSample", Color.clear, false);
            Stretch(nodesRow, .48f, .125f, .99f, .268f);
            AddMapNodeSample(nodesRow, typography, "1", MapNodeState.Completed, 0f, .24f);
            AddMapNodeSample(nodesRow, typography, "12", MapNodeState.Current, .253f, .493f);
            AddMapNodeSample(nodesRow, typography, "105", MapNodeState.Locked, .506f, .746f);
            AddMapNodeSample(nodesRow, typography, "1024", MapNodeState.Current, .76f, 1f);

            // Row 7: Loading Status + Vietnamese Localization QA strip
            var tipBar = Panel(content, "LocalizationStrip", new Color32(195, 61, 112, 240));
            Stretch(tipBar, .01f, .01f, .99f, .10f);
            SkinSliced(tipBar.GetComponent<Image>(), "LOADING_TIP_PANEL", tipBar.GetComponent<Image>().color);
            var viTxt = typography.CreateText(tipBar, "VietnameseQA", TypographyPresetId.SmallLabel,
                "VN QA: Mục tiêu · Lượt 12 · Chiến thắng! · Giảm giá sốc! · Đừng để đối thủ lấy hàng!",
                colorOverride: TypographyPalette.TextCream,
                outlineOverride: TypographyPalette.OutlinePurple,
                maxSizeOverride: 28f);
            typography.Apply(viTxt, TypographyPresetId.GameplayLabel,
                outlineOverride: TypographyPalette.OutlinePurple,
                colorOverride: TypographyPalette.TextCream,
                maxSizeOverride: 28f);
            Stretch(viTxt.rectTransform, .04f, .08f, .96f, .92f);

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
            var typography = new TypographySystem(typographyConfig);
            Build(canvasGo.GetComponent<RectTransform>(), typography);
        }

        private static void AddButtonSample(RectTransform parent, TypographySystem typography, string text,
            TypographyPresetId preset, Color outline, float x0, float y0, float x1, float y1)
        {
            var btn = Panel(parent, "Btn_" + text, new Color32(76, 178, 54, 255));
            Stretch(btn, x0, y0, x1, y1);
            SkinSliced(btn.GetComponent<Image>(), "UI_BUTTON_PRIMARY", btn.GetComponent<Image>().color);
            var lbl = typography.CreateText(btn, "Label", preset, text, outlineOverride: outline, maxSizeOverride: 54f);
            Stretch(lbl.rectTransform, .08f, .12f, .92f, .90f);
        }

        private static void AddMapNodeSample(RectTransform parent, TypographySystem typography, string num,
            MapNodeState state, float x0, float x1)
        {
            var slot = Panel(parent, "Node_" + num, Color.clear, false);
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
            var lbl = typography.CreateText(slot, "Num", TypographyPresetId.MapLevelNumber, num, maxSizeOverride: 44f);
            typography.ApplyMapNodeTone(lbl, state);
            Stretch(lbl.rectTransform, .14f, .24f, .86f, .90f);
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
