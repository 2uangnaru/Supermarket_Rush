using System;
using System.IO;
using System.Text.Json;
using System.Linq;
using System.Collections.Generic;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

// Search near the original layout with the original difficulty, intent and fairness gates.
static class ChargeAudit
{
    public static void Run()
    {
        var options=new JsonSerializerOptions{IncludeFields=true};
        foreach(var name in new[]{"ProductionLevels","v5_2/BalancedV52","v5_2/ScaleV52","FlashSaleLevels"})
        {
            var text=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,name+".json"));
            var pack=JsonSerializer.Deserialize<LevelCatalog>(text,options);
            var meta=JsonSerializer.Deserialize<CatalogMeta>(text,options);
            V5Config.Classifier=name=="ProductionLevels"?"v5.0":"v5.2";
            System.Threading.Tasks.Parallel.ForEach(pack.levels.Where(RuleEngine.HasSale),new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=3},x=>{
              try{
                var m=meta.For(x.id);
                var rng=new Random(x.id);
                var palette=string.Concat(x.board).Distinct().ToArray();
                var seen=new HashSet<string>();
                var sw=System.Diagnostics.Stopwatch.StartNew();
                string why="";
                for(int k=0;k<4000 && sw.Elapsed.TotalSeconds<22;k++){
                    var l=TimedRivalDesigner.Clone(x);
                    int first=k==0?x.saleWaves[0].turn:k<=3?k:1+rng.Next(x.saleWaves[0].turn);
                    for(int z=0;z<l.saleWaves.Length;z++)l.saleWaves[z].turn+=first-x.saleWaves[0].turn;
                    if(k>3){
                        if(l.saleWaves.Length>1&&rng.Next(2)==0)l.saleWaves[1].turn=l.saleWaves[0].turn+1;
                        int edits=rng.Next(1,k<180?2:4);
                        for(int e=0;e<edits;e++){
                            int row=rng.Next(l.rows),col=rng.Next(l.columns);
                            var a=l.board[row].ToCharArray();a[col]=palette[rng.Next(palette.Length)];l.board[row]=new string(a);
                        }
                        if(k>60&&rng.Next(3)==0){
                            var g=l.goals[rng.Next(l.goals.Length)];g.count=Math.Max(1,g.count-rng.Next(1,4));
                        }
                    }
                    if(!seen.Add(string.Concat(l.board)+string.Join(",",l.saleWaves.Select(w=>w.turn))+"-"+string.Join(",",l.goals.Select(g=>g.count))))continue;
                    if(RuleEngine.Matches(string.Concat(l.board).ToCharArray(),l.rows,l.columns).Length>0||!RuleEngine.ValidMoves(l,string.Concat(l.board)).Any())continue;
                    try{RuleEngine.Validate(l);}catch(ArgumentException){continue;}
                    V5Report r=null; double contest=0;
                    if(m!=null){
                        r=LevelEvaluator.Evaluate(l,Enum.Parse<V5Intent>(m.intent),Enum.Parse<DifficultyClass>(m.target),m.display,k<4?120000:4500,false);
                        if(k==0)why=string.Join("|",r.HardFails.Concat(r.IntentFails));
                        if(!r.Pass||l.rivalEvents.Any(RuleEngine.IsAdaptive)&&r.RelocationExposure<.15)continue;
                    }else{
                        var s=Solver.Solve(l);if(s.Status!="solvable")continue;
                        var a=SaleAnalysis.Analyze(l,bots:false);contest=a.FreshTargetIntoZoneRate;
                        if(pack.progression.Contains(l.id)&&(a.DeadlockBeforeSaleRate>.02||a.WinBeforeRival))continue;
                        if(l.id==307){
                            var st=RuleEngine.Start(l);var landed=new List<int>();
                            foreach(var mv in s.Solution){var t=RuleEngine.Play(l,st,mv);landed.AddRange(t.Frames.Where(f=>f.Kind==FrameKind.Sale).Select(f=>f.Cells.Length));st=t.State;}
                            if(landed.Count<1||landed[0]!=0)continue;
                        }
                    }
                    Console.WriteLine("AUDIT "+JsonSerializer.Serialize(new{l.id,k,l.board,turns=l.saleWaves.Select(w=>w.turn),goal=l.goals.ToDictionary(g=>g.item,g=>g.count),contest,why,r?.Difficulty,r?.Quality,r?.Tension,r?.Confidence,r?.CasualWin,r?.ExperiencedWin,r?.NearLossExposure,r?.NearLossRecoverability,landed=r?.Waves.Select(w=>w.LandedMean)}));return;
                }
                Console.WriteLine("MISSING "+x.id+" "+why);
              }catch(Exception e){Console.WriteLine("PROBLEM "+x.id+" "+e);}
            });
        }
    }
}
