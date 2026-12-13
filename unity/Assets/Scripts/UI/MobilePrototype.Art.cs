using System;
using SupermarketRush.Core;
using SupermarketRush.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        private Image playerAvatar, rivalAvatar, reactionFx, matchFx, warningBackdrop, tutorialBackdrop;
        private bool showingReaction;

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
            playerFace.text="PLAYER: "+player;
            rivalFace.text="RIVAL: "+rival;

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
            playerFace.text=nextMove?"PLAYER: Watch out":"PLAYER: Focus";
            rivalFace.text="RIVAL: Ready";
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

        private void SettingRow(RectTransform panel,string id,string caption,string icon,bool on,float bottom,Action click)
        {
            var row=Panel(panel,id,Color.clear);
            Stretch(row,.10f,bottom,.90f,bottom+.145f);
            var background=row.GetComponent<Image>();
            background.raycastTarget=true;
            VisualSlot.Mark(background,id);
            var button=row.gameObject.AddComponent<Button>();
            button.targetGraphic=background;
            button.onClick.AddListener(()=>{if(!busy)click();});

            var label=Label(row,"Label",Ink,47);
            label.text=caption;
            label.fontStyle=FontStyle.Bold;
            label.alignment=TextAnchor.MiddleLeft;
            Stretch(label.rectTransform,.21f,.10f,.68f,.92f);
            if(icon!=null)SpriteSlot(row,icon,.03f,.15f,.17f,.85f);
            var toggle=SpriteSlot(row,on?"SET_TOGGLE_ON":"SET_TOGGLE_OFF",.70f,.07f,.97f,.93f);
            if(!toggle.enabled)
            {
                var status=Label(row,"ToggleValue",Ink,38);
                status.text=on?"ON":"OFF";
                Stretch(status.rectTransform,.70f,0,.97f,1);
            }
            if(id!="SET_04")
                Stretch(Panel(row,"Divider",new Color32(181,115,94,55)),.05f,0,.97f,.018f);
        }

        private void BuildResultArt(RectTransform panel,bool won)
        {
            if(won)SpriteSlot(panel,"WIN_STARS",.225f,.823f,.775f,.98f);
            else SpriteSlot(panel,"LOSE_RIVAL_CART_AWAY",.745f,.748f,.94f,.95f);

            float heroTop=won?.823f:.887f;
            var hero=SpriteSlot(panel,won?"WIN_PLAYER_CHEER":"LOSE_PLAYER_ANGRY",.105f,.445f,.895f,heroTop);
            hero.rectTransform.pivot=new Vector2(.5f,0);
            Stretch(hero.rectTransform,.105f,.445f,.895f,heroTop);
            if(!won)
            {
                SpriteSlot(panel,"LOSE_PLAYER_STEAM",.075f,.585f,.266f,.70f);
                var rightSteam=SpriteSlot(panel,"LOSE_PLAYER_STEAM",.734f,.585f,.925f,.70f);
                rightSteam.name="LOSE_PLAYER_STEAM_R";
                rightSteam.rectTransform.localScale=new Vector3(-1,1,1);
            }
            SpriteSlot(panel,won?"WIN_RIBBON":"LOSE_RIBBON",.025f,.302f,.975f,.565f);
            string id=won?"WIN_01_TITLE":"LOSE_01_TITLE";
            var title=Label(panel,id,won?Gold:Color.white,104);
            title.text=won?"You Win!":"You Lose!";
            Stretch(title.rectTransform,.19f,.385f,.81f,.494f);
            VisualSlot.Mark(title,id);
            OutlineType(title);
        }

        private static void OutlineType(Text label)
        {
            label.fontStyle=FontStyle.Bold;
            var outline=label.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color32(65,26,58,190);
            outline.effectDistance=new Vector2(2,-2);
        }
    }
}
