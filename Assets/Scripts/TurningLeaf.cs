using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper
{
    // A leaf bends around the binding. Integrating the tangent of a circular arc keeps the
    // length of the paper constant. Project here so the ordinary overlay canvas, mask,
    // resolution scaling and the original title painting all share one coordinate system.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TurningLeaf : MaskableGraphic
    {
        public enum Layer { Shade, Paper, Illustration, Ruling, Watermark }
        Layer layer;
        Texture impression;
        bool cover;
        float phase, angle, bend, lift;
        Rect engraving;
        public override Texture mainTexture => impression ? impression : Texture2D.whiteTexture;

        public void Bind(Layer part,Texture texture,bool city)
        {
            layer=part; impression=texture; cover=city; raycastTarget=false;
            if((part==Layer.Illustration || part==Layer.Watermark) && texture)
            {
                float k=Mathf.Min(488f/texture.width,372f/texture.height);
                float width=texture.width*k/960, height=texture.height*k/1080;
                engraving=new Rect(.48f-width/2,.52f-height/2,width,height);
            }
            SetAllDirty();
        }

        public void Turn(float time)
        {
            if(time==phase)return;
            phase=time;
            SetVerticesDirty();
        }

        // s is distance from the spine. The lower free corner lifts first.
        Vector2 Project(float s,float v,out float facing)
        {
            float a=angle+(.5f-v)*lift*.32f;
            float start=a-.5f*bend;
            float end=start+s*bend;
            float x,z;
            if(bend<.001f){x=s*Mathf.Cos(a);z=0;}
            else
            {
                x=(Mathf.Sin(end)-Mathf.Sin(start))/bend;
                z=(Mathf.Cos(start)-Mathf.Cos(end))/bend;
            }
            float perspective=1/(1-.22f*z);
            facing=Mathf.Cos(end);
            return new Vector2(x*960*perspective,(v-.5f)*1080*perspective+z*26);
        }

        void Patch(VertexHelper mesh,Rect bounds,int columns,int rows,Color tint)
        {
            int start=mesh.currentVertCount;
            for(int column=0;column<=columns;column++)
            for(int row=0;row<=rows;row++)
            {
                float u=(float)column/columns, v=(float)row/rows;
                float s=bounds.x+u*bounds.width, y=bounds.y+v*bounds.height;
                var point=Project(s,y,out float normal);
                bool front=normal>=0;
                // The illuminated verso is the left half of the same double-page spread.
                var uv=layer==Layer.Paper?new Vector2(.5f+s*(front && cover?.5f:-.5f),y):new Vector2(u,v);
                if(layer==Layer.Watermark)uv.x=1-u;
                float light=1-lift*(.36f*(1-Mathf.Abs(normal))+.19f*(1-s));
                light+=lift*.22f*Mathf.Exp(-38*(normal-.58f)*(normal-.58f));
                Color tone=new Color(light,light*(1-.035f*lift),light*(1-.12f*lift),1);
                if(layer!=Layer.Paper)tone.a=Mathf.SmoothStep(0,1,Mathf.Clamp01(normal*(layer==Layer.Watermark?-5:5)));
                mesh.AddVert(point,tone*tint,uv);
                if(column==0||row==0)continue;
                int i=start+column*(rows+1)+row;
                mesh.AddTriangle(i-rows-2,i-rows-1,i);
                mesh.AddTriangle(i-rows-2,i,i-1);
            }
        }

        void Shadow(VertexHelper mesh)
        {
            if(lift<.001f)return;
            // Penumbra on the exposed page. Shadow and hinge follow the same bend.
            float edge=Project(1,.5f,out _).x;
            for(int i=0;i<=36;i++)
            {
                float x=(i-18)*54f;
                float d=x-Mathf.Clamp(x,Mathf.Min(0,edge),Mathf.Max(0,edge));
                float k=lift*.64f*Mathf.Exp(-d*d/56000);
                Color tone=new Color(.095f,.049f,.022f,k);
                mesh.AddVert(new Vector2(x,-540),tone,Vector2.zero);
                mesh.AddVert(new Vector2(x,540),tone,Vector2.zero);
                if(i==0)continue;
                int n=i*2;
                mesh.AddTriangle(n-2,n-1,n+1);mesh.AddTriangle(n-2,n+1,n);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            angle=Mathf.PI*phase;
            lift=Mathf.Max(0,Mathf.Sin(angle));
            bend=1.43f*lift;
            if(layer==Layer.Shade){Shadow(mesh);return;}
            if(layer==Layer.Paper){Patch(mesh,new Rect(0,0,1,1),56,12,Color.white);return;}
            if(layer==Layer.Watermark)
            {
                if(phase>.25f)Patch(mesh,engraving,24,8,new Color(.73f,.47f,.27f,.48f));
                return;
            }
            if(phase>.78f || cover)return;
            if(layer==Layer.Illustration){Patch(mesh,engraving,24,8,Color.white);return;}
            // Rubric and marginal ruling, without imitating lines of unreadable script.
            var red=new Color(.45f,.08f,.04f,.81f);
            var blue=new Color(.08f,.16f,.34f,.64f);
            for(int i=0;i<2;i++)
            {
                float y=i==0?.233f:.799f;
                Patch(mesh,new Rect(.231f,y,.501f,.004f),22,1,red);
                Patch(mesh,new Rect(.308f,y+.012f,.347f,.002f),20,1,blue);
            }
        }
    }
}
