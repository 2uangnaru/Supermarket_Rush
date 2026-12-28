using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    [Serializable] public class Goal { public string item; public int count; }
    [Serializable] public class Cell { public int row, column; }
    [Serializable] public class Move { public int r1,c1,r2,c2; public Move() {} public Move(int r,int c,int x,int y){r1=r;c1=c;r2=x;c2=y;} }
    // mode "turn" (default when empty): grab after exactly countdown moves from triggerTurn.
    // mode "time"/"triggered": countdown is the move floor F counted from activation; the rival also waits for
    // timerSeconds of active play. "triggered" activates once activateCount of goal item activateItem are collected.
    // expiry "nextMove" (default): grab right after the first move that was input after the timer ran out.
    // expiry "immediate": also grab when the timer runs out while the board is idle (RuleEngine.Expire).
    // after (1-based, 0 = none): the event activates only once that earlier event has resolved (grab or miss) and
    // rest more valid moves have been played since; triggerTurn and the triggered condition still apply. Chaining keeps
    // several rival events in one level sequential, so two timers never run at once. Any mode can be chained.
    [Serializable] public class RivalEvent
    {
        public int triggerTurn,countdown,capacity; public string target; public Cell[] zone;
        // Old saves replay the original target/capacity, and original fixed zone where a level was retuned.
        public Cell[] legacyZone;
        // Zone of take-all steps saved before the follow-up zone retune of 13/12/2026 (null = unchanged). Old-rule steps fall back to
        // it when legacyZone is null, because the retune also moved away from the zone those saves were made on.
        public Cell[] previousZone;
        public string mode; public float timerSeconds; public string expiry; public string activateItem; public int activateCount;
        // Timer of attempts saved before a timer retune (0 = unchanged). A saved clock that had already run out
        // under it stays out on Continue (AttemptReplay.ClockSnapshot).
        public float previousTimerSeconds;
        public int after,rest;
        // Adaptive Red Zone (empty = fixed). The zone of a replenish/relocate event is decided once, when the event
        // activates (announced), from the board at that moment, and then stays put for its whole countdown.
        // shrink: SOLD OUT cells leave the displayed zone (same grabs as fixed). replenish: each SOLD OUT zone cell is
        // replaced by the nearest live cell (geometry only, never item types). relocate: when at least half of the
        // zone is SOLD OUT the event uses altZone instead.
        public string zoneMode; public Cell[] altZone;
    }
    // FLASH SALE: finite, scripted restock waves. A wave fires on reaching the cumulative charge threshold (turn) (after the
    // rival acted), drops each column's items from the top into that column's empty cells (first item lands lowest)
    // and resolves the cascade for the player. Items that do not fit carry to the next wave (saleOverflow "carry",
    // default) or are dropped ("discard"); after the last wave nothing is kept. If the board has no valid move while
    // waves remain, early rescue is available only to levels explicitly opting in.
    [Serializable] public class SaleDrop { public int column; public string items; }
    [Serializable] public class SaleWave { public int turn; public SaleDrop[] drops; }
    [Serializable] public class Verification { public int states,winningTerminalStates,minMoves,validFirstMoves; public int[] winningStealCounts; }
    [Serializable] public class Level { public int id,rows,columns; public string name,designIntent; public string[] board; public Goal[] goals; public RivalEvent[] rivalEvents; public Move[] expectedSolution; public Verification verification;
        public SaleWave[] saleWaves; public string saleOverflow,saleVisibility,saleRescue;
        // Presentation metadata shared with the measured catalog class. Rules do not consume it.
        public string difficultyClass;
        // The archived generator fixtures can be evaluated against their historical rules.
        // Runtime level data never serializes this setting.
        [NonSerialized] internal bool AnalyzePriorRetarget;
        public LevelDifficulty GetDifficulty()
        {
            switch (difficultyClass?.Trim().ToLowerInvariant())
            {
                case "hard": return LevelDifficulty.Hard;
                case "superhard":
                case "super hard": return LevelDifficulty.SuperHard;
                default: return LevelDifficulty.Normal;
            }
        }
    }
    public enum LevelDifficulty { Normal, Hard, SuperHard }
    // progression (optional, level packs): play order by level id, mixing packs; empty = file order.
    [Serializable] public class LevelCatalog { public int schemaVersion; public Level[] levels; public int[] progression; }
    public enum Outcome { Playing, Win, Lose }
    // Sale: restock items landed (Cells), before their cascade. Source "sale" (scheduled) or "sale-early" (deadlock).
    public enum FrameKind { Swap, Match, Gravity, Grab, Miss, Sale }
    public static class RivalMode
    {
        public const string Turn="turn",Time="time",Triggered="triggered",NextMove="nextMove",Immediate="immediate";
        public const float MinSeconds=3,MaxSeconds=60;
    }
    public static class RivalStatus { public const int Pending=-1,Done=-2,NotTimed=-3; }
    // Designer-facing timing family. turn: grab after countdown moves. hybrid: timer + guaranteed move floor, the rival
    // acts only after the next move (nextMove). true: the rival acts the moment the timer runs out on a stable board
    // (immediate), floor may be 0. A triggered event uses hybrid or true timing once its condition is met.
    public static class RivalTiming { public const string Turn="turn",Hybrid="hybrid",True="true"; }
    public static class ZoneMode
    {
        public const string Fixed="fixed",Shrink="shrink",Replenish="replenish",Relocate="relocate";
        // A replacement cell is at most this Manhattan distance from the cell it replaces; farther ones are skipped,
        // so the zone keeps its shape and is never padded back to full size from across the board.
        public const int ReplenishReach=2;
    }
    public static class SaleRule
    {
        public const string Carry="carry",Discard="discard",Count="count",Items="items",Scheduled="sale",Early="sale-early",RescueEarly="early";
        public const int MaxTurn=64,MaxItems=16;
    }

    public sealed class State
    {
        public readonly string Board;
        public readonly int Turn, Stolen;
        public readonly Outcome Outcome;
        public readonly string Reason;
        private readonly Dictionary<char,int> remaining;
        public IReadOnlyDictionary<char,int> Remaining => remaining;
        // Per rival event: RivalStatus.Pending/Done, or the activation turn (>=0) of an active tracked event
        // (timed or chained). Null when the level has no tracked event, so legacy state keys are unchanged.
        internal readonly int[] Timed;
        public IReadOnlyList<int> TimedStatus => Timed;
        // Per rival event: turn at which it resolved, -1 before. Only for levels with chained events (rest needs it).
        internal readonly int[] Resolved;
        public IReadOnlyList<int> ResolvedTurns => Resolved;
        // FLASH SALE (levels with saleWaves only, else Carry and Limit are null): index of the next wave, items
        // waiting per column, and per column the most items it can ever hold again (stock now + supply still to come).
        internal readonly int SaleCursor;
        internal readonly string[] Carry;
        internal readonly int[] Limit;
        public int NextSaleWave => SaleCursor;
        public readonly int SaleCharge; // earned in the current wave only
        public IReadOnlyList<string> SaleCarry => Carry;
        // Adaptive zones and replacement warnings: the announced zone per event.
        internal readonly int[][] Zones;
        // The replacement warning's announcement turn per event (-1 if it has not moved).
        internal readonly int[] RetargetTurns;
        public int RetargetTurn(int eventIndex)=>RetargetTurns==null?-1:RetargetTurns[eventIndex];
        internal State(string board, Dictionary<char,int> goal, int turn, int stolen, Outcome outcome, string reason, int[] timed=null, int[] resolved=null,
            int saleCursor=0, string[] carry=null, int[] limit=null, int[][] zones=null,int[] retargetTurns=null,int saleCharge=0)
        { Board=board; remaining=new Dictionary<char,int>(goal); Turn=turn; Stolen=stolen; Outcome=outcome; Reason=reason; Timed=timed; Resolved=resolved;
          SaleCursor=saleCursor; SaleCharge=saleCharge; Carry=carry; Limit=limit; Zones=zones; RetargetTurns=retargetTurns; }
        internal Dictionary<char,int> CopyGoal() => new Dictionary<char,int>(remaining);
        internal string Key => Board+"|"+string.Join(",",remaining.OrderBy(k=>k.Key).Select(k=>k.Key+":"+k.Value))+"|"+Turn+"|"+Stolen+
            (Timed==null?"":"|"+string.Join(",",Timed))+(Resolved==null?"":"|r"+string.Join(",",Resolved))+
            (Carry==null?"":"|s"+SaleCursor+":"+SaleCharge+":"+string.Join("/",Carry))+
            (Zones==null?"":"|z"+string.Join("/",Zones.Select(z=>z==null?"-":string.Join(".",z))))+
            (RetargetTurns==null?"":"|n"+string.Join(",",RetargetTurns));

        // States are settled and swaps only exchange two occupied cells, so a column's item count only drops
        // (matches, grabs) or rises by a sale wave. Without a sale every empty cell is permanently empty. With a sale,
        // an empty cell at depth d (1 = bottom row) can only be filled again if its column can still reach d items:
        // Limit = items now + every item still able to land there. Limit never grows, so a stamp is never lifted.
        public bool IsSoldOut(int cell)
        {
            if(Board[cell]!='.')return false;
            if(Limit==null)return true;
            int columns=Limit.Length,rows=Board.Length/columns;
            return rows-cell/columns>Limit[cell%columns];
        }
        // Empty now, but a sale wave can still fill it (not stamped).
        public bool CanRestock(int cell)=>Board[cell]=='.'&&!IsSoldOut(cell);
    }

    public sealed class Frame
    {
        public readonly FrameKind Kind;
        public readonly string Board, Source;
        public readonly int[] Cells;
        // Only the first eligible player match of a move can emit a charge. The HUD uses these exact origins.
        public readonly int[] SaleChargeCells;
        public readonly char Target;
        public readonly IReadOnlyDictionary<char,int> Remaining, Counts;
        public readonly int Event; // rival event of a Grab/Miss frame, -1 otherwise
        internal Frame(FrameKind kind, char[] board, Dictionary<char,int> goal, string source, int[] cells=null, char target='.', Dictionary<char,int> counts=null, int rivalEvent=-1, int[] chargeCells=null)
        { Kind=kind; Board=new string(board); Remaining=new Dictionary<char,int>(goal); Source=source;
          SaleChargeCells=chargeCells??Array.Empty<int>(); Cells=cells??Array.Empty<int>(); Target=target; Counts=counts??new Dictionary<char,int>(); Event=rivalEvent; }
    }
    public sealed class TurnResult
    {
        public readonly bool Valid;
        public readonly State State;
        public readonly IReadOnlyList<Frame> Frames;
        internal TurnResult(bool valid, State state, List<Frame> frames=null)
        { Valid=valid; State=state; Frames=frames??new List<Frame>(); }
    }

    // Pure, deterministic reference port. No Unity APIs, animation or random state.
    public static partial class RuleEngine
    {
        // Item registry: one char per product, never renumbered (save data, level data and ITEM_xx sprites follow it).
        // T tomato, M milk, C cheese, E eggs, L lettuce, S steak (ITEM_01-06); Fresh Market 22/12/2026:
        // G grapes, R carrot, F fish, D chicken drumstick, B banana, O broccoli (ITEM_07-12). See ItemCatalog.
        public const string Items="TMCELSGRFDBO";
        public static int Index(Level l,int r,int c) => r>=1&&r<=l.rows&&c>=1&&c<=l.columns?(r-1)*l.columns+c-1:-1;
        public static int[] Matches(char[] b,int rows,int cols)
        {
            bool[] hits=null;
            int count=0;
            for(int r=0;r<rows;r++) for(int c=0;c<cols;c++)
            {
                int i=r*cols+c; char v=b[i]; if(v=='.') continue;
                if(c+2<cols&&IsLine(b,i,1,v)){Mark(i);Mark(i+1);Mark(i+2);}
                if(r+2<rows&&IsLine(b,i,cols,v)){Mark(i);Mark(i+cols);Mark(i+2*cols);}
                if(r+1<rows&&c+1<cols&&IsSquare(b,i,cols,v))
                {Mark(i);Mark(i+1);Mark(i+cols);Mark(i+cols+1);}
            }
            if(count==0)return Array.Empty<int>();
            var matches=new int[count];
            for(int i=0,j=0;i<hits.Length;i++)
                if(hits[i])matches[j++]=i;
            return matches;

            void Mark(int index)
            {
                hits=hits??new bool[rows*cols];
                if(hits[index])return;
                hits[index]=true;
                count++;
            }
        }
        private static bool IsLine(char[] board,int start,int step,char value)
            =>board[start]==value&&board[start+step]==value&&board[start+2*step]==value;
        private static bool IsSquare(char[] board,int start,int columns,char value)
            =>board[start]==value&&board[start+1]==value&&board[start+columns]==value&&board[start+columns+1]==value;

        private static bool HasMatchAt(char[] board,int rows,int columns,int row,int column)
        {
            char item=board[row*columns+column];
            // A new match on a stable board must contain one of the swapped cells.
            for(int c=Math.Max(0,column-2);c<=Math.Min(column,columns-3);c++)
                if(IsLine(board,row*columns+c,1,item))return true;
            for(int r=Math.Max(0,row-2);r<=Math.Min(row,rows-3);r++)
                if(IsLine(board,r*columns+column,columns,item))return true;
            for(int r=Math.Max(0,row-1);r<=Math.Min(row,rows-2);r++)
                for(int c=Math.Max(0,column-1);c<=Math.Min(column,columns-2);c++)
                    if(IsSquare(board,r*columns+c,columns,item))return true;
            return false;
        }
        public static char[] Gravity(char[] b,int rows,int cols)
        {
            var result=(char[])b.Clone();
            for(int c=0;c<cols;c++)
            {
                int w=rows-1;
                for(int r=rows-1;r>=0;r--)if(b[r*cols+c]!='.')result[w--*cols+c]=b[r*cols+c];
                while(w>=0)result[w--*cols+c]='.';
            }
            return result;
        }
        public static void Validate(Level l)
        {
            if(l==null||l.rows<4||l.rows>8||l.columns<4||l.columns>8||l.board==null||
               l.board.Length!=l.rows||l.board.Any(r=>r==null||r.Length!=l.columns||r.Any(c=>c!='.'&&!Items.Contains(c))))
                throw new ArgumentException("Invalid board");
            var b=string.Concat(l.board).ToCharArray();
            if(Matches(b,l.rows,l.columns).Length>0||!b.SequenceEqual(Gravity(b,l.rows,l.columns)))throw new ArgumentException("Initial board must be stable");
            if(l.goals==null||l.goals.Length==0||l.goals.Any(g=>g==null||g.item==null||g.item.Length!=1||!Items.Contains(g.item[0])||g.count<1)||
               l.goals.Select(g=>g.item).Distinct().Count()!=l.goals.Length)throw new ArgumentException("Invalid goals");
            var all=l.rivalEvents??Array.Empty<RivalEvent>();
            for(int k=0;k<all.Length;k++)
            {
                var e=all[k];
                if(e!=null&&(e.after<0||e.after>k||e.rest<0||e.rest>64||(e.after==0&&e.rest!=0)))throw new ArgumentException("Invalid rival chain");
                if(e==null||e.triggerTurn<0||e.countdown<(IsTimed(e)?0:1)||e.capacity<1||e.target==null||e.target.Length!=1||!Items.Contains(e.target[0])||
                   e.zone==null||e.zone.Length==0||e.zone.Any(p=>p==null||Index(l,p.row,p.column)<0)||
                   e.zone.Select(p=>Index(l,p.row,p.column)).Distinct().Count()!=e.zone.Length)throw new ArgumentException("Invalid rival event");
                if(e.legacyZone!=null&&(IsAdaptive(e)||e.legacyZone.Length==0||
                   e.legacyZone.Any(p=>p==null||Index(l,p.row,p.column)<0)||
                   e.legacyZone.Select(p=>Index(l,p.row,p.column)).Distinct().Count()!=e.legacyZone.Length))
                    throw new ArgumentException("Invalid legacy rival zone");
                if(e.previousZone!=null&&(IsAdaptive(e)||e.previousZone.Length==0||
                   e.previousZone.Any(p=>p==null||Index(l,p.row,p.column)<0)||
                   e.previousZone.Select(p=>Index(l,p.row,p.column)).Distinct().Count()!=e.previousZone.Length))
                    throw new ArgumentException("Invalid previous rival zone");
                bool timed=IsTimed(e);
                if(!timed&&!(string.IsNullOrEmpty(e.mode)||e.mode==RivalMode.Turn))throw new ArgumentException("Invalid rival mode");
                if(!timed&&(e.timerSeconds!=0||!string.IsNullOrEmpty(e.expiry)||!string.IsNullOrEmpty(e.activateItem)||e.activateCount!=0))
                    throw new ArgumentException("Timer fields need a timed rival mode");
                if(timed&&(e.timerSeconds<RivalMode.MinSeconds||e.timerSeconds>RivalMode.MaxSeconds||
                   !(string.IsNullOrEmpty(e.expiry)||e.expiry==RivalMode.NextMove||e.expiry==RivalMode.Immediate)))
                    throw new ArgumentException("Invalid rival timer");
                if(e.previousTimerSeconds!=0&&(!timed||e.previousTimerSeconds<RivalMode.MinSeconds||e.previousTimerSeconds>RivalMode.MaxSeconds))
                    throw new ArgumentException("Invalid previous rival timer");
                bool triggered=e.mode==RivalMode.Triggered;
                if(triggered&&(e.activateItem==null||e.activateItem.Length!=1||e.activateCount<1||
                   !l.goals.Any(g=>g.item==e.activateItem&&g.count>=e.activateCount)))throw new ArgumentException("Invalid rival activation");
                if(!triggered&&(!string.IsNullOrEmpty(e.activateItem)||e.activateCount!=0))throw new ArgumentException("Activation needs triggered mode");
                if(!(string.IsNullOrEmpty(e.zoneMode)||e.zoneMode==ZoneMode.Fixed||e.zoneMode==ZoneMode.Shrink||e.zoneMode==ZoneMode.Replenish||e.zoneMode==ZoneMode.Relocate))
                    throw new ArgumentException("Invalid zone mode");
                var alt=e.altZone??Array.Empty<Cell>();
                if(e.zoneMode==ZoneMode.Relocate?alt.Length==0||alt.Length>e.zone.Length||alt.Any(p=>p==null||Index(l,p.row,p.column)<0)||
                   alt.Select(p=>Index(l,p.row,p.column)).Distinct().Count()!=alt.Length:alt.Length!=0)
                    throw new ArgumentException("Invalid relocate zone");
            }
            if(!HasSale(l))
            {
                if(!string.IsNullOrEmpty(l.saleOverflow)||!string.IsNullOrEmpty(l.saleVisibility)||!string.IsNullOrEmpty(l.saleRescue))throw new ArgumentException("Sale fields need sale waves");
                return;
            }
            if(!(string.IsNullOrEmpty(l.saleOverflow)||l.saleOverflow==SaleRule.Carry||l.saleOverflow==SaleRule.Discard)||
               !(string.IsNullOrEmpty(l.saleVisibility)||l.saleVisibility==SaleRule.Count||l.saleVisibility==SaleRule.Items)||
               !(string.IsNullOrEmpty(l.saleRescue)||l.saleRescue==SaleRule.RescueEarly))
                throw new ArgumentException("Invalid sale options");
            for(int w=0;w<l.saleWaves.Length;w++)
            {
                var wave=l.saleWaves[w];
                if(wave==null||wave.turn<1||wave.turn>SaleRule.MaxTurn||(w>0&&wave.turn<=l.saleWaves[w-1].turn)||
                   wave.drops==null||wave.drops.Length==0||wave.drops.Any(d=>d==null||d.column<1||d.column>l.columns||
                   string.IsNullOrEmpty(d.items)||d.items.Length>SaleRule.MaxItems||d.items.Any(c=>!Items.Contains(c)))||
                   wave.drops.Select(d=>d.column).Distinct().Count()!=wave.drops.Length)
                    throw new ArgumentException("Invalid sale wave");
            }
            // The first wave is reached by playing; a dead initial board would need an unannounced sale at load.
            if(!FindMoves(l,b))throw new ArgumentException("Sale level needs a valid first move");
        }
        // Deep copies used by authoring tools (all rival, zone and sale fields).
        public static RivalEvent CloneEvent(RivalEvent e)=>new RivalEvent{triggerTurn=e.triggerTurn,countdown=e.countdown,capacity=e.capacity,target=e.target,
            zone=(e.zone??Array.Empty<Cell>()).Select(p=>new Cell{row=p.row,column=p.column}).ToArray(),mode=e.mode,timerSeconds=e.timerSeconds,previousTimerSeconds=e.previousTimerSeconds,
            expiry=e.expiry,activateItem=e.activateItem,activateCount=e.activateCount,after=e.after,rest=e.rest,zoneMode=e.zoneMode,
            altZone=e.altZone==null?null:e.altZone.Select(p=>new Cell{row=p.row,column=p.column}).ToArray(),
            legacyZone=e.legacyZone?.Select(p=>new Cell{row=p.row,column=p.column}).ToArray(),
            previousZone=e.previousZone?.Select(p=>new Cell{row=p.row,column=p.column}).ToArray()};
        public static SaleWave[] CloneWaves(SaleWave[] waves)=>waves?.Select(w=>new SaleWave{turn=w.turn,
            drops=(w.drops??Array.Empty<SaleDrop>()).Select(d=>new SaleDrop{column=d.column,items=d.items}).ToArray()}).ToArray();
        public static bool HasSale(Level l)=>l?.saleWaves!=null&&l.saleWaves.Length>0;
        public static bool IsAdaptive(RivalEvent e)=>e!=null&&(e.zoneMode==ZoneMode.Replenish||e.zoneMode==ZoneMode.Relocate);
        private static bool HasAdaptive(Level l)=>(l.rivalEvents??Array.Empty<RivalEvent>()).Any(IsAdaptive);
        public static bool IsTimed(RivalEvent e)=>e!=null&&(e.mode==RivalMode.Time||e.mode==RivalMode.Triggered);
        public static bool IsImmediate(RivalEvent e)=>IsTimed(e)&&e.expiry==RivalMode.Immediate;
        public static bool IsTriggered(RivalEvent e)=>e!=null&&e.mode==RivalMode.Triggered;
        public static bool IsChained(RivalEvent e)=>e!=null&&e.after>0;
        // Tracked events keep their activation in State.Timed: timed events, chained events of any mode, and adaptive
        // zones (their zone is decided at activation).
        public static bool IsTracked(RivalEvent e)=>IsTimed(e)||IsChained(e)||IsAdaptive(e);
        public static string Timing(RivalEvent e)=>!IsTimed(e)?RivalTiming.Turn:IsImmediate(e)?RivalTiming.True:RivalTiming.Hybrid;
        private static bool HasTracked(Level l)=>(l.rivalEvents??Array.Empty<RivalEvent>()).Any(IsTracked);
        private static bool HasChain(Level l)=>(l.rivalEvents??Array.Empty<RivalEvent>()).Any(IsChained);
        // Turn of activation for a timed event (>=0), or RivalStatus.Pending/Done. Turn events use their fixed window.
        public static int Activation(Level l,State s,int eventIndex)
        {
            var e=l.rivalEvents[eventIndex];
            if(!IsTracked(e))
            {
                int start=s.RetargetTurn(eventIndex)>=0?s.RetargetTurn(eventIndex):e.triggerTurn;
                return s.Turn<start?RivalStatus.Pending:s.Turn<start+e.countdown?start:RivalStatus.Done;
            }
            return s.Timed[eventIndex];
        }
        private static int WarningMoves(RivalEvent e,int retargetTurn)=>retargetTurn>=0?Math.Max(1,e.countdown):e.countdown;
        // Earliest turn after which the rival may act (equal to the grab turn for turn mode, the floor for timed modes).
        public static int FloorDue(Level l,State s,RivalEvent e)
        {
            int k=EventIndex(l,e),a=Activation(l,s,k);
            return a>=0?a+WarningMoves(e,s.RetargetTurn(k)):a==RivalStatus.Done?s.Turn:int.MaxValue;
        }
        // Valid moves still guaranteed before the rival can act.
        public static int FloorMovesLeft(Level l,State s,RivalEvent e)=>Math.Max(0,FloorDue(l,s,e)-s.Turn);
        // Threat announced or upcoming and not yet executed.
        public static bool ThreatPending(Level l,State s,RivalEvent e)=>Activation(l,s,EventIndex(l,e))!=RivalStatus.Done;
        public static int EventIndex(Level l,RivalEvent e)=>l.rivalEvents==null?-1:Array.IndexOf(l.rivalEvents,e);
        private static int[] BaseZone(Level l,RivalEvent e,IEnumerable<Cell> cells=null)
            =>(cells??e.zone).Select(p=>Index(l,p.row,p.column)).OrderBy(k=>k).ToArray();
        // Cells the rival of event k reaches in state s (board indices, ascending). Adaptive events use the zone fixed
        // at activation; shrink drops SOLD OUT cells from the display (they never hold an item, so grabs are unchanged).
        public static int[] Zone(Level l,State s,int k)
        {
            var e=l.rivalEvents[k];
            var zone=s.Zones?[k]??BaseZone(l,e);
            return e.zoneMode==ZoneMode.Shrink?zone.Where(i=>!s.IsSoldOut(i)).ToArray():zone;
        }
        public static int[] Zone(Level l,State s,RivalEvent e)=>Zone(l,s,EventIndex(l,e));

        // Shift the same footprint to the nearest stocked shelf. Prefer more stocked cells at
        // equal distance; the choice depends on occupancy and geometry only, never grocery types or goals.
        private static int[] ReplacementZone(Level l,char[] board,int[] reference)
        {
            int minRow=reference.Min(i=>i/l.columns),maxRow=reference.Max(i=>i/l.columns);
            int minCol=reference.Min(i=>i%l.columns),maxCol=reference.Max(i=>i%l.columns);
            int[] best=Array.Empty<int>();
            var bestKey=(Distance:int.MaxValue,Count:0,Column:int.MaxValue,Row:int.MaxValue,Offset:int.MaxValue);
            for(int dr=-minRow;dr<l.rows-maxRow;dr++)
            for(int dc=-minCol;dc<l.columns-maxCol;dc++)
            {
                var candidate=reference.Select(i=>i+dr*l.columns+dc).Where(i=>board[i]!='.').ToArray();
                var key=(Math.Abs(dr)+Math.Abs(dc),-candidate.Length,Math.Abs(dc),dr,dc);
                if(candidate.Length>0&&key.CompareTo(bestKey)<0){best=candidate;bestKey=key;}
            }
            if(best.Length>0)return best.OrderBy(i=>i).ToArray();
            // A sparse footprint spanning the board may have no valid translation onto stock.
            return Enumerable.Range(0,board.Length).Where(i=>board[i]!='.')
                .OrderBy(i=>reference.Min(c=>Math.Abs(i/l.columns-c/l.columns)+Math.Abs(i%l.columns-c%l.columns)))
                .ThenBy(i=>i).Take(1).ToArray();
        }
        private static bool TryRetarget(Level l,Work w,int k)
        {
            if(w.RetargetTurns!=null&&w.RetargetTurns[k]>=0)return false;
            var e=l.rivalEvents[k];
            var original=BaseZone(l,e);
            var current=w.Zones?[k]??original;
            if(current.Any(i=>w.B[i]!='.'))return false;
            var replacement=ReplacementZone(l,w.B,current.Length>0?current:original);
            if(replacement.Length==0)return false;
            if(w.RetargetTurns==null)w.RetargetTurns=Enumerable.Repeat(-1,l.rivalEvents.Length).ToArray();
            if(w.Zones==null)w.Zones=new int[l.rivalEvents.Length][];
            w.RetargetTurns[k]=w.Turn;
            w.Zones[k]=replacement;
            if(IsTracked(e))w.Timed[k]=w.Turn;
            return true;
        }
        private static void RetargetEmptyWarnings(Level l,Work w)
        {
            if(w.Turn==0||Won(w.G))return;
            var events=l.rivalEvents??Array.Empty<RivalEvent>();
            for(int k=0;k<events.Length;k++)
            {
                var e=events[k];
                int start=w.RetargetTurns!=null&&w.RetargetTurns[k]>=0?w.RetargetTurns[k]:e.triggerTurn;
                bool active=IsTracked(e)?w.Timed[k]>=0:w.Turn>=start&&w.Turn<start+e.countdown;
                if(active)TryRetarget(l,w,k);
            }
        }
        // Authoring preview: the zone event k would get if it were announced on this board now.
        public static int[] ZonePreview(Level l,State s,int k)=>IsAdaptive(l.rivalEvents[k])
            ?ResolveZone(l,l.rivalEvents[k],s.Board.ToCharArray(),Limits(l,s.Board.ToCharArray(),s.SaleCursor,s.Carry)):Zone(l,s,k);
        private static bool SoldOut(Level l,char[] b,int[] limit,int i)=>b[i]=='.'&&(limit==null||l.rows-i/l.columns>limit[i%l.columns]);
        // Deterministic and item-blind: the rival never looks at which groceries sit where when its zone adapts.
        // Every adaptive zone, when announced: no SOLD OUT cell, never more cells than the authored zone (capacity is
        // the event's own and never changes); it is stored at activation and kept for the whole countdown.
        private static int[] ResolveZone(Level l,RivalEvent e,char[] b,int[] limit)
        {
            var zone=BaseZone(l,e);
            if(!IsAdaptive(e))return zone;
            var kept=zone.Where(i=>!SoldOut(l,b,limit,i)).ToList();
            if(kept.Count==zone.Length)return zone;
            if(e.zoneMode==ZoneMode.Relocate)
            {
                // Move only once at least half of the zone is gone; otherwise keep what is left (no SOLD OUT cell).
                if((zone.Length-kept.Count)*2>=zone.Length)
                {
                    var alt=BaseZone(l,e,e.altZone).Where(i=>!SoldOut(l,b,limit,i)).Take(zone.Length).ToArray();
                    if(alt.Length>0)return alt;
                }
                return kept.ToArray();
            }
            // Replenish: each SOLD OUT cell is swapped for the nearest cell within reach that is not SOLD OUT and not
            // already in the zone. Stocked cells come first (the rival goes where goods are); an empty cell that can
            // still be restocked is only a fallback. Item types are never looked at.
            foreach(int gone in zone.Where(i=>SoldOut(l,b,limit,i)))
            {
                int gr=gone/l.columns,gc=gone%l.columns,best=-1;(int,int,int,int,int) bestKey=(int.MaxValue,0,0,0,0);
                for(int i=0;i<b.Length;i++)
                {
                    if(SoldOut(l,b,limit,i)||kept.Contains(i))continue;
                    int r=i/l.columns,c=i%l.columns,d=Math.Abs(r-gr)+Math.Abs(c-gc);
                    if(d>ZoneMode.ReplenishReach)continue;
                    var key=(b[i]=='.'?1:0,d,Math.Abs(c-gc),r,c);
                    if(key.CompareTo(bestKey)<0){bestKey=key;best=i;}
                }
                if(best>=0)kept.Add(best);
            }
            return kept.OrderBy(i=>i).ToArray();
        }
        // Remaining sale supply per column that can still land (discard keeps at most one column-height per drop).
        private static int[] Limits(Level l,char[] b,int cursor,string[] carry)
        {
            if(carry==null)return null;
            var limit=new int[l.columns];
            bool discard=l.saleOverflow==SaleRule.Discard;
            for(int c=0;c<l.columns;c++)
            {
                int n=carry[c].Length;
                for(int r=0;r<l.rows;r++)if(b[r*l.columns+c]!='.')n++;
                for(int w=cursor;w<l.saleWaves.Length;w++)
                    foreach(var d in l.saleWaves[w].drops)if(d.column-1==c)n+=discard?Math.Min(l.rows,d.items.Length):d.items.Length;
                limit[c]=Math.Min(l.rows,n);
            }
            return limit;
        }
        // Items still to come (carry + remaining waves), an upper bound: whether they land depends on play.
        public static Dictionary<char,int> SaleSupply(Level l,State s)
        {
            var supply=new Dictionary<char,int>();
            if(!HasSale(l))return supply;
            foreach(var x in s.Carry)foreach(char c in x)supply[c]=supply.TryGetValue(c,out int n)?n+1:1;
            for(int w=s.SaleCursor;w<l.saleWaves.Length;w++)
                foreach(var d in l.saleWaves[w].drops)
                    foreach(char c in l.saleOverflow==SaleRule.Discard?d.items.Substring(0,Math.Min(l.rows,d.items.Length)):d.items)
                        supply[c]=supply.TryGetValue(c,out int n)?n+1:1;
            return supply;
        }
        public static int SaleWavesLeft(Level l,State s)=>HasSale(l)?l.saleWaves.Length-s.SaleCursor:0;
        // Qualifying moves until the next scheduled wave, or -1 when no wave is left.
        // Authored wave.turn values are cumulative. A rescue starts a fresh span, never banks free energy.
        private static int ChargeCost(Level l,int index)=>l.saleWaves[index].turn-(index==0?0:l.saleWaves[index-1].turn);
        public static int SaleMovesLeft(Level l,State s)=>SaleWavesLeft(l,s)>0?Math.Max(0,ChargeCost(l,s.SaleCursor)-s.SaleCharge):-1;
        public static float SaleProgress(Level l,State s)=>SaleWavesLeft(l,s)>0?(float)s.SaleCharge/ChargeCost(l,s.SaleCursor):0f;
        // Timed event active, floor reached and timer state irrelevant: Expire would act now.
        public static bool CanExpire(Level l,State s,int eventIndex)
        {
            var e=l.rivalEvents[eventIndex];
            return s.Outcome==Outcome.Playing&&IsImmediate(e)&&s.Timed[eventIndex]>=0&&
                s.Turn-s.Timed[eventIndex]>=WarningMoves(e,s.RetargetTurn(eventIndex));
        }
        public static List<Move> ValidMoves(Level l,string board)
        {
            var result=new List<Move>();
            var cells=board.ToCharArray();
            // Retain whole-board matching for callers inspecting an unresolved board.
            bool stable=Matches(cells,l.rows,l.columns).Length==0;
            FindMoves(l,cells,result,stable);
            return result;
        }
        private static bool FindMoves(Level level,char[] board,List<Move> moves=null,bool stable=true)
        {
            int rows=level.rows,columns=level.columns;
            for(int row=0;row<rows;row++)
                for(int col=0;col<columns;col++)
                {
                    if(col+1<columns&&Test(row,col,row,col+1)&&moves==null)return true;
                    if(row+1<rows&&Test(row,col,row+1,col)&&moves==null)return true;
                }
            return moves!=null&&moves.Count>0;

            bool Test(int row,int col,int nextRow,int nextCol)
            {
                int from=row*columns+col,to=nextRow*columns+nextCol;
                char first=board[from],second=board[to];
                if(first=='.'||second=='.'||first==second)return false;
                board[from]=second;board[to]=first;
                bool valid=stable
                    ?HasMatchAt(board,rows,columns,row,col)||HasMatchAt(board,rows,columns,nextRow,nextCol)
                    :Matches(board,rows,columns).Length>0;
                board[from]=first;board[to]=second;
                if(valid&&moves!=null)moves.Add(new Move(row+1,col+1,nextRow+1,nextCol+1));
                return valid;
            }
        }
        private static bool Won(Dictionary<char,int> g)=>g.Values.All(v=>v==0);
        // Mutable working copy of a turn: board, goals and every piece of state the next turns depend on.
        private sealed class Work
        {
            public char[] B; public Dictionary<char,int> G; public int Turn,Stolen,Cursor,Charge; public int[] Timed,Resolved,RetargetTurns; public string[] Carry; public int[][] Zones;
            public Work(State s)
            {
                B=s.Board.ToCharArray();G=s.CopyGoal();Turn=s.Turn;Stolen=s.Stolen;Cursor=s.SaleCursor;Charge=s.SaleCharge;
                Timed=s.Timed==null?null:(int[])s.Timed.Clone();Resolved=s.Resolved==null?null:(int[])s.Resolved.Clone();
                Carry=s.Carry==null?null:(string[])s.Carry.Clone();Zones=s.Zones==null?null:(int[][])s.Zones.Clone();
                RetargetTurns=s.RetargetTurns==null?null:(int[])s.RetargetTurns.Clone();
            }
            public Work(){}
        }
        private static State Verdict(Level l,Work w)
        {
            char[] b=w.B;var g=w.G;
            string board=new string(b);
            int[] limit=Limits(l,b,w.Cursor,w.Carry);
            State Make(Outcome o,string reason)=>new State(board,g,w.Turn,w.Stolen,o,reason,w.Timed,w.Resolved,w.Cursor,w.Carry,limit,w.Zones,w.RetargetTurns,w.Charge);
            if(Won(g))return Make(Outcome.Win,null);
            // A sale level only loses on stock when even every item still to come could not cover the list.
            var supply=w.Carry==null?null:SaleSupply(l,Make(Outcome.Playing,null));
            if(g.Any(p=>b.Count(c=>c==p.Key)+(supply!=null&&supply.TryGetValue(p.Key,out int n)?n:0)<p.Value))return Make(Outcome.Lose,"stock");
            if(!FindMoves(l,b))return Make(Outcome.Lose,"dead-board");
            return Make(Outcome.Playing,null);
        }
        // End of every transition: announce what activates on the settled board (adaptive zones are fixed here), and
        // if no move is left while sale waves remain and the GD opted in (saleRescue "early"), bring the next wave forward;
        // otherwise a dead board loses like on any level (generators keep sale levels free of deadlocks before the sale).
        private static State Finish(Level l,Work w,List<Frame> frames,int era=RivalEra.Current)
        {
            while(!Won(w.G))
            {
                if(w.Timed!=null)Activate(l,w);
                if(w.Carry==null||l.saleRescue!=SaleRule.RescueEarly||w.Cursor>=l.saleWaves.Length||FindMoves(l,w.B))break;
                FireWave(l,w,frames,SaleRule.Early);
            }
            if(era>=RivalEra.Retarget)RetargetEmptyWarnings(l,w);
            return Verdict(l,w);
        }
        public static State Start(Level l)
        {
            Validate(l);
            var w=new Work{B=string.Concat(l.board).ToCharArray(),G=l.goals.ToDictionary(x=>x.item[0],x=>x.count)};
            if(HasChain(l))w.Resolved=Enumerable.Repeat(-1,l.rivalEvents.Length).ToArray();
            if(HasSale(l))w.Carry=Enumerable.Repeat("",l.columns).ToArray();
            if(HasAdaptive(l))w.Zones=new int[l.rivalEvents.Length][];
            if(HasTracked(l))w.Timed=l.rivalEvents.Select(e=>IsTracked(e)?RivalStatus.Pending:RivalStatus.NotTimed).ToArray();
            return Finish(l,w,null);
        }
        // Tracked events activate after the turn that meets their condition (never mid-cascade).
        private static void Activate(Level l,Work w)
        {
            int[] timed=w.Timed,resolved=w.Resolved;int turn=w.Turn;var g=w.G;
            for(int k=0;k<timed.Length;k++)
            {
                var e=l.rivalEvents[k];
                if(timed[k]!=RivalStatus.Pending||turn<e.triggerTurn)continue;
                if(e.after>0&&(resolved[e.after-1]<0||turn<resolved[e.after-1]+e.rest))continue;
                if(e.mode==RivalMode.Triggered)
                {
                    char item=e.activateItem[0];
                    int goal=l.goals.First(x=>x.item[0]==item).count;
                    if(goal-g[item]<e.activateCount)continue;
                }
                timed[k]=turn;
                if(IsAdaptive(e))w.Zones[k]=ResolveZone(l,e,w.B,Limits(l,w.B,w.Cursor,w.Carry));
            }
        }
        public static RivalEvent[] Warnings(Level l,State s)
        {
            if(s.Outcome!=Outcome.Playing||l.rivalEvents==null)return Array.Empty<RivalEvent>();
            var list=new List<RivalEvent>();
            for(int k=0;k<l.rivalEvents.Length;k++)if(Activation(l,s,k)>=0)list.Add(l.rivalEvents[k]);
            return list.ToArray();
        }

        private static char[] Resolve(Level l,char[] b,Dictionary<char,int> g,List<Frame> frames,string source,int[] matches=null,Work charging=null)
        {
            matches=matches??Matches(b,l.rows,l.columns);
            while(matches.Length>0)
            {
                // Read the goal snapshot BEFORE removing any cell. Surplus in the same match stays
                // with the list. A later cascade sees the new remaining counts.
                int[] origins=null;
                if(charging!=null)
                {
                    foreach(int i in matches)
                    {
                        if(g.TryGetValue(b[i],out int need)&&need>0)continue;
                        charging.Charge++;
                        charging=null;
                        if(frames!=null)origins=matches.Where(j=>!g.TryGetValue(b[j],out int left)||left==0).ToArray();
                        break;
                    }
                }
                var counts=frames==null?null:new Dictionary<char,int>();
                foreach(int i in matches)
                {
                    char item=b[i];
                    if(counts!=null)counts[item]=counts.TryGetValue(item,out int count)?count+1:1;
                    if(g.TryGetValue(item,out int remaining))g[item]=Math.Max(0,remaining-1);
                    b[i]='.';
                }
                frames?.Add(new Frame(FrameKind.Match,b,g,source,matches,counts:counts,chargeCells:origins));
                b=Gravity(b,l.rows,l.columns);
                frames?.Add(new Frame(FrameKind.Gravity,b,g,source));
                matches=Matches(b,l.rows,l.columns);
            }
            return b;
        }
        // Fires the next sale wave on a settled board: carried items first, then this wave's, into each column's empty
        // cells from the lowest up; never onto an item. Restock cascades collect for the player.
        private static void FireWave(Level l,Work w,List<Frame> frames,string source)
        {
            var wave=l.saleWaves[w.Cursor++];
            w.Charge=0;
            bool keep=l.saleOverflow!=SaleRule.Discard&&w.Cursor<l.saleWaves.Length;
            var queue=(string[])w.Carry.Clone();
            foreach(var d in wave.drops)queue[d.column-1]+=d.items;
            var landed=new List<int>();var counts=frames==null?null:new Dictionary<char,int>();
            for(int c=0;c<l.columns;c++)
            {
                string q=queue[c];int empty=0;
                while(empty<l.rows&&w.B[empty*l.columns+c]=='.')empty++;
                int n=Math.Min(empty,q.Length);
                for(int k=0;k<n;k++)
                {
                    int i=(empty-1-k)*l.columns+c;w.B[i]=q[k];landed.Add(i);
                    if(counts!=null)counts[q[k]]=counts.TryGetValue(q[k],out int x)?x+1:1;
                }
                w.Carry[c]=keep?q.Substring(n):"";
            }
            landed.Sort();
            frames?.Add(new Frame(FrameKind.Sale,w.B,w.G,source,landed.ToArray(),counts:counts));
            w.B=Resolve(l,w.B,w.G,frames,SaleRule.Scheduled);
        }
        // timerExpired[k]: whether timed event k's timer had run out when this move was input.
        // Null means "expired" for every event: the worst-case timing, identical to turn mode with countdown = floor.
        public static TurnResult Play(Level l,State s,Move m,IReadOnlyList<bool> timerExpired=null)
        {
            var frames=new List<Frame>();
            var next=Advance(l,s,m,frames,timerExpired);
            return new TurnResult(next!=null,next??s,frames);
        }
        // An immediate-expiry timer ran out while the board was idle: the rival acts now, without a player move.
        public static TurnResult Expire(Level l,State s,int eventIndex)
        {
            var frames=new List<Frame>();
            var next=ExpireState(l,s,eventIndex,frames);
            return new TurnResult(next!=null,next??s,frames);
        }
        internal static State ExpireState(Level l,State s,int eventIndex,List<Frame> frames=null,int era=-1)
        {
            if(era<0)era=l.AnalyzePriorRetarget?RivalEra.PriorRetarget:RivalEra.Current;
            if(eventIndex<0||l.rivalEvents==null||eventIndex>=l.rivalEvents.Length||!CanExpire(l,s,eventIndex))return null;
            var w=new Work(s);
            if(era>=RivalEra.Retarget&&TryRetarget(l,w,eventIndex))return Finish(l,w,frames,era);
            w.Timed[eventIndex]=RivalStatus.Done;if(w.Resolved!=null)w.Resolved[eventIndex]=s.Turn;
            Grab(l,eventIndex,w,frames,era);
            return Finish(l,w,frames,era);
        }
        private static void Grab(Level l,int k,Work w,List<Frame> frames,int era)
        {
            var e=l.rivalEvents[k];char target=e.target[0];var b=w.B;bool legacyRival=era==RivalEra.Capacity;
            var authored=era==RivalEra.Capacity?e.legacyZone??e.previousZone:era==RivalEra.FirstTakeAll?e.previousZone:null;
            var zone=w.Zones?[k]??BaseZone(l,e,authored);
            var cells=legacyRival?zone.Where(i=>b[i]==target).Take(e.capacity).ToArray():
                zone.Where(i=>b[i]!='.').ToArray();
            var counts=frames==null||cells.Length==0?null:
                cells.GroupBy(i=>b[i]).ToDictionary(g=>g.Key,g=>g.Count());
            foreach(int i in cells)b[i]='.';w.Stolen+=cells.Length;
            frames?.Add(new Frame(cells.Length>0?FrameKind.Grab:FrameKind.Miss,b,w.G,"rival",cells,target,counts,k));
            if(cells.Length>0){b=Gravity(b,l.rows,l.columns);frames?.Add(new Frame(FrameKind.Gravity,b,w.G,"rival"));w.B=Resolve(l,b,w.G,frames,"rival");}
        }
        // Order of one valid move: player swap + cascade, win check, due rival grabs (+ cascade), due sale wave
        // (+ cascade), then Finish: activations on the settled board (next zones), deadlock sale, verdict.
        internal static State Advance(Level l,State s,Move m,List<Frame> frames=null,IReadOnlyList<bool> timerExpired=null,int era=-1)
        {
            if(era<0)era=l.AnalyzePriorRetarget?RivalEra.PriorRetarget:RivalEra.Current;
            if(s.Outcome!=Outcome.Playing||m==null)return null;
            int i=Index(l,m.r1,m.c1),j=Index(l,m.r2,m.c2);
            if(i<0||j<0||Math.Abs(m.r1-m.r2)+Math.Abs(m.c1-m.c2)!=1||s.Board[i]=='.'||s.Board[j]=='.'||s.Board[i]==s.Board[j])return null;
            var w=new Work(s);var b=w.B;char t=b[i];b[i]=b[j];b[j]=t;
            var matches=Matches(b,l.rows,l.columns);
            if(matches.Length==0)return null;
            frames?.Add(new Frame(FrameKind.Swap,b,w.G,"player",new[]{i,j}));
            bool canCharge=SaleWavesLeft(l,s)>0;
            w.B=Resolve(l,b,w.G,frames,"player",matches,canCharge&&!l.AnalyzePriorRetarget?w:null);
            if(canCharge&&l.AnalyzePriorRetarget)w.Charge++; // archived fixtures with turn-based waves
            w.Turn=s.Turn+1;
            int turn=w.Turn;int[] timed=w.Timed;
            var events=l.rivalEvents??Array.Empty<RivalEvent>();
            if(!Won(w.G))for(int k=0;k<events.Length;k++)
            {
                var e=events[k];
                int retarget=w.RetargetTurns==null?-1:w.RetargetTurns[k];
                int warningMoves=WarningMoves(e,retarget);
                if(!IsTracked(e)){if(turn!=(retarget>=0?retarget:e.triggerTurn)+warningMoves)continue;}
                else if(!IsTimed(e))
                {
                    // Chained or adaptive turn event: exactly countdown moves after its activation.
                    if(timed[k]<0||turn-timed[k]<warningMoves)continue;
                }
                else
                {
                    bool expired=timerExpired==null||(k<timerExpired.Count&&timerExpired[k]);
                    if(timed[k]<0||turn-timed[k]<warningMoves||!expired)continue;
                }
                // All goods were rescued: announce a replacement warning instead of grabbing outside the old zone.
                if(era>=RivalEra.Retarget&&TryRetarget(l,w,k))continue;
                if(IsTracked(e))timed[k]=RivalStatus.Done;
                if(w.Resolved!=null)w.Resolved[k]=turn;
                Grab(l,k,w,frames,era);
                if(Won(w.G))break;
            }
            while(w.Carry!=null&&!Won(w.G)&&w.Cursor<l.saleWaves.Length&&w.Charge>=ChargeCost(l,w.Cursor))
                FireWave(l,w,frames,SaleRule.Scheduled);
            return Finish(l,w,frames,era);
        }
    }

    // Which rival rule and zone a replayed step uses (AttemptReplay). New play always uses Current.
    internal static class RivalEra
    {
        public const int Capacity=0;      // before 13/12/2026: target only, up to capacity, legacyZone ?? previousZone ?? zone
        public const int FirstTakeAll=1;  // take-all rule on the zones before the follow-up retune (previousZone ?? zone)
        public const int PriorRetarget=2; // fixed warning through the end of each event
        public const int Retarget=3;
        public const int Current=Retarget;
    }

    public sealed class SearchResult
    {
        public string Status; public int States,WinningTerminalStates,ValidFirstMoves;
        public int? MinMoves; public Move[] Solution; public int[] WinningStealCounts;
    }
    public static class Solver
    {
        public static SearchResult Solve(Level l,State initial=null,int budget=100000)
            =>Search(l,initial,budget,false).Single();

        // A null step lets a caller pause between transitions. Full reports exhaust the same BFS.
        internal static IEnumerable<SearchResult> Search(Level l,State initial,int budget,bool stopAtFirstWin)
        {
            if(budget<1)throw new ArgumentOutOfRangeException(nameof(budget));
            initial=initial??RuleEngine.Start(l);
            var queue=new List<(State State,int Parent,Move Move,int Depth)>{(initial,-1,null,0)};
            var seen=new HashSet<string>{initial.Key};
            var steals=new HashSet<int>();
            var firstMoves=RuleEngine.ValidMoves(l,initial.Board);
            var result=new SearchResult{ValidFirstMoves=firstMoves.Count};
            for(int k=0;k<queue.Count;k++)
            {
                var node=queue[k];
                var s=node.State;
                if(s.Outcome==Outcome.Win)
                {
                    RecordWin(k);
                    if(stopAtFirstWin){yield return Complete("solvable");yield break;}
                    continue;
                }
                if(s.Outcome==Outcome.Lose)continue;
                var moves=k==0?firstMoves:RuleEngine.ValidMoves(l,s.Board);
                foreach(var move in moves)
                {
                    var next=RuleEngine.Advance(l,s,move);
                    if(seen.Add(next.Key))
                    {
                        if(queue.Count>=budget){yield return Complete("unknown");yield break;}
                        queue.Add((next,k,move,node.Depth+1));
                        if(stopAtFirstWin&&next.Outcome==Outcome.Win)
                        {
                            RecordWin(queue.Count-1);
                            yield return Complete("solvable");
                            yield break;
                        }
                    }
                    if(stopAtFirstWin)yield return null;
                }
            }
            yield return Complete(result.WinningTerminalStates>0?"solvable":"unsolvable");

            void RecordWin(int index)
            {
                result.WinningTerminalStates++;
                steals.Add(queue[index].State.Stolen);
                if(result.Solution!=null)return;
                var path=new Move[queue[index].Depth];
                for(int i=path.Length-1;i>=0;i--)
                {
                    var node=queue[index];
                    path[i]=node.Move;
                    index=node.Parent;
                }
                result.Solution=path;
                result.MinMoves=path.Length;
            }

            SearchResult Complete(string status)
            {
                result.Status=status;
                result.States=queue.Count;
                result.WinningStealCounts=steals.OrderBy(x=>x).ToArray();
                return result;
            }
        }
    }
}
