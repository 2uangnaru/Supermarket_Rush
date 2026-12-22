using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Reproducible level generator (ported from the R&D sandbox harness/gen/Gen.cs). Every random choice comes from
    // GenRng(seed); budgets count candidate evaluations, never wall-clock time, so the same request gives the same
    // levels on any machine. Output is a DRAFT for a GD: verified by the solver, never auto-shipped.
    public sealed class GenRng
    {
        ulong s;
        public GenRng(ulong seed){ulong z=seed+0x632BE59BD9B4E019UL;z=(z^(z>>30))*0xBF58476D1CE4E5B9UL;z=(z^(z>>27))*0x94D049BB133111EBUL;s=z^(z>>31);}
        public ulong Next(){ulong z=(s+=0x9E3779B97F4A7C15UL);z=(z^(z>>30))*0xBF58476D1CE4E5B9UL;z=(z^(z>>27))*0x94D049BB133111EBUL;return z^(z>>31);}
        public int Int(int n)=>(int)(Next()%(ulong)n);
        public static ulong Mix(ulong seed,string salt){ulong h=seed*7919UL;foreach(char c in salt)h=h*131UL+c;return h;}
    }

    // Rescue the level is built around. FlashSale: a triggered threat that appears mid-level (see TimedLevelGenerator).
    public enum RescueIntent { Direct, Swap, Cascade, Gravity, Critical, Sacrifice, Relax, FlashSale }

    public sealed class GenSpec
    {
        public RescueIntent Intent; public int Rows=5,Cols=5,Colors=4; public bool Event=true;
        public int ZoneH=2,ZoneW=2,Cap=1,Countdown=2,Trigger=0,Surplus=0;
        public int MinMoves=2,MaxMoves=6; public double MinOpening=0.4,MaxOpening=1.0;
        public int StateBudget=20000; public int MaxDemand=8;
        // True-timer drafts: the grab must cost the surplus, not the level, so "no threat in turn mode" is allowed;
        // the timed designer then checks that losing the race still matters (TimeoutCost).
        public bool RecoverableThreat;
        public int ActivateCount=3; // FlashSale: items of the second order that start the sale
        public static GenSpec For(RescueIntent intent)
        {
            switch(intent)
            {
                case RescueIntent.Gravity:return new GenSpec{Intent=intent,Cap=2,MinMoves=3,MaxMoves=6,MinOpening=0.4};
                case RescueIntent.Direct:return new GenSpec{Intent=intent,Cap=1,MinMoves=1,MaxMoves=5,MinOpening=0.5};
                case RescueIntent.Swap:return new GenSpec{Intent=intent,Cap=1,MinMoves=2,MaxMoves=6,MinOpening=0.4};
                case RescueIntent.Cascade:return new GenSpec{Intent=intent,Cap=1,MinMoves=2,MaxMoves=6,MinOpening=0.4};
                case RescueIntent.Critical:return new GenSpec{Intent=intent,Rows=6,Cols=6,ZoneW=3,Cap=2,MinMoves=4,MaxMoves=8,MinOpening=0.5,StateBudget=40000,MaxDemand=7};
                case RescueIntent.Sacrifice:return new GenSpec{Intent=intent,Cap=1,Surplus=1,MinMoves=2,MaxMoves=6,MinOpening=0.6};
                case RescueIntent.Relax:return new GenSpec{Intent=intent,Event=false,MinMoves=2,MaxMoves=4,MinOpening=0.8};
                case RescueIntent.FlashSale:return new GenSpec{Intent=intent,Rows=6,Cols=5,Cap=1,Surplus=1,MinMoves=3,MaxMoves=8,StateBudget=60000,MaxDemand=7};
                default:throw new ArgumentException(intent.ToString());
            }
        }
    }

    public sealed class GenReport
    {
        public string Status="rejected"; public List<string> Fails=new List<string>(); public double Penalty;
        public Dictionary<string,double> M=new Dictionary<string,double>();
    }

    public static class GenBoard
    {
        public const string Pal=RuleEngine.Items; // generator palettes take a prefix; Fresh Market pools use ItemCatalog
        public static bool LocalMatch(char[] b,int R,int C,int i)
        {
            int r=i/C,c=i%C;char v=b[i];if(v=='.'||v=='?')return false;
            bool Eq(int rr,int cc)=>rr>=0&&rr<R&&cc>=0&&cc<C&&b[rr*C+cc]==v;
            for(int s=-2;s<=0;s++){if(Eq(r,c+s)&&Eq(r,c+s+1)&&Eq(r,c+s+2))return true;if(Eq(r+s,c)&&Eq(r+s+1,c)&&Eq(r+s+2,c))return true;}
            for(int dr=-1;dr<=0;dr++)for(int dc=-1;dc<=0;dc++)if(Eq(r+dr,c+dc)&&Eq(r+dr,c+dc+1)&&Eq(r+dr+1,c+dc)&&Eq(r+dr+1,c+dc+1))return true;
            return false;
        }
        // Fill '?' cells with palette colours avoiding initial matches. Returns null on failure.
        public static char[] Fill(char[] b,int R,int C,string pal,GenRng rng)
        {
            for(int attempt=0;attempt<50;attempt++)
            {
                var x=(char[])b.Clone();bool ok=true;
                for(int i=0;i<x.Length&&ok;i++)
                {
                    if(x[i]!='?')continue;
                    var opts=pal.OrderBy(_=>rng.Next()).ToList();ok=false;
                    foreach(var ch in opts){x[i]=ch;if(!LocalMatch(x,R,C,i)){ok=true;break;}}
                    if(!ok)x[i]='?';
                }
                if(ok&&RuleEngine.Matches(x,R,C).Length==0)return x;
            }
            return null;
        }
        public static string[] Rows(char[] b,int R,int C)=>Enumerable.Range(0,R).Select(r=>new string(b,r*C,C)).ToArray();
        public static char[] Read(Level l)=>string.Concat(l.board).ToCharArray();
    }

    public static class GenEvaluator
    {
        static double P(bool fail,double w,GenReport rep,string reason){if(fail){rep.Fails.Add(reason);return w;}return 0;}

        // Turn-mode quality gates of the sandbox generator (provisional design hypotheses).
        public static GenReport Evaluate(Level l,GenSpec spec)
        {
            var rep=new GenReport();
            try{RuleEngine.Validate(l);}catch(Exception e){rep.Fails.Add("invalid:"+e.Message);rep.Penalty=1e6;return rep;}
            var g=RescueGraph.Build(l,spec.StateBudget,spec.Event);
            var root=g.Root;var M=rep.M;
            M["states"]=g.Nodes.Count;
            if(!g.Complete){rep.Status="unknown";rep.Fails.Add("search-incomplete");rep.Penalty=1e5;return rep;}
            if(root.S.Outcome!=Outcome.Playing){rep.Fails.Add("terminal-start");rep.Penalty=1e5;return rep;}
            int deg=root.Out.Count;
            M["firstMoves"]=deg;M["opening"]=deg==0?0:root.WinSucc/(double)deg;
            M["minMoves"]=root.Val==GraphValue.Win?root.DistWin:-1;
            var playing=g.Nodes.Where(n=>n.S.Outcome==Outcome.Playing).ToList();
            var winnable=playing.Where(n=>n.Val==GraphValue.Win).ToList();
            int vis=0,sil=0;foreach(var n in winnable)foreach(var e in n.Out){var c=g.Nodes[e.To];if(c.Val==GraphValue.Lose){if(c.S.Outcome==Outcome.Lose)vis++;else sil++;}}
            M["silentFatalShare"]=vis+sil==0?0:sil/(double)(vis+sil);
            if(root.Val!=GraphValue.Win){rep.Fails.Add("unsolvable");rep.Penalty=5e4+1000*(1-M["opening"]);return rep;}
            int maxWaves=0;foreach(var e in root.Out){var tr=RuleEngine.Play(l,root.S,e.Move);maxWaves=Math.Max(maxWaves,tr.Frames.Count(f=>f.Kind==FrameKind.Match&&f.Source=="player"));}
            M["maxFirstWaves"]=maxWaves;
            double pen=0;
            pen+=P(root.DistWin<spec.MinMoves,300,rep,"minMoves<"+spec.MinMoves);
            pen+=P(root.DistWin>spec.MaxMoves,300,rep,"minMoves>"+spec.MaxMoves);
            pen+=P(M["opening"]<spec.MinOpening,400*(spec.MinOpening-M["opening"])+50,rep,"opening<"+spec.MinOpening);
            pen+=P(M["opening"]>spec.MaxOpening,400*(M["opening"]-spec.MaxOpening)+50,rep,"opening>"+spec.MaxOpening);
            if(spec.Event)
            {
                char t=g.Ev.target[0];int need=root.S.Remaining.TryGetValue(t,out int q)?q:0;int stock=root.S.Board.Count(c=>c==t);int exp=g.InZone(root.S.Board);
                M["exposure"]=exp;M["surplus"]=stock-need;M["threat"]=exp-(stock-need);
                var combos=g.WinningFlagCombos();double total=combos.Values.Sum();
                double Share(Func<int,int,bool> f)=>total==0?0:combos.Where(kv=>f(kv.Key.mask,kv.Key.stolen)).Sum(kv=>kv.Value)/total;
                M["shareGC"]=Share((m,s)=>(m&12)!=0);M["shareS"]=Share((m,s)=>(m&2)!=0&&(m&1)==0);M["shareC"]=Share((m,s)=>(m&8)!=0);M["shareD"]=Share((m,s)=>(m&1)!=0);
                M["shareStolen"]=Share((m,s)=>s>0);
                M["firstCollectT"]=root.Out.Count(e=>g.Nodes[e.To].S.Remaining.TryGetValue(t,out int r)&&r<need);
                M["winBeforeDue"]=g.Nodes.Count(n=>n.S.Outcome==Outcome.Win&&n.S.Turn<g.Due);
                var ok=new bool[g.Nodes.Count];
                for(int k=g.Nodes.Count-1;k>=0;k--){var n=g.Nodes[k];if(n.S.Outcome==Outcome.Win){ok[k]=true;continue;}if(n.Val!=GraphValue.Win)continue;if(n.S.Turn>=g.Due){ok[k]=true;continue;}ok[k]=g.Deficit(n.S)==0&&n.Out.Any(e=>ok[e.To]);}
                int sustained=int.MaxValue;for(int k=0;k<g.Nodes.Count;k++)if(ok[k])sustained=Math.Min(sustained,g.Nodes[k].S.Turn);
                M["sustainedSafeTurn"]=sustained==int.MaxValue?-1:sustained;
                if(spec.Intent==RescueIntent.FlashSale)
                {
                    // The sale must start during normal play: rarely on the first move, always before the win.
                    int early=root.Out.Count(e=>{var st=g.Nodes[e.To].S.TimedStatus;return st!=null&&st[0]!=RivalStatus.Pending;});
                    M["firstMoveActivates"]=deg==0?0:early/(double)deg;
                    pen+=P(exp<1,300,rep,"exposure<1");
                    pen+=P(M["firstMoveActivates"]>0.25,400*(M["firstMoveActivates"]-0.25)+30,rep,"sale-starts-on-move-1");
                }
                else if(spec.RecoverableThreat)pen+=P(exp<1,300,rep,"exposure<1");
                else pen+=P(M["threat"]<=0&&spec.Intent!=RescueIntent.Sacrifice,500,rep,"no-threat");
                switch(spec.Intent)
                {
                    case RescueIntent.Gravity:
                        pen+=P(M["firstCollectT"]>0,100*M["firstCollectT"],rep,"first-move-collects-target");
                        pen+=P(M["shareGC"]<1,600*(1-M["shareGC"])+50,rep,"gravity-not-necessary");
                        pen+=P(M["winBeforeDue"]>0,100,rep,"win-before-due");
                        break;
                    case RescueIntent.Critical:
                        pen+=P(M["surplus"]!=0,300,rep,"not-exact-stock");
                        pen+=P(exp<2,300,rep,"exposure<2");
                        pen+=P(M["sustainedSafeTurn"]<g.Due,300,rep,"one-move-rescue-exists");
                        pen+=P(M["shareGC"]<1,600*(1-M["shareGC"])+50,rep,"gravity-not-necessary");
                        pen+=P(M["firstCollectT"]>0,100*M["firstCollectT"],rep,"first-move-collects-target");
                        break;
                    case RescueIntent.Direct:pen+=P(M["shareD"]<0.5,400*(0.5-M["shareD"])+50,rep,"direct-share<0.5");break;
                    case RescueIntent.Swap:pen+=P(M["shareS"]<0.3,600*(0.3-M["shareS"])+50,rep,"swap-share<0.3");break;
                    case RescueIntent.Cascade:pen+=P(M["shareC"]<0.3,600*(0.3-M["shareC"])+50,rep,"cascade-share<0.3");break;
                    case RescueIntent.Sacrifice:
                        pen+=P(exp<1,300,rep,"exposure<1");
                        pen+=P(M["shareStolen"]<0.15||M["shareStolen"]>0.85,300*Math.Abs(M["shareStolen"]-0.5)+30,rep,"no-real-tradeoff");
                        break;
                }
            }
            else pen+=P(maxWaves<2,200,rep,"no-cascade-opening");
            pen+=P(M["silentFatalShare"]>0.6,200*(M["silentFatalShare"]-0.6)+20,rep,"silent-fatal>0.6");
            rep.Penalty=pen;rep.Status=rep.Fails.Count==0?"accepted":"rejected";
            return rep;
        }
    }

    public static class GenBuilder
    {
        // Build a Level from a filled board + spec, choosing goal demand from the target stock and the surplus.
        public static Level Make(char[] b,GenSpec s,char target,int zr,int zc,GenRng rng,char activator='.')
        {
            string pal=GenBoard.Pal.Substring(0,s.Colors);
            bool InZone(int i){int r=i/s.Cols+1,c=i%s.Cols+1;return s.Event&&r>=zr&&r<zr+s.ZoneH&&c>=zc&&c<zc+s.ZoneW;}
            // Trim target stock outside the zone so that demand = stock - surplus fits MaxDemand.
            for(int guard=0;guard<40&&b.Count(c=>c==target)-s.Surplus>s.MaxDemand;guard++)
            {
                var cells=Enumerable.Range(0,b.Length).Where(i=>b[i]==target&&!InZone(i)).ToList();if(cells.Count==0)break;
                int i0=cells[rng.Int(cells.Count)];
                foreach(var ch in pal.Where(ch=>ch!=target).OrderBy(_=>rng.Next())){b[i0]=ch;if(!GenBoard.LocalMatch(b,s.Rows,s.Cols,i0))break;b[i0]=target;}
            }
            if(RuleEngine.Matches(b,s.Rows,s.Cols).Length>0)return null;
            var l=new Level{id=900,name=s.Intent+" draft",designIntent="GENERATED-DRAFT "+s.Intent,rows=s.Rows,columns=s.Cols,board=GenBoard.Rows(b,s.Rows,s.Cols),
                expectedSolution=Array.Empty<Move>(),rivalEvents=Array.Empty<RivalEvent>()};
            int stock=b.Count(c=>c==target);
            int demand=Math.Max(1,Math.Min(s.MaxDemand,stock-s.Surplus));
            var goals=new List<Goal>{new Goal{item=target.ToString(),count=demand}};
            if(s.Intent==RescueIntent.Relax)
            {
                var other=b.Where(c=>c!=target&&c!='.').GroupBy(c=>c).OrderByDescending(gr=>gr.Count()).ThenBy(gr=>gr.Key).First();
                goals.Add(new Goal{item=other.Key.ToString(),count=Math.Min(other.Count(),3+stock%3)});
            }
            if(s.Intent==RescueIntent.FlashSale)
            {
                // Second order: collecting ActivateCount of it starts the flash sale mid-level.
                int xs=b.Count(c=>c==activator);if(activator=='.'||xs<s.ActivateCount)return null;
                goals.Add(new Goal{item=activator.ToString(),count=Math.Min(xs,s.ActivateCount+3)});
            }
            l.goals=goals.ToArray();
            if(s.Event)
            {
                var zone=new List<Cell>();for(int r=0;r<s.ZoneH;r++)for(int c=0;c<s.ZoneW;c++)zone.Add(new Cell{row=zr+r,column=zc+c});
                var e=new RivalEvent{triggerTurn=s.Trigger,countdown=s.Countdown,capacity=s.Cap,target=target.ToString(),zone=zone.ToArray()};
                if(s.Intent==RescueIntent.FlashSale)
                {
                    // Turn-mode proxy for the search: worst case timing (timer always expired) with a 2-move floor.
                    e.mode=RivalMode.Triggered;e.timerSeconds=10;e.expiry=RivalMode.NextMove;e.activateItem=activator.ToString();e.activateCount=s.ActivateCount;
                }
                l.rivalEvents=new[]{e};
            }
            return l;
        }
    }

    // Intent motif (reverse-designed rescue) + constrained random fill.
    public static class MotifMethod
    {
        public static Level Propose(GenSpec s,GenRng rng)
        {
            string pal=GenBoard.Pal.Substring(0,s.Colors);
            int R=s.Rows,C=s.Cols;var b=Enumerable.Repeat('?',R*C).ToArray();
            char t=pal[rng.Int(pal.Length)];
            string others=new string(pal.Where(c=>c!=t).ToArray());
            int zr=1,zc=1+rng.Int(C-s.ZoneW+1);
            if(s.Intent==RescueIntent.FlashSale)zr=R-s.ZoneH+1; // bottom zone: gravity cannot rescue it for free
            int zb=zr+s.ZoneH-1;
            void Set(int r,int c,char v){if(r>=1&&r<=R&&c>=1&&c<=C)b[(r-1)*C+c-1]=v;}
            char X=others[rng.Int(others.Length)];
            switch(s.Intent)
            {
                case RescueIntent.Gravity:
                case RescueIntent.Critical:
                {
                    int n=Math.Min(s.Cap,s.ZoneW);
                    var cols=Enumerable.Range(zc,s.ZoneW).OrderBy(_=>rng.Next()).Take(n).ToList();
                    foreach(var c in cols)Set(zb,c,t);
                    if(s.Intent==RescueIntent.Critical&&cols.Count>=2)
                    {
                        char Y=others.Where(ch=>ch!=X).ElementAt(rng.Int(others.Length-1));
                        Set(zb+1,cols[0],X);Set(zb+2,cols[0],X);Set(zb+3,cols[0]+(cols[0]>1?-1:1),X);
                        Set(zb+1,cols[1],Y);Set(zb+1,cols[1]+(cols[1]<C?1:-1),Y);Set(zb+2,cols[1]+(cols[1]<C-1?2:-2),Y);
                    }
                    else
                    {
                        int left=Math.Max(1,Math.Min(cols.Min(),C-2));
                        Set(zb+1,left,X);Set(zb+1,left+1,X);Set(zb+2,left+2,X);
                    }
                    break;
                }
                case RescueIntent.Direct:
                case RescueIntent.Sacrifice:
                {
                    int c=zc+rng.Int(s.ZoneW);Set(zb,c,t);
                    Set(zb+1,c,t);int side=c<C?c+1:c-1;Set(zb+2,side,t);Set(zb+2,c,X);
                    break;
                }
                case RescueIntent.Swap:
                {
                    int c=zc+rng.Int(s.ZoneW);Set(zb,c,t);Set(zb+1,c,X);
                    if(c+2<=C){Set(zb,c+1,X);Set(zb,c+2,X);}else{Set(zb,c-1,X);Set(zb,c-2,X);}
                    break;
                }
                case RescueIntent.FlashSale:
                {
                    // Target items wait in the bottom zone (only a direct match or a swap saves them, so rescues stay rare);
                    // the second order X sits higher as a near-match: collected during normal play, it starts the sale mid-level.
                    int n=Math.Min(s.Cap+rng.Int(2),s.ZoneW);
                    foreach(var c in Enumerable.Range(zc,s.ZoneW).OrderBy(_=>rng.Next()).Take(n))Set(zb,c,t);
                    int xr=2+rng.Int(2),xc=1+rng.Int(C-2);
                    Set(xr,xc,X);Set(xr,xc+1,X);Set(xr-1,xc+2,X);
                    var fs=GenBoard.Fill(b,R,C,pal,rng);if(fs==null)return null;
                    return GenBuilder.Make(fs,s,t,zr,zc,rng,X);
                }
                case RescueIntent.Cascade:
                {
                    int c=zc+rng.Int(s.ZoneW);Set(zb,c,t);
                    char Y=others.Where(ch=>ch!=X).ElementAt(rng.Int(others.Length-1));
                    int d=c+1<=C&&c+2<=C?1:-1;
                    Set(zb+1,c+d,Y);Set(zb+1,c+2*d,Y);Set(zb+2,c,Y);
                    Set(zb+1,c,X);Set(zb+3,c,X);Set(zb+4>R?R:zb+4,c+(-d),X);
                    break;
                }
            }
            var filled=GenBoard.Fill(b,R,C,pal,rng);if(filled==null)return null;
            return GenBuilder.Make(filled,s,t,zr,zc,rng);
        }

        // Local search step: recolour, swap or shift cells, occasionally move the zone by one column.
        public static Level Mutate(Level l,GenSpec s,GenRng rng)
        {
            string pal=GenBoard.Pal.Substring(0,s.Colors);
            var b=GenBoard.Read(l);int n=b.Length;
            for(int tries=0;tries<30;tries++)
            {
                var x=(char[])b.Clone();
                int op=rng.Int(3);
                if(op==0){int i=rng.Int(n);x[i]=pal[rng.Int(pal.Length)];}
                else if(op==1){int i=rng.Int(n),j=rng.Int(n);var t=x[i];x[i]=x[j];x[j]=t;}
                else{int i=rng.Int(n);int j=i%s.Cols<s.Cols-1?i+1:i-1;var t=x[i];x[i]=x[j];x[j]=t;}
                if(RuleEngine.Matches(x,s.Rows,s.Cols).Length>0)continue;
                var ev=l.rivalEvents.FirstOrDefault();char target=ev!=null?ev.target[0]:l.goals[0].item[0];
                int zr=ev?.zone.Min(z=>z.row)??1,zc=ev?.zone.Min(z=>z.column)??1;
                if(ev!=null&&rng.Int(8)==0)zc=Math.Max(1,Math.Min(s.Cols-s.ZoneW+1,zc+(rng.Int(2)==0?-1:1)));
                char act=ev!=null&&!string.IsNullOrEmpty(ev.activateItem)?ev.activateItem[0]:'.';
                return GenBuilder.Make(x,s,target,zr,zc,rng,act)??l;
            }
            return l;
        }
    }

    public sealed class GeneratedLevel
    {
        public Level Level; public GenReport Turn; public TimedRecommendation Timer; public double Quality; public string Rationale;
        public PlaythroughReport Playthrough; // timed drafts: whole play-through under slow timing
        public RivalSequenceReport Sequence;  // multi-event drafts: per-event threat, rescue and rest
    }

    public static class LevelGenerator
    {
        public static string Fingerprint(Level l)=>string.Concat(l.board)+"|"+string.Join(",",l.goals.Select(g=>g.item+g.count))+"|"+
            string.Join(";",l.rivalEvents.Select(e=>e.target+e.capacity+":"+string.Join(",",e.zone.Select(z=>z.row+"."+z.column))+
                (RuleEngine.IsAdaptive(e)||e.zoneMode==ZoneMode.Shrink?"~"+e.zoneMode+string.Join(",",(e.altZone??new Cell[0]).Select(z=>z.row+"."+z.column)):"")))+
            (RuleEngine.HasSale(l)?"|$"+l.saleOverflow+":"+string.Join(";",l.saleWaves.Select(w=>w.turn+"="+string.Join(",",w.drops.Select(d=>d.column+d.items)))):"");

        // Duplicate key that ignores colour (items relabelled by first appearance) and the left-right mirror (gravity
        // forbids vertical flips). Two drafts with the same key are the same puzzle for a player.
        public static string CanonicalFingerprint(Level l)
        {
            string best=null;
            for(int mirror=0;mirror<2;mirror++)
            {
                var map=new Dictionary<char,char>();char next='a';
                char Map(char c){if(c=='.')return '.';if(!map.TryGetValue(c,out var v)){v=next++;map[c]=v;}return v;}
                string Item(string s)=>string.IsNullOrEmpty(s)?"":Map(s[0]).ToString();
                int Col(int c)=>mirror==1?l.columns+1-c:c;
                var sb=new System.Text.StringBuilder();sb.Append(l.rows).Append('x').Append(l.columns).Append('|');
                for(int r=0;r<l.rows;r++)for(int c=0;c<l.columns;c++)sb.Append(Map(l.board[r][mirror==1?l.columns-1-c:c]));
                sb.Append('|').Append(string.Join(",",l.goals.Select(g=>Item(g.item)+g.count).OrderBy(x=>x,StringComparer.Ordinal)));
                foreach(var e in l.rivalEvents??new RivalEvent[0])
                {
                    sb.Append('|').Append(Item(e.target)).Append(e.capacity).Append(':').Append(e.triggerTurn).Append('/').Append(e.countdown)
                      .Append(':').Append(string.Join(",",e.zone.Select(z=>z.row+"."+Col(z.column)).OrderBy(x=>x,StringComparer.Ordinal)))
                      .Append(':').Append(e.mode).Append('/').Append(e.timerSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture))
                      .Append('/').Append(e.expiry).Append('/').Append(Item(e.activateItem)).Append(e.activateCount);
                    if(e.after>0)sb.Append('>').Append(e.after).Append('+').Append(e.rest);
                    if(!string.IsNullOrEmpty(e.zoneMode)&&e.zoneMode!=ZoneMode.Fixed)sb.Append('~').Append(e.zoneMode).Append(':')
                      .Append(string.Join(",",(e.altZone??new Cell[0]).Select(z=>z.row+"."+Col(z.column)).OrderBy(x=>x,StringComparer.Ordinal)));
                }
                if(RuleEngine.HasSale(l))
                {
                    sb.Append('$').Append(l.saleOverflow);
                    foreach(var w in l.saleWaves)sb.Append('|').Append(w.turn).Append('=').Append(string.Join(",",w.drops
                        .Select(d=>Col(d.column)+":"+string.Concat(d.items.Select(Map))).OrderBy(x=>x,StringComparer.Ordinal)));
                }
                var key=sb.ToString();if(best==null||string.CompareOrdinal(key,best)<0)best=key;
            }
            return best;
        }

        // Turn-mode candidates for one rescue intent: motif proposals + hill climbing on the evaluator penalty.
        // onAccepted returns false to stop. progress(attempt, accepted) returns false to cancel.
        public static void SearchTurn(GenSpec spec,ulong seed,int attempts,Func<Level,GenReport,bool> onAccepted,Func<int,int,bool> progress=null,Action<GenReport> audit=null)
        {
            var rng=new GenRng(GenRng.Mix(seed,spec.Intent+"/"+spec.Surplus+"/"+spec.RecoverableThreat));
            var seen=new HashSet<string>();Level cur=null;GenReport curRep=null;int stall=0,accepted=0;
            for(int attempt=0;attempt<attempts;attempt++)
            {
                if(progress!=null&&!progress(attempt,accepted))return;
                bool fresh=cur==null||stall>60;
                var cand=fresh?MotifMethod.Propose(spec,rng):MotifMethod.Mutate(cur,spec,rng);
                if(fresh){cur=null;stall=0;}
                if(cand==null)continue;
                var rep=GenEvaluator.Evaluate(cand,spec);audit?.Invoke(rep);
                if(rep.Status=="accepted")
                {
                    cur=null;
                    if(!seen.Add(CanonicalFingerprint(cand)))continue;
                    accepted++;
                    if(!onAccepted(cand,rep))return;
                    continue;
                }
                if(cur==null||rep.Penalty<=curRep.Penalty){stall=cur!=null&&rep.Penalty==curRep.Penalty?stall+1:0;cur=cand;curRep=rep;}
                else stall++;
            }
        }

        // Solver verification: expectedSolution = shortest win under worst-case timing, plus the verification block.
        public static bool Verify(Level l,int budget=500000)
        {
            var s=Solver.Solve(l,null,budget);
            if(s.MinMoves==null)return false;
            l.expectedSolution=s.Solution.ToArray();
            l.verification=new Verification{states=s.States,winningTerminalStates=s.WinningTerminalStates,minMoves=s.MinMoves.Value,
                validFirstMoves=s.ValidFirstMoves,winningStealCounts=s.WinningStealCounts.ToArray()};
            return true;
        }
    }
}
