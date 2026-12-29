using System;
using System.Collections;
using System.Collections.Generic;
using SupermarketRush.Core;
using SupermarketRush.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        private Image playerAvatar, rivalAvatar, reactionFx, matchFx, warningBackdrop, tutorialBackdrop;
        private bool showingReaction;
        private Coroutine resultPopupCoroutine;
        private static Sprite cachedWinGlowSprite, cachedLoseGlowSprite;
        private static Sprite cachedModalInnerCard, cachedModalAmberBtn, cachedModalBlueBtn, cachedModalPill, cachedReducedMotionIcon;

        private struct ResultAnimRefs
        {
            public RectTransform Stage, Glow, Hero, Rival, SteamLeft, SteamRight, Plaque, Title, Stamp;
            public RectTransform[] Buttons;
        }

        private static void Cover(Image image)
        {
            if(image.sprite==null)return;
            var cover=image.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectRatio=image.sprite.rect.width/image.sprite.rect.height;
            cover.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
        }

        private static void SkinPanel(Image image,string id,Color fallback)
        {
            VisualSlot.Skin(image,id,fallback);
            if(image.sprite!=null&&image.sprite.border!=Vector4.zero)
            {
                image.type=Image.Type.Sliced;
                image.gameObject.AddComponent<SlicedSpriteLayout>();
            }
        }

        private void SetFaces(string player, string rival, ReactionKind kind=ReactionKind.None)
        {
            showingReaction=kind!=ReactionKind.None;
            if(playerFace!=null)playerFace.text=debugPlayMode?"PLAYER: "+player:"";
            if(rivalFace!=null)rivalFace.text=debugPlayMode?"RIVAL: "+rival:"";

            var (playerArt,rivalArt,fx)=kind switch
            {
                ReactionKind.Win => ("P03","R07","FX_WIN"),
                ReactionKind.Lose => ("P07","R03","FX_LOSE"),
                ReactionKind.RivalGrab => ("P06","R02","FX_REACT_ATTENTION"),
                ReactionKind.RivalMiss => ("P02","R05","FX_REACT_SPARKLE"),
                ReactionKind.Fever => ("P03","R06","FX_COMBO"),
                ReactionKind.Combo => ("P02","R05","FX_COMBO"),
                _ => ((string)null,(string)null,(string)null)
            };
            SetAvatarSprite(playerAvatar,VisualIds.Player,playerArt);
            SetAvatarSprite(rivalAvatar,VisualIds.Rival,rivalArt);
            VisualSlot.Optional(reactionFx,feel.reducedMotion?null:fx);
        }

        private void SetIdleFaces(RivalEvent[] warnings)
        {
            showingReaction=false;
            if(warnings.Length==0)
            {
                SetFaces("Ready","Watching");
                return;
            }

            bool nextMove=Array.Exists(warnings,e=>RuleEngine.FloorMovesLeft(level,state,e)<=1);
            if(playerFace!=null)playerFace.text=debugPlayMode?(nextMove?"PLAYER: Watch out":"PLAYER: Focus"):"";
            if(rivalFace!=null)rivalFace.text=debugPlayMode?"RIVAL: Ready":"";
            SetAvatarSprite(playerAvatar,VisualIds.Player,nextMove?"P05":"P04");
            SetAvatarSprite(rivalAvatar,VisualIds.Rival,"R04");
            reactionFx.enabled=false;
        }

        private static void SetAvatarSprite(Image avatar,string id,string expression)
        {
            string variant=expression==null?id:id+"_"+expression;
            VisualSlot.Optional(avatar,VisualSlot.Find(variant)!=null?variant:id);
        }

        private void PlaceMatchFx(Frame frame,bool square)
        {
            square=square&&frame.Cells.Length==4;
            string id=square?"FX_SQUARE":FeedbackPlanner.MatchPulse;
            VisualSlot.Mark(matchFx,id);
            VisualSlot.Optional(matchFx,id);
            if(!matchFx.enabled)return;

            var rect=matchFx.rectTransform;
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            int middle=frame.Cells[frame.Cells.Length/2];
            rect.sizeDelta=Vector2.one*CellSide(middle)*.94f;
            if(square)
            {
                Vector3[] corners=new Vector3[4];
                Vector2 min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
                Vector2 max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
                foreach(int i in frame.Cells)
                {
                    tileImages[i].rectTransform.GetWorldCorners(corners);
                    min=Vector2.Min(min,corners[0]);
                    max=Vector2.Max(max,corners[2]);
                }
                rect.sizeDelta=(max-min)/canvas.scaleFactor;
                rect.position=(min+max)*.5f;
            }
            else rect.position=tileImages[middle].rectTransform.position;
        }

        private static Sprite GetModalInnerCardSprite()
        {
            if (cachedModalInnerCard != null) return cachedModalInnerCard;
            const int sz = 160;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { name = "UI_MODAL_INNER_CARD", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            for (int iy = 0; iy < sz; iy++)
            {
                float y = 2f * (iy + 0.5f) / sz - 1f;
                float ny = (y + 1f) * 0.5f;
                for (int ix = 0; ix < sz; ix++)
                {
                    float x = 2f * (ix + 0.5f) / sz - 1f;
                    float d = ERRoundDistance(x, y, 0.96f, 0.96f, 0.28f);
                    float a = ERCover(d, 0.016f);
                    Color rim = new Color32(240, 182, 192, 255);
                    Color fill = Color.Lerp(new Color32(255, 245, 228, 255), new Color32(255, 253, 248, 255), ny);
                    float inner = ERCover(d + 0.055f, 0.016f);
                    Color c = ERLayer(rim, fill, inner);
                    // Soft top recessed shade inside card
                    float topShade = Mathf.SmoothStep(0.76f, 1f, ny) * inner;
                    c = ERLayer(c, new Color32(214, 152, 162, 255), topShade * 0.14f);
                    c.a = a;
                    px[iy * sz + ix] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedModalInnerCard = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(44, 44, 44, 44));
            return cachedModalInnerCard;
        }

        private static Sprite GetModalGlossyButtonSprite(bool amber)
        {
            ref Sprite slot = ref (amber ? ref cachedModalAmberBtn : ref cachedModalBlueBtn);
            if (slot != null) return slot;
            const int w = 256, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = amber ? "UI_BUTTON_AMBER" : "UI_BUTTON_BLUE", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            Color botBevel = amber ? new Color32(158, 71, 4, 255) : new Color32(11, 70, 142, 255);
            Color rimCol = amber ? new Color32(254, 240, 138, 255) : new Color32(186, 230, 253, 255);
            Color gradLo = amber ? new Color32(222, 113, 8, 255) : new Color32(14, 103, 200, 255);
            Color gradHi = amber ? new Color32(255, 216, 77, 255) : new Color32(76, 195, 255, 255);
            for (int iy = 0; iy < h; iy++)
            {
                float y = 2f * (iy + 0.5f) / h - 1f;
                float ny = (y + 1f) * 0.5f;
                for (int ix = 0; ix < w; ix++)
                {
                    float x = (2f * (ix + 0.5f) / w - 1f) * 2f; // Aspect 2:1 in isotropic coords
                    float d = ERRoundDistance(x, y, 1.92f, 0.84f, 0.72f);
                    float sh = ERRoundDistance(x, y + 0.11f, 1.92f, 0.82f, 0.72f);
                    float a = Mathf.Max(ERCover(d, 0.022f), ERCover(sh, 0.022f));
                    Color c = botBevel;
                    c = ERLayer(c, rimCol, ERCover(d, 0.022f));
                    float inner = ERCover(d + 0.11f, 0.022f);
                    c = ERLayer(c, Color.Lerp(gradLo, gradHi, ny), inner);
                    float gloss = ERCover(ERRoundDistance(x, y - 0.36f, 1.56f, 0.20f, 0.18f), 0.06f) * inner;
                    c = ERLayer(c, Color.white, gloss * 0.32f);
                    c.a = a;
                    px[iy * w + ix] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            slot = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(68, 36, 68, 36));
            return slot;
        }

        private static Sprite GetModalPillSprite()
        {
            if (cachedModalPill != null) return cachedModalPill;
            const int sz = 96;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { name = "UI_MODAL_PILL", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            for (int iy = 0; iy < sz; iy++)
            {
                float y = 2f * (iy + 0.5f) / sz - 1f;
                for (int ix = 0; ix < sz; ix++)
                {
                    float x = 2f * (ix + 0.5f) / sz - 1f;
                    float d = ERRoundDistance(x, y, 0.94f, 0.94f, 0.55f);
                    px[iy * sz + ix] = new Color(1f, 1f, 1f, ERCover(d, 0.025f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedModalPill = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(34, 34, 34, 34));
            return cachedModalPill;
        }

        // Crisp 3D pink-coral circular calm-sparkle icon matching SET_SOUND_ICON & SET_VIBRATION_ICON style.
        private static Sprite GetReducedMotionIconSprite()
        {
            if (cachedReducedMotionIcon != null) return cachedReducedMotionIcon;
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { name = "SET_MOTION_ICON", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            for (int iy = 0; iy < sz; iy++)
            {
                float y = 2f * (iy + 0.5f) / sz - 1f;
                float ny = (y + 1f) * 0.5f;
                for (int ix = 0; ix < sz; ix++)
                {
                    float x = 2f * (ix + 0.5f) / sz - 1f;
                    float r = Mathf.Sqrt(x * x + y * y);
                    float sh = Mathf.Sqrt(x * x + (y + 0.08f) * (y + 0.08f));
                    float a = Mathf.Max(ERCover(r - 0.86f, 0.025f), ERCover(sh - 0.85f, 0.025f));
                    Color c = new Color32(168, 22, 74, 255);
                    c = ERLayer(c, Color.Lerp(new Color32(228, 36, 102, 255), new Color32(255, 114, 166, 255), ny), ERCover(r - 0.86f, 0.025f));
                    float gloss = ERCover(ERRoundDistance(x, y - 0.44f, 0.42f, 0.14f, 0.12f), 0.06f) * ERCover(r - 0.80f, 0.03f);
                    c = ERLayer(c, Color.white, gloss * 0.34f);
                    // Clean centered 4-point sparkle + small secondary star (motion/effects icon)
                    float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                    float star = Mathf.Pow(ax, 0.62f) + Mathf.Pow(ay, 0.62f) - 0.62f;
                    float smallStar = Mathf.Pow(Mathf.Abs(x - 0.36f), 0.65f) + Mathf.Pow(Mathf.Abs(y - 0.34f), 0.65f) - 0.24f;
                    float glyph = Mathf.Max(ERCover(star, 0.03f), ERCover(smallStar, 0.03f));
                    c = ERLayer(c, Color.white, glyph);
                    c.a = a;
                    px[iy * sz + ix] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedReducedMotionIcon = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return cachedReducedMotionIcon;
        }

        private RectTransform AddModalInnerCard(RectTransform parent, string name, float left, float bottom, float right, float top)
        {
            var card = Panel(parent, name, Color.white);
            Stretch(card, left, bottom, right, top);
            var img = card.GetComponent<Image>();
            img.sprite = GetModalInnerCardSprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            card.gameObject.AddComponent<SlicedSpriteLayout>();
            return card;
        }

        private void SettingRow(RectTransform panel,string id,string caption,string icon,bool on,float bottom,float height,Action click,bool showDivider=true)
        {
            var row=Panel(panel,id,Color.clear);
            Stretch(row,.04f,bottom,.96f,bottom+height);
            var background=row.GetComponent<Image>();
            background.raycastTarget=true;
            VisualSlot.Mark(background,id);
            var button=row.gameObject.AddComponent<Button>();
            button.targetGraphic=background;
            button.onClick.AddListener(()=>{if(!busy)click();});

            var label=Label(row,"Label",TypographyPresetId.ShoppingListTitle,caption,
                alignment:TextAlignmentOptions.MidlineLeft,maxSize:38f);
            typography.Apply(label,TypographyPresetId.ShoppingListTitle,colorOverride:TypographyPalette.TextDarkBrown,
                alignmentOverride:TextAlignmentOptions.MidlineLeft,maxSizeOverride:38f,useOutlineOverride:false,useShadowOverride:false,contentHint:caption);
            label.fontStyle=FontStyles.Bold;
            Stretch(label.rectTransform,.19f,.10f,.68f,.92f);
            if(icon!=null)
            {
                SpriteSlot(row,icon,.025f,.16f,.155f,.84f);
            }
            else
            {
                // Crisp 3D pink sparkle badge matching Sound & Vibration icon weight and exact vertical alignment.
                var badge=Panel(row,id+"_ICON",Color.white);
                Stretch(badge,.025f,.16f,.155f,.84f);
                var badgeImg=badge.GetComponent<Image>();
                badgeImg.sprite=GetReducedMotionIconSprite();
                badgeImg.preserveAspect=true;
                badgeImg.raycastTarget=false;
            }
            var toggle=SpriteSlot(row,on?"SET_TOGGLE_ON":"SET_TOGGLE_OFF",.70f,.10f,.975f,.90f);
            if(!toggle.enabled)
            {
                var status=Label(row,"ToggleValue",TypographyPresetId.SmallLabel,on?"ON":"OFF",maxSize:34f);
                Stretch(status.rectTransform,.70f,0,.975f,1);
            }
            if(showDivider)
                Stretch(Panel(row,"Divider",new Color32(181,115,94,55)),.04f,0,.96f,.022f);
        }

        private static Sprite GetResultGlowSprite(bool won)
        {
            ref Sprite slot = ref (won ? ref cachedWinGlowSprite : ref cachedLoseGlowSprite);
            if (slot != null) return slot;
            const int sz = 256;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            Color centerCol = won ? new Color(1.00f, 0.87f, 0.44f, 1f) : new Color(0.76f, 0.36f, 1.00f, 1f);
            Color rayCol = won ? new Color(1.00f, 0.96f, 0.72f, 1f) : new Color(0.92f, 0.68f, 1.00f, 1f);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= 1f) continue;
                    float radial = Mathf.Pow(1f - r, 1.85f);
                    float ang = Mathf.Atan2(dy, dx);
                    float rays = 0.5f + 0.5f * Mathf.Sin(ang * 14f);
                    rays = Mathf.Pow(rays, 2.2f) * Mathf.Clamp01((1f - r) * 1.4f) * Mathf.Clamp01(r * 2.2f);
                    float a = Mathf.Clamp01(radial * 0.92f + rays * 0.24f);
                    Color c = Color.Lerp(centerCol, rayCol, Mathf.Clamp01(rays * 1.3f));
                    c.a = a;
                    px[y * sz + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            slot = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
            return slot;
        }

        private ResultAnimRefs BuildResultOpenStage(RectTransform stage, bool won, string stampAsset)
        {
            var refs = new ResultAnimRefs { Stage = stage };
            int goalCount = (level != null && level.goals != null) ? level.goals.Length : 0;

            // 1. Soft rotating sunburst & radial glow floating behind Hero (zero boxy card trapping character!).
            var glowRect = Panel(stage, won ? "WIN_GLOW" : "LOSE_GLOW", Color.white);
            Stretch(glowRect, -0.14f, 0.40f, 1.14f, 1.05f);
            glowRect.pivot = new Vector2(0.5f, 0.5f);
            var glowImg = glowRect.GetComponent<Image>();
            glowImg.sprite = GetResultGlowSprite(won);
            glowImg.preserveAspect = true;
            refs.Glow = glowRect;

            // 2. Characters (NO WIN_STARS; LOSE main character dead-center at X = 0.500 with fleeing Rival AI upper-right!).
            if (!won)
            {
                var rival = SpriteSlot(stage, "LOSE_RIVAL_CART_AWAY", 0.66f, 0.725f, 0.99f, 0.965f);
                refs.Rival = rival.rectTransform;
            }
            float hL = won ? 0.02f : 0.06f;
            float hR = won ? 0.98f : 0.94f;
            float hT = won ? 0.940f : 0.908f;
            var hero = SpriteSlot(stage, won ? "WIN_PLAYER_CHEER" : "LOSE_PLAYER_ANGRY", hL, 0.468f, hR, hT);
            hero.rectTransform.pivot = new Vector2(0.5f, 0f);
            Stretch(hero.rectTransform, hL, 0.468f, hR, hT);
            refs.Hero = hero.rectTransform;

            if (!won)
            {
                var leftSteam = SpriteSlot(stage, "LOSE_PLAYER_STEAM", -0.02f, 0.615f, 0.21f, 0.740f);
                var rightSteam = SpriteSlot(stage, "LOSE_PLAYER_STEAM", 0.79f, 0.615f, 1.02f, 0.740f);
                rightSteam.name = "LOSE_PLAYER_STEAM_R";
                rightSteam.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                refs.SteamLeft = leftSteam.rectTransform;
                refs.SteamRight = rightSteam.rectTransform;
            }

            // 3. Slim Compact S3 3D Checkout Plaque (RESULT_PLAQUE_WIN / RESULT_PLAQUE_LOSE) — keeps WIN_SUMMARY_CARD / LOSE_SUMMARY_CARD IDs.
            var plaque = Panel(stage, won ? "WIN_SUMMARY_CARD" : "LOSE_SUMMARY_CARD", Cream);
            Stretch(plaque, 0.020f, 0.245f, 0.980f, 0.495f);
            plaque.pivot = new Vector2(0.5f, 0.5f);
            SkinPanel(plaque.GetComponent<Image>(), won ? "RESULT_PLAQUE_WIN" : "RESULT_PLAQUE_LOSE", Cream);
            VisualSlot.Mark(plaque, plaque.name);
            refs.Plaque = plaque;

            // Preserve WIN_02 / LOSE_02 semantic VisualSlot marker cleanly without cluttering the UI with filler text.
            var hiddenMarker = Label(plaque, won ? "WIN_02" : "LOSE_02", TypographyPresetId.SmallLabel, "", maxSize: 12f);
            hiddenMarker.enabled = false;
            VisualSlot.Mark(hiddenMarker, won ? "WIN_02" : "LOSE_02");

            // 4. S3 Icon-Only Shopping List Recap on left compartment (NO quantity text — clean vivid icons + glossy 3D ✓/✕ badges;
            //    1..3 items in 1 sleek row, 4..6+ items in centered 2-row grid + RectMask2D hard clip = guaranteed zero spill-out!).
            var recapArea = Panel(plaque, "GoalRecapArea", Color.clear, false);
            Stretch(recapArea, 0.078f, 0.150f, 0.620f, 0.810f);
            recapArea.gameObject.AddComponent<RectMask2D>();

            if (goalCount > 0 && state != null)
            {
                bool twoRows = goalCount >= 4;
                int rows = twoRows ? 2 : 1;
                int topCols = twoRows ? (goalCount + 1) / 2 : goalCount;
                float gapX = twoRows ? 0.030f : (goalCount == 3 ? 0.035f : 0.060f);
                float gapY = 0.06f;

                for (int i = 0; i < goalCount; i++)
                {
                    var g = level.goals[i];
                    char ch = g.item[0];
                    int rem = state.Remaining != null && state.Remaining.TryGetValue(ch, out int r) ? r : g.count;
                    bool done = rem <= 0;

                    int row = twoRows ? (i < topCols ? 0 : 1) : 0;
                    int col = twoRows ? (row == 0 ? i : i - topCols) : i;
                    int colsInRow = twoRows ? (row == 0 ? topCols : goalCount - topCols) : goalCount;

                    float cellW = goalCount == 1 ? 0.68f : (1f - gapX * (topCols - 1)) / topCols;
                    float rowSpan = colsInRow * cellW + (colsInRow - 1) * gapX;
                    float startX = (1f - rowSpan) * 0.5f;
                    float x0 = startX + col * (cellW + gapX);
                    float x1 = x0 + cellW;

                    float rowH = rows == 1 ? 0.94f : (1f - gapY) * 0.5f;
                    float y1 = rows == 1 ? 0.97f : (row == 0 ? 1f : rowH);
                    float y0 = y1 - rowH;

                    var cell = Panel(recapArea, "GoalRecap_" + i, Color.clear, false);
                    Stretch(cell, x0, y0, x1, y1);

                    var icon = SpriteSlot(cell, VisualIds.Grocery(ch), 0.06f, 0.06f, 0.90f, 0.94f);
                    icon.preserveAspect = true;

                    var badge = SpriteSlot(cell, done ? "RESULT_BADGE_OK" : "RESULT_BADGE_MISS", 0.54f, 0.02f, 0.98f, 0.52f);
                    badge.preserveAspect = true;
                }
            }

            // Subtle warm vertical separator dividing S3 Shopping List icons (left) and checkout stamp (right).
            var divider = Panel(plaque, "PlaqueStampDivider", new Color32(206, 162, 132, 115));
            Stretch(divider, 0.633f, 0.21f, 0.639f, 0.78f);

            // 5. S3 Dedicated Right Stamp Compartment inside plaque: embossed 3D PAID seal / crimson SOLD OUT / NO MOVES rubber stamp.
            var stampImg = SpriteSlot(plaque, stampAsset, 0.652f, 0.13f, 0.936f, 0.84f);
            stampImg.preserveAspect = true;
            stampImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            refs.Stamp = stampImg.rectTransform;

            // 6. Sculpted 3D Display Title perched cleanly across top rim of slim plaque:
            //    - WIN: Radiant Gold + Cherry-Brown (VictoryText)
            //    - LOSE: Approved T3 Rose-Orchid Purple (#FFE2F8 -> #E470D8) + Deep Plum Outline (#5E145C)
            string titleId = won ? "WIN_01_TITLE" : "LOSE_01_TITLE";
            var title = Label(plaque, titleId, won ? TypographyPresetId.VictoryText : TypographyPresetId.DefeatText,
                won ? "YOU WIN!" : "YOU LOSE!", maxSize: 112f);
            if (!won)
            {
                Color t3Top = new Color32(255, 226, 248, 255);      // #FFE2F8 warm rose-pearl
                Color t3Bot = new Color32(228, 112, 216, 255);      // #E470D8 rose-orchid purple
                Color t3Outline = new Color32(94, 20, 92, 255);     // #5E145C deep orchid-plum
                Color t3Shadow = new Color32(52, 8, 56, 210);
                typography.Apply(title, TypographyPresetId.DefeatText,
                    colorOverride: Color.white,
                    outlineOverride: t3Outline,
                    shadowOverride: t3Shadow,
                    outlineWidthOverride: 0.25f,
                    faceDilateOverride: 0.08f,
                    contentHint: "YOU LOSE!");
                title.enableVertexGradient = true;
                title.colorGradient = new VertexGradient(t3Top, t3Top, t3Bot, t3Bot);
            }
            title.enableAutoSizing = true;
            title.fontSizeMin = 28f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(title.rectTransform, 0.05f, 0.77f, 0.95f, 1.21f);
            VisualSlot.Mark(title, titleId);
            refs.Title = title.rectTransform;

            return refs;
        }

        private void StopResultPopupAnimation()
        {
            if (resultPopupCoroutine != null)
            {
                StopCoroutine(resultPopupCoroutine);
                resultPopupCoroutine = null;
            }
        }

        private void StartResultPopupAnimation(Image backdropImg, bool won, ResultAnimRefs refs)
        {
            StopResultPopupAnimation();
            if (feel.reducedMotion || refs.Stage == null) return;
            resultPopupCoroutine = StartCoroutine(AnimateResultPopup(backdropImg, won, refs));
        }

        private IEnumerator AnimateResultPopup(Image backdropImg, bool won, ResultAnimRefs refs)
        {
            Color targetDim = new Color32(48, 24, 58, 214);
            if (backdropImg != null) backdropImg.color = new Color(targetDim.r, targetDim.g, targetDim.b, 0f);

            Vector2 heroBase = refs.Hero != null ? refs.Hero.anchoredPosition : Vector2.zero;
            Vector2 rivalBase = refs.Rival != null ? refs.Rival.anchoredPosition : Vector2.zero;
            Vector2 steamLBase = refs.SteamLeft != null ? refs.SteamLeft.anchoredPosition : Vector2.zero;
            Vector2 steamRBase = refs.SteamRight != null ? refs.SteamRight.anchoredPosition : Vector2.zero;
            Vector2 plaqueBase = refs.Plaque != null ? refs.Plaque.anchoredPosition : Vector2.zero;
            Vector2[] btnBases = refs.Buttons != null ? new Vector2[refs.Buttons.Length] : Array.Empty<Vector2>();
            for (int i = 0; i < btnBases.Length; i++)
            {
                if (refs.Buttons[i] != null)
                {
                    btnBases[i] = refs.Buttons[i].anchoredPosition;
                    refs.Buttons[i].localScale = Vector3.zero;
                }
            }

            if (refs.Glow != null) refs.Glow.localScale = Vector3.one * 0.25f;
            if (refs.Hero != null) refs.Hero.localScale = Vector3.zero;
            if (refs.Rival != null) refs.Rival.localScale = Vector3.zero;
            if (refs.SteamLeft != null) refs.SteamLeft.localScale = Vector3.zero;
            if (refs.SteamRight != null) refs.SteamRight.localScale = Vector3.zero;
            if (refs.Plaque != null) refs.Plaque.localScale = Vector3.zero;
            if (refs.Stamp != null) refs.Stamp.localScale = Vector3.zero;

            // Festive pastel confetti fan on WIN (parented under Stage so Destroy(modal) cleans all up automatically).
            var confetti = new List<(RectTransform rt, Vector2 start, Vector2 vel, float rotSpd)>();
            if (won && refs.Stage != null)
            {
                Color32[] cols =
                {
                    new Color32(255, 218, 72, 255), new Color32(255, 118, 168, 255),
                    new Color32(78, 212, 255, 255), new Color32(118, 234, 134, 255),
                    new Color32(255, 166, 76, 255)
                };
                for (int i = 0; i < 16; i++)
                {
                    var bit = Panel(refs.Stage, "WinConfetti_" + i, cols[i % cols.Length]);
                    bit.anchorMin = bit.anchorMax = new Vector2(0.5f, 0.72f);
                    bit.pivot = new Vector2(0.5f, 0.5f);
                    bit.sizeDelta = new Vector2(18f + (i % 3) * 5f, 9f + (i % 2) * 3f);
                    bit.SetAsFirstSibling();
                    if (refs.Glow != null) bit.SetSiblingIndex(refs.Glow.GetSiblingIndex() + 1);
                    float ang = Mathf.Lerp(22f, 158f, i / 15f) * Mathf.Deg2Rad;
                    float spd = 280f + (i % 4) * 65f;
                    Vector2 start = new Vector2(Mathf.Lerp(-45f, 45f, i / 15f), 0f);
                    bit.anchoredPosition = start;
                    bit.localScale = Vector3.zero;
                    confetti.Add((bit, start, new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd), (i % 2 == 0 ? 1f : -1f) * (200f + (i % 3) * 75f)));
                }
            }

            // 5-beat choreography timings matching the approved gameplay-to-result demo (~0.84s total!)
            const float dimDur = 0.22f;
            float heroStart = won ? 0.12f : 0.18f;
            const float heroDur = 0.34f;
            const float rivalStart = 0.08f;
            const float rivalDur = 0.42f;
            float plaqueStart = won ? 0.24f : 0.28f;
            const float plaqueDur = 0.30f;
            float stampStart = won ? 0.48f : 0.52f;
            const float stampDur = 0.26f;
            float btnStart = won ? 0.60f : 0.64f;
            const float btnDur = 0.26f;

            float elapsed = 0f;
            while (refs.Stage != null && modal != null)
            {
                elapsed += Time.unscaledDeltaTime;

                // Beat 0: Smooth backdrop dim + radial sunburst bloom & gentle idle spin
                if (backdropImg != null)
                {
                    float dp = Mathf.Clamp01(elapsed / dimDur);
                    backdropImg.color = new Color(targetDim.r, targetDim.g, targetDim.b, targetDim.a * dp);
                }
                if (refs.Glow != null)
                {
                    float gp = Mathf.Clamp01(elapsed / 0.38f);
                    float gEase = 1f - (1f - gp) * (1f - gp) * (1f - gp);
                    refs.Glow.localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, gEase);
                    refs.Glow.localRotation = Quaternion.Euler(0f, 0f, elapsed * (won ? 8f : -6f));
                }

                // Beat 1A (LOSE): Rival AI launches diagonally off the board first!
                if (!won && refs.Rival != null)
                {
                    if (elapsed < rivalStart)
                    {
                        refs.Rival.localScale = Vector3.zero;
                    }
                    else if (elapsed <= rivalStart + rivalDur)
                    {
                        float rp = Mathf.Clamp01((elapsed - rivalStart) / rivalDur);
                        float ease = 1f - (1f - rp) * (1f - rp) * (1f - rp);
                        refs.Rival.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, ease);
                        refs.Rival.anchoredPosition = rivalBase + new Vector2(Mathf.Lerp(-120f, 0f, ease), Mathf.Lerp(-86f, 0f, ease));
                        refs.Rival.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(14f, 0f, ease));
                    }
                    else
                    {
                        float hop = Mathf.Abs(Mathf.Sin(elapsed * 7.2f)) * 5f;
                        refs.Rival.localScale = Vector3.one;
                        refs.Rival.anchoredPosition = rivalBase + new Vector2(0f, hop);
                        refs.Rival.localRotation = Quaternion.identity;
                    }
                }

                // Beat 1B: Hero springs upward into the glow (WIN cheer + confetti / LOSE angry tremor + ear steam!)
                if (refs.Hero != null)
                {
                    if (elapsed < heroStart)
                    {
                        refs.Hero.localScale = Vector3.zero;
                    }
                    else if (elapsed <= heroStart + heroDur)
                    {
                        float hp = Mathf.Clamp01((elapsed - heroStart) / heroDur);
                        float q = hp - 1f;
                        float back = 1f + 2.2f * q * q * q + 1.2f * q * q;
                        refs.Hero.localScale = Vector3.one * Mathf.Lerp(0.55f, 1f, back);
                        refs.Hero.anchoredPosition = heroBase + new Vector2(0f, Mathf.Lerp(-76f, 0f, Mathf.Clamp01(back)));
                    }
                    else if (won)
                    {
                        float bob = Mathf.Sin((elapsed - heroStart - heroDur) * 3.8f);
                        refs.Hero.localScale = new Vector3(1f + bob * 0.018f, 1f - bob * 0.014f, 1f);
                        refs.Hero.anchoredPosition = heroBase;
                    }
                    else
                    {
                        refs.Hero.localScale = Vector3.one;
                        float tremorT = elapsed - (heroStart + heroDur * 0.55f);
                        if (tremorT > 0f && tremorT < 0.65f)
                        {
                            float damp = 1f - tremorT / 0.65f;
                            refs.Hero.anchoredPosition = heroBase + new Vector2(Mathf.Sin(tremorT * 36f) * 7f * damp, 0f);
                        }
                        else refs.Hero.anchoredPosition = heroBase;
                    }
                }

                if (!won)
                {
                    float steamStart = heroStart + 0.14f;
                    if (elapsed >= steamStart)
                    {
                        float st = elapsed - steamStart;
                        float intro = Mathf.Clamp01(st / 0.22f);
                        if (refs.SteamLeft != null)
                        {
                            float p = 0.5f + 0.5f * Mathf.Sin(st * 5.6f);
                            float sc = intro * Mathf.Lerp(0.86f, 1.12f, p);
                            refs.SteamLeft.localScale = Vector3.one * sc;
                            refs.SteamLeft.anchoredPosition = steamLBase + new Vector2(-10f * p * intro, 5f * p * intro);
                        }
                        if (refs.SteamRight != null)
                        {
                            float p = 0.5f + 0.5f * Mathf.Sin(st * 5.6f + 0.65f);
                            float sc = intro * Mathf.Lerp(0.86f, 1.12f, p);
                            refs.SteamRight.localScale = new Vector3(-sc, sc, 1f);
                            refs.SteamRight.anchoredPosition = steamRBase + new Vector2(10f * p * intro, 5f * p * intro);
                        }
                    }
                }
                else
                {
                    float confT = elapsed - heroStart;
                    for (int i = 0; i < confetti.Count; i++)
                    {
                        var (rt, start, vel, rotSpd) = confetti[i];
                        if (rt == null) continue;
                        if (confT < 0f) { rt.localScale = Vector3.zero; continue; }
                        if (confT > 1.75f) { rt.gameObject.SetActive(false); continue; }
                        rt.localScale = Vector3.one;
                        rt.anchoredPosition = new Vector2(start.x + vel.x * confT * 0.62f, start.y + vel.y * confT - 230f * confT * confT);
                        rt.localRotation = Quaternion.Euler(0f, 0f, rotSpd * confT);
                        var img = rt.GetComponent<Image>();
                        if (img != null)
                        {
                            var c = img.color;
                            c.a = Mathf.Clamp01(Mathf.Min(confT * 8f, (1.75f - confT) * 1.4f));
                            img.color = c;
                        }
                    }
                }

                // Beat 2: Sculpted 3D Plaque + YOU WIN!/YOU LOSE! pops up + Beat 3 tactile stamp impact micro-bounce!
                if (refs.Plaque != null)
                {
                    if (elapsed < plaqueStart)
                    {
                        refs.Plaque.localScale = Vector3.zero;
                    }
                    else if (elapsed <= plaqueStart + plaqueDur)
                    {
                        float pp = Mathf.Clamp01((elapsed - plaqueStart) / plaqueDur);
                        float q = pp - 1f;
                        float back = 1f + 2.0f * q * q * q + 1.0f * q * q;
                        refs.Plaque.localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, back);
                        refs.Plaque.anchoredPosition = plaqueBase + new Vector2(0f, Mathf.Lerp(-44f, 0f, Mathf.Clamp01(back)));
                    }
                    else
                    {
                        // Subtle micro-impact dip right when the PAID / SOLD OUT stamp hits the plaque!
                        float hitT = elapsed - (stampStart + stampDur * 0.58f);
                        if (hitT > 0f && hitT < 0.22f)
                        {
                            float ip = hitT / 0.22f;
                            float dip = Mathf.Sin(ip * Mathf.PI) * (1f - ip);
                            refs.Plaque.localScale = Vector3.one * (1f - 0.018f * dip);
                            refs.Plaque.anchoredPosition = plaqueBase + new Vector2(0f, -5.5f * dip);
                        }
                        else
                        {
                            refs.Plaque.localScale = Vector3.one;
                            refs.Plaque.anchoredPosition = plaqueBase;
                        }
                    }
                }

                // Beat 3: Embossed PAID seal / SOLD OUT / NO MOVES rubber stamp SLAMS down!
                if (refs.Stamp != null)
                {
                    if (elapsed < stampStart)
                    {
                        refs.Stamp.localScale = Vector3.zero;
                    }
                    else if (elapsed <= stampStart + stampDur)
                    {
                        float sp = Mathf.Clamp01((elapsed - stampStart) / stampDur);
                        float sc = sp < 0.62f
                            ? Mathf.Lerp(2.35f, 0.90f, sp / 0.62f)
                            : Mathf.Lerp(0.90f, 1f, (sp - 0.62f) / 0.38f);
                        refs.Stamp.localScale = Vector3.one * sc;
                        refs.Stamp.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-16f, 0f, sp));
                    }
                    else
                    {
                        refs.Stamp.localScale = Vector3.one;
                        refs.Stamp.localRotation = Quaternion.identity;
                    }
                }

                // Beat 4: Chunky CTA buttons bounce cleanly into thumb zone!
                if (refs.Buttons != null)
                {
                    for (int i = 0; i < refs.Buttons.Length; i++)
                    {
                        var b = refs.Buttons[i];
                        if (b == null) continue;
                        float bs = btnStart + i * 0.055f;
                        if (elapsed < bs)
                        {
                            b.localScale = Vector3.zero;
                        }
                        else if (elapsed <= bs + btnDur)
                        {
                            float bp = Mathf.Clamp01((elapsed - bs) / btnDur);
                            float q = bp - 1f;
                            float back = 1f + 2.1f * q * q * q + 1.1f * q * q;
                            b.localScale = Vector3.one * Mathf.Lerp(0.76f, 1f, back);
                            b.anchoredPosition = btnBases[i] + new Vector2(0f, Mathf.Lerp(-26f, 0f, Mathf.Clamp01(back)));
                        }
                        else
                        {
                            b.localScale = Vector3.one;
                            b.anchoredPosition = btnBases[i];
                        }
                    }
                }

                yield return null;
            }
            resultPopupCoroutine = null;
        }
    }
}
