using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        [SerializeField] private BoardLook boardLook = new BoardLook();
        private BoardProjection boardProjection;
        private BoardTrayGraphic trayFrame, trayBacking;
        private BoardZoneGraphic redZone;
        private RectTransform stampFlightLayer;
        private Material boardWoodMaterial;
        private readonly List<BoardTileWarp> tileWarps = new List<BoardTileWarp>();
        private readonly List<BoardItemShadow> itemShadows = new List<BoardItemShadow>();
        private readonly HashSet<int> activeThreatCells = new HashSet<int>();
        private bool activeThreatImminent;
        private bool boardLookDirty;
        private float StampTrayTop => (float)(boardProjection.Project(0, boardProjection.Height).Y +
            boardProjection.Rim + boardProjection.Padding);

        private void OnValidate() => boardLookDirty = true;

        private T BoardLayer<T>(string id) where T : Graphic
        {
            var rect = Panel(board,id,Color.clear,false);
            Stretch(rect,0,0,1,1);
            rect.gameObject.AddComponent<CanvasRenderer>();
            var layer = rect.gameObject.AddComponent<T>();
            layer.raycastTarget = false;
            VisualSlot.Mark(layer,id);
            return layer;
        }

        private void ProjectBoard()
        {
            if (level == null || board.rect.width <= 0 || board.rect.height <= 0) return;
            boardLookDirty = false;
            boardProjection = new BoardProjection(board.rect.width, board.rect.height,
                level.rows, level.columns, boardLook.topWidthRatio, boardLook.perspectiveStrength,
                boardLook.frameThickness, boardLook.padding, boardLook.cellGap);
            var wood = BoardWoodColors.For(boardLook.woodPalette);
            trayFrame.SetProjection(boardProjection,true,wood);
            trayBacking.SetProjection(boardProjection,false,wood);
            ApplyBoardWood(wood);
            redZone.SetProjection(boardProjection,boardLook);
            float stampTrayTop = StampTrayTop;

            for (int i = 0; i < tileImages.Count; i++)
            {
                var rect = tileImages[i].rectTransform;
                var b = boardProjection.Bounds(i);
                Vector2 center = Project(b.X + b.W * .5,b.Y + b.H * .5);
                Vector2 bl = Project(b.X,b.Y) - center, tl = Project(b.X,b.Y + b.H) - center;
                Vector2 tr = Project(b.X + b.W,b.Y + b.H) - center, br = Project(b.X + b.W,b.Y) - center;
                Vector2 extents = Vector2.Max(Vector2.Max(Abs(bl),Abs(tl)),Vector2.Max(Abs(tr),Abs(br)));
                Vector2 bounds = extents * 2;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
                rect.anchoredPosition = center;
                rect.sizeDelta = bounds;
                tileWarps[i].SetCorners(bl/bounds,tl/bounds,tr/bounds,br/bounds);
                float side = Mathf.Min(tr.x - tl.x,tl.y - bl.y);
                itemVisuals[i].sizeDelta = Vector2.one * side;
                Color sh = wood.ItemShadow;
                itemShadows[i].color = new Color(sh.r, sh.g, sh.b, boardLook.itemShadowStrength);
                soldOutStamps[i]?.UpdateProjection(tileWarps[i],boardLook,side,stampTrayTop);
            }
            foreach(var wave in stampWaves)wave.RefreshTravelDistance();
            redZone.transform.SetAsLastSibling();
            stampFlightLayer.SetAsLastSibling();
        }

        private void ApplyBoardWood(BoardWoodColors wood)
        {
            if (boardWoodMaterial == null)
            {
                var shader = Resources.Load<Shader>("BoardWood");
                if (shader == null || !shader.isSupported) return;
                boardWoodMaterial = new Material(shader) { name = "Board Wood" };
            }
            boardWoodMaterial.SetVector("_WoodShadow",(Color)wood.TileShadow);
            boardWoodMaterial.SetVector("_WoodSurface",(Color)wood.TileSurface);
            boardWoodMaterial.SetVector("_WoodHighlight",(Color)wood.TileHighlight);
            for (int i = 0; i < tileFaces.Count; i++)
            {
                var tile = tileFaces[i];
                if (tile.material != boardWoodMaterial) tile.material = boardWoodMaterial;
                if (level != null && state != null && i < state.Board.Length && i != selected)
                {
                    bool soldOut = soldOutStamps[i] != null && soldOutStamps[i].gameObject.activeSelf;
                    tile.color = TileBaseColor(i, state.Board[i] == '.', soldOut, wood);
                }
            }
        }

        private Color ThreatFloorTint()
        {
            float pulse = feel.reducedMotion
                ? .55f
                : (.5f + .5f * Mathf.Sin(Time.unscaledTime * (activeThreatImminent ? 5.8f : 2.8f)));
            // H2 Deep Rival Royal Plum floor tiles (strictly behind grocery sprites so all 6 items — including Red Tomato & Steak — pop vividly!)
            return activeThreatImminent
                ? Color.Lerp(new Color(.49f, .14f, .64f, 1f), new Color(.72f, .20f, .78f, 1f), pulse)
                : Color.Lerp(new Color(.54f, .25f, .72f, 1f), new Color(.67f, .35f, .85f, 1f), pulse);
        }

        private Color TileBaseColor(int cell, bool isEmpty, bool isSoldOut, BoardWoodColors wood)
        {
            if (isEmpty && !isSoldOut) return wood.TileEmptyTint;
            if (level == null || level.columns <= 0) return Color.white;
            bool alt = ((cell / level.columns) + (cell % level.columns)) % 2 == 1;
            Color baseCol = alt ? (Color)wood.TileCheckerTint : Color.white;
            if (!isSoldOut && activeThreatCells.Contains(cell))
            {
                Color threatTint = ThreatFloorTint();
                return new Color(baseCol.r * threatTint.r, baseCol.g * threatTint.g, baseCol.b * threatTint.b, 1f);
            }
            return baseCol;
        }

        private void TickThreatTileBreathing()
        {
            if (feel.reducedMotion || activeThreatCells.Count == 0 || screen != "game" || level == null || state == null) return;
            if (tileFaces.Count != state.Board.Length) return;
            var wood = BoardWoodColors.For(boardLook.woodPalette);
            foreach (int cell in activeThreatCells)
            {
                if (cell < 0 || cell >= tileFaces.Count || cell == selected) continue;
                bool isEmpty = state.Board[cell] == '.';
                bool isSoldOut = isEmpty && state.IsSoldOut(cell);
                tileFaces[cell].color = TileBaseColor(cell, isEmpty, isSoldOut, wood);
            }
        }

        private Vector2 Project(double x, double y)
        {
            var p = boardProjection.Project(x,y);
            return new Vector2((float)p.X,(float)p.Y);
        }

        private static Vector2 Abs(Vector2 p) => new Vector2(Mathf.Abs(p.x),Mathf.Abs(p.y));
        private float CellSide(int cell) => itemVisuals[cell].sizeDelta.x;

        private void StyleGrocery(int cell, char item)
        {
            // The approved 512px item sprites have about 20% clear outer padding.
            float extent = boardLook.itemScale / .80f;
            Vector2 offset = boardLook.itemOffset + new Vector2(0,item=='M' ? -.005f : -.016f);
            var rect = groceryImages[cell].rectTransform;
            Stretch(rect,.5f - extent*.5f + offset.x,.5f - extent*.5f + offset.y,
                .5f + extent*.5f + offset.x,.5f + extent*.5f + offset.y);
            float half = item == 'M' ? .25f : .37f;
            float contact = item == 'M' ? .11f : .15f;
            Stretch(itemShadows[cell].rectTransform,.5f-half+offset.x,contact-.09f+offset.y,
                .5f+half+offset.x,contact+.09f+offset.y);
            itemShadows[cell].enabled = groceryImages[cell].enabled;
        }

        private void RenderRedZone(RivalEvent[] warnings)
        {
            // The live zone (RuleEngine.Zone), not the authored one: an adaptive zone (FLASH SALE pack) moves or shrinks
            // when it is announced, and the projected red zone must follow it.
            var zone = new HashSet<int>(warnings.SelectMany(e => RuleEngine.Zone(level,state,e)));
            bool imminent = Array.Exists(warnings,e =>
            {
                int floor = RuleEngine.FloorMovesLeft(level,state,e);
                return floor <= 1 && (!RuleEngine.IsTimed(e) ||
                    rivalClock != null && rivalClock.Remaining(Array.IndexOf(level.rivalEvents,e)) <= 2.5);
            });
            bool threatChanged = !activeThreatCells.SetEquals(zone) || activeThreatImminent != imminent;
            activeThreatCells.Clear();
            activeThreatCells.UnionWith(zone);
            activeThreatImminent = imminent;
            redZone.Show(zone,imminent,feel.reducedMotion);
            if (threatChanged && level != null && state != null && tileFaces.Count == state.Board.Length)
            {
                var wood = BoardWoodColors.For(boardLook.woodPalette);
                for (int j = 0; j < tileFaces.Count; j++)
                    if (j != selected)
                        tileFaces[j].color = TileBaseColor(j, state.Board[j] == '.', state.Board[j] == '.' && state.IsSoldOut(j), wood);
            }
        }

        internal bool ContainsTile(int index, Vector2 screenPoint, Camera eventCamera) =>
            boardProjection.Width > 0 &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board,screenPoint,eventCamera,out var p) &&
            boardProjection.Contains(index,p.x,p.y);
    }
}
