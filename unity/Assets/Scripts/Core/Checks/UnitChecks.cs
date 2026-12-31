using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Mobile;
using SupermarketRush.Presentation;
using SupermarketRush.Analytics;

namespace SupermarketRush.Checks
{
    // Shared assertions: .NET console and Unity Editor. No Unity dependencies.
    public static class UnitChecks
    {
        public static void Run(LevelCatalog catalog, Action<string> log) => Run(catalog,null,log);
        public static void Run(LevelCatalog catalog, LevelCatalog timePack, Action<string> log) => Run(catalog,timePack,null,log);
        public static void Run(LevelCatalog catalog, LevelCatalog timePack, LevelCatalog salePack, Action<string> log) => Run(catalog,timePack,salePack,null,null,log);
        public static void Run(LevelCatalog catalog, LevelCatalog timePack, LevelCatalog salePack, LevelCatalog production, CatalogMeta productionMeta, Action<string> log)
        {
            int assertions=0;
            void Check(bool ok,string message){assertions++;if(!ok)throw new InvalidOperationException(message);}
            Level L(int id)=>catalog.levels.Single(x=>x.id==id);
            State Replay(Level l,int count)
            {
                var s=RuleEngine.Start(l);
                foreach(var m in l.expectedSolution.Take(count))
                {
                    var p=RuleEngine.Play(l,s,m);Check(p.Valid,"Replay L"+l.id);
                    Check(s.Board.Count(x=>x!='.')-p.State.Board.Count(x=>x!='.')==
                        p.Frames.Where(f=>f.Kind==FrameKind.Match||f.Kind==FrameKind.Grab).Sum(f=>f.Cells.Length),"Conservation");
                    var stateOnly=RuleEngine.Advance(l,s,m);
                    Check(stateOnly.Key==p.State.Key&&stateOnly.Outcome==p.State.Outcome&&stateOnly.Reason==p.State.Reason,
                        "Search and presentation resolve the same turn");
                    Check(RuleEngine.ValidMoves(l,p.State.Board).Select(Coordinates).SequenceEqual(
                        ReferenceMoves(l,p.State.Board)),"Legal moves agree after a replay transition");
                    Check(Enumerable.Range(0,s.Board.Length).Where(s.IsSoldOut).All(p.State.IsSoldOut),
                        "SOLD OUT persists through later turns, including rival resolution");
                    s=p.State;
                }
                return s;
            }
            Check(RuleEngine.Matches("TTTTT".ToCharArray(),1,5).Length==5,"Line 5");
            Check(RuleEngine.Matches("TTT".ToCharArray(),3,1).Length==3,"Vertical 3");
            Check(RuleEngine.Matches("TTTT".ToCharArray(),2,2).Length==4,"Square");
            Check(RuleEngine.Matches("TTTTTTTTT".ToCharArray(),3,3).Length==9,"Overlap union");
            Check(RuleEngine.Matches("TCTTTTCTT".ToCharArray(),3,3).SequenceEqual(new[]{2,3,4,5,7,8}),
                "Line and square overlap returns sorted unique cell indices");
            Check(RuleEngine.Matches("....".ToCharArray(),2,2).Length==0,"Empty never matches");
            Check(new string(RuleEngine.Gravity("T.C..M..".ToCharArray(),4,2))=="....T.CM","Gravity order");
            int[] winning={4,6,5,3,10,7,11,3,8,13,10,7,3,9,8};int[] losing={0,2,2,2,3,0,1,1,0,2,0,3,3,0,5};
            Check(catalog.levels.Length==15&&catalog.levels.Select(l=>l.id).SequenceEqual(Enumerable.Range(1,15)),"15 consecutive levels");
            Check(catalog.levels.Select(l=>string.Concat(l.board)).Distinct().Count()==15,"Distinct authored boards");
            int total=0;
            var random=new Random(412);
            for(int rows=4;rows<=8;rows++)
                for(int columns=4;columns<=8;columns++)
                    for(int sample=0;sample<5;sample++)
                    {
                        var size=new Level{rows=rows,columns=columns};
                        var cells=new char[rows*columns];
                        const string items="TMCELS.";
                        for(int j=0;j<cells.Length;j++)cells[j]=items[random.Next(items.Length)];
                        var board=new string(cells);
                        Check(RuleEngine.ValidMoves(size,board).Select(Coordinates).SequenceEqual(ReferenceMoves(size,board)),
                            "Legal moves agree at board boundaries, with holes and unresolved matches");
                    }
            foreach(var l in catalog.levels)
            {
                var s=RuleEngine.Start(l);
                Check(s.Outcome==Outcome.Playing,"Stable start L"+l.id);
                foreach(var m in new[]{new Move(1,1,1,1),new Move(0,1,1,1),new Move(1,1,2,2)})
                {
                    var p=RuleEngine.Play(l,s,m);
                    Check(!p.Valid&&ReferenceEquals(p.State,s)&&p.Frames.Count==0,"Invalid move unchanged");
                }
                Check(Replay(l,l.expectedSolution.Length).Outcome==Outcome.Win,"Expected replay win L"+l.id);
                var report=Solver.Solve(l);
                var v=l.verification;
                Check(report.Status=="solvable"&&report.States==v.states&&report.MinMoves==v.minMoves&&
                    report.ValidFirstMoves==v.validFirstMoves&&report.WinningTerminalStates==v.winningTerminalStates&&
                    report.WinningStealCounts.SequenceEqual(v.winningStealCounts),"BFS parity L"+l.id);
                var first=Solver.Search(l,s,100000,true).First(step=>step!=null);
                Check(first.Status=="solvable"&&first.States<=report.States&&
                    first.Solution.Select(Coordinates).SequenceEqual(report.Solution.Select(Coordinates)),
                    "First-win search and full BFS agree on the shortest replay");
                Check(Solver.Search(l,s,1,true).First(step=>step!=null).Status=="unknown",
                    "First-win search preserves the unknown result at budget exhaustion");
                var a=LevelAnalysis.Analyze(l,totalBudget:100000);
                Check(a.WinningFirstMoves==winning[l.id-1]&&a.LosingFirstMoves==losing[l.id-1]&&a.UnknownFirstMoves==0,"Branch parity L"+l.id);
                Check(a.MinMoves==v.minMoves,"Analysis min moves");
                Check(Solver.Solve(l,budget:1).Status=="unknown","Budget is not unsolvable");
                total+=report.States;
                log("L"+l.id+": "+report.States+" states; winning/losing first moves "+a.WinningFirstMoves+"/"+a.LosingFirstMoves);
            }
            var l2=L(2);var before=RuleEngine.Start(l2);
            Check(RuleEngine.Warnings(l2,before).Length==0,"L2 no premature warning");
            before=Replay(l2,1);var w=RuleEngine.Warnings(l2,before).Single();
            Check(w.triggerTurn+w.countdown-before.Turn==1,"Full countdown on trigger");
            var rejected=RuleEngine.Play(l2,before,new Move(1,1,1,1));
            Check(RuleEngine.Warnings(l2,rejected.State).Single()==w&&rejected.State.Turn==1,"Invalid doesn't tick");
            var grab=RuleEngine.Play(l2,before,l2.expectedSolution[1]);
            Check(RuleEngine.Warnings(l2,grab.State).Length==0,"Warning resolved");
            Check(grab.State.Stolen==4&&grab.Frames.Count(f=>f.Kind==FrameKind.Grab)==1,"L2 clears four occupied cells in one grab");
            var stolen=grab.Frames.Single(f=>f.Kind==FrameKind.Grab);
            Check(stolen.Cells.SequenceEqual(RuleEngine.Zone(l2,before,w))&&stolen.Counts.Count==3&&stolen.Counts['M']==1,
                "The grab reports each grocery type across the full fixed zone");
            Check(grab.State.Remaining['M']==1&&grab.State.Board.Count(c=>c=='M')>=1,"Milk surplus after steal");
            Check(RuleEngine.Play(l2,grab.State,l2.expectedSolution[2]).State.Outcome==Outcome.Win,"Win after steal");
            CheckSoldOut(l2,Check);
            CheckSoldOutWaveTiming(Check);
            CheckBoardWarningMotion(Check);
            var migrated=new AttemptReplay{levelId=l2.id,moves=l2.expectedSolution.Take(2).ToList()};
            var legacyBoard=migrated.Restore(l2);
            Check(legacyBoard.Stolen==1&&legacyBoard.Board!=grab.State.Board,"Old attempts rebuild their original board");
            migrated.AddMove(l2.expectedSolution[2],null);
            Check(migrated.firstZoneGrabStep==3&&migrated.Restore(l2).Key==RuleEngine.Play(l2,legacyBoard,l2.expectedSolution[2]).State.Key,
                "Continuing an old attempt keeps its history and uses the new rule for new moves");
            // L9 zone retuned after the take-all rule (4 -> 3 cells, previousZone keeps the old one). Saves of every era
            // restore on the rule and zone they were played on; moves added after Continue use the current zone.
            var l9=L(9);var l9Old=TimedRivalDesigner.Clone(l9);
            l9Old.rivalEvents[0].zone=l9.rivalEvents[0].previousZone;l9Old.rivalEvents[0].previousZone=null;
            Check(l9.rivalEvents[0].previousZone!=null&&l9.rivalEvents[0].zone.Length==3&&l9.rivalEvents[0].previousZone.Length==4,"L9 keeps its pre-retune zone");
            var oldPath=new[]{new Move(2,4,3,4),new Move(2,5,3,5),new Move(5,4,5,5)};
            State OnOld(int k)=>oldPath.Take(k).Aggregate(RuleEngine.Start(l9Old),(st,m)=>RuleEngine.Play(l9Old,st,m).State);
            var takeAllSave=new AttemptReplay{levelId=9,moves=oldPath.Take(2).ToList(),firstZoneGrabStep=1};
            var takeAllBoard=takeAllSave.Restore(l9);
            Check(takeAllBoard!=null&&takeAllBoard.Key==OnOld(2).Key,"take-all save before the retune rebuilds its history on the old zone");
            Check(takeAllBoard.Stolen>1,"that save took every item of the old 4-cell zone, not one target (stolen "+takeAllBoard.Stolen+")");
            takeAllSave.AddMove(oldPath[2],null);
            var continued=takeAllSave.Restore(l9);
            Check(takeAllSave.firstZoneRetuneStep==3&&continued.Key==RuleEngine.Play(l9,takeAllBoard,oldPath[2]).State.Key&&continued.Outcome==Outcome.Win,
                "continuing a pre-retune save keeps its history and plays on the retuned zone");
            var capacitySave=new AttemptReplay{levelId=9,moves=oldPath.Take(2).ToList()};
            Check(capacitySave.Restore(l9)?.Key==new AttemptReplay{levelId=9,moves=oldPath.Take(2).ToList()}.Restore(l9Old)?.Key&&capacitySave.Restore(l9).Stolen<=1,
                "pre take-all save replays target and capacity on the original zone");
            Check(new AttemptReplay{levelId=9,moves=oldPath.Take(2).ToList(),firstZoneRetuneStep=1}.Restore(l9)==null&&
                  new AttemptReplay{levelId=9,moves=oldPath.Take(2).ToList(),firstZoneGrabStep=2,firstZoneRetuneStep=1}.Restore(l9)==null,
                "retune step needs a take-all step at or before it");
            var fresh=new AttemptReplay{levelId=9};foreach(var m in l9.expectedSolution)fresh.AddMove(m,null);
            Check(fresh.firstZoneGrabStep==1&&fresh.firstZoneRetuneStep==1&&fresh.Restore(l9)?.Outcome==Outcome.Win,"new attempts play on the current zone from the first move");
            var clip=L(4);
            var clipFirst=RuleEngine.Play(clip,RuleEngine.Start(clip),new Move(1,1,2,1)).State;
            var clipTurn=RuleEngine.Play(clip,clipFirst,new Move(3,3,3,4));
            var clipGrab=clipTurn.Frames.Single(f=>f.Kind==FrameKind.Grab);
            Check(clipGrab.Cells.SequenceEqual(new[]{3,8})&&clipGrab.Counts['C']==1&&clipGrab.Counts['M']==1&&clipGrab.Board[22]=='M',
                "Level 4 clip: AI takes cheese and milk, and the saved milk stays outside the red zone");
            var l3=L(3);l3.rivalEvents[0].countdown=1;
            var early=RuleEngine.Play(l3,RuleEngine.Start(l3),l3.expectedSolution[0]);
            Check(early.State.Outcome==Outcome.Win&&!early.Frames.Any(f=>f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss),"Win before rival");
            l3.rivalEvents[0].countdown=2;
            foreach(int id in new[]{4,5})
            {
                var l=L(id);var s=Replay(l,1);
                Check(s.Remaining['M']==l.goals.Single().count,"Rescue not direct collect");
                var next=RuleEngine.Play(l,s,l.expectedSolution[1]);
                Check(next.State.RetargetTurn(0)==next.State.Turn&&next.State.Stolen==0&&
                    RuleEngine.FloorMovesLeft(l,next.State,l.rivalEvents[0])==l.rivalEvents[0].countdown,
                    "Empty zone reannounced with a full warning L"+id);
            }
            var a5=LevelAnalysis.Analyze(L(5),totalBudget:100000);
            Check(a5.MinSafeMoves==2&&a5.RescueMargin==0,"Critical rescue two moves");
            var a4=LevelAnalysis.Analyze(L(4),totalBudget:100000);
            Check(a4.MinSafeMoves==1&&a4.RescueMargin==1,"Gravity rescue margin");
            {
                var level=L(15);var current=RuleEngine.Start(level);var originalZone=RuleEngine.Zone(level,current,0);
                var attempt=new AttemptReplay{levelId=level.id};
                for(int i=0;i<2;i++)
                {
                    var move=level.expectedSolution[i];attempt.AddMove(move,null);
                    current=RuleEngine.Play(level,current,move).State;
                }
                var replacement=RuleEngine.Zone(level,current,0);
                Check(current.RetargetTurn(0)==2&&originalZone.All(i=>current.Board[i]=='.')&&replacement.SequenceEqual(new[]{0,6})&&
                    replacement.All(i=>current.Board[i]!='.'),"L15 moves to stocked cells after the original zone empties");
                Check(attempt.Restore(level)?.Key==current.Key&&RuleEngine.FloorMovesLeft(level,current,level.rivalEvents[0])==2,
                    "Resume preserves the replacement and full countdown");
                var wait=RuleEngine.Play(level,current,level.expectedSolution[2]);
                Check(wait.State.RetargetTurn(0)==2&&RuleEngine.Zone(level,wait.State,0).SequenceEqual(replacement)&&
                    !wait.Frames.Any(f=>f.Kind==FrameKind.Grab),"Replacement remains fixed until due");
                var pickup=RuleEngine.Play(level,wait.State,level.expectedSolution[3]);
                Check(pickup.Frames.Any(f=>f.Kind==FrameKind.Grab&&f.Cells.All(replacement.Contains))&&
                    RuleEngine.Warnings(level,pickup.State).Length==0,"Rival takes only the previously advertised replacement");
            }
            var source=L(4);
            var editor=new LevelDraft(source);
            var legacyType=source.GetDifficulty();
            Check(legacyType==LevelDifficulty.Normal&&new Level{difficultyClass="Easy"}.GetDifficulty()==LevelDifficulty.Normal,
                "Legacy levels and measured Easy both use the Normal Checkout type");
            foreach(var type in new[]{LevelDifficulty.Hard,LevelDifficulty.SuperHard})
            {
                editor.SetDifficulty(type);
                var labeled=editor.Snapshot();
                Check(labeled.GetDifficulty()==type&&labeled.verification.minMoves==source.verification.minMoves&&
                    labeled.expectedSolution.Length==source.expectedSolution.Length,"Editing Level Type retains its verified solution");
                var originalTurn=RuleEngine.Play(source,RuleEngine.Start(source),source.expectedSolution[0]);
                var labeledTurn=RuleEngine.Play(labeled,RuleEngine.Start(labeled),labeled.expectedSolution[0]);
                Check(labeledTurn.State.Key==originalTurn.State.Key&&
                    labeledTurn.Frames.Select(f=>f.Kind).SequenceEqual(originalTurn.Frames.Select(f=>f.Kind)),
                    "Changing Level Type leaves the rule result and frame sequence unchanged");
                var typeEvents=new List<PlaytestEvent>();
                var tracking=new PlaytestTracker("level-type",typeEvents.Add,()=>0);
                tracking.Begin(labeled,RuleEngine.Start(labeled));
                tracking.Quit("home");
                var start=typeEvents.Single(e=>e.name=="level_start");
                var end=typeEvents.Single(e=>e.name=="level_end");
                Check(start.level==labeled.id&&end.level==labeled.id&&start.levelType==type.ToString()&&end.levelType==type.ToString(),
                    "Level start and outcome retain the same authored Level Type");
                editor.UndoEdit();
                Check(editor.Snapshot().GetDifficulty()==legacyType&&source.GetDifficulty()==legacyType,
                    "Undo restores the Level Type without changing the catalog");
            }
            var copy=editor.Snapshot();
            copy.board[0]="TTTTT";copy.goals[0].count=99;copy.rivalEvents[0].zone[0].row=99;
            Check(editor.Snapshot().board[0]==source.board[0]&&editor.Snapshot().goals[0].count==source.goals[0].count&&editor.Snapshot().rivalEvents[0].zone[0].row==source.rivalEvents[0].zone[0].row,"Snapshot isolation");
            char original=source.board[0][0];
            editor.SetCell(1,1,original=='T'?'C':'T');
            Check(source.board[0][0]==original&&editor.Snapshot().verification==null&&editor.Snapshot().expectedSolution.Length==0,"Edit invalidates verification without changing source");
            editor.UndoEdit();
            Check(editor.Snapshot().board.SequenceEqual(source.board)&&editor.Snapshot().verification.minMoves==source.verification.minMoves,"Undo restores fixture data");
            editor.SetGoal('M',5);Check(editor.Snapshot().goals.Single(g=>g.item=="M").count==5,"Goal edit");
            editor.UndoEdit();
            int zoneCount=source.rivalEvents[0].zone.Length;
            var zoneCell=source.rivalEvents[0].zone[0];
            editor.ToggleZone(zoneCell.row,zoneCell.column);
            Check(editor.Snapshot().rivalEvents[0].zone.Length==zoneCount-1,"Zone toggle");
            editor.UndoEdit();
            editor.Resize(4,4);
            Check(editor.Snapshot().rows==4&&editor.Snapshot().columns==4&&editor.Snapshot().board.All(r=>r.Length==4),"Resize rectangle");
            editor.UndoEdit();
            editor.Start();
            var initialDraft=editor.Current;
            var rejectedEdit=false;
            try{editor.SetCell(1,1,'M');}catch(InvalidOperationException){rejectedEdit=true;}
            Check(rejectedEdit,"No editing during simulation");
            var invalidDraft=editor.Play(new Move(1,1,1,1));
            Check(!invalidDraft.Valid&&!editor.CanUndoMove&&editor.PlayedMoves.Count==0,"Invalid draft move not recorded");
            var validDraft=editor.Play(source.expectedSolution[0]);
            Check(validDraft.Valid&&editor.CanUndoMove&&editor.LastTurn.Frames.Count>0,"Draft trace");
            editor.UndoMove();
            Check(ReferenceEquals(initialDraft,editor.Current)&&editor.PlayedMoves.Count==0,"Draft move undo");
            foreach(var m in source.expectedSolution)Check(editor.Play(m).Valid,"Draft replay");
            Check(editor.Current.Outcome==Outcome.Win,"Draft win");
            editor.CaptureWinningReplay();
            Check(editor.Snapshot().expectedSolution.Length==source.expectedSolution.Length&&editor.Snapshot().verification==null,"Capture winning replay without false verification");
            editor.Stop();
            Check(!editor.IsPlaying&&!editor.CanUndoMove,"Stop clears simulation");
            Check(editor.Solve().MinMoves==3,"Draft solver");
            double[,] expectedWins={
                {1,1,1,1,1},
                {0.42465277777777777,1,1,1,1},
                {0.2738095238095238,1,1,1,1},
                {0.036736111111111115,0.06666666666666667,0.06666666666666667,0,1},
                {0.022328108713867485,0,0,1,1},
                {0.7948979591836733,1,1,1,1},
                {0.35759572768501346,1,1,1,1},
                {0.062263257575757576,0.125,0.125,0,1},
                {0.7839285714285714,1,1,1,1},
                {0.6909325639087542,1,1,1,1},
                {0.8181746031746031,1,1,1,1},
                {0.09729938271604939,0,1,1,1},
                {0.19040417401528514,0.5,1,1,1},
                {0.8900006298815821,1,1,1,1},
                {0.02668985580320457,0,1,0,1}};
            int[,] expectedStates={
                {18,18,3,3,3},
                {51,11,11,11,4},
                {76,4,2,2,2},
                {155,34,34,9,4},
                {3184,4,3,6,6},
                {81,3,3,3,3},
                {346,3,3,4,4},
                {98,22,22,9,4},
                {158,4,4,4,7},
                {891,7,7,7,7},
                {172,4,4,4,4},
                {404,7,3,3,3},
                {320,7,3,3,3},
                {193,5,3,5,5},
                {2239,41,8,12,9}};
            foreach(var l in catalog.levels)
            {
                var d=DifficultyControl.Evaluate(l,100000);
                Check(d.Bots.Length==5,"Five bot profiles");
                Check(Math.Abs(d.WinningFirstMoveRatio.Value-(double)winning[l.id-1]/(winning[l.id-1]+losing[l.id-1]))<1e-9,"Winning ratio");
                foreach(var bot in d.Bots)
                {
                    int p=(int)bot.Profile;
                    Check(bot.Complete&&Math.Abs(bot.Win+bot.StockLoss+bot.DeadBoardLoss+bot.OtherLoss+bot.Unknown-1)<1e-9,"Probability conservation");
                    Check(Math.Abs(bot.Win-expectedWins[l.id-1,p])<1e-9&&bot.States==expectedStates[l.id-1,p],"Bot reference parity L"+l.id+" "+bot.Profile);
                    Check(bot.ExpectedTurns>=1&&bot.ExpectedStolen>=0,"Bot metric range");
                }
                if(l.id==2)Check(!d.Flags.Contains("TEACHING_LEVEL_TOO_NARROW")&&d.WinningFirstMoveRatio>=.7&&d.Bots.Single(b=>b.Profile==BotProfile.Objective).Win>=.9,"Forgiving teaching level");
                if(l.id==5)Check(d.Flags.Contains("NO_RESCUE_BUFFER")&&d.WinningFirstMoveRatio>.5&&d.Bots.Single(b=>b.Profile==BotProfile.Lookahead).Win>=.9,"Critical rescue remains tight and most openings can win");
                var limited=BotSimulation.Evaluate(l,BotProfile.Random,1);
                Check(!limited.Complete&&Math.Abs(limited.Unknown-1)<1e-9,"Bot budget unknown");
                log("Bot L"+l.id+": "+string.Join(", ",d.Bots.Select(b=>b.Profile+" "+b.Win.ToString("P1"))));
            }
            Lesson[] openingLessons={Lesson.Swap,Lesson.Square,Lesson.DirectRescue,Lesson.GravityRescue,Lesson.CriticalRescue};
            foreach(var l in catalog.levels.Where(l=>l.id<=5))
            {
                var initial=RuleEngine.Start(l);
                var boardBefore=initial.Board;
                var cue=TutorialGuide.GetCue(l,initial);
                Check(cue.Lesson==openingLessons[l.id-1],"Opening tutorial lesson L"+l.id);
                Check(cue.Cells.Length==(l.id==5?0:2),"Tutorial support by level");
                if(cue.SuggestedMove!=null)
                {
                    var step=RuleEngine.Play(l,initial,cue.SuggestedMove);
                    Check(step.Valid&&Solver.Solve(l,step.State).Status=="solvable","Tutorial hint is a winning continuation");
                }
                Check(initial.Board==boardBefore&&initial.Turn==0&&initial.Stolen==0,"Tutorial never mutates gameplay");
                var win=Replay(l,l.expectedSolution.Length);
                Check(TutorialGuide.GetCue(l,win).Lesson==Lesson.None,"No tutorial overlay at victory");
            }
            var squareLevel=L(2);
            var squareStart=RuleEngine.Start(squareLevel);
            var squareCue=TutorialGuide.GetCue(squareLevel,squareStart);
            var squareTurn=RuleEngine.Play(squareLevel,squareStart,squareCue.SuggestedMove);
            var swapped=squareTurn.Frames.First().Board;
            bool squareFound=false;
            for(int row=0;row<squareLevel.rows-1;row++)for(int col=0;col<squareLevel.columns-1;col++)
            {
                int i=row*squareLevel.columns+col;char v=swapped[i];
                if(v!='.'&&swapped[i+1]==v&&swapped[i+squareLevel.columns]==v&&swapped[i+squareLevel.columns+1]==v)squareFound=true;
            }
            Check(squareFound,"Square cue actually makes square");
            var rivalCue=TutorialGuide.GetCue(squareLevel,squareTurn.State);
            Check(rivalCue.Lesson==Lesson.RivalWarning&&rivalCue.Cells.Length==0,"Warning is informative, not a forced move");
            var other=RuleEngine.ValidMoves(squareLevel,squareStart.Board).First(m=>
                m.r1!=squareCue.SuggestedMove.r1||m.c1!=squareCue.SuggestedMove.c1||
                m.r2!=squareCue.SuggestedMove.r2||m.c2!=squareCue.SuggestedMove.c2);
            Check(RuleEngine.Play(squareLevel,squareStart,other).Valid,"Tutorial never blocks other legal moves");
            var directLevel=L(3);
            var directStart=RuleEngine.Start(directLevel);
            var directCue=TutorialGuide.GetCue(directLevel,directStart);
            var directTurn=RuleEngine.Play(directLevel,directStart,directCue.SuggestedMove);
            Check(directTurn.State.Remaining['M']<directStart.Remaining['M'],"Direct rescue cue collects target");
            var gravityLevel=L(4);var gravityStart=RuleEngine.Start(gravityLevel);
            var gravityCue=TutorialGuide.GetCue(gravityLevel,gravityStart);
            var gravityTurn=RuleEngine.Play(gravityLevel,gravityStart,gravityCue.SuggestedMove);
            Check(gravityTurn.State.Remaining['M']==gravityStart.Remaining['M']&&gravityTurn.Frames.Any(f=>f.Kind==FrameKind.Gravity),"Gravity cue does not falsely collect target");
            int Exposed(Level l,State state)=>l.rivalEvents[0].zone.Count(p=>state.Board[RuleEngine.Index(l,p.row,p.column)]==l.rivalEvents[0].target[0]);
            Check(Exposed(gravityLevel,gravityTurn.State)<Exposed(gravityLevel,gravityStart),"Gravity cue reduces target exposure");
            var critical=L(5);var criticalStart=RuleEngine.Start(critical);
            Check(criticalStart.Board.Count(x=>x=='M')==criticalStart.Remaining['M'],"Critical level exact stock");
            Check(Exposed(critical,criticalStart)==2,"Critical level two threatened items");
            var criticalBranches=RuleEngine.ValidMoves(critical,criticalStart.Board)
                .Select(m=>RuleEngine.Play(critical,criticalStart,m).State).ToArray();
            Check(criticalBranches.All(s=>s.Remaining['M']==criticalStart.Remaining['M']&&Exposed(critical,s)>=1),"No one-turn critical rescue or direct collect");
            Check(TutorialGuide.GetCue(critical,criticalStart,1).Cells.Length==0,"Critical level does not reveal too early");
            var assisted=TutorialGuide.GetCue(critical,criticalStart,2);
            Check(assisted.Cells.Length==2&&Solver.Solve(critical,RuleEngine.Play(critical,criticalStart,assisted.SuggestedMove).State).Status=="solvable","Adaptive hint after two invalid moves");
            var explicitCue=TutorialGuide.GetCue(critical,criticalStart,explicitHint:true);
            Check(explicitCue.Cells.Length==2,"Explicit assistance");
            var steps=TutorialGuide.PlanCue(critical,criticalStart,2,false,out var initialCue).ToArray();
            Check(initialCue.Cells.Length==0&&steps.Length>1&&steps.Take(steps.Length-1).All(c=>c==null)&&
                steps.Last().Cells.SequenceEqual(assisted.Cells),"Tutorial exposes pause points before publishing a verified cue");
            var wrongState=RuleEngine.ValidMoves(critical,criticalStart.Board)
                .Select(m=>RuleEngine.Play(critical,criticalStart,m).State)
                .First(s=>Solver.Solve(critical,s).Status=="unsolvable");
            Check(TutorialGuide.GetCue(critical,wrongState,explicitHint:true).SuggestedMove==null,"No misleading hint on unsolvable branch");
            Check(VisualIds.SlotIds.Distinct().Count()==VisualIds.SlotIds.Length,"Stable slot IDs unique");
            Check(RuleEngine.Items.Select(VisualIds.Grocery).Distinct().Count()==RuleEngine.Items.Length&&VisualIds.Grocery('.')==null&&
                RuleEngine.Items.Select((c,i)=>VisualIds.Grocery(c)=="ITEM_"+(i+1).ToString("00")).All(x=>x)&&RuleEngine.Items.All(c=>VisualIds.Grocery(c)==ItemCatalog.Get(c).Visual),"Grocery asset mapping (stable ITEM_01-12, Fresh Market 22/12/2026)");
            Check(VisualIds.Cell(2,3)=="CELL_R02_C03","Cell address convention");
            var settings=new FeelSettings();
            Check(Math.Abs(settings.Duration(VisualIds.Swap)-.18f)<1e-6,"Swap default timing");
            settings.gravity=99;Check(settings.Duration(VisualIds.Gravity)<=1.2f,"Clamp duration");
            settings.match=float.NaN;Check(settings.Duration(VisualIds.Match)==0,"Nonfinite duration safe");
            settings.reducedMotion=true;Check(settings.Duration(VisualIds.Swap)==0&&settings.ReactionDuration(true)==0,"Reduced motion");
            bool squareAnim=false,comboAnim=false,grabAnim=false,missAnim=false;
            foreach(var l in catalog.levels)
            {
                var st=RuleEngine.Start(l);
                foreach(var m in l.expectedSolution)
                {
                    var t=RuleEngine.Play(l,st,m);string beforeFrame=st.Board;
                    var plan=FeelPlanner.Reaction(t);
                    Check(plan.ComboWaves==t.Frames.Count(f=>f.Kind==FrameKind.Match&&f.Source=="player"),"Combo counts waves not cells");
                    Check(!string.IsNullOrEmpty(plan.Player)&&!string.IsNullOrEmpty(plan.Rival),"Paired reactions");
                    if(t.State.Outcome==Outcome.Win)Check(plan.Kind==ReactionKind.Win,"Win overrides other reactions");
                    if(t.State.Outcome==Outcome.Playing)
                    {
                        var cooling=FeelPlanner.Reaction(t,t.State.Turn-1);
                        Check(cooling.Intensity<=1,"Major reaction cooldown");
                        if(plan.Kind==ReactionKind.Combo||plan.Kind==ReactionKind.Fever)comboAnim=true;
                        if(plan.Kind==ReactionKind.RivalGrab)grabAnim=true;
                        if(plan.Kind==ReactionKind.RivalMiss)missAnim=true;
                    }
                    foreach(var frame in t.Frames)
                    {
                        string anim=FeelPlanner.AnimationId(l,beforeFrame,frame);
                        if(anim==VisualIds.Square)squareAnim=true;
                        var motions=FeelPlanner.Motions(l,beforeFrame,frame);
                        Check(motions.All(v=>beforeFrame[v.From]==frame.Board[v.To]),"Movement preserves item identity");
                        Check(motions.Select(v=>v.To).Distinct().Count()==motions.Length,"No duplicate motion destinations");
                        if(frame.Kind==FrameKind.Gravity)Check(motions.All(v=>v.To>v.From&&v.To%l.columns==v.From%l.columns),"Gravity moves down in same column");
                        if(frame.Kind==FrameKind.Swap)Check(motions.Length==2,"Swap both items");
                        beforeFrame=frame.Board;
                    }
                    Check(beforeFrame==t.State.Board,"Frame trace ends at authoritative state");
                    st=t.State;
                }
            }
            Check(squareAnim&&comboAnim&&grabAnim&&missAnim,"Fixture coverage of presentation events");
            var badFeel=FeelPlanner.Reaction(RuleEngine.Play(L(1),RuleEngine.Start(L(1)),new Move(1,1,1,1)));
            Check(badFeel.Kind==ReactionKind.None&&badFeel.Intensity==0,"Invalid swap no major reaction");
            long tick=1000;
            var events=new System.Collections.Generic.List<PlaytestEvent>();
            var tracker=new PlaytestTracker("test",events.Add,()=>tick);
            var tracked=L(2);var trackedState=RuleEngine.Start(tracked);
            tracker.Begin(tracked,trackedState);
            tick+=100;tracker.Invalid();
            Check(events.Last().name=="swap_invalid"&&events.Last().turn==0,"Invalid tracking no turn");
            tracker.Pause();tick+=5000;tracker.Resume();
            Check(tracker.Now==100,"Background excluded from elapsed");
            foreach(var m in tracked.expectedSolution)
            {
                tick+=100;long input=tracker.InputStarted();
                var turn=RuleEngine.Play(tracked,trackedState,m);
                tick+=200;tracker.Commit(turn,input);trackedState=turn.State;
            }
            Check(events.Count(e=>e.name=="level_start")==1&&events.Count(e=>e.name=="level_end")==1&&events.Last().outcome=="win","One terminal event per attempt");
            Check(events.Count(e=>e.name=="rival_warning")==1&&events.Count(e=>e.name=="rival_grab")==1,"Rival tracking");
            Check(events.Where(e=>e.name=="swap_valid").All(e=>e.animationMs==200&&e.decisionMs>=100),"Timing tracking");
            tracker.Quit("scene_exit");Check(events.Count(e=>e.name=="level_end")==1,"No duplicate terminal");
            tracker.Begin(L(1),RuleEngine.Start(L(1)));tracker.Hint();tracker.Undo(L(1),RuleEngine.Start(L(1)));
            Check(events.Last().debug&&events.Last().source=="debug_undo","Debug attempt excluded");
            tracker.Quit("restart");tracker.Quit("again");
            Check(events.Where(e=>e.name=="level_end").GroupBy(e=>e.attempt).All(g=>g.Count()==1),"Quit idempotent");
            Check(events.Select(e=>e.sequence).SequenceEqual(Enumerable.Range(1,events.Count)),"Ordered event IDs");
            foreach(var l in catalog.levels)
            {
                var buffer=new System.Collections.Generic.List<PlaytestEvent>();
                var tr=new PlaytestTracker("replay",buffer.Add,()=>tick);var st=RuleEngine.Start(l);tr.Begin(l,st);
                foreach(var m in l.expectedSolution){var t=RuleEngine.Play(l,st,m);tr.Commit(t,tr.InputStarted());st=t.State;}
                Check(buffer.Last().name=="level_end"&&buffer.Last().outcome=="win","Tracked winning replay L"+l.id);
                Check(buffer.Count(e=>e.name=="swap_valid")==l.expectedSolution.Length,"One event per valid move");
                Check(buffer.Where(e=>e.name=="rival_grab").Sum(e=>e.quantity)==st.Stolen,"Track exact stolen stock");
            }
            Check(FeedbackPlanner.GoalSlot('M')=="GOAL_ITEM_02","Stable goal slot");
            Check(Math.Abs(FeedbackPlanner.HandOffset(0)-1)<1e-6&&FeedbackPlanner.HandOffset(.5f)==0&&Math.Abs(FeedbackPlanner.HandOffset(1)-1)<1e-6,"Hand approach hold retreat");
            Check(FeedbackPlanner.FrameSound(VisualIds.Grab)==FeedbackPlanner.GrabSound&&FeedbackPlanner.FrameSound(VisualIds.Gravity)==null,"Sound routing");
            Check(FeedbackPlanner.ReactionSound(ReactionKind.Win)==FeedbackPlanner.WinSound,"Win sound");
            foreach(var l in catalog.levels)
            {
                var st=RuleEngine.Start(l);int totalFlights=0;
                foreach(var m in l.expectedSolution)
                {
                    var turn=RuleEngine.Play(l,st,m);string prior=st.Board;var demand=st.Remaining;
                    foreach(var f in turn.Frames)
                    {
                        var flights=FeedbackPlanner.Flights(prior,demand,f);
                        Check(flights.Length==demand.Values.Sum()-f.Remaining.Values.Sum(),"Flights exact credited goal delta");
                        Check(flights.All(x=>prior[x.Cell]==x.Item&&f.Cells.Contains(x.Cell)),"Flight source identity");
                        Check(flights.Select(x=>x.Cell).Distinct().Count()==flights.Length,"No duplicate flight");
                        if(f.Kind==FrameKind.Grab)Check(flights.Length==0,"Stolen items never fly to player");
                        totalFlights+=flights.Length;prior=f.Board;demand=f.Remaining;
                    }
                    st=turn.State;
                }
                Check(totalFlights==l.goals.Sum(g=>g.count),"Full replay flights match goals");
            }
            var flow=new ProgressFlow(15,-5);
            Check(flow.Cleared==0&&flow.ContinueLevel==1&&!flow.CanPlay(2),"Fresh progress locked");
            Check(flow.CanPlay(15,true)&&!flow.CanPlay(16,true),"Debug navigation bounds");
            Check(!flow.RecordResult(1,Outcome.Lose)&&!flow.RecordResult(1,Outcome.Win,true)&&flow.Cleared==0,"No unlock on loss/debug");
            Check(!flow.RecordResult(3,Outcome.Win),"No skipping");
            for(int id=1;id<=15;id++)
            {
                Check(flow.CanPlay(id)&&flow.RecordResult(id,Outcome.Win),"Sequential unlock");
                Check(!flow.RecordResult(id,Outcome.Win),"Replay cannot advance twice");
                Check(flow.ContinueLevel==Math.Min(15,id+1),"Next level bounds");
            }
            Check(flow.Complete&&!flow.RecordResult(16,Outcome.Win),"Campaign complete");
            Check(new ProgressFlow(15,99).Cleared==15&&new ProgressFlow(15,7).ContinueLevel==8,"Saved progress sanitization");
            var mapProgress=new ProgressFlow(catalog.levels.Length,0);
            Check(mapProgress.ConsecutiveWins==0&&LevelMapLayout.State(mapProgress,0)==MapNodeState.Current&&
                Enumerable.Range(1,4).All(i=>LevelMapLayout.State(mapProgress,i)==MapNodeState.Locked),
                "Fresh map starts at one with zero consecutive wins and four locked baskets above it");
            Check(mapProgress.RecordResult(1,Outcome.Win)&&!mapProgress.RecordResult(1,Outcome.Win)&&
                mapProgress.ConsecutiveWins==1&&LevelMapLayout.State(mapProgress,0)==MapNodeState.Completed&&
                LevelMapLayout.State(mapProgress,1)==MapNodeState.Current,"First win advances once");
            Check(mapProgress.RecordResult(2,Outcome.Win)&&mapProgress.ConsecutiveWins==2&&
                mapProgress.RecordResult(3,Outcome.Win)&&mapProgress.ConsecutiveWins==3&&
                mapProgress.RecordResult(4,Outcome.Win)&&mapProgress.ConsecutiveWins==4,"Streak continues past three");
            var restored=new ProgressFlow(mapProgress.Total,mapProgress.Cleared,mapProgress.ConsecutiveWins);
            Check(!restored.RecordResult(2,Outcome.Win)&&!restored.RecordResult(5,Outcome.Lose,true)&&
                !restored.RecordResult(5,Outcome.Playing)&&restored.ConsecutiveWins==4,"Persisted streak survives replay, debug loss and quit");
            Check(!restored.RecordResult(5,Outcome.Lose)&&restored.Cleared==4&&restored.ConsecutiveWins==0&&
                restored.RecordResult(5,Outcome.Win)&&restored.ConsecutiveWins==1,"Loss clears streak, next win starts a new streak");
            Check(mapProgress.ConsecutiveWins==4&&new ProgressFlow(mapProgress.Total,mapProgress.Cleared).ConsecutiveWins==0&&
                new ProgressFlow(5,2,10).ConsecutiveWins==2,"Catalog instances and legacy saves have independent streaks");

            var finalMap=new ProgressFlow(catalog.levels.Length,catalog.levels.Length-1);
            Check(LevelMapLayout.State(finalMap,finalMap.Total-1)==MapNodeState.Current&&
                finalMap.RecordResult(finalMap.Total,Outcome.Win)&&finalMap.Complete&&
                LevelMapLayout.State(finalMap,finalMap.ContinueLevel-1)==MapNodeState.Completed&&
                !finalMap.CanPlay(finalMap.Total+1),"Campaign finishes at the last replayable level");
            if(timePack!=null)
            {
                var composed=LevelPacks.Compose(catalog,timePack);
                int firstExtra=Array.FindIndex(composed.levels,l=>l.id==timePack.levels[0].id);
                var packProgress=new ProgressFlow(composed.levels.Length,firstExtra);
                Check(firstExtra>=0&&composed.levels[firstExtra].id!=firstExtra+1&&
                    LevelMapLayout.State(packProgress,firstExtra)==MapNodeState.Current&&packProgress.ConsecutiveWins==0,
                    "The pack uses catalog position and its own streak");
            }

            foreach(int count in new[]{1,2,4,15,24,500})
            {
                for(int current=0;current<count;current++)
                {
                    int last=LevelMapLayout.LastIndex(count,current);
                    Check(last==Math.Min(count-1,current+4)&&last>=current&&last-current<5,
                        "Checkout window includes current and at most four real upcoming levels");
                }
            }
            var mapFocus=LevelMapLayout.Placement(0);
            Check(Math.Abs(mapFocus.X-508.0/941)<1e-6&&Math.Abs(mapFocus.Y-(1-1260.0/1672))<1e-6&&
                Math.Abs(mapFocus.Width*663/768-.279)<1e-6&&Math.Abs(LevelMapLayout.BasketPivotY-1.0/12)<1e-6,
                "Current basket registers the visible silhouette and contact point at the bottom of the belt");
            var lockedWidths=new[]{.196,.161,.139,.112};
            var lockedCenters=new[]{995,810,651,509};
            for(int slot=1;slot<=4;slot++)
            {
                var position=LevelMapLayout.Placement(slot);
                Check(Math.Abs(position.Width*663/768-lockedWidths[slot-1])<1e-6&&
                    Math.Abs(position.Y-(1-lockedCenters[slot-1]/1672.0))<1e-6,
                    "Locked basket retains its existing scale and position");
            }
            for(int slot=1;slot<=5;slot++)
            {
                var p0=LevelMapLayout.Placement(slot-1);
                var p1=LevelMapLayout.Placement(slot-.5);
                var p2=LevelMapLayout.Placement(slot);
                Check(p0.Y<p1.Y&&p1.Y<p2.Y&&p0.Width>p1.Width&&p1.Width>p2.Width&&p1.X>.41&&p1.X<.70,
                    "Baskets move in order along the belt and scale continuously in perspective");
            }
            const double bendSlot=2+60.0/159;
            var bend=LevelMapLayout.Placement(bendSlot);
            double straightX=LevelMapLayout.Placement(2).X+
                (LevelMapLayout.Placement(3).X-LevelMapLayout.Placement(2).X)*(bendSlot-2);
            Check(Math.Abs(bend.X-491.0/941)<1e-6&&Math.Abs(bend.Y-(1-750.0/1672))<1e-6&&
                Math.Abs(bend.X-straightX)>.012,"Basket turns through the measured bend instead of crossing the rail");
            var dispatchStart=LevelMapLayout.Dispatch(0,0);
            var dispatchWindup=LevelMapLayout.Dispatch(0,1);
            var dispatchMid=LevelMapLayout.Dispatch(.5,0);
            var dispatchEnd=LevelMapLayout.Dispatch(1,0);
            Check(dispatchStart.X==mapFocus.X&&dispatchStart.Y==mapFocus.Y&&dispatchMid.X>dispatchStart.X&&
                dispatchWindup.X<dispatchStart.X&&dispatchWindup.Y>dispatchStart.Y&&dispatchWindup.Width<dispatchStart.Width&&
                dispatchMid.Y<dispatchStart.Y&&dispatchEnd.X-dispatchEnd.Width/2>1,
                "A completed basket approaches the bumper and dispatches fully to the right");
            double[,] screens={{320,568},{360,592},{360,640},{360,752},{390,763},{390,844},{412,861},{412,915},{1080,1920},{1080,2400},{768,980},{768,1024},{834,1150},{342,744}};
            int cases=0;
            for(int i=0;i<screens.GetLength(0);i++)for(int r=4;r<=8;r++)for(int c=4;c<=8;c++)
            {
                double safeWidth=screens[i,0],safeHeight=screens[i,1];
                var g=MobileGeometry.Fit(safeWidth,safeHeight,r,c);
                double minGap=safeHeight*MobileGeometry.MinVerticalGapRatio;
                // Board fits strictly inside Safe Area, below Header with at least MinVerticalGap, and above Footer/Reaction.
                Check(g.Cell>0&&g.Board.X>=0&&g.Board.X+g.Board.W<=safeWidth+1e-6&&
                    g.Board.Y>=0&&g.Board.Y+g.Board.H<=safeHeight+1e-6&&
                    g.Board.Y>=g.Footer.Y+g.Footer.H-1e-6&&
                    g.Header.Y-(g.Board.Y+g.Board.H)>=minGap-1e-6&&
                    g.Reaction.Y+g.Reaction.H<=g.Board.Y+1e-6,"Board fits below the HUD and above the reaction area");
                // Board must never shrink below its baseline max-fit size on any screen or aspect ratio.
                double wBase=Math.Min(safeWidth,safeHeight*0.72);
                double basePlayH=safeHeight*(1-0.226-0.155-2*MobileGeometry.MinVerticalGapRatio);
                double baseCell=Math.Min((wBase*0.968-(c-1)*wBase*0.008)/c,(basePlayH-(r-1)*wBase*0.008)/r);
                Check(g.Cell>=baseCell-1e-6,"Board keeps maximum fit without shrinking for HUD");
                Check(Math.Abs((g.Board.W-(c-1)*g.Gap)/c-(g.Board.H-(r-1)*g.Gap)/r)<1e-6,"Square cell");
                CheckBoardProjection(g.Board,r,c,Check);
                CheckHudLayout(g,safeHeight,Check);
                cases++;
            }
            assertions+=TimedRivalChecks.Run(catalog,timePack,log);
            assertions+=FlashSaleChecks.Run(catalog,timePack,salePack,log);
            assertions+=GeneratorV5Checks.Run(catalog,salePack,production,productionMeta,log,timePack);
            log("PASS: "+assertions+" assertions, "+total+" BFS states, "+cases+" layout cases");
        }

        private static void CheckBoardProjection(LayoutRect viewport,int rows,int columns,Action<bool,string> check)
        {
            var p=new BoardProjection(viewport.W,viewport.H,rows,columns,.93,1,.026,.004,.025);
            var left=p.Project(0,p.Height);
            var right=p.Project(p.Width,p.Height);
            check(Math.Abs((right.X-left.X)/p.Width-.93)<1e-9&&Math.Abs(right.Y-left.Y)<1e-9&&
                Math.Abs(left.X+right.X)<1e-9,"Projection keeps the top edge horizontal and centered at 93% width");
            var lower=p.Project(0,0);
            var upperRowBottom=p.Project(0,p.Bounds(0).Y);
            check(p.Project(0,p.Cell).Y-lower.Y>left.Y-upperRowBottom.Y,
                "Near cells are taller than far cells");
            var outerBottom=p.Project(-p.Rim-p.Padding,-p.Rim-p.Padding);
            var outerTop=p.Project(p.Width+p.Rim+p.Padding,p.Height+p.Rim+p.Padding);
            check(outerBottom.X>=-viewport.W*.5-1e-8&&outerBottom.Y-p.Depth>=-viewport.H*.5-1e-8&&
                outerTop.X<=viewport.W*.5+1e-8&&outerTop.Y<=viewport.H*.5+1e-8,
                "Projected tray and front lip fit the mobile board area");
            bool centers=true,horizontal=true,vertical=true;
            for(int i=0;i<rows*columns;i++)
            {
                var b=p.Bounds(i);
                var center=p.Project(b.X+b.W*.5,b.Y+b.H*.5);
                centers&=p.Contains(i,center.X,center.Y);
                if(i%columns<columns-1)
                {
                    var gutter=p.Project(b.X+b.W+p.Gap*.5,b.Y+b.H*.5);
                    horizontal&=!p.Contains(i,gutter.X,gutter.Y)&&!p.Contains(i+1,gutter.X,gutter.Y);
                }
                if(i>=columns)
                {
                    var gutter=p.Project(b.X+b.W*.5,b.Y+b.H+p.Gap*.5);
                    vertical&=!p.Contains(i,gutter.X,gutter.Y)&&!p.Contains(i-columns,gutter.X,gutter.Y);
                }
            }
            check(centers&&horizontal&&vertical,"Projected cells hit their own centers and leave gutters unclaimed");
            var connected=new HashSet<int>{0,1,columns};
            check(p.ZoneEdges(0,connected)==3&&p.ZoneEdges(1,connected)==14&&p.ZoneEdges(columns,connected)==13,
                "Only the perimeter of an L-shaped threat receives dashes");
            var a=p.ZoneBounds(0);
            var bRight=p.ZoneBounds(1);
            var bBelow=p.ZoneBounds(columns);
            check(Math.Abs(a.X+a.W-bRight.X)<1e-9&&Math.Abs(bBelow.Y+bBelow.H-a.Y)<1e-9,
                "Adjacent threat fills meet across the horizontal and vertical gutters");
        }

        private static void CheckHudLayout(MobileGeometry g,double safeHeight,Action<bool,string> check)
        {
            double centerAxis=g.Header.X+g.Header.W*0.5;
            GameplayHudLayout.ComputeSaleRowPair(g.Header.W,g.Header.H,out var shopBox,out var saleBox);
            var shopR=GameplayHudLayout.FitAspect(GameplayHudLayout.ResolveAnchor(g.Header,shopBox),GameplayHudLayout.ShoppingListAspect);
            var shopCenteredR=GameplayHudLayout.FitAspect(GameplayHudLayout.ResolveAnchor(g.Header,GameplayHudLayout.ShoppingListCenteredBox),GameplayHudLayout.ShoppingListAspect);
            var saleR=GameplayHudLayout.FitAspect(GameplayHudLayout.ResolveAnchor(g.Header,saleBox),GameplayHudLayout.SaleTagAspect);
            var vsRow=GameplayHudLayout.ResolveAnchor(g.Header,GameplayHudLayout.VersusRowBox);
            var vsR=GameplayHudLayout.FitAspect(GameplayHudLayout.ResolveAnchor(vsRow,GameplayHudLayout.VsBadgeBox),GameplayHudLayout.VsBadgeAspect);
            var cdR=GameplayHudLayout.FitAspect(GameplayHudLayout.ResolveAnchor(g.Header,GameplayHudLayout.RivalCountdownBox),GameplayHudLayout.CountdownAspect);
            var tutR=GameplayHudLayout.ResolveAnchor(g.Header,GameplayHudLayout.TutorialSplitBox);
            GameplayHudLayout.ComputeFooterControls(g.Footer,out var shelfStage,out var boostR,out var setR);

            var shopInk=GameplayHudLayout.InkBounds(shopR,0.925,0.879);
            var saleInk=GameplayHudLayout.InkBounds(saleR,0.870,0.915);
            var cdInk=GameplayHudLayout.InkBounds(cdR,0.908,0.800);

            check(saleR.X+saleR.W<=g.Header.X+g.Header.W+1e-4,"FLASH SALE stays inside the header");
            check(boostR.Y>=g.Footer.Y-1e-4&&setR.Y>=g.Footer.Y-1e-4,"Booster Cluster and Footer Settings stay above the bottom safe edge");
            check(setR.X+setR.W<=g.Footer.X+g.Footer.W+1e-4,"Footer Settings stays inside the right safe edge");
            check(shopR.X>=g.Header.X-1e-4&&shopR.X+shopR.W<=g.Header.X+g.Header.W+1e-4,
                "Wide Shopping List stays cleanly within Safe Area header");
            check(Math.Abs((shopCenteredR.X+shopCenteredR.W*0.5)-centerAxis)<1e-4&&Math.Abs((shelfStage.X+shelfStage.W*0.5)-centerAxis)<1e-4,
                "Centered Shopping List (L1-3) and Footer Dual-Counter Stage stay centered on board axis");
            check(!GameplayHudLayout.Overlaps(shopInk,saleInk,0.0),"Shopping List ink does not overlap FLASH SALE tag");
            check(!GameplayHudLayout.Overlaps(boostR,setR,0.0),"Footer Settings does not overlap 3-Booster cluster");
            check(Math.Abs((boostR.Y+boostR.H*0.5)-(setR.Y+setR.H*0.5))<1e-4,"Footer Settings sits horizontally level with Boosters");
            check(!GameplayHudLayout.Overlaps(shopInk,vsR,0.0),"Shopping List ink does not overlap VS badge");
            check(!GameplayHudLayout.Overlaps(tutR,cdR,0.0),"Tutorial does not overlap Rival Countdown");
            check(cdInk.Y>=g.Board.Y+g.Board.H-1e-4,"Rival Countdown ink stays above Gameplay Board");
            check(boostR.Y+boostR.H<=g.Board.Y+1e-4&&setR.Y+setR.H<=g.Board.Y+1e-4,"Booster Cluster and Footer Settings stay below Gameplay Board");

            foreach(LevelDifficultyClass d in Enum.GetValues(typeof(LevelDifficultyClass)))
            {
                var bR=GameplayHudLayout.FitAspect(GameplayHudLayout.ResolveAnchor(g.Header,GameplayHudLayout.LevelBadgeBox(d)),GameplayHudLayout.LevelBadgeAspect(d));
                var bInk=GameplayHudLayout.InkBounds(bR,GameplayHudLayout.BadgeInkWidth,GameplayHudLayout.BadgeInkHeight);
                check(Math.Abs((bR.X+bR.W*0.5)-centerAxis)<1e-4,"Level Badge stays centered");
                check(bR.Y+bR.H<=safeHeight+1e-4,"Level Badge stays strictly inside Safe Area");
                check(!GameplayHudLayout.Overlaps(bInk,shopInk,0.0)&&
                    !GameplayHudLayout.Overlaps(bInk,GameplayHudLayout.InkBounds(shopCenteredR,0.925,0.879),0.0),
                    "Level Badge ink does not overlap Shopping List in either position");
                var textBox=GameplayHudLayout.LevelBadgeTextBounds(d);
                bool hasIcon=d==LevelDifficultyClass.Hard||d==LevelDifficultyClass.SuperHard;
                check(hasIcon?textBox.X0>=0.32f:Math.Abs(textBox.CenterX-0.5f)<1e-4,
                    "Level title is centered in its cream face or clears the difficulty icon");
            }
        }

        private static void CheckBoardWarningMotion(Action<bool,string> check)
        {
            var motion=new BoardWarningMotion();
            int[] oldZone={1,2,7,8}, newZone={0,6};
            motion.Show(oldZone,false,false);
            check(motion.IncomingOpacity==0f&&motion.Outgoing.Count==0,"Warning begins transparent");
            motion.Advance(BoardWarningMotion.FadeInSeconds*.5f,false);
            check(Math.Abs(motion.IncomingOpacity-.5f)<1e-5,"Warning fade-in midpoint");
            motion.Show(oldZone,false,false);
            check(Math.Abs(motion.IncomingOpacity-.5f)<1e-5,"Repeated render does not restart warning");
            motion.Advance(BoardWarningMotion.FadeInSeconds*.5f,false);
            check(motion.IncomingOpacity==1f&&motion.Urgency==0f,"Normal warning settles at approved opacity and speed");

            check(motion.CountScale>=1f&&motion.CountScale<=1.045f,"Cell numbers breathe within bounds");
            float wave=motion.Wave, opacity=motion.BorderOpacity;
            motion.Show(oldZone,true,false);
            check(Math.Abs(motion.Wave-wave)<1e-5&&Math.Abs(motion.BorderOpacity-opacity)<1e-5,
                "Urgency starts without a phase or opacity jump");
            motion.Advance(BoardWarningMotion.UrgencySeconds*.5f,false);
            check(Math.Abs(motion.Urgency-.5f)<1e-5&&motion.Highlight>0f,"Urgency eases and highlights once");
            float highlight=motion.Highlight;
            motion.Show(oldZone,true,false);
            check(Math.Abs(motion.Highlight-highlight)<1e-5,"Repeated urgent render does not retrigger highlight");
            motion.Advance(BoardWarningMotion.HighlightSeconds,false);
            check(motion.Urgency==1f&&motion.Highlight==0f&&motion.HudScale>=.976f&&motion.HudScale<=1.024f,
                "Urgency reaches Rhythm B and the bounded HUD pulse");

            motion.Show(newZone,false,false);
            check(motion.Zone.Count==2&&newZone.All(motion.Zone.Contains)&&motion.Outgoing.Count==4&&motion.OutgoingOpacity==1f&&motion.IncomingOpacity==0f,
                "Retarget immediately receives the replacement and retires the old footprint");
            motion.Advance(BoardWarningMotion.RetargetFadeSeconds*.5f,false);
            check(motion.OutgoingOpacity>0f&&motion.OutgoingOpacity<1f&&motion.IncomingOpacity>0f,
                "Retarget crossfade progresses without waiting for gameplay");
            motion.Advance(BoardWarningMotion.FadeInSeconds,false);
            check(motion.Outgoing.Count==0&&motion.OutgoingOpacity==0f&&motion.IncomingOpacity==1f&&motion.Urgency>0f,
                "Old outline is cleared and the new zone is fully visible while rhythm eases");
            motion.Advance(BoardWarningMotion.UrgencySeconds,false);
            check(motion.Urgency==0f&&motion.HudScale==1f,"Retarget returns to normal HUD rhythm");

            motion.Show(Array.Empty<int>(),false,false);
            check(motion.Zone.Count==0&&motion.Outgoing.Count==2&&motion.OutgoingOpacity==1f,"Warning ends with fade-out only");
            motion.Advance(BoardWarningMotion.FadeOutSeconds,false);
            check(!motion.HasVisibleZone&&motion.BorderOpacity==0f&&motion.OutgoingBorderOpacity==0f,"No stale warning after fade-out");
            motion.Show(oldZone,true,true);
            check(motion.IncomingOpacity==1f&&motion.BorderOpacity==1f&&motion.Pulse==.5f&&motion.HudScale==1f&&motion.CountScale==1f&&motion.Highlight==0f,
                "Reduced Motion snaps to the original static urgent appearance");
            motion.Show(newZone,false,true);
            check(motion.Outgoing.Count==0&&motion.IncomingOpacity==1f&&motion.Urgency==0f,"Reduced Motion retargets immediately");
            motion.Reset();
            check(!motion.HasVisibleZone&&motion.IncomingOpacity==0f&&motion.OutgoingOpacity==0f&&motion.HudScale==1f,"Level change clears warning visuals");
        }

        private static void CheckSoldOutWaveTiming(Action<bool,string> check)
        {
            const double duration = .6, tolerance = .000001;
            var single = new SoldOutWaveTiming(1,duration);
            check(Math.Abs(single.PhaseAt(.09,0) - .15f) < tolerance &&
                Math.Abs(single.EndAt - duration) < tolerance,"One SOLD OUT row keeps the original motion");

            foreach (int rows in new[] {2,3,4,8})
            {
                var batch = new SoldOutWaveTiming(rows,duration);
                check(batch.EndAt <= .85,"SOLD OUT batch stays within its presentation window");
                check(Enumerable.Range(1,rows-1).All(row => batch.PhaseAt(.08,row) == batch.PhaseAt(.08,0)),
                    "All SOLD OUT rows descend together before the first strike");
                for (int row=0; row<rows; row++)
                {
                    double contact = batch.ContactAt(row);
                    check(!batch.HasContacted(contact-.001,row) && batch.HasContacted(contact,row) &&
                        Math.Abs(batch.PhaseAt(contact,row) - SoldOutWaveTiming.ImpactPhase) < tolerance,
                        "Each SOLD OUT row keeps its own contact frame");
                    float holding = batch.PhaseAt(batch.LiftAt-.001,row);
                    check(holding >= SoldOutWaveTiming.ImpactPhase && holding < SoldOutWaveTiming.LiftPhase,
                        "SOLD OUT marks stay grounded until every row has struck");
                    check(batch.PhaseAt(batch.LiftAt+.02,row) == batch.PhaseAt(batch.LiftAt+.02,0),
                        "All SOLD OUT rows begin lifting and revealing ink together");
                }
                foreach (int fps in new[] {30,60})
                {
                    int[] frames = Enumerable.Range(0,rows).Select(row =>
                        (int)Math.Ceiling((batch.ContactAt(row)-tolerance)*fps)).ToArray();
                    int gap = rows > 4 ? fps / 30 : fps / 15;
                    check(frames.Zip(frames.Skip(1),(x,y)=>y-x).All(step=>step==gap),
                        "SOLD OUT row impacts keep an even frame cadence");
                }
            }
        }

        private static void CheckSoldOut(Level level,Action<bool,string> check)
        {
            var start=RuleEngine.Start(level);
            var opening=RuleEngine.Play(level,start,level.expectedSolution[0]);
            var first=opening.State;
            var soldOut=Enumerable.Range(0,first.Board.Length).Where(first.IsSoldOut).ToArray();
            check(soldOut.Length>=3,"One match can settle several SOLD OUT cells together");
            check(opening.Frames.Any(f=>f.Kind==FrameKind.Match&&
                f.Cells.Any(i=>f.Board[i]=='.'&&!first.IsSoldOut(i))),
                "Gravity can refill a temporary hole without marking it SOLD OUT");
            check(RuleEngine.ValidMoves(level,first.Board).All(m=>
                !first.IsSoldOut(RuleEngine.Index(level,m.r1,m.c1))&&
                !first.IsSoldOut(RuleEngine.Index(level,m.r2,m.c2))),
                "Solver cannot swap into a SOLD OUT cell");
            int edge=soldOut.First(i=>i+level.columns<first.Board.Length&&!first.IsSoldOut(i+level.columns));
            var swapIntoStamp=new Move(edge/level.columns+1,edge%level.columns+1,
                edge/level.columns+2,edge%level.columns+1);
            check(!RuleEngine.Play(level,first,swapIntoStamp).Valid,"Player cannot swap into a SOLD OUT cell");

            var rival=RuleEngine.Play(level,first,level.expectedSolution[1]);
            check(rival.Frames.Any(f=>f.Kind==FrameKind.Grab)&&
                rival.Frames.Where(f=>f.Kind==FrameKind.Match||f.Kind==FrameKind.Grab)
                    .All(f=>!f.Cells.Any(first.IsSoldOut)),
                "Neither matches nor the rival collect stamped coordinates");
            int pickup=rival.Frames.ToList().FindIndex(f=>f.Kind==FrameKind.Grab);
            var atPickup=FeedbackPlanner.SoldOutAtGrab(rival.Frames[pickup-1].Board,rival,pickup+1);
            var beforePickup=rival.Frames[pickup-1].Board;
            check(atPickup.Length==4&&atPickup.All(i=>beforePickup[i]!='.'&&rival.State.IsSoldOut(i)),
                "L2 stamps all four permanent vacancies from the rival grab");
            var saved=new AttemptReplay{levelId=level.id};
            foreach(var move in level.expectedSolution.Take(2))saved.AddMove(move,null);
            var restored=saved.Restore(level);
            check(restored?.Key==rival.State.Key&&restored.Outcome==rival.State.Outcome&&
                soldOut.All(restored.IsSoldOut),"Replay restore retains board, rival and stamp state");
            var winning=RuleEngine.Play(level,rival.State,level.expectedSolution[2]).State;
            saved.moves.Add(level.expectedSolution[2]);
            check(saved.Restore(level)?.Outcome==Outcome.Win&&soldOut.All(winning.IsSoldOut),
                "Completed attempt retains SOLD OUT cells");
            saved.moves.Add(level.expectedSolution[0]);
            check(saved.Restore(level)==null,"Replay after a terminal result is rejected");
            check(soldOut.All(i=>!RuleEngine.Start(level).IsSoldOut(i)),"Reset clears depleted cells");
        }

        private static (int,int,int,int) Coordinates(Move move)
            =>(move.r1,move.c1,move.r2,move.c2);

        private static IEnumerable<(int,int,int,int)> ReferenceMoves(Level level,string board)
        {
            for(int row=1;row<=level.rows;row++)
                for(int col=1;col<=level.columns;col++)
                    foreach(var target in new[]{(row,col+1),(row+1,col)})
                    {
                        int from=RuleEngine.Index(level,row,col);
                        int to=RuleEngine.Index(level,target.Item1,target.Item2);
                        if(to<0||board[from]=='.'||board[to]=='.'||board[from]==board[to])continue;
                        var swapped=board.ToCharArray();
                        swapped[from]=board[to];
                        swapped[to]=board[from];
                        if(RuleEngine.Matches(swapped,level.rows,level.columns).Length>0)
                            yield return (row,col,target.Item1,target.Item2);
                    }
        }
    }
}
