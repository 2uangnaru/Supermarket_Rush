using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SupermarketRush.Core;

namespace SupermarketRush.Mobile
{
    // Temporary debug art only. The approved grocery/character assets replace these views.
    public sealed class MobilePrototype : MonoBehaviour
    {
        private LevelCatalog catalog;
        private Level level;
        private State state;
        private int levelIndex, selected=-1, activePointer=int.MinValue;
        private Vector2 pointerStart;
        private int pointerCell=-1;
        private bool busy;
        private Font font;
        private RectTransform board, safe, header, footer, reaction;
        private Text title, goals, warning, playerFace, rivalFace, result, reactionText, tutorialText;
        private TutorialCue tutorialCue;
        private int invalidAttempts;
        private readonly List<Outline> tutorialOutlines=new List<Outline>();
        private MobileResponsiveLayout layout;
        private readonly List<Image> tileImages=new List<Image>();
        private readonly List<Text> tileLabels=new List<Text>();
        private readonly Stack<State> undo=new Stack<State>();
        private readonly List<Button> controls=new List<Button>();
        private static readonly Color Wood=new Color32(126,81,53,255);
        private static readonly Color Tile=new Color32(209,167,120,255);
        private static readonly Color Danger=new Color32(225,113,112,255);
        private static readonly Color Empty=new Color32(156,116,83,255);
        private static readonly Color Cream=new Color32(255,240,215,255);
        private static readonly Color Ink=new Color32(65,42,64,255);
        private static readonly Color Purple=new Color32(101,65,135,255);

        private void Start()
        {
            Application.targetFrameRate=60;
            Screen.orientation=ScreenOrientation.Portrait;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            catalog=LevelLoader.Load();
            BuildCanvas();
            Load(0);
        }
        private void BuildCanvas()
        {
            var canvasGO=new GameObject("PrototypeCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform,false);
            var canvas=canvasGO.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=.5f;
            var root=canvasGO.GetComponent<RectTransform>();
            var background=Panel(root,"Background",new Color32(205,179,219,255));Stretch(background,0,0,1,1);
            safe=Panel(root,"SafeArea",Color.clear,false);Stretch(safe,0,0,1,1);
            header=Panel(safe,"Header",Cream);board=Panel(safe,"Board",Wood);
            footer=Panel(safe,"Footer",Cream);reaction=Panel(safe,"Reaction",Color.clear,false);
            title=Label(header,"Title",Ink,42);Stretch(title.rectTransform,.02f,.83f,.98f,1);
            goals=Label(header,"Goals",Ink,38);Stretch(goals.rectTransform,.02f,.58f,.98f,.83f);
            playerFace=Label(header,"Player",Ink,30);Stretch(playerFace.rectTransform,.02f,.36f,.46f,.58f);
            rivalFace=Label(header,"Rival",Purple,30);Stretch(rivalFace.rectTransform,.54f,.36f,.98f,.58f);
            warning=Label(header,"Warning",new Color32(166,32,45,255),32);Stretch(warning.rectTransform,.02f,.18f,.98f,.36f);
            tutorialText=Label(header,"Tutorial",Purple,30);Stretch(tutorialText.rectTransform,.02f,0,.98f,.18f);
            result=Label(footer,"Result",Ink,30);Stretch(result.rectTransform,.02f,.66f,.98f,1);
            AddControl("Prev",0,()=>Load(Math.Max(0,levelIndex-1)));
            AddControl("Restart",1,()=>Load(levelIndex));
            AddControl("Undo",2,Undo);
            AddControl("Hint",3,Hint);
            AddControl("Next",4,()=>Load(Math.Min(catalog.levels.Length-1,levelIndex+1)));
            reactionText=Label(reaction,"ReactionText",Purple,36);Stretch(reactionText.rectTransform,0,0,1,1);
            var grid=board.gameObject.AddComponent<GridLayoutGroup>();
            layout=canvasGO.AddComponent<MobileResponsiveLayout>();
            layout.Configure(safe,header,board,footer,reaction,grid);
            layout.LayoutChanged+=CancelGesture;
            if(FindObjectOfType<EventSystem>()==null)
                new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        }
        private static RectTransform Panel(RectTransform parent,string name,Color color,bool image=true)
        {
            var go=new GameObject(name,typeof(RectTransform));
            var rect=go.GetComponent<RectTransform>();rect.SetParent(parent,false);
            if(image){var graphic=go.AddComponent<Image>();graphic.color=color;graphic.raycastTarget=false;}
            return rect;
        }
        private Text Label(RectTransform parent,string name,Color color,int maxSize)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));
            var text=go.GetComponent<Text>();text.rectTransform.SetParent(parent,false);
            text.font=font;text.color=color;text.alignment=TextAnchor.MiddleCenter;
            text.resizeTextForBestFit=true;text.resizeTextMinSize=10;text.resizeTextMaxSize=maxSize;
            text.fontSize=maxSize;text.raycastTarget=false;
            return text;
        }
        private static void Stretch(RectTransform r,float x0,float y0,float x1,float y1)
        {
            r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);
            r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
        }
        private void AddControl(string text,int i,Action action)
        {
            var r=Panel(footer,text,Purple);r.GetComponent<Image>().raycastTarget=true;
            Stretch(r,.01f+i*.20f,.12f,.19f+i*.20f,.62f);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();
            b.onClick.AddListener(()=>{if(!busy)action();});
            var label=Label(r,"Label",Color.white,28);label.text=text;Stretch(label.rectTransform,0,0,1,1);
            controls.Add(b);
        }
        private void Load(int i)
        {
            if(busy)return;
            levelIndex=i;level=catalog.levels[i];state=RuleEngine.Start(level);
            undo.Clear();selected=-1;CancelGesture();
            for(int j=board.childCount-1;j>=0;j--){var old=board.GetChild(j);old.gameObject.SetActive(false);Destroy(old.gameObject);}
            tileImages.Clear();tileLabels.Clear();tutorialOutlines.Clear();invalidAttempts=0;
            for(int j=0;j<level.rows*level.columns;j++)
            {
                var tile=Panel(board,"Cell_"+j,Tile);var image=tile.GetComponent<Image>();image.raycastTarget=true;
                var label=Label(tile,"Item",Ink,54);Stretch(label.rectTransform,.04f,.04f,.96f,.96f);
                var input=tile.gameObject.AddComponent<PrototypeTileInput>();input.Owner=this;input.Index=j;
                var outline=tile.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(45,170,105,255);outline.effectDistance=new Vector2(3,-3);outline.enabled=false;
                tileImages.Add(image);tileLabels.Add(label);tutorialOutlines.Add(outline);
            }
            layout.SetBoardSize(level.rows,level.columns);
            SetFaces("Ready","Watching");result.text="Tap adjacent items or swipe";
            reactionText.text="";
            RefreshTutorial();Render(state.Board,state.Remaining);
        }
        private void SetFaces(string p,string r){playerFace.text="PLAYER: "+p;rivalFace.text="RIVAL: "+r;}
        private string Item(char v)
        {
            switch(v){case 'T':return "TOM";case 'M':return "MILK";case 'C':return "CHEESE";case 'E':return "EGG";case 'L':return "LEAF";case 'S':return "MEAT";default:return "";}
        }
        private void RefreshTutorial(bool explicitHint=false)
        {
            tutorialCue=TutorialGuide.GetCue(level,state,invalidAttempts,explicitHint);
        }
        private void Render(string b,IReadOnlyDictionary<char,int> remaining)
        {
            var warnings=RuleEngine.Warnings(level,state);
            var zone=new HashSet<int>(warnings.SelectMany(e=>e.zone.Select(p=>RuleEngine.Index(level,p.row,p.column))));
            title.text="Level "+level.id+"  |  Turn "+state.Turn;
            goals.text=string.Join("    ",level.goals.Select(g=>Item(g.item[0])+" "+(g.count-remaining[g.item[0]])+"/"+g.count));
            warning.text=string.Join(" / ",warnings.Select(e=>"Rival: "+Item(e.target[0])+" x"+e.capacity+" in "+(e.triggerTurn+e.countdown-state.Turn)+" moves"));
            tutorialText.text=busy?"":tutorialCue?.Text??"";
            for(int j=0;j<b.Length;j++)
            {
                tileImages[j].color=j==selected?new Color32(239,225,100,255):zone.Contains(j)?Danger:b[j]=='.'?Empty:Tile;
                tileLabels[j].text=Item(b[j]);
                tutorialOutlines[j].enabled=!busy&&tutorialCue!=null&&tutorialCue.Cells.Contains(j);
            }
            foreach(var button in controls)button.interactable=!busy;
        }
        public void PointerDown(int index,PointerEventData e)
        {
            if(busy||state.Outcome!=Outcome.Playing||state.Board[index]=='.'||activePointer!=int.MinValue)return;
            activePointer=e.pointerId;pointerStart=e.position;pointerCell=index;
        }
        public void PointerUp(int index,PointerEventData e)
        {
            if(e.pointerId!=activePointer)return;
            int from=pointerCell;Vector2 delta=e.position-pointerStart;CancelGesture();
            if(busy||from<0||state.Outcome!=Outcome.Playing)return;
            float pixelCell=layout.CellSize*board.GetComponentInParent<Canvas>().scaleFactor;
            if(delta.magnitude>=Mathf.Max(8,pixelCell*.25f))
            {
                int row=from/level.columns+1,col=from%level.columns+1,r=row,c=col;
                if(Mathf.Abs(delta.x)>Mathf.Abs(delta.y))c+=(delta.x>0?1:-1);else r+=(delta.y>0?-1:1);
                TryMove(new Move(row,col,r,c));return;
            }
            if(selected==from){selected=-1;Render(state.Board,state.Remaining);return;}
            if(selected>=0)
            {
                int row=selected/level.columns+1,col=selected%level.columns+1,r=from/level.columns+1,c=from%level.columns+1;
                if(Math.Abs(row-r)+Math.Abs(col-c)==1){TryMove(new Move(row,col,r,c));return;}
            }
            selected=from;Render(state.Board,state.Remaining);
        }
        private void CancelGesture(){activePointer=int.MinValue;pointerCell=-1;}
        private void OnApplicationPause(bool paused){if(paused)CancelGesture();}
        private void OnApplicationFocus(bool focus){if(!focus)CancelGesture();}
        private void TryMove(Move move)
        {
            if(busy)return;
            selected=-1;var next=RuleEngine.Play(level,state,move);
            if(!next.Valid){invalidAttempts++;result.text="No match - turn unchanged";RefreshTutorial();Render(state.Board,state.Remaining);return;}
            invalidAttempts=0;
            undo.Push(state);StartCoroutine(Animate(next));
        }
        private IEnumerator Animate(TurnResult next)
        {
            busy=true;reactionText.text="";
            foreach(var f in next.Frames)
            {
                switch(f.Kind)
                {
                    case FrameKind.Match:SetFaces("Happy","Surprised");result.text="Match!";break;
                    case FrameKind.Grab:SetFaces("Oh no!","Got it!");result.text="Rival took "+f.Cells.Length+" "+Item(f.Target);reactionText.text="RIVAL GOT IT";break;
                    case FrameKind.Miss:SetFaces("Nice save!","Missed!");result.text="Nice Save!";reactionText.text="JUST IN TIME";break;
                }
                Render(f.Board,f.Remaining);
                yield return new WaitForSecondsRealtime(f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss?.30f:.12f);
            }
            state=next.State;busy=false;
            if(state.Outcome==Outcome.Win){SetFaces("WIN!","Next time!");result.text="WIN - Shopping list complete";}
            else if(state.Outcome==Outcome.Lose){SetFaces("Try again","Happy");result.text=state.Reason=="stock"?"LOSE - Not enough stock":"LOSE - No valid moves";}
            RefreshTutorial();Render(state.Board,state.Remaining);
            // Reaction presentation must not block the next input.
            StartCoroutine(ClearReaction(reactionText.text));
        }
        private IEnumerator ClearReaction(string text)
        {yield return new WaitForSecondsRealtime(.6f);if(reactionText.text==text)reactionText.text="";}
        private void Undo()
        {
            if(undo.Count==0)return;state=undo.Pop();selected=-1;CancelGesture();reactionText.text="";
            invalidAttempts=0;RefreshTutorial();SetFaces("Ready","Watching");result.text="Undo (GD only)";Render(state.Board,state.Remaining);
        }
        private void Hint()
        {
            if(state.Outcome!=Outcome.Playing)return;
            selected=-1;RefreshTutorial(true);
            result.text=tutorialCue.SuggestedMove!=null?"Hint: swap outlined items":"No verified hint available";
            Render(state.Board,state.Remaining);
        }
    }

    public sealed class PrototypeTileInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public MobilePrototype Owner;public int Index;
        public void OnPointerDown(PointerEventData e){Owner.PointerDown(Index,e);}
        public void OnPointerUp(PointerEventData e){Owner.PointerUp(Index,e);}
    }
}
