using System;

namespace SupermarketRush.Presentation
{
    // First-launch intro (ĐỀ XUẤT 24/12/2026): when it plays, and the geometry and timing of the SALE sign that turns the last
    // video frame into Level 1. Pure numbers, shared by the runtime and the checks. Nothing here touches the game rules.
    public static class IntroPlan
    {
        public const string Video="INTRO_VIDEO_01", Sign="INTRO_SIGN_01", Skip="INTRO_SKIP_01", Transition="ANIM_INTRO_SIGN";
        public const string Poster="INTRO_POSTER_01", Grade="IntroGrade";
        public const string Sound="SFX_INTRO_SIGN", SeenKey="rush.intro.seen.v1";

        // Video 720x1280. In its last frame the red sign spans the full width, between these heights (from the top).
        public const float VideoAspect=720f/1280f, SignTop=.224f, SignBottom=.612f, SignCenter=535f/1280f;
        // INTRO_SIGN_01 repeats that frame at the same width, with the red extended above and below. Its middle is SignCenter.
        public const float SignHeightPerWidth=1800f/720f;
        // The sign parts in the empty gap between A and L (SA | LE), so no letter is cut.
        public const float GapLeft=384f/720f, GapRight=400f/720f, Split=392f/720f;

        // One continuous camera move: the video's push-in simply carries on. Cover ends exactly when the halves start to part.
        // PushRate is measured on the last half second of the video (relative growth of the word SALE per second).
        public const float Cover=.36f, Drop=.24f, Open=.62f, ReducedFade=.25f;
        public const float PushRate=.36f, PushGain=.30f;
        // Level 1 is switched on during the still shot before the push-in, so nothing is built while the sign moves.
        public const float WarmUp=2.4f;
        // A video that is not ready, or stops moving, never blocks the game.
        public const float PrepareTimeout=4f, StallTimeout=2.5f;
        // Loading leads into the film: bar and characters fade, then the background dissolves into the first picture while the
        // camera glides in. The film starts to move near the end of the dissolve and its sound rises from silence.
        public const float LoadingFill=1.2f, Dissolve=1.0f, DissolvePlay=.70f, ArrivalEnd=2.5f;
        private const float FrontFade=.40f, BackFrom=.22f, ArrivalMove=2.2f, ArrivalScale=.07f, SoundRise=1.1f;
        public static float LoadingFront(float seconds)=>1-Smooth(seconds/FrontFade);
        public static float LoadingBack(float seconds)=>1-Smooth((seconds-BackFrom)/(Dissolve-BackFrom));
        public static float ArrivalZoom(float seconds){float r=1-Clamp(seconds/ArrivalMove);return 1+ArrivalScale*r*r*r;}
        public static float ArrivalSound(float film)=>Smooth(film/SoundRise);
        private static float Smooth(float v){v=Clamp(v);return v*v*(3-2*v);}
        // Colours of the video and the sign, measured against the main screen and the board.
        public const float GradeGamma=.80f, GradeRed=1.03f, GradeGreen=1.04f, GradeBlue=1.18f, GradeSaturation=1.22f;
        // Skip is a small label that fades in halfway and is gone again before the last push-in reaches the SALE sign.
        public const float SkipFrom=.5f, SkipFade=.6f, SkipGone=.4f, SkipAlpha=.95f;

        // Only a brand new player sees it: never someone with progress in any save slot, and never twice.
        public static bool ShouldPlay(bool seen,int bestCleared,bool replayRequested)
            =>replayRequested||(!seen&&bestCleared<=0);

        // Opacity of Skip; it can only be tapped while this is above zero. "watched" also counts time a slow device lost.
        public static float SkipOpacity(float watched,float remaining,float length)
            =>SkipAlpha*Math.Min(Clamp((watched-length*SkipFrom)/SkipFade),Clamp((remaining-SkipGone)/SkipFade));

        // Width of the video when it covers the whole screen.
        public static float CoverWidth(float width,float height)=>Math.Max(width,height*VideoAspect);

        // Camera push-in, continued from the video's own speed and gently accelerating. It never stops or turns back.
        public static float Zoom(float seconds)
        {
            float t=seconds<0?0:seconds;
            return (float)Math.Exp(PushRate*t+PushGain*t*t);
        }

        // Sign over the video, seconds after the last frame: visible band (from the top), centre of the picture and its width.
        // The red spreads past the screen edges at speed instead of slowing down on them.
        public static (float Top,float Bottom,float Center,float Width) SignAt(float width,float height,float seconds)
        {
            float g=Clamp(seconds/Cover),e=g*g*(1.6f-.6f*g),zoom=Zoom(seconds);
            float videoHeight=CoverWidth(width,height)/VideoAspect,videoTop=(height-videoHeight)*.5f;
            float s=Clamp(seconds/(Cover+Open)),settle=s*s*(3-2*s);
            float center=Lerp(videoTop+SignCenter*videoHeight,height*.5f,settle);
            float above=(SignCenter-SignTop)*videoHeight*zoom,below=(SignBottom-SignCenter)*videoHeight*zoom;
            return (Lerp(Math.Max(0,center-above),0,e),Lerp(Math.Min(height,center+below),height,e),center,CoverWidth(width,height)*zoom);
        }
        // After Skip there is no push-in to continue: the sign drops in at screen width, then the same move takes over.
        public static (float Top,float Bottom,float Center,float Width) SkipSignAt(float width,float height,float seconds)
            =>(0,height,height*.5f,width*Zoom(seconds));

        // Level 1 comes the last step towards the player while the sign parts.
        public static float Arrive(float open){float a=1-Clamp(open);return 1-.06f*a*a*a;}

        // The two halves slide apart like the shop's automatic doors. The picture itself is never scaled or bent.
        // Returns the left and right edge of the opening, as fractions of the screen width, for a sign of the given picture width.
        public static (float Left,float Right) Opening(float open,float pictureWidth,float width)
        {
            float o=1-(float)Math.Pow(1-Clamp(open),1.4),e=o*o*(3-2*o),cut=.5f+(Split-.5f)*pictureWidth/width;
            return (cut*(1-e),Lerp(cut,1,e));
        }
        // Falling sign for Skip: 1 = above the screen, 0 = in place.
        public static float DropOffset(float drop){float d=1-Clamp(drop);return d*d*d;}

        private static float Clamp(float v)=>v<0?0:v>1?1:v;
        private static float Lerp(float a,float b,float t)=>a+(b-a)*t;
    }
}
