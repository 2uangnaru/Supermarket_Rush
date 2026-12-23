using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Checks
{
    // Default run, 50 levels: 1-30 the first journey, 31-50 its generated continuation (ĐỀ XUẤT 23/12/2026): the opening is the approved one, every later level passes every V5.2 gate
    // with its planned class and intent, the depth windows of its chapter, the progression and product laws hold over the
    // whole line, and the planner that made it also plans later ranges (51+) without special cases.
    public static class JourneyChecks
    {
        public const int Levels=50,Scheduled=30;   // products of 1-30 follow the release schedule, later ones the Item Director
        public static int Run(LevelCatalog journey,CatalogMeta meta,LevelCatalog approved,Action<string> log)
        {
            int n=0;void Check(bool ok,string what){n++;if(!ok)throw new InvalidOperationException("Journey: "+what);}
            string M(Move m)=>m.r1+","+m.c1+">"+m.r2+","+m.c2;
            string classifier=V5Config.Classifier;V5Config.Classifier="v5.2";
            try
            {
                // 1. Catalog wiring: the default resource, every level in order, V5.0 still reachable in its own save slot.
                Check(ProductionCatalog.ResourceFor(CatalogChoice.Production)==ProductionCatalog.Resource&&ProductionCatalog.ResourceFor(CatalogChoice.PreviousV50)==ProductionCatalog.PreviousResource,"catalog resources");
                Check(ProductionCatalog.SlotSuffix(CatalogChoice.PreviousV50,"v5.0-forgiving")!=ProductionCatalog.SlotSuffix(CatalogChoice.Production,"v5.0-forgiving"),"previous default has its own save slot");
                var levels=ProductionCatalog.Order(journey).levels;
                Check(levels.Length==Levels&&meta.meta.Length==Levels,Levels+" levels with meta");
                // A player who had finished the 30-level run continues at 31.
                var kept=new ProgressFlow(levels.Length,Scheduled);Check(!kept.Complete&&kept.ContinueLevel==Scheduled+1&&kept.CanPlay(Scheduled+1)&&!kept.CanPlay(Scheduled+2),"a finished 30-level save continues at level 31");
                for(int k=0;k<3;k++)
                {
                    var a=approved.levels.First(x=>x.id==k+1);var b=levels[k];
                    Check(a.id==b.id&&a.board.SequenceEqual(b.board)&&a.goals.Select(g=>g.item+g.count).SequenceEqual(b.goals.Select(g=>g.item+g.count))&&a.rivalEvents.Length==b.rivalEvents.Length&&
                        a.rivalEvents.Zip(b.rivalEvents,(x,y)=>x.triggerTurn==y.triggerTurn&&x.countdown==y.countdown&&x.zone.Select(z=>z.row*9+z.column).SequenceEqual(y.zone.Select(z=>z.row*9+z.column))).All(x=>x)&&
                        a.expectedSolution.Select(M).SequenceEqual(b.expectedSolution.Select(M))&&!RuleEngine.HasSale(b),"level "+(k+1)+" is the approved level");
                }
                // 2. Every level: gates, recorded class, expected solution, depth window of its chapter.
                var entries=new List<ProgressionEntry>();var line=new List<(Level,int,DifficultyClass)>();var boards=new HashSet<string>();
                for(int k=0;k<levels.Length;k++)
                {
                    var l=levels[k];var m=meta.For(l.id);string at="#"+(k+1)+" L"+l.id+" ";
                    var intent=(V5Intent)Enum.Parse(typeof(V5Intent),m.intent);var target=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),m.target);
                    var r=LevelEvaluator.Evaluate(l,intent,target,k+1,120000,false);
                    Check(m.display==k+1&&r.Complete&&r.Solver=="solvable",at+"solvable, display in order");
                    Check(r.Measured==target&&r.Measured.ToString()==m.measured,at+"measured "+r.Measured+" = planned "+target+" = recorded "+m.measured);
                    if(k>=3)
                    {
                        Check(r.Pass,at+"passes every gate: "+string.Join("; ",r.HardFails.Concat(r.IntentFails)));
                        var ch=Chapter.Of(k+1);int t=(int)target;var c=r.Charge;
                        Check(c.ExpectedMoves>=ch.Moves[t][0]&&c.ExpectedMoves<=ch.Moves[t][1],at+"moves "+c.ExpectedMoves.ToString("0.00")+" inside the chapter window");
                        Check(c.DecisionMoves>=ch.Decision[t]&&(k==3||c.PostSaleMoves>=ch.PostSale[t]),at+"decision and post-sale moves");
                        Check(c.DeadlockRate<=ch.Dead[t],at+"dead boards "+c.DeadlockRate.ToString("0.00"));
                    }
                    var s=RuleEngine.Start(l);foreach(var mv in l.expectedSolution)s=RuleEngine.Play(l,s,mv).State;
                    Check(s.Outcome==Outcome.Win,at+"expected solution wins");
                    Check(boards.Add(LevelGenerator.CanonicalFingerprint(l)),at+"unique puzzle (colours and mirror ignored)");
                    entries.Add(new ProgressionEntry{Display=k+1,Level=l,Report=r,Intent=intent,Target=target,Mechanics=ProgressionV5.Mechanics(l)});line.Add((l,k+1,r.Measured));
                }
                for(int i=3;i<levels.Length;i++)for(int j=3;j<i;j++)
                    Check(JourneyPlanner.BoardOverlap(levels[i],levels[j])<=JourneyPlanner.NearCopy,"#"+(i+1)+" is a variation of #"+(j+1));
                // 3. The line: progression laws, four classes, variety of boards, lists and Rival modes, product laws.
                var pr=ProgressionV5.Evaluate("journey",entries);
                Check(pr.Hard.Count==0,"progression laws: "+string.Join("; ",pr.Hard));
                Check(pr.Mix.Values.All(v=>v>0),"all four difficulty classes");
                Check(pr.MaxSimilarity<=new ProgressionRules().SimilarityLimit,"no near-copy next to another ("+pr.MaxSimilarity.ToString("0.00")+")");
                Check(levels.Select(l=>l.rows+"x"+l.columns).Distinct().Count()>=4&&levels.Select(JourneyPlanner.Kinds).Distinct().Count()>=2&&levels.Select(l=>l.goals.Length).Distinct().Count()>=2,"board, kinds and list variety");
                Check(levels.Any(l=>l.rivalEvents.Any(RuleEngine.IsTimed))&&levels.Any(l=>l.rivalEvents.Length>1)&&levels.Any(l=>l.rivalEvents.Any(RuleEngine.IsAdaptive)),"turn, timer, chained and adaptive Rivals");
                var laws=JourneyItems.Audit(line.Take(Scheduled).ToList(),out var intro);
                Check(laws.Count==0,"product laws: "+string.Join("; ",laws));Check(intro.Count>=4,"new products in the line: "+intro.Count);
                Check(Math.Abs(JourneyPlanner.BoardOverlap(levels[8],levels[11])-JourneyPlanner.BoardOverlap(levels[11],levels[8]))<1e-9,"board overlap is symmetric");
                // 4. The planner: deterministic, lawful, and the same for a later range.
                foreach(var (from,to) in new[]{(4,30),(31,60)})
                {
                    var p=JourneyPlanner.Plan(from,to,1,4000);var q=JourneyPlanner.Plan(from,to,1,4000);
                    Check(p.Select(x=>x.ToString()).SequenceEqual(q.Select(x=>x.ToString())),from+"-"+to+" plan deterministic");
                    Check(p.Count==to-from+1&&p.Select((x,i)=>x.Display==from+i).All(x=>x),from+"-"+to+" plan contiguous");
                    for(int i=0;i<p.Count;i++)
                    {
                        Check(p[i].Introduces==""||p[i].Class<DifficultyClass.Hard,"#"+p[i].Display+" lesson not on a peak");
                        Check(i==0||!(p[i].Class>=DifficultyClass.Hard&&p[i-1].Class>=DifficultyClass.Hard),"#"+p[i].Display+" peaks are never adjacent");
                        Check(p[i].Class<DifficultyClass.SuperHard||(p[i].Rival!=RivalPlan.Turn&&p[i].Rival!=RivalPlan.Timed&&p[i].Rival!=RivalPlan.None),"#"+p[i].Display+" a Super Hard has at least two contests");
                        Check(p[i].Display>10||p[i].Class<DifficultyClass.SuperHard,"no Super Hard in the first ten");
                    }
                    Check(p.Select(x=>x.Class).Distinct().Count()==4,from+"-"+to+" plan uses the four classes");
                }
                // 5. Search determinism of a journey slot, and drafts start full.
                var slot=JourneyPlanner.Recipe(JourneyPlanner.Plan(4,30,1,2000)[0],1);
                var x1=GeneratorV5.Search(slot,new List<Level>(),5,60,1,null,null,4000,60);var x2=GeneratorV5.Search(slot,new List<Level>(),5,60,1,null,null,4000,60);
                Check(x1.Select(c=>LevelGenerator.Fingerprint(c.Level)).SequenceEqual(x2.Select(c=>LevelGenerator.Fingerprint(c.Level))),"journey search deterministic");
                var rng=new GenRng(7);for(int i=0;i<20;i++){var d=GeneratorV5.LayeredStart(slot,rng);if(d!=null)Check(InitialBoard.Audit(d).Pass,"layered start is a full, stable, playable board");}
                log?.Invoke("Journey 1-"+Levels+" PASS: "+n+" checks, classes "+pr.Classes+", new products "+string.Join(" ",intro.Select(i=>i.Key+"#"+i.Value))+", similarity mean "+pr.MeanSimilarity.ToString("0.00"));
            }
            finally{V5Config.Classifier=classifier;}
            return n;
        }
    }
}
