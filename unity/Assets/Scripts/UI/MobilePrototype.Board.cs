using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        [SerializeField] private BoardLook boardLook = new BoardLook();
        private BoardProjection boardProjection;
        private BoardTrayGraphic trayFrame, trayBacking;
        private BoardZoneGraphic redZone, outgoingRedZone;
        private RectTransform stampFlightLayer;
        private Material boardWoodMaterial;
        private readonly List<BoardTileWarp> tileWarps = new List<BoardTileWarp>();
        private readonly List<BoardItemShadow> itemShadows = new List<BoardItemShadow>();
        private readonly BoardWarningMotion warningMotion = new BoardWarningMotion();
        private bool activeThreatImminent => warningMotion.Urgent;
        private readonly List<CellWarning> threatCells = new List<CellWarning>(), outgoingThreatCells = new List<CellWarning>();
        private sealed class ThreatCount { public RectTransform Root; public CanvasGroup Group; public Image Disc; public TMP_Text Number; public string Shown; }
        private readonly List<ThreatCount> threatCounts = new List<ThreatCount>();
        private RectTransform threatCountLayer;
        private static Sprite threatDisc;
        private string renderedThreatBoard;
        private bool threatTilesVisible;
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
            redZone.SetProjection(boardProjection);
            outgoingRedZone.SetProjection(boardProjection);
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
            outgoingRedZone.transform.SetAsLastSibling();
            redZone.transform.SetAsLastSibling();
            threatCountLayer.SetAsLastSibling();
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

        private static Color ThreatFloorTint(float pulse, float urgency)
        {
            // Dark floor behind the neon frame: the approved berry-plum while there is time, wine red for the last move.
            Color normal = Color.Lerp(new Color(.51f, .24f, .54f, 1f), new Color(.62f, .33f, .64f, 1f), pulse);
            Color urgent = Color.Lerp(new Color(.47f, .11f, .19f, 1f), new Color(.64f, .19f, .25f, 1f), pulse);
            return Color.Lerp(normal, urgent, urgency);
        }

        private Color TileBaseColor(int cell, bool isEmpty, bool isSoldOut, BoardWoodColors wood)
        {
            if (isEmpty && !isSoldOut) return wood.TileEmptyTint;
            if (level == null || level.columns <= 0) return Color.white;
            bool alt = ((cell / level.columns) + (cell % level.columns)) % 2 == 1;
            Color baseCol = alt ? (Color)wood.TileCheckerTint : Color.white;
            if (!isSoldOut)
            {
                float incoming = warningMotion.IncomingWeight(cell), outgoing = warningMotion.OutgoingWeight(cell);
                float weight = incoming + outgoing;
                if (weight > 0f)
                {
                    Color tint = Color.Lerp(ThreatFloorTint(warningMotion.Wave, warningMotion.OutgoingUrgency),
                        ThreatFloorTint(warningMotion.Pulse, warningMotion.Urgency), incoming / weight);
                    Color tinted = new Color(baseCol.r * tint.r, baseCol.g * tint.g, baseCol.b * tint.b, 1f);
                    return Color.Lerp(baseCol, tinted, Mathf.Clamp01(weight));
                }
            }
            return baseCol;
        }

        private void TickThreatTileBreathing()
        {
            if (level == null || state == null || board == null || !board.gameObject.activeInHierarchy) return;
            bool advance = screen == "result" || screen == "revive" || (screen == "game" && modal == null && loadingView == null);
            warningMotion.Advance(advance ? Time.unscaledDeltaTime : 0f, feel.reducedMotion);
            PresentThreatZone();
            RefreshThreatTileColors();
        }

        private void PresentThreatZone()
        {
            if (warningMotion.Outgoing.Count == 0) outgoingThreatCells.Clear();
            // During a move the state is still the old one: follow the SOLD OUT marks that have already landed (and lift with a SALE).
            for (int i = 0; i < threatCells.Count; i++)
            {
                var c = threatCells[i];
                bool empty = soldOutStamps[c.Cell] != null && soldOutStamps[c.Cell].gameObject.activeSelf || !busy && state.Board[c.Cell] == '.';
                if (empty != c.Empty) threatCells[i] = new CellWarning(c.Cell, c.Moves, c.Urgent, empty);
            }
            redZone.Show(threatCells, warningMotion.Urgency, warningMotion.BorderOpacity);
            outgoingRedZone.Show(outgoingThreatCells, warningMotion.OutgoingUrgency, warningMotion.OutgoingBorderOpacity);
            int used = 0;
            foreach (var c in outgoingThreatCells) PresentThreatCount(used++, c, warningMotion.OutgoingUrgency, warningMotion.OutgoingOpacity, 1f);
            foreach (var c in threatCells) PresentThreatCount(used++, c, warningMotion.Urgency, warningMotion.IncomingOpacity, warningMotion.CountScale);
            for (int i = used; i < threatCounts.Count; i++)
                if (threatCounts[i].Root.gameObject.activeSelf) threatCounts[i].Root.gameObject.SetActive(false);
        }

        private void BuildThreatCounts()
        {
            threatCounts.Clear();
            threatCountLayer = Panel(board, VisualIds.RedZoneCount, Color.clear, false);
            Stretch(threatCountLayer, 0, 0, 1, 1);
            VisualSlot.Mark(threatCountLayer, VisualIds.RedZoneCount);
        }

        // The number on the upper right corner of a threatened cell: moves left before the Rival takes it.
        private void PresentThreatCount(int index, CellWarning warning, float urgency, float opacity, float scale)
        {
            if (boardProjection.Width <= 0) return;
            if (index == threatCounts.Count) threatCounts.Add(CreateThreatCount(index));
            var count = threatCounts[index];
            if (!count.Root.gameObject.activeSelf) count.Root.gameObject.SetActive(true);
            var b = boardProjection.Bounds(warning.Cell);
            count.Root.anchoredPosition = Project(b.X + b.W * .90, b.Y + b.H * .90);
            count.Root.sizeDelta = Vector2.one * (CellSide(warning.Cell) * .40f);
            count.Root.localScale = Vector3.one * (warning.Empty ? 1f : scale);
            count.Group.alpha = opacity * (warning.Empty ? .45f : 1f);
            count.Disc.color = Color.Lerp(BoardZoneGraphic.CountCalm, BoardZoneGraphic.CountUrgent, warning.Urgent ? urgency : 0f);
            if (count.Shown != warning.Text) count.Number.text = count.Shown = warning.Text;
        }

        private ThreatCount CreateThreatCount(int index)
        {
            var root = Panel(threatCountLayer, VisualIds.RedZoneCount + "_" + (index + 1).ToString("00"), Color.clear, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            var count = new ThreatCount { Root = root, Group = root.gameObject.AddComponent<CanvasGroup>() };
            count.Group.blocksRaycasts = count.Group.interactable = false;
            ThreatDisc(root, "Ring", 0f, 1f).color = Color.white;
            count.Disc = ThreatDisc(root, "Disc", .085f, .915f);
            count.Number = Label(root, "Number", TypographyPresetId.GameplayCounter, "", BoardZoneGraphic.CountOutline, Color.white, maxSize: 60f);
            count.Number.textWrappingMode = TextWrappingModes.NoWrap;
            count.Number.raycastTarget = false;
            Stretch(count.Number.rectTransform, .08f, .10f, .92f, .92f);
            return count;
        }

        private static Image ThreatDisc(RectTransform parent, string name, float from, float to)
        {
            if (threatDisc == null)
            {
                const int n = 96;
                var texture = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "BOARD_03_COUNT_DISC", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = x + .5f - n * .5f, dy = y + .5f - n * .5f;
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(n * .5f - 1f - Mathf.Sqrt(dx * dx + dy * dy)) * 255));
                }
                texture.SetPixels32(pixels);
                texture.Apply(true, true);
                threatDisc = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                threatDisc.name = texture.name;
            }
            var rect = Panel(parent, name, Color.white);
            Stretch(rect, from, from, to, to);
            var image = rect.GetComponent<Image>();
            image.sprite = threatDisc;
            image.raycastTarget = false;
            return image;
        }

        private void RefreshThreatTileColors()
        {
            bool visible = warningMotion.HasVisibleZone;
            if (!visible && !threatTilesVisible) return;
            threatTilesVisible = visible;
            // Use the currently rendered frame while swap/gravity/cascade is playing, including stamps already landed.
            if (renderedThreatBoard == null || tileFaces.Count != renderedThreatBoard.Length) return;
            var wood = BoardWoodColors.For(boardLook.woodPalette);
            for (int cell = 0; cell < tileFaces.Count; cell++)
            {
                if (cell == selected) continue;
                bool isEmpty = renderedThreatBoard[cell] == '.';
                bool isSoldOut = soldOutStamps[cell] != null && soldOutStamps[cell].gameObject.activeSelf; // Also until a SALE item lands on the mark.
                tileFaces[cell].color = TileBaseColor(cell, isEmpty, isSoldOut, wood);
            }
        }

        private void ResetThreatPresentation()
        {
            warningMotion.Reset();
            threatCells.Clear();
            outgoingThreatCells.Clear();
            renderedThreatBoard = null;
            threatTilesVisible = false;
            PresentThreatZone();
            rivalCountdownRoot.localScale = Vector3.one;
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

        private void RenderRedZone()
        {
            // The live zone (RuleEngine.Zone), not the authored one: an adaptive zone (FLASH SALE pack) moves or shrinks
            // when it is announced, and the cells must follow it.
            var next = RivalCountdownDisplay.Cells(level, state, rivalClock);
            var zone = next.ConvertAll(c => c.Cell);
            if (threatCells.Count != 0 && !threatCells.ConvertAll(c => c.Cell).SequenceEqual(zone))
            {
                outgoingThreatCells.Clear();
                outgoingThreatCells.AddRange(threatCells);
            }
            threatCells.Clear();
            threatCells.AddRange(next);
            // Match the HUD's existing urgency decision; the visual motion never changes rule state.
            warningMotion.Show(zone, rivalUrgent, feel.reducedMotion);
            PresentThreatZone();
            RefreshThreatTileColors();
        }

        internal bool ContainsTile(int index, Vector2 screenPoint, Camera eventCamera) =>
            boardProjection.Width > 0 &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board,screenPoint,eventCamera,out var p) &&
            boardProjection.Contains(index,p.x,p.y);
    }
}
