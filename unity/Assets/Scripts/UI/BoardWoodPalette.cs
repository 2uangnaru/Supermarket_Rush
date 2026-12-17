using UnityEngine;

namespace SupermarketRush.Mobile
{
    public enum BoardWoodPalette
    {
        PastelPinkTray = 0,
        PeachCream = 1,
        VelvetCocoa = 2,
        RichChocolate = 3,
        SupermarketLavender = 4,
        FreshMartMint = 5,
        CheckoutSilver = 6,
        HoneyShelf = 7,
        SupermarketBiscuit = 8,
        CreamPinkTray = 9,
        WarmCaramel = 10,
        HoneyWood = 11,
        PeachCaramel = 12
    }

    internal readonly struct BoardWoodColors
    {
        public readonly Color32 TileShadow, TileSurface, TileHighlight, TileCheckerTint, TileEmptyTint, ItemShadow;
        public readonly (Color32 Bottom, Color32 Top) Depth, OuterRim, Bevel, Frame, InnerWall, Backing;

        private BoardWoodColors(uint shadow, uint surface, uint highlight, uint depthBottom, uint depthTop,
            uint rimBottom, uint rimTop, uint bevelBottom, uint bevelTop, uint frameBottom, uint frameTop,
            uint innerBottom, uint innerTop, uint backingBottom, uint backingTop,
            uint checkerTint = 0xFFFFFF, uint emptyTint = 0x9C7453, uint itemShadow = 0x663621)
        {
            TileShadow = Rgb(shadow);
            TileSurface = Rgb(surface);
            TileHighlight = Rgb(highlight);
            TileCheckerTint = Rgb(checkerTint);
            TileEmptyTint = Rgb(emptyTint);
            ItemShadow = Rgb(itemShadow);
            Depth = (Rgb(depthBottom),Rgb(depthTop));
            OuterRim = (Rgb(rimBottom),Rgb(rimTop));
            Bevel = (Rgb(bevelBottom),Rgb(bevelTop));
            Frame = (Rgb(frameBottom),Rgb(frameTop));
            InnerWall = (Rgb(innerBottom),Rgb(innerTop));
            Backing = (Rgb(backingBottom),Rgb(backingTop));
        }

        public static BoardWoodColors For(BoardWoodPalette palette) => palette switch
        {
            // Default (Direction B PastelPinkTray): brand-consistent glossy pastel strawberry-pink frame & blush-cream
            // 2-tone checker tiles harmonized across Shopping List, Booster Shelf, Boosters, Main Map, and Loading Screen.
            BoardWoodPalette.PastelPinkTray => new BoardWoodColors(
                0xDFBAC7, 0xF9E6EC, 0xFFFBFD, 0xB83268, 0xDF5B8E, 0xDC5589, 0xFA96BA,
                0xFFD2E3, 0xFFF7FA, 0xF38CB2, 0xFFC7DC, 0xDC8BA8, 0xC77593, 0xD69FB2, 0xC48B9F,
                checkerTint: 0xF3E7EC, emptyTint: 0xE0CCD4, itemShadow: 0x6E2A48),
            // Pair 1 Peach-Cream: unified warm rose-peach frame & soft apricot-cream 2-tone checker tiles.
            BoardWoodPalette.PeachCream => new BoardWoodColors(
                0xCE9F86, 0xF0D2BD, 0xFFF5ED, 0xA84E3C, 0xCE6E59, 0xC96954, 0xEC9B86,
                0xFAD0BF, 0xFFF2EC, 0xE69982, 0xF8C9B8, 0xC7816A, 0xB26C56, 0xBF816B, 0xAE705B,
                checkerTint: 0xF2E5DC, emptyTint: 0xD8C0B0, itemShadow: 0x7A3E2E),
            // 1A+ Velvet Cocoa: soft rose-peach wood frame with warm milk-cocoa 2-tone checker tiles.
            BoardWoodPalette.VelvetCocoa => new BoardWoodColors(
                0x804A32, 0xB47452, 0xD89B7A, 0x873E2A, 0xB25D44, 0xB6654B, 0xDF967B,
                0xF5C2AA, 0xFFEDE2, 0xDC8B6D, 0xF3B99E, 0x9A5A3E, 0x81472E, 0x824B33, 0x72402A,
                checkerTint: 0xE7DDD6, emptyTint: 0xB09482, itemShadow: 0x522616),
            // 1B Rich Chocolate: deeper cocoa tiles with warm apricot-caramel frame (closest to 8x8 approved demo).
            BoardWoodPalette.RichChocolate => new BoardWoodColors(
                0x5A2C16, 0x87492A, 0xAF6D49, 0x8D3E16, 0xBA5D29, 0xB85F2D, 0xE28E56,
                0xFAD3AA, 0xFFF2E0, 0xE28C52, 0xF7BE88, 0x884726, 0x6F371B, 0x623018, 0x542712,
                checkerTint: 0xE3D9D0, emptyTint: 0x9C7A66, itemShadow: 0x451D0E),
            // Modern Supermarket Tone 1B: glossy pastel-violet & pearl-lavender display shelf harmonized with BG_01.
            BoardWoodPalette.SupermarketLavender => new BoardWoodColors(
                0xB09AD2, 0xE3D7F4, 0xFBF8FF, 0x4F2B91, 0x754AB8, 0x6E45B3, 0x966CD9,
                0xDFCEFC, 0xFAF5FF, 0xA680DE, 0xC9AEF5, 0x8462BE, 0x6E4EA8, 0xA692CC, 0x9580BD,
                checkerTint: 0xE6DCF2, emptyTint: 0xC4B6D9, itemShadow: 0x462869),
            // Modern Supermarket Tone 2: fresh aqua-mint & crisp pearl refrigerated display counter.
            BoardWoodPalette.FreshMartMint => new BoardWoodColors(
                0xB2CDD4, 0xEEF6F8, 0xFFFFFF, 0x1D6F82, 0x2F96A8, 0x2A8A9D, 0x5ECAD6,
                0xBCEFF4, 0xF5FEFF, 0x62CCD6, 0x9BE6EC, 0x4EA9B8, 0x3D91A1, 0xA2C4CC, 0x92B5BE,
                checkerTint: 0xE6F0F2, emptyTint: 0xC4D9DE, itemShadow: 0x224E59),
            // Modern Supermarket Tone 3: sleek metallic silver & porcelain checkout counter tray.
            BoardWoodPalette.CheckoutSilver => new BoardWoodColors(
                0xC2C0C8, 0xF2F0EC, 0xFFFFFF, 0x6D758F, 0x939CB8, 0x8E97B3, 0xC5CDE0,
                0xE6EBF5, 0xFFFFFF, 0xCFD6E6, 0xF5F7FC, 0xA7B0C6, 0x8E98B0, 0xB9B8C2, 0xA9A8B2,
                checkerTint: 0xECEAE6, emptyTint: 0xD0CFD6, itemShadow: 0x3E4354),
            // Wood Option A: glossy butter-cream top frame + orange-wood 3D lip synced 1:1 to BOOSTER_SHELF_WOOD.png
            // with warm toasted-caramel 2-tone checker tiles (~10% contrast).
            BoardWoodPalette.HoneyShelf => new BoardWoodColors(
                0x9E6334, 0xD49960, 0xFFE3B5, 0x9E3E05, 0xD46006, 0xC45508, 0xE8872A,
                0xFCE18D, 0xFFF9DF, 0xF6C85C, 0xFFE594, 0xCC843A, 0xB26A27, 0x9B6336, 0x8B562D,
                checkerTint: 0xE6DDD3, emptyTint: 0xC4B09A),
            // Wood Hybrid: glossy butter-cream top frame + orange-wood 3D lip synced 1:1 to BOOSTER_SHELF_WOOD.png
            // paired with bright warm biscuit-cream tiles & subtle 2-tone checker.
            BoardWoodPalette.SupermarketBiscuit => new BoardWoodColors(
                0xC79B6E, 0xE7CBA7, 0xFFF2DE, 0x9E3E05, 0xD46006, 0xC45508, 0xE8872A,
                0xFCE18D, 0xFFF9DF, 0xF6C85C, 0xFFE594, 0xC98642, 0xB06D2D, 0xBA8C5E, 0xAA7B4E,
                checkerTint: 0xECE5DB, emptyTint: 0xD2C6B8),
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
