using System;
using SupermarketRush.Core;
using SupermarketRush.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        private Image playerAvatar, rivalAvatar, reactionFx, matchFx, warningBackdrop;
        private bool showingReaction;

        private static void Cover(Image image)
        {
            if(image.sprite==null)return;
            var cover=image.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectRatio=image.sprite.rect.width/image.sprite.rect.height;
            cover.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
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
            var row=Panel(panel,id,new Color32(255,245,225,120));
            Stretch(row,.095f,bottom,.905f,bottom+.13f);
            var background=row.GetComponent<Image>();
            background.raycastTarget=true;
            VisualSlot.Mark(background,id);
            var button=row.gameObject.AddComponent<Button>();
            button.targetGraphic=background;
            button.onClick.AddListener(()=>{if(!busy)click();});

            var label=Label(row,"Label",Ink,43);
            label.text=caption;
            label.fontStyle=FontStyle.Bold;
            label.alignment=TextAnchor.MiddleLeft;
            Stretch(label.rectTransform,icon==null?.05f:.21f,.08f,.68f,.93f);
            if(icon!=null)SpriteSlot(row,icon,.03f,.15f,.17f,.85f);
            var toggle=SpriteSlot(row,on?"SET_TOGGLE_ON":"SET_TOGGLE_OFF",.70f,.07f,.97f,.93f);
            if(!toggle.enabled)
            {
                var status=Label(row,"ToggleValue",Ink,38);
                status.text=on?"ON":"OFF";
                Stretch(status.rectTransform,.70f,0,.97f,1);
            }
        }

        private void BuildResultArt(RectTransform panel,bool won)
        {
            if(!won)SpriteSlot(panel,"LOSE_RIVAL_CART_AWAY",.72f,.70f,.96f,.95f);
            SpriteSlot(panel,won?"WIN_PLAYER_CHEER":"LOSE_PLAYER_ANGRY",.07f,.36f,.93f,.88f);
            SpriteSlot(panel,won?"WIN_RIBBON":"LOSE_RIBBON",.04f,.295f,.96f,.525f);
            var title=Label(panel,won?"WIN_01_TITLE":"LOSE_01_TITLE",won?Gold:Color.white,92);
            title.text=won?"You Win!":"You Lose!";
            Stretch(title.rectTransform,.13f,.36f,.87f,.477f);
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
