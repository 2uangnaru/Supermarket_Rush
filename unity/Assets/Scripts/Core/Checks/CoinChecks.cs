using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Analytics;
using SupermarketRush.Core;

namespace SupermarketRush.Checks
{
    // Campaign coins (29/12/2026): the approved numbers, a wallet that can neither go below zero nor pay twice,
    // and a revive that is only offered when it is worth its price.
    public static class CoinChecks
    {
        public static int Run(LevelCatalog journey,Action<string> log)
        {
            int n=0;void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Coins: "+message);}
            var levels=journey.levels;

            // The numbers of docs/COIN_ECONOMY.md.
            Check(CoinRules.Start==150&&CoinRules.RevivePrice==150,"a new player owns exactly one revive");
            Check(new[]{Booster.Undo,Booster.Shuffle,Booster.Hammer}.Select(CoinRules.Price).SequenceEqual(new[]{60,100,100}),"booster prices 60, 100, 100");
            foreach(var (name,coins) in new[]{("Easy",10),("Normal",15),("Hard",30),("SuperHard",50),("Super Hard",50),(" easy ",10),(null,15)})
                Check(CoinRules.Reward(new Level{difficultyClass=name})==coins,"a first clear of "+(name??"a level without a class")+" pays "+coins);
            Check(levels.Sum(CoinRules.Reward)==935&&levels.All(l=>!string.IsNullOrEmpty(l.difficultyClass)),"the 50 levels pay 935 coins and each has a class");
            for(int number=1;number<=levels.Length;number++)for(int streak=0;streak<=5;streak++)
            {
                var win=CoinRules.Win(levels[number-1],number,streak);
                Check(win.Base==CoinRules.Reward(levels[number-1])&&win.Streak==(streak>=3?5:0)&&win.Total==win.Base+win.Streak&&win.AdOffered==number>=5,"payout of Level "+number+" at streak "+streak);
            }

            // Wallet: starts with 150 only when there is none, saves every change, never goes below zero.
            var saves=new List<int>();var wallet=new CoinWallet(null,saves.Add);
            Check(wallet.Balance==150&&new CoinWallet(0).Balance==0&&new CoinWallet(-7).Balance==0&&new CoinWallet(42).Balance==42,"starting balance");
            Check(!wallet.Pay(151)&&!wallet.Pay(-5)&&wallet.Balance==150&&saves.Count==0,"a price out of reach takes nothing");
            Check(wallet.CanPay(150)&&wallet.Pay(150)&&wallet.Balance==0&&saves.SequenceEqual(new[]{0})&&!wallet.CanPay(1),"paying is saved at once");
            // One win: credited once, doubled at most once and only after the base coins are safe.
            var hard=CoinRules.Win(new Level{difficultyClass="Hard"},9,3);
            Check(!wallet.Double(hard)&&wallet.Balance==0&&hard.Paid==0,"nothing to double before the win is paid");
            Check(wallet.Credit(hard)&&wallet.Balance==35&&hard.Paid==35&&!wallet.Credit(hard)&&wallet.Balance==35,"a win is paid once");
            Check(hard.CanDouble&&wallet.Double(hard)&&wallet.Balance==70&&hard.Paid==70&&!hard.CanDouble&&!wallet.Double(hard)&&wallet.Balance==70,"the ad doubles everything of that win, streak included, once");
            var early=CoinRules.Win(new Level{difficultyClass="Easy"},4,4);wallet.Credit(early);
            Check(!early.CanDouble&&!wallet.Double(early)&&wallet.Balance==85,"no ad before Level 5");
            Check(!wallet.Credit(null)&&!wallet.Double(null)&&saves.Last()==wallet.Balance,"no win, no coins");

            // Revive on losing attempts of every level.
            int losses=0,offered=0,startOnly=0,undoSaves=0;
            Check(!Revive.Find(levels[0],Array.Empty<Revive.Point>()).Available&&!Revive.Find(levels[0],Array.Empty<Revive.Point>()).UndoSaves,"nothing to go back to");
            for(int i=0;i<levels.Length;i++)
            {
                var level=levels[i];string at=" on Level "+(i+1);
                for(int seed=0,kept=0;seed<60&&kept<4;seed++)
                {
                    var random=new Random(100*i+seed);var history=new List<Revive.Point>();var s=RuleEngine.Start(level);
                    while(s.Outcome==Outcome.Playing){history.Insert(0,new Revive.Point{State=s});var moves=RuleEngine.ValidMoves(level,s.Board);s=RuleEngine.Play(level,s,moves[random.Next(moves.Count)]).State;}
                    if(s.Outcome!=Outcome.Lose)continue;
                    kept++;losses++;
                    var offer=Revive.Find(level,history);string status(int k)=>Solver.Solve(level,history[k].State,Revive.Budget).Status;
                    int last=Enumerable.Range(0,history.Count).First(k=>status(k)!="unsolvable");
                    Check(status(last)=="solvable","the last winnable board is known"+at);
                    Check(offer.UndoSaves==(last==0),"Undo is offered exactly when one step back can still be won"+at);
                    if(offer.UndoSaves)undoSaves++;
                    Check(offer.Available==(last<history.Count-1),"a revive is never sold for the start of the level"+at);
                    if(!offer.Available){startOnly++;continue;}
                    offered++;
                    Check(offer.Index==last,"a revive returns to the latest winnable board"+at);
                    var after=RuleEngine.Play(level,history[last].State,offer.Move);
                    Check(after.Valid&&after.State.Outcome!=Outcome.Lose&&(after.State.Outcome==Outcome.Win||Solver.Solve(level,after.State,Revive.Budget).Status=="solvable"),"the pointed move keeps the win"+at);
                    // The Rival's own grabs on an expired clock are no place to return to.
                    var grabs=new List<Revive.Point>(history);grabs.Insert(0,new Revive.Point{State=history[0].State,IdleGrab=true});
                    var skipping=Revive.Find(level,grabs);
                    Check(Revive.UndoIndex(grabs)==1&&skipping.Index==offer.Index+1&&skipping.UndoSaves==offer.UndoSaves,"idle grabs are skipped"+at);
                }
            }
            Check(losses>=120&&offered>=60&&startOnly>0&&undoSaves>0&&undoSaves<losses,"revive was really exercised: "+losses+"/"+offered+"/"+startOnly+"/"+undoSaves);

            // Tracking: coins and the revive are real events of the same attempt.
            {
                var level=levels[5];var events=new List<PlaytestEvent>();var tracker=new PlaytestTracker("coin",events.Add,()=>0);
                State s=RuleEngine.Start(level),start=s;tracker.Begin(level,s);
                var random=new Random(1);var line=new List<TurnResult>();
                for(int seed=0;line.Count==0||line.Last().State.Outcome!=Outcome.Lose;seed++)
                {
                    line.Clear();random=new Random(seed);
                    for(s=start;s.Outcome==Outcome.Playing;s=line.Last().State){var moves=RuleEngine.ValidMoves(level,s.Board);line.Add(RuleEngine.Play(level,s,moves[random.Next(moves.Count)]));}
                }
                tracker.Revived(start,1);Check(events.All(e=>e.name!="revive"),"no revive without a loss");
                foreach(var play in line)tracker.Commit(play,0);
                Check(events.Last().name=="level_end","the tracked line loses");
                tracker.Coins(-150,"revive",0);tracker.Revived(start,line.Count);
                Check(events.Any(e=>e.name=="coin_spend"&&e.quantity==150&&e.source=="revive"&&e.balance==0)&&events.Any(e=>e.name=="revive"&&e.quantity==line.Count&&!e.debug),"a revive and its price are tracked");
                tracker.Commit(RuleEngine.Play(level,start,RuleEngine.ValidMoves(level,start.Board)[0]),0);
                Check(events.Last(e=>e.name=="swap_valid").turn==1&&events.Last(e=>e.name=="swap_valid").attempt==1,"the same attempt goes on");
                tracker.Coins(20,"win",20);Check(events.Any(e=>e.name=="coin_earn"&&e.quantity==20&&e.source=="win"&&e.balance==20),"earned coins are tracked");
            }
            log?.Invoke("Coin checks passed: "+n+" ("+losses+" losses, "+offered+" with a revive on offer, "+startOnly+" that only the start could win).");
            return n;
        }
    }
}
