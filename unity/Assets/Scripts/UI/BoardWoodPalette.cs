using UnityEngine;

namespace SupermarketRush.Mobile
{
    public enum BoardWoodPalette { WarmCaramel, HoneyWood, PeachCaramel }

    internal readonly struct BoardWoodColors
    {
        public readonly Color32 TileShadow, TileSurface, TileHighlight;
        public readonly (Color32 Bottom, Color32 Top) Depth, OuterRim, Bevel, Frame, InnerWall, Backing;

        private BoardWoodColors(uint shadow, uint surface, uint highlight, uint depthBottom, uint depthTop,
            uint rimBottom, uint rimTop, uint bevelBottom, uint bevelTop, uint frameBottom, uint frameTop,
            uint innerBottom, uint innerTop, uint backingBottom, uint backingTop)
        {
            TileShadow = Rgb(shadow);
            TileSurface = Rgb(surface);
            TileHighlight = Rgb(highlight);
            Depth = (Rgb(depthBottom),Rgb(depthTop));
            OuterRim = (Rgb(rimBottom),Rgb(rimTop));
            Bevel = (Rgb(bevelBottom),Rgb(bevelTop));
            Frame = (Rgb(frameBottom),Rgb(frameTop));
            InnerWall = (Rgb(innerBottom),Rgb(innerTop));
            Backing = (Rgb(backingBottom),Rgb(backingTop));
        }

        public static BoardWoodColors For(BoardWoodPalette palette) => palette switch
        {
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
