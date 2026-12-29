using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;

namespace SupermarketRush.Presentation
{
    public enum TutorialLesson { None, Basics, Sale, Rival, Undo, Shuffle, Hammer }

    // First-time lessons (24/12/2026): how to play on Level 1, FLASH SALE on the first level that has one.
    // 28/12/2026: the Red Zone on the first level with a Rival, and each booster on the level that unlocks it.
    // Advice only: it never changes the rules, the board or the turn, and every legal move stays allowed. See docs/TUTORIAL_SYSTEM.md.
    public static class TutorialPlan
    {
        public const string Hand="HAND_04", Bubble="TUT_BUBBLE_01", Ring="TUT_RING_01", Dim="TUT_DIM_01", Swipe="ANIM_TUT_SWIPE", Tap="ANIM_TUT_TAP";
        public const string BasicsSeenKey="rush.tutorial.basics.v1", SaleSeenKey="rush.tutorial.sale.v1", RivalSeenKey="rush.tutorial.rival.v1",
            UndoSeenKey="rush.tutorial.undo.v1", ShuffleSeenKey="rush.tutorial.shuffle.v1", HammerSeenKey="rush.tutorial.hammer.v1";

        // The first picture of a lesson advances by itself, or at once when the player taps.
        public const float Settle=.35f, GoalBeat=1.9f, NeedBeat=3f, DangerBeat=2.8f, FinishBeat=2.8f, UnlockBeat=3f, FadeIn=.24f, FadeOut=.14f, IdleHint=4.5f;
        public const float SwipePeriod=1.7f, TapPeriod=1.15f;
        // A booster lesson asks again after this many moves made instead of using it, then lets the player be.
        public const int BoosterPasses=2;
        // HAND_04: the finger tip inside the square picture (from the bottom left), and its size against the side of a cell.
        public const float TipX=.28f, TipY=.79f, HandPerCell=1.12f;
        public const int MaxHoles=16;
        private const int SearchBudget=6000;

        // Only a player who has not cleared the level yet, once per lesson. "replay" is the editor's request.
        public static TutorialLesson For(IReadOnlyList<Level> levels,int index,int cleared,Func<TutorialLesson,bool> seen,bool replay)
        {
            var lesson=At(levels,index);
            return lesson!=TutorialLesson.None&&(replay||(cleared<=index&&!seen(lesson)))?lesson:TutorialLesson.None;
        }
        private static TutorialLesson At(IReadOnlyList<Level> levels,int index)
        {
            if(levels==null||index<0||index>=levels.Count)return TutorialLesson.None;
            if(index==0)return TutorialLesson.Basics;
            if(index==First(levels,RuleEngine.HasSale))return TutorialLesson.Sale;
            if(index==First(levels,HasRival))return TutorialLesson.Rival;
            foreach(Booster b in Enum.GetValues(typeof(Booster)))if(index==BoosterRules.UnlockLevel(b)-1)return TutorialLesson.Undo+(int)b;
            return TutorialLesson.None;
        }
        public static Booster? BoosterOf(TutorialLesson lesson)=>lesson>=TutorialLesson.Undo?(Booster)(lesson-TutorialLesson.Undo):(Booster?)null;
        public static bool HasRival(Level level)=>level.rivalEvents!=null&&level.rivalEvents.Length>0;
        public static int First(IReadOnlyList<Level> levels,Func<Level,bool> has)
        {
            for(int i=0;i<levels.Count;i++)if(has(levels[i]))return i;
            return -1;
        }

        public static string SeenKey(TutorialLesson lesson)
        {
            switch(lesson){case TutorialLesson.Sale:return SaleSeenKey;case TutorialLesson.Rival:return RivalSeenKey;case TutorialLesson.Undo:return UndoSeenKey;
                case TutorialLesson.Shuffle:return ShuffleSeenKey;case TutorialLesson.Hammer:return HammerSeenKey;default:return BasicsSeenKey;}
        }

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

        // The Rival says the first line herself. The board often cannot be saved completely, so nothing here promises that.
        public const string DangerText="I'm taking "+Red+"everything"+End+" in "+Red+"this zone"+End+"!"; // Not "red zone": the tiles are purple on the screen.
        public static string RescueText(int moves)=>Red+(moves==1?"1 move left!":moves+" moves left!")+End+" Grab what you need first!";
        public static string TakenText(int count)=>(count==0?"She got "+Red+"nothing"+End+"!":"She took "+Red+count+(count==1?" item":" items")+End+"!")+" Now "+Gold+"finish your list"+End+".";

        public static string UnlockText(Booster b)=>"New booster! "+Gold+b+End+" "+BoosterText(b).Substring(0,1).ToLowerInvariant()+BoosterText(b).Substring(1);
        public static string BoosterText(Booster b)=>b==Booster.Undo?"Takes back a move.":b==Booster.Shuffle?"Mixes up the shelf.":"Grabs any item.";
        public const string ReviveText="You're back! Try "+Red+"this move"+End+".";
        public const string TryText="First, make "+Red+"this move"+End+".";
        public static string TapText(Booster b)=>b==Booster.Undo?"Changed your mind? <nobr>Tap "+Gold+"Undo"+End+"!":b==Booster.Shuffle?"Need a new layout? <nobr>Tap "+Gold+"Shuffle"+End+"!":"Tap the "+Gold+"Hammer"+End+" to pick it up!";
        public static string PickText(bool pointed)=>pointed?"Now tap an item. Try "+Red+"this one"+End+"!":"Now tap an item "+Red+"you need"+End+"!";
        public static string UsedText(Booster b,int left)=>(b==Booster.Undo?"Your move is back!":b==Booster.Shuffle?"All mixed up!":"Got it!")+
            (left>0?" "+Red+left+" free "+b+End+" left.":"");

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
        // rescue: with a warning up, it first collects needed items out of the red zone and leaves the Rival few of them.
        // Yields null while thinking so the caller can spread the work over frames; the last value may hold no move.
        public static IEnumerable<Move[]> Suggest(Level level,State state,bool charge,bool rescue=false)
        {
            var zone=rescue?new HashSet<int>(RuleEngine.Warnings(level,state).SelectMany(e=>RuleEngine.Zone(level,state,e))):null;
            var options=new List<(Move Move,State Next,int Score)>();
            foreach(var move in RuleEngine.ValidMoves(level,state.Board))
            {
                var turn=RuleEngine.Play(level,state,move);
                var match=turn.Frames.FirstOrDefault(f=>f.Kind==FrameKind.Match);
                if(match!=null&&turn.State.Outcome!=Outcome.Lose)options.Add((move,turn.State,zone==null?Score(state,turn,match,charge):RescueScore(state,turn,match,zone)));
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

        private static int RescueScore(State before,TurnResult turn,Frame match,HashSet<int> zone)
        {
            if(turn.State.Outcome==Outcome.Win)return 1000;
            int saved=match.Cells.Count(i=>zone.Contains(i)&&before.Remaining.TryGetValue(before.Board[i],out int left)&&left>0);
            int lost=turn.Frames.Where(f=>f.Kind==FrameKind.Grab).Sum(f=>f.Counts.Sum(c=>f.Remaining.TryGetValue(c.Key,out int left)?Math.Min(left,c.Value):0));
            return 200+Score(before,turn,match,false)+saved*20-lost*5;
        }

        // Best item to point the Hammer at: a wanted one that brings in the most, with a win still proven after it. Same protocol as Suggest.
        public static IEnumerable<int[]> SuggestHit(Level level,State state)
        {
            var options=new List<(int Cell,State Next,int Score)>();
            for(int i=0;i<state.Board.Length;i++)
            {
                if(!state.Remaining.TryGetValue(state.Board[i],out int left)||left==0)continue;
                var hit=RuleEngine.Hammer(level,state,i);
                if(hit.Valid)options.Add((i,hit.State,state.Remaining.Values.Sum()-hit.State.Remaining.Values.Sum()));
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
                yield return new[]{o.Cell};yield break;
            }
            yield return Array.Empty<int>();
        }

        // One tap of the pointing hand: how far it is lifted off the target (0 = touching) and its size.
        public static (float Lift,float Scale) TapAt(float seconds,bool reducedMotion)
        {
            if(reducedMotion)return (0,1);
            float p=seconds/TapPeriod;p-=(float)Math.Floor(p);
            float down=Ease((p-.18f)/.20f)*(1-Ease((p-.52f)/.26f));
            return (1-down,1.12f-.16f*down);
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
