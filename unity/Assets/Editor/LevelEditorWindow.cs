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
        private int fixtureIndex, palette, selected=-1, frameIndex=-1, eventIndex;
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
        private int genTiming, genSeed=1, genAttempts=600, genEvents=1;
        private string genFollowUps="";
        private static readonly string[] GenTimings={RivalTiming.Turn,RivalTiming.Hybrid,RivalTiming.True,"auto"};
        private System.Collections.Generic.List<SupermarketRush.Core.Generation.GeneratedLevel> generated;
        private static readonly string[] Modes={RivalMode.Turn,RivalMode.Time,RivalMode.Triggered},Expiries={RivalMode.NextMove,RivalMode.Immediate};
        private const string Palette="TMCELS.";
        // FLASH SALE / Adaptive Zone authoring (ĐỀ XUẤT 12/12/2026).
        private string saleText;private int saleOverflow,saleVisibility,saleRescue;private bool altZonePaint;
        private SaleReport saleReport;private string zoneAdvice,slotAdvice;
        private static readonly string[] ZoneModes={ZoneMode.Fixed,ZoneMode.Shrink,ZoneMode.Replenish,ZoneMode.Relocate};

        [MenuItem("Supermarket Rush/Level Editor")]
        public static void Open()=>GetWindow<LevelEditorWindow>("Rush Level Editor");

        private void OnEnable()
        {
            try{catalog=LevelLoader.Load();try{catalog=LevelLoader.WithFlashSalePack(catalog);}catch(Exception){try{catalog=LevelLoader.WithTimeRivalPack(catalog);}catch(Exception){}}LoadFixture(0);}catch(Exception e){notice=e.Message;}
        }
        private void LoadFixture(int i)
        {
            fixtureIndex=i;draft=new LevelDraft(catalog.levels[i]);saleText=null;Clear();
        }
        private void Clear(){selected=-1;frameIndex=-1;solved=null;analysis=null;difficulty=null;timerAdvice=null;saleReport=null;zoneAdvice=null;slotAdvice=null;notice="";}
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
            // 1 = single-event drafts, N = N chained events, 0 = decided by the design intent.
            genEvents=EditorGUILayout.IntSlider(new GUIContent("Rival events (0 = auto)","0: Intro 1, Tension 2, Climax up to 3, each one must pass its own gates"),genEvents,0,4);
            if(genEvents!=1)genFollowUps=EditorGUILayout.TextField(new GUIContent("Follow-up timings","comma list for events #2..: turn, hybrid, true, triggered, auto (empty = turn for turn levels, else auto)"),genFollowUps);
            if(GUILayout.Button("Generate drafts (may take minutes)"))Run(()=>
            {
                var q=new SupermarketRush.Core.Generation.GenerateRequest{Intent=genIntent,Timing=GenTimings[genTiming]=="auto"?"auto":GenTimings[genTiming],
                    TimedIntent=timerIntent,Seed=(ulong)Math.Max(1,genSeed),Attempts=genAttempts,Want=3,Events=genEvents,
                    FollowUpTimings=string.IsNullOrWhiteSpace(genFollowUps)?null:genFollowUps.Split(',').Select(x=>x.Trim()).ToArray()};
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
                    draft=new LevelDraft(imported);saleText=null;Clear();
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
                // Rival events: any number, each with its own mode, activation, countdown, timer, capacity, target and zone.
                EditorGUILayout.LabelField("Rival events",EditorStyles.boldLabel);
                eventIndex=Mathf.Clamp(eventIndex,0,Math.Max(0,l.rivalEvents.Length-1));
                EditorGUILayout.BeginHorizontal();
                if(l.rivalEvents.Length>0)eventIndex=GUILayout.Toolbar(eventIndex,l.rivalEvents.Select((x,k)=>"#"+(k+1)+" "+x.target+" "+RuleEngine.Timing(x)).ToArray());
                if(GUILayout.Button("+ Add",GUILayout.Width(60)))Edit(()=>eventIndex=draft.AddRival(0,Math.Max(1,(l.rivalEvents.LastOrDefault()?.countdown??1)%4+1),'M',1));
                using(new EditorGUI.DisabledScope(l.rivalEvents.Length==0))
                    if(GUILayout.Button("Remove",GUILayout.Width(70)))Edit(()=>{draft.RemoveRival(eventIndex);eventIndex=Math.Max(0,eventIndex-1);});
                EditorGUILayout.EndHorizontal();
                var e=l.rivalEvents.Length>0?l.rivalEvents[eventIndex]:null;
                if(e!=null)
                {
                    int k=eventIndex;
                    EditorGUI.BeginChangeCheck();
                    int trigger=EditorGUILayout.IntSlider("Trigger turn (minimum)",e.triggerTurn,0,64);
                    bool timedEvent=RuleEngine.IsTimed(e);
                    int countdown=EditorGUILayout.IntSlider(timedEvent?"Move floor (0 = true timer)":"Countdown",e.countdown,timedEvent?0:1,64);
                    int capacity=EditorGUILayout.IntSlider("Grab capacity",e.capacity,1,64);
                    int target=EditorGUILayout.Popup("Target",Math.Max(0,RuleEngine.Items.IndexOf(e.target[0])),RuleEngine.Items.Select(c=>c.ToString()).ToArray());
                    if(EditorGUI.EndChangeCheck())Edit(()=>draft.SetRival(k,trigger,countdown,RuleEngine.Items[target],capacity));
                    if(k>0)
                    {
                        // Activation chain: wait for an earlier event to resolve, then rest moves (keeps timers sequential).
                        EditorGUI.BeginChangeCheck();
                        int after=EditorGUILayout.Popup("Starts after",e.after,new[]{"(no chain: trigger turn only)"}.Concat(Enumerable.Range(1,k).Select(j=>"#"+j+" resolves")).ToArray());
                        int rest=after>0?EditorGUILayout.IntSlider("Rest (moves)",e.rest,0,64):0;
                        if(EditorGUI.EndChangeCheck())Edit(()=>draft.SetRivalChain(k,after,rest));
                    }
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
                    if(EditorGUI.EndChangeCheck())Edit(()=>draft.SetRivalTimer(k,Modes[mode],Mathf.Round(seconds*2)/2,Expiries[expiry],RuleEngine.Items[item],count));
                    EditorGUILayout.BeginHorizontal();
                    timerIntent=(TimedIntent)EditorGUILayout.EnumPopup("Timer intent",timerIntent);
                    if(GUILayout.Button("Suggest timer #"+(k+1)))Run(()=>timerAdvice=draft.RecommendTimer(k,timerIntent));
                    using(new EditorGUI.DisabledScope(timerAdvice==null||!timerAdvice.UseTimer))
                        if(GUILayout.Button("Apply"))Edit(()=>{draft.ApplyRecommendation(timerAdvice);timerAdvice=null;});
                    EditorGUILayout.EndHorizontal();
                    if(timerAdvice!=null)EditorGUILayout.HelpBox("Event #"+(timerAdvice.EventIndex+1)+": "+timerAdvice.Rationale+"\n(Bot simulation under hypothetical speed profiles, not player data.)",
                        timerAdvice.UseTimer?MessageType.Info:MessageType.Warning);
                    // Adaptive Red Zone: what the zone becomes when cells are SOLD OUT before the announcement. The
                    // zone is fixed for the whole countdown once announced; it never grows and never targets SOLD OUT.
                    EditorGUI.BeginChangeCheck();
                    int zm=EditorGUILayout.Popup("Zone mode",Math.Max(0,Array.IndexOf(ZoneModes,string.IsNullOrEmpty(e.zoneMode)?ZoneMode.Fixed:e.zoneMode)),ZoneModes);
                    if(EditorGUI.EndChangeCheck())Edit(()=>draft.SetZoneMode(k,ZoneModes[zm]));
                    if(e.zoneMode==ZoneMode.Relocate)altZonePaint=EditorGUILayout.Toggle("Paint alternative zone (blue)",altZonePaint);else altZonePaint=false;
                    if(GUILayout.Button("Compare zone modes for #"+(k+1)))
                        Run(()=>{var z=draft.RecommendZone(k,budget*4);zoneAdvice=string.Join("\n",z.All.Select(x=>x.Mode+": "+x.Status+" min "+(x.MinMoves?.ToString()??"—")+
                            " | lost at announce "+x.LostShare.ToString("P0")+" | sure miss "+x.EmptyThreatShare.ToString("P0")+" | adapted "+x.AdaptedShare.ToString("P0")+
                            " | Lookahead "+x.LookaheadWin.ToString("P0")))+"\nRecommendation: "+z.Why;});
                    if(zoneAdvice!=null)EditorGUILayout.HelpBox(zoneAdvice+"\n(Exact graph + bot distributions, not player data.)",MessageType.Info);
                }
                // FLASH SALE: finite restock waves after the valid move that reaches the turn (after the rival).
                EditorGUILayout.LabelField("FLASH SALE",EditorStyles.boldLabel);
                if(saleText==null){saleText=SaleAnalysis.FormatWaves(l);saleOverflow=l.saleOverflow==SaleRule.Discard?1:0;saleVisibility=l.saleVisibility==SaleRule.Items?1:0;saleRescue=l.saleRescue==SaleRule.RescueEarly?1:0;}
                saleText=EditorGUILayout.TextField(new GUIContent("Waves","T<turn> c<column>:<items>, waves split by |, first item lands lowest. Empty = no sale."),saleText);
                saleOverflow=EditorGUILayout.Popup("Overflow",saleOverflow,new[]{"carry to next wave","discard"});
                saleVisibility=EditorGUILayout.Popup("Tracker shows",saleVisibility,new[]{"moves + waves left","moves + waves + item types"});
                saleRescue=EditorGUILayout.Popup(new GUIContent("If no move before SALE","Off: a dead board loses (design the level so it cannot happen; see DEADLOCK_BEFORE_SALE). Early: the next wave arrives at once, announced on the tracker; check WIN_NEEDS_DEADLOCK."),saleRescue,new[]{"lose (default)","SALE arrives early (rescue)"});
                EditorGUILayout.BeginHorizontal();
                if(GUILayout.Button("Apply SALE"))Edit(()=>draft.SetSale(saleText,saleOverflow==1?SaleRule.Discard:SaleRule.Carry,saleVisibility==1?SaleRule.Items:SaleRule.Count,saleRescue==1?SaleRule.RescueEarly:null));
                if(GUILayout.Button("Analyze SALE (vs no SALE)"))Run(()=>saleReport=draft.AnalyzeSale(budget*4));
                if(GUILayout.Button("Suggest progression slot"))Run(()=>{
                    var order=catalog.levels.Select(x=>SupermarketRush.Core.Generation.ProgressionDirector.Profile(x,null,budget,budget)).ToList();
                    var s=SupermarketRush.Core.Generation.ProgressionDirector.SuggestSlot(order,SupermarketRush.Core.Generation.ProgressionDirector.Profile(draft.Snapshot(),null,budget,budget));
                    slotAdvice="Slot "+s.Slot+" of "+(order.Count+1)+": "+s.Why;});
                EditorGUILayout.EndHorizontal();
                if(RuleEngine.HasSale(l))EditorGUILayout.LabelField("Supply on the way: "+string.Join("  ",RuleEngine.SaleSupply(l,draft.Current??RuleEngine.Start(l)).Select(p=>p.Key+":"+p.Value)));
                if(saleReport!=null)
                {
                    var r=saleReport;
                    string Bots(Func<BotProfile,BotReport> pick)=>string.Join("  ",new[]{BotProfile.Random,BotProfile.Greedy,BotProfile.Objective,BotProfile.Lookahead}.Select(p=>p+" "+(pick(p)?.Win??0).ToString("P0")));
                    EditorGUILayout.HelpBox(r.Status+" | states "+r.States+" | min "+(r.MinMoves?.ToString()??"—")+" | complexity "+r.MechanicComplexity.ToString("0.0")+
                        "\nWithout SALE: "+(r.SolvableWithoutSale?"solvable (min "+r.MinMovesWithoutSale+")":"unsolvable")+" | waves needed "+r.WavesNeeded+
                        "\nWinning openings "+r.WinningFirstMoveRatio.ToString("P0")+" | meaningful choice "+r.MeaningfulChoiceRate.ToString("P0")+" | cascade moves "+r.CascadeMoveShare.ToString("P0")+
                        "\nPost-sale solvability "+r.PostSaleSolvability.ToString("P0")+" | restock cascade "+r.SaleCascadeRate.ToString("P0")+" | deadlock sale "+r.DeadlockSaleRate.ToString("P0")+" | stuck before sale "+r.DeadlockBeforeSaleRate.ToString("P0")+(r.RescueOnly?" | WIN NEEDS DEADLOCK":"")+
                        "\nBehind on stock "+r.BehindShare.ToString("P0")+" | comeback "+r.ComebackPotential.ToString("P0")+" | restock into red zone "+r.IntoZoneRate.ToString("P0")+" (rival's own item "+r.FreshTargetIntoZoneRate.ToString("P0")+")"+(r.WinBeforeRival?" | WIN POSSIBLE BEFORE THE RIVAL ACTS":"")+
                        "\nBots with SALE: "+Bots(r.Bot)+"\nBots without:   "+Bots(r.BotNoSale)+
                        (r.Flags.Length>0?"\nFlags: "+string.Join(", ",r.Flags):"")+"\n(Exact graph + bot distributions, not human win rates.)",
                        r.Flags.Length>0?MessageType.Warning:MessageType.Info);
                }
                if(slotAdvice!=null)EditorGUILayout.HelpBox(slotAdvice+"\n(Difficulty = bot proxy, not player data.)",MessageType.Info);
                palette=GUILayout.Toolbar(palette,Palette.Select(c=>c.ToString()).ToArray());
                zoneMode=EditorGUILayout.Toggle("Paint Red Zone of #"+(eventIndex+1)+" (toggle)",zoneMode);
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
            var zone=(draft.IsPlaying?events.SelectMany(e=>RuleEngine.Zone(l,draft.Current,e)):events.SelectMany(e=>e.zone).Select(p=>RuleEngine.Index(l,p.row,p.column))).ToHashSet();
            // Editing: the selected event's zone is solid red, the other events' zones are pale, a relocate target blue.
            var mine=!draft.IsPlaying&&eventIndex<l.rivalEvents.Length?l.rivalEvents[eventIndex].zone.Select(p=>RuleEngine.Index(l,p.row,p.column)).ToHashSet():zone;
            var alt=!draft.IsPlaying&&eventIndex<l.rivalEvents.Length&&l.rivalEvents[eventIndex].altZone!=null?
                l.rivalEvents[eventIndex].altZone.Select(p=>RuleEngine.Index(l,p.row,p.column)).ToHashSet():new System.Collections.Generic.HashSet<int>();
            EditorGUILayout.LabelField(draft.IsPlaying?"Simulation board":"Draft board",EditorStyles.boldLabel);
            for(int r=0;r<l.rows;r++)
            {
                EditorGUILayout.BeginHorizontal();
                for(int c=0;c<l.columns;c++)
                {
                    int index=r*l.columns+c;
                    Color old=GUI.backgroundColor;
                    bool soldOut=draft.IsPlaying&&draft.Current.IsSoldOut(index);
                    GUI.backgroundColor=index==selected?Color.yellow:soldOut?Color.gray:alt.Contains(index)?new Color(.55f,.7f,1):
                        mine.Contains(index)?new Color(1,.48f,.48f):zone.Contains(index)?new Color(1,.8f,.8f):Color.white;
                    if(GUILayout.Button(soldOut?"✕":board[index].ToString(),GUILayout.Height(36)))
                    {
                        int row=r+1,col=c+1;
                        if(!draft.IsPlaying)Edit(()=>{if(altZonePaint)draft.ToggleAltZone(eventIndex,row,col);else if(zoneMode)draft.ToggleZone(eventIndex,row,col);else draft.SetCell(row,col,Palette[palette]);});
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
                if(RuleEngine.HasSale(l))
                {
                    string tracker=SupermarketRush.Presentation.FeelPlanner.SaleTracker(l,s);
                    EditorGUILayout.LabelField("SALE: "+(tracker.Length>0?tracker:"no wave left")+" | supply "+string.Join("  ",RuleEngine.SaleSupply(l,s).Select(p=>p.Key+":"+p.Value))+" | ✕ = SOLD OUT");
                }
                for(int ev=0;ev<l.rivalEvents.Length;ev++)if(RuleEngine.IsAdaptive(l.rivalEvents[ev]))
                    EditorGUILayout.LabelField("Zone #"+(ev+1)+" ("+l.rivalEvents[ev].zoneMode+") if announced now: "+string.Join(" ",RuleEngine.ZonePreview(l,s,ev).Select(i=>(i/l.columns+1)+","+(i%l.columns+1))));
                foreach(var e in RuleEngine.Warnings(l,s))EditorGUILayout.LabelField("Rival #"+(RuleEngine.EventIndex(l,e)+1)+" "+e.target+" ×"+e.capacity+(RuleEngine.IsTimed(e)?" — timer "+e.timerSeconds+"s, simulated as expired: grab after ":" in ")+RuleEngine.FloorMovesLeft(l,s,e)+" turns");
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
