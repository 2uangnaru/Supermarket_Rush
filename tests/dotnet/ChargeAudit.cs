using System;
using System.IO;
using System.Text.Json;
using System.Linq;
using System.Collections.Generic;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;
static class ChargeAudit
{
    public static void Run()
    {
        var opt=new JsonSerializerOptions{IncludeFields=true};
        var levels=new Dictionary<int,Level>();
        var metas=new Dictionary<int,LevelMeta>();
        foreach(var name in new[]{"ProductionLevels","v5_2/BalancedV52","v5_2/ScaleV52"})
        {
            var text=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,name+".json"));
            foreach(var l in JsonSerializer.Deserialize<LevelCatalog>(text,opt).levels)levels[l.id]=l;
            foreach(var m in JsonSerializer.Deserialize<CatalogMeta>(text,opt).meta)metas[m.id]=m;
        }
        V5Config.Classifier="v5.0"; Search(513,new[]{513,726,612,738});
        V5Config.Classifier="v5.2";
        var list=new Dictionary<int,int[]>{
            [620]=new[]{620,739,750,749,616,730},[739]=new[]{739,750,620,749,730},[750]=new[]{750,739,620,616,749},
            [606]=new[]{606,723,743},[608]=new[]{608,724,517,744},[609]=new[]{609,605,617,740},
            [611]=new[]{611},[722]=new[]{722,748,736,519},[728]=new[]{728},[729]=new[]{729,615},
            [734]=new[]{734,730,749,616},[735]=new[]{735},[746]=new[]{746,726,612,738}};
        System.Threading.Tasks.Parallel.ForEach(list,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=4},kv=>Search(kv.Key,kv.Value));
        void Search(int id,int[] ids){
          try{
            var m=metas[id];var rng=new Random(id+123);
            var target=Enum.Parse<DifficultyClass>(m.target);var intent=Enum.Parse<V5Intent>(m.intent);
            var seen=new HashSet<string>();
            var sw=System.Diagnostics.Stopwatch.StartNew();
            var candidates=new List<(double score, Level l, int seed)>();
            string why="";
            for(int k=0;k<16000&&sw.Elapsed.TotalSeconds<(target==DifficultyClass.SuperHard?108:48);k++){
                int seed=ids[k<5?0:rng.Next(ids.Length)];
                var l=TimedRivalDesigner.Clone(levels[seed]);
                bool evolve=candidates.Count>0&&rng.Next(10)<7;
                if(evolve){
                    var parent=candidates[rng.Next(Math.Min(candidates.Count,8))];seed=parent.seed;l=TimedRivalDesigner.Clone(parent.l);
                }else{
                    int first=rng.Next(1,3);
                    for(int z=0;z<l.saleWaves.Length;z++)l.saleWaves[z].turn=first+z;
                    if(l.goals.Length>1&&rng.Next(2)==0)l.goals=l.goals.OrderByDescending(g=>g.count).Take(1).ToArray();
                    if(target==DifficultyClass.SuperHard&&l.rivalEvents.Length==1){
                        var next=RuleEngine.CloneEvent(l.rivalEvents[0]);next.triggerTurn=0;next.after=1;next.countdown=1;
                        l.rivalEvents=l.rivalEvents.Append(next).ToArray();
                    }
                }
                var palette=string.Concat(l.board).Distinct().ToArray();
                for(int d=0;d<(evolve?1:2);d++){
                    int op=rng.Next(12);
                    if(op<5){
                        int row=rng.Next(l.rows),col=rng.Next(l.columns);var a=l.board[row].ToCharArray();
                        a[col]=palette[rng.Next(palette.Length)];l.board[row]=new string(a);
                    }else if(op<7){
                        var g=l.goals[rng.Next(l.goals.Length)];g.count=Math.Max(2,g.count+rng.Next(-3,3));
                    }else if(op<10){
                        var wave=l.saleWaves[rng.Next(l.saleWaves.Length)];var drop=wave.drops[rng.Next(wave.drops.Length)];
                        if(op==7){var c=1+rng.Next(l.columns);if(!wave.drops.Any(x=>x.column==c))drop.column=c;}
                        else if(op==8){var a=drop.items.ToCharArray();a[rng.Next(a.Length)]=palette[rng.Next(palette.Length)];drop.items=new string(a);}
                        else if(drop.items.Length>2)drop.items=drop.items.Substring(1);
                    }else if(op==10&&l.rivalEvents.Length>0){
                        var e=l.rivalEvents[rng.Next(l.rivalEvents.Length)];e.countdown=Math.Max(1,e.countdown+rng.Next(-1,2));
                    }else{
                        var w=l.saleWaves[0];w.turn=w.turn==1?2:1;
                        if(l.saleWaves.Length>1)l.saleWaves[1].turn=w.turn+1;
                    }
                }
                l.id=id;
                if(!seen.Add(LevelGenerator.Fingerprint(l))||levels.Values.Any(b=>b.id!=id&&b.board.SequenceEqual(l.board)))continue;
                if(RuleEngine.Matches(string.Concat(l.board).ToCharArray(),l.rows,l.columns).Length>0||!RuleEngine.ValidMoves(l,string.Concat(l.board)).Any())continue;
                try{RuleEngine.Validate(l);}catch(ArgumentException){continue;}
                if(RuleEngine.Start(l).Outcome!=Outcome.Playing)continue;
                var r=LevelEvaluator.Evaluate(l,intent,target,m.display,1300,false);
                if(r.Solver!="solvable"||!r.Complete)continue;
                bool extra=(id==611&&r.Difficulty<12)||(id==735&&r.Difficulty<12)||(id==728&&r.Difficulty<19)||(id==722&&(r.NearLossExposure>=.5||r.Difficulty>64))||(id==729&&r.Difficulty>67)||(id==609&&r.Difficulty<5)||(id==606&&r.NearLossExposure>=.5)||(id==746&&r.Difficulty<48);
                if(r.Pass&&!extra&&r.MinMoves>=2&&r.Quality>=40&&(!l.rivalEvents.Any(RuleEngine.IsAdaptive)||r.RelocationExposure>=.15)){
                    Console.WriteLine("AUDIT "+JsonSerializer.Serialize(new{l.id,k,seed,l.board,l.saleWaves,l.rivalEvents,turns=l.saleWaves.Select(w=>w.turn),goal=l.goals.ToDictionary(g=>g.item,g=>g.count),r.Difficulty,r.Quality,r.Tension,r.Confidence,r.CasualWin,r.ExperiencedWin,r.NearLossExposure,r.NearLossRecoverability,landed=r.Waves.Select(w=>w.LandedMean)},opt));return;
                }
                var score=r.HardFails.Count*3+r.IntentFails.Count*2+Math.Abs(r.Difficulty-SlotSpec.Centre(target))*.05+4*r.PreSaleDeadlockRate+3*r.HiddenTrapRate-r.Quality*.02+(extra?5:0)+(target==DifficultyClass.SuperHard?10*Math.Abs(r.CasualWin-.23):0);
                if(candidates.Count==0||score<candidates[0].score)why=string.Join("|",r.HardFails.Concat(r.IntentFails))+" seed "+seed+" "+r.Difficulty+" "+r.Quality+" "+string.Join("/",l.board);
                candidates.Add((score,l,seed));candidates=candidates.OrderBy(x=>x.score).Take(12).ToList();
            }
            Console.WriteLine("MISSING "+id+" "+seen.Count+" best "+why);
          }catch(Exception e){Console.WriteLine("PROBLEM "+id+" "+e);}
        }
    }
}
