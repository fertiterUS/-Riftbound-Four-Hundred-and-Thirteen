using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark=Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        // Only the affirmative button reaches this point. A cancelled prompt, a return
        // to the title, a failed startup and a system close all keep their own paths.
        void Quit()
        {
            if(InTransition)return;
            if(!Official || !menu || !audioDesk){QuitNow();return;}
            CancelExecution();
            busy=turningBook=true;
            autoplay=false;
            DropFocus();
            toast.gameObject.SetActive(false);
            StartCoroutine(CloseAndQuit());
        }

        IEnumerator CloseAndQuit()
        {
            bool reading=play.gameObject.activeSelf && story.Current!=null;
            audioDesk.Music("",reading?2.5f:1.9f);
            var sheet=overlay.Find("Window") as RectTransform;
            if(sheet)yield return FoldWindow(sheet,.20f,CloseNow,null);

            if(reading)
            {
                yield return BookPassage(false,0,story.Current,BookEnd.Shut);
            }
            else
            {
                var gate=Box(stage,"BookTransition");
                Part<RectMask2D>(gate);
                var book=Box(gate,"Spread");
                Print(book,"Right","Chronicle",960,0,960,1080,Color.white).uvRect=new Rect(.5f,0,.5f,1);
                yield return ShutVolume(gate,book,null);
            }
            // Keep a fully black frame through application shutdown, including a skip.
            curtain.transform.SetAsLastSibling();
            curtain.color=Color.black;
            yield return null;
            QuitNow();
        }

        IEnumerator ShutVolume(RectTransform gate,RectTransform book,CanvasGroup legend)
        {
            var table=WritingTable(gate);
            table.SetAsFirstSibling();
            // The left inlay comes into view when the volume pulls away from the frame.
            Fill(table,"LeftLine",65,0,2,1080,A(gilt,.23f));
            Fill(table,"LeftFine",59,0,1,1080,A(gilt,.32f));
            foreach(int y in new[]{97,540,983})
                Sign(table,"StudLeft"+y,Mark.Compass,41,y-22,44,44,A(gilt,.48f));
            Sign(table,"Candle",Mark.Glow,-245,-604,1740,1500,A(Hex("DB8D42"),.19f));
            var paper=menu.Find("Cover").GetComponent<RawImage>().texture;
            var binding=Resources.Load<Texture2D>("Press/Binding");
            if(!binding)yield break;
            var left=book.Find("Left");
            if(left)left.gameObject.SetActive(false);
            ClosingBoard Make(ClosingBoard.Surface part)
            {
                var layer=Part<ClosingBoard>(Box(book,part.ToString()));
                layer.Bind(part,paper,binding);
                if(part==ClosingBoard.Surface.Face)layer.material=PrintedStock("Chronicle");
                return layer;
            }
            var bottom=Make(ClosingBoard.Surface.UnderBook);
            bottom.transform.SetAsFirstSibling();
            var shadow=Make(ClosingBoard.Surface.Cast);
            var edges=Make(ClosingBoard.Surface.Edges);
            var cover=Make(ClosingBoard.Surface.Face);
            if(legend)legend.transform.SetAsLastSibling();
            var presence=Part<CanvasGroup>(book);
            var title=Label(book,"BookTitle","断界",1069,331,750,358,240,Color.white,TextAlignmentOptions.Center,18);
            title.textWrappingMode=TextWrappingModes.NoWrap;
            var gold=Resources.Load<Material>("Press/GoldLeaf");
            if(gold)title.fontSharedMaterial=gold;
            title.enableVertexGradient=true;
            var letters=Part<CanvasGroup>(title);
            Color goldTop=Hex("FFE29A"),goldFoot=Hex("C3863D"),goldLight=Hex("FFDE91");
            float previous=-1;
            var fade=Fill(gate,"FadeOut",0,0,1920,1080,Color.clear,true);
            bool swept=false,landed=false;
            const float contact=1.28f;
            yield return BookTime(3.04f,seconds=>
            {
                float Progress(float a,float b)=>Mathf.InverseLerp(a,b,seconds);
                float Ease(float a,float b)=>EaseCamera(Progress(a,b));
                float clean=Ease(0,.16f);
                if(legend)legend.alpha=1-clean;
                else presence.alpha=clean;
                if(seconds>=.16f && !table.gameObject.activeSelf)
                {
                    table.gameObject.SetActive(true);
                    menu.gameObject.SetActive(false);
                }

                // The heavy outer board accelerates through the hinge, then settles on the page block.
                float t=Progress(.21f,contact);
                float turn=t*t*(2.65f-1.65f*t);
                bottom.Turn(turn);shadow.Turn(turn);edges.Turn(turn);cover.Turn(turn);
                float settle=Ease(contact,1.36f)-Ease(1.36f,1.53f);
                float scale=1-.37f*Ease(.10f,.74f)+.187f*Ease(.79f,2.14f)-.005f*settle;
                float center=Ease(.28f,1.38f);
                book.localScale=Vector3.one*scale;
                book.anchoredPosition=stageCenter+new Vector2(-480*scale*center,-34*Mathf.Sin(turn*Mathf.PI)-4*settle);

                if(!swept && seconds>=.32f)
                {
                    swept=true;
                    if(!FastForward)audioDesk.Play("page");
                }
                if(!landed && seconds>=contact)
                {
                    landed=true;
                    if(!FastForward)audioDesk.Play("sfx_ledger");
                }
                // Gilding becomes legible only once the outer board is face up and seated.
                letters.alpha=Ease(contact,1.77f);
                float light=Ease(1.35f,1.84f)-Ease(1.84f,2.36f);
                if(light!=previous)
                {
                    previous=light;
                    var highlight=Color.Lerp(goldTop,Color.white,light);
                    var foot=Color.Lerp(goldFoot,goldLight,light);
                    title.colorGradient=new VertexGradient(highlight,highlight,foot,foot);
                }
                float black=Ease(2.61f,3.04f);
                fade.color=A(Color.black,black);
                if(black>0)audioDesk.Mix(preferences.master*(1-black),preferences.music,preferences.effects,preferences.ambience);
            });
        }
    }
}
