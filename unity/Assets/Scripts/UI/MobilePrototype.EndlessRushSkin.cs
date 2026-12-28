using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        // Reference-matched gameplay skin. Only presentation; no engine, catalog or art changes outside Challenge.
        private enum ERSkin { Tile, CreamButton, BackArrow, Gear, Crown, BrownWell, GoldFill, CreamPlaque, Circle, NeonHalo, NeonCore, Urgency, Accent, TopShade, AmberSegment, TealBadge, BestPlate, PurpleTab }
        private static readonly Dictionary<ERSkin,Sprite> erSkinCache=new Dictionary<ERSkin,Sprite>();
        private float erReferenceAspect=-1f;
        private RectTransform erReferenceHeader;
        private static float ERRoundDistance(float x,float y,float halfX,float halfY,float radius)
        {
            float qx=Mathf.Abs(x)-halfX+radius,qy=Mathf.Abs(y)-halfY+radius;
            return new Vector2(Mathf.Max(qx,0),Mathf.Max(qy,0)).magnitude+Mathf.Min(Mathf.Max(qx,qy),0)-radius;
        }
        private static float ERCover(float d,float feather=.015f)=>1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-feather,feather,d));
        private static float ERLineDistance(Vector2 p,Vector2 a,Vector2 b)
        {
            Vector2 d=b-a;return (p-a-d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude))).magnitude;
        }
        private static Color ERLayer(Color under,Color top,float a)
        {Color c=Color.Lerp(under,top,Mathf.Clamp01(a));c.a=1;return c;}
        private static readonly Color ERButtonBrown=new Color32(117,46,12,255);
        private static readonly Vector2[] ERCrownPoints={new Vector2(-.85f,.04f),new Vector2(-.61f,-.62f),new Vector2(.61f,-.62f),new Vector2(.85f,.04f),new Vector2(.35f,-.13f),new Vector2(0,.72f),new Vector2(-.35f,-.13f)};
        private static Sprite ERSkinSprite(ERSkin kind)
        {
            if(erSkinCache.TryGetValue(kind,out var cached)&&cached!=null)return cached;
            const int n=128;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name="ER_REF_"+kind,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n];
            for(int iy=0;iy<n;iy++)for(int ix=0;ix<n;ix++)
            {
                float x=2f*(ix+.5f)/n-1,y=2f*(iy+.5f)/n-1;
                var p=new Vector2(x,y);float a=0;Color c=Color.white;
                switch(kind)
                {
                    case ERSkin.Tile:
                    {
                        float d=ERRoundDistance(x,y,.97f,.97f,.24f);
                        a=ERCover(d);float v=Mathf.Lerp(.73f,1f,(y+1)*.5f);
                        c=new Color(v,v,v);float rim=ERCover(Mathf.Abs(d+.07f)-.018f);
                        c=ERLayer(c,Color.white,rim*.19f*(.5f+.5f*y));break;
                    }
                    case ERSkin.TealBadge:
                    {
                        float d=Mathf.Min(ERRoundDistance(x,y-.17f,.79f,.75f,.38f),ERRoundDistance(x,y+.18f,.96f,.64f,.55f));
                        a=ERCover(d);Color dark=new Color32(4,83,83,255),light=new Color32(15,177,173,255);
                        c=Color.Lerp(dark,light,(y+1)*.5f);
                        c=ERLayer(c,new Color32(175,248,230,255),ERCover(Mathf.Abs(d+.025f)-.022f)*.92f);
                        c=ERLayer(c,dark,ERCover(Mathf.Abs(d+.10f)-.025f)*.48f);break;
                    }
                    case ERSkin.BestPlate:
                    {
                        float d=Mathf.Min(ERRoundDistance(x,y+.13f,.96f,.76f,.27f),ERRoundDistance(x,y-.63f,.51f,.28f,.19f));
                        a=ERCover(d);Color cream=new Color32(255,246,200,255),gold=new Color32(240,131,12,255),brown=new Color32(127,41,2,255);
                        c=Color.Lerp(gold,cream,(y+1)*.5f);
                        float inner=ERCover(d+.115f);c=ERLayer(c,brown,inner);
                        c=ERLayer(c,new Color32(255,180,43,255),ERCover(Mathf.Abs(d+.075f)-.025f));
                        c=ERLayer(c,new Color32(187,74,8,255),inner*Mathf.Clamp01((y+1)*.32f));break;
                    }
                    case ERSkin.CreamButton:
                    case ERSkin.CreamPlaque:
                    case ERSkin.BrownWell:
                    case ERSkin.GoldFill:
                    case ERSkin.Accent:
                    case ERSkin.AmberSegment:
                    case ERSkin.PurpleTab:
                    {
                        bool fill=kind==ERSkin.GoldFill||kind==ERSkin.Accent,well=kind==ERSkin.BrownWell,amber=kind==ERSkin.AmberSegment,purple=kind==ERSkin.PurpleTab;
                        float radius=kind==ERSkin.CreamButton?.42f:kind==ERSkin.Accent?.70f:.32f;
                        float d=ERRoundDistance(x,y,.96f,.91f,radius);a=ERCover(d);
                        Color low=purple?new Color32(118,28,179,255):amber?new Color32(131,62,8,255):well?new Color32(99,39,7,255):fill?new Color32(220,121,0,255):new Color32(224,148,65,255);
                        Color high=purple?new Color32(204,100,255,255):amber?new Color32(221,146,44,255):well?new Color32(177,93,32,255):fill?new Color32(255,250,96,255):new Color32(255,249,218,255);
                        c=Color.Lerp(low,high,Mathf.Clamp01((y+.78f)/1.65f));
                        float inner=ERCover(d+.105f);c=ERLayer(c,low,(1-inner)*.44f);
                        float lip=ERCover(Mathf.Abs(d+.07f)-.026f);c=ERLayer(c,high,lip*.8f*Mathf.Clamp01((y+1)*.8f));
                        float gloss=ERCover(ERRoundDistance(x,y-.52f,.77f,.075f,.07f));c=ERLayer(c,Color.white,gloss*(well?.12f:.38f));break;
                    }
                    case ERSkin.BackArrow:
                    {
                        float d=Mathf.Min(ERLineDistance(p,new Vector2(.23f,.47f),new Vector2(-.27f,0)),ERLineDistance(p,new Vector2(-.27f,0),new Vector2(.23f,-.47f)));
                        a=ERCover(d-.13f);c=ERButtonBrown;break;
                    }
                    case ERSkin.Gear:
                    {
                        float ang=Mathf.Atan2(y,x),r=p.magnitude;
                        float tooth=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.68f,Mathf.Cos(ang*8f)));
                        a=ERCover(r-(.59f+.15f*tooth))*(1-ERCover(r-.225f));c=ERButtonBrown;break;
                    }
                    case ERSkin.Crown:
                    {
                        var poly=ERCrownPoints;
                        bool inside=false;float d=10f;
                        for(int i=0,j=poly.Length-1;i<poly.Length;j=i++)
                        {Vector2 v=poly[i],u=poly[j];if((v.y>y)!=(u.y>y)&&x<(u.x-v.x)*(y-v.y)/(u.y-v.y)+v.x)inside=!inside;d=Mathf.Min(d,ERLineDistance(p,v,u));}
                        float signed=inside?-d:d;a=ERCover(signed-.045f);
                        c=ERLayer(new Color32(141,61,8,255),Color.Lerp(new Color32(240,137,2,255),new Color32(255,244,119,255),(y+1)*.5f),ERCover(signed+.065f));break;
                    }
                    case ERSkin.TopShade:
                        a=Mathf.SmoothStep(0,.80f,(y+1)*.5f);c=new Color32(4,108,108,255);break;
                    case ERSkin.Circle:
                        a=ERCover(p.magnitude-.95f);break;
                    case ERSkin.NeonHalo:
                    case ERSkin.NeonCore:
                    {
                        float d=Mathf.Abs(ERRoundDistance(x,y,.74f,.74f,.24f));
                        a=kind==ERSkin.NeonCore?ERCover(d-.031f):Mathf.Exp(-d*d/.012f)*.92f;break;
                    }
                    case ERSkin.Urgency:
                    {
                        float d=10;
                        for(int i=0;i<8;i++)
                        {float ang=(i+.5f)*Mathf.PI/4;var dir=new Vector2(Mathf.Cos(ang),Mathf.Sin(ang));d=Mathf.Min(d,ERLineDistance(p,dir*.73f,dir*(i%2==0?.98f:.90f)));}
                        a=ERCover(d-.023f);break;
                    }
                }
                c.a=Mathf.Clamp01(a);pixels[iy*n+ix]=c;
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            var sprite=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);sprite.name="ER_REF_"+kind;
            erSkinCache[kind]=sprite;return sprite;
        }
        private Image ERSkinImage(RectTransform parent,string id,ERSkin kind,float x0,float y0,float x1,float y1,Color? tint=null)
        {
            var i=ERRound(parent,id,tint??Color.white,x0,y0,x1,y1);
            i.sprite=ERSkinSprite(kind);i.type=Image.Type.Simple;i.preserveAspect=false;i.raycastTarget=false;
            return i;
        }
        private void ERIconButton(RectTransform parent,string id,ERSkin icon,float x0,float x1,Action clicked)
        {
            var square=ERFit(parent,id+"_SQUARE",x0,.903f,x1,.995f,1f);
            var button=ERSkinImage(square,id,ERSkin.CreamButton,0,0,1,1);button.raycastTarget=true;
            ERSkinImage(button.rectTransform,id+"_GLYPH",icon,.15f,.15f,.85f,.85f);
            var b=button.gameObject.AddComponent<Button>();b.targetGraphic=button;
            b.onClick.AddListener(()=>{if(!erBusy&&!appPaused&&appFocused)clicked();});
        }
        // Rotate each glyph along the shallow arch of the approved title. Retains real TMP text for QA and accessibility.
        private static void ERArchTitle(TMP_TextInfo info)
        {
            float left=float.PositiveInfinity,right=float.NegativeInfinity;
            for(int i=0;i<info.characterCount;i++)if(info.characterInfo[i].isVisible)
            {left=Mathf.Min(left,info.characterInfo[i].bottomLeft.x);right=Mathf.Max(right,info.characterInfo[i].topRight.x);}
            if(!(right>left))return;
            float half=(right-left)*.5f,mid=(left+right)*.5f,rise=half*.20f;
            for(int i=0;i<info.characterCount;i++)
            {
                var ch=info.characterInfo[i];if(!ch.isVisible)continue;
                var vertices=info.meshInfo[ch.materialReferenceIndex].vertices;int v=ch.vertexIndex;
                Vector3 center=(vertices[v]+vertices[v+2])*.5f;float u=Mathf.Clamp((center.x-mid)/half,-1,1);
                var rotation=Quaternion.Euler(0,0,-u*12f);var shift=Vector3.up*(rise*(1-u*u)-rise*.47f);
                for(int j=0;j<4;j++)vertices[v+j]=rotation*(vertices[v+j]-center)+center+shift;
            }
        }
        private void ERReferenceTitle()
        {
            erReferenceHeader=Panel(erContent,"ER_REFERENCE_HEADER",Color.clear,false);Stretch(erReferenceHeader,0,.891f,1,1);
            // Approved-style title sprite. Keep the live text fallback if the art is absent.
            if(VisualSlot.Find("ER_GAME_TITLE_01")!=null)
            {
                ERArt(erReferenceHeader,"ER_TITLE","ER_GAME_TITLE_01",.145f,.035f,.855f,.96f,true);
                return;
            }
            var t=ERText(erReferenceHeader,"ER_TITLE","ENDLESS RUSH",TypographyPresetId.DisplayTitle,.19f,.16f,.81f,.91f,116f,new Color32(255,237,185,255),new Color32(5,57,58,255));
            t.OnPreRenderText+=ERArchTitle;
            // Short warm accents on either side, as in the reference; no decorative text or game state.
            for(int side=0;side<2;side++)for(int i=0;i<2;i++)
            {
                float cx=side==0?.179f:.821f,cy=i==0?.27f:.43f;
                var ray=ERSkinImage(erReferenceHeader,"ER_TITLE_RAY_"+side+"_"+i,ERSkin.Accent,cx-.023f,cy-.035f,cx+.023f,cy+.035f);
                ray.rectTransform.localRotation=Quaternion.Euler(0,0,(side==0?1:-1)*(i==0?16:-31));
            }
        }
        private void ERRefreshLobbyLayout()
        {
            if(erRoot==null||erContent==null)return;
            Vector2 safe=erRoot.rect.size;if(safe.x<=1||safe.y<=1)return;
            float aspect=EndlessRushFeel.ReferenceLayout(safe.x,safe.y).Aspect;
            if(Mathf.Abs(erReferenceAspect-aspect)<.00001f)return;
            erReferenceAspect=aspect;erContent.GetComponent<AspectRatioFitter>().aspectRatio=aspect;
            Canvas.ForceUpdateCanvases();
        }
        private void ERBuildLobbyReferenceTitle()
        {
            var badge=ERSkinImage(erContent,"ER_LOBBY_TITLE_PLATE",ERSkin.TealBadge,.07f,.785f,.93f,.987f);
            var title=ERText(badge.rectTransform,"ER_LOBBY_TITLE","ENDLESS\nRUSH",TypographyPresetId.DisplayTitle,.14f,.12f,.86f,.92f,154f,new Color32(255,238,185,255),new Color32(5,57,58,255));
            title.textWrappingMode=TextWrappingModes.Normal;
            for(int side=0;side<2;side++)for(int i=0;i<2;i++)
            {
                float x=side==0?.125f:.875f,y=.32f+i*.13f;
                var ray=ERSkinImage(badge.rectTransform,"ER_LOBBY_RAY_"+side+"_"+i,ERSkin.Accent,x-.041f,y-.033f,x+.041f,y+.033f);
                ray.rectTransform.localRotation=Quaternion.Euler(0,0,(side==0?1:-1)*(i==0?18:-30));
            }
            var plaque=ERSkinImage(erContent,"ER_LOBBY_SUB_PLATE",ERSkin.CreamPlaque,.19f,.742f,.81f,.805f);
            ERText(plaque.rectTransform,"ER_LOBBY_SUB","Beat your best!",TypographyPresetId.GameplayLabel,.06f,.09f,.94f,.9f,65f,new Color32(116,43,8,255),Color.clear);
        }
        // Tall phones use the full safe height. Tablets retain the 9:16 content width; never stretch a cell.
        // Anchors are refreshed only when the safe-area aspect changes, before frame/resizing checks.
        private void ERRefreshReferenceLayout()
        {
            if(erRoot==null||erContent==null||erBoard==null||erRegisterRoot==null||erSaleRoot==null)return;
            Vector2 safeSize=erRoot.rect.size;if(safeSize.x<=1||safeSize.y<=1)return;
            var layout=EndlessRushFeel.ReferenceLayout(safeSize.x,safeSize.y);
            if(Mathf.Abs(erReferenceAspect-layout.Aspect)<.00001f)return;
            erReferenceAspect=layout.Aspect;
            erContent.GetComponent<AspectRatioFitter>().aspectRatio=layout.Aspect;
            float side=(1-layout.BoardWidth)*.5f;
            Stretch((RectTransform)erBoard.parent,side,layout.BoardBottom,1-side,layout.BoardTop);
            Stretch((RectTransform)erRegisterRoot.parent,.045f,layout.RegisterBottom,.045f+layout.RegisterWidth,layout.HudTop);
            Stretch((RectTransform)erSaleRoot.parent,.690f,layout.RegisterBottom,.985f,layout.HudTop);
            Stretch(erFeedback.rectTransform,.04f,layout.FeedbackBottom,.96f,layout.FeedbackTop);
            Canvas.ForceUpdateCanvases();
        }
    }
}
