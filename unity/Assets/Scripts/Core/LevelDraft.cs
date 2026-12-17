using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // Editor session owns a detached level draft; never mutates canonical fixtures.
    public sealed class LevelDraft
    {
        private Level draft;
        private readonly Stack<Level> edits=new Stack<Level>();
        private readonly Stack<State> history=new Stack<State>();
        private readonly List<Move> moves=new List<Move>();
        public Level Snapshot()=>Clone(draft);
        public State Current {get;private set;}
        public TurnResult LastTurn {get;private set;}
        public IReadOnlyList<Move> PlayedMoves=>moves.Select(CloneMove).ToArray();
        public bool CanUndoEdit=>edits.Count>0;
        public bool CanUndoMove=>history.Count>0;
        public bool IsPlaying=>Current!=null;

        public LevelDraft(Level source){draft=Clone(source??throw new ArgumentNullException(nameof(source)));}
        private static Move CloneMove(Move m)=>new Move(m.r1,m.c1,m.r2,m.c2);
        public static Level Clone(Level l)
        {
            return new Level{
                id=l.id,name=l.name,designIntent=l.designIntent,rows=l.rows,columns=l.columns,difficultyClass=l.difficultyClass,
                board=(string[])l.board.Clone(),
                goals=(l.goals??Array.Empty<Goal>()).Select(g=>new Goal{item=g.item,count=g.count}).ToArray(),
                rivalEvents=(l.rivalEvents??Array.Empty<RivalEvent>()).Select(RuleEngine.CloneEvent).ToArray(),
                saleWaves=RuleEngine.CloneWaves(l.saleWaves),saleOverflow=l.saleOverflow,saleVisibility=l.saleVisibility,saleRescue=l.saleRescue,
                expectedSolution=(l.expectedSolution??Array.Empty<Move>()).Select(CloneMove).ToArray(),
                verification=l.verification==null?null:new Verification{
                    states=l.verification.states,winningTerminalStates=l.verification.winningTerminalStates,
                    minMoves=l.verification.minMoves,validFirstMoves=l.verification.validFirstMoves,
                    winningStealCounts=(int[])(l.verification.winningStealCounts??Array.Empty<int>()).Clone()}
            };
        }
        private void Edit(Action change)
        {
            if(IsPlaying)throw new InvalidOperationException("Stop simulation before editing.");
            edits.Push(Clone(draft));change();
            draft.expectedSolution=Array.Empty<Move>();draft.verification=null;
        }
        public void SetCell(int row,int col,char item)
        {
            if(RuleEngine.Index(draft,row,col)<0||item!='.'&&!RuleEngine.Items.Contains(item))throw new ArgumentException("Invalid cell");
            if(draft.board[row-1][col-1]==item)return;
            Edit(()=>{var chars=draft.board[row-1].ToCharArray();chars[col-1]=item;draft.board[row-1]=new string(chars);});
        }
        public void Resize(int rows,int cols)
        {
            if(rows<4||rows>8||cols<4||cols>8)throw new ArgumentException("Board size 4–8 only.");
            if(rows==draft.rows&&cols==draft.columns)return;
            Edit(()=>{
                var board=Enumerable.Range(0,rows).Select(r=>new string(Enumerable.Range(0,cols)
                    .Select(c=>r<draft.rows&&c<draft.columns?draft.board[r][c]:'.').ToArray())).ToArray();
                draft.rows=rows;draft.columns=cols;draft.board=board;
                foreach(var e in draft.rivalEvents)
                {
                    e.zone=e.zone.Where(p=>p.row<=rows&&p.column<=cols).ToArray();
                    if(e.altZone!=null)e.altZone=e.altZone.Where(p=>p.row<=rows&&p.column<=cols).ToArray();
                    if(e.legacyZone?.Any(p=>p.row>rows||p.column>cols)==true)e.legacyZone=null;
                    if(e.previousZone?.Any(p=>p.row>rows||p.column>cols)==true)e.previousZone=null;
                }
                if(draft.saleWaves!=null)foreach(var w in draft.saleWaves)w.drops=w.drops.Where(d=>d.column<=cols).ToArray();
            });
        }
        public void SetGoal(char item,int count)
        {
            if(!RuleEngine.Items.Contains(item)||count<0||count>64)throw new ArgumentException("Invalid goal.");
            if((draft.goals.FirstOrDefault(g=>g.item==item.ToString())?.count??0)==count)return;
            Edit(()=>{var goals=draft.goals.Where(g=>g.item!=item.ToString()).ToList();
                if(count>0)goals.Add(new Goal{item=item.ToString(),count=count});draft.goals=goals.OrderBy(g=>g.item).ToArray();});
        }
        public void SetIdentity(int id,string name,string intent)
        {
            if(id<1)throw new ArgumentException("ID must be positive.");
            if(id==draft.id&&name==draft.name&&intent==draft.designIntent)return;
            Edit(()=>{draft.id=id;draft.name=name;draft.designIntent=intent;});
        }

        public void SetDifficulty(LevelDifficulty difficulty)
        {
            if(IsPlaying)throw new InvalidOperationException("Stop simulation before editing.");
            if(!Enum.IsDefined(typeof(LevelDifficulty),difficulty))throw new ArgumentOutOfRangeException(nameof(difficulty));
            if(draft.GetDifficulty()==difficulty)return;
            // An authoring label leaves the approved solution and verification valid.
            edits.Push(Clone(draft));
            draft.difficultyClass=difficulty.ToString();
        }
        // ---- Rival events (any number; each one independent) ------------------------------------------------------
        public int EventCount=>draft.rivalEvents.Length;
        private RivalEvent At(int index)
        {
            if(index<0||index>=draft.rivalEvents.Length)throw new ArgumentException("No rival event #"+(index+1)+".");
            return draft.rivalEvents[index];
        }
        private static void CheckRival(bool timed,int trigger,int countdown,char target,int capacity)
        {
            // Timed events may use a zero move floor (true timer); turn events need at least one move.
            if(trigger<0||trigger>64||countdown<(timed?0:1)||countdown>64||capacity<1||capacity>64||!RuleEngine.Items.Contains(target))
                throw new ArgumentException("Invalid rival values.");
        }
        // Appends a turn event. A follow-up event is chained after the previous one with one move of rest by default,
        // so threats stay sequential unless the GD changes it. Returns the new index.
        public int AddRival(int trigger,int countdown,char target,int capacity)
        {
            CheckRival(false,trigger,countdown,target,capacity);
            int n=draft.rivalEvents.Length;
            Edit(()=>draft.rivalEvents=draft.rivalEvents.Concat(new[]{new RivalEvent{triggerTurn=trigger,countdown=countdown,capacity=capacity,
                target=target.ToString(),zone=Array.Empty<Cell>(),after=n,rest=n>0?1:0}}).ToArray());
            return n;
        }
        // Removes one event; events chained to it inherit its own predecessor, later indices shift down.
        public void RemoveRival(int index)
        {
            var gone=At(index);
            Edit(()=>{
                var list=draft.rivalEvents.ToList();list.RemoveAt(index);
                foreach(var e in list)
                {
                    if(e.after==index+1){e.after=gone.after;e.rest=e.after>0?Math.Max(e.rest,gone.rest):0;}
                    else if(e.after>index+1)e.after--;
                }
                draft.rivalEvents=list.ToArray();
            });
        }
        public void SetRival(int index,int trigger,int countdown,char target,int capacity)
        {
            var old=At(index);CheckRival(RuleEngine.IsTimed(old),trigger,countdown,target,capacity);
            if(old.triggerTurn==trigger&&old.countdown==countdown&&old.capacity==capacity&&old.target==target.ToString())return;
            Edit(()=>{var e=draft.rivalEvents[index];e.triggerTurn=trigger;e.countdown=countdown;e.capacity=capacity;e.target=target.ToString();});
        }
        // Activation chain: after = 1-based earlier event (0 = none), rest = moves after it resolved.
        public void SetRivalChain(int index,int after,int rest)
        {
            var old=At(index);
            if(after<0||after>index||rest<0||rest>64)throw new ArgumentException("Chain to an earlier event, rest 0–64.");
            if(after==0)rest=0;
            if(old.after==after&&old.rest==rest)return;
            Edit(()=>{var e=draft.rivalEvents[index];e.after=after;e.rest=rest;});
        }
        // Legacy single-event toggle (event #1): enable creates it, disable removes it.
        public void SetRival(bool enabled,int trigger,int countdown,char target,int capacity)
        {
            var old=draft.rivalEvents.FirstOrDefault();
            CheckRival(RuleEngine.IsTimed(old),trigger,countdown,target,capacity);
            if(!enabled){if(old!=null)RemoveRival(0);return;}
            if(old==null){Edit(()=>draft.rivalEvents=new[]{new RivalEvent{triggerTurn=trigger,countdown=countdown,capacity=capacity,target=target.ToString(),zone=Array.Empty<Cell>()}});return;}
            SetRival(0,trigger,countdown,target,capacity);
        }
        // Rival trigger mode of one event. "turn" clears every timer field.
        public void SetRivalTimer(int index,string mode,float seconds,string expiry,char activateItem,int activateCount)
        {
            var old=At(index);
            bool timed=mode==RivalMode.Time||mode==RivalMode.Triggered;
            if(!timed&&mode!=RivalMode.Turn)throw new ArgumentException("Invalid rival mode.");
            if(timed&&(seconds<RivalMode.MinSeconds||seconds>RivalMode.MaxSeconds||(expiry!=RivalMode.NextMove&&expiry!=RivalMode.Immediate)))
                throw new ArgumentException("Invalid timer values.");
            string item=mode==RivalMode.Triggered?activateItem.ToString():null;int count=mode==RivalMode.Triggered?activateCount:0;
            string m=timed?mode:null;float s=timed?seconds:0;string x=timed?expiry:null;
            if(old.mode==m&&old.timerSeconds==s&&old.expiry==x&&old.activateItem==item&&old.activateCount==count)return;
            Edit(()=>{var e=draft.rivalEvents[index];e.mode=m;e.timerSeconds=s;e.expiry=x;e.activateItem=item;e.activateCount=count;if(!timed){e.previousTimerSeconds=0;if(e.countdown<1)e.countdown=1;}});
        }
        public void SetRivalTimer(string mode,float seconds,string expiry,char activateItem,int activateCount)
        {
            if(draft.rivalEvents.Length==0)throw new ArgumentException("Enable one rival event first.");
            SetRivalTimer(0,mode,seconds,expiry,activateItem,activateCount);
        }
        // Generator suggestion for one event of the current draft (the other events keep their settings); never
        // applied without the GD pressing Apply.
        public TimedRecommendation RecommendTimer(int index,TimedIntent intent)
        {
            Validate();At(index);
            var turn=Snapshot();var e=turn.rivalEvents[index];
            if(RuleEngine.IsTimed(e)){e.mode=null;e.timerSeconds=0;e.expiry=null;e.activateItem=null;e.activateCount=0;}
            return TimedRivalDesigner.Recommend(turn,index,intent);
        }
        public TimedRecommendation RecommendTimer(TimedIntent intent)
        {
            if(draft.rivalEvents.Length==0)throw new ArgumentException("Enable one rival event first.");
            return RecommendTimer(0,intent);
        }
        public void ApplyRecommendation(TimedRecommendation r)
        {
            if(r==null||!r.UseTimer||r.Best==null)return;
            var b=r.Best;int k=r.EventIndex;At(k);
            Edit(()=>{var e=draft.rivalEvents[k];e.countdown=b.Floor;e.mode=b.Mode;e.timerSeconds=b.Timer;e.expiry=b.Expiry;
                e.activateItem=b.Mode==RivalMode.Triggered?b.ActivateItem:null;e.activateCount=b.Mode==RivalMode.Triggered?b.ActivateCount:0;});
        }
        public void ToggleZone(int index,int row,int col)
        {
            At(index);
            if(RuleEngine.Index(draft,row,col)<0)throw new ArgumentException("Invalid cell");
            Edit(()=>{var e=draft.rivalEvents[index];var zone=e.zone.ToList();
                var old=zone.FirstOrDefault(p=>p.row==row&&p.column==col);
                if(old!=null)zone.Remove(old);else zone.Add(new Cell{row=row,column=col});
                e.zone=zone.OrderBy(p=>p.row).ThenBy(p=>p.column).ToArray();});
        }
        public void ToggleZone(int row,int col)
        {
            if(draft.rivalEvents.Length==0)throw new ArgumentException("Enable one rival event first.");
            ToggleZone(0,row,col);
        }
        // Adaptive Red Zone of one event: fixed (default), shrink, replenish or relocate. Relocate gets the default
        // alternative zone (same shape pushed down) until the GD paints one.
        public void SetZoneMode(int index,string mode)
        {
            var old=At(index);
            if(mode!=ZoneMode.Fixed&&mode!=ZoneMode.Shrink&&mode!=ZoneMode.Replenish&&mode!=ZoneMode.Relocate)throw new ArgumentException("Invalid zone mode.");
            string m=mode==ZoneMode.Fixed?null:mode;
            if(old.zoneMode==m)return;
            Edit(()=>{var e=draft.rivalEvents[index];e.zoneMode=m;
                if(m!=null){e.legacyZone=null;e.previousZone=null;}
                e.altZone=m==ZoneMode.Relocate?(e.altZone!=null&&e.altZone.Length>0?e.altZone:Generation.ZoneDesigner.DefaultAltZone(draft,e)):null;});
        }
        public void ToggleAltZone(int index,int row,int col)
        {
            var old=At(index);
            if(old.zoneMode!=ZoneMode.Relocate)throw new ArgumentException("Only a relocate zone has an alternative zone.");
            if(RuleEngine.Index(draft,row,col)<0)throw new ArgumentException("Invalid cell");
            var cur=old.altZone??Array.Empty<Cell>();
            if(!cur.Any(p=>p.row==row&&p.column==col)&&cur.Length>=old.zone.Length)
                throw new ArgumentException("The alternative zone cannot have more cells than the zone ("+old.zone.Length+").");
            Edit(()=>{var e=draft.rivalEvents[index];var zone=(e.altZone??Array.Empty<Cell>()).ToList();
                var hit=zone.FirstOrDefault(p=>p.row==row&&p.column==col);
                if(hit!=null)zone.Remove(hit);else zone.Add(new Cell{row=row,column=col});
                e.altZone=zone.OrderBy(p=>p.row).ThenBy(p=>p.column).ToArray();});
        }
        // FLASH SALE waves as text (SaleAnalysis.ParseWaves); empty text removes the sale. Checked by Validate.
        public void SetSale(string waves,string overflow,string visibility,string rescue=null)
        {
            var parsed=SaleAnalysis.ParseWaves(waves);
            if(parsed==null){if(!RuleEngine.HasSale(draft))return;Edit(()=>{draft.saleWaves=null;draft.saleOverflow=null;draft.saleVisibility=null;draft.saleRescue=null;});return;}
            var probe=Clone(draft);probe.saleWaves=parsed;probe.saleOverflow=overflow==SaleRule.Discard?overflow:null;
            probe.saleVisibility=visibility==SaleRule.Items?visibility:null;
            probe.saleRescue=rescue==SaleRule.RescueEarly?rescue:null;
            RuleEngine.Validate(probe);
            Edit(()=>{draft.saleWaves=probe.saleWaves;draft.saleOverflow=probe.saleOverflow;draft.saleVisibility=probe.saleVisibility;draft.saleRescue=probe.saleRescue;});
        }
        public SaleReport AnalyzeSale(int budget=200000){Validate();return SaleAnalysis.Analyze(draft,budget,Math.Min(budget,60000),true);}
        public (Generation.ZoneModeReport Best,List<Generation.ZoneModeReport> All,string Why) RecommendZone(int index,int budget=200000)
        {Validate();At(index);return Generation.ZoneDesigner.Recommend(Snapshot(),index,budget);}
        public void ApplyGravity()
        {
            var b=RuleEngine.Gravity(string.Concat(draft.board).ToCharArray(),draft.rows,draft.columns);
            Edit(()=>draft.board=Enumerable.Range(0,draft.rows).Select(r=>new string(b,r*draft.columns,draft.columns)).ToArray());
        }
        public void UndoEdit()
        {
            if(IsPlaying)throw new InvalidOperationException("Stop simulation first.");
            if(edits.Count>0)draft=edits.Pop();
        }
        public void Validate()
        {
            RuleEngine.Validate(draft);
            if(draft.id<1)throw new ArgumentException("Level ID must be positive.");
        }
        public void Start()
        {
            Validate();Current=RuleEngine.Start(draft);history.Clear();moves.Clear();LastTurn=null;
        }
        public void Stop(){Current=null;history.Clear();moves.Clear();LastTurn=null;}
        public TurnResult Play(Move m)
        {
            if(!IsPlaying)throw new InvalidOperationException("Start simulation first.");
            var next=RuleEngine.Play(draft,Current,m);
            if(next.Valid){history.Push(Current);Current=next.State;moves.Add(CloneMove(m));LastTurn=next;}
            return next;
        }
        public void UndoMove()
        {
            if(history.Count==0)return;
            Current=history.Pop();moves.RemoveAt(moves.Count-1);LastTurn=null;
        }
        public AnalysisReport Analyze(int budget=50000){Validate();return LevelAnalysis.Analyze(draft,Current,budget);}
        public SearchResult Solve(int budget=50000){Validate();return Solver.Solve(draft,Current,budget);}
        public void CaptureWinningReplay()
        {
            if(Current==null||Current.Outcome!=Outcome.Win)throw new InvalidOperationException("Only a winning replay can be captured.");
            draft.expectedSolution=moves.Select(CloneMove).ToArray();draft.verification=null;
        }
    }
}
