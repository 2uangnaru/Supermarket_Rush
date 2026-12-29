using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using SupermarketRush.Core.EndlessRush;
using SupermarketRush.Presentation;

static class Program
{
    static int checks;
    static void Check(bool condition,string reason)
    {checks++;if(!condition)throw new Exception(reason);}
    static void Main(string[] args)
    {
        // Actual runtime presentation math (no duplicated test implementation).
        var previous=EndlessRushFeel.Combo(0);
        Check(previous.Caption=="","non-player Match must not claim combo");
        for(int wave=1;wave<=30;wave++)
        {
            var beat=EndlessRushFeel.Combo(wave);
            Check(beat.Wave==wave&&beat.Caption==(wave>=2?"COMBO x"+wave+"!":""),"wave caption");
            Check(beat.Tier>=previous.Tier&&beat.PopScale>=previous.PopScale&&beat.Pitch>=previous.Pitch,"tier monotonic");
            Check(beat.Tier<=5&&beat.Pitch<=1.45f&&beat.AccentCount<=12&&beat.Duration<=.25f,"tier bounded");
            previous=beat;
        }
        foreach(var pair in new[]{(0,1),(4380,5250),(0,int.MaxValue),(99999990,100000000),(5000,5000)})
        {
            int p=pair.Item1;for(int i=0;i<=100;i++)
            {
                int n=EndlessRushFeel.ScoreAt(pair.Item1,pair.Item2,i/100f);
                Check(n>=p&&n<=pair.Item2,"score interpolation overshot/decreased");p=n;
            }
            Check(p==pair.Item2,"score exact target");
        }
        Check(EndlessRushFeel.NewRecord(4999,5001,5000),"record crossing");
        Check(!EndlessRushFeel.NewRecord(5001,5002,5000),"do not reannounce");
        Check(!EndlessRushFeel.NewRecord(4999,5000,5000),"tie not a new record");
        Check(EndlessRushFeel.RecordRatio(2500,5000)==.5f&&EndlessRushFeel.RecordRatio(5250,5000)==1,"record progress");
        Check(EndlessRushFeel.RecordRatio(0,0)==0&&EndlessRushFeel.RecordRatio(1,0)==1,"first record");
        for(int t=1;t<=80;t++)
        for(int c=0;c<=t;c++)
        {
            int n=EndlessRushFeel.SegmentCount(t);float sum=0;
            for(int i=0;i<n;i++){float v=EndlessRushFeel.SegmentFill(c,t,i);Check(v>=0&&v<=1,"charge segment bounds");sum+=v;}
            Check(n<=8&&Math.Abs(sum/n-(float)c/t)<.00001f,"accurate charge fraction");
        }
        for(int n=1;n<=4;n++)
        {
            float end=EndlessRushFeel.RaidSeconds(n);
            Check(end<=.64f,"raid animation budget");
            for(int j=0;j<n;j++)Check(EndlessRushFeel.RaidGrabAt(j,n)<end,"raid hit within presentation window");
        }
        Check(EndlessRushFeel.RaidSeconds(0)==0,"empty raid no hand");
        for(int i=0;i<49;i++)Check(EndlessRushFeel.SaleLandingDelay(i)<=.121f&&EndlessRushFeel.StampDelay(i,0)<=.101f,"stagger bounded");
        // Actual responsive layout math: full safe height, 9:16 width cap, a near-edge-to-edge square board at the bottom.
        foreach(var size in new[]{(320,568),(258,560),(360,800),(390,844),(412,915),(768,1024),(834,1194),(390,763),(342,744),(292,595),(1080,2208),(1080,2134),(540,1260)})
        {
            var g=EndlessRushFeel.ReferenceLayout(size.Item1,size.Item2);
            Check(g.Aspect<=9f/16f&&g.Aspect<=size.Item1/(float)size.Item2,"content aspect");
            Check(g.BoardBottom>.04f&&g.BoardBottom<.15f&&g.BoardWidth>=.998f&&g.BoardWidth<=1.04001f&&Math.Abs((g.BoardTop-g.BoardBottom)/g.Aspect-g.BoardWidth)<.0001f,"near-full-width bottom-anchored square board");
            Check(g.RegisterBottom-g.BoardTop>.045f&&g.RegisterBottom-g.BoardTop<.085f,"bounded HUD/tray gap on tall devices");
            Check(.045f+g.RegisterWidth<.690f&&g.BoardWidth*.95f<1f&&g.BoardWidth*.83f<1f,"register, sale, opaque tray and grid inside safe area");
            Check(g.BoardTop<g.FeedbackBottom&&g.FeedbackBottom<g.FeedbackTop&&g.FeedbackTop<g.RegisterBottom&&g.RegisterBottom<g.HudTop,"board, callout, HUD do not overlap");
        }
        Check(EndlessRushFeel.ProductVisualFactor==1.10f,"same item scale in stable and moving views");
        // Compile shared data contract and assert a snapshot stays an immutable authority.
        var b=Enumerable.Repeat('T',49).ToArray();var targets=new[]{8,19,31,41};
        var s=new EndlessSnapshot(b,700,500,1,4,5,targets,2);b[0]='.';targets[0]=1;
        Check(s.Board[0]=='T'&&s.RaidCells[0]==8&&s.BestScore==700,"contract snapshot immutable");
        Check(!new EndlessMove(false,Array.Empty<EndlessFrame>(),s).Accepted,"invalid move fixture");
        string root=args.Length>0?args[0]:Directory.GetCurrentDirectory();
        string[] sources={
            "unity/Assets/Scripts/UI/MobilePrototype.BottomNav.cs",
            "unity/Assets/Scripts/UI/MobilePrototype.LevelMap.cs",
            "unity/Assets/Scripts/UI/MobilePrototype.EndlessRush.cs",
            "unity/Assets/Scripts/UI/MobilePrototype.EndlessRushFeel.cs",
            "unity/Assets/Scripts/UI/MobilePrototype.EndlessRushSkin.cs",
            "unity/Assets/Scripts/UI/EndlessRushPointer.cs",
            "unity/Assets/Editor/EndlessRushVisualSmoke.cs",
            "unity/Assets/Editor/EndlessRushPlaySmoke.cs"
        };
        foreach(string[] symbols in new[]{Array.Empty<string>(),new[]{"UNITY_EDITOR"},new[]{"DEVELOPMENT_BUILD"}})
        foreach(string source in sources)
        {
            var code=File.ReadAllText(Path.Combine(root,source));
            var syntax=CSharpSyntaxTree.ParseText(code,new CSharpParseOptions(LanguageVersion.Latest,preprocessorSymbols:symbols));
            var errors=syntax.GetDiagnostics().Where(x=>x.Severity==DiagnosticSeverity.Error).ToArray();
            Check(errors.Length==0,source+" syntax: "+string.Join("\n",errors.Select(x=>x.ToString())));
        }
        Console.WriteLine($"ENDLESS RUSH C# presentation checks PASS: {checks:N0} assertions + release/editor/development syntax. Not Unity compilation or Play Mode.");
    }
}
