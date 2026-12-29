using System;
using System.Collections;
using System.Collections.Generic;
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
        // Endlessness is a presentation of engine frames, never a second rule engine.
        private RectTransform erRegisterRoot,erSaleRoot,erChargeTrack;
        private Image[] erSegmentFills;
        private int erHudThreshold;
        private bool erHudReady,erFastForward,erSaleAnimating,erVibrated,erLayoutKnown,erAudioPaused,erBannerIsSaleArt;
        private int erScoreFrom,erScoreTarget,erScoreShown,erBestAtStart,erLastCharge,erLastMatchCell=-1;
        private float erScoreElapsed,erScoreDuration,erGainElapsed,erBannerElapsed,erRecordElapsed,erChargePulse;
        private float erBannerPop=1f,erStampClock,erStampImpact=-1f,erInvalidElapsed;
        private Color erBannerTint;
        private Vector2 erLastGridSize,erLastContentSize,erLastGridPosition,erChargeStart;
        private readonly float[] erStampAges=new float[EndlessSnapshot.Count];
        private int erInvalidA=-1,erInvalidB=-1;
        private Image erChargeFlight;
        private float erChargeElapsed;
        private AudioSource erCueVoice,erAccentVoice;
        private readonly Stack<Image> erFreeFx=new Stack<Image>();
        private readonly HashSet<Image> erActiveFx=new HashSet<Image>();
        private readonly List<Image> erRecordSparks=new List<Image>();
        private struct ERScoreOrb
        {
            public Image Visual;
            public Vector2 Start, Control, End;
            public Color Tint;
            public float Elapsed, Delay, Duration;
        }
        private struct ERFloatPopup
        {
            public TMP_Text Label;
            public Vector2 Start;
            public Color BaseColor;
            public float Elapsed, Duration, Rise;
        }
        private readonly List<ERScoreOrb> erScoreOrbs=new List<ERScoreOrb>();
        private readonly Stack<TMP_Text> erFreeFloats=new Stack<TMP_Text>();
        private readonly List<ERFloatPopup> erActiveFloats=new List<ERFloatPopup>();
        private float erScorePopElapsed=1f, erShakeElapsed=1f, erShakeDuration=.22f, erShakeMag;
        private const int ERReceiptMaxRows=4;
        private const float ERReceiptMaskY0=.788f, ERReceiptMaskY1=1.320f, ERReceiptSheetH=.340f;
        private sealed class ERFlyingReceipt
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public TMP_Text[] Rows;
            public float Elapsed, Duration;
            public Vector2 Origin;
            public float DriftDir;
            public bool Active;
        }
        private RectTransform erReceiptSheet;
        private TMP_Text[] erReceiptRows;
        private ERFlyingReceipt[] erFlyingReceipts;
        private readonly List<string> erReceiptLines=new List<string>(ERReceiptMaxRows);
        private float erReceiptProgress, erReceiptTarget, erReceiptBump;
        private int erReceiptFlyCursor;

        private bool ERAnimateNow=>!feel.reducedMotion&&!erFastForward;
        private static float EROut(float p)=>EndlessRushFeel.EaseOut(p);
        private static float ERPulse(float p)=>EndlessRushFeel.Beat(p);

        private void ERResetFeel()
        {
            erRegisterRoot=erSaleRoot=erChargeTrack=null;erSegmentFills=null;erHudThreshold=0;
            erHudReady=erFastForward=erSaleAnimating=erVibrated=erLayoutKnown=erAudioPaused=erBannerIsSaleArt=false;
            erScoreFrom=erScoreTarget=erScoreShown=erBestAtStart=erLastCharge=0;erLastMatchCell=-1;
            erScoreElapsed=erScoreDuration=0;erGainElapsed=EndlessRushFeel.ScoreGainSeconds;
            erBannerElapsed=EndlessRushFeel.BannerSeconds;erRecordElapsed=EndlessRushFeel.RecordPulseSeconds;erChargePulse=1;
            erStampClock=0;erStampImpact=-1;erInvalidA=erInvalidB=-1;erChargeFlight=null;erChargeElapsed=0;
            for(int i=0;i<erStampAges.Length;i++)erStampAges[i]=-1f;
            erRecordSparks.Clear();erScoreOrbs.Clear();erActiveFloats.Clear();erFreeFloats.Clear();erFreeFx.Clear();erActiveFx.Clear();
            erScorePopElapsed=1f;erShakeElapsed=1f;erShakeDuration=.22f;erShakeMag=0f;
            erReceiptSheet=null;erReceiptRows=null;erFlyingReceipts=null;erReceiptLines.Clear();
            erReceiptProgress=erReceiptTarget=erReceiptBump=0f;erReceiptFlyCursor=0;
            if(erBoard!=null)erBoard.anchoredPosition=Vector2.zero;
            if(erScore!=null)erScore.rectTransform.localScale=Vector3.one;
            if(erCueVoice!=null)erCueVoice.Stop();if(erAccentVoice!=null)erAccentVoice.Stop();
            erCueVoice=erAccentVoice=null;
        }
        private void ERCreateAudio()
        {
            erCueVoice=erRoot.gameObject.AddComponent<AudioSource>();
            erAccentVoice=erRoot.gameObject.AddComponent<AudioSource>();
            foreach(var voice in new[]{erCueVoice,erAccentVoice})
            {voice.playOnAwake=false;voice.spatialBlend=0;voice.loop=false;voice.dopplerLevel=0;}
        }
        private void ERSound(string id,float gain=1,float pitch=1,bool accent=false)
        {
            if(!enableSound||appPaused||!appFocused||erFastForward||string.IsNullOrEmpty(id))return;
            var voice=accent?erAccentVoice:erCueVoice;if(voice==null)return;
            if(!soundCache.TryGetValue(id,out var clip)){clip=Resources.Load<AudioClip>("Audio/"+id);soundCache[id]=clip;}
            if(clip==null)return;
            // Two independent short voices; no changing pitch on the campaign AudioSource.
            voice.Stop();voice.pitch=Mathf.Clamp(pitch,.85f,1.45f);
            voice.PlayOneShot(clip,sfxVolume*Mathf.Clamp01(gain));
        }
        private void ERHaptic()
        {
            // Platform's standard vibration, deliberately one meaningful event per move.
            if(!enableHaptics||erVibrated||appPaused||!appFocused||erFastForward||!Application.isMobilePlatform)return;
            erVibrated=true;Handheld.Vibrate();
        }

        private void ERMakeChargeSegments(int threshold)
        {
            if(erChargeTrack==null)return;
            if(erSegments!=null)foreach(var old in erSegments)if(old!=null){old.gameObject.SetActive(false);Destroy(old.gameObject);}
            erHudThreshold=threshold;int count=EndlessRushFeel.SegmentCount(threshold);
            erSegments=new Image[count];erSegmentFills=new Image[count];
            float padX=.036f, gap=.028f;
            float usable=1f-padX*2f-gap*(count-1);
            float segW=usable/count;
            for(int i=0;i<count;i++)
            {
                float x0=padX+i*(segW+gap);
                var segment=ERSkinImage(erChargeTrack,"ER_SALE_SEG_"+i,ERSkin.AmberSegment,
                    x0,.16f,x0+segW,.84f,new Color32(195,122,52,255));
                erSegments[i]=segment;
                // An exact fractional fill even if a future engine config raises the threshold above eight.
                erSegmentFills[i]=ERSkinImage(segment.rectTransform,"ER_SALE_SEG_FILL_"+i,ERSkin.GoldFill,0,0,0,1);
            }
        }
        private void ERSetCharge(int charge,int threshold)
        {
            if(erHudThreshold!=threshold||erSegmentFills==null)ERMakeChargeSegments(threshold);
            erCharge.text=$"{charge}/{threshold}";
            for(int i=0;i<erSegmentFills.Length;i++)
            {
                float fill=EndlessRushFeel.SegmentFill(charge,threshold,i);
                erSegmentFills[i].enabled=fill>0;
                erSegmentFills[i].rectTransform.anchorMax=new Vector2(fill,1);
            }
        }
        private void ERUpdateScoreReadout()
        {
            erScore.text=erScoreShown.ToString("N0");
            string bestLine="BEST "+Math.Max(erBestAtStart,erScoreShown).ToString("N0");
            erBest.text=bestLine;
            // Optically center the Crown + BEST <n> group inside the register cream face (handles 0, 5,000, 123,456+).
            if(erBestCrown!=null)
            {
                float textW=Mathf.Clamp(.18f+bestLine.Length*.034f,.30f,.54f);
                float crownW=.115f, gap=.018f;
                float startX=Mathf.Max(.14f,.50f-(crownW+gap+textW)*.5f);
                Stretch(erBestCrown.rectTransform,startX,.235f,startX+crownW,.372f);
                Stretch(erBest.rectTransform,startX+crownW+gap,.232f,Mathf.Min(.88f,startX+crownW+gap+textW+.08f),.370f);
            }
            float ratio=EndlessRushFeel.RecordRatio(erScoreShown,erBestAtStart);
            erFill.enabled=ratio>.001f;
            erFill.rectTransform.anchorMax=new Vector2(.016f+.968f*ratio,.87f);
            // Nothing to break on the very first run, so the badge would only sit there from the first match on.
            if(!erRecordShown&&erBestAtStart>0&&erScoreShown>erBestAtStart)
            {
                erRecordShown=true;erRecord.gameObject.SetActive(true);erRecordElapsed=0;
                if(ERAnimateNow)
                {
                    ERSound(FeedbackPlanner.WinSound,.78f,1.1f,true);ERHaptic();
                    for(int i=0;i<5;i++)
                    {
                        var img=ERAcquireFx("ER_RECORD_SPARK","VFX_SALE_SPARKLE",ERHudPosition(erRecord.rectTransform),ERUnit()*.47f);
                        erRecordSparks.Add(img);
                    }
                }
            }
        }
        private void ERHud(EndlessSnapshot s)
        {
            if(!erHudReady)
            {
                erHudReady=true;erBestAtStart=s.BestAtStart;
                erScoreFrom=erScoreTarget=erScoreShown=s.Score;erLastCharge=s.SaleCharge;
                erRecordShown=s.BestAtStart>0&&s.Score>s.BestAtStart;
                erRecord.gameObject.SetActive(erRecordShown);ERUpdateScoreReadout();ERSetCharge(s.SaleCharge,s.SaleThreshold);
                return;
            }
            if(s.Score!=erScoreTarget)
            {
                long delta=(long)s.Score-erScoreTarget;erScoreFrom=erScoreShown;erScoreTarget=s.Score;
                erScoreElapsed=0;erScoreDuration=EndlessRushFeel.ScoreDuration(delta);
                if(delta>0)
                {
                    erBonus.text="+"+delta.ToString("N0");erBonus.gameObject.SetActive(true);
                    erGainElapsed=0;
                }
                if(!ERAnimateNow||delta<0)
                {erScoreShown=erScoreTarget;ERUpdateScoreReadout();}
            }
            // Charge is observed from the snapshot, never inferred from Match/Raid counts.
            if(s.SaleCharge>erLastCharge&&ERAnimateNow)
                ERBeginChargeFlight();
            erLastCharge=s.SaleCharge;
            ERSetCharge(s.SaleCharge,s.SaleThreshold);
        }
        private void ERFinalizeScore()
        {
            erScoreShown=erScoreTarget;erScoreElapsed=erScoreDuration;
            ERUpdateScoreReadout();
        }
        private void ERShowBanner(string text,int intensity)
        {
            bool active=!string.IsNullOrEmpty(text);
            erFeedback.text=text;erFeedback.gameObject.SetActive(active);
            // Temporarily yield the HUD-Board bridge slot while Combo / Flash Sale / Nice Save banner pops!
            if(erFooterPill!=null)erFooterPill.gameObject.SetActive(!active);
            erBannerElapsed=0f;erBannerPop=1.04f+Mathf.Clamp(intensity,1,5)*.048f;
            erBannerIsSaleArt=active&&text=="FLASH SALE!"&&erSaleBannerArt!=null&&erSaleBannerArt.sprite!=null;
            erBannerTint=erBannerIsSaleArt?new Color(1,1,1,0):intensity>=3?Color.white:TypographyPalette.TextCream;
            erFeedback.color=erBannerTint;erFeedback.rectTransform.localScale=Vector3.one;
            if(erBannerGlow!=null)
            {
                erBannerGlow.gameObject.SetActive(active&&(intensity>=2||erBannerIsSaleArt));
                erBannerGlow.color=new Color(1,1,1,.92f);
                erBannerGlow.rectTransform.localScale=Vector3.one;
            }
            if(erSaleBannerArt!=null)
            {
                erSaleBannerArt.gameObject.SetActive(erBannerIsSaleArt);
                erSaleBannerArt.color=Color.white;
                erSaleBannerArt.rectTransform.localScale=Vector3.one;
            }
        }

        private float ERUnit()=>erGrid==null?48f:Mathf.Max(1,erGrid.rect.width/7f);
        private Vector2 ERHudPosition(RectTransform target)=>erFx.InverseTransformPoint(target.position);
        private Vector2 ERCellPosition(int index)=>ERHudPosition(erCells[index].Root);
        private Image ERAcquireFx(string id,string asset,Vector2 center,float side)
        {
            var img=erFreeFx.Count>0?erFreeFx.Pop():Panel(erFx,id,Color.clear).GetComponent<Image>();
            var rect=img.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
            rect.sizeDelta=new Vector2(side,side);rect.anchoredPosition=center;
            rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
            VisualSlot.Skin(img,asset,Color.clear,true);img.enabled=img.sprite!=null;img.raycastTarget=false;
            VisualSlot.Mark(img,id);img.gameObject.SetActive(true);rect.SetAsLastSibling();
            erActiveFx.Add(img);return img;
        }
        private Image ERFloating(string id,string asset,int index,float fraction)
            =>ERAcquireFx(id,asset,ERCellPosition(index),ERUnit()*fraction);
        private void ERReleaseFx(Image img)
        {
            if(img==null||!erActiveFx.Remove(img))return;
            img.gameObject.SetActive(false);img.sprite=null;
            if(erFreeFx.Count<EndlessRushFeel.MaxPooledVfx)erFreeFx.Push(img);
            else Destroy(img.gameObject);
        }
        private static Color ERItemTint(char id)
        {
            switch(id)
            {
                case 'T': return new Color32(255,96,88,255);
                case 'M': return new Color32(104,212,255,255);
                case 'B': return new Color32(255,224,78,255);
                case 'O': return new Color32(106,232,126,255);
                default:  return new Color32(255,232,120,255);
            }
        }
        private void ERTriggerBoardShake(float magnitude,float duration=.22f)
        {
            if(!ERAnimateNow||erBoard==null)return;
            erShakeElapsed=0f;erShakeDuration=Mathf.Max(.08f,duration);erShakeMag=Mathf.Max(erShakeMag,magnitude);
        }
        private void ERStopScoreOrbs()
        {
            for(int i=erScoreOrbs.Count-1;i>=0;i--)ERReleaseFx(erScoreOrbs[i].Visual);
            erScoreOrbs.Clear();
        }
        private void ERSpawnScoreOrbs(IReadOnlyList<int> cells)
        {
            if(!ERAnimateNow||erRegisterRoot==null||cells==null||cells.Count==0)return;
            Vector2 end=ERHudPosition(erScore!=null?erScore.rectTransform:erRegisterRoot);
            float unit=ERUnit();
            int maxOrbs=Math.Min(4,cells.Count);
            int stride=Math.Max(1,cells.Count/maxOrbs);
            int spawned=0;
            for(int i=0;i<cells.Count&&spawned<maxOrbs;i+=stride)
            {
                int cell=cells[i];
                Vector2 start=ERCellPosition(cell);
                Color tint=ERItemTint(erDisplayed!=null?erDisplayed.Board[cell]:'B');
                var img=ERAcquireFx("ER_SCORE_ORB","VFX_SALE_SPARKLE",start,unit*.72f);
                img.color=tint;
                float side=((spawned%2==0)?1f:-1f)*unit*(.55f+.22f*spawned);
                Vector2 ctrl=(start+end)*.5f+new Vector2(side,unit*.45f);
                erScoreOrbs.Add(new ERScoreOrb{Visual=img,Start=start,Control=ctrl,End=end,Tint=tint,Elapsed=0f,Delay=spawned*.028f,Duration=.32f});
                spawned++;
            }
        }
        private void ERReleaseFloat(TMP_Text label)
        {
            if(label==null)return;
            label.gameObject.SetActive(false);
            if(erFreeFloats.Count<6)erFreeFloats.Push(label);
            else Destroy(label.gameObject);
        }
        private void ERStopFloats()
        {
            for(int i=erActiveFloats.Count-1;i>=0;i--)ERReleaseFloat(erActiveFloats[i].Label);
            erActiveFloats.Clear();
        }
        private static string ERReceiptItemCode(char id)
        {
            switch(id){case 'T':return "TOM";case 'M':return "MLK";case 'B':return "BAN";case 'O':return "BRC";default:return "ITM";}
        }
        private TMP_Text[] ERBuildReceiptRows(RectTransform sheet,string prefix)
        {
            var rows=new TMP_Text[ERReceiptMaxRows];
            Color ink=new Color32(68,58,50,235);
            for(int i=0;i<ERReceiptMaxRows;i++)
            {
                float y1=.89f-i*.17f;
                float y0=y1-.16f;
                var row=ERCleanText(sheet,prefix+"_ROW_"+i,"",TypographyPresetId.SmallLabel,.11f,y0,.89f,y1,24f,ink);
                row.enableAutoSizing=true;row.fontSizeMin=2f;row.fontSizeMax=24f;
                row.margin=Vector4.zero;row.alignment=TextAlignmentOptions.Center;
                row.fontStyle=FontStyles.Bold;row.overflowMode=TextOverflowModes.Overflow;
                row.raycastTarget=false;
                row.gameObject.SetActive(false);
                rows[i]=row;
            }
            return rows;
        }
        // Option C: Realistic white thermal receipt feeding straight out of the register slot, then tearing & fluttering away in an S-curve.
        private void ERBuildReceipt(RectTransform register)
        {
            var mask=Panel(register,"ER_RECEIPT_MASK",Color.clear,false);
            Stretch(mask,.260f,ERReceiptMaskY0,.740f,ERReceiptMaskY1);
            mask.gameObject.AddComponent<RectMask2D>();

            var sheetImg=ERSkinImage(mask,"ER_RECEIPT_SHEET",ERSkin.ReceiptPaper,.052f,0f,.948f,.639f);
            sheetImg.pixelsPerUnitMultiplier=3.2f;
            erReceiptSheet=sheetImg.rectTransform;
            erReceiptRows=ERBuildReceiptRows(erReceiptSheet,"ER_RECEIPT");
            erReceiptSheet.gameObject.SetActive(false);

            // Two pre-allocated reusable flying torn receipt slips (zero runtime Instantiate/Destroy -> stable Objects count).
            erFlyingReceipts=new ERFlyingReceipt[2];
            for(int k=0;k<erFlyingReceipts.Length;k++)
            {
                var flyImg=ERSkinImage(register,"ER_RECEIPT_FLY_"+k,ERSkin.ReceiptPaper,.285f,ERReceiptMaskY0,.715f,ERReceiptMaskY0+ERReceiptSheetH);
                flyImg.pixelsPerUnitMultiplier=3.2f;
                var cg=flyImg.gameObject.AddComponent<CanvasGroup>();
                cg.blocksRaycasts=false;cg.interactable=false;
                var rows=ERBuildReceiptRows(flyImg.rectTransform,"ER_RECEIPT_FLY_"+k);
                flyImg.gameObject.SetActive(false);
                erFlyingReceipts[k]=new ERFlyingReceipt{Root=flyImg.rectTransform,Group=cg,Rows=rows,Duration=.76f};
            }
            erReceiptLines.Clear();
            erReceiptProgress=erReceiptTarget=erReceiptBump=0f;
            erReceiptFlyCursor=0;
        }
        private void ERStopFlyingReceipts()
        {
            if(erFlyingReceipts==null)return;
            for(int i=0;i<erFlyingReceipts.Length;i++)
            {
                var f=erFlyingReceipts[i];
                if(f==null)continue;
                f.Active=false;
                if(f.Root!=null)f.Root.gameObject.SetActive(false);
            }
        }
        private void ERApplyReceiptSheetPosition(float rowsValue)
        {
            if(erReceiptSheet==null)return;
            if(rowsValue<=.001f){erReceiptSheet.gameObject.SetActive(false);return;}
            if(!erReceiptSheet.gameObject.activeSelf)erReceiptSheet.gameObject.SetActive(true);
            float maskSpan=ERReceiptMaskY1-ERReceiptMaskY0;
            float sheetMaskH=ERReceiptSheetH/maskSpan;
            // Line 1 rises seamlessly past the static roll (.208 above slot); each extra line feeds upward +.044 (4 lines -> .340, neatly under ENDLESS RUSH).
            float exposedReg=rowsValue<1f?Mathf.Lerp(.125f,.208f,rowsValue):(.208f+(rowsValue-1f)*.044f);
            float bump=erReceiptBump>0f?Mathf.Sin(erReceiptBump*Mathf.PI)*.010f:0f;
            float topFrac=Mathf.Clamp((exposedReg+bump)/maskSpan,0f,.98f);
            erReceiptSheet.anchorMin=new Vector2(.052f,topFrac-sheetMaskH);
            erReceiptSheet.anchorMax=new Vector2(.948f,topFrac);
            erReceiptSheet.offsetMin=erReceiptSheet.offsetMax=Vector2.zero;
        }
        private void ERLaunchTornReceipt()
        {
            if(erFlyingReceipts==null||erRegisterRoot==null||!ERAnimateNow)return;
            var slip=erFlyingReceipts[erReceiptFlyCursor%erFlyingReceipts.Length];
            erReceiptFlyCursor++;
            slip.Active=true;slip.Elapsed=0f;slip.Duration=.76f;
            slip.DriftDir=(erReceiptFlyCursor%2==1)?-1f:-.72f; // always flutter gracefully toward open left sky
            float curRows=Mathf.Clamp(erReceiptProgress,1f,ERReceiptMaxRows);
            float exposedReg=.208f+(curRows-1f)*.044f;
            slip.Root.anchorMin=new Vector2(.285f,ERReceiptMaskY0+exposedReg-ERReceiptSheetH);
            slip.Root.anchorMax=new Vector2(.715f,ERReceiptMaskY0+exposedReg);
            slip.Root.offsetMin=slip.Root.offsetMax=Vector2.zero;
            slip.Origin=slip.Root.anchoredPosition;
            slip.Root.localRotation=Quaternion.identity;
            slip.Root.localScale=Vector3.one;
            slip.Group.alpha=1f;
            for(int i=0;i<ERReceiptMaxRows;i++)
            {
                bool has=i<erReceiptLines.Count;
                slip.Rows[i].gameObject.SetActive(has);
                if(has)slip.Rows[i].text=erReceiptLines[i];
            }
            slip.Root.gameObject.SetActive(true);
        }
        private void ERPrintReceiptLine(IReadOnlyList<int> cells,int gained,int combo)
        {
            if(erReceiptSheet==null||erReceiptRows==null||cells==null||cells.Count==0||gained<=0)return;
            // Pick dominant item code from matched cells before snapshot swaps.
            char dominant='T';
            if(erDisplayed!=null)
            {
                int bestCount=0;
                for(int i=0;i<cells.Count;i++)
                {
                    char c=erDisplayed.Board[cells[i]];
                    if(c==EndlessSnapshot.Empty)continue;
                    int cnt=0;
                    for(int j=0;j<cells.Count;j++)if(erDisplayed.Board[cells[j]]==c)cnt++;
                    if(cnt>bestCount){bestCount=cnt;dominant=c;}
                }
            }
            string suffix=combo>=2?"!":"";
            string line=$"{ERReceiptItemCode(dominant)} x{cells.Count} +{gained}{suffix}";
            if(erReceiptLines.Count>=ERReceiptMaxRows)
            {
                ERLaunchTornReceipt();
                erReceiptLines.Clear();
                erReceiptProgress=feel.reducedMotion?1f:.15f;
            }
            erReceiptLines.Add(line);
            for(int i=0;i<ERReceiptMaxRows;i++)
            {
                bool has=i<erReceiptLines.Count;
                erReceiptRows[i].gameObject.SetActive(has);
                if(has)erReceiptRows[i].text=erReceiptLines[i];
            }
            erReceiptTarget=erReceiptLines.Count;
            erReceiptBump=ERAnimateNow?1f:0f;
            if(!ERAnimateNow)
            {
                erReceiptProgress=erReceiptTarget;
                ERApplyReceiptSheetPosition(erReceiptProgress);
            }
        }
        private void ERTickReceipt(float dt)
        {
            if(erReceiptSheet!=null&&erReceiptTarget>0f)
            {
                if(feel.reducedMotion)
                {
                    erReceiptProgress=erReceiptTarget;erReceiptBump=0f;
                    ERApplyReceiptSheetPosition(erReceiptProgress);
                }
                else
                {
                    float speed=1f-Mathf.Exp(-14f*dt);
                    erReceiptProgress=Mathf.Lerp(erReceiptProgress,erReceiptTarget,speed);
                    if(Mathf.Abs(erReceiptTarget-erReceiptProgress)<.002f)erReceiptProgress=erReceiptTarget;
                    if(erReceiptBump>0f)erReceiptBump=Mathf.Max(0f,erReceiptBump-dt/.16f);
                    ERApplyReceiptSheetPosition(erReceiptProgress);
                }
            }
            if(erFlyingReceipts==null||erRegisterRoot==null)return;
            float regW=Mathf.Max(1f,erRegisterRoot.rect.width);
            float regH=Mathf.Max(1f,erRegisterRoot.rect.height);
            for(int i=0;i<erFlyingReceipts.Length;i++)
            {
                var f=erFlyingReceipts[i];
                if(f==null||!f.Active)continue;
                f.Elapsed+=dt;
                float p=EndlessRushFeel.Clamp01(f.Elapsed/f.Duration);
                if(feel.reducedMotion||p>=1f)
                {
                    f.Active=false;f.Root.gameObject.SetActive(false);
                    continue;
                }
                // Crisp upward tear snap, then graceful lightweight paper S-curve flutter to upper-left!
                float tearLift=p<.14f?EROut(p/.14f)*.08f:.08f;
                float driftP=Mathf.Max(0f,(p-.08f)/.92f);
                float dx=(f.DriftDir*.42f*driftP+Mathf.Sin(driftP*Mathf.PI*2.4f)*.055f)*regW;
                float dy=(tearLift+.18f*driftP-.26f*driftP*driftP)*regH;
                float rot=-f.DriftDir*(6f+20f*driftP)+Mathf.Sin(driftP*Mathf.PI*2.4f)*9f;
                f.Root.anchoredPosition=f.Origin+new Vector2(dx,dy);
                f.Root.localRotation=Quaternion.Euler(0f,0f,rot);
                f.Root.localScale=Vector3.one*Mathf.Lerp(1f,.90f,driftP);
                f.Group.alpha=p>.58f?Mathf.InverseLerp(1f,.58f,p):1f;
            }
        }
        private void ERSpawnBoardFloat(Vector2 pos,string text,Color color,float sizeScale=1f)
        {
            if(!ERAnimateNow||erFx==null||string.IsNullOrEmpty(text))return;
            TMP_Text lbl;
            if(erFreeFloats.Count>0)
            {
                lbl=erFreeFloats.Pop();
                lbl.gameObject.SetActive(true);
            }
            else
            {
                lbl=ERText(erFx,"ER_FLOAT_PTS",text,TypographyPresetId.GameplayCounter,0,0,0,0,54f,color,ERDarkGold);
                var rt=lbl.rectTransform;
                rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);
                rt.sizeDelta=new Vector2(ERUnit()*3.4f,ERUnit()*1.1f);
            }
            lbl.text=text;
            lbl.color=color;
            lbl.rectTransform.anchoredPosition=pos;
            lbl.rectTransform.localScale=Vector3.one*(.75f*sizeScale);
            lbl.rectTransform.SetAsLastSibling();
            erActiveFloats.Add(new ERFloatPopup{Label=lbl,Start=pos,BaseColor=color,Elapsed=0f,Duration=.54f,Rise=ERUnit()*.85f});
        }
        private void ERStopChargeFlight()
        {
            if(erChargeFlight!=null)ERReleaseFx(erChargeFlight);
            erChargeFlight=null;erChargeElapsed=0;
        }
        private void ERBeginChargeFlight()
        {
            ERStopChargeFlight();
            erChargePulse=0;
            if(erLastMatchCell<0||erLastMatchCell>=erCells.Length||erSaleRoot==null)return;
            erChargeStart=ERCellPosition(erLastMatchCell);
            erChargeFlight=ERAcquireFx("ER_CHARGE_COMET","VFX_SALE_ENERGY_TRAIL",erChargeStart,ERUnit()*.92f);
            erChargeElapsed=0;
        }
        private void ERFinishInvalid()
        {
            if(erInvalidA>=0&&erCells[erInvalidA]!=null)erCells[erInvalidA].Product.rectTransform.anchoredPosition=Vector2.zero;
            if(erInvalidB>=0&&erCells[erInvalidB]!=null)erCells[erInvalidB].Product.rectTransform.anchoredPosition=Vector2.zero;
            erInvalidA=erInvalidB=-1;
        }
        private void ERInvalid(int a,int b)
        {
            ERSound(FeedbackPlanner.InvalidSound,.78f);
            if(!ERAnimateNow)return;
            ERFinishInvalid();erInvalidA=a;erInvalidB=b;erInvalidElapsed=0;
        }
        private void ERFinishStamps()
        {
            erStampImpact=-1f;
            for(int i=0;i<erStampAges.Length;i++)
            {
                erStampAges[i]=-1;
                if(erCells[i]==null)continue;
                erCells[i].Stamp.color=Color.white;erCells[i].Stamp.rectTransform.localScale=Vector3.one;
            }
        }
        private void ERStartStamps(IReadOnlyList<int> marks)
        {
            if(marks.Count==0)return;
            ERFinishStamps();
            if(!ERAnimateNow){if(!feel.reducedMotion)ERSound(FeedbackPlanner.SoldOutSound,.85f);return;}
            int first=marks.Min()/7;erStampClock=0;erStampImpact=.08f;
            foreach(int i in marks)
            {
                erStampAges[i]=EndlessRushFeel.StampDelay(i/7,first);
                erCells[i].Stamp.color=new Color(1,1,1,0);
                erCells[i].Stamp.rectTransform.localScale=Vector3.one*1.42f;
            }
        }

        private void ERTick()
        {
            if(erOverlay!=null)
            {
                ERSyncModalSafeArea();
                if(erModalCard!=null&&erModalOpenElapsed<1f)
                {
                    erModalOpenElapsed=Mathf.Min(1f,erModalOpenElapsed+Mathf.Min(Time.unscaledDeltaTime,.05f)/.18f);
                    float s=feel.reducedMotion?1f:Mathf.Lerp(.90f,1f,EROut(erModalOpenElapsed));
                    erModalCard.localScale=Vector3.one*s;
                }
            }
            if(erNav!=null){ERRefreshLobbyLayout();ERPinNav();}
            if(erRoot==null||erBoard==null||erDisplayed==null)return;
            ERRefreshReferenceLayout();
            bool paused=appPaused||!appFocused;
            if(paused!=erAudioPaused)
            {
                erAudioPaused=paused;
                if(paused){erCueVoice?.Pause();erAccentVoice?.Pause();}
                else if(enableSound){erCueVoice?.UnPause();erAccentVoice?.UnPause();}
            }
            if(paused||Input.touchCount>1)erPointer?.Cancel();
            var gridSize=erGrid.rect.size;var contentSize=erContent.rect.size;
            Vector2 gridPosition=erBoard.parent!=null?(Vector2)erBoard.parent.position:(Vector2)erGrid.position;
            if(erLayoutKnown&&(gridSize!=erLastGridSize||contentSize!=erLastContentSize||
                (gridPosition-erLastGridPosition).sqrMagnitude>.01f))
            {
                erPointer?.Cancel();erSelected=-1;ERFinishInvalid();ERFinishStamps();ERStopChargeFlight();ERStopScoreOrbs();ERStopFloats();ERStopFlyingReceipts();
                if(erBoard!=null)erBoard.anchoredPosition=Vector2.zero;
                erShakeElapsed=1f;erShakeMag=0f;
                if(erBusy)erFastForward=true; // finish visual frames at their exact snapshots, not stale coordinates
            }
            erLayoutKnown=gridSize.x>0&&gridSize.y>0;erLastGridSize=gridSize;erLastContentSize=contentSize;erLastGridPosition=gridPosition;
            if(paused)return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.05f),seconds=Time.unscaledTime;
            for(int i=0;i<erCells.Length;i++)
            {
                var cell=erCells[i];
                bool alive=!feel.reducedMotion&&erOverlay==null&&cell.Warning>0;
                ERWarn(cell,i,alive?.5f+.5f*Mathf.Sin(seconds*(cell.Warning==1?8f:4.5f)):0);
                cell.Selection.enabled=i==erSelected;
            }
            if(erInvalidA>=0)
            {
                erInvalidElapsed+=dt;float p=Mathf.Clamp01(erInvalidElapsed/EndlessRushFeel.InvalidSeconds);
                float x=Mathf.Sin(p*Mathf.PI*4)*ERUnit()*.075f*(1-p);
                if(!erBusy)
                {
                    erCells[erInvalidA].Product.rectTransform.anchoredPosition=new Vector2(x,0);
                    erCells[erInvalidB].Product.rectTransform.anchoredPosition=new Vector2(-x,0);
                }
                if(p>=1||erBusy)ERFinishInvalid();
            }
            if(erScoreShown!=erScoreTarget)
            {
                erScoreElapsed+=dt;
                erScoreShown=feel.reducedMotion?erScoreTarget:EndlessRushFeel.ScoreAt(erScoreFrom,erScoreTarget,
                    erScoreDuration<=0?1:erScoreElapsed/erScoreDuration);
                ERUpdateScoreReadout();
            }
            erGainElapsed+=dt;
            if(erBonus.gameObject.activeSelf)
            {
                float p=EndlessRushFeel.Clamp01(erGainElapsed/EndlessRushFeel.ScoreGainSeconds);
                var c=TypographyPalette.TextGold;c.a=feel.reducedMotion?1:1-Mathf.SmoothStep(0,1,Mathf.Max(0,(p-.62f)/.38f));
                erBonus.color=c;erBonus.rectTransform.localScale=Vector3.one*(feel.reducedMotion?1:1+.12f*ERPulse(Mathf.Min(1,p*3)));
                if(p>=1)erBonus.gameObject.SetActive(false);
            }
            erBannerElapsed+=dt;
            if(erFeedback.gameObject.activeSelf)
            {
                float p=EndlessRushFeel.Clamp01(erBannerElapsed/EndlessRushFeel.BannerSeconds);
                float fade=feel.reducedMotion?1:1-Mathf.SmoothStep(0,1,Mathf.Max(0,(p-.70f)/.30f));
                float scale=feel.reducedMotion?1:Mathf.Lerp(1,erBannerPop,ERPulse(Mathf.Min(1,p*3)));
                var c=erBannerTint;if(!erBannerIsSaleArt)c.a=fade;
                erFeedback.color=c;
                erFeedback.rectTransform.localScale=Vector3.one*scale;
                if(erBannerGlow!=null&&erBannerGlow.gameObject.activeSelf)
                {
                    erBannerGlow.color=new Color(1,1,1,.88f*fade);
                    erBannerGlow.rectTransform.localScale=Vector3.one*(.96f+.08f*ERPulse(Mathf.Min(1,p*2)));
                }
                if(erSaleBannerArt!=null&&erSaleBannerArt.gameObject.activeSelf)
                {
                    erSaleBannerArt.color=new Color(1,1,1,fade);
                    erSaleBannerArt.rectTransform.localScale=Vector3.one*scale;
                }
                if(p>=1)
                {
                    erFeedback.text="";erFeedback.gameObject.SetActive(false);
                    if(erFooterPill!=null)erFooterPill.gameObject.SetActive(true);
                    if(erBannerGlow!=null)erBannerGlow.gameObject.SetActive(false);
                    if(erSaleBannerArt!=null)erSaleBannerArt.gameObject.SetActive(false);
                }
            }
            erRecordElapsed+=dt;
            if(erRecordShown)
            {
                float p=EndlessRushFeel.Clamp01(erRecordElapsed/EndlessRushFeel.RecordPulseSeconds);
                erRecord.rectTransform.localScale=Vector3.one*(feel.reducedMotion?1:1+.13f*ERPulse(p));
                var origin=ERHudPosition(erRecord.rectTransform);
                for(int i=erRecordSparks.Count-1;i>=0;i--)
                {
                    var spark=erRecordSparks[i];float x=(i-2)*ERUnit()*.42f;
                    spark.rectTransform.anchoredPosition=origin+new Vector2(x*EROut(p),ERUnit()*(.12f+.32f*EROut(p)));
                    spark.color=new Color(1,.95f,.67f,1-p);
                    if(p>=1||feel.reducedMotion){ERReleaseFx(spark);erRecordSparks.RemoveAt(i);}
                }
            }
            if(erChargeFlight!=null)
            {
                erChargeElapsed+=dt;float p=EndlessRushFeel.Clamp01(erChargeElapsed/EndlessRushFeel.SaleChargeFlight);
                var end=ERHudPosition(erSaleRoot);var pos=Vector2.Lerp(erChargeStart,end,EROut(p));
                pos.x+=ERUnit()*.8f*ERPulse(p);erChargeFlight.rectTransform.anchoredPosition=pos;
                erChargeFlight.rectTransform.localScale=Vector3.one*Mathf.Lerp(.8f,.38f,p);
                if(p>=1||feel.reducedMotion)
                {ERStopChargeFlight();erChargePulse=0;if(!erSaleAnimating&&(erAccentVoice==null||!erAccentVoice.isPlaying))ERSound(FeedbackPlanner.SquareSound,.40f,1.12f,true);}
            }
            if(!erSaleAnimating)
            {
                erChargePulse+=dt;float p=EndlessRushFeel.Clamp01(erChargePulse/.22f);
                erSaleRoot.localScale=Vector3.one*(feel.reducedMotion?1:1+.085f*ERPulse(p));
            }
            // Collect Trail Orbs arcing from matched cells into the Cash-Register Score HUD.
            for(int i=erScoreOrbs.Count-1;i>=0;i--)
            {
                var orb=erScoreOrbs[i];orb.Elapsed+=dt;
                if(feel.reducedMotion){ERReleaseFx(orb.Visual);erScoreOrbs.RemoveAt(i);continue;}
                float active=orb.Elapsed-orb.Delay;
                if(active<0f){erScoreOrbs[i]=orb;continue;}
                float p=EndlessRushFeel.Clamp01(active/orb.Duration);
                float u=1f-p;
                Vector2 pos=u*u*orb.Start+2f*u*p*orb.Control+p*p*orb.End;
                orb.Visual.rectTransform.anchoredPosition=pos;
                orb.Visual.rectTransform.localScale=Vector3.one*Mathf.Lerp(1.05f,.42f,p);
                var c=orb.Tint;c.a=p>.82f?Mathf.InverseLerp(1f,.82f,p):1f;orb.Visual.color=c;
                if(p>=1f)
                {
                    ERReleaseFx(orb.Visual);erScoreOrbs.RemoveAt(i);
                    erScorePopElapsed=0f;
                }
                else erScoreOrbs[i]=orb;
            }
            if(erScorePopElapsed<1f&&erScore!=null)
            {
                erScorePopElapsed=Mathf.Min(1f,erScorePopElapsed+dt/.18f);
                erScore.rectTransform.localScale=Vector3.one*(feel.reducedMotion?1f:1f+.12f*ERPulse(erScorePopElapsed));
            }
            ERTickReceipt(dt);
            // Floating +points and SAVED! popups on board.
            for(int i=erActiveFloats.Count-1;i>=0;i--)
            {
                var fp=erActiveFloats[i];fp.Elapsed+=dt;
                float p=EndlessRushFeel.Clamp01(fp.Elapsed/fp.Duration);
                if(feel.reducedMotion||p>=1f){ERReleaseFloat(fp.Label);erActiveFloats.RemoveAt(i);continue;}
                fp.Label.rectTransform.anchoredPosition=fp.Start+Vector2.up*(fp.Rise*EROut(p));
                float sc=p<.25f?Mathf.Lerp(.68f,1.12f,EROut(p/.25f)):Mathf.Lerp(1.12f,.95f,(p-.25f)/.75f);
                fp.Label.rectTransform.localScale=Vector3.one*sc;
                var c=fp.BaseColor;c.a=p>.62f?Mathf.InverseLerp(1f,.62f,p):1f;fp.Label.color=c;
                erActiveFloats[i]=fp;
            }
            // Damped board tray micro-shake for high combos, Flash Sale, and Rival impact.
            if(erShakeElapsed<1f&&erBoard!=null)
            {
                erShakeElapsed=Mathf.Min(1f,erShakeElapsed+dt/erShakeDuration);
                if(feel.reducedMotion||erShakeElapsed>=1f)
                {erBoard.anchoredPosition=Vector2.zero;erShakeElapsed=1f;erShakeMag=0f;}
                else
                {
                    float damp=1f-erShakeElapsed;
                    float sx=Mathf.Sin(erShakeElapsed*Mathf.PI*5f)*erShakeMag*damp;
                    float sy=Mathf.Cos(erShakeElapsed*Mathf.PI*4f)*(erShakeMag*.45f)*damp;
                    erBoard.anchoredPosition=new Vector2(sx,sy);
                }
            }
            erStampClock+=dt;
            if(erStampImpact>=0&&erStampClock>=erStampImpact)
            {erStampImpact=-1;ERSound(FeedbackPlanner.SoldOutSound,.86f,1);}
            for(int i=0;i<erStampAges.Length;i++)if(erStampAges[i]>=0)
            {
                var stamp=erCells[i].Stamp;
                if(!stamp.enabled||feel.reducedMotion){erStampAges[i]=-1;stamp.color=Color.white;stamp.rectTransform.localScale=Vector3.one;continue;}
                float p=EndlessRushFeel.Clamp01((erStampClock-erStampAges[i])/EndlessRushFeel.StampSeconds);
                float scale=p<.40f?Mathf.Lerp(1.42f,.90f,EROut(p/.40f)):Mathf.Lerp(.90f,1,EROut((p-.40f)/.60f));
                stamp.color=new Color(1,1,1,Mathf.Clamp01(p/.35f));
                stamp.rectTransform.localScale=Vector3.one*scale;
                if(p>=1){erStampAges[i]=-1;stamp.color=Color.white;stamp.rectTransform.localScale=Vector3.one;}
            }
        }

        private IEnumerator ERBeat(float duration,Action<float> update)
        {
            if(!ERAnimateNow||duration<=0){update(1);yield break;}
            float elapsed=0;
            while(elapsed<duration&&ERAnimateNow)
            {
                if(!appPaused&&appFocused)elapsed+=Mathf.Min(Time.unscaledDeltaTime,.05f);
                update(Mathf.Clamp01(elapsed/duration));yield return null;
            }
            update(1);
        }
        private static float ERItemVisualScale()=>Mathf.Min(0.86f,EndlessRushFeel.ProductVisualFactor);
        private IEnumerator ERAnimateSwap(EndlessFrame f)
        {
            if(f.Cells.Count!=2)yield break;
            ERSound(FeedbackPlanner.SwapSound,.78f);
            int a=f.Cells[0],b=f.Cells[1];
            // On the effect layer: inside the grid the next slot is drawn over an item that slides across it.
            var from=ERFloating("ER_SWAP_ITEM",ERItem(erDisplayed.Board[a]),a,ERItemVisualScale());var to=ERFloating("ER_SWAP_ITEM",ERItem(erDisplayed.Board[b]),b,ERItemVisualScale());
            erCells[a].Product.enabled=erCells[b].Product.enabled=false;
            if(erCells[a].Shadow!=null)erCells[a].Shadow.enabled=false;
            if(erCells[b].Shadow!=null)erCells[b].Shadow.enabled=false;
            Vector2 start=ERCellPosition(a),end=ERCellPosition(b);
            yield return ERBeat(EndlessRushFeel.SwapSeconds,p=>
            {from.rectTransform.anchoredPosition=Vector2.Lerp(start,end,EROut(p));to.rectTransform.anchoredPosition=Vector2.Lerp(end,start,EROut(p));});
            ERReleaseFx(from);ERReleaseFx(to);
        }
        private IEnumerator ERAnimateMatch(EndlessFrame f)
        {
            var beat=EndlessRushFeel.Combo(f.Combo);
            if(beat.Wave>1)ERShowBanner(beat.Caption,beat.Tier);
            ERSound(beat.Wave>1?FeedbackPlanner.ComboSound:FeedbackPlanner.MatchSound,.85f,beat.Pitch);
            if(beat.Tier>=3){ERHaptic();ERTriggerBoardShake(beat.Tier>=4?7.5f:5.5f,.22f);}
            if(f.Combo>0&&f.Cells.Count>0)
            {
                ERSpawnScoreOrbs(f.Cells);
                int gained=erDisplayed!=null?Math.Max(0,f.After.Score-erDisplayed.Score):EndlessRushScore.Wave(f.Cells.Count,f.Combo);
                if(gained>0)
                {
                    ERPrintReceiptLine(f.Cells,gained,f.Combo);
                    Vector2 sum=Vector2.zero;
                    for(int i=0;i<f.Cells.Count;i++)sum+=ERCellPosition(f.Cells[i]);
                    string label=f.Combo>=2?$"+{gained} x{f.Combo}":$"+{gained}";
                    Color col=f.Combo>=3?new Color32(255,238,118,255):new Color32(255,250,210,255);
                    ERSpawnBoardFloat(sum/f.Cells.Count,label,col,f.Combo>=3?1.14f:1f);
                }
            }
            var sparks=new List<Image>();
            int stride=Math.Max(1,(int)Math.Ceiling((double)f.Cells.Count/beat.AccentCount));
            for(int i=0;i<f.Cells.Count;i+=stride)
                sparks.Add(ERFloating("ER_MATCH_SPARK",beat.Wave>1?"FX_COMBO":"VFX_SALE_SPARKLE",f.Cells[i],beat.SparkScale));
            yield return ERBeat(beat.Duration,p=>
            {
                float pop=p<.32f?Mathf.Lerp(1,beat.PopScale,EROut(p/.32f)):Mathf.Lerp(beat.PopScale,.12f,EROut((p-.32f)/.68f));
                foreach(int i in f.Cells)
                {
                    var cell=erCells[i];cell.Product.rectTransform.localScale=Vector3.one*pop;
                    cell.Product.color=new Color(1,1,1,1-Mathf.InverseLerp(.36f,1,p));
                    if(cell.Shadow!=null)cell.Shadow.color=new Color(1,1,1,1-Mathf.InverseLerp(.36f,1,p));
                    cell.Face.color=Color.Lerp(ERTileFaceColor(i,false),ERGold,ERPulse(p)*(.38f+beat.Tier*.05f));
                }
                foreach(var spark in sparks){spark.color=new Color(1,1,.77f,ERPulse(p));spark.rectTransform.localScale=Vector3.one*(.62f+p*.58f);}
            });
            foreach(int i in f.Cells)if(erCells[i].Shadow!=null)erCells[i].Shadow.color=Color.white;
            foreach(var spark in sparks)ERReleaseFx(spark);
        }
        private IEnumerator ERAnimateGravity(EndlessFrame f)
        {
            var falls=new List<(Image Visual,Vector2 From,Vector2 To)>();
            int distance=0;
            foreach(var motion in f.Motions)
            {
                char prod=erDisplayed.Board[motion.From];
                if(prod==EndlessSnapshot.Empty||motion.From==motion.To)continue;
                var floating=ERFloating("ER_GRAVITY_ITEM",ERItem(prod),motion.From,ERItemVisualScale());
                falls.Add((floating,ERCellPosition(motion.From),ERCellPosition(motion.To)));
                erCells[motion.From].Product.enabled=false;
                if(erCells[motion.From].Shadow!=null)erCells[motion.From].Shadow.enabled=false;
                distance=Math.Max(distance,Math.Abs(motion.From/7-motion.To/7));
            }
            if(falls.Count==0)yield break;
            foreach(var motion in f.Motions)if(motion.From!=motion.To){erCells[motion.To].Product.enabled=false;if(erCells[motion.To].Shadow!=null)erCells[motion.To].Shadow.enabled=false;}
            yield return ERBeat(Mathf.Min(.28f,.155f+.022f*distance),p=>
            {
                foreach(var fall in falls)
                {
                    fall.Visual.rectTransform.anchoredPosition=Vector2.Lerp(fall.From,fall.To,p*p);
                    float squash=p>.82f?.095f*ERPulse((p-.82f)/.18f):0;
                    fall.Visual.rectTransform.localScale=new Vector3(1+squash,1-squash,1);
                }
            });
            foreach(var fall in falls)ERReleaseFx(fall.Visual);
        }
        private IEnumerator ERAnimateRaid(EndlessFrame f)
        {
            var cells=f.Cells.Where(i=>erDisplayed.Board[i]!=EndlessSnapshot.Empty).Take(4).ToArray();
            if(cells.Length==0)
            {
                // The engine explicitly emits an empty Raid when every announced slot was saved.
                // Celebrate the actual miss without pretending any goods, points, or charge were taken.
                ERShowBanner("NICE SAVE!",2);ERSound(FeedbackPlanner.MissSound,.70f,1.05f);
                var saved=new List<Image>();
                foreach(int i in erDisplayed.RaidCells)
                {
                    saved.Add(ERFloating("ER_RAID_SAVE_SPARK","VFX_SALE_SPARKLE",i,1.08f));
                    ERSpawnBoardFloat(ERCellPosition(i),"SAVED!",new Color32(167,243,208,255),.92f);
                }
                yield return ERBeat(.16f,p=>{foreach(var sp in saved){sp.color=new Color(.66f,1,.92f,ERPulse(p));sp.rectTransform.localScale=Vector3.one*(.6f+p*.55f);} });
                foreach(var sp in saved)ERReleaseFx(sp);yield break;
            }
            // Celebrate any warned cells the player rescued before the raid landed.
            var partialSaved=erDisplayed.RaidCells.Where(i=>erDisplayed.Board[i]==EndlessSnapshot.Empty).ToArray();
            if(partialSaved.Length>0)
            {
                ERSound(FeedbackPlanner.MissSound,.52f,1.08f,true);
                foreach(int sIdx in partialSaved)ERSpawnBoardFloat(ERCellPosition(sIdx),"SAVED!",new Color32(167,243,208,255),.88f);
            }
            float duration=EndlessRushFeel.RaidSeconds(cells.Length),unit=ERUnit();
            bool fromLeft=cells.Average(i=>i%7)<3f;
            float sideSign=fromLeft?-1f:1f;
            Vector2 exit=new Vector2(sideSign*erFx.rect.width*.70f,ERCellPosition(cells[0]).y+unit);
            // Glowing purple energy motion trail curving behind HAND_02 wrist (matches demo 03 left).
            var trail=ERAcquireFx("ER_RAID_TRAIL","VFX_SALE_ENERGY_TRAIL",exit,unit*2.8f);
            trail.sprite=ERSkinSprite(ERSkin.RaidTrail);trail.enabled=true;trail.preserveAspect=false;
            trail.rectTransform.sizeDelta=new Vector2(unit*3.2f,unit*1.2f);
            trail.rectTransform.localScale=new Vector3(sideSign,1f,1f);
            var hand=ERAcquireFx("ER_RAID_HAND","HAND_02",exit,unit*2.4f);
            hand.rectTransform.localScale=new Vector3(sideSign,1f,1f);
            var cargo=new Image[cells.Length];var sparks=new Image[cells.Length];var grabbed=new bool[cells.Length];
            var centers=cells.Select(ERCellPosition).ToArray();
            var points=centers.Select(c=>c+new Vector2(sideSign*unit*.49f,unit*.28f)).ToArray();
            for(int j=0;j<cells.Length;j++)
            {
                cargo[j]=ERAcquireFx("ER_RAID_CARGO",ERItem(erDisplayed.Board[cells[j]]),centers[j],unit*ERItemVisualScale());
                cargo[j].gameObject.SetActive(false);
                sparks[j]=ERAcquireFx("ER_RAID_IMPACT","VFX_SALE_SPARKLE",centers[j],unit*1.2f);
                sparks[j].gameObject.SetActive(false);
            }
            trail.rectTransform.SetAsLastSibling();hand.rectTransform.SetAsLastSibling();ERHaptic();
            yield return ERBeat(duration,p=>
            {
                float t=p*duration;Vector2 handPos=exit;
                for(int j=0;j<cells.Length;j++)
                {
                    float grabAt=EndlessRushFeel.RaidGrabAt(j,cells.Length);
                    if(t<=grabAt)
                    {
                        Vector2 from=j==0?exit:points[j-1];
                        float start=j==0?0:EndlessRushFeel.RaidGrabAt(j-1,cells.Length);
                        handPos=Vector2.Lerp(from,points[j],EROut(Mathf.InverseLerp(start,grabAt,t)));break;
                    }
                    handPos=points[j];
                }
                float last=EndlessRushFeel.RaidGrabAt(cells.Length-1,cells.Length);
                if(t>last)handPos=Vector2.Lerp(points[cells.Length-1],exit,EROut(Mathf.InverseLerp(last,duration,t)));
                hand.rectTransform.anchoredPosition=handPos;
                trail.rectTransform.anchoredPosition=handPos+new Vector2(sideSign*unit*.78f,unit*.34f);
                trail.rectTransform.localRotation=Quaternion.Euler(0,0,sideSign*18f);
                trail.color=new Color(1,1,1,Mathf.Min(1f,ERPulse(p)*1.35f));
                for(int j=0;j<cells.Length;j++)
                {
                    float hit=EndlessRushFeel.RaidGrabAt(j,cells.Length);
                    if(t<hit)continue;
                    if(!grabbed[j])
                    {
                        grabbed[j]=true;erCells[cells[j]].Product.enabled=false;
                        if(erCells[cells[j]].Shadow!=null)erCells[cells[j]].Shadow.enabled=false;
                        cargo[j].gameObject.SetActive(true);sparks[j].gameObject.SetActive(true);
                        ERSound(FeedbackPlanner.GrabSound,.82f,.96f+j*.08f,j%2==1);
                        ERTriggerBoardShake(3.8f,.13f);
                    }
                    float q=Mathf.Clamp01((t-hit)/.205f);
                    var off=exit+new Vector2(sideSign*unit*.35f,j*unit*.19f);
                    cargo[j].rectTransform.anchoredPosition=Vector2.Lerp(centers[j],off,EROut(q))+Vector2.up*(unit*.28f*ERPulse(q));
                    cargo[j].rectTransform.localScale=Vector3.one*Mathf.Lerp(1,.55f,q);
                    cargo[j].color=new Color(1,1,1,1-q);
                    sparks[j].color=new Color(1,.48f,.78f,ERPulse(q));
                    erCells[cells[j]].Face.color=Color.Lerp(ERTileFaceColor(cells[j],false),ERWarning1,ERPulse(q)*.48f);
                }
            });
            ERReleaseFx(trail);ERReleaseFx(hand);foreach(var item in cargo)ERReleaseFx(item);foreach(var spark in sparks)ERReleaseFx(spark);
        }
        private IEnumerator ERAnimateSale(EndlessFrame f)
        {
            erSaleAnimating=true;
            // A real Sale frame is the only permission to portray a full tag before its reset.
            // Finish a real outstanding charge flight at the tag even if the next frame is already Sale.
            if(erChargeFlight!=null)
            {
                var comet=erChargeFlight;var start=comet.rectTransform.anchoredPosition;var end=ERHudPosition(erSaleRoot);
                erChargeFlight=null; // the frame owns the flight for this short arrival
                yield return ERBeat(.085f,p=>comet.rectTransform.anchoredPosition=Vector2.Lerp(start,end,EROut(p)));
                ERReleaseFx(comet);
            }
            else if(erLastCharge<f.After.SaleThreshold&&erLastMatchCell>=0)
            {
                var start=ERCellPosition(erLastMatchCell);var end=ERHudPosition(erSaleRoot);
                var comet=ERAcquireFx("ER_CHARGE_COMET","VFX_SALE_ENERGY_TRAIL",start,ERUnit()*.86f);
                yield return ERBeat(.13f,p=>comet.rectTransform.anchoredPosition=Vector2.Lerp(start,end,EROut(p))+Vector2.right*(ERUnit()*.65f*ERPulse(p)));
                ERReleaseFx(comet);
            }
            ERSetCharge(f.After.SaleThreshold,f.After.SaleThreshold);ERShowBanner("FLASH SALE!",5);
            ERSound(FeedbackPlanner.ComboSound,.95f,1.18f,true);ERHaptic();ERTriggerBoardShake(6.5f,.24f);
            float unit=ERUnit();
            var burst=ERAcquireFx("ER_SALE_BURST","VFX_SALE_ACTIVATION_BURST",ERHudPosition(erSaleRoot),unit*3.6f);
            yield return ERBeat(EndlessRushFeel.SaleBurstSeconds,p=>
            {
                erSaleRoot.localScale=Vector3.one*(1+.14f*ERPulse(p));
                burst.rectTransform.localScale=Vector3.one*(.6f+p*.72f);burst.color=new Color(1,.96f,.68f,Mathf.Min(1f,ERPulse(p)*1.25f));
            });
            var drops=new List<(int Cell,Image Visual,Image Streak,Image Spark,Vector2 Start,Vector2 End,float Delay)>();
            var saleCells=f.Cells.Where(i=>f.After.Board[i]!=EndlessSnapshot.Empty).OrderBy(i=>i%7).ThenByDescending(i=>i/7);
            int[] rank=new int[7];
            foreach(int i in saleCells)
            {
                Vector2 end=ERCellPosition(i),start=new Vector2(end.x,ERCellPosition(i%7).y+unit*.72f);
                var drop=ERAcquireFx("ER_SALE_DROP",ERItem(f.After.Board[i]),start,unit*ERItemVisualScale());
                var streak=ERAcquireFx("ER_SALE_REFILL_STREAK","VFX_SALE_REFILL_STREAK",start,unit*1.5f);
                streak.rectTransform.sizeDelta=new Vector2(unit*.95f,unit*2.1f);
                var spark=ERAcquireFx("ER_SALE_SPARK","VFX_SALE_SPARKLE",end,unit*1.25f);
                drop.color=streak.color=spark.color=Color.clear;
                drops.Add((i,drop,streak,spark,start,end,EndlessRushFeel.SaleLandingDelay(rank[i%7]++)));
            }
            float total=EndlessRushFeel.SaleDropSeconds+(drops.Count>0?drops.Max(d=>d.Delay):0);
            var sweep=ERAcquireFx("ER_SALE_SWEEP","VFX_SALE_ENERGY_TRAIL",ERHudPosition(erBoard),erBoard.rect.width*.90f);
            sweep.rectTransform.sizeDelta=new Vector2(erBoard.rect.width*.84f,unit*.62f);sweep.rectTransform.localRotation=Quaternion.identity;
            yield return ERBeat(total,p=>
            {
                burst.color=new Color(1,.96f,.68f,.70f*(1f-p));
                sweep.rectTransform.anchoredPosition=Vector2.Lerp(ERCellPosition(3),ERCellPosition(45),p);
                sweep.color=new Color(1,.88f,.47f,.54f*ERPulse(p));
                foreach(var d in drops)
                {
                    float q=Mathf.Clamp01((p*total-d.Delay)/EndlessRushFeel.SaleDropSeconds);
                    float fall=Mathf.Clamp01(q/.76f);Vector2 pos=Vector2.Lerp(d.Start,d.End,fall*fall);
                    d.Visual.rectTransform.anchoredPosition=pos;d.Streak.rectTransform.anchoredPosition=pos+Vector2.up*unit*.52f;
                    d.Visual.color=new Color(1,1,1,Mathf.Clamp01(q/.11f));
                    d.Streak.color=new Color(1,.92f,.52f,ERPulse(fall)*.92f);
                    float land=Mathf.InverseLerp(.76f,1,q);
                    float squash=.11f*ERPulse(land);d.Visual.rectTransform.localScale=new Vector3(1+squash,1-squash,1);
                    d.Spark.color=new Color(1,.96f,.63f,ERPulse(land));
                    if(q>=.76f){erCells[d.Cell].Stamp.enabled=false;erCells[d.Cell].Stamped=false;}
                }
                erSaleRoot.localScale=Vector3.one*(1+.05f*ERPulse(p));
            });
            ERReleaseFx(burst);
            foreach(var d in drops){ERReleaseFx(d.Visual);ERReleaseFx(d.Streak);ERReleaseFx(d.Spark);}
            ERReleaseFx(sweep);erSaleRoot.localScale=Vector3.one;erSaleAnimating=false;erChargePulse=1;
        }

        private IEnumerator ERPlayMove(EndlessMove move)
        {
            // One accepted move owns all board visuals. Non-blocking score/badge/stamp tails live in ERTick.
            erFastForward=false;erVibrated=false;erLastMatchCell=-1;
            ERFinishInvalid();ERFinishStamps();ERStopChargeFlight();
            yield return null; // StartCoroutine assignment completes even with Reduced Motion enabled.
            int maxCombo=0;bool hadRaid=false,hadSavedAll=false,hadSale=false,hadRecord=erRecordShown,hadMatch=false;
            foreach(var frame in move.Frames)
            {
                if(frame.Kind==EndlessFrameKind.Match)
                {
                    hadMatch=true;maxCombo=Math.Max(maxCombo,frame.Combo);
                    if(erLastMatchCell<0&&frame.Combo>0&&frame.Cells.Count>0)erLastMatchCell=frame.Cells[0];
                }
                if(frame.Kind==EndlessFrameKind.Raid)
                {if(frame.Cells.Count>0)hadRaid=true;else hadSavedAll=true;}
                if(frame.Kind==EndlessFrameKind.Sale){hadSale=true;erSalesCount++;}
                if(ERAnimateNow)
                {
                    switch(frame.Kind)
                    {
                        case EndlessFrameKind.Swap:yield return ERAnimateSwap(frame);break;
                        case EndlessFrameKind.Match:yield return ERAnimateMatch(frame);break;
                        case EndlessFrameKind.Gravity:yield return ERAnimateGravity(frame);break;
                        case EndlessFrameKind.Raid:yield return ERAnimateRaid(frame);break;
                        case EndlessFrameKind.Sale:yield return ERAnimateSale(frame);break;
                    }
                }
                ERRender(frame.After,false);
            }
            var marks=new List<int>();
            for(int i=0;i<erCells.Length;i++)if(move.Final.Board[i]==EndlessSnapshot.Empty&&!erCells[i].Stamped)marks.Add(i);
            ERRender(move.Final,true);
            bool staticMode=!ERAnimateNow;
            if(staticMode)
            {
                ERFinalizeScore();
                if(hadSale)ERShowBanner("FLASH SALE!",5);
                else if(maxCombo>1)ERShowBanner(EndlessRushFeel.Combo(maxCombo).Caption,Math.Min(maxCombo,5));
                else if(hadSavedAll)ERShowBanner("NICE SAVE!",2);
                if(!erFastForward)
                {
                    // A single cue for a zero-duration resolution, not every transient in one audio frame.
                    ERSound(!hadRecord&&erRecordShown?FeedbackPlanner.WinSound:hadSale?FeedbackPlanner.ComboSound:
                        maxCombo>1?FeedbackPlanner.ComboSound:hadRaid?FeedbackPlanner.GrabSound:hadSavedAll?FeedbackPlanner.MissSound:
                        hadMatch?FeedbackPlanner.MatchSound:FeedbackPlanner.SwapSound,.85f,1,true);
                    if(hadSale||hadRaid||maxCombo>=3||(!hadRecord&&erRecordShown))ERHaptic();
                }
            }
            ERStartStamps(marks);
            if(erBoard!=null)erBoard.anchoredPosition=Vector2.zero;
            erShakeElapsed=1f;erShakeMag=0f;
            erBusy=false;erAnimation=null;erFastForward=false;
            if(move.Final.IsOver){ERFinalizeScore();ERShowResult(move.Final);}
            else if(!erPreview&&move.Final.Turn>0&&move.Final.SaleCharge>0&&PlayerPrefs.GetInt(ERSaleTutKey,0)==0)
                ERShowSaleTutorial(move.Final.SaleThreshold);
        }
    }
}
