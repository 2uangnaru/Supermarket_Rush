using System;

namespace SupermarketRush.Presentation
{
    // Presentation-only tuning. Never calculates points, chooses targets, or modifies a run.
    public readonly struct EndlessComboBeat
    {
        public readonly int Wave, Tier, AccentCount;
        public readonly float Duration, Pitch, PopScale, SparkScale;
        public readonly string Caption;
        public EndlessComboBeat(int wave, int tier, int accents, float duration, float pitch, float pop, float spark)
        {
            Wave=wave;Tier=tier;AccentCount=accents;Duration=duration;Pitch=pitch;PopScale=pop;SparkScale=spark;
            Caption=wave>=2 ? "COMBO x"+wave+"!" : "";
        }
    }
    public readonly struct EndlessReferenceLayout
    {
        public readonly float Aspect,BoardWidth,RegisterWidth,BoardBottom,BoardTop,HudTop,RegisterBottom,FeedbackBottom,FeedbackTop;
        public readonly float HeaderBottom,HeaderTop;
        public EndlessReferenceLayout(float aspect)
        {
            Aspect=aspect;
            // Optical hierarchy matched to approved demo across 9:16, 1080x2340 Punch Hole Left, tall 9:21 phones, and tablets.
            // Keeps Title + HUD + Square Board tightly composed as one visual family; distributes extra tall height cleanly.
            float extra=Math.Max(0,9f/16f-aspect);
            BoardWidth=1.004f+Math.Min(.036f,extra*.50f);
            RegisterWidth=.612f+Math.Min(.030f,extra*.42f);
            BoardBottom=.055f+Math.Min(.082f,.84f*extra);
            BoardTop=BoardBottom+BoardWidth*aspect;
            float hudGap=.0485f+Math.Min(.0215f,.18f*extra);
            RegisterBottom=BoardTop+hudGap;
            HudTop=RegisterBottom+RegisterWidth*aspect/1.5f;
            float headerHeight=Math.Min(.108f,Math.Max(.084f,.178f*aspect));
            HeaderBottom=Math.Min(1f-headerHeight-.004f,HudTop+.004f);
            HeaderTop=Math.Min(.996f,HeaderBottom+headerHeight);
            FeedbackBottom=BoardTop+.005f;
            FeedbackTop=Math.Min(RegisterBottom-.004f,FeedbackBottom+.155f*aspect);
        }
    }
    public static class EndlessRushFeel
    {
        public const float ProductVisualFactor=1.10f;
        public static EndlessReferenceLayout ReferenceLayout(float safeWidth,float safeHeight)
        {
            if(safeWidth<=0||safeHeight<=0)throw new ArgumentOutOfRangeException(nameof(safeWidth));
            return new EndlessReferenceLayout(Math.Min(9f/16f,safeWidth/safeHeight));
        }
        public const float SwapSeconds=.125f, InvalidSeconds=.16f, StampSeconds=.28f;
        public const float SaleChargeFlight=.25f, SaleBurstSeconds=.18f, SaleDropSeconds=.38f, SaleLandingStagger=.022f;
        public const float BannerSeconds=.68f, ScoreGainSeconds=.58f, RecordPulseSeconds=.55f;
        public const int MaxChargeSegments=8, MaxPooledVfx=96;
        public static float Clamp01(float x)=>Math.Max(0,Math.Min(1,x));
        public static float EaseOut(float x){float p=Clamp01(x);return 1-(1-p)*(1-p)*(1-p);}
        public static float Beat(float x)=> (float)Math.Sin(Math.PI*Clamp01(x));
        public static EndlessComboBeat Combo(int wave)
        {
            if(wave<0)throw new ArgumentOutOfRangeException(nameof(wave));
            // Display actual wave (even x12), cap visual intensity to prevent noise/performance spikes.
            int tier=Math.Max(1,Math.Min(5,wave));
            return new EndlessComboBeat(wave,tier,2+tier*2,.16f+.015f*tier,
                .94f+.10f*tier,1.04f+.045f*tier,1.0f+.105f*tier);
        }
        public static float ScoreDuration(long positiveDelta)
            =>positiveDelta<=0?0:Math.Min(.38f,.18f+(float)Math.Log10(1d+positiveDelta)*.035f);
        // Interpolate the displayed integer only. The caller owns the authoritative score.
        public static int ScoreAt(int from,int to,float progress)
        {
            if(progress>=1)return to;
            if(progress<=0)return from;
            double value=from+((double)to-from)*EaseOut(progress);
            return (int)Math.Max(int.MinValue,Math.Min(int.MaxValue,Math.Floor(value)));
        }
        public static float RecordRatio(int score,int bestAtStart)
            =>bestAtStart<=0?(score>0?1f:0f):Clamp01((float)score/bestAtStart);
        public static bool NewRecord(int previous,int score,int bestAtStart)
            =>score>0 && previous<=bestAtStart && score>bestAtStart;
        public static int SegmentCount(int threshold)
            =>Math.Max(1,Math.Min(MaxChargeSegments,threshold));
        public static float SegmentFill(int charge,int threshold,int segment)
        {
            int count=SegmentCount(threshold);
            if(segment<0||segment>=count)throw new ArgumentOutOfRangeException(nameof(segment));
            return Clamp01(Clamp01((float)charge/Math.Max(1,threshold))*count-segment);
        }
        public static float RaidSeconds(int actualTaken)
            =>actualTaken<=0?0:.21f+.105f*Math.Min(4,actualTaken);
        public static float RaidGrabAt(int ordinal,int actualTaken)
        {
            if(actualTaken<1||actualTaken>4||ordinal<0||ordinal>=actualTaken)
                throw new ArgumentOutOfRangeException(nameof(ordinal));
            return .09f+ordinal*.105f;
        }
        // Per-column refill lands bottom first. Rank is supplied by the presenter, not generated here.
        public static float SaleLandingDelay(int rank)=>Math.Min(.12f,Math.Max(0,rank)*SaleLandingStagger);
        public static float StampDelay(int row,int firstRow)=>Math.Min(.10f,Math.Max(0,row-firstRow)*.018f);
    }
}
