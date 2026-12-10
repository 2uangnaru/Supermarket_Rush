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
                id=l.id,name=l.name,designIntent=l.designIntent,rows=l.rows,columns=l.columns,
                board=(string[])l.board.Clone(),
                goals=(l.goals??Array.Empty<Goal>()).Select(g=>new Goal{item=g.item,count=g.count}).ToArray(),
                rivalEvents=(l.rivalEvents??Array.Empty<RivalEvent>()).Select(e=>new RivalEvent{
                    triggerTurn=e.triggerTurn,countdown=e.countdown,capacity=e.capacity,target=e.target,
                    zone=(e.zone??Array.Empty<Cell>()).Select(p=>new Cell{row=p.row,column=p.column}).ToArray(),
                    mode=e.mode,timerSeconds=e.timerSeconds,expiry=e.expiry,activateItem=e.activateItem,activateCount=e.activateCount}).ToArray(),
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
                foreach(var e in draft.rivalEvents)e.zone=e.zone.Where(p=>p.row<=rows&&p.column<=cols).ToArray();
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
        public void SetRival(bool enabled,int trigger,int countdown,char target,int capacity)
        {
            var timedOld=RuleEngine.IsTimed(draft.rivalEvents.FirstOrDefault());
            // Timed events may use a zero move floor (true timer); turn events need at least one move.
            if(trigger<0||trigger>64||countdown<(timedOld?0:1)||countdown>64||capacity<1||capacity>64||!RuleEngine.Items.Contains(target))
                throw new ArgumentException("Invalid rival values.");
            var old=draft.rivalEvents.FirstOrDefault();
            if(!enabled&&old==null)return;
            if(enabled&&old!=null&&old.triggerTurn==trigger&&old.countdown==countdown&&old.capacity==capacity&&old.target==target.ToString())return;
            Edit(()=>draft.rivalEvents=enabled?new[]{new RivalEvent{triggerTurn=trigger,countdown=countdown,capacity=capacity,target=target.ToString(),zone=old?.zone??Array.Empty<Cell>(),
                mode=old?.mode,timerSeconds=old?.timerSeconds??0,expiry=old?.expiry,activateItem=old?.activateItem,activateCount=old?.activateCount??0}}:Array.Empty<RivalEvent>());
        }
        // Rival trigger mode for the single prototype event. "turn" clears every timer field.
        public void SetRivalTimer(string mode,float seconds,string expiry,char activateItem,int activateCount)
        {
            var old=draft.rivalEvents.FirstOrDefault();
            if(old==null)throw new ArgumentException("Enable one rival event first.");
            bool timed=mode==RivalMode.Time||mode==RivalMode.Triggered;
            if(!timed&&mode!=RivalMode.Turn)throw new ArgumentException("Invalid rival mode.");
            if(timed&&(seconds<RivalMode.MinSeconds||seconds>RivalMode.MaxSeconds||(expiry!=RivalMode.NextMove&&expiry!=RivalMode.Immediate)))
                throw new ArgumentException("Invalid timer values.");
            string item=mode==RivalMode.Triggered?activateItem.ToString():null;int count=mode==RivalMode.Triggered?activateCount:0;
            string m=timed?mode:null;float s=timed?seconds:0;string x=timed?expiry:null;
            if(old.mode==m&&old.timerSeconds==s&&old.expiry==x&&old.activateItem==item&&old.activateCount==count)return;
            Edit(()=>{var e=draft.rivalEvents[0];e.mode=m;e.timerSeconds=s;e.expiry=x;e.activateItem=item;e.activateCount=count;if(!timed&&e.countdown<1)e.countdown=1;});
        }
        // Generator suggestion for the current draft; never applied without the GD pressing Apply.
        public TimedRecommendation RecommendTimer(TimedIntent intent)
        {
            Validate();
            if(draft.rivalEvents.Length!=1)throw new ArgumentException("Enable one rival event first.");
            var turn=Snapshot();var e=turn.rivalEvents[0];
            if(RuleEngine.IsTimed(e)){e.mode=null;e.timerSeconds=0;e.expiry=null;e.activateItem=null;e.activateCount=0;}
            return TimedRivalDesigner.Recommend(turn,0,intent);
        }
        public void ApplyRecommendation(TimedRecommendation r)
        {
            if(r==null||!r.UseTimer||r.Best==null)return;
            var b=r.Best;
            Edit(()=>{var e=draft.rivalEvents[0];e.countdown=b.Floor;e.mode=b.Mode;e.timerSeconds=b.Timer;e.expiry=b.Expiry;
                e.activateItem=b.Mode==RivalMode.Triggered?b.ActivateItem:null;e.activateCount=b.Mode==RivalMode.Triggered?b.ActivateCount:0;});
        }
        public void ToggleZone(int row,int col)
        {
            if(RuleEngine.Index(draft,row,col)<0||draft.rivalEvents.Length!=1)throw new ArgumentException("Enable one rival event first.");
            Edit(()=>{var e=draft.rivalEvents[0];var zone=e.zone.ToList();
                var old=zone.FirstOrDefault(p=>p.row==row&&p.column==col);
                if(old!=null)zone.Remove(old);else zone.Add(new Cell{row=row,column=col});
                e.zone=zone.OrderBy(p=>p.row).ThenBy(p=>p.column).ToArray();});
        }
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
            if(draft.id<1||draft.rivalEvents.Length>1)throw new ArgumentException("Prototype requires positive ID and at most one rival event.");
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
