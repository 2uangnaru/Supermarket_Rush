#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core.EndlessRush;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        // Editor / Development-only Endless Rush tuning & QA panel.
        // Default erDebugConfig is null so production provider and automated smoke tests run unmodified.
        private EndlessRushConfig erDebugConfig;
        private int erDbgSaleThreshold=4, erDbgSaleItems=20, erDbgMinSaleItems=14, erDbgSalesPerStep=4;
        private int erDbgRaidItems=4, erDbgRaidPeriod=6, erDbgMinRaidPeriod=4;
        private bool erDbgCleanRestock=true;
        private string erDbgPresetName="DEFAULT (20-14 CLEAN)";

        private void ERBuildLobbyDebugButton()
        {
            var pill=ERPanelArt(erContent,"ER_LOBBY_DEBUG","ER_BTN_CREAM_01",ERSkin.CreamPlaque,.825f,.745f,.965f,.798f);
            pill.color=new Color32(255,222,126,255);
            pill.raycastTarget=true;
            var btn=pill.gameObject.AddComponent<Button>();btn.targetGraphic=pill;
            btn.onClick.AddListener(()=>{if(!busy&&!erBusy&&loadingView==null&&!appPaused&&appFocused)ERShowDebugModal();});
            var txt=ERCleanText(pill.rectTransform,"ER_LOBBY_DEBUG_TEXT","DBG",TypographyPresetId.SmallLabel,.08f,.10f,.92f,.90f,34f,ERChocolate);
            txt.fontStyle=FontStyles.Bold;
        }

        private void ERSyncDebugFieldsFromActive()
        {
            var cfg=erDebugConfig??EndlessRushConfig.Default;
            erDbgSaleThreshold=cfg.SaleThreshold;
            erDbgSaleItems=cfg.SaleItems;
            erDbgMinSaleItems=cfg.MinSaleItems;
            erDbgSalesPerStep=cfg.SalesPerStep;
            erDbgCleanRestock=cfg.CleanRestock;
            erDbgRaidItems=cfg.RaidItems;
            erDbgRaidPeriod=cfg.RaidPeriod;
            erDbgMinRaidPeriod=cfg.MinRaidPeriod;
        }

        private void ERApplyDebugPreset(string name,EndlessRushConfig config,bool restartNow)
        {
            erDebugConfig=config;
            erDbgPresetName=name;
            ERSyncDebugFieldsFromActive();
            if(restartNow&&screen=="endless-game")StartEndless();
            else ERShowDebugModal();
        }

        private void ERApplyDebugCustomAndRestart()
        {
            if(erDbgPresetName=="DEFAULT (20-14 CLEAN)")
            {
                erDebugConfig=null;
                StartEndless();
                return;
            }
            if(erDbgPresetName!="CUSTOM"&&erDebugConfig!=null)
            {
                StartEndless();
                return;
            }
            int minSale=Math.Min(erDbgMinSaleItems,erDbgSaleItems);
            int minPeriod=Math.Min(erDbgMinRaidPeriod,erDbgRaidPeriod);
            erDebugConfig=new EndlessRushConfig(
                saleThreshold:Mathf.Clamp(erDbgSaleThreshold,2,6),
                saleItems:Mathf.Clamp(erDbgSaleItems,12,EndlessSnapshot.Count),
                minSaleItems:Mathf.Clamp(minSale,10,Mathf.Clamp(erDbgSaleItems,12,EndlessSnapshot.Count)),
                salesPerStep:Mathf.Clamp(erDbgSalesPerStep,0,8),
                cleanRestock:erDbgCleanRestock,
                raidItems:Mathf.Clamp(erDbgRaidItems,0,4),
                firstRaid:Math.Max(EndlessRushConfig.WarningMoves+2,erDbgRaidPeriod+2),
                raidPeriod:Mathf.Clamp(erDbgRaidPeriod,3,9),
                minRaidPeriod:Mathf.Clamp(minPeriod,3,Mathf.Clamp(erDbgRaidPeriod,3,9)),
                raidsPerStep:3,
                headStartPercent:0);
            erDbgPresetName="CUSTOM";
            StartEndless();
        }

        private void ERShowDebugModal()
        {
            if(erDebugConfig==null&&erDbgPresetName=="DEFAULT (20-14 CLEAN)")ERSyncDebugFieldsFromActive();
            var card=ERModal("ER_DEBUG_MODAL",.68f,.08f,.08f);
            ERModalRibbonHeader(card,"ER_DEBUG_TITLE","ENDLESS TUNING",.895f,1.075f,54f);

            // Live status banner
            string statusLine=erDisplayed!=null
                ? $"PRESET: {erDbgPresetName}\nTURN {erDisplayed.Turn} | SCORE {erDisplayed.Score} | STOCK {erDisplayed.Board.Count(c=>c!=EndlessSnapshot.Empty)}/49 | SALE {erDisplayed.SaleCharge}/{erDisplayed.SaleThreshold}"
                : $"PRESET: {erDbgPresetName}\nApplies on next Endless Rush run";
            var infoBg=ERPanelArt(card,"ER_DBG_INFO","ER_SCORE_WELL_01",ERSkin.BrownWell,.08f,.775f,.92f,.872f);
            ERCleanText(infoBg.rectTransform,"ER_DBG_INFO_TEXT",statusLine,TypographyPresetId.SmallLabel,.04f,.08f,.96f,.92f,24f,new Color32(255,244,205,255),true);

            // 4 Quick Presets (2x2)
            ERDebugSmallButton(card,"ER_DBG_PRE_DEF","DEFAULT 20-14",.08f,.695f,.49f,.760f,()=>ERApplyDebugPreset("DEFAULT (20-14 CLEAN)",null,false),erDebugConfig==null);
            ERDebugSmallButton(card,"ER_DBG_PRE_ALL","SALE 4 / ALL",.51f,.695f,.92f,.760f,()=>ERApplyDebugPreset("SALE 4 / ALL",new EndlessRushConfig(saleThreshold:4,saleItems:49,minSaleItems:49,salesPerStep:0,cleanRestock:false),false),erDbgPresetName=="SALE 4 / ALL");
            ERDebugSmallButton(card,"ER_DBG_PRE_324","SALE 3 / 24",.08f,.620f,.49f,.685f,()=>ERApplyDebugPreset("SALE 3 / 24",new EndlessRushConfig(saleThreshold:3,saleItems:24,minSaleItems:24,salesPerStep:0,cleanRestock:false),false),erDbgPresetName=="SALE 3 / 24");
            ERDebugSmallButton(card,"ER_DBG_PRE_RND","RANDOM 20-14",.51f,.620f,.92f,.685f,()=>ERApplyDebugPreset("RANDOM 20-14",new EndlessRushConfig(cleanRestock:false),false),erDbgPresetName=="RANDOM 20-14");

            // Steppers
            ERDebugStepperRow(card,"ER_DBG_ENERGY","SALE ENERGY",$"{erDbgSaleThreshold} MOVES",.530f,.600f,
                ()=>{erDbgSaleThreshold=Math.Max(2,erDbgSaleThreshold-1);erDbgPresetName="CUSTOM";ERShowDebugModal();},
                ()=>{erDbgSaleThreshold=Math.Min(6,erDbgSaleThreshold+1);erDbgPresetName="CUSTOM";ERShowDebugModal();});
            ERDebugStepperRow(card,"ER_DBG_REFILL","SALE REFILL",erDbgSaleItems>=49?"ALL (49)":$"{erDbgSaleItems} ITEMS",.450f,.520f,
                ()=>{erDbgSaleItems=Math.Max(12,erDbgSaleItems-4);erDbgMinSaleItems=Math.Min(erDbgMinSaleItems,erDbgSaleItems);erDbgPresetName="CUSTOM";ERShowDebugModal();},
                ()=>{erDbgSaleItems=Math.Min(49,erDbgSaleItems+4);erDbgPresetName="CUSTOM";ERShowDebugModal();});
            ERDebugStepperRow(card,"ER_DBG_CLEAN","CLEAN RESTOCK",erDbgCleanRestock?"ON":"OFF",.370f,.440f,
                ()=>{erDbgCleanRestock=!erDbgCleanRestock;erDbgPresetName="CUSTOM";ERShowDebugModal();},
                ()=>{erDbgCleanRestock=!erDbgCleanRestock;erDbgPresetName="CUSTOM";ERShowDebugModal();});
            ERDebugStepperRow(card,"ER_DBG_RAID","AI GRAB CELLS",$"{erDbgRaidItems} CELLS",.290f,.360f,
                ()=>{erDbgRaidItems=Math.Max(0,erDbgRaidItems-1);erDbgPresetName="CUSTOM";ERShowDebugModal();},
                ()=>{erDbgRaidItems=Math.Min(4,erDbgRaidItems+1);erDbgPresetName="CUSTOM";ERShowDebugModal();});
            ERDebugStepperRow(card,"ER_DBG_PERIOD","AI INTERVAL",$"{erDbgRaidPeriod} MOVES",.210f,.280f,
                ()=>{erDbgRaidPeriod=Math.Max(3,erDbgRaidPeriod-1);erDbgMinRaidPeriod=Math.Min(erDbgMinRaidPeriod,erDbgRaidPeriod);erDbgPresetName="CUSTOM";ERShowDebugModal();},
                ()=>{erDbgRaidPeriod=Math.Min(9,erDbgRaidPeriod+1);erDbgPresetName="CUSTOM";ERShowDebugModal();});

            // Actions
            ERButton(card,"ER_DBG_APPLY","APPLY & PLAY",.08f,.110f,.92f,.195f,ERApplyDebugCustomAndRestart,true);
            ERDebugSmallButton(card,"ER_DBG_PREVIEW","PREVIEW UI",.08f,.035f,.49f,.098f,StartEndlessPreview,false);
            ERDebugSmallButton(card,"ER_DBG_CLOSE","CLOSE",.51f,.035f,.92f,.098f,ERCloseOverlay,false);
        }

        private void ERDebugSmallButton(RectTransform parent,string id,string label,float x0,float y0,float x1,float y1,Action click,bool highlight)
        {
            var bg=ERPanelArt(parent,id,"ER_BTN_CREAM_01",ERSkin.CreamPlaque,x0,y0,x1,y1);
            bg.color=highlight?new Color32(255,216,96,255):new Color32(255,244,218,255);
            bg.raycastTarget=true;
            var btn=bg.gameObject.AddComponent<Button>();btn.targetGraphic=bg;
            btn.onClick.AddListener(()=>{if(!erBusy&&!appPaused&&appFocused)click();});
            var txt=ERCleanText(bg.rectTransform,id+"_TXT",label,TypographyPresetId.SmallLabel,.06f,.10f,.94f,.90f,28f,ERChocolate);
            txt.fontStyle=FontStyles.Bold;
        }

        private void ERDebugStepperRow(RectTransform parent,string id,string label,string value,float y0,float y1,Action minus,Action plus)
        {
            var row=ERPanelArt(parent,id,"ER_BTN_CREAM_01",ERSkin.CreamPlaque,.08f,y0,.92f,y1);
            row.color=new Color32(255,248,228,255);
            var lbl=ERCleanText(row.rectTransform,id+"_LBL",label,TypographyPresetId.SmallLabel,.04f,.12f,.48f,.88f,26f,ERChocolate);
            lbl.alignment=TextAlignmentOptions.Left;lbl.fontStyle=FontStyles.Bold;
            ERDebugSmallButton(row.rectTransform,id+"_DEC","-",.50f,.14f,.62f,.86f,minus,false);
            var val=ERCleanText(row.rectTransform,id+"_VAL",value,TypographyPresetId.SmallLabel,.63f,.12f,.85f,.88f,26f,ERDarkGold);
            val.fontStyle=FontStyles.Bold;
            ERDebugSmallButton(row.rectTransform,id+"_INC","+",.86f,.14f,.97f,.86f,plus,false);
        }
    }
}
#endif
