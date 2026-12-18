using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper
{
    // Vector ornaments are authored in canvas coordinates so the hairlines survive window resizing.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Filigree : MaskableGraphic
    {
        public enum Mark { Crest, Rule, Frame, Tab, Arrow, Shade, Glow, Mist, Compass, Book, Pause, Back, Bar, Embers,
            Action, Row, Utility, Quill, Hourglass, Play, Lock, Tick, Entry, Key, Scale, Sun, Sound, Leaf }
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
            var hot=color.r+color.g+color.b<1.65f?new Color(.50f,.205f,.157f,1):new Color(.965f,.858f,.66f,1);
            var tone=Color.Lerp(color,hot,focus*.83f);
            tone.a*=a;
            return tone;
        }
        void Line(float x,float y,float x1,float y1,float t=1.45f,float a=1,float b=-1)
        {
            Vector2 p=new Vector2(x,y), q=new Vector2(x1,y1);
            float width=(x==x1||y==y1)?Mathf.Max(t,1.25f):t;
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

        void Ring(float x,float y,float r,float width=1.8f)
        {
            for(int j=0;j<24;j++)
            {
                float a=j*Mathf.PI/12,b=(j+1)*Mathf.PI/12;
                Line(x+r*Mathf.Cos(a),y+r*Mathf.Sin(a),x+r*Mathf.Cos(b),y+r*Mathf.Sin(b),width);
            }
        }
        // A warded key is also the title cursor. Strokes sit inside the target at every scale.
        void Ward(float x,float y,float d,float a=1)
        {
            Line(x,y,x+d*30,y,2.2f,a);
            foreach(int i in sides)
            {
                Line(x+d*4,y+i*8,x-d*4,y+i*8,2,a);
                Line(x-d*4,y+i*8,x-d*10,y,1.9f,a);
                Line(x+d*4,y+i*8,x+d*10,y,1.9f,a);
            }
            Gem(x,y,3.3f,4,true,a);
            Line(x+d*15,y+3,x+d*15,y-3,2,a);
            Line(x+d*24,y,x+d*24,y-5,2.4f,a);
            Line(x+d*29,y,x+d*29,y-7,2.4f,a);
        }
        // Open rules are reserved for inked actions. Quiet rows only acquire an edge on focus.
        void Band(bool tab)
        {
            float t=highlight?1:focus;
            float y=h-7-press*2;
            foreach(int s in sides)
            {
                float a=tab?t:(highlight?.78f+.16f*focus:.36f+.51f*focus);
                Line(0,s*y,-w+18,s*y,1.6f,a,a*.25f);
                Line(0,s*y,w-18,s*y,1.6f,a,a*.25f);
            }
            if(tab && t>0)
            {
                Ward(-w+81+focus*6,0,1,t);
                Ward(w-81-focus*6,0,-1,t);
            }
            else if(!tab && w>96 && (highlight || focus>0))
            {
                foreach(int s in sides)
                {
                    float x=s*(w-37-4*focus);
                    Gem(x,0,3.1f,5,true,t);
                    Line(x,0,x+s*16,0,1.4f,t,0);
                }
            }
        }
        void Binding()
        {
            if(h<60) { Band(false);return; }
            foreach(int i in sides)
            {
                Line(-w+19,i*(h-1),w-19,i*(h-1),2,.55f);
                Line(-w+9,i*(h-7),w-9,i*(h-7),1.2f,.28f);
                Line(i*(w-6),-h+10,i*(w-6),h-10,1.4f,.31f);
                foreach(int j in sides)
                {
                    float x=i*(w-7),y=j*(h-7);
                    // Folded brass book corner with two rivets and a pierced trefoil.
                    Line(x-i*83,y,x,y,2,.1f,.95f);
                    Line(x,y,x,y-j*83,2,.95f,.1f);
                    Line(x-i*40,y,x,y-j*40,2,.65f);
                    Line(x-i*29,y,x,y-j*29,1.3f,.6f);
                    Gem(x-i*8,y-j*8,3.7f,3.7f,true);
                    Gem(x-i*30,y-j*6,2.4f,2.4f,true);
                    Gem(x-i*6,y-j*30,2.4f,2.4f,true);
                    Line(x-i*8,y-j*8,x-i*32,y-j*32,1.6f,.82f,.26f);
                }
            }
        }
        void Pictogram()
        {
            switch(kind)
            {
                case Mark.Row: case Mark.Utility:
                    if(kind==Mark.Row)Line(-w,-h+1,w,-h+1,1.3f,.32f,.08f);
                    if(focus>0){
                        Line(-w+2,-h+5,-w+2,h-5,3.2f,focus);
                        Line(-w+2,-h+3,w,-h+3,1.6f,focus,0);
                    }
                    break;
                case Mark.Key: Ward(-9,0,1); break;
                case Mark.Quill:
                    Line(-w,-h,w*.77f,h*.83f,2.2f);
                    for(int i=0;i<11;i++){
                        float d=i/10f, x=w*(-.59f+d*1.32f), y=h*(-.55f+d*1.38f);
                        float spread=Mathf.Sin((d+.08f)*2.85f);
                        if(i!=7)Line(x-2,y,x-2-w*.29f*spread,y+h*.62f*spread,2.8f);
                        if(i!=4)Line(x+2,y,x+w*.58f*spread+2,y-h*.19f*spread,2.5f);
                    }
                    Line(w*.34f,h*.70f,w,h,2.2f);
                    Line(w*.72f,h*.44f,w,h,2.3f);
                    Line(-w,-h,w*.55f,-h,1.5f,.92f,0);
                    break;
                case Mark.Hourglass:
                    foreach(int i in sides){
                        Line(-w,h*i,w,h*i,2.6f);
                        Line(-w*.73f,h*i-3*i,w*.73f,h*i-3*i,1.4f);
                        Line(-w*.72f,h*i-3*i,w*.72f,-h*i+3*i,1.9f);
                    }
                    Gem(0,-h*.57f,w*.51f,3.2f,true);
                    Line(0,-1,0,-h*.5f,1.7f);
                    Line(-3,h*.4f,3,h*.4f,2.6f);
                    break;
                case Mark.Play:
                    foreach(int i in sides){
                        Line(w-1,0,-3,h*.78f*i,3);
                        Line(1,0,-w,h*.78f*i,3);
                    }
                    break;
                case Mark.Lock:
                    Ring(0,3,6,2.8f);
                    Line(-9,-5,9,-5,11);
                    break;
                case Mark.Tick:
                    Line(-w,0,-w*.28f,-h*.69f,2.8f);
                    Line(-w*.28f,-h*.69f,w,h*.8f,2.8f);
                    break;
                case Mark.Entry:
                    Line(-w*.82f,0,w,0,2.3f);
                    foreach(int i in sides)Line(w,0,w*.27f,i*h*.76f,2.5f);
                    break;
                case Mark.Scale:
                    for(int j=-1;j<=1;j++){
                        float x=j*w*.78f,y=j==0?-h*.37f:h*(j<0?.54f:.18f);
                        Line(x,-h,x,h,2);Gem(x,y,4.8f,5.4f,true);
                    }
                    break;
                case Mark.Sun:
                    Ring(0,0,w*.45f,2);
                    for(int j=0;j<12;j++){
                        float a=j*Mathf.PI/6;
                        float x=w*Mathf.Cos(a),y=h*Mathf.Sin(a);
                        Line(x*.66f,y*.66f,x,y,2);
                    }
                    break;
                case Mark.Sound:
                    Line(-w*.79f,-3,-w*.79f,3,5);
                    Line(-1,-h*.75f,-1,h*.75f,2);
                    foreach(int i in sides){
                        Line(-w*.62f,i*3,-1,h*.75f*i,2);
                        Line(4,i*6,7,0,2);
                        Line(8,i*10,12,0,2);
                    }
                    break;
                case Mark.Leaf:
                    foreach(int i in sides){
                        Line(i*w*.72f,h,i*w*.72f,-h,2);
                        Line(-w*.72f,i*h,w*.72f,i*h,2);
                    }
                    for(int j=0;j<3;j++)Line(-w*.41f,h*.52f-j*5,w*.39f,h*.52f-j*5,1.7f);
                    Gem(w*.56f,-h*.68f,4.1f,5.5f,true);
                    break;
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
                case Mark.Frame: Binding(); break;
                case Mark.Action: Band(false);break;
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
                    Band(true);break;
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
                default: Pictogram(); break;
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
