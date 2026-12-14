using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper
{
    // Vector ornaments are authored in canvas coordinates so the hairlines survive window resizing.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Filigree : MaskableGraphic
    {
        public enum Mark { Crest, Rule, Frame, Tab, Arrow, Shade, Glow, Mist, Compass, Book, Pause, Back, Bar, Embers }
        public Mark kind;
        public bool highlight;
        VertexHelper mesh;
        float w,h;
        float focus,press;
        public void Refresh() => SetVerticesDirty();

        public void Emphasize(float hover,float down)
        {
            if(focus==hover && press==down)return;
            focus=hover;press=down;
            Refresh();
        }

        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color l,Color r)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(a,l,Vector2.zero); mesh.AddVert(b,l,Vector2.zero);
            mesh.AddVert(c,r,Vector2.zero); mesh.AddVert(d,r,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
        }

        Color Ink(float a)
        {
            var tone=Color.Lerp(color,new Color(1f,.855f,.58f,1),focus*.83f);
            tone.a*=a;
            return tone;
        }
        void Line(float x,float y,float x1,float y1,float t=1.45f,float a=1,float b=-1)
        {
            Vector2 p=new Vector2(x,y), q=new Vector2(x1,y1);
            float width=(x==x1||y==y1)?Mathf.Max(t,1.8f):t;
            Vector2 n=Vector2.Perpendicular((q-p).normalized)*width*.5f;
            Quad(p-n,p+n,q+n,q-n,Ink(a),Ink(b<0?a:b));
        }

        void Gem(float x,float y,float r,float len,bool fill=false,float a=1)
        {
            if(fill) Quad(new Vector2(x-r,y),new Vector2(x,y+len),new Vector2(x+r,y),new Vector2(x,y-len),Ink(a),Ink(a));
            else foreach(int s in sides) foreach(int k in sides) Line(x+s*r,y,x,y+k*len,1.5f,a);
        }

        void Arc(float radius,float from,float to,float thickness,float a)
        {
            for(int i=0;i<55;i++)
            {
                float t=Mathf.Lerp(from,to,i/55f)*Mathf.Deg2Rad, u=Mathf.Lerp(from,to,(i+1)/55f)*Mathf.Deg2Rad;
                Line(Mathf.Cos(t)*radius,Mathf.Sin(t)*radius,Mathf.Cos(u)*radius,Mathf.Sin(u)*radius,thickness,a);
            }
        }

        static readonly int[] sides={-1,1};

        // A beveled, burnished plate. The drawing moves within the fixed click rectangle.
        void Plate()
        {
            float x=w-press*2, y=h-press*2, corner=Mathf.Min(9,Mathf.Min(x,y)*.4f);
            float gleam=.026f+.13f*focus-.017f*press;
            Quad(new Vector2(-x+corner,y),new Vector2(x-corner,y),
                new Vector2(x-corner,-y),new Vector2(-x+corner,-y),Ink(gleam),Ink(0));
            float reach=Mathf.Min(x*.55f,27+33*focus);
            foreach(int i in sides)
            {
                Line(-x+corner,i*y,x-corner,i*y,1.8f,(i>0?.85f:.61f)+.14f*focus);
                Line(i*x,-y+corner,i*x,y-corner,1.8f,.55f,.92f);
                foreach(int j in sides)
                {
                    Line(i*(x-corner),j*y,i*x,j*(y-corner),1.85f);
                    if(x<60 || y<22)continue;
                    Gem(i*(x-10),j*(y-8),2.2f,2.2f,true,.8f);
                    Line(i*(x-15),j*(y-5),i*(x-reach),j*(y-5),1.3f,.42f+.5f*focus,0);
                }
            }
        }

        void Ribbon()
        {
            float lit=highlight?1:focus;
            float shine=.023f+.109f*lit+.082f*focus;
            float y=h-press*2;
            foreach(int i in sides)
            {
                float end=w*i;
                Quad(new Vector2(0,-y),new Vector2(0,y),new Vector2(end,y),new Vector2(end,-y),Ink(shine),Ink(0));
                foreach(int j in sides)
                {
                    Line(0,y*j,end,y*j,1.6f,.44f+.56f*lit,0);
                    Line(i*(w-35),j*(y-5),i*(w-105),j*(y-5),1.4f,.55f*lit,0);
                }
                float anchor=i*(w-26-7*focus+3*press);
                Line(i*(w-5),0,anchor,0,1.5f,0,.9f);
                Line(anchor,0,i*(w-84),0,1.5f,.9f,0);
                Gem(anchor,0,8,8,false,lit);
                Gem(anchor,0,3.6f,3.6f,true,.84f+.16f*focus);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh=vh; mesh.Clear();
            w=rectTransform.rect.width/2; h=rectTransform.rect.height/2;
            if(w<=0||h<=0)return;
            switch(kind)
            {
                case Mark.Shade:
                    Quad(new Vector2(-w,-h),new Vector2(-w,h),new Vector2(w,h),new Vector2(w,-h),Ink(1),Ink(0));
                    break;
                case Mark.Mist:
                    Quad(new Vector2(-w,-h),new Vector2(w,-h),new Vector2(w,h),new Vector2(-w,h),Ink(1),Ink(0));
                    break;
                case Mark.Glow:
                    for(int i=0;i<44;i++)
                    {
                        float a=i*Mathf.PI/22,b=(i+1)*Mathf.PI/22;
                        Quad(Vector2.zero,Vector2.zero,new Vector2(w*Mathf.Cos(a),h*Mathf.Sin(a)),new Vector2(w*Mathf.Cos(b),h*Mathf.Sin(b)),Ink(1),Ink(0));
                    }
                    break;
                case Mark.Frame:
                    if(h<60)
                    {
                        Plate();
                        break;
                    }
                    foreach(int i in sides)
                    {
                        Line(-w+13,i*h,w-13,i*h,1.3f,.68f);
                        Line(i*w,-h+13,i*w,h-13,1.3f,.68f);
                        foreach(int j in sides)
                        {
                            Line(i*(w-13),j*h,i*w,j*(h-13),1.6f);
                            Line(i*(w-47),j*(h-6),i*(w-16),j*(h-6),1.4f);
                            Line(i*(w-6),j*(h-47),i*(w-6),j*(h-16),1.4f);
                            Gem(i*(w-13),j*(h-13),4,4,true);
                            Line(i*(w-34),j*h,i*(w-23),j*(h-11));
                            Line(i*w,j*(h-34),i*(w-11),j*(h-23));
                        }
                    }
                    break;
                case Mark.Rule:
                    foreach(int i in sides)
                    {
                        Line(i*15,0,i*w,0,1.5f,1,0);
                        Gem(i*18,0,2.8f,2.8f,true);
                    }
                    Gem(0,0,9,6); Gem(0,0,3,3,true);
                    break;
                case Mark.Crest:
                    Arc(31,0,360,1.6f,.88f);
                    Arc(38,16,164,1,.6f); Arc(38,196,344,1,.6f);
                    foreach(int s in sides)
                    {
                        Line(s*21,0,s*98,0,1.6f,.97f,.03f);
                        Line(s*8,-17,s*8,11,2);
                        Line(s*8,11,0,23,2);
                        Line(0,0,0,51*s,1.8f);
                        Gem(s*42,0,4,4,true);
                        Gem(0,43*s,3,7,true);
                        for(int k=-1;k<=1;k+=2)
                        {
                            Line(s*13,k*7,s*22,k*17,1.2f,.85f);
                            Line(s*13,k*7,s*13,k*17,1.5f,.85f);
                        }
                    }
                    Gem(0,0,23,34); Gem(0,0,4,16,true);
                    break;
                case Mark.Tab:
                    Ribbon();break;
                case Mark.Compass:
                    Gem(0,0,w,h); Gem(0,0,w*.6f,h*.6f,true);
                    break;
                case Mark.Arrow:
                    foreach(int i in sides) {Line(i*w,h,0,0,2.4f); Line(i*w*.55f,-2,0,-h,2,.65f);}
                    break;
                case Mark.Back:
                    Gem(0,0,w+10,h+10,false,.82f*focus);
                    Line(-w,h,w,-h,2.1f);Line(-w,-h,w,h,2.1f);break;
                case Mark.Book:
                    foreach(int i in sides)
                    {
                        Line(0,-h,0,h*.7f,1.8f); Line(0,h*.7f,i*w,h,2);
                        Line(i*w,h,i*w,-h*.7f,2);Line(i*w,-h*.7f,0,-h,2);
                        Line(i*4,2,i*(w-3),4,1.4f,.85f);Line(i*4,-3,i*(w-3),-1,1.4f,.85f);
                    }
                    break;
                case Mark.Pause: foreach(int i in sides) Line(i*5,-h,i*5,h,4); break;
                case Mark.Bar: Line(-w,0,w,0,h*2);break;
                case Mark.Embers:
                    float t=Application.isPlaying?Time.unscaledTime:0;
                    for(int i=1;i<75;i++)
                    {
                        float phase=Mathf.Repeat(i*.679f+t*(.02f+i%7*.004f),1);
                        float x=w*(Mathf.Repeat(i*.618034f,1)*2-1)+Mathf.Sin(t*.34f+i)*18f;
                        float y=-h+2*h*phase, r=.7f+i%4*.39f;
                        Gem(x,y,r,r*1.35f,true,Mathf.Sin(phase*Mathf.PI)*(.64f+.33f*Mathf.Sin(t+i)));
                    }
                    break;
            }
        }
    }
}
