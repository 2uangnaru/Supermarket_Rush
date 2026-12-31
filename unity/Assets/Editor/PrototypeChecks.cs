using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using SupermarketRush.Core;
using SupermarketRush.Mobile;
using SupermarketRush.Presentation;

namespace SupermarketRush.EditorTools
{
    public static class PrototypeChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        [MenuItem("Supermarket Rush/Run Core and Layout Checks")]
        public static void Run()
        {
            Require(RuleEngine.Matches("TTTT".ToCharArray(),2,2).Length==4,"Square");
            Require(RuleEngine.Matches("TTTTTTTTT".ToCharArray(),3,3).Length==9,"Overlap union");
            Require(new string(RuleEngine.Gravity("T.C..M..".ToCharArray(),4,2))=="....T.CM","Gravity order");
            int total=0;
            foreach(var l in LevelLoader.Load().levels)
            {
                State s=RuleEngine.Start(l);Require(s.Outcome==Outcome.Playing,"Initial state L"+l.id);
                var invalid=RuleEngine.Play(l,s,new Move(1,1,1,1));
                Require(!invalid.Valid&&ReferenceEquals(invalid.State,s),"Invalid rollback");
                int grabbed=0,misses=0;
                foreach(var move in l.expectedSolution)
                {
                    int before=s.Board.Count(c=>c!='.');
                    var result=RuleEngine.Play(l,s,move);Require(result.Valid,"Replay L"+l.id);
                    grabbed+=result.Frames.Where(f=>f.Kind==FrameKind.Grab).Sum(f=>f.Cells.Length);
                    misses+=result.Frames.Count(f=>f.Kind==FrameKind.Miss);
                    int removed=result.Frames.Where(f=>f.Kind==FrameKind.Match||f.Kind==FrameKind.Grab).Sum(f=>f.Cells.Length);
                    s=result.State;
                    Require(before-s.Board.Count(c=>c!='.')==removed,"Stock conservation");
                    Require(RuleEngine.Matches(s.Board.ToCharArray(),l.rows,l.columns).Length==0,"Stable board");
                    if(l.id==2&&s.Turn==1)Require(RuleEngine.Warnings(l,s).Single().countdown==1,"L2 warning trigger");
                }
                Require(s.Outcome==Outcome.Win,"Replay win L"+l.id);
                if(l.id==2)Require(grabbed==4,"L2 grab takes all four occupied red cells");
                if(l.id==4||l.id==5)Require(misses==1,"Rescue miss L"+l.id);
                var report=Solver.Solve(l);
                var v=l.verification;
                Require(report.Status=="solvable"&&report.States==v.states&&report.MinMoves==v.minMoves&&
                    report.ValidFirstMoves==v.validFirstMoves&&report.WinningTerminalStates==v.winningTerminalStates&&
                    report.WinningStealCounts.SequenceEqual(v.winningStealCounts),"Reference parity L"+l.id);
                total+=report.States;Debug.Log("L"+l.id+" PASS: "+report.States+" states, min "+report.MinMoves);
            }
            double[,] screens={{320,568},{360,592},{360,640},{360,752},{390,763},{390,844},{412,861},{412,915},{1080,1920},{1080,2400},{768,980},{768,1024},{834,1150},{342,744}};
            int checks=0,hudChecks=0;
            for(int i=0;i<screens.GetLength(0);i++)for(int r=4;r<=8;r++)for(int c=4;c<=8;c++)
            {
                var w=screens[i,0];var h=screens[i,1];var g=MobileGeometry.Fit(w,h,r,c);
                Require(g.Cell>0&&g.Board.X>=0&&g.Board.X+g.Board.W<=w+1e-6&&
                    g.Board.Y>=g.Footer.Y+g.Footer.H-1e-6&&g.Board.Y+g.Board.H<=g.Header.Y+1e-6,"Layout bounds");
                Require(Math.Abs((g.Board.W-(c-1)*g.Gap)/c-(g.Board.H-(r-1)*g.Gap)/r)<1e-6,"Square cells");
                checks++;

                // HUD rendered-sprite regression checks (parity with UnitChecks.CheckHudLayout)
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
                double centerAxis=g.Header.X+g.Header.W*0.5;

                Require(saleR.X+saleR.W<=g.Header.X+g.Header.W+1e-4,"FLASH SALE stays inside the header");
                Require(boostR.Y>=g.Footer.Y-1e-4&&setR.Y>=g.Footer.Y-1e-4,"Booster Cluster and Footer Settings stay above the bottom safe edge");
                Require(setR.X+setR.W<=g.Footer.X+g.Footer.W+1e-4,"Footer Settings stays inside the right safe edge");
                Require(shopR.X>=g.Header.X-1e-4&&shopR.X+shopR.W<=g.Header.X+g.Header.W+1e-4,"Wide Shopping List within header");
                Require(Math.Abs((shopCenteredR.X+shopCenteredR.W*0.5)-centerAxis)<1e-4,"Centered Shopping List (L1-3) centered");
                Require(Math.Abs((shelfStage.X+shelfStage.W*0.5)-centerAxis)<1e-4,"Footer Dual-Counter Stage centered");
                Require(!GameplayHudLayout.Overlaps(shopInk,saleInk,0.0),"Shopping List must not overlap FLASH SALE");
                Require(!GameplayHudLayout.Overlaps(boostR,setR,0.0),"Footer Settings must not overlap Boosters");
                Require(Math.Abs((boostR.Y+boostR.H*0.5)-(setR.Y+setR.H*0.5))<1e-4,"Footer Settings level with Boosters");
                Require(!GameplayHudLayout.Overlaps(shopInk,vsR,0.0),"Shopping List must not overlap VS");
                Require(!GameplayHudLayout.Overlaps(tutR,cdR,0.0),"Tutorial must not overlap Rival Countdown");
                Require(cdInk.Y>=g.Board.Y+g.Board.H-1e-4,"Rival Countdown must not overlap Board");
                Require(boostR.Y+boostR.H<=g.Board.Y+1e-4&&setR.Y+setR.H<=g.Board.Y+1e-4,"Booster Cluster and Footer Settings must not overlap Board");
                foreach(LevelDifficultyClass d in Enum.GetValues(typeof(LevelDifficultyClass)))
                {
                    var bR=GameplayHudLayout.FitAspect(GameplayHudLayout.ResolveAnchor(g.Header,GameplayHudLayout.LevelBadgeBox(d)),GameplayHudLayout.LevelBadgeAspect(d));
                    var bInk=GameplayHudLayout.InkBounds(bR,GameplayHudLayout.BadgeInkWidth,GameplayHudLayout.BadgeInkHeight);
                    Require(Math.Abs((bR.X+bR.W*0.5)-centerAxis)<1e-4,"Level Badge centered "+d);
                    Require(bR.Y+bR.H<=h+1e-4,"Level Badge inside Safe Area "+d);
                    Require(!GameplayHudLayout.Overlaps(bInk,shopInk,0.0)&&
                        !GameplayHudLayout.Overlaps(bInk,GameplayHudLayout.InkBounds(shopCenteredR,0.925,0.879),0.0),
                        "Level Badge must not overlap Shopping List in either position "+d);
                }
                hudChecks++;
            }
            Debug.Log("ALL PASS: "+total+" core states; "+checks+" board layout cases; "+hudChecks+" HUD rendered-bounds checks. Device QA still required.");
        }
    }
}
