using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core.EndlessRush;
using SupermarketRush.Mobile;
using SupermarketRush.Presentation;

namespace SupermarketRush.EditorTools
{
    // Runs only in an already-open Play Mode, on the explicit visual fixture, never production gameplay.
    public static class EndlessRushVisualSmoke
    {
        private static bool running;
        private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        private static T Get<T>(MobilePrototype app,string field)=>(T)typeof(MobilePrototype).GetField(field,Flags).GetValue(app);
        private static void Call(MobilePrototype app,string method)=>typeof(MobilePrototype).GetMethod(method,Flags).Invoke(app,null);
        private static void Require(bool condition,string message)
        {if(!condition)throw new InvalidOperationException("[Endless Rush visual smoke] "+message);}

        [MenuItem("Supermarket Rush/Endless Rush/Run visual fixture smoke (Play Mode)")]
        public static void Run()
        {
            if(running)return;
            var app=UnityEngine.Object.FindFirstObjectByType<MobilePrototype>();
            if(!Application.isPlaying||app==null)
            {Debug.LogWarning("Enter Play Mode and wait for the Main Map before starting Endless Rush visual smoke.");return;}
            var screen=Get<string>(app,"screen");
            if((screen!="map"&&screen!="endless-lobby")||Get<bool>(app,"busy")||
                Get<RectTransform>(app,"loadingView")!=null)
            {Debug.LogWarning("Start Endless Rush visual smoke only on the stable Main Map or Challenge lobby.");return;}
            running=true;app.StartCoroutine(Smoke(app,screen));
        }
        private static int Stock(EndlessSnapshot s)=>s.Board.Count(c=>c!=EndlessSnapshot.Empty);
        private static EndlessSnapshot Snapshot(MobilePrototype app)=>Get<EndlessSnapshot>(app,"erDisplayed");
        private static IEnumerator WaitStable(MobilePrototype app,HashSet<string> banners=null)
        {
            double deadline=Time.realtimeSinceStartupAsDouble+18;
            while(Get<bool>(app,"erBusy")||Get<int>(app,"erScoreShown")!=Get<int>(app,"erScoreTarget"))
            {
                Require(Time.realtimeSinceStartupAsDouble<deadline,"timed out; keep Game View focused");
                var text=Get<TMP_Text>(app,"erFeedback");if(banners!=null&&text!=null&&!string.IsNullOrEmpty(text.text))banners.Add(text.text);
                yield return null;
            }
            yield return null;
        }
        private static RectTransform Cell(MobilePrototype app,int i)
            =>Get<RectTransform>(app,"erGrid").Find($"ER_CELL_R{i/7+1:00}_C{i%7+1:00}") as RectTransform;
        private static void CheckStableCells(MobilePrototype app)
        {
            var view=Snapshot(app);
            for(int i=0;i<49;i++)
            {
                var cell=Cell(app,i);Require(cell!=null,"missing cell "+i);
                var product=cell.Find("ER_PRODUCT").GetComponent<Image>();
                var stamp=cell.Find("ER_STAMP").GetComponent<Image>();
                bool empty=view.Board[i]==EndlessSnapshot.Empty;
                Require(product.enabled!=empty&&stamp.enabled==empty,"stable item/stamp mismatch at "+i);
            }
        }
        private static void CheckWarning(MobilePrototype app,int moves,IReadOnlyCollection<int> targets)
        {
            var s=Snapshot(app);
            Require(s.RaidMovesLeft==moves&&s.RaidCells.SequenceEqual(targets),"snapshot warning mismatch");
            for(int i=0;i<49;i++)
            {
                var badge=Cell(app,i).Find("ER_COUNT_BADGE");
                var image=badge.GetComponent<Image>();var label=badge.Find("ER_COUNT").GetComponent<TMP_Text>();
                Require(image.enabled==targets.Contains(i),"unexpected warning at "+i);
                var cell=Cell(app,i);bool warned=targets.Contains(i);
                foreach(string id in new[]{"ER_WARNING_HALO","ER_WARNING_NEON","ER_COUNT_RIM"})
                    Require(cell.Find(id).GetComponent<Image>().enabled==warned,"reference neon mismatch "+id+" at "+i);
                if(targets.Contains(i))Require(label.text==moves.ToString()&&label.gameObject.activeSelf,"bad countdown at "+i);
            }
        }
        private static IEnumerator Smoke(MobilePrototype app,string previousScreen)
        {
            var feel=Get<FeelSettings>(app,"feel");bool prior=feel.reducedMotion;
            const string best="rush.endless.best.v1",tutorial="rush.endless.tutorial.v1",saleTutorial="rush.endless.sale-tutorial.v1";
            var keys=new[]{best,tutorial,saleTutorial};
            var saved=keys.Select(k=>PlayerPrefs.HasKey(k)?(int?)PlayerPrefs.GetInt(k):null).ToArray();
            try
            {
                foreach(string id in new[]{"ER_BG_01","ER_GAME_TITLE_01","ER_LOBBY_BG_01","ER_LOBBY_HERO_SPORT_01","ER_BOARD_FRAME_01","ER_HUD_SCORE_01","ITEM_01","ITEM_02","ITEM_11","ITEM_12","HAND_02",
                    "BOARD_SOLD_OUT_01","FLASH_SALE_BODY_GOLD","VFX_SALE_ACTIVATION_BURST","VFX_SALE_REFILL_STREAK","VFX_SALE_ENERGY_TRAIL","VFX_SALE_SPARKLE","FX_COMBO"})
                    Require(VisualSlot.Find(id)!=null,"missing imported sprite "+id);
                foreach(bool reduced in new[]{false,true})
                {
                    feel.reducedMotion=reduced;Call(app,"StartEndlessPreview");yield return null;Canvas.ForceUpdateCanvases();Call(app,"ERCloseOverlay");
                    var grid=Get<RectTransform>(app,"erGrid");
                    Require(grid.childCount==50&&grid.rect.width>0&&Mathf.Abs(grid.rect.width-grid.rect.height)<.5f,"grid geometry (49 cells + input)");
                    CheckStableCells(app);
                    int[] targets={8,19,31,41};Call(app,"ERAdvancePreview");CheckWarning(app,2,targets);
                    Call(app,"ERAdvancePreview");CheckWarning(app,1,targets);
                    int beforeRaid=Stock(Snapshot(app));
                    Call(app,"ERAdvancePreview");yield return WaitStable(app);
                    Require(Stock(Snapshot(app))==beforeRaid-4&&Snapshot(app).RaidMovesLeft==0,"raid must remove exactly four fixture items");
                    CheckStableCells(app);int beforeSale=Stock(Snapshot(app));int beforeScore=Snapshot(app).Score;
                    Call(app,"ERAdvancePreview");yield return WaitStable(app);
                    Require(Stock(Snapshot(app))==beforeSale+Math.Min(12,49-beforeSale)&&Snapshot(app).SaleCharge==0,"refill quantity/charge");
                    Require(Snapshot(app).Score==beforeScore,"sale fixture should not alter score");
                    CheckStableCells(app);var banners=new HashSet<string>();
                    Call(app,"ERAdvancePreview");yield return WaitStable(app,banners);
                    Require(Snapshot(app).Score==5250&&Snapshot(app).SaleCharge==1,"seven-wave fixture score / charge");
                    Require(Get<bool>(app,"erRecordShown")&&Get<TMP_Text>(app,"erScore").text==5250.ToString("N0"),"record/count-up must settle exactly");
                    if(!reduced)for(int wave=2;wave<=7;wave++)Require(banners.Contains("COMBO x"+wave+"!"),"missing combo x"+wave);
                    CheckStableCells(app);Call(app,"ERAdvancePreview");
                    Require(Get<string>(app,"screen")=="endless-result"&&Snapshot(app).IsOver,"result fixture not reached");
                }
                for(int i=0;i<keys.Length;i++)
                    Require((PlayerPrefs.HasKey(keys[i])?(int?)PlayerPrefs.GetInt(keys[i]):null)==saved[i],"preview wrote PlayerPrefs "+keys[i]);
                Debug.Log("[Endless Rush visual smoke] PASS: two motion modes, responsive 49-cell grid, warning positions, Raid/Sale, x2-x7, best/score, result, no preview saves.");
            }
            finally
            {
                feel.reducedMotion=prior;
                if(app!=null){if(previousScreen=="map")Call(app,"ShowLevelMap");else Call(app,"ShowEndlessLobby");}
                running=false;
            }
        }
    }
}
