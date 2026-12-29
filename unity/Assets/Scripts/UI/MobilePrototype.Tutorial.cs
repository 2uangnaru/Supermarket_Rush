using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    // First-time lessons on Level 1, on the first level with a Rival, on the first FLASH SALE level and on the level that unlocks each booster: a dimmed screen with the important cells left bright,
    // the shopper's speech card over the avatar row and a pointing hand (docs/TUTORIAL_SYSTEM.md).
    // The whole layer ignores touches: any legal swipe works at any time and simply moves the lesson on.
    public sealed partial class MobilePrototype
    {
#if UNITY_EDITOR
        // Editor only: the Supermarket Rush menu asks to see the lessons again during the next Play,
        // starting right on Level 1 (1), right on the FLASH SALE level (2), from wherever the game starts (3), right on the first Rival level (4) or on the level of Undo, Shuffle or Hammer (5, 6, 7).
        public const string TutorialReplayPref="rush.tutorial.replay";
        private int tutorialStart;
#endif
        private enum LessonStep { Goal, Swipe, Need, Charge, Finish, Danger, Rescue, Taken, Idle, Unlock, Try, Tap, Pick, Used, Quiet }
        private bool tutorialReplay;
        private TutorialLesson lesson;
        private LessonStep lessonStep;
        private State lessonState;          // The stable board this step was built for.
        private float lessonWait,lessonShown,lessonAlpha;
        private int lessonTurn,lessonStolen;// Turn of that board, and what the Rival had taken before her warning.
        private bool lessonThreat;          // The red zone has been explained; waiting for the Rival's turn.
        private bool lessonReady;           // The step has its text, cells and hand.
        private bool lessonUsed,lessonOver; // Booster lessons: the use has been spent; nothing more to say.
        private int lessonPassed;           // Booster lessons: moves made instead of using it.
        private RectTransform handTap;      // What the hand taps, when it does not swipe.
        private Coroutine lessonSearch;
        private RectTransform lessonLayer,lessonCard,lessonRing,lessonHand;
        private CanvasGroup lessonGroup;
        private RawImage lessonDim;
        private Material lessonDimMaterial;
        private TMP_Text lessonText;
        private Image lessonHandImage,lessonFace;
        private int[] lessonCells=System.Array.Empty<int>();
        private int handFrom=-1,handTo=-1;
        private RectTransform ringTarget;
        private bool lightList;
        private readonly Vector4[] lessonHoles=new Vector4[TutorialPlan.MaxHoles];
        private readonly Vector3[] lessonCorners=new Vector3[4];

        private void ReadTutorialReplay()
        {
#if UNITY_EDITOR
            tutorialStart=UnityEditor.EditorPrefs.GetInt(TutorialReplayPref,0);tutorialReplay=tutorialStart>0;
            UnityEditor.EditorPrefs.DeleteKey(TutorialReplayPref);
#endif
        }

        private void ShowStartScreen()
        {
#if UNITY_EDITOR
            int index=!UseProduction?-1:tutorialStart==1?0:tutorialStart==2?TutorialPlan.First(catalog.levels,RuleEngine.HasSale):
                tutorialStart==4?TutorialPlan.First(catalog.levels,TutorialPlan.HasRival):
                tutorialStart>=5?BoosterRules.UnlockLevel((Booster)(tutorialStart-5))-1:-1;
            if(index>=0&&index<catalog.levels.Length){ShowAttempt(index,catalog.levels[index],RuleEngine.Start(catalog.levels[index]),"normal");return;}
#endif
            ShowLevelMap();
        }

        private void BeginLesson()
        {
            EndLesson();
            if(debugPlayMode||!UseProduction)return;
            lesson=TutorialPlan.For(catalog.levels,levelIndex,progress?.Cleared??0,
                seen=>PlayerPrefs.GetInt(TutorialPlan.SeenKey(seen),0)!=0,tutorialReplay);
            if(LessonBooster is Booster b&&boosters.Left(b)==0)
            {
                if(tutorialReplay)boosters.Refund(b); // The editor replay lends one use.
                else lesson=TutorialLesson.None;
            }
            if(lesson==TutorialLesson.None)return;
            BuildLessonLayer();
            if(LessonBooster.HasValue){lessonUsed=lessonOver=false;lessonPassed=0;SetLessonStep(LessonStep.Unlock);return;}
            if(lesson==TutorialLesson.Rival){StartThreatLesson();return;}
            SetLessonStep(lesson==TutorialLesson.Basics?LessonStep.Goal:
                TutorialPlan.ShortItem(level,state)=='\0'?LessonStep.Charge:LessonStep.Need);
        }

        private void EndLesson()
        {
            lesson=TutorialLesson.None;lessonState=null;pointingRevive=false;
            StopLessonSearch();
            if(lessonLayer!=null){lessonLayer.gameObject.SetActive(false);Destroy(lessonLayer.gameObject);}
            if(lessonDimMaterial!=null)Destroy(lessonDimMaterial);
            lessonLayer=lessonCard=lessonRing=lessonHand=ringTarget=handTap=null;lessonDim=null;lessonDimMaterial=null;lessonText=null;lessonGroup=null;lessonHandImage=lessonFace=null;
        }
        private void StopLessonSearch(){if(lessonSearch!=null)StopCoroutine(lessonSearch);lessonSearch=null;}

        private void BuildLessonLayer()
        {
            var root=canvas.GetComponent<RectTransform>();
            lessonLayer=Panel(root,"TutorialLayer",Color.clear,false);Stretch(lessonLayer,0,0,1,1);
            lessonLayer.SetSiblingIndex(safe.GetSiblingIndex()+1); // Over the game, under dialogs, Loading and the intro.
            lessonGroup=lessonLayer.gameObject.AddComponent<CanvasGroup>();
            lessonGroup.alpha=0;lessonGroup.blocksRaycasts=false;lessonGroup.interactable=false;

            var shader=Resources.Load<Shader>("Visuals/"+TutorialPlan.Dim);
            lessonDim=Panel(lessonLayer,TutorialPlan.Dim,Color.clear,false).gameObject.AddComponent<RawImage>();
            Stretch(lessonDim.rectTransform,0,0,1,1);
            lessonDim.raycastTarget=false;lessonDim.color=new Color32(42,18,66,158);
            VisualSlot.Mark(lessonDim,TutorialPlan.Dim);
            if(shader!=null&&shader.isSupported)lessonDim.material=lessonDimMaterial=new Material(shader){name=TutorialPlan.Dim};
            else lessonDim.enabled=false; // Without cut-outs the dim would hide what the lesson points at.

            lessonRing=LessonPlate(TutorialPlan.Ring,new Color(1,1,1,0));

            lessonCard=LessonPlate(TutorialPlan.Bubble,Cream);
            var face=SpriteSlot(lessonCard,VisualIds.Player+"_P03",0,0,0,0);
            face.name="TutorialFace";lessonFace=face;
            lessonText=Label(lessonCard,"TutorialSpeech",TypographyPresetId.LevelTitle,"");
            typography.Apply(lessonText,TypographyPresetId.LevelTitle,colorOverride:new Color32(107,27,69,255),
                alignmentOverride:TextAlignmentOptions.MidlineLeft,useOutlineOverride:false,useShadowOverride:false,
                faceDilateOverride:0f,maxSizeOverride:66f,contentHint:"Match items not on your list to fill FLASH SALE!");
            lessonText.textWrappingMode=TextWrappingModes.Normal;lessonText.overflowMode=TextOverflowModes.Overflow;
            lessonText.lineSpacing=-14;

            lessonHand=Panel(lessonLayer,TutorialPlan.Hand,Color.white);
            lessonHandImage=lessonHand.GetComponent<Image>();
            VisualSlot.Optional(lessonHandImage,TutorialPlan.Hand);VisualSlot.Mark(lessonHandImage,TutorialPlan.Hand);
            lessonHand.anchorMin=lessonHand.anchorMax=new Vector2(.5f,.5f);
            lessonHand.pivot=new Vector2(TutorialPlan.TipX,TutorialPlan.TipY); // Placed and scaled on the finger tip.
            lessonAlpha=0;
        }
        private RectTransform LessonPlate(string id,Color fallback)
        {
            var plate=Panel(lessonLayer,id,fallback);
            plate.anchorMin=plate.anchorMax=plate.pivot=new Vector2(.5f,.5f);
            var image=plate.GetComponent<Image>();
            VisualSlot.Skin(image,id,fallback);VisualSlot.Mark(image,id);
            image.type=Image.Type.Sliced;
            return plate;
        }

        private void SetLessonStep(LessonStep step)
        {
            StopLessonSearch();
            lessonStep=step;lessonState=state;lessonTurn=state.Turn;lessonWait=0;lessonShown=0;lessonReady=false;
            if(LessonBooster.HasValue)RefreshBoosters();
        }

        // A stable new board after a move: what the player did decides the next step.
        private void AdvanceLesson()
        {
            if(pointingRevive){SetLessonStep(LessonStep.Quiet);return;} // The player has moved: the revive has kept its word.
            if(LessonBooster.HasValue){AdvanceBoosterLesson();return;}
            if(lesson==TutorialLesson.Basics)
            {
                MarkLessonSeen();
                SetLessonStep(LessonStep.Idle);
                return;
            }
            if(lesson==TutorialLesson.Rival){AdvanceThreatLesson();return;}
            if(state.NextSaleWave>0)
            {
                bool first=lessonStep==LessonStep.Need||lessonStep==LessonStep.Charge;
                if(first)MarkLessonSeen();
                SetLessonStep(first?LessonStep.Finish:LessonStep.Idle);
            }
            else SetLessonStep(LessonStep.Charge);
        }
        // Booster lessons: what it does, (Undo only) one move to take back, then the hand on the button.
        private Booster? LessonBooster=>TutorialPlan.BoosterOf(lesson);
        private void AdvanceBoosterLesson()
        {
            if(lessonOver){SetLessonStep(LessonStep.Quiet);return;}
            if(lessonUsed){lessonOver=true;SetLessonStep(LessonStep.Used);return;}
            // A player who plays on past the pointing hand has seen it, and keeps both uses.
            if(++lessonPassed>TutorialPlan.BoosterPasses){lessonOver=true;MarkLessonSeen();SetLessonStep(LessonStep.Quiet);return;}
            SetLessonStep(LessonStep.Tap);
        }
        // Remembered at once: the free use is gone even if this very turn ends the level.
        private void LessonBoosterSpent(Booster b){if(LessonBooster==b){lessonUsed=true;MarkLessonSeen();}}
        // The Hammer goes up and down without changing the board, and Shuffle can find no layout for one.
        private void FollowBooster(Booster b)
        {
            if(b==Booster.Hammer&&hammerArmed!=(lessonStep==LessonStep.Pick)&&(lessonStep==LessonStep.Unlock||lessonStep==LessonStep.Tap||lessonStep==LessonStep.Pick))
            {SetLessonStep(hammerArmed?LessonStep.Pick:LessonStep.Tap);lessonWait=TutorialPlan.Settle;}
            else if(lessonStep==LessonStep.Tap&&!BoosterReady(b))SetLessonStep(LessonStep.Quiet);
        }
        private BoosterSlot LessonSlot=>boosterSlots.Find(s=>s.Kind==LessonBooster);
        // The button with its count badge.
        private Rect LessonSlotRect()
        {
            Rect a=LessonRect(LessonSlot.Icon.rectTransform),b=LessonRect(LessonSlot.Badge);
            return Rect.MinMaxRect(Mathf.Min(a.xMin,b.xMin),Mathf.Min(a.yMin,b.yMin),Mathf.Max(a.xMax,b.xMax),Mathf.Max(a.yMax,b.yMax));
        }

        // Nothing is said until the red zone appears: the first move is the player's own.
        private void StartThreatLesson()
        {
            lessonStolen=state.Stolen;lessonThreat=RuleEngine.Warnings(level,state).Length>0;
            SetLessonStep(lessonThreat?LessonStep.Danger:LessonStep.Idle);
        }
        private void AdvanceThreatLesson()
        {
            if(state.Turn<=lessonTurn){StartThreatLesson();return;} // Undo.
            bool warned=RuleEngine.Warnings(level,state).Length>0;
            if(!lessonThreat){if(warned)StartThreatLesson();else SetLessonStep(LessonStep.Idle);return;}
            if(warned){SetLessonStep(LessonStep.Rescue);return;} // More moves to go, or she picked a new spot.
            // Remembered only now, with the game still on: a player she beats here sees it again on the next try.
            lessonThreat=false;MarkLessonSeen();SetLessonStep(LessonStep.Taken);
        }
        private int[] ThreatCells()=>RuleEngine.Warnings(level,state).SelectMany(e=>RuleEngine.Zone(level,state,e))
            .Where(i=>state.Board[i]!='.').Distinct().OrderBy(i=>i).ToArray();
        private int ThreatMoves()=>Mathf.Max(1,RuleEngine.Warnings(level,state).Select(e=>RuleEngine.FloorMovesLeft(level,state,e)).DefaultIfEmpty(1).Min());
        private void MarkLessonSeen(){PlayerPrefs.SetInt(TutorialPlan.SeenKey(lesson),1);PlayerPrefs.Save();}

        private void TickLesson()
        {
            if((lesson==TutorialLesson.None&&!pointingRevive)||lessonLayer==null)return;
            bool open=screen=="game"&&modal==null&&loadingView==null&&introView==null&&!appPaused;
            bool live=open&&!busy&&state!=null&&state.Outcome==Outcome.Playing;
            float delta=Mathf.Min(Time.unscaledDeltaTime,.1f);
            if(live&&!ReferenceEquals(lessonState,state))AdvanceLesson();
            if(live&&LessonBooster is Booster kind)FollowBooster(kind);
            if(live)
            {
                lessonWait+=delta;
                if(activePointer!=int.MinValue&&lessonStep==LessonStep.Idle&&!lessonReady)lessonWait=0; // The player is busy: no nudge.
                if(!lessonReady&&lessonStep!=LessonStep.Quiet&&lessonSearch==null&&lessonWait>=(lessonStep==LessonStep.Idle?TutorialPlan.IdleHint:TutorialPlan.Settle))PrepareLessonStep();
            }
            bool show=live&&lessonReady;
            float target=show?1:0;
            lessonAlpha=feel.reducedMotion?target:Mathf.MoveTowards(lessonAlpha,target,delta/(show?TutorialPlan.FadeIn:TutorialPlan.FadeOut));
            // Dialogs and Loading must never share the screen with the lesson, not even for the fade.
            lessonGroup.alpha=open?lessonAlpha:lessonAlpha=0;
            if(lessonAlpha<=0&&!show)return;
            if(show)
            {
                lessonShown+=delta;
                float beat=lessonStep==LessonStep.Goal?TutorialPlan.GoalBeat:lessonStep==LessonStep.Need?TutorialPlan.NeedBeat:
                    lessonStep==LessonStep.Danger?TutorialPlan.DangerBeat:
                    lessonStep==LessonStep.Unlock?TutorialPlan.UnlockBeat:
                    lessonStep==LessonStep.Finish||lessonStep==LessonStep.Taken||lessonStep==LessonStep.Used?TutorialPlan.FinishBeat:float.MaxValue;
                bool skip=beat<float.MaxValue&&lessonShown>.4f&&Input.GetMouseButtonDown(0);
                if(lessonShown>=beat||skip)
                {
                    // Same board, next picture: no fade in between.
                    SetLessonStep(lessonStep==LessonStep.Goal?LessonStep.Swipe:lessonStep==LessonStep.Need?LessonStep.Charge:
                        lessonStep==LessonStep.Danger?LessonStep.Rescue:
                        lessonStep==LessonStep.Unlock?(lesson==TutorialLesson.Undo?LessonStep.Try:LessonStep.Tap):
                        lessonStep==LessonStep.Used?LessonStep.Quiet:LessonStep.Idle);
                    if(lessonStep==LessonStep.Idle||lessonStep==LessonStep.Quiet)return;
                    lessonWait=TutorialPlan.Settle;PrepareLessonStep();
                    return;
                }
                PlaceLesson();
            }
        }

        private void PrepareLessonStep()
        {
            switch(lessonStep)
            {
                case LessonStep.Goal:
                {
                    var goal=level.goals[0];char item=goal.item[0];
                    PresentLesson(TutorialPlan.GoalText(goal.count,item),CellsOf(item),goalSlots[item].Slot,true,null);
                    break;
                }
                case LessonStep.Need:
                {
                    char item=TutorialPlan.ShortItem(level,state);
                    if(item=='\0'){SetLessonStep(LessonStep.Charge);break;}
                    var cells=CellsOf(item);
                    PresentLesson(TutorialPlan.NeedText(state.Remaining[item],cells.Length,item),cells,goalSlots[item].Slot,true,null);
                    break;
                }
                case LessonStep.Finish:
                    PresentLesson(TutorialPlan.FinishText,null,null,false,null);
                    break;
                case LessonStep.Danger:
                    PresentLesson(TutorialPlan.DangerText,ThreatCells(),rivalCountdownRoot,false,null,VisualIds.Rival+"_R04");
                    break;
                case LessonStep.Taken:
                    PresentLesson(TutorialPlan.TakenText(state.Stolen-lessonStolen),null,null,false,null,VisualIds.Player+(state.Stolen>lessonStolen?"_P04":"_P03"));
                    break;
                case LessonStep.Unlock:
                    PresentLesson(TutorialPlan.UnlockText(LessonBooster.Value),null,LessonSlot.Icon.rectTransform,false,null);
                    break;
                case LessonStep.Tap:
                    PresentLesson(TutorialPlan.TapText(LessonBooster.Value),null,LessonSlot.Icon.rectTransform,false,null,tap:LessonSlot.Icon.rectTransform);
                    break;
                case LessonStep.Used:
                    PresentLesson(TutorialPlan.UsedText(LessonBooster.Value,boosters.Left(LessonBooster.Value)),null,null,false,null);
                    break;
                case LessonStep.Pick:
                    lessonSearch=StartCoroutine(FindLessonItem());
                    break;
                default:
                    lessonSearch=StartCoroutine(FindLessonMove(lessonStep==LessonStep.Charge));
                    break;
            }
        }
        private int[] CellsOf(char item)
        {
            var cells=new List<int>();
            for(int i=0;i<state.Board.Length;i++)if(state.Board[i]==item)cells.Add(i);
            return cells.ToArray();
        }

        private IEnumerator FindLessonMove(bool charge)
        {
            // Always asynchronous, so lessonSearch is assigned before it can be cleared here.
            yield return null;
            var slice=System.Diagnostics.Stopwatch.StartNew();
            Move move=null;
            foreach(var found in TutorialPlan.Suggest(level,state,charge,lessonThreat))
            {
                if(found!=null){move=found.FirstOrDefault();break;}
                if(slice.Elapsed.TotalMilliseconds<TutorialSliceMilliseconds)continue;
                yield return null;slice.Restart();
            }
            lessonSearch=null;
            if(lessonStep==LessonStep.Rescue)
            {
                // The advice holds even when no winning move is proven; then only the hand stays away.
                var cells=ThreatCells();
                if(move!=null)cells=cells.Union(TutorialPlan.Focus(level,state,move)).ToArray();
                PresentLesson(TutorialPlan.RescueText(ThreatMoves()),cells,rivalCountdownRoot,true,move,VisualIds.Player+"_P05");
                yield break;
            }
            if(move==null)
            {
                // No proven winning move from here: say nothing rather than point somewhere wrong. The player can play on.
                if(lessonStep==LessonStep.Try)SetLessonStep(LessonStep.Quiet); // Any move of the player's own will do.
                else if(lessonStep==LessonStep.Swipe||lessonStep==LessonStep.Charge)SetLessonStep(LessonStep.Idle);else lessonWait=float.MinValue;
                yield break;
            }
            if(lessonStep==LessonStep.Idle)PresentLesson(null,null,null,false,move);
            else if(lessonStep==LessonStep.Try)PresentLesson(TutorialPlan.TryText,TutorialPlan.Focus(level,state,move),null,false,move);
            else if(lessonStep==LessonStep.Swipe)
                PresentLesson(TutorialPlan.SwipeText(level.goals[0].count,level.goals[0].item[0]),TutorialPlan.Focus(level,state,move),null,false,move);
            else PresentLesson(TutorialPlan.ChargeText(RuleEngine.SaleMovesLeft(level,state)==1),TutorialPlan.Focus(level,state,move),saleTagRoot,false,move);
        }

        private IEnumerator FindLessonItem()
        {
            yield return null;
            var slice=System.Diagnostics.Stopwatch.StartNew();
            int cell=-1;
            foreach(var found in TutorialPlan.SuggestHit(level,state))
            {
                if(found!=null){if(found.Length>0)cell=found[0];break;}
                if(slice.Elapsed.TotalMilliseconds<TutorialSliceMilliseconds)continue;
                yield return null;slice.Restart();
            }
            lessonSearch=null;
            // Without a proven item the words stay and the hand keeps away.
            PresentLesson(TutorialPlan.PickText(cell>=0),cell<0?null:new[]{cell},null,false,null,tap:cell<0?null:tileImages[cell].rectTransform);
        }

        private void PresentLesson(string text,int[] cells,RectTransform ring,bool list,Move move,string face=VisualIds.Player+"_P03",RectTransform tap=null)
        {
            lessonFace.sprite=VisualSlot.Find(face)??lessonFace.sprite;
            lessonText.text=text??"";
            lessonCard.gameObject.SetActive(text!=null);
            lessonCells=cells??System.Array.Empty<int>();lightList=list;ringTarget=ring;
            lessonDim.gameObject.SetActive(lessonCells.Length>0||LightsSlot);
            lessonRing.gameObject.SetActive(ring!=null);
            handFrom=handTo=-1;
            if(move!=null)(handFrom,handTo)=TutorialPlan.Drag(level,state,move);
            handTap=tap;
            lessonHand.gameObject.SetActive((move!=null||tap!=null)&&lessonHandImage.enabled);
            lessonShown=0;lessonReady=true;
            PlaceLesson();
        }

        private bool LightsSlot=>ringTarget!=null&&LessonBooster.HasValue&&ringTarget==LessonSlot.Icon.rectTransform;

        // Everything is placed from the live layout each frame, so rotation, resizing and safe areas need no special case.
        private void PlaceLesson()
        {
            var row=LessonRect(playerAvatar!=null?(RectTransform)playerAvatar.transform:header);
            var bar=LessonRect(header);
            if(lessonCard.gameObject.activeSelf)
            {
                // The card covers the avatar row exactly; its picture has a 28 px shadow margin and a 14 px foot.
                var versus=GameplayHudLayout.VersusRowBox;
                float width=Mathf.Min(lessonLayer.rect.width-12,bar.width*1.0f),bottom=bar.yMin+bar.height*versus.Y0,top=bar.yMin+bar.height*versus.Y1;
                top=Mathf.Max(top,row.yMax);bottom=Mathf.Min(bottom,row.yMin);
                // The Rival countdown hangs below that row; half a capsule must not stick out under the card.
                if(ringTarget==rivalCountdownRoot)bottom=Mathf.Max(bottom,CountdownPill().yMax+17); // The lesson is about it: clear of the pink foot too.
                else if(rivalCountdownRoot.gameObject.activeSelf)bottom=Mathf.Min(bottom,LessonRect(rivalCountdownRoot).yMin+4);
                float height=top-bottom+10;
                lessonCard.anchoredPosition=new Vector2(bar.center.x,(top+bottom)*.5f-3);
                lessonCard.sizeDelta=new Vector2(width+56,height+70);
                float pop=feel.reducedMotion?1:Mathf.Clamp01(lessonShown/.26f),q=pop-1;
                lessonCard.localScale=Vector3.one*(.86f+.14f*(1+2.4f*q*q*q+1.4f*q*q));
                var face=(RectTransform)lessonCard.Find("TutorialFace");
                float side=height*.94f;
                face.anchorMin=face.anchorMax=new Vector2(0,.5f);face.pivot=new Vector2(0,.5f);
                face.sizeDelta=new Vector2(side,side);face.anchoredPosition=new Vector2(38,7);
                var words=lessonText.rectTransform;
                words.anchorMin=Vector2.zero;words.anchorMax=Vector2.one;
                words.offsetMin=new Vector2(28+side+34,28+14+14);words.offsetMax=new Vector2(-28-34,-28-14);
            }
            if(lessonDim.gameObject.activeSelf&&lessonDimMaterial!=null)
            {
                int n=0;
                foreach(int cell in lessonCells)
                    if(n<lessonHoles.Length-3)lessonHoles[n++]=Hole(LessonRect(tileImages[cell].rectTransform),2);
                // The countdown number sits on the corner of its cell and must not be cut by the dim.
                foreach(var count in threatCounts)
                    if(n<lessonHoles.Length-3&&count.Root.gameObject.activeSelf&&count.Group.alpha>.5f)lessonHoles[n++]=Hole(LessonRect(count.Root),1);
                if(lightList)
                {
                    var list=LessonRect(goalsInner);
                    lessonHoles[n++]=Hole(Inset(list,.031f,.965f,.100f,.790f),0);
                    lessonHoles[n++]=Hole(Inset(list,.272f,.728f,.735f,.945f),0);
                }
                if(ringTarget==saleTagRoot)lessonHoles[n++]=Hole(SaleTagRect(),4);
                if(ringTarget==rivalCountdownRoot)lessonHoles[n++]=Hole(CountdownPill(),2);
                if(LightsSlot)lessonHoles[n++]=Hole(LessonSlotRect(),3);
                var area=lessonLayer.rect;
                lessonDimMaterial.SetVector("_Area",new Vector4(area.width,area.height,area.width*.5f,area.height*.5f));
                lessonDimMaterial.SetVectorArray("_Holes",lessonHoles);
                lessonDimMaterial.SetInt("_Count",n);
                lessonDimMaterial.SetFloat("_Sharp",Mathf.Max(.01f,canvas.scaleFactor));
            }
            if(ringTarget!=null)
            {
                var around=LightsSlot?LessonSlotRect():ringTarget==saleTagRoot?SaleTagRect():ringTarget==rivalCountdownRoot?CountdownPill():Inset(LessonRect(ringTarget),.03f,.97f,-.02f,1.0f);
                lessonRing.anchoredPosition=around.center;
                lessonRing.sizeDelta=around.size+Vector2.one*68;
                lessonRing.localScale=Vector3.one*(feel.reducedMotion?1:1+.018f*Mathf.Sin(lessonShown*Mathf.PI));
            }
            if(handFrom>=0&&lessonHand.gameObject.activeSelf)
            {
                Rect a=LessonRect(tileImages[handFrom].rectTransform),b=LessonRect(tileImages[handTo].rectTransform);
                var (travel,scale,alpha)=TutorialPlan.SwipeAt(lessonShown,feel.reducedMotion);
                lessonHand.anchoredPosition=Vector2.Lerp(a.center,b.center,travel);
                lessonHand.sizeDelta=Vector2.one*Mathf.Lerp(CellSide(handFrom),CellSide(handTo),travel)*TutorialPlan.HandPerCell;
                lessonHand.localScale=Vector3.one*scale;
                lessonHandImage.color=new Color(1,1,1,alpha);
            }
            else if(handTap!=null&&lessonHand.gameObject.activeSelf)
            {
                var (lift,scale)=TutorialPlan.TapAt(lessonShown,feel.reducedMotion);
                float side=CellSide(tileImages.Count/2);
                lessonHand.anchoredPosition=LessonRect(handTap).center+new Vector2(.10f,-.16f)*side*lift;
                lessonHand.sizeDelta=Vector2.one*side*TutorialPlan.HandPerCell;
                lessonHand.localScale=Vector3.one*scale;
                lessonHandImage.color=Color.white;
            }
        }
        // The capsule itself; its root is wider on tablets.
        private Rect CountdownPill()=>LessonRect(warningBackdrop.rectTransform);
        private Rect SaleTagRect()
        {
            // The aspect-locked tag picture, without its transparent margin.
            var tag=LessonRect(saleTagRoot);
            float width=Mathf.Min(tag.width,tag.height*GameplayHudLayout.SaleTagAspect),height=width/GameplayHudLayout.SaleTagAspect;
            return new Rect(tag.center.x-width*.5f-6,tag.center.y-height*.5f-4,width+12,height*.90f+8);
        }
        // Rect of any game element in the lesson layer, relative to its centre.
        private Rect LessonRect(RectTransform source)
        {
            source.GetWorldCorners(lessonCorners);
            Vector2 min=lessonLayer.InverseTransformPoint(lessonCorners[0]),max=lessonLayer.InverseTransformPoint(lessonCorners[2]);
            return new Rect(min,max-min);
        }
        private static Rect Inset(Rect r,float x0,float x1,float y0,float y1)=>
            new Rect(r.x+r.width*x0,r.y+r.height*y0,r.width*(x1-x0),r.height*(y1-y0));
        private static Vector4 Hole(Rect r,float grow)=>new Vector4(r.center.x,r.center.y,r.width*.5f+grow,r.height*.5f+grow);
    }
}
