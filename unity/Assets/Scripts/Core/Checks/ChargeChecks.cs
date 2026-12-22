using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Checks
{
    // FLASH SALE charge analysis (ĐỀ XUẤT 22/12/2026): the simulator marks a move as charging exactly when the runtime
    // state says so, the strategy and experience figures are consistent, and the charge gates fire and hold on every
    // catalog in use (from Level 4, sale levels).
    public static class ChargeChecks
    {
        public static int Run(IEnumerable<(string name,LevelCatalog catalog,CatalogMeta meta,string classifier)> sets,Action<string> log)
        {
            int n=0,levels=0,edges=0;void Check(bool ok,string what){n++;if(!ok)throw new InvalidOperationException("Charge analysis: "+what);}
            string classifier=V5Config.Classifier;
            try
            {
                foreach(var (name,catalog,meta,cls) in sets)
                {
                    V5Config.Classifier=cls;
                    foreach(var l in catalog.levels)
                    {
                        var m=meta.For(l.id);if(m==null||m.display<4||!RuleEngine.HasSale(l))continue;
                        string id=name+" L"+l.id;levels++;
                        // 1. Edge marks against the RuleEngine state: a move charges iff a wave was pending and the charge
                        //    counter went up by one, or the wave it completed fired (counter reset).
                        var g=ExperienceGraph.Build(l);
                        Check(g.Complete,id+" graph complete");
                        foreach(var node in g.Nodes)foreach(var e in node.Out)
                        {
                            var s=node.S;var t=g.Nodes[e.To].S;edges++;
                            bool pending=RuleEngine.SaleWavesLeft(l,s)>0;
                            bool fired=t.NextSaleWave>s.NextSaleWave&&!e.EarlySale;
                            bool expected=pending&&(t.SaleCharge==s.SaleCharge+1||fired);
                            if(e.Charged!=expected)Check(false,id+" move "+e.Move+" charge mark "+e.Charged+" != runtime "+expected);
                        }
                        // 2. Report consistency and the charge gates.
                        var r=LevelEvaluator.Evaluate(l,(V5Intent)Enum.Parse(typeof(V5Intent),m.intent),(DifficultyClass)Enum.Parse(typeof(DifficultyClass),m.target),m.display,120000,false);
                        var c=r.Charge;
                        Check(c!=null&&c.Waves==l.saleWaves.Length,id+" charge report");
                        foreach(var v in new[]{c.RandomWin,c.ListFirstWin,c.SaleFirstWin,c.RescueWin,c.LookaheadWin,c.CasualWin,c.SaleReach,c.AllWavesReach,c.ChargeMoveShare,
                            c.PureChargeShare,c.IdleShare,c.ChoiceRate,c.ChoiceStakes,c.StarvedExposure,c.DeadlockRate})
                            Check(v>=-1e-9&&v<=1+1e-9,id+" rates in [0,1]");
                        Check(Math.Abs(c.CasualWin-r.CasualWin)<1e-9&&Math.Abs(c.WinWithSale+c.WinWithoutSale-c.CasualWin)<1e-9,id+" win split adds up");
                        Check(c.WinWithoutSale<1e-9,id+" no Casual win without a FLASH SALE wave");
                        Check(c.AllWavesReach<=c.SaleReach+1e-9&&c.MovesToFirstSale>=1,id+" sale reach and timing");
                        Check(c.EstimatedSeconds>=c.ExpectedMoves*ChargeAnalysis.ThinkSeconds-1e-9,id+" time covers think time");
                        double x=ChargeAnalysis.Experience(r);Check(x>=0&&x<=100,id+" experience in [0,100]");
                        var again=ChargeAnalysis.Analyze(l,g,r);
                        Check(again.ChoiceRate==c.ChoiceRate&&again.MinPureCharge==c.MinPureCharge&&again.EstimatedSeconds==c.EstimatedSeconds,id+" deterministic");
                        Check(!r.HardFails.Any(f=>f.StartsWith("charge-")||f.StartsWith("forced-charge")||f.StartsWith("no-list-sale-choice")),
                            id+" passes the charge gates: "+string.Join("; ",r.HardFails));
                        Check(c.MinPureCharge<=V5Config.ForcedChargeMax&&c.StarvedExposure<=V5Config.StarvedMax&&c.PureChargeShare<=V5Config.PureChargeMax&&
                            (m.display<5||c.ChoiceRate>=V5Config.ChoiceFloor),id+" charge thresholds");
                    }
                }
                // 3. The gates really fire (thresholds forced out of reach on one production level, then restored).
                var (pName,pCat,pMeta,pCls)=sets.First();V5Config.Classifier=pCls;
                var lv=pCat.levels.First(x=>{var mm=pMeta.For(x.id);return mm!=null&&mm.display>=5&&RuleEngine.HasSale(x);});var lm=pMeta.For(lv.id);
                V5Report Eval()=>LevelEvaluator.Evaluate(lv,(V5Intent)Enum.Parse(typeof(V5Intent),lm.intent),(DifficultyClass)Enum.Parse(typeof(DifficultyClass),lm.target),lm.display,120000,false);
                double sMax=V5Config.StarvedMax,pMax=V5Config.PureChargeMax,floor=V5Config.ChoiceFloor;int fMax=V5Config.ForcedChargeMax;
                try
                {
                    V5Config.StarvedMax=-1;V5Config.PureChargeMax=-1;V5Config.ChoiceFloor=1.01;V5Config.ForcedChargeMax=-1;
                    var f=Eval().HardFails;
                    foreach(var tag in new[]{"charge-starved","charge-grind","no-list-sale-choice","forced-charge-moves"})Check(f.Any(h=>h.StartsWith(tag)),"gate "+tag+" fires");
                    V5Config.ChargeGates=false;
                    Check(!Eval().HardFails.Any(h=>h.StartsWith("charge-")),"gates off");
                }
                finally{V5Config.StarvedMax=sMax;V5Config.PureChargeMax=pMax;V5Config.ChoiceFloor=floor;V5Config.ForcedChargeMax=fMax;V5Config.ChargeGates=true;}
            }
            finally{V5Config.Classifier=classifier;}
            log("Charge analysis PASS: "+n+" assertions, "+levels+" sale levels, "+edges+" graph moves checked against the runtime charge");
            return n;
        }
    }
}
