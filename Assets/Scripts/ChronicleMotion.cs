using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Mark=Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        // The location is derived from the existing stable page. Never save a camera position,
        // page counter or extra event in the narrative. The first long date also means day one.
        static int ActOf(StoryNode node)
        {
            var id=node?.origin;
            return id!=null && id.Length>=5 && id[0]=='A' && id[2]=='_' && id[1]>='1' && id[1]<='5'
                ?id[1]-'0':0;
        }

        static int DayOf(StoryNode node)
        {
            string stamp=node?.stamp;
            if(string.IsNullOrEmpty(stamp))return 0;
            if(stamp.StartsWith("事发后第三十五日",StringComparison.Ordinal))return 35;
            if(stamp.Contains("事发当日"))return 1;
            return stamp.Length>2 && stamp[0]=='D' && stamp[2]==' '?stamp[1]-'0':0;
        }

        internal static int LeavesFor(StoryNode before,StoryNode next,bool entering)
        {
            if(next==null)return 0;
            int act=ActOf(next), day=DayOf(next);
            if(entering)
            {
                if(act==0)return day==3?8:9;
                int section=(next.origin[3]-'0')*10+next.origin[4]-'0';
                // The first three leaves introduce the realm. Later registers fan faster.
                return Mathf.Clamp(2+act+(section>=3?1:0),3,8);
            }
            int oldAct=ActOf(before), oldDay=DayOf(before);
            if(day>0 && oldDay>0 && day!=oldDay)return 3;
            return oldAct>0 && act>0 && oldAct!=act?2:0;
        }

        bool turningBook;
        const float miniatureWidth=636, miniatureHeight=miniatureWidth*9/16;
        static readonly Vector2 pictureCenter=new Vector2(1421,-513);
        static readonly Vector2 stageCenter=new Vector2(960,-540);

        // Neither the type nor the figures are flattened to a screenshot. The actual game
        // viewport sits in the frame, and the camera comes to rest at exactly canvas scale 1.
        string MiniatureCaption(StoryNode node)
        {
            if(node.type=="ending")
            {
                var ending=Array.Find(story.Campaign.endings,e=>e.id==node.value);
                return ending==null ? UI.title : "《"+ending.title+"》";
            }
            return IsCard(node) ? "" : ShowTime(node.stamp);
        }

        void Illuminate(RectTransform book,StoryNode node,bool title)
        {
            if(!title)Print(book,"Left","Chronicle",0,0,960,1080,Color.white).uvRect=new Rect(0,0,.5f,1);
            Print(book,"Right","Chronicle",960,0,960,1080,Color.white).uvRect=new Rect(.5f,0,-.5f,1);
            float x=pictureCenter.x-miniatureWidth/2,y=-pictureCenter.y-miniatureHeight/2;
            Fill(book,"Indigo",x-13,y-13,miniatureWidth+26,miniatureHeight+26,lapis);
            Fill(book,"Gold",x-9,y-9,miniatureWidth+18,miniatureHeight+18,gilt);
            Fill(book,"Umber",x-5,y-5,miniatureWidth+10,miniatureHeight+10,ink);
            Print(book,"UpperBand","Headband",x-13,y-24,miniatureWidth+26,16,Color.white);
            Print(book,"LowerBand","Headband",x-13,y+miniatureHeight+8,miniatureWidth+26,16,Color.white);
            Print(book,"Bridge","Bridge",1241,143,360,132,Color.white,true);
            Sign(book,"UpperRule",Mark.Rule,1211,275,420,21,rubric);
            Sign(book,"LowerRule",Mark.Rule,1211,730,420,21,rubric);
            Label(book,"Moment",MiniatureCaption(node),1113,755,616,66,30,soot,TMPro.TextAlignmentOptions.Center,3);
            Print(book,"Seal","Seal",1361,823,120,144,Color.white,true);
        }

        CanvasGroup Colophon(RectTransform book,StoryNode node,bool outgoing=false)
        {
            var leaf=Box(book,outgoing?"PreviousChapter":"Colophon");
            var opacity=Part<CanvasGroup>(leaf);
            opacity.alpha=0;
            int act=ActOf(node);
            string heading=act==0?"尾声":"第"+"一二三四五"[act-1]+"幕";
            Label(leaf,"Chapter",heading,201,171,600,108,68,rubric,TMPro.TextAlignmentOptions.Center,18);
            Sign(leaf,"Line",Mark.Rule,279,291,444,23,lapis);
            Print(leaf,"Key","Key",328,353,335,401,Color.white,true).rectTransform.localRotation=Quaternion.Euler(0,0,-14);
            Sign(leaf,"Foot",Mark.Rule,279,792,444,23,lapis);
            Label(leaf,"Name","埃文篇",221,833,560,75,37,soot,TMPro.TextAlignmentOptions.Center,14);
            return opacity;
        }

        sealed class Leaf
        {
            public readonly RectTransform rect;
            readonly TurningLeaf paper,shade,art,lines,watermark;
            float last=-1;
            bool crossed;
            public Leaf(Transform stack,int number,Texture cover,bool final)
            {
                rect=Box(stack,"Leaf"+number);
                TurningLeaf Make(string name,TurningLeaf.Layer layer,Texture texture)
                {
                    var image=Part<TurningLeaf>(Box(rect,name));
                    image.Bind(layer,texture,number==0);
                    if(texture)image.material=PrintedStock(layer==TurningLeaf.Layer.Paper?"Chronicle":texture.name);
                    return image;
                }
                shade=Make("Cast",TurningLeaf.Layer.Shade,null);
                paper=Make("Vellum",TurningLeaf.Layer.Paper,cover);
                if(!final)watermark=Make("Reverse",TurningLeaf.Layer.Watermark,Resources.Load<Texture2D>("Press/Bridge"));
                if(number==0)return;
                string motif=(number%3) switch {1=>"Key",2=>"Seal",_=>"Bridge"};
                lines=Make("Ruling",TurningLeaf.Layer.Ruling,null);
                art=Make("Device",TurningLeaf.Layer.Illustration,Resources.Load<Texture2D>("Press/"+motif));
            }
            public void CrossSpine()
            {
                if(crossed)return;
                crossed=true;
                rect.SetAsLastSibling();
            }
            public void Pose(float phase)
            {
                if(phase==last)return;
                last=phase;
                shade.Turn(phase);paper.Turn(phase);
                if(art){art.Turn(phase);lines.Turn(phase);}
                if(watermark)watermark.Turn(phase);
            }
        }

        // One clock carries the landing of the last sheet into the lift. There is no
        // fixed hold between those motions and no catch-up jump after a long frame.
        IEnumerator BookTime(float seconds,Action<float> sample)
        {
            #if UNITY_EDITOR || GK_ACCEPTANCE
            if(accelerated && Time.captureDeltaTime<=0)seconds=.003f;
            #endif
            float elapsed=0,step=0;
            while(elapsed<seconds && !FastForward)
            {
                sample(elapsed);
                yield return null;
                float dt=Mathf.Min(FrameStep,.042f);
                step=step<=0?dt:Mathf.Lerp(step,dt,.44f);
                elapsed+=step;
            }
            sample(seconds);
        }

        IEnumerator Fan(Leaf[] leaves,CanvasGroup legend,bool entering,bool reverse=false,Action<float> lift=null)
        {
            float length=entering?.62f:.51f;
            float interval=entering?Mathf.Lerp(.32f,.166f,(leaves.Length-3)/6f):.235f;
            float end=length+interval*(leaves.Length-1);
            float riseAt=end-(entering?.23f:.16f);
            float duration=entering?1.46f:1.015f;
            int sounded=-1;
            bool landed=false;
            yield return BookTime(lift==null?end:riseAt+duration,time=>
            {
                if(lift!=null && time>=riseAt)lift(Mathf.Clamp01((time-riseAt)/duration));
                if(landed)return;
                landed=time>=end;
                time=Mathf.Min(time,end);
                for(int step=0;step<leaves.Length;step++)
                {
                    float k=Mathf.Clamp01((time-step*interval)/length);
                    // Turn the bound sheets in the opposite order on the way back.
                    var sheet=leaves[reverse?leaves.Length-1-step:step];
                    bool visible=(step==0 || time>=(step-1)*interval) &&
                        (step==leaves.Length-1 || time<length+(step+1)*interval);
                    if(sheet.rect.gameObject.activeSelf!=visible)sheet.rect.gameObject.SetActive(visible);
                    if(!visible)continue;
                    float phase=Mathf.Lerp(k,Mathf.SmoothStep(0,1,k),.6f);
                    sheet.Pose(reverse?1-phase:phase);
                    if(k>=.5f)sheet.CrossSpine();
                    if(k>.075f && step>sounded && !FastForward)
                    {
                        if(leaves.Length<=4 || step%2==0)audioDesk.Play("page");
                        sounded=step;
                    }
                }
                legend.alpha=reverse?Mathf.SmoothStep(1,0,Mathf.Clamp01(time/.14f)):
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(end-.14f,end,time));
            });
        }

        // Called only after the player has committed to leaving. Startup and switching
        // stories continue to use Home directly. This path never mutates the saved page.
        void ReturnToCover()
        {
            if(InTransition)return;
            CancelExecution();
            busy=true;
            autoplay=false;
            turningBook=true;
            DropFocus();
            toast.gameObject.SetActive(false);
            StartCoroutine(RewindToTitle(story.Current));
        }

        IEnumerator RewindToTitle(StoryNode current)
        {
            var window=overlay.Find("Window") as RectTransform;
            // Retain the final verdict itself as the illustration. Else dismiss the exit
            // confirmation so the live desk and its current line retreat into the frame.
            if(window && current.type!="ending")
                yield return FoldWindow(window,.20f,CloseNow,null);
            yield return BookPassage(false,LeavesFor(null,current,true),current,BookEnd.Menu);
        }

        static RectTransform WritingTable(RectTransform gate)
        {
            var table=Fill(gate,"Table",0,0,1920,1080,Hex("241711")).rectTransform;
            Print(table,"Hide","Hide",0,0,1920,1080,A(Color.white,.83f));
            Sign(table,"WindowLight",Mark.Glow,1085,-605,1520,1550,A(Hex("A36F3A"),.23f));
            Fill(table,"Inlay",1853,0,2,1080,A(gilt,.23f));
            Fill(table,"InlayFine",1860,0,1,1080,A(gilt,.32f));
            foreach(int y in new[]{97,540,983})
                Sign(table,"Stud"+y,Mark.Compass,1835,y-22,44,44,A(gilt,.48f));
            table.gameObject.SetActive(false);
            return table;
        }

        static float EaseCamera(float t)=>t*t*t*(10+t*(-15+6*t));

        enum BookEnd { Play, Menu, Shut }

        IEnumerator BookPassage(bool restored,int leafCount,StoryNode before,BookEnd target=BookEnd.Play)
        {
            bool fromMenu=before==null, toMenu=target==BookEnd.Menu, withdrawing=target!=BookEnd.Play;
            turningBook=true;
            DropFocus();
            var gate=Box(stage,"BookTransition");
            Part<RectMask2D>(gate);
            var table=withdrawing?null:WritingTable(gate);
            var book=Box(gate,"Spread");
            if(!withdrawing)Part<BookBinding>(Box(book,"Binding")).raycastTarget=false;
            Illuminate(book,before??story.Current,fromMenu||toMenu);
            var moment=book.Find("Moment").GetComponent<TMPro.TMP_Text>();
            if(!fromMenu && !withdrawing)
            {
                // A day-break intertitle announces tomorrow while the old save still says last night.
                moment.enabled=!IsCard(before);
                Colophon(book,before,true).alpha=1;
            }
            float scale=miniatureWidth/1920;
            var aperture=Fill(book,"Miniature",pictureCenter.x-miniatureWidth/2,-pictureCenter.y-miniatureHeight/2,
                miniatureWidth,miniatureHeight,ink).rectTransform;
            // A rectangular screen clip cuts the corners off a banked page. Use the
            // printed opening as the actual stencil while the book is off the table.
            if(withdrawing)Part<RectMask2D>(aperture);
            else Part<Mask>(aperture).showMaskGraphic=true;
            int playIndex=play.GetSiblingIndex(),pageIndex=page.GetSiblingIndex();
            int overlayIndex=overlay.GetSiblingIndex();
            bool keepEnding=toMenu && before.type=="ending";
            var view=(RectTransform)play.Find("Viewport");
            var clip=view.GetComponent<RectMask2D>();
            bool clipWasEnabled=clip.enabled;
            play.SetParent(aperture,false);
            play.anchoredPosition=new Vector2(miniatureWidth,-miniatureHeight)*.5f;
            play.localScale=Vector3.one*scale;
            var uiMount=Box(play,"ReadingLayer");
            uiMount.SetSiblingIndex(pageIndex);
            var controls=Part<CanvasGroup>(uiMount);
            page.SetParent(uiMount,false);
            if(keepEnding)overlay.SetParent(play,false);
            var stack=Box(book,"Leaves");
            var deck=Part<CanvasGroup>(stack);
            var sheets=new Leaf[leafCount];
            var texture=menu.Find("Cover").GetComponent<RawImage>().texture;
            for(int n=0;n<leafCount;n++)
            {
                int i=toMenu?n:leafCount-1-n;
                sheets[i]=new Leaf(stack,i,texture,i==leafCount-1);
                // Only the top sheet fades over the old scene. The lower leaves are opaque
                // before the first lifts, avoiding several illustrations showing through at once.
                if(toMenu)sheets[i].Pose(1);
                sheets[i].rect.gameObject.SetActive(n==leafCount-1);
            }
            var legend=Colophon(book,story.Current);
            Fill(gate,"InputGuard",0,0,1920,1080,Color.clear,true);
            bool fullPage=before!=null && (IsCard(before) || before.type=="ending");
            void SetField(float q,float zoom)
            {
                // First see a close crop of the room. Broaden to reveal the desk and the HUD.
                // The subject's apparent size must increase monotonically. Compensate for
                // the widening frame to avoid a small backwards jump near the end of the zoom.
                float subject=Mathf.Lerp(1.50f*scale,1,q*(2-q));
                float field=fullPage?1:subject/(scale*zoom);
                view.localScale=Vector3.one*field;
                view.anchoredPosition=new Vector2(960,-360*field);
                controls.alpha=fullPage?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.72f,q));
                uiMount.anchoredPosition=stageCenter-Vector2.up*(field-1)*590;
            }
            void Retreat(float q)
            {
                float zoom=Mathf.Lerp(1,1/scale,q);
                book.localScale=Vector3.one*zoom;
                book.anchoredPosition=Vector2.Lerp(pictureCenter,stageCenter,q)-(pictureCenter-stageCenter)*zoom;
                SetField(q,zoom);
            }
            bool raised=false;
            void Approach(float t)
            {
                if(!raised)
                {
                    raised=true;
                    table.gameObject.SetActive(true);
                    clip.enabled=false;
                }
                // The viewer is stationary. The fore-edge lifts first, the book slides
                // across the desk and the right-hand illustration rises into its final place.
                float slide=EaseCamera(Mathf.Clamp01(t/.81f));
                float k=t*t*(3-2*t);
                float depth=k*(.26f+.74f*k);
                float zoom=Mathf.Pow(1/scale,depth);
                float bank=28.935185f*t*t*(1-t)*(1-t)*(1-t); // t²(1-t)³ normalised at .4
                var attitude=Quaternion.Euler(10*bank,16*bank,2.3f*bank);
                Vector2 center=Vector2.Lerp(pictureCenter,stageCenter,slide)+Vector2.up*(33*bank);
                book.localRotation=attitude;
                book.localScale=Vector3.one*zoom;
                book.anchoredPosition3D=(Vector3)center-attitude*((Vector3)(pictureCenter-stageCenter)*zoom);
                SetField(Mathf.InverseLerp(1,1/scale,zoom),zoom);
            }
            Coroutine staging=null;
            try
            {
                if(withdrawing)
                {
                    // The real title sits under the turned left page. The last leaf to fall
                    // on the right uses its city painting, so there is no final scene cut.
                    Retreat(1);
                    legend.alpha=1;
                    if(target==BookEnd.Shut)
                    {
                        // Quit directly from the live right page. No title refresh or save lookup.
                        yield return Animate(.72f,t=>Retreat(1-EaseCamera(t)));
                        yield return ShutVolume(gate,book,legend);
                        yield break;
                    }
                    PrepareTitle();
                    yield return Animate(.86f,t=>Retreat(1-EaseCamera(t)));
                    yield return Animate(.19f,_=>{});
                    yield return Fan(sheets,legend,true,true);
                    yield break;
                }
                if(!fromMenu)
                {
                    yield return Animate(.44f,t=>{
                        Retreat(1-Mathf.SmoothStep(0,1,t));
                        deck.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.59f,1,t));
                    });
                }
                // A night card is a full page. Never expose the previous room as it recedes.
                fullPage=IsCard(story.Current) || story.Current.type=="ending";
                Retreat(0);
                deck.alpha=1;
                if(!fromMenu)
                {
                    moment.text=MiniatureCaption(story.Current);
                    moment.enabled=true;
                }
                if(restored)ApplyState(story.State,string.IsNullOrEmpty(story.State.music)?0:.4f);
                staging=StartCoroutine(PreparePage(restored));
                yield return Fan(sheets,legend,fromMenu||restored,false,Approach);
            }
            finally
            {
                // Restore the exact live hierarchy before enabling input or dispatching a reader.
                menu.gameObject.SetActive(toMenu);
                page.SetParent(play,false);page.SetSiblingIndex(pageIndex);
                uiMount.SetParent(null,false);Destroy(uiMount.gameObject);
                view.localScale=Vector3.one;view.anchoredPosition=new Vector2(960,-360);
                clip.enabled=clipWasEnabled;
                play.SetParent(stage,false);play.SetSiblingIndex(playIndex);
                play.anchoredPosition=stageCenter;play.localScale=Vector3.one;
                if(keepEnding){overlay.SetParent(stage,false);overlay.SetSiblingIndex(overlayIndex);}
                if(toMenu)HideStage();
                gate.gameObject.SetActive(false);gate.SetParent(null,false);Destroy(gate.gameObject);
                turningBook=false;
            }
            if(staging!=null)yield return staging;
        }
    }
}
