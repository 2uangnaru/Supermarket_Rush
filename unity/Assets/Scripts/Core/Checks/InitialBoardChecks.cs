using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Checks
{
    // INITIAL BOARD MUST BE FULL (ĐÃ DUYỆT 20/12/2026, docs/LEVEL_DESIGN_MINDSET_V5.md): hard gate on every catalog in use
    // (Prototype, Time Rival and FLASH SALE packs, Production V5.0, Balanced V5.2, Scale V5.2) and on the generator.
    // The archived V5.1 candidate catalogs keep their recorded boards and are not checked here.
    public static class InitialBoardChecks
    {
        public static int Run(IEnumerable<(string name,LevelCatalog catalog)> catalogs,Action<string> log)
        {
            int n=0;void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Initial board: "+message);}

            // 1. The audit itself, on hand boards (the evaluator still measures boards with holes: rule tests use them).
            var full=Hand(new[]{"CTMT","TMCM","CTMT","MCTC"});
            var a=InitialBoard.Audit(full);
            Check(a.Pass&&a.Empty==0&&a.SoldOut==0&&a.Matches==0&&a.ValidMoves>0,"a full board without match passes ("+a+")");
            var hole=Hand(new[]{"CT.T","TMCM","CTMT","MCTC"});
            var h=InitialBoard.Audit(hole);
            Check(!h.Pass&&h.Empty==1&&h.SoldOut==1,"a hole without FLASH SALE is SOLD OUT from the start and fails ("+h+")");
            var sale=Hand(new[]{"CT.T","TMCM","CTMT","MCTC"});
            sale.saleWaves=new[]{new SaleWave{turn=1,drops=new[]{new SaleDrop{column=3,items="M"}}}};
            var hs=InitialBoard.Audit(sale);
            Check(!hs.Pass&&hs.Empty==1&&hs.SoldOut==0,"a hole a sale could restock is still an empty cell and fails ("+hs+")");
            var match=Hand(new[]{"CCCT","TMCM","CTMT","MCTC"});
            Check(!InitialBoard.Audit(match).Pass&&InitialBoard.Audit(match).Matches==3,"an initial match fails");
            var stuck=Hand(new[]{"MMCC","TSLE","EMCS","MESL"});
            Check(!InitialBoard.Audit(stuck).Pass&&InitialBoard.Audit(stuck).ValidMoves==0,"a board without a valid move fails");

            // 2. Generator: seeds recorded with holes are filled without a match; mutations never open a hole.
            for(ulong seed=1;seed<=20;seed++)
            {
                var f=InitialBoard.Fill(hole,new GenRng(seed));
                Check(f!=null&&string.Concat(f.board).IndexOf('.')<0&&RuleEngine.Matches(string.Concat(f.board).ToCharArray(),f.rows,f.columns).Length==0,
                    "Fill closes every hole without a match (seed "+seed+")");
            }
            var slot=new SlotSpec{Display=6,Target=DifficultyClass.Normal,Intent=V5Intent.Competition,Rows=0,Cols=0};
            var host=catalogs.SelectMany(c=>c.catalog.levels).First(l=>RuleEngine.HasSale(l)&&InitialBoard.Audit(l).Pass);
            var rng=new GenRng(7);var cur=host;
            for(int k=0;k<400;k++)
            {
                var next=GeneratorV5.Mutate(cur,slot,rng,null);
                Check(string.Concat(next.board).IndexOf('.')<0,"mutation "+k+" never opens a hole (no headroom)");
                if(RuleEngine.Matches(string.Concat(next.board).ToCharArray(),next.rows,next.columns).Length==0)cur=next;
            }

            // 3. Every level of every catalog in use: full, no SOLD OUT, no initial match, a valid move, and the recorded
            // expected solution still wins from that board.
            int levels=0;
            foreach(var (name,catalog) in catalogs)
            {
                Check(catalog!=null&&catalog.levels!=null&&catalog.levels.Length>0,name+" loaded");
                foreach(var l in catalog.levels)
                {
                    var r=InitialBoard.Audit(l);
                    Check(r.Empty==0,name+" L"+l.id+" initialEmptyCells == 0 ("+r+")");
                    Check(r.SoldOut==0,name+" L"+l.id+" initialSoldOutCells == 0 ("+r+")");
                    Check(r.Matches==0,name+" L"+l.id+" initialMatchCount == 0 ("+r+")");
                    Check(r.ValidMoves>0,name+" L"+l.id+" has a valid move ("+r+")");
                    var s=RuleEngine.Start(l);
                    foreach(var m in l.expectedSolution){var t=RuleEngine.Play(l,s,m);Check(t.Valid,name+" L"+l.id+" expected move valid");s=t.State;}
                    Check(s.Outcome==Outcome.Win,name+" L"+l.id+" expected solution wins from the full board");
                    levels++;
                }
            }
            log?.Invoke("Initial board PASS: "+n+" assertions, "+levels+" levels full at start");
            return n;
        }

        static Level Hand(string[] rows)=>new Level{id=9000,name="hand",rows=rows.Length,columns=rows[0].Length,board=rows,
            goals=new[]{new Goal{item="C",count=3}},rivalEvents=Array.Empty<RivalEvent>(),expectedSolution=Array.Empty<Move>()};
    }
}
