using System;
using SupermarketRush.Presentation;

namespace SupermarketRush.Checks
{
    // First-launch intro (24/12/2026): who sees it, and the SALE sign geometry on every supported portrait shape.
    public static class IntroChecks
    {
        public static int Run(Action<string> log)
        {
            int n=0;void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Intro: "+message);}
            Check(IntroPlan.ShouldPlay(false,0,false),"a new player sees the intro");
            Check(!IntroPlan.ShouldPlay(true,0,false),"it never plays twice");
            Check(!IntroPlan.ShouldPlay(false,1,false),"a player with progress never sees it");
            Check(IntroPlan.ShouldPlay(true,9,true),"the editor can ask for a replay");

            // Loading dissolves into the film: nothing jumps, and it is fully gone exactly when the dissolve ends.
            Check(IntroPlan.LoadingFront(0)==1&&IntroPlan.LoadingBack(0)==1&&IntroPlan.ArrivalSound(0)==0,"Loading is whole and the film silent at first");
            Check(IntroPlan.LoadingBack(IntroPlan.Dissolve)==0&&IntroPlan.ArrivalZoom(IntroPlan.ArrivalEnd)==1&&IntroPlan.ArrivalSound(IntroPlan.ArrivalEnd)==1,"the film arrives at full size and sound");
            Check(IntroPlan.LoadingBack(IntroPlan.DissolvePlay)<.35f,"the film starts moving when it can be seen");
            for(int i=1;i<=240;i++)
            {
                float t=i/60f,u=t-1/60f;
                foreach(var (now,old,step) in new[]{(IntroPlan.LoadingFront(t),IntroPlan.LoadingFront(u),.08f),(IntroPlan.LoadingBack(t),IntroPlan.LoadingBack(u),.05f),(IntroPlan.ArrivalZoom(t),IntroPlan.ArrivalZoom(u),.002f)})
                    Check(now<=old&&old-now<=step,"a soft dissolve");
                Check(IntroPlan.LoadingFront(t)<=IntroPlan.LoadingBack(t),"the bar leaves before the background");
                Check(IntroPlan.ArrivalSound(t)>=IntroPlan.ArrivalSound(u),"the sound only rises");
            }

            // Skip: hidden for the first half, tappable after it, gone before the sign takes over.
            const float film=13.90f;
            for(int i=0;i<=256;i++)
            {
                float t=film*i/256,o=IntroPlan.SkipOpacity(t,film-t,film);
                Check(o>=0&&o<=IntroPlan.SkipAlpha,"Skip opacity in range");
                if(t<=film*.5f)Check(o==0,"no Skip in the first half");
                if(t>=film*.5f+IntroPlan.SkipFade+.01f&&t<=film-1.05f)Check(Math.Abs(o-IntroPlan.SkipAlpha)<.0001f,"Skip stays readable in the second half");
                if(t>=film-IntroPlan.SkipGone)Check(o==0,"Skip is gone before the sign");
            }

            // 320x568, 9:16, 9:19.5, 9:22, 390x844, tablets 3:4 and 2:3.
            foreach(var (w,h) in new[]{(320f,568f),(1080f,1920f),(1170f,2532f),(1080f,2640f),(390f,844f),(1536f,2048f),(1200f,1800f)})
            {
                string at=" at "+w+"x"+h;
                float cover=IntroPlan.CoverWidth(w,h);
                Check(cover>=w-.01f&&cover/IntroPlan.VideoAspect>=h-.01f,"video covers the screen"+at);
                float total=IntroPlan.Cover+IntroPlan.Open,cover0=cover/IntroPlan.VideoAspect,top0=(h-cover0)*.5f;
                var previous=IntroPlan.SignAt(w,h,0);
                Check(Math.Abs(previous.Width-cover)<.01f&&Math.Abs(previous.Center-(top0+IntroPlan.SignCenter*cover0))<.01f&&
                    Math.Abs(previous.Top-Math.Max(0,top0+IntroPlan.SignTop*cover0))<.01f,"sign starts on the video sign"+at);
                for(int i=1;i<=60;i++)
                {
                    float t=total*i/60;var s=IntroPlan.SignAt(w,h,t);
                    float half=s.Width*IntroPlan.SignHeightPerWidth*.5f;
                    Check(s.Center-half<=s.Top+.01f&&s.Center+half>=s.Bottom-.01f,"sign picture fills its band"+at+" step "+i);
                    // Smooth: the camera never stops, shrinks the sign or lets the red pull back.
                    Check(s.Width>previous.Width&&s.Top<=previous.Top+.01f&&s.Bottom>=previous.Bottom-.01f,"one continuous push-in"+at+" step "+i);
                    if(t>=IntroPlan.Cover)Check(s.Top<=.01f&&s.Bottom>=h-.01f,"the red covers the screen before it parts"+at);
                    previous=s;
                }
                var skip=IntroPlan.SkipSignAt(w,h,0);
                Check(Math.Abs(skip.Width-w)<.01f&&skip.Width*IntroPlan.SignHeightPerWidth>=h,"the dropped sign covers the screen"+at);
                float last=0;int visible=0;
                for(int i=0;i<=1000;i++)
                {
                    var o=IntroPlan.Opening(i/1000f,IntroPlan.SignAt(w,h,IntroPlan.Cover+IntroPlan.Open*i/1000f).Width,w);float now=o.Right-o.Left;
                    if(i==0)Check(now==0&&o.Left>0&&o.Right<1,"the halves start closed, without a seam"+at);
                    Check(now>=last-.0001f,"the opening only widens"+at);
                    if(now>.05f&&now<.95f)visible++;
                    if(i==1000)Check(Math.Abs(now-1)<.0001f,"both halves leave the screen"+at);
                    last=now;
                }
                // Level 1 comes into view over at least a quarter of a second, not in a blink.
                Check(visible/1000f*IntroPlan.Open>=.25f,"the reveal is long enough to see"+at);
            }
            Check(IntroPlan.Split>IntroPlan.GapLeft&&IntroPlan.Split<IntroPlan.GapRight,"the sign parts between A and L");
            Check(IntroPlan.Zoom(0)==1&&Math.Abs((IntroPlan.Zoom(.01f)-1)/.01f-IntroPlan.PushRate)<.02f,"the push-in starts at the video's own speed");
            Check(IntroPlan.Arrive(0)<1&&IntroPlan.Arrive(1)==1,"Level 1 settles at its real size");
            Check(IntroPlan.DropOffset(0)==1&&IntroPlan.DropOffset(1)==0,"skip drops the sign into place");
            Check(IntroPlan.Cover+IntroPlan.Open<1.1f&&IntroPlan.Drop+IntroPlan.Open<1f,"the reveal stays short");
            log?.Invoke("Intro PASS: "+n+" assertions");
            return n;
        }
    }
}
