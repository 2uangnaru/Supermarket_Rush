using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    // The seam for the ad SDK. No SDK is in the project yet: whoever adds one implements this and sets MobilePrototype.Ads.
    public interface IRewardedAds
    {
        bool Ready{get;}                // An ad is loaded and can start at once. While false the x2 button is not shown.
        void Show(Action<bool> closed); // Calls back once, on the main thread: true only when the player earned the reward.
    }

    // Campaign coins on the screen: the win reward and its x2 ad, the revive on the lose screen, buying a booster at its slot,
    // and the balance. Prices and rules are in Core/Coins.cs; every purchase is saved together with what it bought.
    public sealed partial class MobilePrototype
    {
        public static IRewardedAds Ads;
        private CoinWallet wallet;
        private WinPayout payout;       // What this attempt's first clear paid; null on a replay or without coins.
        private ReviveOffer loseOffer;
        private bool revived;           // One revive per attempt.
        private bool adOpen;
        private bool pointingRevive;    // The hand shows the move the revive promised.
        private RectTransform doubleButton,winClaimButton;
        private TMP_Text winCoins,balanceText;

        // Only the default run pays and charges: debug and trial catalogs would hand out the same levels twice.
        private bool CoinsOn=>UseProduction&&loadedCatalogChoice==CatalogChoice.Production&&!debugPlayMode;

        private void LoadWallet()=>wallet=new CoinWallet(PlayerPrefs.HasKey(CoinRules.SaveKey)?PlayerPrefs.GetInt(CoinRules.SaveKey):(int?)null,
            balance=>PlayerPrefs.SetInt(CoinRules.SaveKey,balance));
        private void ResetCoins(){payout=null;loseOffer=null;revived=false;}
        private static string Coins(int amount)=>amount.ToString("#,0",System.Globalization.CultureInfo.InvariantCulture);

        // ---- Shared pieces ----
        // A cream capsule with the coin on its left end. Returns the text.
        private TMP_Text CoinPill(RectTransform parent,string id,string text,float maxSize=46f)
        {
            var pill=Panel(parent,id,Cream);SkinPanel(pill.GetComponent<Image>(),VisualIds.CoinPill,Cream);VisualSlot.Mark(pill,id);
            var coin=SpriteSlot(pill,VisualIds.Coin,0,-.09f,0,1.13f).rectTransform;coin.pivot=new Vector2(.12f,.5f);
            var fit=coin.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.HeightControlsWidth;fit.aspectRatio=1;
            var label=Label(pill,"Coins",TypographyPresetId.LevelTitle,text);
            typography.Apply(label,TypographyPresetId.LevelTitle,colorOverride:TypographyPalette.TextDarkBrown,useOutlineOverride:false,useShadowOverride:false,
                faceDilateOverride:0f,maxSizeOverride:maxSize,contentHint:text);
            label.textWrappingMode=TextWrappingModes.NoWrap;label.fontSizeMin=16;
            Stretch(label.rectTransform,.30f,.14f,.93f,.92f);
            return label;
        }
        // The balance in the top right corner of a dialog, clear of its card.
        private void ShowBalance(RectTransform card,int shown)
        {
            balanceText=CoinPill((RectTransform)card.parent.parent,VisualIds.Balance,Coins(shown));
            var pill=(RectTransform)balanceText.transform.parent;
            pill.anchorMin=new Vector2(.68f,1);pill.anchorMax=new Vector2(.965f,1);pill.pivot=new Vector2(.5f,1);
            pill.offsetMin=pill.offsetMax=Vector2.zero;pill.anchoredPosition=new Vector2(0,-22);
            var fit=pill.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.WidthControlsHeight;fit.aspectRatio=2.9f;
        }
        // A button with its words on the left and a coin amount neatly paired on the right (no awkward wide gap).
        private RectTransform CoinButton(RectTransform parent,string id,string words,string amount,float bottom,float top,float left,float right,float split,Action click,bool enabled=true)
        {
            var button=ModalButton(parent,id,words,bottom,top,click,left,right,preset:TypographyPresetId.PrimaryButton);
            var wordTxt=button.GetComponentInChildren<TMP_Text>();
            wordTxt.alignment=TextAlignmentOptions.MidlineRight;
            wordTxt.fontSizeMax=44f;
            Stretch(wordTxt.rectTransform,.07f,.16f,split-.03f,.89f);
            float coinW=.155f;
            var coin=SpriteSlot(button,VisualIds.Coin,split,.18f,split+coinW,.84f);
            coin.preserveAspect=true;
            var price=Label(button,"Amount",TypographyPresetId.PrimaryButton,amount,outline:TypographyPalette.OutlineGreen);
            typography.Apply(price,TypographyPresetId.PrimaryButton,outlineOverride:TypographyPalette.OutlineGreen,shadowOverride:TypographyPalette.ShadowGreen,maxSizeOverride:44f,contentHint:amount);
            price.textWrappingMode=TextWrappingModes.NoWrap;
            price.alignment=TextAlignmentOptions.MidlineLeft;
            Stretch(price.rectTransform,split+coinW+.015f,.16f,.94f,.89f);
            if(!enabled)Dim(button);
            return button;
        }
        private static void Dim(RectTransform button)
        {
            button.gameObject.AddComponent<CanvasGroup>().alpha=.5f; // Still takes the tap, to answer it with the "no" sound.
        }
        private void CountUp(TMP_Text text,int from,int to,string sign,float delay)
        {
            if(text==null)return;
            if(feel.reducedMotion||from==to){text.text=sign+Coins(to);return;}
            StartCoroutine(RunCount(text,from,to,sign,delay));
        }
        private IEnumerator RunCount(TMP_Text text,int from,int to,string sign,float delay)
        {
            float duration=feel.Duration(VisualIds.CoinCount);var pill=text.transform.parent;
            for(float t=-delay;t<duration;t+=Time.unscaledDeltaTime)
            {
                float p=Mathf.Clamp01(t/duration);
                text.text=sign+Coins(Mathf.RoundToInt(Mathf.Lerp(from,to,1-(1-p)*(1-p))));
                pill.localScale=Vector3.one*(1+.10f*Mathf.Sin(p*Mathf.PI));
                yield return null;
                if(text==null)yield break;
            }
            text.text=sign+Coins(to);pill.localScale=Vector3.one;
        }

        // ---- Win ----
        // Called while the result is being saved: the coins are safe before anything is shown or offered.
        private void PayWin()
        {
            payout=CoinsOn?CoinRules.Win(level,levelIndex+1,progress.ConsecutiveWins):null;
            wallet.Credit(payout);
        }
        private IRewardedAds AdSource
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return Ads??(testAds=testAds??new TestAds(this));
#else
                return Ads;
#endif
            }
        }
        private bool CanOfferDouble=>payout!=null&&payout.CanDouble&&(AdSource?.Ready??false);
        private void ShowWinBalance(RectTransform card)
        {
            ShowBalance(card,wallet.Balance-payout.Paid);
            CountUp(balanceText,wallet.Balance-payout.Paid,wallet.Balance,"",.75f);
        }
        // Green claim button showing [Coin +Amount] directly in place of "Continue" (no floating coin pill under plaque).
        private RectTransform WinCoinButton(RectTransform parent,string id,int amount,float bottom,float top,float left,float right,Action click)
        {
            var button=ModalButton(parent,id,"",bottom,top,click,left,right,preset:TypographyPresetId.PrimaryButton);
            var existing=button.GetComponentInChildren<TMP_Text>();
            if(existing!=null)existing.gameObject.SetActive(false);
            var coin=SpriteSlot(button,VisualIds.Coin,.16f,.18f,.44f,.84f);
            coin.preserveAspect=true;
            string text="+"+Coins(amount);
            var label=Label(button,VisualIds.WinCoins,TypographyPresetId.PrimaryButton,text,outline:TypographyPalette.OutlineGreen);
            typography.Apply(label,TypographyPresetId.PrimaryButton,outlineOverride:TypographyPalette.OutlineGreen,shadowOverride:TypographyPalette.ShadowGreen,maxSizeOverride:46f,contentHint:text);
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.alignment=TextAlignmentOptions.MidlineLeft;
            Stretch(label.rectTransform,.46f,.16f,.92f,.89f);
            VisualSlot.Mark(label,VisualIds.WinCoins);
            winCoins=label;
            LayoutWinCoinButton(button,(right-left)>.55f);
            return button;
        }
        private static void LayoutWinCoinButton(RectTransform button,bool wide)
        {
            if(button==null)return;
            if(button.Find(VisualIds.Coin) is RectTransform c)Stretch(c,wide?.26f:.12f,.18f,wide?.45f:.40f,.84f);
            if(button.Find(VisualIds.WinCoins) is RectTransform l)Stretch(l,wide?.47f:.42f,.16f,wide?.86f:.93f,.89f);
        }
        private void ShowDoubleButton(RectTransform card,float bottom,float top)
        {
            bool final=levelIndex+1==progress.Total;
            float right=final?.41f:.485f;
            doubleButton=ModalButton(card,VisualIds.DoubleCoins,"",bottom,top,WatchForDouble,final?.04f:.05f,right,VisualIds.ButtonAmber,preset:TypographyPresetId.PrimaryButton);
            var existing=doubleButton.GetComponentInChildren<TMP_Text>();
            if(existing!=null)existing.gameObject.SetActive(false);
            var tag=Panel(doubleButton,VisualIds.DoubleCoins+"_AD",new Color32(30,107,255,255));
            Stretch(tag,.06f,.24f,.28f,.76f);
            var tagImg=tag.GetComponent<Image>();
            tagImg.sprite=GetModalPillSprite();tagImg.type=Image.Type.Sliced;
            var ad=Label(tag,"Ad",TypographyPresetId.BadgeLabel,"AD",outline:TypographyPalette.OutlineBlue);
            typography.Apply(ad,TypographyPresetId.BadgeLabel,colorOverride:Color.white,outlineOverride:TypographyPalette.OutlineBlue,maxSizeOverride:28f,contentHint:"AD");
            ad.textWrappingMode=TextWrappingModes.NoWrap;
            Stretch(ad.rectTransform,.08f,.08f,.92f,.94f);
            var coin=SpriteSlot(doubleButton,VisualIds.Coin,.30f,.20f,.49f,.82f);
            coin.preserveAspect=true;
            string doubled="+"+Coins(payout.Total*2);
            var price=Label(doubleButton,"Amount",TypographyPresetId.PrimaryButton,doubled,outline:TypographyPalette.OutlineBrown);
            typography.Apply(price,TypographyPresetId.PrimaryButton,outlineOverride:TypographyPalette.OutlineBrown,shadowOverride:TypographyPalette.ShadowWarm,maxSizeOverride:46f,contentHint:doubled);
            price.textWrappingMode=TextWrappingModes.NoWrap;
            price.alignment=TextAlignmentOptions.MidlineLeft;
            Stretch(price.rectTransform,.50f,.16f,.95f,.89f);
        }
        // The ways out of the win screen share the row with the x2 button, all the same height and there from the start.
        private void PlaceWinButtons(RectTransform card,bool final,float bottom,float top)
        {
            bool ad=doubleButton!=null&&doubleButton.gameObject.activeSelf;
            void Place(string id,float left,float right){if(card.Find(id) is RectTransform r)Stretch(r,left,bottom,right,top);}
            if(final){Place("WIN_05",ad?.43f:.06f,ad?.75f:.72f);Place("WIN_04",ad?.77f:.76f,ad?.96f:.94f);LayoutWinCoinButton(winClaimButton,!ad);}
            else{Place("WIN_04",ad?.515f:.16f,ad?.95f:.84f);LayoutWinCoinButton(winClaimButton,!ad);}
        }
        private void WatchForDouble()
        {
            var win=payout;var card=(RectTransform)doubleButton.parent;
            if(adOpen||!CanOfferDouble){PlaySound(FeedbackPlanner.InvalidSound);return;}
            adOpen=true;
            AdSource.Show(earned=>
            {
                adOpen=false;
                if(!earned||!wallet.Double(win))return; // Closed early: nothing gained, nothing lost, and the offer stands.
                PlayerPrefs.Save();
                tracker?.Coins(win.Total,"win_ad",wallet.Balance);
                if(win!=payout||screen!="result"||card==null)return;
                PlaySound(FeedbackPlanner.ComboSound);
                var row=doubleButton;doubleButton.gameObject.SetActive(false);
                PlaceWinButtons(card,levelIndex+1==progress.Total,row.anchorMin.y,row.anchorMax.y);
                CountUp(winCoins,win.Total,win.Paid,"+",0);
                CountUp(balanceText,wallet.Balance-win.Total,wallet.Balance,"",.15f);
            });
        }

        // ---- Lose (2-Popup Flow: Popup 1 "Continue?" Revive -> X -> Popup 2 "YOU LOSE!" Open-Stage) ----
        private ReviveOffer FindRevive()=>Revive.Find(level,undo.Select(u=>new Revive.Point{State=u.State,IdleGrab=u.IdleGrab}).ToArray());
        private bool CanOfferRevive=>CoinsOn&&!revived&&loseOffer.Available;
        private void ShowReviveOffer()
        {
            screen="revive";
            bool canPay=wallet.CanPay(CoinRules.RevivePrice);
            var card=OpenModal(VisualIds.ReviveModal,.92f,.17f);
            SkinPanel(card.GetComponent<Image>(),"SET_01_PANEL",Cream);
            var titleLbl=Label(card,VisualIds.ReviveModal+"_TITLE",TypographyPresetId.ScreenTitle,"Continue?",outline:TypographyPalette.OutlineRed,color:TypographyPalette.TextCream,maxSize:70f);
            typography.Apply(titleLbl,TypographyPresetId.ScreenTitle,colorOverride:TypographyPalette.TextCream,outlineOverride:TypographyPalette.OutlineRed,shadowOverride:TypographyPalette.ShadowRed,maxSizeOverride:70f,contentHint:"Continue?");
            Stretch(titleLbl.rectTransform,.22f,.815f,.78f,.965f);
            VisualSlot.Mark(titleLbl,VisualIds.ReviveModal+"_TITLE");
            ModalButton(card,VisualIds.ReviveClose,"Close",.83f,1,DeclineRevive,.83f,.985f,"UI_BUTTON_CLOSE",true);

            // Clean cream gutter inside SET_01_PANEL's painted pink border (X: 0.08..0.92, Y: 0.085..0.77).
            var inner=AddModalInnerCard(card,"REVIVE_INNER",.105f,.295f,.895f,.748f);
            string reasonText=state.Reason=="stock"?"OUT OF STOCK!":"NO MOVES LEFT!";
            var reasonLbl=Label(inner,VisualIds.ReviveModal+"_REASON",TypographyPresetId.ShoppingListTitle,reasonText,color:TypographyPalette.TextWarning,maxSize:38f);
            typography.Apply(reasonLbl,TypographyPresetId.ShoppingListTitle,colorOverride:TypographyPalette.TextWarning,maxSizeOverride:38f,useOutlineOverride:false,useShadowOverride:false,contentHint:reasonText);
            reasonLbl.fontStyle=FontStyles.Bold;
            Stretch(reasonLbl.rectTransform,.08f,.77f,.92f,.93f);
            VisualSlot.Mark(reasonLbl,VisualIds.ReviveModal+"_REASON");

            // Missing Shopping List items floating cleanly on the warm cream inner card (no white box, no xN pill).
            var missing=new System.Collections.Generic.List<char>();
            if(level!=null&&level.goals!=null&&state?.Remaining!=null)
                foreach(var g in level.goals)
                {
                    char ch=g.item[0];
                    if(state.Remaining.TryGetValue(ch,out int rem)&&rem>0)missing.Add(ch);
                }
            int count=Mathf.Min(missing.Count,4);
            if(count>0)
            {
                float gap=.05f;
                float slotW=count==1?.36f:Mathf.Min(.26f,(.84f-gap*(count-1))/count);
                float span=count*slotW+(count-1)*gap;
                float startX=(1f-span)*.5f;
                for(int i=0;i<count;i++)
                {
                    float x0=startX+i*(slotW+gap);
                    var slot=Panel(inner,"ReviveMiss_"+i,Color.clear,false);
                    Stretch(slot,x0,.28f,x0+slotW,.75f);
                    var sh=ERSkinImage(slot,"Shadow",ERSkin.ItemShadow,.12f,.04f,.88f,.44f,new Color32(120,68,52,70));
                    sh.raycastTarget=false;
                    var icon=SpriteSlot(slot,VisualIds.Grocery(missing[i]),.04f,.08f,.96f,.96f);
                    icon.preserveAspect=true;
                }
            }

            var hintLbl=Label(inner,VisualIds.ReviveModal+"_TEXT",TypographyPresetId.ShoppingListTitle,"Rewind to a winning move!",color:TypographyPalette.TextDarkBrown,maxSize:34f);
            typography.Apply(hintLbl,TypographyPresetId.ShoppingListTitle,colorOverride:TypographyPalette.TextDarkBrown,maxSizeOverride:34f,useOutlineOverride:false,useShadowOverride:false,contentHint:"Rewind to a winning move!");
            hintLbl.fontStyle=FontStyles.Bold;
            Stretch(hintLbl.rectTransform,.08f,.06f,.92f,.25f);
            VisualSlot.Mark(hintLbl,VisualIds.ReviveModal+"_TEXT");
            CoinButton(card,VisualIds.ReviveButton,"Play On",Coins(CoinRules.RevivePrice),.108f,.258f,.14f,.86f,.55f,UseRevive,canPay);
            ShowBalance(card,wallet.Balance);
        }
        private void DeclineRevive()
        {
            if(screen!="revive")return;
            ShowLoseResult();
        }
        private void UseRevive()
        {
            if(screen!="revive"||!CanOfferRevive||!wallet.Pay(CoinRules.RevivePrice)){PlaySound(FeedbackPlanner.InvalidSound);return;}
            var offer=loseOffer;string before=state.Board;revived=true;
            CloseModal();screen="game";
            UndoStep step=default;
            for(int i=0;i<=offer.Index;i++)
            {
                step=undo.Pop();
                if(step.Booster is Booster b){boosters.Add(b);PlayerPrefs.SetInt(BoosterKey(b),boosters.Left(b));} // Used after that board, so not used after all.
            }
            TakeBackLoss(); // Saves the coins, the uses and the streak together.
            tracker?.Coins(-CoinRules.RevivePrice,"revive",wallet.Balance);
            tracker?.Revived(step.State,offer.Index+1);
            ReturnTo(step,true);
            RefreshBoosters();
            PlaySound(FeedbackPlanner.ComboSound);
            StartCoroutine(PopReturnedItems(before));
            // The hand and card of the lessons show the move that is proven to win from here.
            EndLesson();BuildLessonLayer();pointingRevive=true;SetLessonStep(LessonStep.Idle);
            PresentLesson(TutorialPlan.ReviveText,null,null,false,offer.Move);
        }

        // ---- Buying a booster at its slot (Magnet layout: Inner Card + bottom-right x1 + clean coin CTA) ----
        private void ShowBoosterOffer(Booster b)
        {
            int price=CoinRules.Price(b);bool canPay=wallet.CanPay(price);
            screen="buy";
            var card=OpenModal(VisualIds.BuyBooster,.92f,.17f);
            SkinPanel(card.GetComponent<Image>(),"SET_01_PANEL",Cream);
            var titleLbl=Label(card,VisualIds.BuyBooster+"_TITLE",TypographyPresetId.ScreenTitle,b.ToString(),outline:TypographyPalette.OutlineRed,color:TypographyPalette.TextCream,maxSize:70f);
            typography.Apply(titleLbl,TypographyPresetId.ScreenTitle,colorOverride:TypographyPalette.TextCream,outlineOverride:TypographyPalette.OutlineRed,shadowOverride:TypographyPalette.ShadowRed,maxSizeOverride:70f,contentHint:b.ToString());
            Stretch(titleLbl.rectTransform,.22f,.815f,.78f,.965f);
            VisualSlot.Mark(titleLbl,VisualIds.BuyBooster+"_TITLE");
            ModalButton(card,VisualIds.BuyClose,"Close",.83f,1,CloseBoosterOffer,.83f,.985f,"UI_BUTTON_CLOSE",true);

            // Clean cream gutter inside SET_01_PANEL's painted pink border (X: 0.08..0.92, Y: 0.085..0.77).
            var inner=AddModalInnerCard(card,"BUY_INNER",.105f,.295f,.895f,.748f);
            var art=SpriteSlot(inner,boosterSlots.Find(s=>s.Kind==b).Art,.26f,canPay?.37f:.42f,.74f,.91f);
            art.preserveAspect=true;
            // Quantity badge cleanly at bottom-right of icon (matching Magnet reference).
            var countTxt=Label(art.rectTransform,"Count",TypographyPresetId.LevelTitle,"x1",outline:TypographyPalette.OutlineBrown,maxSize:48f);
            typography.Apply(countTxt,TypographyPresetId.LevelTitle,colorOverride:Color.white,outlineOverride:TypographyPalette.OutlineBrown,shadowOverride:TypographyPalette.ShadowWarm,maxSizeOverride:48f,contentHint:"x1");
            countTxt.textWrappingMode=TextWrappingModes.NoWrap;
            Stretch(countTxt.rectTransform,.62f,0f,1.02f,.36f);

            // Always keep booster description visible in bold warm brown; show compact shortfall warning separately when low on coins.
            var descLbl=Label(inner,VisualIds.BuyBooster+"_TEXT",TypographyPresetId.ShoppingListTitle,TutorialPlan.BoosterText(b),color:TypographyPalette.TextDarkBrown,maxSize:36f);
            typography.Apply(descLbl,TypographyPresetId.ShoppingListTitle,colorOverride:TypographyPalette.TextDarkBrown,maxSizeOverride:36f,useOutlineOverride:false,useShadowOverride:false,contentHint:TutorialPlan.BoosterText(b));
            descLbl.fontStyle=FontStyles.Bold;
            Stretch(descLbl.rectTransform,.08f,canPay?.09f:.20f,.92f,canPay?.33f:.38f);
            VisualSlot.Mark(descLbl,VisualIds.BuyBooster+"_TEXT");
            if(!canPay)
            {
                string shortMsg="Need "+Coins(price-wallet.Balance)+" more coins";
                var shortLbl=Label(inner,VisualIds.BuyBooster+"_SHORT",TypographyPresetId.ShoppingListTitle,shortMsg,color:TypographyPalette.TextWarning,maxSize:30f);
                typography.Apply(shortLbl,TypographyPresetId.ShoppingListTitle,colorOverride:TypographyPalette.TextWarning,maxSizeOverride:30f,useOutlineOverride:false,useShadowOverride:false,contentHint:shortMsg);
                shortLbl.fontStyle=FontStyles.Bold;
                Stretch(shortLbl.rectTransform,.08f,.05f,.92f,.18f);
                VisualSlot.Mark(shortLbl,VisualIds.BuyBooster+"_SHORT");
            }

            // Clean coin-only green CTA [ Coin <price> ] (optically centered).
            var buyBtn=ModalButton(card,VisualIds.BuyButton,"",.108f,.258f,()=>BuyBooster(b),.20f,.80f,preset:TypographyPresetId.PrimaryButton);
            var buyLbl=buyBtn.GetComponentInChildren<TMP_Text>();
            if(buyLbl!=null)buyLbl.gameObject.SetActive(false);
            var buyCoin=SpriteSlot(buyBtn,VisualIds.Coin,.24f,.18f,.48f,.84f);
            buyCoin.preserveAspect=true;
            var priceTxt=Label(buyBtn,"Amount",TypographyPresetId.PrimaryButton,Coins(price),outline:TypographyPalette.OutlineGreen);
            typography.Apply(priceTxt,TypographyPresetId.PrimaryButton,outlineOverride:TypographyPalette.OutlineGreen,shadowOverride:TypographyPalette.ShadowGreen,maxSizeOverride:46f,contentHint:Coins(price));
            priceTxt.textWrappingMode=TextWrappingModes.NoWrap;
            priceTxt.alignment=TextAlignmentOptions.MidlineLeft;
            Stretch(priceTxt.rectTransform,.50f,.16f,.88f,.89f);
            if(!canPay)Dim(buyBtn);

            ShowBalance(card,wallet.Balance);
        }
        private void CloseBoosterOffer(){CloseModal();screen="game";}
        private void BuyBooster(Booster b)
        {
            int price=CoinRules.Price(b);
            if(screen!="buy"||!BoosterForSale(b)||!wallet.Pay(price)){PlaySound(FeedbackPlanner.InvalidSound);return;}
            boosters.Add(b);SaveBooster(b); // One save for the coins and the use.
            tracker?.Coins(-price,"booster_"+b.ToString().ToLowerInvariant(),wallet.Balance);
            CloseBoosterOffer();RefreshBoosters();
            PlaySound(FeedbackPlanner.ComboSound);
            if(!feel.reducedMotion)StartCoroutine(PopSlot(boosterSlots.Find(s=>s.Kind==b).Icon.rectTransform));
        }
        private IEnumerator PopSlot(RectTransform slot)
        {
            for(float t=0;t<.34f&&!hammerArmed;t+=Time.unscaledDeltaTime){slot.localScale=Vector3.one*(1+.16f*Mathf.Sin(t/.34f*Mathf.PI));yield return null;}
            if(!hammerArmed)slot.localScale=Vector3.one;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // ---- Stand-in ad, for the editor and development builds only ----
        private TestAds testAds;
        private RectTransform adView;
        private sealed class TestAds:IRewardedAds
        {
            private readonly MobilePrototype app;
            public TestAds(MobilePrototype app){this.app=app;}
            public bool Ready=>true;
            public void Show(Action<bool> closed)=>app.StartCoroutine(app.RunTestAd(closed));
        }
        private IEnumerator RunTestAd(Action<bool> closed)
        {
            const float Length=3;bool open=true;float seen=0;
            adView=Panel(canvas.GetComponent<RectTransform>(),"AD_TEST_01",new Color32(24,20,34,255));Stretch(adView,0,0,1,1);
            adView.SetAsLastSibling();adView.GetComponent<Image>().raycastTarget=true;
            ModalText(adView,"AD_TEST_TITLE","TEST AD",.52f,.64f,TypographyPresetId.ScreenTitle,72f);
            var text=Label(adView,"AD_TEST_TEXT",TypographyPresetId.BodyText,"");Stretch(text.rectTransform,.08f,.42f,.92f,.50f);
            typography.Apply(text,TypographyPresetId.BodyText,colorOverride:Color.white,maxSizeOverride:40f);
            var close=ModalButton(adView,"AD_TEST_CLOSE","Skip",.24f,.31f,()=>open=false,.30f,.70f);
            while(open)
            {
                seen+=Mathf.Min(Time.unscaledDeltaTime,.1f);
                text.text=seen<Length?"Reward in "+Mathf.CeilToInt(Length-seen):"Reward earned!";
                if(seen>=Length)close.GetComponentInChildren<TMP_Text>().text="Close";
                yield return null;
            }
            Destroy(adView.gameObject);adView=null;
            closed(seen>=Length);
        }
#endif
#if UNITY_EDITOR
        // Supermarket Rush > Coins, also while playing.
        public void EditorReloadCoins(){LoadWallet();if(mapCoins!=null)mapCoins.text=Coins(wallet.Balance);if(balanceText!=null)balanceText.text=Coins(wallet.Balance);}
#endif
    }
}
