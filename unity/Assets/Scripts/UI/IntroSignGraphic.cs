using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    // Draws INTRO_SIGN_01 over the full screen: grows out of the sign in the last video frame (or drops in after Skip),
    // then parts between A and L and slides away to both sides. The numbers come from IntroPlan.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class IntroSignGraphic : MaskableGraphic
    {
        // Darker cut edge and the soft shadow it throws on the board, in screen widths.
        private const float EdgeWidth=.012f, ShadowWidth=.05f, ShadowAlpha=.38f;
        private Texture picture;
        private float seconds, drop=1, open;
        private bool skipped;

        public override Texture mainTexture=>picture!=null?picture:base.mainTexture;

        internal void Bind(Texture texture){picture=texture;raycastTarget=false;SetMaterialDirty();}
        internal void Present(float time,bool afterSkip,float dropTo,float openTo)
        {
            seconds=time;skipped=afterSkip;drop=dropTo;open=openTo;SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=GetPixelAdjustedRect();
            if(r.width<=0||r.height<=0)return;
            var sign=skipped?IntroPlan.SkipSignAt(r.width,r.height,seconds):IntroPlan.SignAt(r.width,r.height,seconds);
            float fall=IntroPlan.DropOffset(drop)*r.height,pictureHeight=sign.Width*IntroPlan.SignHeightPerWidth;
            float top=r.yMax-sign.Top+fall,bottom=r.yMax-sign.Bottom+fall;
            float vTop=.5f-(sign.Top-sign.Center)/pictureHeight,vBottom=.5f-(sign.Bottom-sign.Center)/pictureHeight;
            // Picture position of a screen position while the sign is whole.
            float U(float x)=>.5f+(x-.5f)*r.width/sign.Width;
            void Band(float x0,float x1,float u0,float u1,Color c0,Color c1)
            {
                int n=vh.currentVertCount;
                vh.AddVert(new Vector3(r.xMin+x0*r.width,bottom),c0,new Vector2(u0,vBottom));
                vh.AddVert(new Vector3(r.xMin+x0*r.width,top),c0,new Vector2(u0,vTop));
                vh.AddVert(new Vector3(r.xMin+x1*r.width,top),c1,new Vector2(u1,vTop));
                vh.AddVert(new Vector3(r.xMin+x1*r.width,bottom),c1,new Vector2(u1,vBottom));
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
            if(open<=0){Band(0,1,U(0),U(1),color,color);return;}

            var gap=IntroPlan.Opening(open,sign.Width,r.width);
            float split=IntroPlan.Opening(0,sign.Width,r.width).Left;
            var edge=new Color(color.r*.62f,color.g*.62f,color.b*.62f,color.a);
            // Black times the red picture stays black, so the shadow needs no texture of its own.
            float strength=ShadowAlpha*Mathf.Clamp01((gap.Right-gap.Left)/(2*ShadowWidth));
            Color dark=new Color(0,0,0,strength),clear=new Color(0,0,0,0);
            Band(gap.Left,gap.Left+ShadowWidth,U(split),U(split),dark,clear);
            Band(gap.Right-ShadowWidth,gap.Right,U(split),U(split),clear,dark);
            float left=gap.Left-split,right=gap.Right-split;
            Band(left,gap.Left-EdgeWidth,U(0),U(split-EdgeWidth),color,color);
            Band(gap.Left-EdgeWidth,gap.Left,U(split-EdgeWidth),U(split),color,edge);
            Band(gap.Right,gap.Right+EdgeWidth,U(split),U(split+EdgeWidth),edge,color);
            Band(gap.Right+EdgeWidth,1+right,U(split+EdgeWidth),U(1),color,color);
        }
    }
}
