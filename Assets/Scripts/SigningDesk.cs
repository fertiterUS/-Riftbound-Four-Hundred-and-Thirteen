using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark=Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        void SignReport(bool opening,bool personal,Action confirm)
        {
            bool split=!opening&&!personal;
            var r=WorkSheet(opening?"早班值守簿":personal?"亲历陈述":"分卷经手",
                "按住笔尖向右拖。也可以点签名栏，或用方向键选中后按回车。",out var note);
            var done=Deliver(r,opening?"继续值守":split?"分开交卷":"以本名递交陈述",confirm);
            SetReady(done,false,split?"两联待签":"待落笔");
            int required=split?2:1;
            bool[] signed=new bool[required];
            int finished=0;
            for(int i=0;i<required;i++)
            {
                int slot=i;
                float x=split?61+760*i:72,w=split?755:1496;
                WorkPaper(r,"Form"+i,x,133,w,598,opening?"P3":"P1");
                string heading=opening?"盐闸桥头　·　早班":personal?"把两天的事写在一起":
                    i==0?"过桥结报":"工班下落";
                string destination=opening?"值守室":personal?"第三维修闸":i==0?"街上公示":"交工务与承包行";
                string body=opening?"门口的工人，牌点一遍，人再点一遍。\n原单他们带走，你怕回头查不着就抄一张。":
                    personal?"头天约好开闸接人，架子没支好，没开成。第二天，另一道命令撤了接应。\n请把这两道命令放在一块儿查。我没下去过。我不知道他们后来怎么样了。":
                    i==0?"四百人过桥，全到了。\n伤员进医棚，其他人进北棚。\n抱在怀里的孩子也点过了。":
                    "桥下十三人还没回来，接着查。\n第二天永久封闸的命令另查军务箱。\n见盐防—封七。";
                float pad=split?65:100;
                Label(r,"Heading"+i,heading,x+pad,183,w-2*pad-198,70,37,rubric,TextAlignmentOptions.Left,4);
                Label(r,"Office"+i,destination,x+w-pad-229,186,229,65,26,sepia,TextAlignmentOptions.Right);
                RuleAt(r,"TopRule"+i,x+pad,261,w-2*pad);
                Label(r,"Extract"+i,body,x+pad,273,w-2*pad,169,DeskSize,soot,TextAlignmentOptions.Left).lineSpacing=10;
                if(!split)DeskObject(r,"Prop",opening?"IT_CUP":"IT_REPORT_TESTIMONY",x+w-403,450,248,193);
                float sx=x+pad,sy=475,sw=split?625:853;
                Label(r,"Role"+i,opening?"接班":personal?"陈述人":"经手",sx,493,139,93,29,sepia,TextAlignmentOptions.Left,5);
                Action sign=null;
                var button=Btn(r,"Signature"+i,"",sx+131,sy,sw-131,144,()=>sign(),false,27,null,Finish.Index);
                var zone=(RectTransform)button.transform;
                float width=zone.sizeDelta.x;
                RuleAt(zone,"Line",16,120,width-32);
                var guide=Label(zone,"Guide","由此落笔",78,20,width-106,86,29,rubric,TextAlignmentOptions.Left,7);
                var startMark=Fill(zone,"StartLine",15,106,238,3,A(rubric,.67f));
                var pen=Sign(zone,"Pen",Mark.Quill,14,51,44,46,lapis);
                var script=Part<RegisterInk>(Box(r,"Hand"+i,sx+166,sy+9,opening?121:430,108));
                script.initial=opening;script.color=Hex("202332");script.raycastTarget=false;
                bool drawing=false;
                float progress=0;
                var drag=Part<DeskGesture>(button);
                drag.ready=()=>r && !InTransition && !drawing && !signed[slot];

                void Trace(float f)
                {
                    progress=Mathf.Clamp01(f);
                    guide.gameObject.SetActive(progress==0);
                    startMark.gameObject.SetActive(progress==0);
                    script.Trace(progress);
                    Place(pen.rectTransform,14+progress*(opening?120:423),47-7*Mathf.Sin(progress*11),44,46);
                }
                IEnumerator FinishWriting()
                {
                    drawing=true;
                    audioDesk.HandlePaper("sfx_paper",.24f);
                    float start=progress;
                    float duration=(opening?.43f:1.03f)*(1-start);
                    for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
                    {
                        if(!zone || !zone.gameObject.activeInHierarchy)yield break;
                        Trace(Mathf.Lerp(start,1,t/duration));
                        yield return null;
                    }
                    if(!zone || !zone.gameObject.activeInHierarchy)yield break;
                    Trace(1);
                    pen.gameObject.SetActive(false);
                    signed[slot]=true;
                    button.interactable=false;
                    finished++;
                    SetReady(done,finished==required,"还有一联待签");
                    DeskNote(note,!done.interactable?"还有一联没有签。":opening?"窗外有人叫你。":
                        personal?"名字留在陈述末尾。交卷前还可以放回桌上，重新决定。":"两联都已签过。可以分开递交了。");
                }
                void Write()
                {
                    if(!drawing&&!signed[slot])StartCoroutine(FinishWriting());
                }
                float anchor=0;
                sign=Write;
                drag.begin=e=>anchor=LocalX(e.pressPosition,e.pressEventCamera);
                float LocalX(Vector2 mouse,Camera cam)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(zone,mouse,cam,out var p);
                    return p.x;
                }
                drag.move=e=>{
                    float delta=DeskGesture.Local(zone,e).x-anchor;
                    Trace(Mathf.Max(progress,delta/(opening?127:389)));
                };
                drag.release=e=>{
                    if(progress>=.76f)Write();
                    else {Trace(0);DeskNote(note,"请从签名栏左侧往右拖，或直接点一下签名栏。",true);}
                };
                Label(r,"Caption"+i,opening?"第一日　早班":personal?"第三日　亲笔署名":"第三日　经手人签名",
                    sx,618,sw,59,25,sepia,TextAlignmentOptions.Left);
            }
        }

        void SealPacket(Action commit)
        {
            string holder=story.GetVar("custody");
            bool personal=story.GetVar("report_mode")=="testimony";
            var r=WorkSheet("交班封套","把印柄拖到封口。也可以点一下印柄，再点封口。",out var note);
            var done=Deliver(r,"交给下一班",commit);
            SetReady(done,false,"封口待盖印");
            WorkPaper(r,"Envelope",65,143,1034,584,"P2");
            Label(r,"Report",personal?"亲历陈述　·　附卷":"分卷结报　·　附卷",146,186,829,76,40,rubric,TextAlignmentOptions.Left,5);
            RuleAt(r,"DocketLine",148,270,861);
            Label(r,"Address",holder=="home"?"另留一份，家中保管。":holder=="family"?
                "另留一份，朵娜签收。":"随卷封存，外面不另留。",148,294,842,74,DeskSize,soot,TextAlignmentOptions.Left);
            Label(r,"Owner","经手人",149,433,214,63,29,sepia,TextAlignmentOptions.Left,7);
            var owner=Part<RegisterInk>(Box(r,"Signed",142,516,414,98));
            owner.color=Hex("202332");owner.raycastTarget=false;owner.Trace(1);
            RuleAt(r,"SignedLine",147,626,434);
            Print(r,"Tie","Headband",728,385,159,26,Color.white);
            Print(r,"TieEnd","Headband",728,610,159,26,Color.white);
            Action press=null,pickUp=null;
            var target=Btn(r,"Spot","",675,406,267,210,()=>press(),false,25,null,Finish.Index);
            var ring=Sign(target.transform,"Aim",Mark.Compass,49,19,169,169,A(rubric,.65f));
            var tag=Label(target.transform,"Place","封口",54,51,161,99,30,rubric);
            Label(r,"ToolLabel","值守室封印",1110,164,430,74,35,rubric,TextAlignmentOptions.Center,7);
            Sign(r,"OrnamentTool",Mark.Rule,1162,249,320,15,lapis);
            bool held=false,stamped=false,pressing=false;
            var pick=Btn(r,"Handle","",1147,294,360,323,()=>pickUp(),false,28,null,Finish.Index);
            var tip=Label(pick.transform,"Tool","取印",0,245,360,64,30,lapis);
            Sign(pick.transform,"Cast",Mark.Glow,69,173,222,72,A(ink,.45f));
            var print=Print(r,"Impression","Seal",706,410,201,201,Color.white,true);
            print.gameObject.SetActive(false);
            var block=Part<SealHandle>(Box(r,"Die",1254,307,146,214));
            block.raycastTarget=false;
            var grip=block.rectTransform;
            Vector2 rest=grip.anchoredPosition;
            Vector2 lifted=rest+Vector2.up*42;
            void Pick()
            {
                if(pressing||stamped)return;
                held=!held;
                grip.anchoredPosition=held?lifted:rest;
                tip.text=held?"放下":"取印";
                DeskNote(note,held?"印在手里了。点左边的封口落印。":"把印柄拖到封口，或先取印再落印。");
            }
            void Press()
            {
                if(stamped||pressing)return;
                if(!held){DeskNote(note,"先取右边的印柄，再把印落在这里。",true);return;}
                StartCoroutine(Impress());
            }
            IEnumerator Impress()
            {
                pressing=true;
                var start=grip.anchoredPosition;
                var dest=new Vector2(807,-415);
                for(float t=0;t<.25f;t+=Time.unscaledDeltaTime)
                {
                    if(!grip||!grip.gameObject.activeInHierarchy)yield break;
                    float q=Mathf.SmoothStep(0,1,t/.25f);
                    grip.anchoredPosition=Vector2.Lerp(start,dest,q)+Vector2.up*(71*Mathf.Sin(Mathf.PI*q));
                    yield return null;
                }
                if(!grip||!grip.gameObject.activeInHierarchy)yield break;
                print.gameObject.SetActive(true);
                ring.gameObject.SetActive(false);tag.gameObject.SetActive(false);
                audioDesk.HandlePaper("sfx_stamp",.78f);
                for(float t=0;t<.44f;t+=Time.unscaledDeltaTime)
                {
                    if(!grip||!grip.gameObject.activeInHierarchy)yield break;
                    float q=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.44f,t));
                    grip.anchoredPosition=Vector2.Lerp(dest,rest,q)+Vector2.up*(104*Mathf.Sin(Mathf.PI*q));
                    yield return null;
                }
                if(!grip||!grip.gameObject.activeInHierarchy)yield break;
                grip.anchoredPosition=rest;tip.text="已盖印";
                stamped=true;pressing=false;
                target.interactable=pick.interactable=false;
                SetReady(done,true,"");
                DeskNote(note,"封口已盖好。最后核对经手人的名字和副本去处。");
            }
            press=Press;pickUp=Pick;
            var drag=Part<DeskGesture>(pick);
            drag.ready=()=>r&&!InTransition&&!pressing&&!stamped;
            drag.begin=e=>{held=true;tip.text="落印";};
            drag.move=e=>grip.localPosition=DeskGesture.Local(r,e)+Vector2.up*85;
            drag.release=e=>{
                if(DeskGesture.Over((RectTransform)target.transform,e))Press();
                else {held=false;grip.anchoredPosition=rest;tip.text="取印";DeskNote(note,"没有对准封口。再试一次，或点击取印。",true);}
            };
        }
    }
}
