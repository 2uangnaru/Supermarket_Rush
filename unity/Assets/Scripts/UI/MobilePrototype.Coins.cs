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
        private RectTransform doubleButton;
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
        // A button with its words on the left and a coin amount on the right.
        private RectTransform CoinButton(RectTransform parent,string id,string words,string amount,float bottom,float top,float left,float right,float split,Action click,bool enabled=true)
        {
            var button=ModalButton(parent,id,words,bottom,top,click,left,right,preset:TypographyPresetId.PrimaryButton);
            Stretch(button.GetComponentInChildren<TMP_Text>().rectTransform,.07f,.16f,split,.89f);
            float wide=(.95f-split)*.40f;
            SpriteSlot(button,VisualIds.Coin,split+.01f,.20f,split+.01f+wide,.84f);
            var price=Label(button,"Amount",TypographyPresetId.PrimaryButton,amount,outline:TypographyPalette.OutlineGreen);
            price.textWrappingMode=TextWrappingModes.NoWrap;
            Stretch(price.rectTransform,split+.02f+wide,.16f,.95f,.89f);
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
        private void ShowWinCoins(RectTransform card,RectTransform plaque)
        {
            string streak=payout.Streak>0&&!payout.Doubled?" <size=66%><color=#D2491F>STREAK +"+payout.Streak+"</color></size>":"";
            winCoins=CoinPill(plaque,VisualIds.WinCoins,"+"+Coins(payout.Doubled?payout.Paid:payout.Base)+streak,54f);
            Stretch((RectTransform)winCoins.transform.parent,streak!=""?.20f:.31f,-.235f,streak!=""?.80f:.69f,.055f);
            ShowBalance(card,wallet.Balance-payout.Paid);
            CountUp(balanceText,wallet.Balance-payout.Paid,wallet.Balance,"",.75f);
        }
        private void ShowDoubleButton(RectTransform card,float bottom,float top)
        {
            doubleButton=CoinButton(card,VisualIds.DoubleCoins,"x2","+"+Coins(payout.Total),bottom,top,.05f,levelIndex+1==progress.Total?.43f:.49f,.36f,WatchForDouble);
            var tag=ERRound(doubleButton,VisualIds.DoubleCoins+"_AD",Purple,-.03f,.72f,.23f,1.12f).rectTransform;
            var ad=Label(tag,"Ad",TypographyPresetId.BadgeLabel,"AD",outline:TypographyPalette.OutlinePurple);
            Stretch(ad.rectTransform,.10f,.08f,.90f,.94f);
        }
        // The ways out of the win screen share the row with the x2 button, all the same height and there from the start.
        private void PlaceWinButtons(RectTransform card,bool final,float bottom,float top)
        {
            bool ad=doubleButton!=null&&doubleButton.gameObject.activeSelf;
            void Place(string id,float left,float right){if(card.Find(id) is RectTransform r)Stretch(r,left,bottom,right,top);}
            if(final){Place("WIN_05",ad?.45f:.06f,ad?.74f:.72f);Place("WIN_04",ad?.77f:.76f,ad?.95f:.94f);}
            else Place("WIN_04",ad?.51f:.16f,ad?.95f:.84f);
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

        // ---- Lose ----
        private ReviveOffer FindRevive()=>Revive.Find(level,undo.Select(u=>new Revive.Point{State=u.State,IdleGrab=u.IdleGrab}).ToArray());
        // Undo gives back one move only. It is offered when that board can still be won, or when a Shuffle is there to save it.
        private bool UndoHelps=>loseOffer.UndoSaves||(BoosterRules.Unlocked(Booster.Shuffle,boosterProgress)&&boosters.Left(Booster.Shuffle)>0);
        private bool CanOfferRevive=>CoinsOn&&!revived&&loseOffer.Available;
        private void ShowReviveButton(RectTransform card,float bottom,float top)
        {
            CoinButton(card,VisualIds.ReviveButton,"Revive",Coins(CoinRules.RevivePrice),bottom,top,.06f,.94f,.56f,UseRevive,wallet.CanPay(CoinRules.RevivePrice));
            ShowBalance(card,wallet.Balance);
        }
        private void UseRevive()
        {
            if(screen!="result"||!CanOfferRevive||!wallet.Pay(CoinRules.RevivePrice)){PlaySound(FeedbackPlanner.InvalidSound);return;}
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

        // ---- Buying a booster at its slot ----
        private void ShowBoosterOffer(Booster b)
        {
            int price=CoinRules.Price(b);bool canPay=wallet.CanPay(price);
            screen="buy";
            var card=OpenModal(VisualIds.BuyBooster,1.02f,.22f);
            SkinPanel(card.GetComponent<Image>(),"SET_01_PANEL",Cream);
            ModalText(card,VisualIds.BuyBooster+"_TITLE",b.ToString(),.80f,.98f,TypographyPresetId.ScreenTitle,54f,outline:TypographyPalette.OutlineRed);
            var art=SpriteSlot(card,boosterSlots.Find(s=>s.Kind==b).Art,.31f,.415f,.69f,.755f);
            var badge=SpriteSlot(art.rectTransform,VisualIds.BoosterCount,.66f,.62f,1.06f,1.06f);
            if(!badge.enabled){badge.enabled=true;badge.color=Purple;}
            Stretch(Label(badge.rectTransform,"Count",TypographyPresetId.LevelTitle,"+1",maxSize:44f).rectTransform,.10f,.14f,.90f,.90f);
            string words=canPay?TutorialPlan.BoosterText(b):"You need "+Coins(price-wallet.Balance)+" more coins.";
            ModalText(card,VisualIds.BuyBooster+"_TEXT",words,.285f,.405f,TypographyPresetId.BodyText,40f,color:TypographyPalette.TextDarkBrown,useOutline:false,useShadow:false);
            CoinButton(card,VisualIds.BuyButton,"Buy",Coins(price),.105f,.275f,.20f,.80f,.48f,()=>BuyBooster(b),canPay);
            ModalButton(card,VisualIds.BuyClose,"Close",.83f,1,CloseBoosterOffer,.83f,.985f,"UI_BUTTON_CLOSE",true);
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
