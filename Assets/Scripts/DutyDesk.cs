using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark=Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        // Work in an uncommitted sheet. Nothing on the desk can mutate a record, switch an
        // ending, or write a half-complete choice. Run owns the existing atomic autosave.
        bool DeskReady(long epoch) => Official && story.Epoch==epoch && story.GateMet &&
            story.Current.type=="choice" && !story.Reading && !InTransition;

        void WorkAtDesk(string id,long epoch)
        {
            if(!DeskReady(epoch) || overlay.gameObject.activeSelf)return;
            void Commit(string choice)
            {
                if(DeskReady(epoch))Run(()=>story.ChooseId(choice,epoch));
            }
            Action confirm=()=>Commit(id);
            switch(id)
            {
                case "open_shift": SignReport(true,false,confirm);break;
                case "tally": CountSlips(Commit);break;
                case "compare_orders": CompareOrders(confirm);break;
                case "official_report": case "testimony_report": SignReport(false,id=="testimony_report",confirm);break;
                case "assemble": SortAttachments(confirm);break;
                case "file_copy": FileCopies(Commit);break;
                case "seal_merit": case "seal_copy": case "seal_testimony": SealPacket(confirm);break;
                default: confirm();return;
            }
            audioDesk.HandlePaper("sfx_paper",.35f);
        }

        const int DeskWidth=1640;
        float DeskSize=>preferences.large?34:29;
        RectTransform WorkSheet(string title,string instruction,out TextMeshProUGUI note)
        {
            var r=Modal(title,DeskWidth,946,Close);
            Place((RectTransform)r.Find("Title"),149,29,926,75);
            Label(r,"Date",ShowTime(story.Current.stamp),1074,37,385,64,28,sepia,TextAlignmentOptions.Right);
            Fill(r,"FooterRule",91,748,1458,1.5f,A(lapis,.54f));
            Sign(r,"Nib",Mark.Quill,114,774,30,30,rubric);
            note=Label(r,"Tip",instruction,160,751,1385,70,preferences.large?31:27,sepia,TextAlignmentOptions.Left);
            Btn(r,"Back","放回桌上",90,827,272,73,Close,false,28,Mark.Back);
            return r;
        }

        Button Deliver(Transform r,string label,Action commit)
        {
            var b=Btn(r,"Submit",label,1085,827,455,73,commit,true,30);
            var pending=Box(b.transform,"Pending",0,0,455,73);
            Sign(pending,"Lock",Mark.Lock,67,21,27,30,sepia);
            Label(pending,"Why","",103,1,306,70,27,soot);
            SetReady(b,false,"待核对");
            return b;
        }
        static void SetReady(Button b,bool ready,string reason)
        {
            b.interactable=ready;
            var root=b.transform;
            var pending=root.Find("Pending");
            pending.Find("Why").GetComponent<TMP_Text>().text=reason;
            pending.gameObject.SetActive(!ready);
            root.Find("Caption").gameObject.SetActive(ready);
            var band=root.Find("Pigment").GetComponent<RawImage>();
            band.color=ready?wax:sepia;
            // CourtButton caches its last hover state. A keyboard completion can enable the
            // button without a pointer event, so restore the ribbon's opacity immediately.
            band.canvasRenderer.SetAlpha(ready?1f:.105f);
            var edge=root.Find("Edge").GetComponent<Filigree>();
            edge.color=ready?gilt:sepia;
            edge.highlight=ready;
            edge.Refresh();
        }
        static void DeskNote(TMP_Text note,string text,bool warn=false)
        {
            note.text=text;
            note.color=warn?rubric:verdigris;
        }

        // This sheet is only a receipt animation. The draft has already changed and remains
        // reversible. Do not block fast input or write any of the animation to a save.
        IEnumerator StowLeaf(RectTransform r,RectTransform origin,RectTransform dest,string art)
        {
            var leaf=Box(r,"Flight"+(++flightSerial),0,0,176,112);
            Sign(leaf,"Shadow",Mark.Glow,-5,49,188,84,A(ink,.23f));
            DeskObject(leaf,"Slip",art,2,2,172,107);
            var group=Part<CanvasGroup>(leaf);
            group.blocksRaycasts=false;
            Vector2 a=r.InverseTransformPoint(origin.position),b=r.InverseTransformPoint(dest.position);
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.25f)
            {
                if(!leaf || !leaf.gameObject.activeInHierarchy)yield break;
                float q=Mathf.SmoothStep(0,1,t);
                leaf.localPosition=Vector2.Lerp(a,b,q)+Vector2.up*(44*Mathf.Sin(t*Mathf.PI));
                leaf.localScale=Vector3.one*Mathf.Lerp(.82f,.47f,q);
                leaf.localEulerAngles=new Vector3(0,0,Mathf.Lerp(8,-7,q));
                group.alpha=1-Mathf.InverseLerp(.70f,1,t);
                yield return null;
            }
            if(leaf)Destroy(leaf.gameObject);
        }
        int flightSerial;
        static void WorkPaper(Transform r,string id,float x,float y,float w,float h,string stock="P1")
        {
            Fill(r,id+"Shadow",x+16,y+19,w-28,h-28,A(ink,.22f));
            Fill(r,id+"Base",x+15,y+17,w-31,h-32,Hex("D8CBB4"));
            Plate(r,id,RoomArt.Document(stock),x,y,w,h,false).material=LetterStock;
        }
        RawImage DeskObject(Transform r,string id,string item,float x,float y,float w,float h)
        {
            return Plate(r,id,RoomArt.Lookup(story.ObjectFor(item).image,item),x,y,w,h);
        }
        static void RuleAt(Transform r,string id,float x,float y,float w)
        {
            Fill(r,id,x,y,w,1.4f,A(sepia,.41f));
        }
        void CountSlips(Action<string> submit)
        {
            var r=WorkSheet("过桥点验簿","点一张单子，把这一队的人数和木牌记到账上。再点一次可以撤回。",out var note);
            WorkPaper(r,"Ledger",65,138,965,595,"P3");
            Label(r,"Batch","桥头送来的四张单子",140,177,708,57,35,rubric,TextAlignmentOptions.Left,5);
            string[] titles={"队次","到的人","收回的牌","核对"};
            for(int i=0;i<4;i++)Label(r,"Column"+i,titles[i],120+i*215,249,208,54,26,sepia);
            RuleAt(r,"Line",126,302,845);
            // These are the fields on D05. The fourth slip deliberately has a different token count.
            int[] people={106,94,128,72}, tags={106,94,128,71};
            string[] names={"第一队","第二队","第三队","第四队"};
            bool[] tick=new bool[4];
            var marks=new TMP_Text[4];
            var cues=new Image[4];
            DeskObject(r,"Tags","IT_TAGS",1092,142,360,166);
            Label(r,"SumTitle","值守室点收",1050,309,465,54,33,rubric,TextAlignmentOptions.Center,7);
            Sign(r,"Band",Mark.Rule,1090,369,397,16,lapis);
            var heads=Label(r,"People","",1034,389,505,65,39,soot);
            var wood=Label(r,"Wood","",1034,452,505,65,39,soot);
            var child=Label(r,"MarginNote","",1056,534,467,151,DeskSize,sepia);
            var choices=new Button[2];
            for(int i=0;i<2;i++)
            {
                string id=i==0?"count_399":"count_400";
                var option=story.Options.Single(o=>o.id==id);
                choices[i]=Btn(r,id,option.text,399+574*i,827,569,73,()=>submit(id),false,preferences.large?30:27);
            }
            void Refresh()
            {
                int n=0,t=0,k=0;
                for(int i=0;i<4;i++)
                {
                    if(tick[i]){n+=people[i];t+=tags[i];k++;}
                    marks[i].text=tick[i]?"已核":"点收";
                    marks[i].color=tick[i]?verdigris:rubric;
                    cues[i].color=A(verdigris,tick[i]?.105f:0);
                }
                heads.text="到场　"+n+" 人";wood.text="收回　"+t+" 牌";
                child.text=tick[3]?"孩子裹在父亲的外衣里。\n两个人，只领了一张牌。":"已核对　"+k+" / 4";
                foreach(var b in choices)b.gameObject.SetActive(k==4);
                if(k==4)DeskNote(note,"四队都核过了。过桥人数这一栏，你填多少？");
                else if(k>0)DeskNote(note,"还有 "+(4-k)+" 队没点。再点一次已核的单子，可以撤回。");
                else DeskNote(note,"点选各队的单子，分别累计人数和木牌。再点一次可以撤回。");
            }
            for(int i=0;i<4;i++)
            {
                int slot=i;
                var row=Btn(r,"Slip"+i,"",120,308+i*90,850,88,()=>{
                    tick[slot]=!tick[slot];audioDesk.HandlePaper("sfx_wood_tags",.34f);Refresh();
                },false,26,null,Finish.Index).transform;
                cues[i]=Fill(row,"Wash",4,4,842,80,Color.clear);
                Label(row,"Team",names[i],0,0,208,88,DeskSize,soot);
                Label(row,"Arrived",people[i].ToString(),215,0,208,88,33,soot);
                Label(row,"Returned",tags[i].ToString(),430,0,208,88,33,soot);
                marks[i]=Label(row,"Mark","",645,0,208,88,28,rubric);
            }
            Refresh();
        }

        void CompareOrders(Action commit)
        {
            var r=WorkSheet("两道命令","左边找约好接人的钟点，右边找封闸令要求执行的钟点。各点一处。",out var note);
            var done=Deliver(r,"把两个钟点记在一起",commit);
            SetReady(done,false,"待核对两个钟点");
            bool[] set={false,false};
            string[][] hours={new[]{"11:40","15:40","17:40"},new[]{"08:20","08:45","09:10"}};
            string[][] lines={new[]{"临时关闸，桥上过人","原定开闸，接人回来","气、水、灯试到这里"},
                new[]{"指挥点签发命令","值守室收到命令","永久封闸，撤回接应"}};
            string[][] hints={new[]{"这是关闸的时刻。找当时说好几点再开。","","这是气、水、灯试过的时限。约好接人还要早两个钟头。"},
                new[]{"这是签发命令的时刻。还要找它规定几点执行。","这是你收到军令的时刻，离执行还有二十五分钟。",""}};
            for(int i=0;i<2;i++)
            {
                int side=i;
                float x=59+767*i;
                WorkPaper(r,"Order"+i,x,134,757,598);
                string seal=i==0?"D06":"D20";
                string stamp=RoomArt.SealFor(seal);
                Label(r,"OrderHead"+i,i==0?"第一日　临时关闸令":"第二日　永久封闸令",x+59,175,490,62,35,rubric,TextAlignmentOptions.Left);
                Label(r,"Number"+i,i==0?"盐三—临一　·　瓦恩":"盐防—封七　·　奥伦执行",x+60,237,494,52,26,sepia,TextAlignmentOptions.Left);
                Plate(r,"Seal"+i,RoomArt.Document(stamp),x+557,177,126,126).material=PrintedStock("Stamp");
                var summary=Label(r,"Picked"+i,i==0?"约定接人　　— —":"要求执行　　— —",x+60,605,631,68,31,lapis);
                var wash=new Image[3];
                var flags=new Filigree[3];
                for(int j=0;j<3;j++)
                {
                    int index=j;
                    var b=Btn(r,"Hour"+side+j,"",x+55,316+91*j,645,87,()=>{
                        bool right=index==(side==0?1:2);
                        set[side]=right;
                        for(int k=0;k<3;k++)
                        {
                            wash[k].color= k==index?A(right?verdigris:rubric,.115f):Color.clear;
                            flags[k].gameObject.SetActive(k==index);
                            flags[k].kind=right?Mark.Tick:Mark.Back;
                            flags[k].color=right?verdigris:rubric;
                            flags[k].Refresh();
                        }
                        audioDesk.HandlePaper("sfx_paper",.32f);
                        summary.text=(side==0?"约定接人　　":"要求执行　　")+(right?hours[side][index]:"— —");
                        SetReady(done,set[0]&&set[1],!set[0]&&!set[1]?"待核对两个钟点":!set[0]?"待核对约定时间":"待核对执行时间");
                        DeskNote(note,!right?hints[side][index]:done.interactable?
                            "昨日约好 15:40 开闸。今日 09:10 将永久封闸。":"再核对另一道令上的钟点。",!right);
                    },false,28,null,Finish.Index).transform;
                    wash[j]=Fill(b,"Wash",3,2,639,81,Color.clear);
                    Label(b,"Time",hours[side][j],8,0,135,87,34,lapis);
                    Label(b,"Clause",lines[side][j],160,0,421,87,DeskSize,soot,TextAlignmentOptions.Left);
                    flags[j]=Sign(b,"Mark",Mark.Tick,585,25,36,35,verdigris);
                    flags[j].gameObject.SetActive(false);
                }
            }
        }
    }
}
