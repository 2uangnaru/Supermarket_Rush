using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    // The three counter slots: Undo, Shuffle, Hammer. Rules, unlock levels and free uses are in Core/Boosters.cs;
    // this file only spends a use, plays the change and shows whether a slot is locked, ready or empty.
    public sealed partial class MobilePrototype
    {
        private sealed class BoosterSlot{public Booster Kind;public string Art;public Image Icon;public RectTransform Badge;public TMP_Text Lock,Count;}
        private const double ShuffleSliceMilliseconds=10;
        private readonly List<BoosterSlot> boosterSlots=new List<BoosterSlot>();
        private BoosterInventory boosters;
        private int boosterProgress;      // Levels cleared when this attempt began: a win never opens a slot mid-screen.
        private int poseBeforeResult;     // Map character before this attempt's result, for Undo on the lose screen.
        private State shuffleBlocked;     // No winnable layout exists for this state.
        private bool hammerArmed;
        private float hammerArmedAt;

        private string BoosterKey(Booster b)=>ProgressKey+".booster."+b.ToString().ToLowerInvariant();

        private void DressBoosterSlot(Booster booster,Image icon,string art)
        {
            var slot=new BoosterSlot{Kind=booster,Art=art,Icon=icon};
            icon.raycastTarget=true;
            var button=icon.gameObject.AddComponent<Button>();button.targetGraphic=icon;button.onClick.AddListener(()=>TapBooster(booster));
            // Same Lilita One preset family as LEVEL n and the countdown.
            slot.Lock=Label(icon.rectTransform,"UnlockLevel",TypographyPresetId.LevelTitle,"LV "+BoosterRules.UnlockLevel(booster),maxSize:43f);
            slot.Lock.textWrappingMode=TextWrappingModes.NoWrap;
            Stretch(slot.Lock.rectTransform,.08f,.13f,.92f,.44f);
            slot.Badge=AddCountBadge(icon.rectTransform,booster,.66f,.66f,1.12f,1.12f);
            slot.Count=slot.Badge.GetComponentInChildren<TMP_Text>();
            boosterSlots.Add(slot);
        }
        private RectTransform AddCountBadge(RectTransform parent,Booster booster,float x0,float y0,float x1,float y1)
        {
            var badge=SpriteSlot(parent,VisualIds.BoosterCount,x0,y0,x1,y1);
            if(!badge.enabled){badge.enabled=true;badge.color=Purple;}
            var count=Label(badge.rectTransform,"Count",TypographyPresetId.LevelTitle,boosters.Left(booster).ToString(),maxSize:44f);
            Stretch(count.rectTransform,.12f,.14f,.88f,.90f);
            return badge.rectTransform;
        }

        private void ResetBoosters()
        {
            ArmHammer(false);
            boosterProgress=Mathf.Max(progress.Cleared,levelIndex);shuffleBlocked=null;
            ResetCoins();
        }
        private bool BoosterReady(Booster b)=>boosters.Left(b)>0&&BoosterUsable(b);
        private bool BoosterForSale(Booster b)=>CoinsOn&&boosters.Left(b)==0&&state!=null&&state.Outcome==Outcome.Playing&&BoosterUsable(b);
        // There is something for it to do right now, whether or not a use is left.
        private bool BoosterUsable(Booster b)
        {
            if(debugPlayMode||state==null||!BoosterRules.Unlocked(b,boosterProgress))return false;
            if(b==Booster.Undo)return undo.Count>0&&state.Outcome!=Outcome.Win;
            return state.Outcome==Outcome.Playing&&(b!=Booster.Shuffle||!ReferenceEquals(shuffleBlocked,state));
        }
        private void RefreshBoosters()
        {
            foreach(var slot in boosterSlots)
            {
                bool open=BoosterRules.Unlocked(slot.Kind,boosterProgress);
                VisualSlot.Skin(slot.Icon,open?slot.Art:VisualIds.BoosterLocked,Purple,true);
                if(open&&!BoosterReady(slot.Kind)&&!BoosterForSale(slot.Kind)&&!(lessonStep==LessonStep.Unlock&&LessonBooster==slot.Kind))slot.Icon.color=new Color(.74f,.69f,.82f,1);
                slot.Lock.enabled=!open;
                slot.Badge.gameObject.SetActive(open);
                slot.Count.text=CoinsOn&&boosters.Left(slot.Kind)==0?"+":boosters.Left(slot.Kind).ToString();
            }
        }

        private void TapBooster(Booster b)
        {
            if(busy||screen!="game"||modal!=null||loadingView!=null||!BoosterRules.Unlocked(b,boosterProgress))return;
            bool putAway=hammerArmed&&b==Booster.Hammer;
            ArmHammer(false);
            if(putAway)return;
            if(BoosterForSale(b)){CancelGesture();ShowBoosterOffer(b);return;}
            if(!BoosterReady(b)){PlaySound(FeedbackPlanner.InvalidSound);return;}
            CancelGesture();
            if(b==Booster.Undo)UseUndo();
            else if(b==Booster.Shuffle)StartCoroutine(UseShuffle());
            else ArmHammer(true);
        }
        private void SaveBooster(Booster b){PlayerPrefs.SetInt(BoosterKey(b),boosters.Left(b));PlayerPrefs.Save();}
        private void SpendBooster(Booster b){boosters.Spend(b);SaveBooster(b);LessonBoosterSpent(b);RefreshBoosters();}

        private void UseUndo()
        {
            bool lost=state.Outcome==Outcome.Lose;string before=state.Board;
            SpendBooster(Booster.Undo);
            var undone=StepBack();
            if(undone.HasValue){boosters.Refund(undone.Value);SaveBooster(undone.Value);} // The other booster was not used after all.
            if(lost)TakeBackLoss();
            tracker?.BoosterUsed(Booster.Undo,state);
            RefreshBoosters();
            PlaySound(FeedbackPlanner.SwapSound);
            StartCoroutine(PopReturnedItems(before));
        }
        private void UndoLoss(){CloseModal();screen="game";UseUndo();}
        // Input stays open: a new move starts its own animation and ends this one.
        private IEnumerator PopReturnedItems(string before)
        {
            string now=state.Board;int epoch=visualEpoch;float duration=feel.Duration(VisualIds.UndoReturn);
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
            {
                float q=t/duration-1,scale=.7f+.3f*(1+2.2f*q*q*q+1.2f*q*q);
                for(int i=0;i<now.Length;i++)if(now[i]!=before[i]&&now[i]!='.')itemVisuals[i].localScale=Vector3.one*scale;
                yield return null;
                if(epoch!=visualEpoch||busy)yield break;
            }
            for(int i=0;i<now.Length;i++)itemVisuals[i].localScale=Vector3.one;
        }

        private IEnumerator UseShuffle()
        {
            FinishSoldOutStamps();CancelTutorialSearch();
            busy=true;selected=-1;int epoch=++visualEpoch;ResetVisualTransforms();
            Render(state.Board,state.Remaining);
            TurnResult next=null;float waited=0;
            var slice=System.Diagnostics.Stopwatch.StartNew();
            foreach(var found in RuleEngine.ShuffleSearch(level,state))
            {
                if(found!=null){next=found;break;}
                if(slice.Elapsed.TotalMilliseconds<ShuffleSliceMilliseconds)continue;
                yield return null;
                waited+=Time.unscaledDeltaTime;
                if(!feel.reducedMotion)foreach(var item in itemVisuals)item.localScale=Vector3.one*(1-.06f*Mathf.Abs(Mathf.Sin(waited*9)));
                slice.Restart();
            }
            if(!next.Valid)
            {
                shuffleBlocked=state;busy=false;ResetVisualTransforms();
                PlaySound(FeedbackPlanner.InvalidSound);RefreshTutorial();Render(state.Board,state.Remaining);
                yield break;
            }
            SpendBooster(Booster.Shuffle);PushUndo(false,Booster.Shuffle);
            var motions=FeelPlanner.ShuffleMotions(state.Board,next.State.Board);
            state=next.State;rivalClock?.Sync(state);
            tracker?.BoosterUsed(Booster.Shuffle,state);
            PlaySound(FeedbackPlanner.SwapSound);
            ResetVisualTransforms();
            Render(state.Board,state.Remaining);
            float duration=feel.Duration(VisualIds.Shuffle);
            activeAnimationId=VisualIds.Shuffle;
            if(duration>0&&epoch==visualEpoch)
            {
                // Items fly above the tiles, each on its own arc through the middle of the shelf.
                foreach(var m in motions)itemVisuals[m.To].SetParent(flightLayer,true);
                Vector3 centre=board.TransformPoint(board.rect.center);
                for(float t=0;t<duration&&epoch==visualEpoch;t+=Time.unscaledDeltaTime)
                {
                    float p=t/duration,ease=p*p*(3-2*p),pull=Mathf.Sin(ease*Mathf.PI)*.45f;
                    foreach(var m in motions)
                    {
                        var at=Vector3.Lerp(tileImages[m.From].rectTransform.position,tileImages[m.To].rectTransform.position,ease);
                        itemVisuals[m.To].position=Vector3.Lerp(at,centre,pull);
                        itemVisuals[m.To].localScale=Vector3.one*(Mathf.Lerp(CellSide(m.From)/CellSide(m.To),1,ease)*(1+.10f*Mathf.Sin(p*Mathf.PI)));
                    }
                    yield return null;
                }
            }
            ResetVisualTransforms();activeAnimationId="";busy=false;
            RefreshTutorial();Render(state.Board,state.Remaining);
        }

        private void ArmHammer(bool on)
        {
            if(hammerArmed==on)return;
            hammerArmed=on;hammerArmedAt=Time.unscaledTime;reactionToken++;
            playerPop.enabled=false;rivalPop.enabled=false;
            typography.SetText(reactionText,on?"TAP AN ITEM":"",TypographyPresetId.ComboFeedback);
            if(on){selected=-1;showingReaction=false;Render(state.Board,state.Remaining);return;}
            HammerSlot.Icon.rectTransform.localScale=Vector3.one;
            foreach(var item in itemVisuals)if(item!=null)item.localScale=Vector3.one;
        }
        private BoosterSlot HammerSlot=>boosterSlots.Find(s=>s.Kind==Booster.Hammer);
        private void TickHammer()
        {
            if(!hammerArmed||busy)return;
            float wave=feel.reducedMotion?1:.5f-.5f*Mathf.Cos((Time.unscaledTime-hammerArmedAt)*6);
            HammerSlot.Icon.rectTransform.localScale=Vector3.one*(1.08f+.08f*wave);
            if(!feel.reducedMotion)foreach(var item in itemVisuals)item.localScale=Vector3.one*(1+.06f*wave);
        }
        private void UseHammer(int cell)
        {
            var hit=RuleEngine.Hammer(level,state,cell);
            if(!hit.Valid)
            {
                // This item is the last thing keeping a move on the board. The hammer stays up and nothing is spent.
                PlaySound(FeedbackPlanner.InvalidSound);
                typography.SetText(reactionText,"TRY ANOTHER ITEM",TypographyPresetId.ComboFeedback);
                if(!feel.reducedMotion)StartCoroutine(ShakeItem(cell));
                return;
            }
            SpendBooster(Booster.Hammer);PushUndo(false,Booster.Hammer);RecordMapResult(hit.State.Outcome);
            CancelTutorialSearch();
            StartCoroutine(Animate(hit,0,booster:Booster.Hammer));
            TriggerBoardShake(3.4f,.20f,visualEpoch);
        }
        private IEnumerator ShakeItem(int cell)
        {
            int epoch=visualEpoch;var item=itemVisuals[cell];float side=CellSide(cell);
            for(float t=0;t<.3f;t+=Time.unscaledDeltaTime)
            {
                item.anchoredPosition=new Vector2(Mathf.Sin(t*60)*side*.07f*(1-t/.3f),0);
                yield return null;
                if(epoch!=visualEpoch)yield break;
            }
            item.anchoredPosition=Vector2.zero;
        }
    }
}
