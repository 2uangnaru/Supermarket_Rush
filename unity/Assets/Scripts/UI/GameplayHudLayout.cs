using System;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    /// <summary>
    /// Normalized Gameplay HUD layout contract shared by runtime UI, Editor checks, and automated CI.
    /// Computes both container bounds and actual aspect-fitted rendered sprite bounds (with ink margins)
    /// so every resolution (320x568..1080x2400 + Tablet + Notch) guarantees readability and zero overlap.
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
        // Native aspect of the widened sleek Shopping List panel (840x315 = 2.667) matching the approved demo proportions
        public const float ShoppingListAspect = 840f / 315f;
        public const float SaleTagAspect = 316f / 447f;
        public const float AvatarAspect = 1.0f;
        public const float VsBadgeAspect = 240f / 220f;
        public const float CountdownAspect = 640f / 176f;
        public const float BoosterClusterAspect = 3.55f;
        public const float BoosterShelfAspect = 1024f / 400f;
        public const float BoosterIconAspect = 297f / 268f;

        // Header-relative anchors (Round 2 polish: strictly inside Safe Area top Y1 <= 0.996; centered on x = 0.50)
        public static readonly AnchorBox SettingsBox = new AnchorBox(0.880f, 0.828f, 0.988f, 0.986f);
        // Demo wide Shopping List span alongside FLASH SALE (Display Level 4+): aligns flush with Board left edge to beside FLASH SALE.
        public static readonly AnchorBox ShoppingListBox = new AnchorBox(0.048f, 0.315f, 0.785f, 0.775f);
        // Centered Shopping List span when FLASH SALE tag is hidden (Display Level 1-3).
        public static readonly AnchorBox ShoppingListCenteredBox = new AnchorBox(0.132f, 0.315f, 0.868f, 0.775f);
        public static readonly AnchorBox SaleTagBox = new AnchorBox(0.798f, 0.310f, 0.988f, 0.805f);
        public static readonly AnchorBox VersusRowBox = new AnchorBox(0.012f, 0.068f, 0.988f, 0.358f);
        // Wide airy S2 Pastel-Pink + Pearl-White capsule under VS on center axis x = 0.50 (40% width = generous padding for 2 MOVES).
        public static readonly AnchorBox RivalCountdownBox = new AnchorBox(0.300f, -0.036f, 0.700f, 0.104f);
        public static readonly AnchorBox TutorialSplitBox = new AnchorBox(0.012f, -0.058f, 0.285f, 0.040f);
        public static readonly AnchorBox TutorialFullBox = new AnchorBox(0.045f, -0.058f, 0.955f, 0.040f);

        // Footer-relative unified booster cluster anchor (height-locked to cream countertop of Option 1 elevated counter)
        public static readonly AnchorBox BoosterClusterBox = new AnchorBox(0.040f, 0.420f, 0.960f, 1.000f);

        public static AnchorBox LevelBadgeBox(LevelDifficultyClass diff)
        {
            // All 4 badges stay strictly inside Safe Area (Y1 <= 0.996) and clear of Shopping List (Y0 >= 0.742)
            switch (diff)
            {
                case LevelDifficultyClass.Hard:
                    return new AnchorBox(0.285f, 0.748f, 0.715f, 0.996f);
                case LevelDifficultyClass.SuperHard:
                    return new AnchorBox(0.290f, 0.740f, 0.710f, 0.996f);
                default:
                    return new AnchorBox(0.295f, 0.748f, 0.705f, 0.996f);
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
            // Keep LEVEL N strictly inside the central pill, clear of side flames on Hard & Super Hard.
            bool hasFlames = diff == LevelDifficultyClass.Hard || diff == LevelDifficultyClass.SuperHard;
            return hasFlames
                ? new AnchorBox(0.235f, 0.16f, 0.765f, 0.79f)
                : new AnchorBox(0.125f, 0.16f, 0.875f, 0.80f);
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

        /// <summary>
        /// Shrinks a fitted sprite rect to its actual non-transparent ink bounds (e.g. inkW=0.925, inkH=0.879).
        /// </summary>
        public static LayoutRect InkBounds(LayoutRect fitted, double inkFillW, double inkFillH)
        {
            double w = fitted.W * inkFillW;
            double h = fitted.H * inkFillH;
            return new LayoutRect(fitted.X + (fitted.W - w) * 0.5, fitted.Y + (fitted.H - h) * 0.5, w, h);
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
