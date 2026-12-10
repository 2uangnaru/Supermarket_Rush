using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using SupermarketRush.Core;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    public sealed class LevelEditorWindow : EditorWindow
    {
        private LevelDraft draft;
        private LevelCatalog catalog;
        private int fixtureIndex, palette, selected=-1, frameIndex=-1;
        private int budget=50000;
        private bool zoneMode;
        private string notice="";
        private Vector2 scroll;
        private SearchResult solved;
        private AnalysisReport analysis;
        private DifficultyReport difficulty;
        private TimedRecommendation timerAdvice;
        private TimedIntent timerIntent=TimedIntent.Tension;
        private SupermarketRush.Core.Generation.RescueIntent genIntent=SupermarketRush.Core.Generation.RescueIntent.Direct;
        private int genTiming, genSeed=1, genAttempts=600;
        private static readonly string[] GenTimings={RivalTiming.Turn,RivalTiming.Hybrid,RivalTiming.True,"auto"};
        private System.Collections.Generic.List<SupermarketRush.Core.Generation.GeneratedLevel> generated;
        private static readonly string[] Modes={RivalMode.Turn,RivalMode.Time,RivalMode.Triggered},Expiries={RivalMode.NextMove,RivalMode.Immediate};
        private const string Palette="TMCELS.";

        [MenuItem("Supermarket Rush/Level Editor")]
        public static void Open()=>GetWindow<LevelEditorWindow>("Rush Level Editor");

        private void OnEnable()
        {
            try{catalog=LevelLoader.Load();try{catalog=LevelLoader.WithTimeRivalPack(catalog);}catch(Exception){}LoadFixture(0);}catch(Exception e){notice=e.Message;}
        }
        private void LoadFixture(int i)
        {
            fixtureIndex=i;draft=new LevelDraft(catalog.levels[i]);Clear();
        }
        private void Clear(){selected=-1;frameIndex=-1;solved=null;analysis=null;difficulty=null;timerAdvice=null;notice="";}
        private void Run(Action action)
        {
            try{action();notice="";}catch(Exception e){notice=e.Message;}Repaint();
        }
        private void Edit(Action change){Run(()=>{change();Clear();});}
        // Design Intent generator: reproducible drafts (same seed => same boards), verified by the solver and, when
        // timed, by the timed designer gates. Results load as drafts only; nothing is written to the catalog.
        private void DrawGenerator()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Generate from Design Intent",EditorStyles.boldLabel);
            genIntent=(SupermarketRush.Core.Generation.RescueIntent)EditorGUILayout.EnumPopup("Rescue intent",genIntent);
            genTiming=EditorGUILayout.Popup("Timing",genTiming,GenTimings);
            if(GenTimings[genTiming]!=RivalTiming.Turn||genIntent==SupermarketRush.Core.Generation.RescueIntent.FlashSale)
                timerIntent=(TimedIntent)EditorGUILayout.EnumPopup("Timed intent",timerIntent);
            EditorGUILayout.BeginHorizontal();
            genSeed=EditorGUILayout.IntField("Seed",genSeed);genAttempts=EditorGUILayout.IntSlider("Attempts",genAttempts,50,3000);
            EditorGUILayout.EndHorizontal();
            if(GUILayout.Button("Generate drafts (may take minutes)"))Run(()=>
            {
                var q=new SupermarketRush.Core.Generation.GenerateRequest{Intent=genIntent,Timing=GenTimings[genTiming]=="auto"?"auto":GenTimings[genTiming],
                    TimedIntent=timerIntent,Seed=(ulong)Math.Max(1,genSeed),Attempts=genAttempts,Want=3};
                try{generated=SupermarketRush.Core.Generation.DesignIntentGenerator.Generate(q,(stage,i,n)=>
                    !EditorUtility.DisplayCancelableProgressBar("Generating "+genIntent,stage+" "+i+"/"+n,n==0?0:(float)i/n));}
                finally{EditorUtility.ClearProgressBar();}
                if(generated.Count==0)throw new InvalidOperationException("No draft passed the gates: try another seed, more attempts or another timing.");
            });
            if(generated!=null)foreach(var g in generated)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(g.Level.name+"  quality "+g.Quality.ToString("0.00"));
                if(GUILayout.Button("Load as draft",GUILayout.Width(110)))Run(()=>{draft=new LevelDraft(g.Level);Clear();});
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.HelpBox(g.Rationale??"",MessageType.None);
            }
        }
        private string MoveText(Move m)=>"("+m.r1+","+m.c1+") ↔ ("+m.r2+","+m.c2+")";
        private void OnGUI()
        {
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Supermarket Rush — Level Authoring",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Draft only. Original fixtures are not overwritten. Edit → Validate → Simulate → Analyze → Export.",MessageType.Info);
            if(catalog!=null)
            {
                int i=EditorGUILayout.Popup("Load fixture",fixtureIndex,catalog.levels.Select(fixture=>fixture.id+" — "+fixture.name).ToArray());
                if(i!=fixtureIndex&&EditorUtility.DisplayDialog("Replace current draft?","Unsaved changes will be discarded.","Load","Cancel"))LoadFixture(i);
            }
            if(GUILayout.Button("Import draft JSON"))
            {
                string path=EditorUtility.OpenFilePanel("Import Unity draft JSON","","json");
                if(!string.IsNullOrEmpty(path))Run(()=>{
                    var imported=JsonUtility.FromJson<Level>(File.ReadAllText(path));
                    RuleEngine.Validate(imported);
                    if(imported.rivalEvents!=null&&imported.rivalEvents.Length>1)throw new ArgumentException("One rival event only.");
                    draft=new LevelDraft(imported);Clear();
                });
            }
            DrawGenerator();
            if(draft==null){EditorGUILayout.HelpBox(notice,MessageType.Warning);EditorGUILayout.EndScrollView();return;}
            var l=draft.Snapshot();
            EditorGUILayout.Space();
            using(new EditorGUI.DisabledScope(draft.IsPlaying))
            {
                EditorGUI.BeginChangeCheck();
                int id=EditorGUILayout.IntField("ID",l.id);
                string name=EditorGUILayout.TextField("Name",l.name);
                string intent=EditorGUILayout.TextField("Design intent",l.designIntent);
                if(EditorGUI.EndChangeCheck())Edit(()=>draft.SetIdentity(id,name,intent));
                EditorGUI.BeginChangeCheck();
                int rows=EditorGUILayout.IntSlider("Rows",l.rows,4,8),cols=EditorGUILayout.IntSlider("Columns",l.columns,4,8);
                if(EditorGUI.EndChangeCheck())Edit(()=>draft.Resize(rows,cols));
                EditorGUILayout.LabelField("Shopping list",EditorStyles.boldLabel);
                foreach(char item in RuleEngine.Items)
                {
                    int count=l.goals.FirstOrDefault(g=>g.item==item.ToString())?.count??0;
                    int value=EditorGUILayout.IntSlider(item.ToString(),count,0,64);
                    if(value!=count)Edit(()=>draft.SetGoal(item,value));
                }
                var e=l.rivalEvents.FirstOrDefault();
                EditorGUI.BeginChangeCheck();
                bool enabled=EditorGUILayout.Toggle("Rival event",e!=null);
                int trigger=EditorGUILayout.IntSlider("Trigger turn",e?.triggerTurn??0,0,64);
                bool timedEvent=RuleEngine.IsTimed(e);
                int countdown=EditorGUILayout.IntSlider(timedEvent?"Move floor (0 = true timer)":"Countdown",e?.countdown??2,timedEvent?0:1,64);
                int capacity=EditorGUILayout.IntSlider("Grab capacity",e?.capacity??1,1,64);
                int target=EditorGUILayout.Popup("Target",Math.Max(0,RuleEngine.Items.IndexOf(e==null?'M':e.target[0])),RuleEngine.Items.Select(c=>c.ToString()).ToArray());
                if(EditorGUI.EndChangeCheck())Edit(()=>draft.SetRival(enabled,trigger,countdown,RuleEngine.Items[target],capacity));
                if(e!=null)
                {
                    // Rival Trigger Mode. For timed modes "Countdown" is the move floor F counted from activation.
                    EditorGUI.BeginChangeCheck();
                    int mode=EditorGUILayout.Popup("Rival trigger mode",Math.Max(0,Array.IndexOf(Modes,RuleEngine.IsTimed(e)?e.mode:RivalMode.Turn)),Modes);
                    float seconds=e.timerSeconds;int expiry=0,item=0,count=e.activateCount;
                    if(mode>0)
                    {
                        seconds=EditorGUILayout.Slider("Timer (active seconds)",Mathf.Max(RivalMode.MinSeconds,e.timerSeconds),RivalMode.MinSeconds,RivalMode.MaxSeconds);
                        expiry=EditorGUILayout.Popup("On time out",e.expiry==RivalMode.Immediate?1:0,Expiries);
                    }
                    if(mode==2)
                    {
                        item=EditorGUILayout.Popup("Activate after collecting",Math.Max(0,RuleEngine.Items.IndexOf(string.IsNullOrEmpty(e.activateItem)?l.goals[0].item[0]:e.activateItem[0])),RuleEngine.Items.Select(c=>c.ToString()).ToArray());
                        count=EditorGUILayout.IntSlider("Activation count",Math.Max(1,e.activateCount),1,64);
                    }
                    if(EditorGUI.EndChangeCheck())Edit(()=>draft.SetRivalTimer(Modes[mode],Mathf.Round(seconds*2)/2,Expiries[expiry],RuleEngine.Items[item],count));
                    EditorGUILayout.BeginHorizontal();
                    timerIntent=(TimedIntent)EditorGUILayout.EnumPopup("Timer intent",timerIntent);
                    if(GUILayout.Button("Suggest timer"))Run(()=>timerAdvice=draft.RecommendTimer(timerIntent));
                    using(new EditorGUI.DisabledScope(timerAdvice==null||!timerAdvice.UseTimer))
                        if(GUILayout.Button("Apply"))Edit(()=>{draft.ApplyRecommendation(timerAdvice);timerAdvice=null;});
                    EditorGUILayout.EndHorizontal();
                    if(timerAdvice!=null)EditorGUILayout.HelpBox(timerAdvice.Rationale+"\n(Bot simulation under hypothetical speed profiles, not player data.)",
                        timerAdvice.UseTimer?MessageType.Info:MessageType.Warning);
                }
                palette=GUILayout.Toolbar(palette,Palette.Select(c=>c.ToString()).ToArray());
                zoneMode=EditorGUILayout.Toggle("Paint Red Zone (toggle)",zoneMode);
                EditorGUILayout.BeginHorizontal();
                if(GUILayout.Button("Settle gravity"))Edit(draft.ApplyGravity);
                using(new EditorGUI.DisabledScope(!draft.CanUndoEdit))if(GUILayout.Button("Undo edit"))Edit(draft.UndoEdit);
                EditorGUILayout.EndHorizontal();
            }
            l=draft.Snapshot();
            string board=draft.Current?.Board??string.Concat(l.board);
            if(frameIndex>=0&&draft.LastTurn!=null&&frameIndex<draft.LastTurn.Frames.Count)
                board=draft.LastTurn.Frames[frameIndex].Board;
            var events=draft.IsPlaying?RuleEngine.Warnings(l,draft.Current):l.rivalEvents;
            var zone=events.SelectMany(e=>e.zone).Select(p=>RuleEngine.Index(l,p.row,p.column)).ToHashSet();
            EditorGUILayout.LabelField(draft.IsPlaying?"Simulation board":"Draft board",EditorStyles.boldLabel);
            for(int r=0;r<l.rows;r++)
            {
                EditorGUILayout.BeginHorizontal();
                for(int c=0;c<l.columns;c++)
                {
                    int index=r*l.columns+c;
                    Color old=GUI.backgroundColor;
                    GUI.backgroundColor=index==selected?Color.yellow:zone.Contains(index)?new Color(1,.48f,.48f):Color.white;
                    if(GUILayout.Button(board[index].ToString(),GUILayout.Height(36)))
                    {
                        int row=r+1,col=c+1;
                        if(!draft.IsPlaying)Edit(()=>{if(zoneMode)draft.ToggleZone(row,col);else draft.SetCell(row,col,Palette[palette]);});
                        else if(frameIndex<0)Tap(index,l);
                    }
                    GUI.backgroundColor=old;
                }
                EditorGUILayout.EndHorizontal();
            }
            if(draft.IsPlaying)
            {
                var s=draft.Current;
                EditorGUILayout.LabelField("Turn "+s.Turn+" | "+s.Outcome+" | AI stolen "+s.Stolen+" | "+s.Reason);
                EditorGUILayout.LabelField("Remaining: "+string.Join("  ",s.Remaining.Select(p=>p.Key+":"+p.Value)));
                foreach(var e in RuleEngine.Warnings(l,s))EditorGUILayout.LabelField("Rival "+e.target+" ×"+e.capacity+(RuleEngine.IsTimed(e)?" — timer "+e.timerSeconds+"s, simulated as expired: grab after ":" in ")+RuleEngine.FloorMovesLeft(l,s,e)+" turns");
                EditorGUILayout.BeginHorizontal();
                if(GUILayout.Button("Reset simulation"))Run(()=>{draft.Start();Clear();});
                using(new EditorGUI.DisabledScope(!draft.CanUndoMove))if(GUILayout.Button("Undo move"))Run(()=>{draft.UndoMove();Clear();});
                if(GUILayout.Button("Stop"))Run(()=>{draft.Stop();Clear();});
                EditorGUILayout.EndHorizontal();
                if(draft.LastTurn!=null)
                {
                    var frames=draft.LastTurn.Frames;
                    frameIndex=EditorGUILayout.IntSlider("Trace (-1 = stable)",frameIndex,-1,frames.Count-1);
                    if(frameIndex>=0){var f=frames[frameIndex];EditorGUILayout.LabelField(f.Kind+" / "+f.Source+" / "+f.Cells.Length+" cells");}
                }
                using(new EditorGUI.DisabledScope(s.Outcome!=Outcome.Win))
                    if(GUILayout.Button("Capture winning replay"))Run(draft.CaptureWinningReplay);
            }
            else
            {
                EditorGUILayout.BeginHorizontal();
                if(GUILayout.Button("Validate"))Run(()=>{draft.Validate();EditorUtility.DisplayDialog("Validation","Board and configuration valid.","OK");});
                if(GUILayout.Button("Start simulation"))Run(()=>{draft.Start();Clear();});
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.Space();
            budget=EditorGUILayout.IntSlider("Analysis state budget",budget,100,100000);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Solve"))Run(()=>solved=draft.Solve(budget));
            if(GUILayout.Button("Analyze branches"))Run(()=>analysis=draft.Analyze(budget));
            EditorGUILayout.EndHorizontal();
            if(solved!=null)
            {
                EditorGUILayout.LabelField("Solver: "+solved.Status+" | states "+solved.States+" | min "+(solved.MinMoves?.ToString()??"—"));
                if(solved.Solution!=null)
                {
                    EditorGUILayout.LabelField(string.Join("  ",solved.Solution.Select(MoveText)),EditorStyles.wordWrappedLabel);
                    using(new EditorGUI.DisabledScope(!draft.IsPlaying||solved.Solution.Length==0))
                        if(GUILayout.Button("Play first solution move"))Run(()=>{draft.Play(solved.Solution[0]);Clear();});
                }
            }
            if(analysis!=null)
            {
                EditorGUILayout.LabelField("Winning / losing / unknown: "+analysis.WinningFirstMoves+" / "+analysis.LosingFirstMoves+" / "+analysis.UnknownFirstMoves);
                EditorGUILayout.LabelField("Threat "+(analysis.Threat?.ToString()??"—")+" | safe moves "+(analysis.MinSafeMoves?.ToString()??"—")+" | margin "+(analysis.RescueMargin?.ToString()??"—"));
                foreach(var b in analysis.Branches)EditorGUILayout.LabelField(MoveText(b.Move)+"  "+b.Status+"  remaining moves "+(b.MinMovesAfter?.ToString()??"—"));
            }
            using(new EditorGUI.DisabledScope(draft.IsPlaying))
                if(GUILayout.Button("Evaluate difficulty and 5 bot profiles"))
                    Run(()=>difficulty=DifficultyControl.Evaluate(draft.Snapshot(),budget));
            if(difficulty!=null)
            {
                EditorGUILayout.HelpBox("Exact policy probabilities (uniform tie-break). Not human win rates. Turns/stolen are partial expectations if search is incomplete.",MessageType.Info);
                EditorGUILayout.LabelField("Opening trap ratio: "+(difficulty.TrapRatio?.ToString("P1")??"unknown"));
                foreach(var bot in difficulty.Bots)
                {
                    EditorGUILayout.LabelField(bot.Profile+" | win "+bot.Win.ToString("P1")+" | unknown "+bot.Unknown.ToString("P1"));
                    EditorGUILayout.LabelField("  Stock loss "+bot.StockLoss.ToString("P1")+" | dead board "+bot.DeadBoardLoss.ToString("P1")+
                        " | turns "+bot.ExpectedTurns.ToString("F2")+" | stolen "+bot.ExpectedStolen.ToString("F2"),EditorStyles.wordWrappedLabel);
                }
                foreach(var flag in difficulty.Flags)EditorGUILayout.HelpBox(flag,MessageType.Warning);
            }
            if(GUILayout.Button("Export draft JSON (separate file)"))
            {
                Run(()=>{
                    draft.Validate();
                    string path=EditorUtility.SaveFilePanel("Export normalized Unity level draft","","level-"+l.id+"-draft","json");
                    if(string.IsNullOrEmpty(path))return;
                    if(File.Exists(path))throw new IOException("Choose a new filename; existing files are protected.");
                    File.WriteAllText(path,JsonUtility.ToJson(draft.Snapshot(),true));
                });
            }
            if(!string.IsNullOrEmpty(notice))EditorGUILayout.HelpBox(notice,MessageType.Warning);
            EditorGUILayout.EndScrollView();
        }

        private void Tap(int index,Level l)
        {
            if(selected<0){selected=index;return;}
            int from=selected;selected=-1;
            if(from==index)return;
            Run(()=>{
                var result=draft.Play(new Move(from/l.columns+1,from%l.columns+1,index/l.columns+1,index%l.columns+1));
                Clear();
                if(!result.Valid)EditorUtility.DisplayDialog("Invalid swap","No match; turn unchanged.","OK");
            });
        }
    }
}
