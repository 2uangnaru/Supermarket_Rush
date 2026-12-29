using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // The three boosters, left to right on the counter (HUD_14, HUD_15, HUD_16).
    public enum Booster { Undo, Shuffle, Hammer }

    public static class BoosterRules
    {
        public const int FreeUses=2; // One for the lesson, one to use for real.
        // Layouts dealt, layouts among them worth solving (no ready match, a move left), and solver states for each.
        public const int ShuffleDeals=1500, ShuffleTries=120, ShuffleBudget=20000;
        private static readonly int[] UnlockLevels={6,12,21};
        public static int UnlockLevel(Booster b)=>UnlockLevels[(int)b];
        // Open from the moment the player reaches the level, and on every level from then on.
        public static bool Unlocked(Booster b,int cleared)=>cleared+1>=UnlockLevel(b);
    }

    // Uses left per booster. A player who never spent one (no saved count) still has the free ones.
    public sealed class BoosterInventory
    {
        private readonly int[] left=new int[3];
        public BoosterInventory(Func<Booster,int> saved=null)
        {
            for(int k=0;k<left.Length;k++)left[k]=saved==null?BoosterRules.FreeUses:Math.Max(0,saved((Booster)k));
        }
        public int Left(Booster b)=>left[(int)b];
        public bool Spend(Booster b){if(left[(int)b]==0)return false;left[(int)b]--;return true;}
        public void Add(Booster b)=>left[(int)b]++;    // Bought, or handed back by a revive.
        public void Refund(Booster b)=>Add(b);
    }

    // Boosters act on a settled board between two moves. They never take a turn, so no rival countdown moves,
    // and they never charge a FLASH SALE. Undo needs no rule here: it returns to an earlier State.
    public static partial class RuleEngine
    {
        public const string BoosterSource="booster";

        // Picks one item off the shelf into the Shopping List (if it is still wanted), then gravity and cascades as usual.
        // Refused when it would lose the level on the spot, i.e. leave a board without a move.
        public static TurnResult Hammer(Level l,State s,int cell)
        {
            if(s.Outcome!=Outcome.Playing||cell<0||cell>=s.Board.Length||s.Board[cell]=='.')return new TurnResult(false,s);
            var frames=new List<Frame>();var w=new Work(s);
            w.B=Resolve(l,w.B,w.G,frames,BoosterSource,new[]{cell});
            var next=Finish(l,w,frames);
            return next.Outcome==Outcome.Lose?new TurnResult(false,s):new TurnResult(true,next,frames);
        }

        // Rearranges the items among the cells they occupy now: same items, same gaps, no ready match. The layout depends
        // only on the state, and only one with a proven win (without boosters, rival always on time) is returned.
        // Yields null between solver steps so a caller can spread the work over frames; the last value has the answer,
        // Valid=false when no such layout was found.
        public static IEnumerable<TurnResult> ShuffleSearch(Level l,State s)
        {
            if(s.Outcome==Outcome.Playing)
            {
                var cells=Enumerable.Range(0,s.Board.Length).Where(i=>s.Board[i]!='.').ToArray();
                uint random=Seed(s);
                for(int deal=0,tries=0;deal<BoosterRules.ShuffleDeals&&tries<BoosterRules.ShuffleTries;deal++)
                {
                    var b=s.Board.ToCharArray();
                    for(int k=cells.Length-1;k>0;k--)
                    {
                        random^=random<<13;random^=random>>17;random^=random<<5;
                        int j=(int)(random%(uint)(k+1));
                        char t=b[cells[k]];b[cells[k]]=b[cells[j]];b[cells[j]]=t;
                    }
                    if(new string(b)==s.Board||Matches(b,l.rows,l.columns).Length>0||!FindMoves(l,b))continue;
                    tries++;
                    var next=Finish(l,new Work(s){B=b},null);
                    SearchResult found=null;
                    foreach(var step in Solver.Search(l,next,BoosterRules.ShuffleBudget,true))
                    {
                        found=step;
                        if(step==null)yield return null;
                    }
                    if(found.Status!="solvable")continue;
                    yield return new TurnResult(true,next);
                    yield break;
                }
            }
            yield return new TurnResult(false,s);
        }
        public static TurnResult Shuffle(Level l,State s)=>ShuffleSearch(l,s).First(r=>r!=null);

        // FNV-1a over the state key: the same everywhere, unlike string.GetHashCode. Never 0, which xorshift cannot leave.
        private static uint Seed(State s)
        {
            uint hash=2166136261;
            foreach(char c in s.Key)hash=(hash^c)*16777619;
            return hash==0?1:hash;
        }
    }
}
