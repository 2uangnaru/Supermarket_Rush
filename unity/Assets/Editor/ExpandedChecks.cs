using UnityEditor;
using UnityEngine;
using SupermarketRush.Core;
using SupermarketRush.Checks;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    public static class ExpandedChecks
    {
        [MenuItem("Supermarket Rush/Run Expanded Unit Checks")]
        public static void Run()
        {
            // The experimental timed-rival pack is checked when present; it never changes the 15 approved levels.
            var file=Resources.Load<TextAsset>("TimeRivalLevels");
            var pack=file==null?null:JsonUtility.FromJson<LevelCatalog>(file.text);
            var sale=Resources.Load<TextAsset>("FlashSaleLevels");
            var salePack=sale==null?null:JsonUtility.FromJson<LevelCatalog>(sale.text);
            // Default run: the 50-level journey (23/12/2026).
            var journeyAsset=Resources.Load<TextAsset>(ProductionCatalog.Resource);
            if(journeyAsset==null)throw new System.InvalidOperationException("Default run catalog missing");
            var journey=JsonUtility.FromJson<LevelCatalog>(journeyAsset.text);var journeyMeta=JsonUtility.FromJson<CatalogMeta>(journeyAsset.text);
            JourneyChecks.Run(journey,journeyMeta,LevelLoader.Load(),message=>Debug.Log(message));
            // Item Director: the products of levels 31-50 were chosen automatically.
            ItemDirectorChecks.Run(journey,journeyMeta,message=>Debug.Log(message));
            // First-launch intro: who sees it and the SALE sign geometry; its assets load.
            IntroChecks.Run(message=>Debug.Log(message));
            if(Resources.Load<UnityEngine.Video.VideoClip>("Video/"+SupermarketRush.Presentation.IntroPlan.Video)==null||Resources.Load<Sprite>("Visuals/"+SupermarketRush.Presentation.IntroPlan.Sign)==null||
                Resources.Load<Sprite>("Visuals/"+SupermarketRush.Presentation.IntroPlan.Poster)==null||Resources.Load<Shader>("Visuals/"+SupermarketRush.Presentation.IntroPlan.Grade)==null||
                Resources.Load<AudioClip>("Audio/"+SupermarketRush.Presentation.IntroPlan.Sound)==null)throw new System.InvalidOperationException("Intro asset missing");
            // First-time lessons on Level 1 and Level 4; their art loads.
            TutorialChecks.Run(journey,message=>Debug.Log(message));
            foreach(var id in new[]{SupermarketRush.Presentation.TutorialPlan.Hand,SupermarketRush.Presentation.TutorialPlan.Bubble,SupermarketRush.Presentation.TutorialPlan.Ring})
                if(Resources.Load<Sprite>("Visuals/"+id)==null)throw new System.InvalidOperationException("Tutorial asset missing: "+id);
            if(Resources.Load<Shader>("Visuals/"+SupermarketRush.Presentation.TutorialPlan.Dim)==null)throw new System.InvalidOperationException("Tutorial shader missing");
            // Boosters: rules on the 50 levels; their art loads.
            BoosterChecks.Run(journey,message=>Debug.Log(message));
            CoinChecks.Run(journey,message=>Debug.Log(message));
            foreach(var id in new[]{SupermarketRush.Presentation.VisualIds.BoosterLocked,SupermarketRush.Presentation.VisualIds.BoosterCount,SupermarketRush.Presentation.VisualIds.Coin,SupermarketRush.Presentation.VisualIds.CoinPill})
                if(Resources.Load<Sprite>("Visuals/"+id)==null)throw new System.InvalidOperationException("Booster or coin asset missing: "+id);
            // Endless Rush engine, and the factory the UI starts a run through.
            EndlessRushChecks.Run(new[]{journey,LevelLoader.Load()},message=>Debug.Log(message));
            SupermarketRush.Core.EndlessRush.EndlessRushBinding.Register();
            var rush=SupermarketRush.Core.EndlessRush.EndlessRushProvider.IsReady?SupermarketRush.Core.EndlessRush.EndlessRushProvider.Create(7,1200):null;
            if(rush==null||rush.Current.BestAtStart!=1200||rush.Current.IsOver)throw new System.InvalidOperationException("Endless Rush factory not registered");
            // Generator V5.0 progression (the previous default run, still playable) and its metadata.
            var production=Resources.Load<TextAsset>(ProductionCatalog.PreviousResource);
            var productionCatalog=production==null?null:JsonUtility.FromJson<LevelCatalog>(production.text);
            var productionMeta=production==null?null:JsonUtility.FromJson<CatalogMeta>(production.text);
            UnitChecks.Run(LevelLoader.Load(),pack,salePack,productionCatalog,productionMeta,message=>Debug.Log(message));
            // Generator V5.1/V5.2 candidate catalogs (never the default run): fixtures outside Assets, read from the repository.
            var fixtures=System.IO.Path.Combine(Application.dataPath,"../../tests/fixtures");
            foreach(var fx in GeneratorV5Checks.GeneratorFixtures)
                if(!System.IO.File.Exists(System.IO.Path.Combine(fixtures,fx.file)))throw new System.IO.FileNotFoundException("Generator fixture missing: "+fx.file);
            GeneratorV5Checks.RunGeneratorFixtures(f=>{var p=System.IO.Path.Combine(fixtures,f);return System.IO.File.Exists(p)?System.IO.File.ReadAllText(p):null;},
                t=>JsonUtility.FromJson<LevelCatalog>(t),t=>JsonUtility.FromJson<CatalogMeta>(t),message=>Debug.Log(message));
            // Difficulty badge contract on the catalogs Unity really ships (Resources), plus the runtime resolver itself.
            var candidateAsset=Resources.Load<TextAsset>(ProductionCatalog.CandidateResource);
            var candidateCatalog=candidateAsset==null?null:JsonUtility.FromJson<LevelCatalog>(candidateAsset.text);
            var candidateMeta=candidateAsset==null?null:JsonUtility.FromJson<CatalogMeta>(candidateAsset.text);
            if(productionCatalog==null||candidateCatalog==null)throw new System.InvalidOperationException("Difficulty badge: production or candidate catalog missing");
            DifficultyBadgeChecks.Run(productionCatalog,productionMeta,candidateCatalog,candidateMeta,message=>Debug.Log(message));
            foreach(var (cat,catMeta) in new[]{(productionCatalog,productionMeta),(candidateCatalog,candidateMeta),(journey,journeyMeta)})
            foreach(var l in cat.levels)
            {
                var meta=catMeta.For(l.id);
                SupermarketRush.Presentation.DifficultyContract.TryParse(meta.measured,out var expected);
                var shown=SupermarketRush.Presentation.LevelDifficultyResolver.Resolve(l);
                if(shown!=expected||SupermarketRush.Presentation.DifficultyContract.CheckoutType(shown)!=l.GetDifficulty())
                    throw new System.InvalidOperationException("LevelDifficultyResolver L"+l.id+" shows "+shown+", measured "+meta.measured+", basket "+l.GetDifficulty());
            }
            Debug.Log("LevelDifficultyResolver PASS: "+(productionCatalog.levels.Length+candidateCatalog.levels.Length+journey.levels.Length)+" levels (Production V5.0 + Balanced V5.2 + Journey)");
            // INITIAL BOARD MUST BE FULL (20/12/2026): every catalog Unity ships, plus the Scale V5.2 candidate fixture.
            var scale=System.IO.File.ReadAllText(System.IO.Path.Combine(fixtures,"v5_2/ScaleV52.json"));
            var prototype=LevelLoader.Load();
            var activeCatalogs=new[]{("Prototype",prototype),("Time Rival pack",pack),("FLASH SALE pack",salePack),("Production V5.0",productionCatalog),("Journey 1-50",journey),
                ("Balanced V5.2",candidateCatalog),("Scale V5.2",JsonUtility.FromJson<LevelCatalog>(scale))};
            InitialBoardChecks.Run(activeCatalogs,message=>Debug.Log(message));
            // FLASH SALE charge analysis and gates (22/12/2026).
            ChargeChecks.Run(new[]{("Production V5.0",productionCatalog,productionMeta,"v5.0"),("Balanced V5.2",candidateCatalog,candidateMeta,"v5.2"),
                ("Scale V5.2",JsonUtility.FromJson<LevelCatalog>(scale),JsonUtility.FromJson<CatalogMeta>(scale),"v5.2")},message=>Debug.Log(message));
            RivalCountdownChecks.Run(activeCatalogs,productionCatalog,prototype,pack,message=>Debug.Log(message));
            // Fresh Market items (22/12/2026): registry, renaming invariance, planner determinism, schedules; sprites load.
            ItemChecks.Run(new[]{("Production V5.0",ItemChecks.Line((productionCatalog,productionMeta)),SupermarketRush.Core.Generation.ItemPlanner.ProductionV5),
                ("V5.2 line",ItemChecks.Line((candidateCatalog,candidateMeta),(JsonUtility.FromJson<LevelCatalog>(scale),JsonUtility.FromJson<CatalogMeta>(scale))),
                    SupermarketRush.Core.Generation.ItemPlanner.LineV52)},pack,message=>Debug.Log(message));
            foreach(var item in ItemCatalog.All)
            {
                var sprite=Resources.Load<Sprite>("Visuals/"+item.Visual);
                if(sprite==null||sprite.texture.width!=512||sprite.texture.height!=512||System.Math.Abs(sprite.pixelsPerUnit-100)>1e-3)
                    throw new System.InvalidOperationException("Item sprite "+item.Visual+" missing or not imported like ITEM_01");
            }
            Debug.Log("Item sprites PASS: "+ItemCatalog.All.Length+" ITEM sprites load at 512x512, 100 PPU");
        }
    }
}
