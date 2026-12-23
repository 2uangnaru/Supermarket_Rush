using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Item Director (ĐỀ XUẤT 23/12/2026): chooses the products of every future level by itself, for a line of any length.
    // Approved levels are history: read, never changed. New levels are decided in display order from what the player has
    // already seen and a look at the next four levels, so a longer line never changes an earlier decision and 1,000
    // levels cost seconds. Rules are blind to item identity (ItemChecks), so the puzzle and its measured difficulty stay
    // the same; what this decides is what the player sees, recognises and looks forward to.
    //   Direct        products for the levels after a history (batch, Level Tool, one level)
    //   Audit         the laws re-checked on finished levels, independent of how they were allocated
    //   MappingIssues one level: board, Shopping List, Rival and FLASH SALE name the same products

    // What the director may use. Default is the live ItemCatalog; checks pass a larger one to prove that a new set needs
    // no change here. Sets open in order: products of a later set wait until every earlier one has been shown.
    public sealed class ItemLibrary
    {
        public string Items="",Base=""; public string[] Sets=new string[0];
        public Func<char,char,double> Confusion; public Func<char,int> WarningContrast; public Func<char,string> Name;
        public double ConfusionMax=ItemCatalog.ConfusionMax; public int WarningContrastMin=ItemCatalog.WarningContrastMin;
        public bool Compatible(char a,char b)=>a!=b&&Confusion(a,b)<=ConfusionMax;
        public bool LowContrast(char c)=>WarningContrast(c)<WarningContrastMin;
        public static ItemLibrary Default=>new ItemLibrary{Items=RuleEngine.Items,Base=ItemCatalog.Base,Sets=ItemCatalog.Sets.Select(s=>s.Items).ToArray(),
            Confusion=ItemCatalog.Confusion,WarningContrast=c=>ItemCatalog.Get(c).WarningContrast,Name=c=>ItemCatalog.Get(c).Name};
    }

    // One level as the director sees it.
    public sealed class ItemLevel
    {
        public int Display; public DifficultyClass Class; public string[] Mechanics=new string[0]; public string Palette="";
        public bool Rival; public bool[] Goal=new bool[0],Opening=new bool[0]; public double[] Zone=new double[0];
        public static ItemLevel From(Level l,int display,DifficultyClass cls)
        {
            // Roles in the order the board shows them, never in letter order: the same puzzle under other products gets the
            // same choice, so a line reproduces from its own output.
            string shown=string.Concat(l.board)+string.Concat((l.saleWaves??new SaleWave[0]).SelectMany(w=>w.drops??new SaleDrop[0]).Select(d=>d.items))+string.Concat(l.goals.Select(g=>g.item)),all=ItemPlanner.Items(l);
            string pal=new string(all.OrderBy(c=>shown.IndexOf(c)).ToArray());
            return new ItemLevel{Display=display,Class=cls,Palette=pal,Rival=(l.rivalEvents?.Length??0)>0,
                Mechanics=ProgressionV5.Mechanics(l).Where(m=>m!="discard"&&m!="multi-wave").ToArray(),
                Goal=pal.Select(c=>l.goals.Any(g=>g.item[0]==c)).ToArray(),Opening=pal.Select(c=>ItemPlanner.Opening(l,c)).ToArray(),
                Zone=pal.Select(c=>ItemPlanner.ZoneShare(l,c)).ToArray()};
        }
    }

    public sealed class ItemPolicy
    {
        public ulong Seed=1;
        public int IntroGap=3;          // levels between two new products, at least
        public int Patience=4;          // extra levels a product waits for an Easy level before a Normal one will do
        public int Familiar=2,Learned=3,ReturnWindow=4,ReturnTimes=2;
        // One level at a time: the levels after it are unknown and assumed to be ordinary (Normal, with a Rival).
        public bool OpenEnded;
        // Longest absence of a product already shown: three turns of the whole library, never under eight levels.
        public static int MaxAbsence(int shown,double kinds)=>Math.Max(8,(int)Math.Ceiling(3*shown/Math.Max(1,kinds)));
    }

    public sealed class ItemPick
    {
        public int Display; public string Pool=""; public char Introduced; public Dictionary<char,char> Map=new Dictionary<char,char>(); public string Why="";
    }

    public sealed class ItemDirection
    {
        public List<ItemPick> Picks=new List<ItemPick>(); public List<string> Violations=new List<string>();
        public string Waiting="";       // products of the library the line has not shown yet
        public ItemPick At(int display)=>Picks.FirstOrDefault(p=>p.Display==display);
        public List<KeyValuePair<char,int>> Intro=>Picks.Where(p=>p.Introduced!='\0').Select(p=>new KeyValuePair<char,int>(p.Introduced,p.Display)).ToList();
    }

    public sealed class ItemLineStats
    {
        public int Levels,Shown,LongestAbsence,MaxAbsence,SamePoolWithin3,SamePoolWithin10,Pools; public double MeanOverlap,WorstPair; public char LongestItem;
        public Dictionary<char,int> Exposures=new Dictionary<char,int>(),Lists=new Dictionary<char,int>(),First=new Dictionary<char,int>();
        public double Balance;          // least shown / most shown among products present for the last half of the line
    }

    public static class ItemDirector
    {
        public const string Auto="auto";   // SlotSpec.Items: products chosen by the director
        // What the player has seen so far.
        sealed class Memory
        {
            public readonly ItemLibrary Lib;public readonly Dictionary<char,int> Seen=new Dictionary<char,int>(),Last=new Dictionary<char,int>(),First=new Dictionary<char,int>(),Lists=new Dictionary<char,int>();
            public readonly Dictionary<char,List<int>> Days=new Dictionary<char,List<int>>();public readonly List<string> Pools=new List<string>();public readonly HashSet<string> Met=new HashSet<string>();
            public string Goals="";public int LastIntro=-99,Kinds,Count;
            public Memory(ItemLibrary lib){Lib=lib;foreach(var c in lib.Items){Seen[c]=0;Last[c]=-99;Lists[c]=0;Days[c]=new List<int>();}}
            public bool Known(char c)=>Seen[c]>0||Lib.Base.IndexOf(c)>=0;
            public bool Familiar(char c,ItemPolicy p)=>Lib.Base.IndexOf(c)>=0||Seen[c]>=p.Familiar;
            public void Add(ItemLevel l,string pool,string goals)
            {
                foreach(var c in pool)
                {
                    if(!Seen.ContainsKey(c))throw new ArgumentException("#"+l.Display+" shows an item outside the library: "+c);
                    if(Seen[c]==0){First[c]=l.Display;if(Lib.Base.IndexOf(c)<0)LastIntro=l.Display;}
                    Seen[c]++;Last[c]=l.Display;Days[c].Add(l.Display);
                }
                foreach(var c in goals)Lists[c]++;
                foreach(var m in l.Mechanics)Met.Add(m);
                Pools.Add(Sorted(pool,Lib));Goals=goals;Kinds+=pool.Length;Count++;
            }
        }
        static string Sorted(string pool,ItemLibrary lib)=>new string(pool.OrderBy(c=>lib.Items.IndexOf(c)).ToArray());
        static string GoalsOf(ItemLevel l,IDictionary<char,char> map)=>new string(l.Palette.Where((c,k)=>l.Goal[k]).Select(c=>map==null?c:map[c]).ToArray());

        // May this product be on this level, after `seen` earlier appearances?
        static bool Hosts(char c,int seen,ItemLevel l,ItemLibrary lib,ItemPolicy p)=>
            lib.Base.IndexOf(c)>=0||seen>=p.Familiar||(l.Class<DifficultyClass.Hard&&!(l.Rival&&lib.LowContrast(c)));

        // Can the product still return often enough before its window closes, starting with the level at `from`?
        static bool CanReturn(char c,int intro,int seen,int need,IList<ItemLevel> next,int from,ItemLibrary lib,ItemPolicy p)
        {
            int have=0;var unknown=new ItemLevel{Class=DifficultyClass.Normal,Rival=true};int d=from<next.Count?next[from].Display:next.Count==0?intro+1:next[next.Count-1].Display+1+(from-next.Count);
            for(int i=from;d<=intro+p.ReturnWindow&&have<need;i++,d++)
            {
                if(i>=next.Count&&!p.OpenEnded)break;
                if(Hosts(c,seen,i<next.Count?next[i]:unknown,lib,p)){have++;seen++;}
            }
            return have>=need;
        }

        public static ItemDirection Direct(IList<ItemLevel> history,IList<ItemLevel> next,ItemPolicy policy=null,ItemLibrary lib=null)
        {
            lib=lib??ItemLibrary.Default;policy=policy??new ItemPolicy();var r=new ItemDirection();var m=new Memory(lib);
            foreach(var h in history.OrderBy(x=>x.Display))m.Add(h,h.Palette,GoalsOf(h,null));
            next=next.OrderBy(x=>x.Display).ToList();
            for(int i=1;i<next.Count;i++)if(next[i].Display!=next[i-1].Display+1)throw new ArgumentException("levels to allocate must be contiguous, #"+next[i-1].Display+" then #"+next[i].Display);
            if(history.Count>0&&next.Count>0&&next[0].Display<=history.Max(x=>x.Display))throw new ArgumentException("#"+next[0].Display+" is already in the approved history");
            for(int i=0;i<next.Count;i++)
            {
                var l=next[i];var must=Due(m,next,i,policy);char neu=must.Length>0?'\0':Introduce(m,next,i,policy,out _);
                var pick=Choose(m,l,neu,must,policy);
                // A product that cannot be placed here (no compatible company) waits for the next chance.
                if(pick==null&&neu!='\0'){neu='\0';pick=Choose(m,l,neu,must,policy);}
                if(pick==null){r.Violations.Add("#"+l.Display+" no lawful set of "+l.Palette.Length+" products");return r;}
                r.Picks.Add(pick);m.Add(l,pick.Pool,GoalsOf(l,pick.Map));
            }
            r.Waiting=new string(lib.Items.Where(c=>!m.Known(c)).ToArray());
            return r;
        }

        // Products inside their return window that would miss it if this level went without them.
        static string Due(Memory m,IList<ItemLevel> next,int i,ItemPolicy p)=>new string(m.First.Where(x=>m.Lib.Base.IndexOf(x.Key)<0&&next[i].Display<=x.Value+p.ReturnWindow).Where(x=>
        {
            int need=p.ReturnTimes-m.Days[x.Key].Count(d=>d>x.Value&&d<=x.Value+p.ReturnWindow);
            return need>0&&Hosts(x.Key,m.Seen[x.Key],next[i],m.Lib,p)&&!CanReturn(x.Key,x.Value,m.Seen[x.Key],need,next,i+1,m.Lib,p);
        }).Select(x=>x.Key).ToArray());

        // The product that makes its debut on this level, or none: a calm level that teaches nothing else, a Shopping List
        // line with an opening match, the last new product already familiar, and room to meet it again soon.
        static char Introduce(Memory m,IList<ItemLevel> next,int i,ItemPolicy p,out string why)
        {
            why="";var l=next[i];var lib=m.Lib;
            var set=lib.Sets.Select(s=>new string(s.Where(c=>!m.Known(c)).ToArray())).FirstOrDefault(s=>s.Length>0);if(set==null)return '\0';
            int waited=l.Display-m.LastIntro;
            if(l.Class>=DifficultyClass.Hard||waited<p.IntroGap||l.Mechanics.Any(x=>!m.Met.Contains(x)))return '\0';
            if(m.First.Keys.Any(c=>!m.Familiar(c,p)))return '\0';
            if(!Enumerable.Range(0,l.Palette.Length).Any(k=>l.Goal[k]&&l.Opening[k]))return '\0';
            bool patient=waited<p.IntroGap+p.Patience;
            bool lessonNext=i+1<next.Count&&next[i+1].Mechanics.Any(x=>!m.Met.Contains(x)&&!l.Mechanics.Contains(x));
            if(patient&&(l.Class!=DifficultyClass.Easy||lessonNext))return '\0';
            char best='\0';double bestS=double.MinValue;
            foreach(var c in set)
            {
                if(l.Rival&&lib.LowContrast(c))continue;
                if(!CanReturn(c,l.Display,1,p.ReturnTimes,next,i+1,lib,p))continue;
                // Rare chances first (a product that needs a level without a Rival), then the one easiest to tell from what is known.
                double s=(lib.LowContrast(c)?3:0)-2*m.Seen.Keys.Where(m.Known).Select(x=>lib.Confusion(x,c)).DefaultIfEmpty(0).Max()+.8*Noise(p.Seed,l.Display,c);
                if(s>bestS){bestS=s;best=c;}
            }
            return best;
        }

        static ItemPick Choose(Memory m,ItemLevel l,char neu,string must,ItemPolicy p)
        {
            var lib=m.Lib;int k=l.Palette.Length;var force=(neu=='\0'?"":neu.ToString())+must;
            if(force.Length>k||force.Any(a=>force.Any(b=>a!=b&&!lib.Compatible(a,b))))return null;
            var known=lib.Items.Where(c=>m.Known(c)&&force.IndexOf(c)<0&&Hosts(c,m.Seen[c],l,lib,p)).ToList();
            double kinds=m.Count==0?k:m.Kinds/(double)m.Count;int limit=ItemPolicy.MaxAbsence(m.Seen.Keys.Count(m.Known),kinds);
            var want=known.ToDictionary(c=>c,c=>Want(m,l,c,neu,limit,p));
            // A large library is cut to its most wanted products first, so cost per level stays flat.
            known=known.OrderByDescending(c=>want[c]).ThenBy(c=>lib.Items.IndexOf(c)).Take(14).ToList();
            var last=m.Pools.Skip(Math.Max(0,m.Pools.Count-3)).Reverse().ToList();var recent=new HashSet<string>(m.Pools.Skip(Math.Max(0,m.Pools.Count-10)));
            var top=new List<(string pool,double s)>();
            void Grow(string cur,double s,int from)
            {
                if(cur.Length==k)
                {
                    if(cur.Count(c=>c!=neu&&!m.Familiar(c,p))+(neu=='\0'?0:1)>1)return;
                    // One or two products carry over from the level before (a shelf that changes, not another shop); older
                    // levels only must not be repeated, and the same set rests for ten levels.
                    for(int a=0;a<last.Count;a++){double o=Overlap(cur,last[a]);s-=o>.99?40:a==0?30*Math.Max(0,Math.Abs(o-.27)-.07):6*Math.Max(0,o-.34);}
                    if(recent.Contains(Sorted(cur,lib)))s-=15;
                    if(last.Count>1)s-=3*Triples(cur.Where(c=>last[0].IndexOf(c)>=0&&last[1].IndexOf(c)>=0).Count());
                    double worst=0;for(int a=0;a<k;a++)for(int b=a+1;b<k;b++)worst=Math.Max(worst,lib.Confusion(cur[a],cur[b]));
                    s-=(neu=='\0'?2:4)*worst;
                    if(cur.Count(c=>c!=neu&&(m.Seen[c]>=p.Learned||lib.Base.IndexOf(c)>=0))<2)s-=6;     // something the player knows well
                    top.Add((cur,s));if(top.Count>256){top=top.OrderByDescending(x=>x.s).Take(8).ToList();}
                    return;
                }
                for(int j=from;j<known.Count;j++)if(cur.All(c=>lib.Compatible(c,known[j])))Grow(cur+known[j],s+want[known[j]],j+1);
            }
            Grow(force,0,0);if(top.Count==0)return null;
            ItemPick best=null;double bestS=double.MinValue;
            foreach(var (pool,s) in top.OrderByDescending(x=>x.s).Take(8))
            {
                var map=Assign(m,l,pool,neu,out double a);if(map==null||s+a<=bestS+1e-9)continue;
                bestS=s+a;best=new ItemPick{Display=l.Display,Pool=Sorted(pool,lib),Introduced=neu,Map=map};
            }
            if(best==null)return null;
            var back=best.Pool.Where(c=>c!=neu&&m.Seen[c]>0&&l.Display-m.Last[c]>limit/2).ToArray();
            best.Why=(neu!='\0'?"new "+lib.Name(neu)+" on a calm "+l.Class+" level":must.Length>0?"meets "+string.Join(", ",must.Select(lib.Name))+" again":"rotation")+
                (back.Length>0?", back after a rest: "+string.Join(", ",back.Select(lib.Name)):"");
            return best;
        }
        static int Triples(int n)=>n*(n-1)*(n-2)/6;
        static double Overlap(string a,string b){int i=a.Count(c=>b.IndexOf(c)>=0);return i/(double)(a.Length+b.Length-i);}

        // How much this product wants to be seen now: growing with its absence, urgent near the limit, extra while learning.
        static double Want(Memory m,ItemLevel l,char c,char neu,int limit,ItemPolicy p)
        {
            int gap=Math.Min(limit,l.Display-m.Last[c]);bool learning=m.Lib.Base.IndexOf(c)<0&&m.Seen[c]<p.Learned;
            double s=1.1*gap+(gap>=limit-2?25*(gap-limit+3):0)+(learning?6:0)+1.2*Noise(p.Seed,l.Display,c);
            if(l.Rival&&m.Lib.LowContrast(c))s-=2;                                                     // easier to read where nothing is red
            if(neu!='\0'&&m.Seen[c]<2*p.Learned&&m.Lib.Base.IndexOf(c)<0)s-=2;                          // a debut happens among old friends
            return s;
        }
        // Per (seed, level, product), independent of line length: another seed gives another lawful line.
        static double Noise(ulong seed,int display,char c)=>(new GenRng(GenRng.Mix(seed,"item/"+display+"/"+c)).Next()>>11)/(double)(1UL<<53);

        // Palette letter -> product, one to one. The new product takes a list line it can be matched on at once; list lines
        // change from level to level; a product hard to see on the warning floor stays out of the red zone.
        static Dictionary<char,char> Assign(Memory m,ItemLevel l,string pool,char neu,out double score)
        {
            int n=pool.Length;var perm=Enumerable.Range(0,n).ToArray();var best=new int[n];double top=double.MinValue;
            var value=new double[n,n];double lists=Math.Max(1,m.Lists.Values.Sum()/(double)Math.Max(1,m.Seen.Keys.Count(m.Known)));
            for(int k=0;k<n;k++)for(int q=0;q<n;q++)
            {
                char c=pool[q];double s=0;
                if(c==neu)s+=l.Goal[k]&&l.Opening[k]?14-6*l.Zone[k]:-1000;
                else if(l.Goal[k])s+=(m.Goals.IndexOf(c)<0?3:0)+2*Math.Max(-1,1-m.Lists[c]/lists)+(m.Seen[c]<m.Lib.Items.Length&&m.Lists[c]==0?1:0);
                if(m.Lib.LowContrast(c))s-=20*l.Zone[k];
                value[k,q]=s;
            }
            void Permute(int k,double s)
            {
                if(k==n){if(s>top+1e-9){top=s;Array.Copy(perm,best,n);}return;}
                for(int j=k;j<n;j++){(perm[k],perm[j])=(perm[j],perm[k]);Permute(k+1,s+value[k,perm[k]]);(perm[k],perm[j])=(perm[j],perm[k]);}
            }
            Permute(0,0);score=top;if(top<-500)return null;
            var map=new Dictionary<char,char>();for(int k=0;k<n;k++)map[l.Palette[k]]=pool[best[k]];
            return map;
        }

        // Laws on finished levels. `from`: the first level judged; earlier ones are approved history and only remembered.
        public static List<string> Audit(IList<ItemLevel> line,int from,out ItemLineStats stats,ItemPolicy policy=null,ItemLibrary lib=null)
        {
            lib=lib??ItemLibrary.Default;policy=policy??new ItemPolicy();var v=new List<string>();var m=new Memory(lib);stats=new ItemLineStats();
            line=line.OrderBy(x=>x.Display).ToList();double overlap=0;int pairs=0;var debut=new List<(char c,int at)>();
            for(int i=0;i<line.Count;i++)
            {
                var l=line[i];string at="#"+l.Display+" ";bool judge=l.Display>=from;string pool=Sorted(l.Palette,lib);
                if(judge)
                {
                    stats.Levels++;
                    if(pool.Distinct().Count()!=pool.Length||pool.Any(c=>lib.Items.IndexOf(c)<0))v.Add(at+"unknown or repeated product in "+pool);
                    for(int a=0;a<pool.Length;a++)for(int b=a+1;b<pool.Length;b++)
                    {
                        double q=lib.Confusion(pool[a],pool[b]);stats.WorstPair=Math.Max(stats.WorstPair,q);
                        if(q>lib.ConfusionMax)v.Add(at+pool[a]+" and "+pool[b]+" look alike");
                    }
                    var fresh=pool.Where(c=>!m.Known(c)).ToList();
                    if(fresh.Count>1)v.Add(at+"introduces "+fresh.Count+" products");
                    foreach(var c in fresh)
                    {
                        int k=l.Palette.IndexOf(c);debut.Add((c,i));
                        if(l.Mechanics.Any(x=>!m.Met.Contains(x)))v.Add(at+c+" together with a new mechanic");
                        if(l.Class>=DifficultyClass.Hard)v.Add(at+c+" introduced on "+l.Class);
                        if(!l.Goal[k]||!l.Opening[k])v.Add(at+c+" is not a list line with an opening match");
                        if(l.Display-m.LastIntro<policy.IntroGap)v.Add(at+c+" too close to the last new product");
                    }
                    var unf=pool.Where(c=>!m.Familiar(c,policy)).ToList();
                    if(unf.Count>1)v.Add(at+"two unfamiliar products");
                    if(l.Class>=DifficultyClass.Hard&&unf.Count>0)v.Add(at+"unfamiliar product on "+l.Class);
                    if(l.Rival&&unf.Any(lib.LowContrast))v.Add(at+"low-contrast product near a Rival too early");
                    int limit=ItemPolicy.MaxAbsence(m.Seen.Keys.Count(m.Known),m.Count==0?pool.Length:m.Kinds/(double)m.Count);
                    stats.MaxAbsence=Math.Max(stats.MaxAbsence,limit);
                    foreach(var c in lib.Items.Where(m.Known))
                    {
                        // Absence counts from the later of its last level and the start of the judged range.
                        int gap=l.Display-Math.Max(m.Last[c],Math.Min(from,l.Display)-1);if(gap>stats.LongestAbsence){stats.LongestAbsence=gap;stats.LongestItem=c;}
                        if(gap==limit+1&&pool.IndexOf(c)<0||gap>limit+1&&pool.IndexOf(c)>=0)v.Add(at+c+" absent for more than "+limit+" levels");
                    }
                    var last=m.Pools.Skip(Math.Max(0,m.Pools.Count-3)).ToList();
                    if(last.Contains(pool)){stats.SamePoolWithin3++;v.Add(at+"same products as one of the three levels before");}
                    if(m.Pools.Skip(Math.Max(0,m.Pools.Count-10)).Contains(pool))stats.SamePoolWithin10++;
                    if(last.Count==3&&pool.Count(c=>last.All(q=>q.IndexOf(c)>=0))>=3)v.Add(at+"three products together four levels running");
                    if(last.Count>0){overlap+=Overlap(pool,last[last.Count-1]);pairs++;}
                }
                m.Add(l,l.Palette,GoalsOf(l,null));
            }
            foreach(var (c,at) in debut)
            {
                int d=line[at].Display;var after=line.Skip(at+1).Take(policy.ReturnWindow).ToList();
                int again=after.Count(x=>x.Palette.IndexOf(c)>=0);
                if(after.Count==policy.ReturnWindow&&again<policy.ReturnTimes)v.Add("#"+d+" "+c+" comes back "+again+" time(s) in "+policy.ReturnWindow+" levels");
            }
            stats.Pools=m.Pools.Skip(line.Count(x=>x.Display<from)).Distinct().Count();
            stats.Shown=lib.Items.Count(c=>m.Seen[c]>0);stats.MeanOverlap=pairs==0?0:overlap/pairs;stats.Exposures=m.Seen;stats.Lists=m.Lists;stats.First=m.First;
            var judged=line.Where(x=>x.Display>=from).ToList();int half=judged.Count/2;
            if(half>=20){var count=lib.Items.Where(c=>m.First.TryGetValue(c,out int f)&&f<=judged[half].Display).Select(c=>judged.Skip(half).Count(x=>x.Palette.IndexOf(c)>=0)).ToList();stats.Balance=count.Min()/(double)count.Max();}
            return v;
        }

        // Every place a level names a product must agree: known letters, one list line per product, every line stocked by
        // board plus FLASH SALE, Rival target and activator present. Empty = consistent.
        public static List<string> MappingIssues(Level l)
        {
            var v=new List<string>();string board=string.Concat(l.board).Replace(".","");
            string sale=string.Concat((l.saleWaves??new SaleWave[0]).SelectMany(w=>w.drops??new SaleDrop[0]).Select(d=>d.items));string stock=board+sale;
            foreach(var c in stock.Distinct())if(RuleEngine.Items.IndexOf(c)<0)v.Add("L"+l.id+" unknown item "+c);
            if(l.goals.Select(g=>g.item).Distinct().Count()!=l.goals.Length)v.Add("L"+l.id+" product listed twice");
            foreach(var g in l.goals)if(stock.Count(c=>c==g.item[0])<g.count)v.Add("L"+l.id+" list asks "+g.count+" "+g.item+", stock "+stock.Count(c=>c==g.item[0]));
            foreach(var e in l.rivalEvents??new RivalEvent[0])
            {
                if(!string.IsNullOrEmpty(e.target)&&stock.IndexOf(e.target[0])<0)v.Add("L"+l.id+" Rival targets "+e.target+", not in the level");
                if(!string.IsNullOrEmpty(e.activateItem)&&l.goals.All(g=>g.item!=e.activateItem))v.Add("L"+l.id+" Rival waits for "+e.activateItem+", not on the list");
            }
            return v;
        }

        // Same puzzle under other names: one product per product everywhere, nothing else touched.
        public static List<string> RenameIssues(Level a,Level b)
        {
            var v=new List<string>();var to=new Dictionary<char,char>();var back=new Dictionary<char,char>();
            void Pair(string x,string y,string where)
            {
                if(string.IsNullOrEmpty(x)&&string.IsNullOrEmpty(y))return;
                if(x==null||y==null||x.Length!=y.Length){v.Add(where+" changed shape");return;}
                for(int i=0;i<x.Length;i++)
                {
                    if((x[i]=='.')!=(y[i]=='.')){v.Add(where+" changed an empty cell");continue;}if(x[i]=='.')continue;
                    if(to.TryGetValue(x[i],out var t)&&t!=y[i]||back.TryGetValue(y[i],out var f)&&f!=x[i])v.Add(where+": "+x[i]+" -> "+y[i]+" is not one to one");
                    to[x[i]]=y[i];back[y[i]]=x[i];
                }
            }
            if(a.rows!=b.rows||a.columns!=b.columns||a.goals.Length!=b.goals.Length||(a.rivalEvents?.Length??0)!=(b.rivalEvents?.Length??0)||(a.saleWaves?.Length??0)!=(b.saleWaves?.Length??0)){v.Add("structure changed");return v;}
            Pair(string.Concat(a.board),string.Concat(b.board),"board");
            for(int i=0;i<a.goals.Length;i++){Pair(a.goals[i].item,b.goals[i].item,"Shopping List");if(a.goals[i].count!=b.goals[i].count)v.Add("list count changed");}
            for(int i=0;i<(a.rivalEvents?.Length??0);i++){Pair(a.rivalEvents[i].target,b.rivalEvents[i].target,"Rival target");Pair(a.rivalEvents[i].activateItem,b.rivalEvents[i].activateItem,"Rival activator");}
            for(int i=0;i<(a.saleWaves?.Length??0);i++)for(int d=0;d<a.saleWaves[i].drops.Length;d++)Pair(a.saleWaves[i].drops[d].items,b.saleWaves[i].drops[d].items,"FLASH SALE");
            return v;
        }

        // One level on its own (Level Tool, single generator slot): the levels after it are unknown.
        public static Level One(IList<ItemLevel> history,Level l,int display,DifficultyClass cls,ulong seed,out ItemPick pick)
        {
            var y=Apply((history??new ItemLevel[0]).Where(h=>h.Display<display).ToList(),new[]{(l,display,cls)},new ItemPolicy{Seed=seed,OpenEnded=true},out var d)[0];
            pick=d.Picks[0];return y;
        }

        // A planned line of any length made of existing puzzles, for scale tests: pacing from JourneyPlanner in blocks of
        // thirty, each slot filled with a puzzle of its class and Rival use. Not a set of levels to play.
        public static List<(Level level,int display,DifficultyClass cls)> ScaleLine(int from,int to,ulong seed,IList<(Level level,DifficultyClass cls)> puzzles)
        {
            var res=new List<(Level,int,DifficultyClass)>();var used=new Dictionary<string,int>();
            for(int a=from;a<=to;a+=30)
            {
                var plan=JourneyPlanner.Plan(a,a+29,seed,400);JourneyPlanner.MakeRoom(plan);
                foreach(var s in plan.Where(x=>x.Display<=to))
                {
                    bool quiet=s.Rival==RivalPlan.None;
                    var fit=puzzles.Where(x=>((x.level.rivalEvents?.Length??0)==0)==quiet).OrderBy(x=>Math.Abs((int)x.cls-(int)s.Class)).ToList();if(fit.Count==0)throw new ArgumentException("no puzzle "+(quiet?"without":"with")+" a Rival");
                    fit=fit.Where(x=>Math.Abs((int)x.cls-(int)s.Class)==Math.Abs((int)fit[0].cls-(int)s.Class)).ToList();
                    string key=s.Class+"/"+quiet;used.TryGetValue(key,out int n);used[key]=n+1;
                    var y=ItemPlanner.Relabel(fit[n%fit.Count].level,new Dictionary<char,char>());y.id=10000+s.Display;res.Add((y,s.Display,s.Class));
                }
            }
            return res;
        }

        // Allocate and rename finished levels (id, position, class) after a history. Every level is re-checked before it is returned.
        public static List<Level> Apply(IList<ItemLevel> history,IList<(Level level,int display,DifficultyClass cls)> next,ItemPolicy policy,out ItemDirection direction)
        {
            direction=Direct(history,next.Select(x=>ItemLevel.From(x.level,x.display,x.cls)).ToList(),policy);
            if(direction.Violations.Count>0)throw new InvalidOperationException("Item Director: "+string.Join("; ",direction.Violations));
            var res=new List<Level>();
            foreach(var (l,display,_) in next)
            {
                var y=ItemPlanner.Relabel(l,direction.At(display).Map);var bad=MappingIssues(y).Concat(RenameIssues(l,y)).ToList();
                if(bad.Count>0)throw new InvalidOperationException("Item Director #"+display+": "+string.Join("; ",bad));
                RuleEngine.Validate(y);res.Add(y);
            }
            return res;
        }
    }
}
