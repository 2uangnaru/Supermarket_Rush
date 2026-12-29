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
        private enum ERSkin
        {
            Tile, BoardWell, ItemShadow, CreamButton, BackArrow, Gear, Crown,
            BrownWell, GoldFill, CreamPlaque, Circle, NeonHalo, NeonCore,
            Urgency, Accent, TopShade, AmberSegment, TealBadge, BestPlate, PurpleTab, RaidTrail, BannerGlow,
            DemoBg, DemoCardCream, DemoRibbonRed, DemoBtnTeal, DemoBtnPurple, DemoBtnAmber,
            DemoRegisterGold, DemoLcdScreen, DemoBestBox, DemoSaleBox, DemoPillWhite, DemoShowcaseBox, DemoGreenCta,
            BoardTray3D, BoardBacking3D, ReceiptPaper
        }
        private static readonly Dictionary<ERSkin,Sprite> erSkinCache=new Dictionary<ERSkin,Sprite>();
        private float erReferenceAspect=-1f;
        private RectTransform erReferenceHeader;
        private static float ERRoundDistance(float x,float y,float halfX,float halfY,float radius)
        {
            float qx=Mathf.Abs(x)-halfX+radius,qy=Mathf.Abs(y)-halfY+radius;
            return new Vector2(Mathf.Max(qx,0),Mathf.Max(qy,0)).magnitude+Mathf.Min(Mathf.Max(qx,qy),0)-radius;
        }
        private static float ERCover(float d,float feather=.014f)=>1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-feather,feather,d));
        private static float ERLineDistance(Vector2 p,Vector2 a,Vector2 b)
        {
            Vector2 d=b-a;return (p-a-d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude))).magnitude;
        }
        private static Color ERLayer(Color under,Color top,float a)
        {Color c=Color.Lerp(under,top,Mathf.Clamp01(a));c.a=1;return c;}
        private static readonly Color ERButtonBrown=new Color32(106,40,10,255);
        private static readonly Vector2[] ERCrownPoints={new Vector2(-.85f,.04f),new Vector2(-.61f,-.62f),new Vector2(.61f,-.62f),new Vector2(.85f,.04f),new Vector2(.35f,-.13f),new Vector2(0,.72f),new Vector2(-.35f,-.13f)};

        private static Sprite ERSkinSprite(ERSkin kind)
        {
            if(erSkinCache.TryGetValue(kind,out var cached)&&cached!=null)return cached;
            int n=kind==ERSkin.BoardTray3D?512:256;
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
                        // Play-Mode-grade glossy rounded 3D tile (neutral bright aqua base so 2-tone checker tints cleanly).
                        float d=ERRoundDistance(x,y,.95f,.95f,.22f);
                        a=ERCover(d,.014f);
                        float ny=(y+1f)*.5f;
                        // Subtle top highlight & gentle bottom bevel depth matching BoardWood aesthetic in Endless Teal.
                        c=Color.Lerp(new Color32(28,154,158,255),new Color32(58,218,210,255),ny);
                        float topBevel=ERCover(ERRoundDistance(x,y-.70f,.76f,.10f,.08f),.05f);
                        c=ERLayer(c,new Color32(198,255,250,255),topBevel*.34f);
                        float rimHi=ERCover(Mathf.Abs(d+.045f)-.016f,.014f);
                        c=ERLayer(c,new Color32(150,252,244,255),rimHi*.26f*(.40f+.60f*ny));
                        float botLip=Mathf.SmoothStep(.26f,0f,ny)*ERCover(d+.02f,.02f);
                        c=ERLayer(c,new Color32(10,92,98,255),botLip*.32f);
                        break;
                    }
                    case ERSkin.BoardTray3D:
                    {
                        // Sleek 6-layer sculpted 3D golden-amber rim matched to Play Mode thickness (slim, crisp bevel, zero bloat).
                        float ny=(y+1f)*.5f;
                        float dDepth=ERRoundDistance(x,y+.034f,.970f,.950f,.135f);
                        float dOuter=ERRoundDistance(x,y,.970f,.964f,.135f);
                        float dBevel=ERRoundDistance(x,y,.952f,.946f,.122f);
                        float dFrame=ERRoundDistance(x,y,.932f,.926f,.110f);
                        float dInnerWall=ERRoundDistance(x,y,.900f,.900f,.090f);
                        float dHole=ERRoundDistance(x,y,.882f,.882f,.080f);

                        float aOuter=Mathf.Max(ERCover(dDepth,.009f),ERCover(dOuter,.009f));
                        float aHole=ERCover(dHole,.009f);
                        a=Mathf.Clamp01(aOuter*(1f-aHole));

                        Color depthCol=Color.Lerp(new Color32(146,56,4,255),new Color32(186,84,10,255),ny);
                        Color outerCol=Color.Lerp(new Color32(196,86,8,255),new Color32(236,136,22,255),ny);
                        Color bevelCol=Color.Lerp(new Color32(255,224,132,255),new Color32(255,249,214,255),ny);
                        Color frameCol=Color.Lerp(new Color32(238,136,16,255),new Color32(255,204,68,255),ny);
                        Color innerCol=Color.Lerp(new Color32(12,92,96,255),new Color32(6,58,64,255),ny);

                        c=depthCol;
                        c=ERLayer(c,outerCol,ERCover(dOuter,.009f));
                        c=ERLayer(c,bevelCol,ERCover(dBevel,.009f));
                        c=ERLayer(c,frameCol,ERCover(dFrame,.009f));
                        c=ERLayer(c,innerCol,ERCover(dInnerWall,.009f));
                        break;
                    }
                    case ERSkin.BoardBacking3D:
                    {
                        // Clean uniform recessed deep-teal cavity matching Play Mode's Backing layer (zero blotch/artifacts).
                        float d=ERRoundDistance(x,y,.98f,.98f,.10f);
                        float ny=(y+1f)*.5f;
                        a=ERCover(d,.010f);
                        c=Color.Lerp(new Color32(8,76,82,255),new Color32(12,94,100,255),ny);
                        break;
                    }
                    case ERSkin.BoardWell:
                    {
                        // Matches the exact inner rounded cavity of ER_BOARD_FRAME_01 so zero teal leaks outside the gold lip.
                        float d=ERRoundDistance(x,y,.98f,.98f,.12f);
                        a=ERCover(d,.010f);
                        c=new Color32(10,80,74,255);
                        break;
                    }
                    case ERSkin.ItemShadow:
                    {
                        // Soft oval contact shadow beneath each grocery item on the dark teal tile.
                        float sx=x/.68f, sy=(y+.44f)/.24f;
                        float r=Mathf.Sqrt(sx*sx+sy*sy);
                        a=Mathf.Pow(Mathf.Clamp01(1f-r),1.8f)*.42f;
                        c=new Color32(2,30,28,255);
                        break;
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
                        float radius=kind==ERSkin.CreamButton?.40f:kind==ERSkin.Accent?.70f:well?.62f:fill?.52f:amber?.36f:.34f;
                        float d=ERRoundDistance(x,y,.96f,.90f,radius);a=ERCover(d,.012f);
                        Color low=purple?new Color32(116,28,176,255):amber?new Color32(142,66,12,255):well?new Color32(114,48,10,255):fill?new Color32(240,148,0,255):new Color32(236,176,98,255);
                        Color high=purple?new Color32(204,100,255,255):amber?new Color32(198,112,28,255):well?new Color32(74,26,3,255):fill?new Color32(255,244,96,255):new Color32(255,252,232,255);
                        float ny=Mathf.Clamp01((y+.86f)/1.72f);
                        c=Color.Lerp(low,high,ny);
                        if(well)
                        {
                            // Deep recessed capsule track with crisp outer bottom highlight and inner top shadow
                            float innerW=ERCover(d+.12f,.02f);
                            c=ERLayer(new Color32(158,76,22,255),c,innerW);
                            float topSh=Mathf.SmoothStep(.55f,1f,ny)*innerW;
                            c=ERLayer(c,new Color32(52,18,2,255),topSh*.45f);
                        }
                        else
                        {
                            float inner=ERCover(d+.11f,.02f);
                            c=ERLayer(c,low,(1-inner)*.48f);
                            float lip=ERCover(Mathf.Abs(d+.07f)-.025f,.015f);
                            c=ERLayer(c,high,lip*.85f*Mathf.Clamp01((y+1)*.75f));
                            float gloss=ERCover(ERRoundDistance(x,y-.48f,.74f,.12f,.10f),.035f);
                            c=ERLayer(c,Color.white,gloss*(amber?.22f:fill?.48f:.42f));
                        }
                        break;
                    }
                    case ERSkin.BackArrow:
                    {
                        float d=Mathf.Min(ERLineDistance(p,new Vector2(.22f,.44f),new Vector2(-.25f,0)),ERLineDistance(p,new Vector2(-.25f,0),new Vector2(.22f,-.44f)));
                        a=ERCover(d-.145f,.015f);c=ERButtonBrown;break;
                    }
                    case ERSkin.Gear:
                    {
                        float ang=Mathf.Atan2(y,x),r=p.magnitude;
                        float tooth=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.66f,Mathf.Cos(ang*8f)));
                        a=ERCover(r-(.57f+.16f*tooth),.015f)*(1-ERCover(r-.235f,.015f));c=ERButtonBrown;break;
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
                        a=ERCover(p.magnitude-.94f,.014f);break;
                    case ERSkin.NeonHalo:
                    case ERSkin.NeonCore:
                    {
                        // Smooth vibrant glowing neon square frame matching demo Warning 2 (purple) & Warning 1 (red).
                        float d=Mathf.Abs(ERRoundDistance(x,y,.76f,.76f,.22f));
                        a=kind==ERSkin.NeonCore?ERCover(d-.038f,.014f):Mathf.Exp(-d*d/.018f)*.96f;
                        break;
                    }
                    case ERSkin.Urgency:
                    {
                        // Crisp 3-dash corner rays (top-left, bottom-left, bottom-right, plus outer bursts) matching demo Warning 1.
                        float d=10f;
                        float[] angles={.58f,.78f,.98f, 2.16f,2.36f,2.56f, 3.73f,3.93f,4.13f, 5.30f,5.50f,5.70f};
                        for(int i=0;i<angles.Length;i++)
                        {
                            float ang=angles[i];
                            bool mid=i%3==1;
                            var dir=new Vector2(Mathf.Cos(ang),Mathf.Sin(ang));
                            d=Mathf.Min(d,ERLineDistance(p,dir*(mid?.72f:.75f),dir*(mid?.98f:.91f)));
                        }
                        a=ERCover(d-.028f,.012f);
                        break;
                    }
                    case ERSkin.RaidTrail:
                    {
                        // Curved glossy purple-white motion swoosh trailing behind HAND_02 during Raid.
                        float t=(x+1f)*.5f;
                        float arcY=.32f*Mathf.Sin(t*Mathf.PI)-.15f*(1f-t);
                        float width=Mathf.Lerp(.04f,.24f,t)*Mathf.Sin(t*Mathf.PI);
                        float dist=Mathf.Abs(y-arcY);
                        float glow=Mathf.Exp(-(dist*dist)/Mathf.Max(.0008f,width*width*1.4f));
                        float core=ERCover(dist-width*.42f,.02f);
                        a=Mathf.Clamp01(glow*.85f+core*.35f)*Mathf.SmoothStep(0f,.18f,t)*Mathf.SmoothStep(1f,.86f,t);
                        c=Color.Lerp(new Color32(186,64,255,255),new Color32(255,220,255,255),core*.78f);
                        break;
                    }
                    case ERSkin.BannerGlow:
                    {
                        // Soft wide golden light burst behind FLASH SALE / COMBO banners.
                        float sx=x/.96f, sy=y/.62f;
                        float r=Mathf.Sqrt(sx*sx+sy*sy);
                        float radial=Mathf.Pow(Mathf.Clamp01(1f-r),1.7f);
                        float streak=Mathf.Exp(-(y*y)/.045f)*Mathf.Clamp01(1f-Mathf.Abs(x)*.92f);
                        a=Mathf.Clamp01(radial*.72f+streak*.55f);
                        c=Color.Lerp(new Color32(255,196,42,255),new Color32(255,252,210,255),Mathf.Clamp01(radial*1.2f));
                        break;
                    }
                    case ERSkin.DemoBg:
                    {
                        // Smooth sunlit teal supermarket Arcade Checkout backdrop (zero banding).
                        float ny=(y+1f)*.5f;
                        Color c0=new Color32(12,108,122,255);
                        Color c1=new Color32(20,154,162,255);
                        Color c2=new Color32(34,200,198,255);
                        Color c3=new Color32(82,236,224,255);
                        c=ny<.35f?Color.Lerp(c0,c1,ny/.35f):ny<.70f?Color.Lerp(c1,c2,(ny-.35f)/.35f):Color.Lerp(c2,c3,(ny-.70f)/.30f);
                        // Warm sunlit radial halo at top center + soft bokeh
                        float sunR=new Vector2(x*.85f,(ny-.84f)*1.25f).magnitude;
                        c=ERLayer(c,new Color32(255,252,226,255),Mathf.Pow(Mathf.Clamp01(1f-sunR*1.1f),2.2f)*.34f);
                        float b1=Mathf.Clamp01(1f-new Vector2(x+.72f,ny-.74f).magnitude*2.6f);
                        float b2=Mathf.Clamp01(1f-new Vector2(x-.72f,ny-.78f).magnitude*2.4f);
                        float b3=Mathf.Clamp01(1f-new Vector2(x+.66f,ny-.20f).magnitude*2.6f);
                        float b4=Mathf.Clamp01(1f-new Vector2(x-.68f,ny-.24f).magnitude*2.6f);
                        c=ERLayer(c,new Color32(255,246,190,255),(b1*b1+b2*b2)*.18f);
                        c=ERLayer(c,new Color32(148,255,246,255),(b3*b3+b4*b4)*.14f);
                        a=1f;
                        break;
                    }
                    case ERSkin.DemoCardCream:
                    {
                        float d=ERRoundDistance(x,y,.94f,.92f,.28f);
                        float shadowD=ERRoundDistance(x,y+.07f,.94f,.89f,.28f);
                        float ny=(y+1f)*.5f;
                        a=Mathf.Max(ERCover(d,.014f),ERCover(shadowD,.014f));
                        Color baseSh=new Color32(198,98,11,255);
                        Color rimCol=new Color32(255,159,28,255);
                        Color body=Color.Lerp(new Color32(253,233,198,255),new Color32(255,249,236,255),ny);
                        c=baseSh;
                        c=ERLayer(c,rimCol,ERCover(d,.014f));
                        c=ERLayer(c,body,ERCover(d+.06f,.014f));
                        break;
                    }
                    case ERSkin.DemoRibbonRed:
                    {
                        float d=ERRoundDistance(x,y,.95f,.82f,.72f);
                        float sh=ERRoundDistance(x,y+.09f,.95f,.80f,.72f);
                        float ny=(y+1f)*.5f;
                        a=Mathf.Max(ERCover(d,.015f),ERCover(sh,.015f));
                        c=new Color32(143,22,53,255);
                        c=ERLayer(c,new Color32(255,243,196,255),ERCover(d,.015f));
                        c=ERLayer(c,Color.Lerp(new Color32(217,38,82,255),new Color32(255,94,126,255),ny),ERCover(d+.095f,.015f));
                        break;
                    }
                    case ERSkin.DemoBtnTeal:
                    case ERSkin.DemoBtnPurple:
                    case ERSkin.DemoBtnAmber:
                    case ERSkin.DemoGreenCta:
                    {
                        bool isTeal=kind==ERSkin.DemoBtnTeal, isPurp=kind==ERSkin.DemoBtnPurple, isGreen=kind==ERSkin.DemoGreenCta;
                        float rad=isGreen?.44f:.46f;
                        float d=ERRoundDistance(x,y,.94f,.86f,rad);
                        float sh=ERRoundDistance(x,y+.10f,.94f,.84f,rad);
                        float ny=(y+1f)*.5f;
                        a=Mathf.Max(ERCover(d,.015f),ERCover(sh,.015f));
                        Color bot=isTeal?new Color32(17,94,89,255):isPurp?new Color32(76,29,149,255):isGreen?new Color32(22,122,25,255):new Color32(146,64,14,255);
                        Color rim=isGreen?new Color32(255,243,166,255):new Color32(255,245,220,255);
                        Color lo=isTeal?new Color32(13,148,136,255):isPurp?new Color32(126,34,206,255):isGreen?new Color32(39,184,36,255):new Color32(217,119,6,255);
                        Color hi=isTeal?new Color32(45,212,191,255):isPurp?new Color32(168,85,247,255):isGreen?new Color32(98,232,70,255):new Color32(245,158,11,255);
                        c=bot;
                        c=ERLayer(c,rim,ERCover(d,.015f));
                        c=ERLayer(c,Color.Lerp(lo,hi,ny),ERCover(d+.08f,.015f));
                        float gloss=ERCover(ERRoundDistance(x,y-.44f,.72f,.14f,.12f),.04f);
                        c=ERLayer(c,Color.white,gloss*.26f);
                        break;
                    }
                    case ERSkin.DemoRegisterGold:
                    {
                        float d=ERRoundDistance(x,y,.96f,.86f,.36f);
                        float sh=ERRoundDistance(x,y+.09f,.96f,.84f,.36f);
                        float ny=(y+1f)*.5f;
                        a=Mathf.Max(ERCover(d,.014f),ERCover(sh,.014f));
                        c=new Color32(155,69,6,255);
                        c=ERLayer(c,new Color32(255,243,189,255),ERCover(d,.014f));
                        Color g=ny<.5f?Color.Lerp(new Color32(212,101,12,255),new Color32(245,148,29,255),ny*2f):Color.Lerp(new Color32(245,148,29,255),new Color32(255,206,84,255),(ny-.5f)*2f);
                        c=ERLayer(c,g,ERCover(d+.07f,.014f));
                        break;
                    }
                    case ERSkin.DemoLcdScreen:
                    {
                        float d=ERRoundDistance(x,y,.96f,.92f,.36f);
                        float ny=(y+1f)*.5f;
                        a=ERCover(d,.014f);
                        c=new Color32(114,239,228,255);
                        Color lcd=Color.Lerp(new Color32(10,84,94,255),new Color32(5,48,56,255),ny);
                        c=ERLayer(c,lcd,ERCover(d+.075f,.014f));
                        // Soft subtle glass highlight at top (no harsh horizontal line)
                        float sheen=Mathf.SmoothStep(.58f,1f,ny)*.10f*ERCover(d+.085f,.014f);
                        c=ERLayer(c,new Color32(185,255,248,255),sheen);
                        break;
                    }
                    case ERSkin.DemoBestBox:
                    {
                        float d=ERRoundDistance(x,y,.96f,.92f,.36f);
                        a=ERCover(d,.014f);
                        c=new Color32(255,245,200,190);
                        c=ERLayer(c,new Color32(142,60,12,235),ERCover(d+.06f,.014f));
                        break;
                    }
                    case ERSkin.DemoSaleBox:
                    {
                        // Sculpted 3D recessed deep-teal capsule pill for bottom stock readout (Option A)
                        float d=ERRoundDistance(x,y,.96f,.82f,.78f);
                        float sh=ERRoundDistance(x,y+.08f,.96f,.80f,.78f);
                        float ny=(y+1f)*.5f;
                        a=Mathf.Max(ERCover(d,.014f),ERCover(sh,.014f));
                        c=new Color32(4,38,44,230);
                        c=ERLayer(c,new Color32(138,244,234,210),ERCover(d,.014f));
                        c=ERLayer(c,Color.Lerp(new Color32(8,72,80,235),new Color32(16,108,116,235),ny),ERCover(d+.075f,.014f));
                        break;
                    }
                    case ERSkin.DemoShowcaseBox:
                    {
                        float d=ERRoundDistance(x,y,.96f,.92f,.30f);
                        float ny=(y+1f)*.5f;
                        a=ERCover(d,.014f);
                        c=new Color32(255,209,102,255);
                        c=ERLayer(c,Color.Lerp(new Color32(11,110,120,255),new Color32(19,158,164,255),ny),ERCover(d+.06f,.014f));
                        break;
                    }
                    case ERSkin.DemoPillWhite:
                    {
                        float d=ERRoundDistance(x,y,.96f,.86f,.74f);
                        a=ERCover(d,.015f);
                        c=new Color32(245,203,134,255);
                        c=ERLayer(c,new Color32(255,252,244,255),ERCover(d+.08f,.015f));
                        break;
                    }
                    case ERSkin.ReceiptPaper:
                    {
                        // Authentic white thermal receipt strip: crisp serrated zig-zag top edge, soft paper shading, warm slot base shadow.
                        float u=(x+1f)*.5f; // 0..1 left to right
                        float v=(y+1f)*.5f; // 0..1 bottom to top
                        const float sidePad=.045f;
                        float dxL=u-sidePad, dxR=(1f-sidePad)-u;
                        float dx=Mathf.Min(dxL,dxR);
                        // 8 crisp zig-zag tear teeth across the top edge (v in 0.92..0.99)
                        float toothU=Mathf.Clamp01((u-sidePad)/(1f-sidePad*2f))*8f;
                        float toothFrac=toothU-Mathf.Floor(toothU);
                        float toothTri=1f-Mathf.Abs(toothFrac*2f-1f);
                        float topEdge=.935f+.055f*toothTri;
                        float dyTop=topEdge-v;
                        float insideX=ERCover(-dx,.006f);
                        float insideY=ERCover(-dyTop,.006f)*ERCover(.004f-v,.006f);
                        float paperA=insideX*insideY;

                        // Subtle drop shadow around paper perimeter so white receipt reads crisply on bright teal sky
                        float shX=Mathf.Clamp01((dx+.032f)/.032f);
                        float shTop=Mathf.Clamp01((dyTop+.012f)/.018f);
                        float shadowA=shX*shTop*ERCover(.004f-v,.006f)*.22f;
                        a=Mathf.Max(paperA,shadowA);

                        // Warm off-white thermal paper vertical shading + subtle side roll bevel + base slot crease shadow
                        Color paperTop=new Color32(255,255,253,255);
                        Color paperMid=new Color32(252,249,242,255);
                        Color paperBot=new Color32(226,216,200,255);
                        Color body=v<.18f?Color.Lerp(paperBot,paperMid,v/.18f):Color.Lerp(paperMid,paperTop,(v-.18f)/.82f);
                        // Slight natural paper curve highlight across center
                        float centerGloss=Mathf.Clamp01(1f-Mathf.Abs(x)*.95f);
                        body=Color.Lerp(body,Color.white,centerGloss*.16f);
                        // Crisp warm-grey paper border along left/right & serrated teeth
                        float edgeDist=Mathf.Min(dx,dyTop);
                        float borderBand=ERCover(Mathf.Abs(edgeDist-.006f)-.005f,.005f)*paperA;
                        body=ERLayer(body,new Color32(204,194,178,255),borderBand*.82f);

                        Color shCol=new Color32(12,56,64,255);
                        c=Color.Lerp(shCol,body,paperA);
                        break;
                    }
                }
                c.a=Mathf.Clamp01(a);pixels[iy*n+ix]=c;
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            bool sliced=kind==ERSkin.DemoCardCream||kind==ERSkin.DemoRibbonRed||kind==ERSkin.DemoBtnTeal||
                kind==ERSkin.DemoBtnPurple||kind==ERSkin.DemoBtnAmber||kind==ERSkin.DemoRegisterGold||
                kind==ERSkin.DemoLcdScreen||kind==ERSkin.DemoBestBox||kind==ERSkin.DemoSaleBox||
                kind==ERSkin.DemoPillWhite||kind==ERSkin.DemoShowcaseBox||kind==ERSkin.DemoGreenCta;
            Vector4 border=kind==ERSkin.ReceiptPaper?new Vector4(0,22,0,34):sliced?new Vector4(68,68,68,68):Vector4.zero;
            var sprite=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,border);
            sprite.name="ER_REF_"+kind;
            erSkinCache[kind]=sprite;return sprite;
        }
        private Image ERSkinImage(RectTransform parent,string id,ERSkin kind,float x0,float y0,float x1,float y1,Color? tint=null)
        {
            var i=ERRound(parent,id,tint??Color.white,x0,y0,x1,y1);
            var sp=ERSkinSprite(kind);
            i.sprite=sp;
            bool hasBorder=sp.border.sqrMagnitude>0f;
            i.type=hasBorder?Image.Type.Sliced:Image.Type.Simple;
            if(hasBorder)
            {
                bool compact=kind==ERSkin.DemoRibbonRed||kind==ERSkin.DemoPillWhite||kind==ERSkin.DemoBtnAmber;
                i.pixelsPerUnitMultiplier=compact?1.45f:1.05f;
            }
            else i.pixelsPerUnitMultiplier=1f;
            i.preserveAspect=false;i.raycastTarget=false;
            return i;
        }
        private Image ERPanelArt(RectTransform parent,string id,string asset,ERSkin fallback,float x0,float y0,float x1,float y1,bool preserve=false)
        {
            if(VisualSlot.Find(asset)!=null)
            {
                var r=Panel(parent,id,Color.white);Stretch(r,x0,y0,x1,y1);
                var img=r.GetComponent<Image>();
                SkinPanel(img,asset,Color.white);
                if(img.type!=Image.Type.Sliced)img.preserveAspect=preserve;
                img.raycastTarget=false;
                VisualSlot.Mark(img,id);
                return img;
            }
            return ERSkinImage(parent,id,fallback,x0,y0,x1,y1);
        }
        private void ERIconButton(RectTransform parent,string id,ERSkin icon,float x0,float x1,Action clicked)
        {
            var square=ERFit(parent,id+"_SQUARE",x0,.10f,x1,.92f,1f);
            var button=ERPanelArt(square,id,"ER_BTN_ICON_SQ_01",ERSkin.CreamButton,0,0,1,1,true);
            button.raycastTarget=true;
            ERSkinImage(button.rectTransform,id+"_GLYPH",icon,.20f,.21f,.80f,.81f);
            var b=button.gameObject.AddComponent<Button>();b.targetGraphic=button;
            b.onClick.AddListener(()=>{if(!erBusy&&!appPaused&&appFocused)clicked();});
        }
        // Rotate each glyph along a gentle arch (used for fallback title & juicy 3D COMBO banners).
        private static void ERArchTitle(TMP_TextInfo info)=>ERArchText(info,.14f,9.0f);
        // Shallower arch for curved ribbons (NEW RECORD!, WATCH OUT!, SOLD OUT!) so outer letters never spill past ribbon rims.
        private static void ERArchRibbon(TMP_TextInfo info)=>ERArchText(info,.065f,4.2f);
        private static void ERArchText(TMP_TextInfo info,float riseRatio,float maxDeg)
        {
            float left=float.PositiveInfinity,right=float.NegativeInfinity;
            for(int i=0;i<info.characterCount;i++)if(info.characterInfo[i].isVisible)
            {left=Mathf.Min(left,info.characterInfo[i].bottomLeft.x);right=Mathf.Max(right,info.characterInfo[i].topRight.x);}
            if(!(right>left))return;
            float half=(right-left)*.5f,mid=(left+right)*.5f,rise=half*riseRatio;
            for(int i=0;i<info.characterCount;i++)
            {
                var ch=info.characterInfo[i];if(!ch.isVisible)continue;
                var vertices=info.meshInfo[ch.materialReferenceIndex].vertices;int v=ch.vertexIndex;
                Vector3 center=(vertices[v]+vertices[v+2])*.5f;float u=Mathf.Clamp((center.x-mid)/half,-1,1);
                var rotation=Quaternion.Euler(0,0,-u*maxDeg);var shift=Vector3.up*(rise*(1-u*u)-rise*.45f);
                for(int j=0;j<4;j++)vertices[v+j]=rotation*(vertices[v+j]-center)+center+shift;
            }
        }
        private RectTransform erSettingsCorner;
        private void ERReferenceTitle()
        {
            // Settings sits neatly in the dedicated top-right safe corner (above the title row),
            // so ENDLESS RUSH centers symmetrically at exact 50% width with full breathing room!
            erSettingsCorner=Panel(erContent,"ER_SETTINGS_CORNER",Color.clear,false);Stretch(erSettingsCorner,0f,.928f,1f,.994f);
            ERIconButton(erSettingsCorner,"ER_SETTINGS",ERSkin.Gear,.848f,.975f,ERShowSettings);

            erReferenceHeader=Panel(erContent,"ER_REFERENCE_HEADER",Color.clear,false);Stretch(erReferenceHeader,0,.858f,1,.946f);
            if(VisualSlot.Find("ER_GAME_TITLE_01")!=null)
            {
                ERArt(erReferenceHeader,"ER_TITLE","ER_GAME_TITLE_01",.060f,.02f,.940f,.98f,true);
                return;
            }
            var t=ERText(erReferenceHeader,"ER_TITLE","ENDLESS RUSH",TypographyPresetId.DisplayTitle,.10f,.14f,.90f,.91f,116f,new Color32(255,237,185,255),new Color32(5,57,58,255));
            t.OnPreRenderText+=ERArchTitle;
            for(int side=0;side<2;side++)for(int i=0;i<2;i++)
            {
                float cx=side==0?.095f:.905f,cy=i==0?.27f:.43f;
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
            bool hasPlaque=VisualSlot.Find("ER_LOBBY_TITLE_PLAQUE_01")!=null;
            var badge=hasPlaque
                ? ERFittedArt(erContent,"ER_LOBBY_TITLE_PLATE","ER_LOBBY_TITLE_PLAQUE_01",.025f,.790f,.975f,.986f)
                : ERSkinImage(erContent,"ER_LOBBY_TITLE_PLATE",ERSkin.TealBadge,.07f,.785f,.93f,.987f);
            // Strictly inside measured deep-teal center (y=26..74% => x=0.25..0.75) of aspect-locked plaque: zero aqua-rim spill on any size.
            var title=ERText(badge.rectTransform,"ER_LOBBY_TITLE","ENDLESS\nRUSH",TypographyPresetId.DisplayTitle,
                hasPlaque?.25f:.14f,hasPlaque?.24f:.12f,hasPlaque?.75f:.86f,hasPlaque?.77f:.92f,118f,
                new Color32(255,244,205,255),new Color32(4,62,62,255));
            title.textWrappingMode=TextWrappingModes.Normal;
            typography.Apply(title,TypographyPresetId.DisplayTitle,
                outlineOverride:new Color32(4,62,62,255),
                colorOverride:new Color32(255,246,208,255),
                maxSizeOverride:118f,
                useOutlineOverride:true,
                useShadowOverride:true,
                shadowOverride:new Color32(2,42,44,210),
                outlineWidthOverride:0.22f,
                faceDilateOverride:0.065f,
                shadowOffsetOverride:new Vector2(0f,-0.46f),
                contentHint:"ENDLESS\nRUSH");
            title.lineSpacing=-12f;
            if(!hasPlaque)
            {
                for(int side=0;side<2;side++)for(int i=0;i<2;i++)
                {
                    float x=side==0?.125f:.875f,y=.32f+i*.13f;
                    var ray=ERSkinImage(badge.rectTransform,"ER_LOBBY_RAY_"+side+"_"+i,ERSkin.Accent,x-.041f,y-.033f,x+.041f,y+.033f);
                    ray.rectTransform.localRotation=Quaternion.Euler(0,0,(side==0?1:-1)*(i==0?18:-30));
                }
            }
            var plaque=ERPanelArt(erContent,"ER_LOBBY_SUB_PLATE","ER_BTN_CREAM_01",ERSkin.CreamPlaque,.20f,.742f,.80f,.800f);
            var sub=ERText(plaque.rectTransform,"ER_LOBBY_SUB","Beat your best!",TypographyPresetId.GameplayLabel,.08f,.12f,.92f,.89f,60f,new Color32(106,38,8,255),Color.clear);
            typography.Apply(sub,TypographyPresetId.GameplayLabel,
                colorOverride:new Color32(106,38,8,255),
                maxSizeOverride:60f,
                useOutlineOverride:false,
                useShadowOverride:false,
                contentHint:"Beat your best!");
        }
        // Approved Option 2 layout:
        // Full-size Settings in top-right safe sky -> Full-size centered ENDLESS RUSH -> Register + Flash Sale -> Bridge Pill -> 3D Square Board.
        // Uses tall-screen bottom headroom smoothly instead of shrinking the title or Settings button!
        private void ERRefreshReferenceLayout()
        {
            if(erRoot==null||erContent==null||erBoard==null||erRegisterRoot==null||erSaleRoot==null)return;
            Vector2 safeSize=erRoot.rect.size;if(safeSize.x<=1||safeSize.y<=1)return;
            var layout=EndlessRushFeel.ReferenceLayout(safeSize.x,safeSize.y);
            if(Mathf.Abs(erReferenceAspect-layout.Aspect)<.00001f)return;
            erReferenceAspect=layout.Aspect;
            erContent.GetComponent<AspectRatioFitter>().aspectRatio=layout.Aspect;

            float aspect=layout.Aspect;
            float extra=Mathf.Max(0f,9f/16f-aspect);
            // Sweet-spot board width (0.992 * 0.970 outer rim = 96.2% screen width -> crisp ~1.9% breathing gap per side!)
            float boardW=0.992f;
            float boardH=boardW*aspect;
            float boardBottom=0.044f+Mathf.Min(0.032f,0.42f*extra);
            float boardTop=boardBottom+boardH;
            float bridgeGap=0.056f+Mathf.Min(0.012f,0.14f*extra);
            float regBottom=boardTop+bridgeGap;
            float hudH=layout.RegisterWidth*aspect/1.5f;
            float hudTop=regBottom+hudH;
            float fbBottom=boardTop+0.005f;
            float fbTop=regBottom-0.005f;

            // Full-size Settings button cleanly in the upper-right sky ABOVE ENDLESS RUSH
            if(erSettingsCorner!=null)
            {
                float cornerH=Mathf.Clamp(.130f*aspect,.060f,.072f);
                Stretch(erSettingsCorner,0f,.994f-cornerH,1f,.994f);
            }
            // Full-size centered ENDLESS RUSH title cleanly below the Settings corner row
            if(erReferenceHeader!=null)
            {
                float titleH=Mathf.Clamp(.184f*aspect,.086f,.102f);
                float titleBot=hudTop+.006f;
                float maxTop=erSettingsCorner!=null?(.994f-Mathf.Clamp(.130f*aspect,.060f,.072f)+.004f):.988f;
                float titleTop=Mathf.Min(maxTop,titleBot+titleH);
                Stretch(erReferenceHeader,0f,titleBot,1f,titleTop);
            }

            float side=(1f-boardW)*.5f;
            Stretch((RectTransform)erBoard.parent,side,boardBottom,1f-side,boardTop);
            // Align Register & Flash Sale symmetrically with the board's outer margins
            Stretch((RectTransform)erRegisterRoot.parent,.016f,regBottom,.016f+layout.RegisterWidth,hudTop);
            Stretch((RectTransform)erSaleRoot.parent,.632f,regBottom-.002f,.976f,hudTop-.006f);
            Stretch(erFeedback.rectTransform,.03f,fbBottom,.97f,fbTop);
            if(erBannerGlow!=null)Stretch(erBannerGlow.rectTransform,.01f,fbBottom-.006f,.99f,fbTop+.006f);
            if(erSaleBannerArt!=null)Stretch(erSaleBannerArt.rectTransform,.05f,fbBottom-.004f,.95f,fbTop+.003f);
            if(erFooterPill!=null)
            {
                float gapMid=(boardTop+regBottom)*.5f;
                float halfH=Mathf.Min(.0185f,(regBottom-boardTop)*.34f);
                Stretch(erFooterPill,.14f,gapMid-halfH,.86f,gapMid+halfH);
            }
            Canvas.ForceUpdateCanvases();
        }
    }
}
