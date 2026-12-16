using System;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    /// <summary>
    /// Normalized Gameplay HUD layout contract shared by runtime UI and layout regression checks.
    /// Computes both container bounds and actual aspect-fitted rendered sprite bounds so QA checks
    /// verify real rendered dimensions and zero visual overlap across all mobile/tablet resolutions.
    /// </summary>
    public static class GameplayHudLayout
    {
        public readonly struct AnchorBox
        {
            public readonly float X0, Y0, X1, Y1;
            public AnchorBox(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
            public float CenterX => (X0 + X1) * 0.5f;
        }

        // Native sprite aspect ratios (width / height) measured from Resources/Visuals PNGs
        public const float BadgeEasyAspect = 405f / 193f;
        public const float BadgeNormalAspect = 408f / 194f;
        public const float BadgeHardAspect = 477f / 204f;
        public const float BadgeSuperHardAspect = 418f / 223f;
        public const float SettingsAspect = 213f / 210f;
        public const float ShoppingListAspect = 577f / 315f;
        public const float SaleTagAspect = 316f / 447f;
        public const float AvatarAspect = 1.0f;
        public const float VsBadgeAspect = 240f / 220f;
        public const float CountdownAspect = 430f / 195f;
        public const float BoosterClusterAspect = 3.25f;
        public const float BoosterShelfAspect = 952f / 176f;
        public const float BoosterIconAspect = 297f / 268f;

        // Header-relative anchors (all primary focal elements centered strictly on x = 0.50)
        public static readonly AnchorBox SettingsBox = new AnchorBox(0.880f, 0.822f, 0.988f, 0.982f);
        public static readonly AnchorBox ShoppingListBox = new AnchorBox(0.175f, 0.295f, 0.825f, 0.775f);
        public static readonly AnchorBox SaleTagBox = new AnchorBox(0.812f, 0.305f, 0.996f, 0.805f);
        public static readonly AnchorBox VersusRowBox = new AnchorBox(0.010f, 0.095f, 0.990f, 0.295f);
        public static readonly AnchorBox RivalCountdownBox = new AnchorBox(0.680f, -0.055f, 0.985f, 0.118f);
        public static readonly AnchorBox TutorialSplitBox = new AnchorBox(0.015f, -0.048f, 0.665f, 0.108f);
        public static readonly AnchorBox TutorialFullBox = new AnchorBox(0.060f, -0.048f, 0.940f, 0.108f);

        // Footer-relative unified booster cluster anchor (shelf + shadows + 3 boosters move as ONE unit)
        public static readonly AnchorBox BoosterClusterBox = new AnchorBox(0.065f, 0.030f, 0.935f, 0.960f);

        public static AnchorBox LevelBadgeBox(LevelDifficultyClass diff)
        {
            // Normalized container bounds so all 4 difficulty sprites render at consistent visual width (~135-145px on 390x844)
            switch (diff)
            {
                case LevelDifficultyClass.Hard:
                    return new AnchorBox(0.305f, 0.755f, 0.695f, 1.000f);
                case LevelDifficultyClass.SuperHard:
                    return new AnchorBox(0.302f, 0.740f, 0.698f, 1.012f);
                default:
                    return new AnchorBox(0.310f, 0.755f, 0.690f, 1.000f);
            }
        }

        public static float LevelBadgeAspect(LevelDifficultyClass diff)
        {
            switch (diff)
            {
                case LevelDifficultyClass.Easy: return BadgeEasyAspect;
                case LevelDifficultyClass.Hard: return BadgeHardAspect;
                case LevelDifficultyClass.SuperHard: return BadgeSuperHardAspect;
                default: return BadgeNormalAspect;
            }
        }

        public static AnchorBox LevelBadgeTextBounds(LevelDifficultyClass diff)
        {
            // Hard & Super Hard have flames on the left/right edges; keep text strictly inside the central pill.
            bool hasFlames = diff == LevelDifficultyClass.Hard || diff == LevelDifficultyClass.SuperHard;
            return hasFlames
                ? new AnchorBox(0.24f, 0.17f, 0.76f, 0.78f)
                : new AnchorBox(0.13f, 0.17f, 0.87f, 0.79f);
        }

        public static LayoutRect ResolveAnchor(LayoutRect parent, AnchorBox box)
        {
            double x = parent.X + parent.W * box.X0;
            double y = parent.Y + parent.H * box.Y0;
            double w = parent.W * (box.X1 - box.X0);
            double h = parent.H * (box.Y1 - box.Y0);
            return new LayoutRect(x, y, w, h);
        }

        public static LayoutRect FitAspect(LayoutRect container, float aspect)
        {
            if (container.W <= 0 || container.H <= 0 || aspect <= 0) return container;
            double targetW = Math.Min(container.W, container.H * aspect);
            double targetH = targetW / aspect;
            double x = container.X + (container.W - targetW) * 0.5;
            double y = container.Y + (container.H - targetH) * 0.5;
            return new LayoutRect(x, y, targetW, targetH);
        }

        public static bool Overlaps(LayoutRect a, LayoutRect b, double tolerance = 0.0)
        {
            return a.X + tolerance < b.X + b.W &&
                   b.X + tolerance < a.X + a.W &&
                   a.Y + tolerance < b.Y + b.H &&
                   b.Y + tolerance < a.Y + a.H;
        }
    }
}
