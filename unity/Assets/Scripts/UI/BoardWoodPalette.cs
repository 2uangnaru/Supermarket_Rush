using UnityEngine;

namespace SupermarketRush.Mobile
{
    public enum BoardWoodPalette
    {
        HoneyShelf = 0,
        SupermarketBiscuit = 1,
        CreamPinkTray = 2,
        WarmCaramel = 3,
        HoneyWood = 4,
        PeachCaramel = 5
    }

    internal readonly struct BoardWoodColors
    {
        public readonly Color32 TileShadow, TileSurface, TileHighlight, TileCheckerTint, TileEmptyTint;
        public readonly (Color32 Bottom, Color32 Top) Depth, OuterRim, Bevel, Frame, InnerWall, Backing;

        private BoardWoodColors(uint shadow, uint surface, uint highlight, uint depthBottom, uint depthTop,
            uint rimBottom, uint rimTop, uint bevelBottom, uint bevelTop, uint frameBottom, uint frameTop,
            uint innerBottom, uint innerTop, uint backingBottom, uint backingTop,
            uint checkerTint = 0xFFFFFF, uint emptyTint = 0x9C7453)
        {
            TileShadow = Rgb(shadow);
            TileSurface = Rgb(surface);
            TileHighlight = Rgb(highlight);
            TileCheckerTint = Rgb(checkerTint);
            TileEmptyTint = Rgb(emptyTint);
            Depth = (Rgb(depthBottom),Rgb(depthTop));
            OuterRim = (Rgb(rimBottom),Rgb(rimTop));
            Bevel = (Rgb(bevelBottom),Rgb(bevelTop));
            Frame = (Rgb(frameBottom),Rgb(frameTop));
            InnerWall = (Rgb(innerBottom),Rgb(innerTop));
            Backing = (Rgb(backingBottom),Rgb(backingTop));
        }

        public static BoardWoodColors For(BoardWoodPalette palette) => palette switch
        {
            // Hybrid default: glossy honey-wood & butter-cream frame synced to BOOSTER_SHELF_WOOD
            // paired with bright warm biscuit-cream tiles & subtle 2-tone checker for clean item/RedZone/SOLD OUT contrast.
            BoardWoodPalette.SupermarketBiscuit => new BoardWoodColors(
                0xC79B6E, 0xE7CBA7, 0xFFF2DE, 0xA8490E, 0xD46818, 0xC6621C, 0xEE9B44,
                0xF3BF6A, 0xFFF1BE, 0xDC8532, 0xF5BA62, 0xB86D36, 0x9E5929, 0xBA8C5E, 0xAA7B4E,
                checkerTint: 0xECE5DB, emptyTint: 0xD2C6B8),
            // Default (Option A): glossy honey-wood & butter-cream frame synced to BOOSTER_SHELF_WOOD
            // with warm toasted-caramel 2-tone checker tiles (~10% contrast) for cohesive supermarket wood finish.
            BoardWoodPalette.HoneyShelf => new BoardWoodColors(
                0x9E6334, 0xD49960, 0xFFE3B5, 0xA8490E, 0xD46818, 0xC6621C, 0xEE9B44,
                0xF3BF6A, 0xFFF1BE, 0xDC8532, 0xF5BA62, 0xAA5E29, 0x914C1E, 0x9B6336, 0x8B562D,
                checkerTint: 0xE6DDD3, emptyTint: 0xC4B09A),
            // Option B: glossy rose-pink & cream frame synced to SHOPPING_LIST_PANEL with bright cream-latte checker tiles.
            BoardWoodPalette.CreamPinkTray => new BoardWoodColors(
                0xD0B394, 0xF2E2CC, 0xFFFBF3, 0xAD2155, 0xD93A74, 0xCE346C, 0xF46E9D,
                0xF78CB2, 0xFFD9E6, 0xEE5C8E, 0xFB8EB4, 0xE6C9B0, 0xD4B396, 0xCDB299, 0xBFA288,
                checkerTint: 0xEEE8E0, emptyTint: 0xD8CFC4),
            BoardWoodPalette.HoneyWood => new BoardWoodColors(
                0x945B35, 0xCF9150, 0xFFDAA5, 0xAB693A, 0xCF8F52, 0xC48347, 0xEAB476,
                0xD29658, 0xFFE4B7, 0xCF8F52, 0xE7AA6E, 0xB77643, 0xA46638, 0xA36A3B, 0x945934),
            BoardWoodPalette.PeachCaramel => new BoardWoodColors(
                0x94573B, 0xC98765, 0xFBD1AB, 0xA36342, 0xCC8E67, 0xBE7F58, 0xE5AD86,
                0xCF9168, 0xFFE0C0, 0xCB8A61, 0xE0A883, 0xAC704D, 0x9D6044, 0x9D6147, 0x8E5438),
            _ => new BoardWoodColors(
                0x875033, 0xBD804B, 0xF4C596, 0x9F6037, 0xBD8050, 0xB77648, 0xE0A66E,
                0xCC8B54, 0xFFDCAC, 0xC0824E, 0xD99760, 0xA76840, 0x9B5A32, 0x995C36, 0x87502F)
        };

        private static Color32 Rgb(uint hex) =>
            new Color32((byte)(hex >> 16),(byte)(hex >> 8),(byte)hex,255);
    }
}
