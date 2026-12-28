using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.EndlessRush;

namespace SupermarketRush.Checks
{
    // Endless Rush engine (28/12/2026). Every frame of many runs is re-derived here from the previous frame by a second, separately
    // written set of rules, so a mistake in the engine cannot hide behind its own helpers.
    public static class EndlessRushChecks
    {
        const int Size=7,Count=49;const char E='.';
        static int n;
        static void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Endless Rush: "+message);}

        // campaign: catalogs whose replays must be untouched by Endless Rush running next to them.
        public static int Run(LevelCatalog[] campaign,Action<string> log)
        {
            n=0;
            string before=string.Join("\n",campaign.Select(Replay));
            Basics();InitialBoards();InvalidSwaps();Endings();Tuning();
            var seen=Audit();
            Determinism();
            Check(before==string.Join("\n",campaign.Select(Replay)),"campaign replays unchanged after Endless Rush runs");
            log("Endless Rush PASS: "+n+" checks; "+seen);
            return n;
        }

        static void Basics()
        {
            Check(EndlessSnapshot.Products=="TMBO"&&EndlessSnapshot.Count==Count,"contract board and products");
            foreach(var (items,combo,points) in new[]{(3,1,30),(4,1,50),(5,1,70),(6,1,90),(3,2,60),(4,3,150),(9,1,150),(3,5,150)})
                Check(EndlessRushScore.Wave(items,combo)==points,"score of "+items+" items, combo "+combo);
            Check(EndlessRushScore.Add(int.MaxValue-10,30)==int.MaxValue,"the score never overflows");
            // A line and a square sharing an item: each cell once.
            var b=Board(".......",".......",".......",".......",".......","TT.....","TTTMBOM");
            Check(EndlessRushRules.Matches(b).SequenceEqual(new[]{35,36,42,43,44}),"union of a line and a square");
            // Pinned numbers: the same on Mono, IL2CPP and .NET.
            var r=new EndlessRushRandom(12345,1);
            Check(string.Join(",",Enumerable.Range(0,8).Select(_=>r.Next(100)))==PinnedRandom,"random sequence is pinned, got "+Sequence());
            var d=EndlessRushConfig.Default;
            Check(d.SaleThreshold==4&&d.SaleItems==20&&d.RaidItems==4&&EndlessRushConfig.WarningMoves==2&&d.HeadStartPercent==0,"agreed defaults, head start off");
            Check(Enumerable.Range(0,60).All(i=>d.ItemsAfter(i)<=20&&d.ItemsAfter(i)>=14&&d.PeriodAfter(i+1)>=4&&d.PeriodAfter(i+1)<=6),"restock and raid period limits");
            foreach(var bad in new Action[]{()=>new EndlessRushConfig(saleThreshold:0),()=>new EndlessRushConfig(raidItems:5),()=>new EndlessRushConfig(firstRaid:1),
                ()=>new EndlessRushConfig(minRaidPeriod:2),()=>new EndlessRushConfig(headStartPercent:51),()=>new EndlessRushSession(1,-1),()=>new EndlessRushSession(1,0,null,new string(E,Count))})
                Check(Throws(bad),"invalid tuning or start is refused");
        }
        const string PinnedRandom="36,83,61,35,18,44,29,10";
        static string Sequence(){var r=new EndlessRushRandom(12345,1);return string.Join(",",Enumerable.Range(0,8).Select(_=>r.Next(100)));}
        static bool Throws(Action a){try{a();return false;}catch(ArgumentException){return true;}}

        static void InitialBoards()
        {
            var boards=new HashSet<string>();
            foreach(int seed in Enumerable.Range(-150,300).Concat(new[]{int.MinValue,int.MaxValue}))
            {
                var s=new EndlessRushSession(seed,900).Current;var b=s.Board.ToArray();boards.Add(new string(b));
                Check(b.All(c=>"TMBO".IndexOf(c)>=0),"full starting board, seed "+seed);
                Check(Hits(b).Count==0&&Legal(b).Count>0,"no match waiting and a legal swap, seed "+seed);
                Check(s.Score==0&&s.Turn==0&&s.SaleCharge==0&&s.RaidCells.Count==0&&s.RaidMovesLeft==0&&!s.IsOver&&s.BestAtStart==900&&s.BestScore==900,"clean start, seed "+seed);
            }
            Check(boards.Count==302,"every seed has its own board");
        }

        static void InvalidSwaps()
        {
            // Every pair of cells, on a fresh board and on one with SOLD OUT cells: accepted exactly when the oracle says so.
            foreach(int turns in new[]{0,3})
            {
                var probe=Fresh(turns);var board=probe.Current.Board.ToArray();var legal=Legal(board);
                Check(turns==0||board.Contains(E),"the later board has SOLD OUT cells");
                for(int a=-1;a<=Count;a++)for(int b=-1;b<=Count;b++)
                {
                    if(legal.Contains((Math.Min(a,b),Math.Max(a,b)))){Check(Fresh(turns).TrySwap(a,b).Accepted,"legal swap "+a+"-"+b);continue;}
                    var current=probe.Current;var move=probe.TrySwap(a,b);
                    Check(!move.Accepted&&move.Frames.Count==0&&ReferenceEquals(move.Final,current)&&ReferenceEquals(probe.Current,current),"refused swap changes nothing "+a+"-"+b);
                }
                // After thousands of refused swaps the run continues exactly like an untouched one: no random number was used.
                Check(Trace(probe,40,7)==Trace(Fresh(turns),40,7),"refused swaps never move the random sequence");
            }
        }
        static EndlessRushSession Fresh(int turns)
        {
            var s=new EndlessRushSession(77,0);
            for(int i=0;i<turns;i++){var m=Legal(s.Current.Board.ToArray()).First();s.TrySwap(m.Item1,m.Item2);}
            return s;
        }

        static void Endings()
        {
            string row=".......";
            var sold=new EndlessRushSession(1,0,null,new string(Board(row,row,row,row,row,row,"TTMT...")));
            var end=sold.TrySwap(45,44); // Either direction of the same swap.
            Check(end.Accepted&&end.Final.IsOver&&end.Final.Loss==EndlessLossReason.SoldOut&&end.Final.Score==30,"no product has three items left: Sold Out");
            Check(end.Frames[0].Cells.SequenceEqual(new[]{44,45}),"swap endpoints in board order");
            Check(!sold.TrySwap(45,46).Accepted&&!sold.TrySwap(44,45).Accepted,"nothing is accepted after the end");
            var stuck=new EndlessRushSession(1,0,null,new string(Board(row,row,row,row,row,"......B","TTMTBOB"))).TrySwap(44,45).Final;
            Check(stuck.Loss==EndlessLossReason.NoMoves&&stuck.Board.Count(c=>c=='B')==3,"goods left but no legal swap: No Moves");
            // The same dead board, but the swap also fills the energy: the sale comes first and the run goes on.
            var saved=new EndlessRushSession(1,0,new EndlessRushConfig(saleThreshold:1),new string(Board(row,row,row,row,row,"......B","TTMTBOB"))).TrySwap(44,45);
            Check(!saved.Final.IsOver&&saved.Final.Board.Count(c=>c!=E)==5+20&&saved.Final.SaleCharge==0,"FLASH SALE revives a board without a legal swap");
            Check(saved.Frames.Take(saved.Frames.Count-1).All(f=>!f.After.IsOver),"game over is only ever decided on the Stable frame");
        }

        static void Tuning()
        {
            // The raid rhythm is counted in moves only and stays off the phase that lands right before a sale (see the report).
            var s=new EndlessRushSession(3,0,new EndlessRushConfig(saleItems:49,minSaleItems:49,saleThreshold:1));var landed=new List<int>();
            for(int i=0;i<60&&!s.Current.IsOver;i++){var m=Legal(s.Current.Board.ToArray())[0];var r=s.TrySwap(m.Item1,m.Item2);if(r.Frames.Any(f=>f.Kind==EndlessFrameKind.Raid))landed.Add(r.Final.Turn);}
            Check(string.Join(",",landed)=="10,16,22,27,32,37,41,45,49,53,57","raid rhythm, got "+string.Join(",",landed));

            // Restock: any SOLD OUT cell can come back, the lowest open cells first, never on top of an item.
            for(int seed=0;seed<40;seed++)
            {
                var empty=Enumerable.Repeat(E,Count).ToArray();var all=EndlessRushRules.Restock(empty,49,true,new EndlessRushRandom(seed,9));
                Check(all.Length==49&&empty.All(c=>c!=E),"a sale can refill every cell");
                var some=Enumerable.Repeat(E,Count).ToArray();some[45]='T';var cells=EndlessRushRules.Restock(some,20,true,new EndlessRushRandom(seed,9));
                Check(cells.Length==20&&!cells.Contains(45)&&some[45]=='T'&&cells.Count(i=>i>=42)==6&&cells.Count(i=>i>=35&&i<42)==7&&cells.Count(i=>i>=28&&i<35)==7,"level restock on open cells");
            }
            // Raid targets: at most four, single cells, and blind to what the goods are.
            var hits=new int[Count];
            for(int seed=0;seed<400;seed++)
            {
                var b=new EndlessRushSession(seed,0).Current.Board.ToArray();
                var cells=EndlessRushRules.RaidTargets(b,4,new EndlessRushRandom(seed,2));
                var other=b.Select(c=>"TMBO"[("TMBO".IndexOf(c)+1+seed%3)%4]).ToArray();
                Check(cells.Length==4&&Apart(cells),"four single cells");
                Check(cells.SequenceEqual(EndlessRushRules.RaidTargets(other,4,new EndlessRushRandom(seed,2))),"targets ignore the products");
                foreach(int i in cells)hits[i]++;
            }
            Check(hits.All(h=>h>=8),"every cell can be targeted");
            var pair=Enumerable.Repeat(E,Count).ToArray();pair[47]=pair[48]='T';
            Check(EndlessRushRules.RaidTargets(pair,4,new EndlessRushRandom(1,2)).Length==1,"fewer targets rather than a cluster");

            // The proposed head start is a visible starting score, and only when switched on.
            Check(new EndlessRushSession(5,4000).Current.Score==0,"head start is off by default");
            var help=new EndlessRushSession(5,4000,new EndlessRushConfig(headStartPercent:10)).Current;
            Check(help.Score==400&&help.BestScore==4000&&help.Board.SequenceEqual(new EndlessRushSession(5,4000).Current.Board),"head start changes the score, not the board");
        }

        // Plays whole runs and re-derives every frame. Returns what was covered; each rare situation must really have happened.
        static string Audit()
        {
            int moves=0,raids=0,partial=0,allSaved=0,sales=0,both=0,revived=0,gone=0,chains=0,rescued=0,settled=0,burned=0;
            var restocked=new HashSet<int>();var items=new Dictionary<char,int>();var config=EndlessRushConfig.Default;
            for(int seed=1;seed<=150;seed++)
            {
                var session=new EndlessRushSession(seed,500);var pick=new EndlessRushRandom(seed,99);
                int raidsDone=0,salesDone=0;
                while(!session.Current.IsOver&&session.Current.Turn<120)
                {
                    var start=session.Current;string at=", seed "+seed+" move "+(start.Turn+1);
                    string frozen=new string(start.Board.ToArray())+start.Score+string.Join(",",start.RaidCells);
                    var legal=Legal(start.Board.ToArray());var m=legal[pick.Next(legal.Count)];
                    var result=session.TrySwap(m.Item1,m.Item2);moves++;
                    Check(result.Accepted&&ReferenceEquals(result.Final,session.Current)&&ReferenceEquals(result.Final,result.Frames[result.Frames.Count-1].After),"accepted, Final = Current = last frame"+at);
                    Check(frozen==new string(start.Board.ToArray())+start.Score+string.Join(",",start.RaidCells),"older snapshots never change"+at);

                    var board=start.Board.ToArray();int score=start.Score,charge=start.SaleCharge,combo=0,k=0;bool falling=false,raid=false,sale=false;
                    bool due=start.RaidMovesLeft==1;var warned=start.RaidCells.ToArray();
                    EndlessFrame Next(EndlessFrameKind kind)
                    {
                        Check(k<result.Frames.Count&&result.Frames[k].Kind==kind,"expected "+kind+" at frame "+k+at);
                        return result.Frames[k++];
                    }
                    void Same(EndlessFrame f)
                    {
                        var a=f.After;string what=" after "+f.Kind+" (frame "+(k-1)+")"+at;
                        Check(a.Board.SequenceEqual(board),"board"+what);
                        Check(a.Score==score&&a.SaleCharge==charge&&a.SaleThreshold==4&&a.Turn==start.Turn+1&&a.BestAtStart==500&&a.BestScore==Math.Max(500,score),"score, energy, turn"+what);
                        if(f.Kind!=EndlessFrameKind.Stable)
                            Check(a.Loss==EndlessLossReason.None&&(raid?a.RaidCells.Count==0&&a.RaidMovesLeft==0:a.RaidCells.SequenceEqual(warned)&&a.RaidMovesLeft==start.RaidMovesLeft),"warning holds until the raid or the settled board"+what);
                        Check(f.Cells.SequenceEqual(f.Cells.OrderBy(i=>i)),"cells in board order"+what);
                    }
                    void Fall()
                    {
                        var f=Next(EndlessFrameKind.Gravity);var moved=new Dictionary<int,int>();var old=board;board=(char[])old.Clone();
                        for(int c=0;c<Size;c++)
                        {
                            var column=Enumerable.Range(0,Size).Select(r=>r*Size+c).Where(i=>old[i]!=E).ToArray();
                            for(int r=0;r<Size;r++)board[r*Size+c]=E;
                            for(int j=0;j<column.Length;j++){int to=(Size-column.Length+j)*Size+c;board[to]=old[column[j]];if(to!=column[j])moved[column[j]]=to;}
                        }
                        Check(f.Motions.Count==moved.Count&&f.Motions.All(x=>moved.TryGetValue(x.From,out int to)&&to==x.To),"gravity From/To"+at);
                        Check(f.Cells.SequenceEqual(moved.Values.OrderBy(i=>i))&&f.Combo==0,"gravity cells are the landing cells"+at);
                        Same(f);
                    }
                    void Clear(bool player)
                    {
                        for(int wave=1;;wave++)
                        {
                            var hit=Hits(board);if(hit.Count==0)break;
                            var f=Next(EndlessFrameKind.Match);
                            Check(f.Cells.SequenceEqual(hit)&&f.Combo==(player?wave:0),"match union and combo"+at);
                            foreach(int i in hit)board[i]=E;
                            if(player){if(wave==1)charge++;score+=wave*(hit.Count*10+(hit.Count-3)*10);combo=wave;}
                            else{settled++;if(sale)burned++;}
                            Same(f);Fall();falling=true;
                        }
                    }

                    var swap=Next(EndlessFrameKind.Swap);
                    Check(swap.Cells.SequenceEqual(new[]{m.Item1,m.Item2}),"swap endpoints"+at);
                    char t=board[m.Item1];board[m.Item1]=board[m.Item2];board[m.Item2]=t;Same(swap);
                    Clear(true);Check(falling&&combo>0,"a legal swap always matches"+at);if(combo>1)chains++;
                    Check(charge==start.SaleCharge+1,"one energy per move, however long the chain"+at);
                    if(due)
                    {
                        raid=true;raids++;raidsDone++;var f=Next(EndlessFrameKind.Raid);
                        var stolen=warned.Where(i=>board[i]!=E).ToArray();
                        Check(f.Cells.SequenceEqual(stolen)&&f.Combo==0,"the raid takes what is left on the published cells only"+at);
                        foreach(int i in stolen)board[i]=E;Same(f);
                        if(stolen.Length==0)allSaved++;else{if(stolen.Length<warned.Length)partial++;Fall();Clear(false);}
                    }
                    if(charge==4)
                    {
                        sale=true;sales++;if(raid)both++;bool dead=Legal(board).Count==0;
                        var f=Next(EndlessFrameKind.Sale);charge=0;
                        int open=board.Count(c=>c==E),most=Math.Max(14,20-salesDone++/4);
                        Check(f.Cells.Count==Math.Min(open,most)&&f.Cells.All(i=>board[i]==E)&&f.Combo==0,"a sale restocks SOLD OUT cells up to its size"+at);
                        foreach(int i in f.Cells){board[i]=f.After.Board[i];Check(board[i]!=E,"restocked cell holds an item"+at);restocked.Add(i);gone++;items[board[i]]=items.TryGetValue(board[i],out int c)?c+1:1;}
                        for(int i=0;i<Count-Size;i++)Check(board[i]==E||board[i+Size]!=E,"no floating item after a sale"+at);
                        Same(f);Clear(false);
                        if(dead&&Legal(board).Count>0)revived++;
                    }
                    var last=Next(EndlessFrameKind.Stable);Check(k==result.Frames.Count&&last.Cells.Count==0,"Stable closes the move"+at);Same(last);
                    var final=last.After;bool over=Legal(board).Count==0;
                    Check(final.IsOver==over&&Hits(board).Count==0,"game over exactly when no legal swap is left"+at);
                    if(over)Check(final.Loss==("TMBO".Any(p=>board.Count(c=>c==p)>=3)?EndlessLossReason.NoMoves:EndlessLossReason.SoldOut),"reason of the loss"+at);
                    else if(legal.Count==1)rescued++;
                    // Countdown 2, 1, raid: two valid moves after the warning appears, on the same cells.
                    if(start.RaidMovesLeft==2)Check(final.RaidMovesLeft==1&&final.RaidCells.SequenceEqual(warned),"countdown 2 to 1, same cells"+at);
                    else if(final.RaidMovesLeft>0)
                        Check(final.RaidMovesLeft==2&&!raid&&final.RaidCells.Count<=4&&Apart(final.RaidCells.ToArray())&&final.RaidCells.All(i=>board[i]!=E),"a new warning starts at 2 on single stocked cells"+at);
                    if(due)Check(final.RaidCells.Count==0,"a calm move between two raids"+at);
                }
            }
            Check(partial>0&&allSaved>0&&both>0&&revived>0&&chains>0&&rescued>0&&settled>0,"every situation was met: "+partial+"/"+allSaved+"/"+both+"/"+revived+"/"+chains+"/"+rescued+"/"+settled);
            Check(burned==0,"restocked goods never clear by themselves");
            Check(restocked.Count==Count,"every cell came back from SOLD OUT at least once, got "+restocked.Count);
            Check(items.Values.All(v=>v>gone*.22&&v<gone*.28),"the four products arrive evenly");
            return moves+" moves re-derived, "+raids+" raids ("+partial+" partly and "+allSaved+" fully saved), "+sales+" sales, "+both+" raid-then-sale moves, "+revived+" dead boards revived";
        }

        static void Determinism()
        {
            foreach(int seed in new[]{1,2,3,-7,int.MinValue})
            {
                string a=Trace(new EndlessRushSession(seed,0),200,seed);
                Check(a==Trace(new EndlessRushSession(seed,0),200,seed),"same seed and swaps, same frames, seed "+seed);
                // The record never changes the run: no hidden help and no hidden pressure.
                Check(a==Trace(new EndlessRushSession(seed,999999),200,seed),"the record does not influence the run, seed "+seed);
            }
            string pinned=Hash(Trace(new EndlessRushSession(2026,0),200,1));
            Check(pinned==PinnedRun,"pinned run, got "+pinned); // A change here means old seeds play differently.
        }
        const string PinnedRun="6c24c126/11594";
        static string Trace(EndlessRushSession s,int moves,int seed)
        {
            var pick=new EndlessRushRandom(seed,5);var text=new System.Text.StringBuilder();
            for(int i=0;i<moves&&!s.Current.IsOver;i++)
            {
                var legal=Legal(s.Current.Board.ToArray());var m=legal[pick.Next(legal.Count)];
                foreach(var f in s.TrySwap(m.Item1,m.Item2).Frames)
                    text.Append(f.Kind).Append(new string(f.After.Board.ToArray())).Append(' ').Append(f.After.Score).Append(' ').Append(f.After.SaleCharge).Append(' ').Append(f.Combo).Append(' ')
                        .Append(string.Join(",",f.Cells)).Append(' ').Append(string.Join(",",f.Motions.Select(x=>x.From+">"+x.To))).Append(' ').Append(string.Join(",",f.After.RaidCells)).Append(' ').Append(f.After.RaidMovesLeft).Append(f.After.Loss).Append('\n');
            }
            return text.ToString();
        }
        static string Hash(string text){uint h=2166136261;foreach(char c in text)unchecked{h=(h^c)*16777619;}return h.ToString("x8")+"/"+text.Length;}

        // ---- Second set of rules, written without RuleEngine ----
        static List<int> Hits(char[] b)
        {
            var hit=new SortedSet<int>();
            void Group(params int[] cells){if(b[cells[0]]!=E&&cells.All(i=>b[i]==b[cells[0]]))hit.UnionWith(cells);}
            for(int i=0;i<Count;i++)
            {
                int r=i/Size,c=i%Size;
                if(c<=4)Group(i,i+1,i+2);if(r<=4)Group(i,i+7,i+14);if(r<=5&&c<=5)Group(i,i+1,i+7,i+8);
            }
            return hit.ToList();
        }
        static List<(int,int)> Legal(char[] b)
        {
            var list=new List<(int,int)>();
            for(int i=0;i<Count;i++)foreach(int j in new[]{i%Size<6?i+1:-1,i+Size<Count?i+Size:-1})
            {
                if(j<0||b[i]==E||b[j]==E||b[i]==b[j])continue;
                char t=b[i];b[i]=b[j];b[j]=t;if(Hits(b).Count>0)list.Add((i,j));t=b[i];b[i]=b[j];b[j]=t;
            }
            return list;
        }
        static bool Apart(int[] cells)=>cells.All(a=>cells.All(b=>a==b||Math.Max(Math.Abs(a/Size-b/Size),Math.Abs(a%Size-b%Size))>1));
        static char[] Board(params string[] rows)=>string.Concat(rows).ToCharArray();
        static string Replay(LevelCatalog catalog)
        {
            var text=new System.Text.StringBuilder();
            foreach(var level in catalog.levels)
            {
                var s=RuleEngine.Start(level);
                foreach(var m in level.expectedSolution??Array.Empty<Move>())
                {
                    var r=RuleEngine.Play(level,s,m);s=r.State;
                    foreach(var f in r.Frames)text.Append(f.Kind).Append(string.Join(",",f.Cells??Array.Empty<int>()));
                    text.Append(s.Board).Append(s.Outcome);
                }
                Check(level.expectedSolution==null||level.expectedSolution.Length==0||s.Outcome==Outcome.Win,"campaign solution still wins, level "+level.id);
            }
            return text.ToString();
        }
    }
}
