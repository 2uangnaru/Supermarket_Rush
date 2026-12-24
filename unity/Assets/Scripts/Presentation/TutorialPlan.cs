using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;

namespace SupermarketRush.Presentation
{
    public enum TutorialLesson { None, Basics, Sale }

    // First-time lessons (24/12/2026): how to play on Level 1, FLASH SALE on the first level that has one.
    // Advice only: it never changes the rules, the board or the turn, and every legal move stays allowed. See docs/TUTORIAL_SYSTEM.md.
    public static class TutorialPlan
    {
        public const string Hand="HAND_04", Bubble="TUT_BUBBLE_01", Ring="TUT_RING_01", Dim="TUT_DIM_01", Swipe="ANIM_TUT_SWIPE";
        public const string BasicsSeenKey="rush.tutorial.basics.v1", SaleSeenKey="rush.tutorial.sale.v1";

        // The first picture of a lesson advances by itself, or at once when the player taps.
        public const float Settle=.35f, GoalBeat=1.9f, NeedBeat=3f, FinishBeat=2.8f, FadeIn=.24f, FadeOut=.14f, IdleHint=4.5f;
        public const float SwipePeriod=1.7f;
        // HAND_04: the finger tip inside the square picture (from the bottom left), and its size against the side of a cell.
        public const float TipX=.28f, TipY=.79f, HandPerCell=1.12f;
        public const int MaxHoles=16;
        private const int SearchBudget=6000;

        // Only a player who has not cleared the level yet, once per lesson. "replay" is the editor's request.
        public static TutorialLesson For(IReadOnlyList<Level> levels,int index,int cleared,bool basicsSeen,bool saleSeen,bool replay)
        {
            if(levels==null||index<0||index>=levels.Count)return TutorialLesson.None;
            bool fresh=cleared<=index;
            if(index==0)return replay||(fresh&&!basicsSeen)?TutorialLesson.Basics:TutorialLesson.None;
            int firstSale=0;
            while(firstSale<levels.Count&&!RuleEngine.HasSale(levels[firstSale]))firstSale++;
            return index==firstSale&&(replay||(fresh&&!saleSeen))?TutorialLesson.Sale:TutorialLesson.None;
        }

        public static string SeenKey(TutorialLesson lesson)=>lesson==TutorialLesson.Sale?SaleSeenKey:BasicsSeenKey;

        // An item the list needs more often than the shelf holds: the reason FLASH SALE exists. '\0' when there is none.
        public static char ShortItem(Level level,State state)
        {
            foreach(var g in level.goals)
                if(state.Remaining[g.item[0]]>state.Board.Count(c=>c==g.item[0]))return g.item[0];
            return '\0';
        }

        public static string Plural(char item)
        {
            switch(item){case 'T':return "tomatoes";case 'M':return "bottles of milk";case 'C':return "cheeses";case 'E':return "eggs";
                case 'L':return "lettuces";case 'S':return "steaks";case 'G':return "grapes";case 'R':return "carrots";case 'F':return "fish";
                case 'D':return "drumsticks";case 'B':return "bananas";case 'O':return "broccoli";default:return "items";}
        }
        // Highlighted words stay on one line.
        private const string Red="<nobr><color=#E3242B>", Gold="<nobr><color=#C96F00>", End="</color></nobr>";
        public static string GoalText(int count,char item)=>"Collect "+Red+count+" "+Plural(item)+End+"!";
        public static string SwipeText(int count,char item)=>"Swipe to line up "+Red+count+" "+Plural(item)+End+"!";
        public static string NeedText(int need,int shelf,char item)=>"You need "+Red+need+" "+Plural(item)+End+". The shelf has <nobr>only "+Red+shelf+End+"!";
        public static string ChargeText(bool last)=>last?"One more "+Gold+"off-list"+End+" match to start the SALE!":
            "Match items "+Gold+"not on your list"+End+" to fill <nobr>FLASH SALE!</nobr>";
        public const string FinishText="Fresh items are in! Now "+Red+"finish your list"+End+".";

        // Cells the first match of a move clears, plus the two swapped cells.
        public static int[] Focus(Level level,State state,Move move)
        {
            int a=RuleEngine.Index(level,move.r1,move.c1),b=RuleEngine.Index(level,move.r2,move.c2);
            return Matched(level,state,a,b).Concat(new[]{a,b}).Distinct().OrderBy(i=>i).ToArray();
        }
        // The hand drags the item that joins the match, not the one that is pushed away.
        public static (int From,int To) Drag(Level level,State state,Move move)
        {
            int a=RuleEngine.Index(level,move.r1,move.c1),b=RuleEngine.Index(level,move.r2,move.c2);
            return Matched(level,state,a,b).Contains(b)?(a,b):(b,a);
        }
        private static int[] Matched(Level level,State state,int a,int b)
        {
            var board=state.Board.ToCharArray();(board[a],board[b])=(board[b],board[a]);
            return RuleEngine.Matches(board,level.rows,level.columns);
        }

        // Best move to point at: it fills FLASH SALE (charge) or collects the list, and a win is still proven after it.
        // Yields null while thinking so the caller can spread the work over frames; the last value may hold no move.
        public static IEnumerable<Move[]> Suggest(Level level,State state,bool charge)
        {
            var options=new List<(Move Move,State Next,int Score)>();
            foreach(var move in RuleEngine.ValidMoves(level,state.Board))
            {
                var turn=RuleEngine.Play(level,state,move);
                var match=turn.Frames.FirstOrDefault(f=>f.Kind==FrameKind.Match);
                if(match!=null&&turn.State.Outcome!=Outcome.Lose)options.Add((move,turn.State,Score(state,turn,match,charge)));
                yield return null;
            }
            int budget=SearchBudget;
            foreach(var o in options.OrderByDescending(o=>o.Score))
            {
                bool wins=o.Next.Outcome==Outcome.Win;
                if(!wins&&budget>0)foreach(var r in Solver.Search(level,o.Next,budget,true))
                {
                    if(r==null){yield return null;continue;}
                    budget-=r.States;wins=r.Solution!=null;
                }
                if(!wins)continue;
                yield return new[]{o.Move};yield break;
            }
            yield return Array.Empty<Move>();
        }
        private static int Score(State before,TurnResult turn,Frame match,bool charge)
        {
            if(turn.State.Outcome==Outcome.Win)return 1000;
            int listed=match.Counts.Sum(c=>before.Remaining.TryGetValue(c.Key,out int left)?Math.Min(left,c.Value):0);
            // A lesson about "not on your list" must not point at a match that also collects the list.
            if(charge)return match.SaleChargeCells.Length==0?0:match.SaleChargeCells.Length==match.Cells.Length?500:100;
            return listed*10;
        }

        // One swipe of the pointing hand: where it is between the two cells, its size and its opacity.
        public static (float Move,float Scale,float Alpha) SwipeAt(float seconds,bool reducedMotion)
        {
            float p=seconds/SwipePeriod;p-=(float)Math.Floor(p);
            if(reducedMotion)return (p<.5f?0:1,1,1); // No travel or zoom: the hand simply shows start, then end.
            float press=Ease((p-.14f)/.14f),lift=Ease((p-.64f)/.12f);
            return (Ease((p-.28f)/.36f),1.16f-.20f*press+.14f*lift,Clamp(p/.12f)*(1-Clamp((p-.78f)/.12f)));
        }
        private static float Clamp(float v)=>v<0?0:v>1?1:v;
        private static float Ease(float v){v=Clamp(v);return v*v*(3-2*v);}
    }
}
