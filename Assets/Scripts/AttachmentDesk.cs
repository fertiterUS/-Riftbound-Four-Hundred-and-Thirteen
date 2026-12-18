using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark=Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    // D28 is the authorised snapshot of the packet, not a pool of all papers ever seen.
    // A day-two record or a permission to see a letter does not give Evan the original.
    internal readonly struct Docket
    {
        public readonly string name,art,detail;
        public readonly int bin;
        Docket(string name,string art,string detail,int bin)
        {
            this.name=name;this.art=art;this.detail=detail;this.bin=bin;
        }
        internal static List<Docket> From(Entry entry,Paper paper)
        {
            var leaves=new List<Docket>(7);
            var included=new HashSet<string>(entry.selected);
            string Text(int i)=>paper.blocks.Single(b=>b.id=="D28_"+i).text;
            void Pair(int present,int missing,string title,string art)
            {
                bool keep=included.Contains("D28_"+present);
                leaves.Add(new Docket(title,art,Text(keep?present:missing),keep?0:1));
            }
            Pair(2,3,"十三人名单","IT_ROSTER");
            Pair(4,5,"临时令抄件","IT_TEMP_ORDER");
            Pair(6,7,"军令与封闸回单抄件","IT_PERM_ORDER");
            Pair(8,9,"指挥点签收回条","IT_PETITION_REPLY");
            Pair(10,11,"诺尔签名的递送记录","IT_WITNESS");
            if(included.Contains("D28_12"))
                leaves.Add(new Docket("预支工钱记录","IT_PAY_RECEIPT",Text(12),0));
            // Only the title is handled. No private contents, no transfer of custody.
            leaves.Add(new Docket("莱斯的家信","IT_LETTER_SEALED",Text(13),2));
            return leaves;
        }
    }

    public sealed partial class GatekeeperGame
    {
        void FileCopies(Action<string> commit)
        {
            var r=WorkSheet("副本去处","将左边的纸拖到一处，或直接点选去处。确认前可以改主意。",out var note);
            // Only authorised recipients reach this surface. Never turn an available copy into
            // an original, and never imply that keeping a copy changes who receives the report.
            var options=story.Options.ToArray();
            bool personal=story.GetVar("report_mode")=="testimony";
            string destination=null;
            var done=Deliver(r,"照此登记",()=>commit(destination));
            SetReady(done,false,"待选去处");
            WorkPaper(r,"Backing",59,136,604,594,"P2");
            Label(r,"Kind",personal?"亲历陈述已署名":"两联分开递交",103,179,522,65,35,rubric);
            RuleAt(r,"Line",134,260,454);
            var held=Btn(r,"Extract","",138,293,455,265,()=>{
                DeskNote(note,"把摘录拖到右边，或直接点选去处。");
            },false,25,null,Finish.Index);
            DeskObject(held.transform,"Sheets","IT_BASE_EXTRACT",30,20,395,207);
            Label(r,"Hint","经手摘录",108,570,514,71,32,lapis,TextAlignmentOptions.Center,6);
            var zones=new RectTransform[options.Length];
            var washes=new Image[options.Length];
            var checks=new Filigree[options.Length];
            var names=new string[options.Length];
            void Pick(int which,bool dragged=false)
            {
                destination=options[which].id;
                for(int i=0;i<options.Length;i++){
                    washes[i].color=A(lapis,which==i?.15f:.044f);
                    checks[i].gameObject.SetActive(which==i);
                }
                audioDesk.HandlePaper("sfx_envelope",.44f);
                if(!dragged)StartCoroutine(StowLeaf(r,(RectTransform)held.transform,
                    (RectTransform)zones[which].Find("Packet"),"IT_BASE_EXTRACT"));
                DeskNote(note,destination.StartsWith("archive_",StringComparison.Ordinal)?"随卷交回，外面不留另一份。":"报告照交。另留一份，"+names[which]+"。");
                SetReady(done,true,"");
            }
            for(int i=0;i<options.Length;i++)
            {
                int index=i;
                string id=options[i].id;
                bool archive=id.StartsWith("archive_",StringComparison.Ordinal),home=id.StartsWith("home_",StringComparison.Ordinal);
                string art=archive?"IT_PACKET_LIST":home?"IT_HOME_LUNCH":"IT_CUSTODY_NOTE";
                names[i]=archive?"随卷交回":home?"带回家保管":"交给朵娜";
                float y=157+(3-options.Length)*95+i*190;
                var b=Btn(r,id,"",692,y,860,166,()=>Pick(index),false,27,null,Finish.Index);
                var t=zones[i]=(RectTransform)b.transform;
                washes[i]=Fill(t,"Paper",4,4,852,157,A(lapis,.044f));
                DeskObject(t,"Packet",art,9,21,145,127);
                Label(t,"Where",names[i],170,13,555,60,32,lapis,TextAlignmentOptions.Left,4);
                Label(t,"Action",options[i].text,170,69,668,86,DeskSize,soot,TextAlignmentOptions.Left);
                checks[i]=Sign(t,"Chosen",Mark.Tick,781,25,40,39,verdigris);
                checks[i].gameObject.SetActive(false);
            }
            var bundle=(RectTransform)held.transform.Find("Sheets");
            var rest=bundle.anchoredPosition;
            var drag=Part<DeskGesture>(held);
            drag.ready=()=>r&&!InTransition;
            drag.begin=e=>held.transform.SetAsLastSibling();
            drag.move=e=>bundle.localPosition=DeskGesture.Local((RectTransform)held.transform,e);
            drag.release=e=>{
                bundle.anchoredPosition=rest;
                int target=Array.FindIndex(zones,z=>DeskGesture.Over(z,e));
                if(target>=0)Pick(target,true);
                else DeskNote(note,"去处没变。拖到右边一行，或直接点选。",true);
            };
        }

        // Historical sheets stay separate from the current reader and its autosave.
        // Looking back never creates a copy, changes a read flag or opens a family letter.
        void ReviewAttachment(int index,int other,string filing,Action resume,int page=0)
        {
            if(index<0 || InTransition)return;
            var entry=story.State.records[index];
            var leaves=story.Leaves(entry);
            void Turn(int next)
            {
                audioDesk.HandlePaper("page");
                ReviewAttachment(index,other,filing,resume,next);
            }
            Action swap=null;
            if(other>=0)swap=()=>ReviewAttachment(other,index,filing,resume);
            DisplayDocument(entry,leaves[page],page,leaves.Length,"经手回看",resume,Turn,filing,swap);
        }

        void SortAttachments(Action commit,Stack<int> previous=null,int selected=0)
        {
            var packet=story.State.records[story.Latest("IT_PACKET_LIST")];
            var docket=Docket.From(packet,story.Campaign.papers.Single(p=>p.id=="D28"));
            var r=WorkSheet("整理附卷","拖动左边的条目，或先选一项，再点右边的去处。",out var note);
            var done=Deliver(r,"核完清单，合起附卷",commit);
            Button undo=null,source=null;
            var count=Label(r,"Total","",740,830,314,65,27,lapis);
            WorkPaper(r,"Sheet",60,133,930,602,"P3");
            string[] where={"附卷","注缺","另存"};
            string[] titles={"装入附卷","注明缺件","私信另存"};
            string[] desc={"只收手上留存的材料","把缺的凭据列清楚","信不入公文"};
            string[] art={"IT_PACKET_LIST","IT_BASE_EXTRACT","IT_LETTER_SEALED"};
            int active=selected;
            int[] sorted=Enumerable.Repeat(-1,docket.Count).ToArray();
            var drops=new RectTransform[3];
            var totals=new TMP_Text[3];
            var history=previous??new Stack<int>();
            foreach(int i in history)sorted[i]=docket[i].bin;
            var states=new TMP_Text[docket.Count];
            var washes=new Image[docket.Count];
            var rows=new Button[docket.Count];
            var tips=new string[]{"这张留在手上，应该装入附卷。","手上没有这份签字或抄件，注明缺件就好。","这封信有自己的收信人，不能放进公文。"};
            // The thumbnail follows the pointer. Only dropping onto a valid target changes the draft.
            var ghost=Box(r,"Held",0,0,370,106);
            Fill(ghost,"Shadow",4,6,370,106,A(ink,.34f));
            PlainPaper(ghost,"Paper",0,0,370,106);
            var ghostLabel=Label(ghost,"Item","",8,4,353,96,28,soot);
            ghost.gameObject.SetActive(false);
            int SourceIndex()=>active<0 || docket[active].bin==2 ? -1 : story.Latest(docket[active].art);
            void LookBack()
            {
                int index=SourceIndex();
                if(index<0 || InTransition)return;
                var row=docket[active];
                int other=row.art=="IT_PERM_ORDER"?story.Latest("IT_EXEC_ACK"):-1;
                audioDesk.HandlePaper("page");
                ReviewAttachment(index,other,row.bin==0?"本局已留存":"本局缺件，仅供核对",
                    ()=>SortAttachments(commit,history,active));
            }
            void Refresh()
            {
                bool complete=history.Count==docket.Count;
                source.gameObject.SetActive(SourceIndex()>=0);
                undo.interactable=history.Count>0;
                SetReady(done,complete,"待核 "+(docket.Count-history.Count)+" 件");
                count.text="已核　"+history.Count+" / "+docket.Count;
                for(int i=0;i<docket.Count;i++)
                {
                    states[i].text=sorted[i]>=0?where[sorted[i]]:i==active?"手中":"待核";
                    states[i].color=sorted[i]>=0?verdigris:i==active?rubric:sepia;
                    washes[i].color=sorted[i]>=0?A(verdigris,.08f):i==active?A(rubric,.17f):Color.clear;
                    rows[i].transform.Find("Here").gameObject.SetActive(i==active);
                    rows[i].interactable=sorted[i]<0;
                }
                for(int i=0;i<3;i++)
                {
                    totals[i].text=sorted.Count(n=>n==i)+" 件";
                    drops[i].GetComponent<Button>().interactable=!complete;
                }
                DeskNote(note,complete?"清单核完了。私信按约定保管，没有夹进公文。":
                    "第 "+(active+1)+" 项　　"+docket[active].detail.Replace("有　","已留存　").Replace("缺　","未留存　"));
            }
            void Select(int i)
            {
                if(sorted[i]>=0)return;
                active=i;Refresh();
            }
            void Put(int bin,bool dragged=false)
            {
                if(active<0 || sorted[active]>=0)return;
                if(bin!=docket[active].bin)
                {
                    DeskNote(note,docket[active].name+"　·　"+tips[docket[active].bin],true);
                    return;
                }
                sorted[active]=bin;history.Push(active);
                if(!dragged)StartCoroutine(StowLeaf(r,(RectTransform)rows[active].transform.Find("Object"),
                    (RectTransform)drops[bin].Find("Item"),docket[active].art));
                audioDesk.HandlePaper(bin==0?"sfx_envelope":"sfx_paper",.44f);
                active=Array.IndexOf(sorted,-1);
                Refresh();
                if(active<0)DropFocus();
            }
            void Undo()
            {
                if(history.Count==0)return;
                active=history.Pop();sorted[active]=-1;
                audioDesk.HandlePaper("page");Refresh();
            }

            Label(r,"Index","经手清单",122,164,230,55,33,rubric,TextAlignmentOptions.Left,6);
            Label(r,"How","拖到右边或点选去处",341,166,298,51,25,sepia,TextAlignmentOptions.Left);
            source=Btn(r,"Source","回看经手记录",633,157,280,65,LookBack,false,25,Mark.Book);
            RuleAt(r,"ListRule",118,221,800);
            for(int i=0;i<3;i++)
            {
                int bin=i;
                float y=157+i*190;
                var b=Btn(r,"Bin"+i,"",1010,y,550,166,()=>Put(bin),false,29,null,Finish.Index);
                var z=drops[i]=(RectTransform)b.transform;
                Fill(z,"Field",4,5,542,152,A(i==2?rubric:lapis,.06f));
                Sign(z,"Corner",Mark.Entry,500,96,26,28,i==2?rubric:lapis);
                DeskObject(z,"Item",art[i],10,16,156,136);
                Label(z,"Kind",titles[i],184,19,242,65,DeskSize,i==2?rubric:lapis,TextAlignmentOptions.Left,5);
                Label(z,"Note",desc[i],184,83,310,55,25,sepia,TextAlignmentOptions.Left);
                totals[i]=Label(z,"Count","",416,24,123,57,27,verdigris);
            }
            float step=462f/docket.Count;
            for(int i=0;i<docket.Count;i++)
            {
                int k=i;
                var b=rows[i]=Btn(r,"File"+i,"",116,228+i*step,810,step-1,()=>Select(k),false,26,null,Finish.Index);
                var line=b.transform;
                washes[i]=Fill(line,"Wash",2,2,803,step-5,Color.clear);
                Fill(line,"Here",2,2,7,step-5,rubric);
                Label(line,"Index",(i+1).ToString("00"),7,0,82,step,23,sepia);
                DeskObject(line,"Object",docket[i].art,98,4,100,step-8);
                Label(line,"Paper",docket[i].name,218,0,465,step,DeskSize,soot,TextAlignmentOptions.Left);
                states[i]=Label(line,"Status","",686,0,114,step,27,lapis);
                var drag=Part<DeskGesture>(b);
                drag.ready=()=>!InTransition && sorted[k]<0 && r;
                drag.begin=e=>{
                    Select(k);ghostLabel.text=docket[k].name;
                    ghost.SetAsLastSibling();ghost.gameObject.SetActive(true);
                };
                drag.move=e=>ghost.localPosition=DeskGesture.Local(r,e)+Vector2.up*42;
                drag.release=e=>{
                    ghost.gameObject.SetActive(false);
                    Select(k);
                    int target=Array.FindIndex(drops,z=>DeskGesture.Over(z,e));
                    if(target>=0)Put(target,true);
                    else DeskNote(note,"还没放下。把条目拖到右边，或直接点它的去处。",true);
                };
            }
            undo=Btn(r,"Undo","撤回上一步",434,827,302,73,Undo,false,27);
            Refresh();
        }
    }
}
