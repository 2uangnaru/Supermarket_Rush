using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // INITIAL BOARD MUST BE FULL (ĐÃ DUYỆT 20/12/2026, docs/LEVEL_DESIGN_MINDSET_V5.md): when a level starts every cell
    // holds an item. Empty and SOLD OUT cells only appear in play, after a match or a rival grab leaves a cell that no
    // sale can refill. Hard gate of the generator (seed, mutation, fresh board) and of every catalog in use; the
    // evaluator itself still measures hand-made boards with holes, which the rule checks use on purpose.
    public struct InitialBoardAudit
    {
        public int Empty, SoldOut, Matches, ValidMoves;
        public bool Pass=>Empty==0&&SoldOut==0&&Matches==0&&ValidMoves>0;
        public override string ToString()=>"empty "+Empty+", SOLD OUT "+SoldOut+", initial matches "+Matches+", valid moves "+ValidMoves;
    }

    public static class InitialBoard
    {
        public static InitialBoardAudit Audit(Level l)
        {
            var b=string.Concat(l.board);var a=new InitialBoardAudit{Empty=b.Count(c=>c=='.')};
            a.Matches=RuleEngine.Matches(b.ToCharArray(),l.rows,l.columns).Length;
            a.ValidMoves=RuleEngine.ValidMoves(l,b).Count;
            // Start rejects a board with an initial match, so SOLD OUT is only counted on a startable board.
            if(a.Matches==0){var s=RuleEngine.Start(l);a.SoldOut=Enumerable.Range(0,s.Board.Length).Count(s.IsSoldOut);}
            return a;
        }

        // Fills every empty cell with a board item that makes no initial match (seed boards recorded before the rule).
        // Returns null when some hole has no such item.
        public static Level Fill(Level l,GenRng rng)
        {
            var b=string.Concat(l.board).ToCharArray();
            var pal=b.Where(c=>c!='.').Distinct().OrderBy(c=>c).ToArray();
            for(int i=0;i<b.Length;i++)
            {
                if(b[i]!='.')continue;
                var opts=pal.Where(c=>{var x=(char[])b.Clone();x[i]=c;return !RuleEngine.Matches(x,l.rows,l.columns).Contains(i);}).ToArray();
                if(opts.Length==0)return null;
                b[i]=opts[rng.Int(opts.Length)];
            }
            if(RuleEngine.Matches(b,l.rows,l.columns).Length>0)return null;
            var f=TimedRivalDesigner.Clone(l);f.board=GenBoard.Rows(b,l.rows,l.columns);return f;
        }
    }
}
