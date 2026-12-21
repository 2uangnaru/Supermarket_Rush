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
        public const float BadgeAspect = 980f / 352f;
        public const double BadgeInkWidth = 0.975;
        public const double BadgeInkHeight = 0.956;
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

        // Header-relative anchors (balanced vertical rhythm: Level Badge -> Shopping List + FLASH SALE -> Avatars + sleek VS -> Rival Countdown)
        public static readonly AnchorBox SettingsBox = new AnchorBox(0.880f, 0.840f, 0.988f, 0.992f);
        // Base Shopping List span alongside FLASH SALE (Display Level 4+); paired dynamically via ComputeSaleRowPair to stay tight across all ratios.
        public static readonly AnchorBox ShoppingListBox = new AnchorBox(0.056f, 0.362f, 0.750f, 0.786f);
        // Centered Shopping List span when FLASH SALE tag is hidden (Display Level 1-3).
        public static readonly AnchorBox ShoppingListCenteredBox = new AnchorBox(0.153f, 0.362f, 0.847f, 0.786f);
        public static readonly AnchorBox SaleTagBox = new AnchorBox(0.758f, 0.376f, 0.946f, 0.840f);
        public static readonly AnchorBox VersusRowBox = new AnchorBox(0.012f, 0.044f, 0.988f, 0.310f);
        // Sleek VS badge inside VersusRowBox so it leaves generous breathing room above the Rival Countdown capsule.
        public static readonly AnchorBox VsBadgeBox = new AnchorBox(0.428f, 0.175f, 0.572f, 0.845f);
        // Wide airy S2 Pastel-Pink + Pearl-White capsule centered under VS on axis x = 0.50 (40% width = generous padding for 2 MOVES).
        public static readonly AnchorBox RivalCountdownBox = new AnchorBox(0.300f, -0.044f, 0.700f, 0.082f);
        public static readonly AnchorBox TutorialSplitBox = new AnchorBox(0.012f, -0.064f, 0.285f, 0.024f);
        public static readonly AnchorBox TutorialFullBox = new AnchorBox(0.045f, -0.064f, 0.955f, 0.024f);

        // Footer-relative counter shelf and unified booster cluster anchors (height-locked to cream countertop of Option 1 elevated counter)
        public static readonly AnchorBox BoosterShelfBox = new AnchorBox(0.015f, -0.060f, 0.985f, 0.840f);
        public static readonly AnchorBox BoosterClusterBox = new AnchorBox(0.040f, 0.420f, 0.960f, 1.000f);

        public static AnchorBox LevelBadgeBox(LevelDifficultyClass diff)
        {
            // Same A2 capsule and center axis across the four measured classes.
            return new AnchorBox(0.235f, 0.778f, 0.765f, 0.996f);
        }

        /// <summary>
        /// Computes tight, symmetrically centered horizontal anchors for the Shopping List + FLASH SALE pair
        /// so they never drift apart on shorter headers (6x5 boards, 16:9 phones, or 3:4 tablets).
        /// </summary>
        public static void ComputeSaleRowPair(double headerW, double headerH, out AnchorBox shopPair, out AnchorBox salePair)
        {
            if (headerW <= 1.0 || headerH <= 1.0)
            {
                shopPair = ShoppingListBox;
                salePair = SaleTagBox;
                return;
            }
            var headerRect = new LayoutRect(0, 0, headerW, headerH);
            var shFit = FitAspect(ResolveAnchor(headerRect, ShoppingListBox), ShoppingListAspect);
            var saFit = FitAspect(ResolveAnchor(headerRect, SaleTagBox), SaleTagAspect);
            double shW = shFit.W / headerW;
            double saW = saFit.W / headerW;
            double gapX = 0.018;
            double totalW = shW + gapX + saW;
            const double maxW = 0.940;
            if (totalW > maxW)
            {
                gapX = Math.Max(0.010, maxW - shW - saW);
                totalW = shW + gapX + saW;
            }
            double startX = Math.Max(0.030, (1.0 - totalW) * 0.5 + 0.004);
            double shopX1 = startX + shW;
            double saleX0 = shopX1 + gapX;
            double saleX1 = saleX0 + saW;
            shopPair = new AnchorBox((float)startX, ShoppingListBox.Y0, (float)shopX1, ShoppingListBox.Y1);
            salePair = new AnchorBox((float)saleX0, SaleTagBox.Y0, (float)saleX1, SaleTagBox.Y1);
        }

        public static float LevelBadgeAspect(LevelDifficultyClass diff) => BadgeAspect;

        public static AnchorBox LevelBadgeTextBounds(LevelDifficultyClass diff)
        {
            // The cream face is slightly above the full sprite center. Hard and Super Hard
            // reserve the left part of that face for the baked flame or crown.
            bool hasIcon = diff == LevelDifficultyClass.Hard || diff == LevelDifficultyClass.SuperHard;
            return hasIcon
                ? new AnchorBox(0.32f, 0.23f, 0.90f, 0.80f)
                : new AnchorBox(0.12f, 0.23f, 0.88f, 0.80f);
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
