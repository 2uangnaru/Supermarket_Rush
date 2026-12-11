using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    /// <summary>Attach to a full-screen Screen Space Overlay Canvas child.
    /// Hierarchy: FullScreen/SafeArea/{Header,Board,Footer,Reaction}.
    /// All named panels must be direct children of SafeArea. Background is outside SafeArea.
    /// Board grid is optional and must live on Board. Keep all essential HUD in Header.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MobileResponsiveLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform safeAreaRoot;
        [SerializeField] private RectTransform header, board, footer, reaction;
        [SerializeField] private GridLayoutGroup boardGrid;
        [SerializeField, Range(4,8)] private int rows = 5, columns = 5;
        private Rect previousSafe;
        private int previousWidth, previousHeight;
        private Vector2 previousRootSize;
        private bool dirty = true;
        public bool CanPopIn { get; private set; }
        public float CellSize { get; private set; }
        public RectTransform Board => board;
        public event System.Action LayoutChanged;

        public void ConfigureSafeArea(RectTransform safeRoot)
        {
            safeAreaRoot=safeRoot;
            dirty=true;
        }

        public void Configure(RectTransform safeRoot, RectTransform headerPanel, RectTransform boardPanel,
            RectTransform footerPanel, RectTransform reactionPanel, GridLayoutGroup grid)
        {
            ConfigureSafeArea(safeRoot);
            header = headerPanel; board = boardPanel;
            footer = footerPanel; reaction = reactionPanel; boardGrid = grid;
        }

        public void SetBoardSize(int newRows, int newColumns)
        {
            if (newRows < 4 || newRows > 8 || newColumns < 4 || newColumns > 8)
                throw new System.ArgumentOutOfRangeException("Board size must be 4–8.");
            rows = newRows; columns = newColumns; dirty = true;
        }

        private void OnEnable() { dirty = true; }
        private void OnValidate() { dirty = true; }
        private void LateUpdate()
        {
            if (safeAreaRoot == null) return;
            Rect safe = Screen.safeArea;
            int sw = Screen.width, sh = Screen.height;
            if (sw <= 0 || sh <= 0 || safe.width <= 0 || safe.height <= 0) return;
            if (!(safeAreaRoot.parent is RectTransform parent)) return;
            Vector2 rootSize = parent.rect.size;
            if (rootSize.x <= 0 || rootSize.y <= 0) return;
            if (!dirty && safe == previousSafe && sw == previousWidth && sh == previousHeight
                && rootSize == previousRootSize) return;
            previousSafe = safe; previousWidth = sw; previousHeight = sh; previousRootSize = rootSize; dirty = false;

            safeAreaRoot.anchorMin = new Vector2(safe.xMin / sw, safe.yMin / sh);
            safeAreaRoot.anchorMax = new Vector2(safe.xMax / sw, safe.yMax / sh);
            safeAreaRoot.offsetMin = Vector2.zero; safeAreaRoot.offsetMax = Vector2.zero;
            if (header == null || board == null || footer == null) return;
            MobileGeometry g = MobileGeometry.Fit(safe.width, safe.height, rows, columns);
            Place(header, g.Header, safe.width, safe.height);
            Place(board, g.Board, safe.width, safe.height);
            Place(footer, g.Footer, safe.width, safe.height);
            if (reaction != null)
            {
                Place(reaction, g.Reaction, safe.width, safe.height);
                reaction.gameObject.SetActive(g.CanPopIn);
            }
            CanPopIn = g.CanPopIn;
            safeAreaRoot.ForceUpdateRectTransforms();
            board.ForceUpdateRectTransforms();
            float canvasUnitsPerPixel = board.rect.width / (float)g.Board.W;
            CellSize = (float)g.Cell * canvasUnitsPerPixel;
            if (boardGrid != null)
            {
                float gap = (float)g.Gap * canvasUnitsPerPixel;
                boardGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                boardGrid.constraintCount = columns;
                boardGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                boardGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
                boardGrid.childAlignment = TextAnchor.UpperLeft;
                boardGrid.padding = new RectOffset(0,0,0,0);
                boardGrid.spacing = new Vector2(gap, gap);
                boardGrid.cellSize = Vector2.one * CellSize;
            }
            LayoutChanged?.Invoke();
        }

        private static void Place(RectTransform panel, LayoutRect r, double width, double height)
        {
            panel.anchorMin = new Vector2((float)(r.X / width), (float)(r.Y / height));
            panel.anchorMax = new Vector2((float)((r.X + r.W) / width), (float)((r.Y + r.H) / height));
            panel.offsetMin = Vector2.zero; panel.offsetMax = Vector2.zero;
        }
    }
}
