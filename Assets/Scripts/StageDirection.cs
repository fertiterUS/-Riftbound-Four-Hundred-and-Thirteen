using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark = Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        RectTransform scenery, foreground, regions, card;
        CanvasGroup pageGroup, titleGroup, veil;
        RawImage incoming;
        Image advanceTarget, night;
        Filigree glow, motes;
        TextMeshProUGUI cardText;
        float intensity;
        bool showingPanel;
        #if UNITY_EDITOR || GK_ACCEPTANCE
        readonly bool accelerated=Array.IndexOf(Environment.GetCommandLineArgs(),"-v04-test")>=0 &&
            Array.IndexOf(Environment.GetCommandLineArgs(),"-native-timing")<0;
        #endif
        Coroutine windowMotion;
        Vector2 restPoint;
        bool skipRequested;
        bool FastForward => skipRequested;
        public bool LockInProgress { get; private set; }
        int execution;
        RectTransform timeStrip;
        public void RequestSkip()
        {
            if(turningBook || ((busy||LockInProgress) && !overlay.gameObject.activeSelf))skipRequested=true;
        }

        void CancelExecution()
        {
            execution++;
            if(timeStrip)timeStrip.gameObject.SetActive(false);
            LockInProgress=false;
            skipRequested=false;
            audioDesk.StopKnocks();
        }

        // The saved cursor is already L007. A restore rebuilds its caption, never this transient interval.
        IEnumerator ExecutionBeat(int ticket)
        {
            SetActor("",0,0,0,0);
            audioDesk.Music("",0);
            if(!timeStrip)
            {
                timeStrip=Box(play,"Execution");
                RoomClock(timeStrip,"Clock",story.Current.stamp);
                Btn(timeStrip,"Pause",labels.pause,1683,42,179,68,Pause,false,25,Mark.Pause,Finish.Tool);
            }
            timeStrip.SetAsLastSibling();
            timeStrip.gameObject.SetActive(true);
            // Present one cleared frame before submitting the sound, including on fast forward.
            yield return null;
            if(ticket!=execution)yield break;
            float left=audioDesk.PlayKnocks();
            LockInProgress=true;
            busy=false;
            bool held=false;
            while(left>0)
            {
                yield return null;
                if(ticket!=execution)yield break;
                bool paused=overlay.gameObject.activeSelf;
                if(held!=paused){held=paused;audioDesk.HoldKnocks(held);}
                if(held)continue;
                // F8 reveals the accessible caption early without issuing a second play.
                if(FastForward)break;
                left-=Mathf.Min(.1f,Time.unscaledDeltaTime);
            }
            timeStrip.gameObject.SetActive(false);
            LockInProgress=false;
            busy=true;
        }

        void BuildSceneLayers()
        {
            var clip=Box(play,"Viewport",0,0,1920,720);
            Part<RectMask2D>(clip);
            scenery=Box(clip,"Scenery",0,0,1920,720);
            restPoint=scenery.anchoredPosition;
            RectTransform Layer(string name)=>Box(scenery,name,0,0,1920,720);
            var backgrounds=Layer("Backdrops");
            var weather=atmosphere=Layer("Atmosphere");
            var portraits=Layer("Portraits");
            foreground=Layer("Foreground");
            regions=Layer("Hotspots");

            // Keep the V0.1 scene bindings and move the three old graphics to their new parents once.
            void Migrate(string name,Transform parent)
            {
                var old=play.Find(name);
                if(old && !parent.Find(name))old.SetParent(parent,false);
            }
            Migrate("Background",backgrounds);
            Migrate("Portrait",portraits);
            Migrate("Vignette",weather);
            backdrop=ArtBox(backgrounds,"Background",0,0,1920,720,"hall");
            incoming=ArtBox(backgrounds,"Crossfade",0,0,1920,720,null);
            night=Fill(weather,"Exposure",0,0,1920,720,A(Hex("090910"),0));
            glow=Sign(weather,"Lantern",Mark.Glow,0,0,1920,720,A(Hex("FFBE61"),0));
            motes=Sign(weather,"Dust",Mark.Embers,16,0,1888,704,A(Hex("FFD290"),.58f));
            Sign(weather,"Vignette",Mark.Mist,0,588,1920,132,A(ink,.76f)).transform.SetAsLastSibling();
            actor=ArtBox(portraits,"Portrait",230,28,550,692,"figure");
            partner=ArtBox(portraits,"PreviewPartner",0,0,402,536,null);
        }

        void BuildIntertitle()
        {
            card=Box(stage,"Intertitle");
            titleGroup=Part<CanvasGroup>(card);
            titleGroup.blocksRaycasts=false;
            Fill(card,"Velvet",0,0,1920,1080,A(Hex("09080A"),.87f));
            Sign(card,"Firelight",Mark.Glow,180,130,1560,820,A(Hex("AC773B"),.13f));
            if(card.Find("Emblem"))card.Find("Emblem").gameObject.SetActive(false);
            Print(card,"Bridge","Bridge",746,239,428,144,Color.white,true);
            Sign(card,"UpperRule",Mark.Rule,497,407,926,30,A(gilt,.8f));
            cardText=Label(card,"Words","",220,450,1480,184,55,bone,TextAlignmentOptions.Center,12);
            Sign(card,"LowerRule",Mark.Rule,497,665,926,30,gilt);
            titleGroup.alpha=0;
            card.gameObject.SetActive(false);
        }

        void TickAtmosphere()
        {
            if(!play.gameObject.activeSelf)return;
            if((Time.frameCount&1)==0)motes.Refresh();
            if(InRoom)return;
            if(intensity<=0)return;
            float pulse=.92f+.08f*Mathf.PerlinNoise(0,Time.unscaledTime*2.8f);
            glow.color=A(glow.color,intensity*pulse*.36f);
        }

        void SetLight(float level,float x,float y,float w,float h)
        {
            if(w>0 && h>0)Place(glow.rectTransform,x,y,w,h);
            intensity=level;
            glow.color=A(glow.color,level*.36f);
        }

        // A loaded page or a skipped cue must land on the same persistent visual and sonic state.
        void ApplyState(StoryState s,float mixTime)
        {
            SetArt(backdrop,s?.background);
            SetArt(incoming,null);
            SetActor(s?.portrait,s?.x??0,s?.y??0,s?.width??0,s?.height??0);
            if(Official)
            {
                SetRoomLight(s==null?new Vector4(1,0,0,0):PageLight,s?.glow??0,(s?.darkness??0)>.6f?1:0);
            }
            else
            {
                night.color=A(night.color,s?.darkness??0);
                SetLight(s?.glow??0,s?.lightX??0,s?.lightY??0,s?.lightW??0,s?.lightH??0);
            }
            audioDesk.Music(s?.music,mixTime);
            audioDesk.Ambience(s?.ambience);
            scenery.localScale=Vector3.one;
            scenery.anchoredPosition=restPoint;
            curtain.color=Color.clear;
            card.gameObject.SetActive(false);
        }

        static float FrameStep
        {
            get
            {
                #if UNITY_EDITOR || GK_ACCEPTANCE
                if(Time.captureDeltaTime>0)return Time.captureDeltaTime;
                #endif
                return Time.unscaledDeltaTime;
            }
        }

        IEnumerator Animate(float seconds,Action<float> sample)
        {
            #if UNITY_EDITOR || GK_ACCEPTANCE
            if(accelerated && Time.captureDeltaTime<=0 && seconds>0)seconds=.003f;
            #endif
            for(float t=0;t<seconds && !FastForward;t+=FrameStep)
            {
                sample(t/seconds);
                yield return null;
            }
            sample(1);
        }

        IEnumerator Dissolve(string asset,float seconds)
        {
            SetArt(incoming,asset);
            yield return Animate(seconds,t=>incoming.color=A(Color.white,Mathf.SmoothStep(0,1,t)));
            SetArt(backdrop,asset);
            SetArt(incoming,null);
        }

        IEnumerator CueLight(StoryNode e)
        {
            var r=glow.rectTransform;
            float first=intensity;
            if(first==0 && e.amount>0)SetLight(0,e.x,e.y,e.width,e.height);
            Vector2 p=r.anchoredPosition, size=r.sizeDelta;
            Vector2 target=e.amount>0?new Vector2(e.x+e.width/2,-e.y-e.height/2):p;
            var area=e.amount>0?new Vector2(e.width,e.height):size;
            yield return Animate(e.seconds,t=>
            {
                float a=Mathf.SmoothStep(0,1,t);
                r.anchoredPosition=Vector2.Lerp(p,target,a);
                r.sizeDelta=Vector2.Lerp(size,area,a);
                intensity=Mathf.Lerp(first,e.amount,a);
                glow.color=A(glow.color,intensity*.36f);
            });
        }

        IEnumerator Shake(float displacement,float seconds)
        {
            // A short damped impulse. The clipped overscan never exposes the scene edges.
            yield return Animate(seconds,t=>
            {
                float amount=displacement*(1-t)*(1-t);
                float phase=t*seconds*66;
                scenery.localScale=Vector3.one*(1+amount/345);
                scenery.anchoredPosition=restPoint+amount*new Vector2(Mathf.Sin(phase),.73f*Mathf.Sin(phase*1.51f));
            });
        }

        IEnumerator KeyText(StoryNode e)
        {
            cardText.text=e.text;
            card.gameObject.SetActive(true);
            yield return Animate(e.seconds>0?e.seconds:2,t=>
            {
                titleGroup.alpha=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*5);
                cardText.rectTransform.anchoredPosition=new Vector2(960,-542-14*(1-t)*(1-t));
            });
            card.gameObject.SetActive(false);
        }

        void PanelPose(float weight)
        {
            pageGroup.alpha=weight;
            page.anchoredPosition=new Vector2(960,-540-(1-weight)*32);
        }

        IEnumerator Panel(bool show,float seconds)
        {
            float current=pageGroup.alpha;
            showingPanel=show;
            if(show)page.gameObject.SetActive(true);
            yield return Animate(seconds,t=>PanelPose(Mathf.SmoothStep(current,show?1:0,t)));
            if(!show)page.gameObject.SetActive(false);
        }

        static bool NeedsClearStage(StoryNode n) =>
            n.type=="fade"||n.type=="caption"||n.type=="portrait"||n.type=="crossfade";

        IEnumerator ShowPage(bool restored,int leaves,StoryNode before)
        {
            if(leaves>0)yield return BookPassage(restored,leaves,before);
            else yield return PreparePage(restored);
            // A paused execution may be cancelled by a confirmed return to the title.
            if(turningBook)yield break;
            if(skipRequested){ApplyState(story.State,0);skipRequested=false;}
            pageGroup.blocksRaycasts=true;
            busy=false;
            if(Official && story.Reading)Reader();
            else if(story.Current.type=="ending")Ending();
        }

        IEnumerator PreparePage(bool restored)
        {
            ClearRows(actions);
            if(!Official)ClearRows(foreground);
            ClearRows(regions);
            if(Official)DressDesk(RoomArt.Desk(story.Current));
            bool prepared=false;
            void Prepare()
            {
                if(prepared)return;
                PaintPage(restored);
                prepared=true;
            }
            if(!story.Effects.Exists(n=>n.type=="panel") && showingPanel && story.Effects.Exists(NeedsClearStage))
                yield return Panel(false,.15f);
            foreach(var e in story.Effects)
            {
                if(FastForward && !Official)break;
                // A timed intertitle or the knock sequence must have the entire stage to itself.
                if(e.type=="caption" || (e.type=="sound" && e.asset=="sfx_lock_iron"))
                    while(turningBook)yield return null;
                switch(e.type)
                {
                    case "background":SetArt(backdrop,e.asset);break;
                    case "crossfade":yield return Dissolve(e.asset,e.seconds);break;
                    case "portrait":
                        bool show=!string.IsNullOrEmpty(e.asset);
                        float length=actor.enabled&&show?e.seconds*.5f:e.seconds;
                        if(actor.enabled)yield return Fade(actor,actor.color.a,0,length);
                        SetActor(e.asset,e.x,e.y,e.width,e.height);
                        if(show)yield return Fade(actor,0,1,length);
                        break;
                    case "panel":
                        if(e.value=="show")Prepare();
                        yield return Panel(e.value=="show",e.seconds);
                        break;
                    case "caption":yield return KeyText(e);break;
                    case "brightness":
                        yield return Official?ChangeRoomLight(e):Fade(night,night.color.a,1-e.amount,e.seconds);
                        break;
                    case "light":yield return Official?ChangeRoomLight(e):CueLight(e);break;
                    case "shake":yield return Shake(e.amount,e.seconds);break;
                    case "sound":
                        if(Official && e.asset=="sfx_lock_iron")
                        {
                            int ticket=++execution;
                            yield return ExecutionBeat(ticket);
                            if(ticket!=execution)yield break;
                        }
                        else audioDesk.Play(e.asset);
                        break;
                    case "music":audioDesk.Music(e.asset,e.seconds);break;
                    case "ambience":audioDesk.Ambience(e.asset);break;
                    case "clue":audioDesk.Play("clue");Notice("已获得线索    "+story.GetClue(e.asset).name);break;
                    case "fade":
                        curtain.color=A(Color.black,e.value=="in"?1:0);
                        yield return Fade(curtain,curtain.color.a,e.value=="in"?0:1,e.seconds);
                        break;
                }
            }
            if(curtain.color.a>.01f)yield return Fade(curtain,curtain.color.a,0,.25f);
            Prepare();
            if(!showingPanel)yield return Panel(true,restored?.12f:.23f);
        }

        IEnumerator Fade(Graphic g,float from,float to,float seconds) =>
            Animate(seconds,t=>g.color=A(g.color,Mathf.SmoothStep(from,to,t)));

        void OpenWindow(RectTransform window,float duration,bool inspection)
        {
            windowMotion=StartCoroutine(WindowTween(window,duration,inspection,null));
        }

        void CloseItem(float seconds,Action after)
        {
            if(windowMotion!=null)return;
            windowMotion=StartCoroutine(WindowTween((RectTransform)overlay.Find("Window"),seconds,true,after));
        }

        IEnumerator WindowTween(RectTransform window,float duration,bool inspection,Action after)
        {
            var origin=window.anchoredPosition;
            var item=inspection?window.Find("Item") as RectTransform:null;
            yield return Animate(duration,t=>
            {
                float v=after==null?1-Mathf.Pow(1-t,3):1-t*t;
                veil.alpha=v;
                window.anchoredPosition=origin+Vector2.down*((inspection?34:12)*(1-v));
                window.localScale=Vector3.one*Mathf.Lerp(inspection?.925f:1f,1,v);
                if(item)
                {
                    item.localScale=Vector3.one*Mathf.Lerp(.68f,1,v);
                    item.localRotation=Quaternion.Euler(0,0,(1-v)*-7);
                }
            });
            windowMotion=null;
            #if UNITY_EDITOR || DEBUG
            if(!busy)skipRequested=false;
            #endif
            after?.Invoke();
        }
    }
}
