using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mark=Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        void CampaignConfirm(string title,string prompt,string[] buttons,Action yes,Action no)
        {
            var r=Modal(title,970,480,no);
            Label(r,"Text",prompt,75,144,820,119,29,soot);
            Btn(r,"Confirm",buttons[0],140,304,318,80,yes,true);
            Btn(r,"Cancel",buttons[1],512,304,318,80,no);
        }

        static bool IsCard(StoryNode page) =>
            page.speaker=="黑屏字幕" || page.origin=="CREDITS" || page.origin=="END_FRAME";

        void CampaignPage()
        {
            var p=story.Current;
            var token=story.Epoch;
            Place(speaker.rectTransform,218,738,730,77);
            Place((RectTransform)page.Find("SpeakerGem"),159,756,42,46);
            Place((RectTransform)page.Find("Dialogue/Horizon"),146,244,1628,1.5f);
            noteCount.text=UI.clue_title+"  "+story.State.records.Count;
            bool selecting=p.type=="choice", credits=p.origin=="CREDITS", frame=p.origin=="END_FRAME";
            // A document may be available on a dialogue page. Leave the scene clear for its raycast.
            bool onDesk = p.items?.Length > 0;
            Place(advanceTarget.rectTransform,0,onDesk?720:0,1920,onDesk?360:1080);
            bool cardPage=IsCard(p);
            indicator.color=cardPage?gilt:rubric;
            if(!cardPage && p.type!="ending")RoomClock(actions,"Time",p.stamp);
            if(cardPage)
            {
                Fill(actions,"Black",0,0,1920,1080,frame?A(ink,.64f):ink);
                if(!frame)Print(actions,"Impression","Hide",0,0,1920,1080,A(Color.white,.56f));
                if(credits)
                {
                    Print(actions,"Bridge","Bridge",757,55,406,135,Color.white,true);
                    Label(actions,"Roll",DisplayCredits,263,202,1394,574,30,bone);
                }
                else
                {
                    if(frame)Sign(actions,"Rule",Mark.Rule,664,221,592,22,gilt);
                    else Print(actions,"Bridge","Bridge",722,207,476,157,Color.white,true);
                    // The roll call, the missing workers and the ending name are three separate beats.
                    bool outcome=frame && (selecting || p.speaker=="系统");
                    var message=frame && p.id!="END_FRAME_L004"?story.Campaign.frame:p.text;
                    Label(actions,"Card",message,145,frame?271:394,1630,189,47,bone,frame?TextAlignmentOptions.Top:TextAlignmentOptions.Center);
                    if(outcome)Label(actions,"Outcome","《"+story.Campaign.endings.Single(e=>e.id==story.GetVar("ending_id")).title+"》",435,458,1050,83,41,gilt);
                    if(!selecting){line.gameObject.SetActive(false);count=0;letters=0;}
                }
                // Keep the navigation hints visible while leaving the middle of the desk clear.
                hint.transform.SetAsLastSibling();
                indicator.transform.SetAsLastSibling();
                page.Find("Pause").SetAsLastSibling();
                page.Find("Notes").SetAsLastSibling();
            }
            if(p.type=="ending")return;
            if(onDesk)
            {
                for(int i=0;i<p.items.Length;i++)RoomItem(p.items[i],i,p.items.Length,token);
                if(!story.GateMet)
                {
                    Print(actions,"Need","Livery",557,421,806,70,wax);
                    Sign(actions,"Seal",Mark.Lock,622,443,23,25,gilt);
                    Label(actions,"Required",UI.read_gate_prompt,661,426,649,59,26,bone);
                }
            }
            if(!selecting)return;
            speaker.text=credits?"制作人员名单":frame?"尾声":p.items?.Length>0?"值守桌":"值守记录";
            string tip=credits||frame?"":p.items?.Length>0?UI.inspect_prompt:"";
            if(p.origin=="A5_01")tip=UI.testimony_no_file;
            if(p.origin=="A4_03")speaker.text="经手记录";
            if(p.origin=="A2_02" && story.GateMet)tip=UI.not_interactive_gate;
            if(p.origin=="A5_04")
            {
                string where=story.GetVar("custody");
                tip=(story.GetVar("report_mode")=="official"?"分开交":"写在一起")+"　·　附卷清单　·　"+
                    (where=="family"?"家属保管":where=="home"?"家中保管":"随卷封存");
            }
            Label(actions,"Prompt",tip,579,742,1196,62,25,sepia,TextAlignmentOptions.Right);
            if(p.origin=="A2_03" || p.origin=="A5_03")
            {
                bool tally=p.origin=="A2_03";
                // The choices themselves live on the open ledger, not beneath the modal.
                Btn(actions,tally?"CountSlips":"Distribute",tally?"摊开四张单子，核对人和牌":"摊开封套，决定是否另留一份",538,836,844,88,
                    ()=>WorkAtDesk(tally?"tally":"file_copy",token),true,preferences.large?34:30,Mark.Book).interactable=story.GateMet;
                return;
            }
            int total=story.Options.Count;
            if(total>=3)
            {
                Place(speaker.rectTransform,218,738,730,60);
                Place((RectTransform)page.Find("SpeakerGem"),159,745,42,45);
                Place((RectTransform)actions.Find("Prompt"),579,736,1196,57);
                Place((RectTransform)page.Find("Dialogue/Horizon"),146,257,1628,1.5f);
            }
            float rowHeight=total==1?88:total==2?74:62;
            float top=total==1?836:total==2?805:789;
            for(int i=0;i<total;i++)
            {
                var option=story.Options[i];
                bool single=total==1;
                var button=Btn(actions,option.id,option.text,single?Mathf.Max(420,960-(option.text.Length*34+214)*.5f):164,top+i*rowHeight,
                    single?Mathf.Min(1080,option.text.Length*34+214):1592,rowHeight-2,()=>
                {
                    WorkAtDesk(option.id,token);
                },single&&story.GateMet,preferences.large?34:30,null,single?Finish.Action:Finish.Choice);
                var caption=button.transform.Find("Caption").GetComponent<TextMeshProUGUI>();
                if(!single)
                {
                    Label(button.transform,"Number",(i+1).ToString("00"),15,0,76,rowHeight-2,25,rubric);
                    Fill(button.transform,"Divider",98,13,1.5f,rowHeight-28,A(lapis,.58f));
                    Place(caption.rectTransform,126,0,1383,rowHeight-2);
                    caption.alignment=TextAlignmentOptions.Left;
                    Sign(button.transform,"Decision",story.GateMet?Mark.Entry:Mark.Lock,1527,rowHeight/2-11,25,22,
                        story.GateMet?rubric:sepia);
                    CourtButton.Bind(button);
                }
                button.interactable=story.GateMet;
                if(!story.GateMet)caption.color=sepia;
            }
        }

        void RefreshDesk()
        {
            ClearRows(actions);
            ClearRows(regions);
            CampaignPage();
            UpdateHint();
        }

        bool EditReader(Action<NarrativeManager> edit)
        {
            var trial=story.Fork();
            try
            {
                edit(trial);
                saves.Save(0,trial.State);
            }
            catch(InvalidOperationException){return false;}
            catch(Exception){Notice(UI.save_failure);return false;}
            autoplay=false;story=trial;dwell=0;
            return true;
        }

        // Record indices are append-only within a playthrough. A temporary bookmark is
        // deliberately separate from the persisted reader position and slot checksum.
        readonly Dictionary<int,int> nextUnread=new Dictionary<int,int>();
        void ReadAt(int index,bool archive,long token)
        {
            if(EditReader(t=>{
                t.OpenPaper(index,archive,token);
                if(t.Current.type!="ending" && !t.OpenEntry.read && nextUnread.TryGetValue(index,out int next) &&
                    next>0 && next<t.Leaves(t.OpenEntry).Length)t.Turn(next,t.Epoch);
            }))Reader();
        }

        void Reader()
        {
            var e=story.OpenEntry;
            int index=story.State.reader-1, leaf=story.State.leaf;
            var sheets=story.Leaves(e);
            long token=story.Epoch;
            bool archive=story.State.fromArchive;
            void Shut()
            {
                if(!EditReader(t=>t.ClosePaper(token)))
                {
                    if(story.Epoch==token && story.Reading)
                    {
                        // Never leave the player trapped in a reader on a full or inaccessible disk.
                        story.CancelReader(token); Close();
                        if(story.Current.type=="ending")Ending();else RefreshDesk();
                        Notice(UI.save_failure);
                    }
                    return;
                }
                if(story.Current.type!="ending" && !story.State.records[index].read && leaf+1<sheets.Length)
                    nextUnread[index]=Math.Max(leaf+1,nextUnread.TryGetValue(index,out int next)?next:0);
                else nextUnread.Remove(index);
                Close();
                if(story.Current.type!="ending")RefreshDesk();
                if(archive)Catalogue(Array.IndexOf(RecordOrder(),index)/8);
                else if(story.Current.type=="ending")Ending();
            }
            void Leaf(int k)
            {
                if(EditReader(t=>t.Turn(k,token))){audioDesk.Play("page");Reader();}
            }
            string version=story.IsPast(e)?"历史快照":e.result?"提交结果":e.item=="IT_FINAL_REPORT"?"送交件":"经手记录";
            DisplayDocument(e,sheets[leaf],leaf,sheets.Length,version,Shut,Leaf);
        }

        int[] RecordOrder()
        {
            var order=Enumerable.Range(0,story.State.records.Count).Reverse();
            if(story.Current.type!="ending")return order.ToArray();
            int report=story.Latest("IT_FINAL_REPORT"), list=story.Latest("IT_PACKET_LIST");
            return new[]{report,list}.Where(i=>i>=0).ToArray();
        }

        void Catalogue(int pageNo)
        {
            var records=story.State.records;
            var token=story.Epoch;
            var order=RecordOrder();
            int pages=Math.Max(1,(order.Length+7)/8);
            pageNo=Mathf.Clamp(pageNo,0,pages-1);
            bool end=story.Current.type=="ending";
            void Done(){if(end)Ending();else Close();}
            var r=Modal(UI.clue_title,1510,963,Done);
            Label(r,"Total","共   "+order.Length+"   件",934,37,426,61,26,sepia,TextAlignmentOptions.Right,4);
            if(records.Count==0)Label(r,"Empty","尚无经手记录",120,420,1270,85,34,soot);
            for(int i=0;i<8;i++)
            {
                int cursor=i+pageNo*8;
                if(cursor>=order.Length)break;
                int index=order[cursor];
                var entry=records[index];
                var b=Btn(r,"Record"+index,"",80,154+78*i,1350,69,()=>ReadAt(index,true,token),false,26,null,Finish.Index);
                string tag=story.IsPast(entry)?"历史":entry.result?"结果":entry.item=="IT_FINAL_REPORT"?"送交件":"经手";
                Sign(b.transform,"StateMark",entry.read?Mark.Tick:Mark.Leaf,21,23,23,24,entry.read?verdigris:rubric);
                Label(b.transform,"Category",tag,69,0,92,69,23,tag=="历史"?sepia:rubric,TextAlignmentOptions.Left,3);
                Fill(b.transform,"Division",166,18,1.4f,33,A(lapis,.43f));
                Label(b.transform,"Name",story.DocumentName(entry),203,0,540,69,28,entry.read?soot:lapis,TextAlignmentOptions.Left);
                Fill(b.transform,"Rule",18,68,1312,1.3f,A(lapis,.22f));
                Label(b.transform,"When",ShowTime(entry.stamp),753,0,427,69,23,sepia);
                string progress=entry.read?"已阅":nextUnread.TryGetValue(index,out int page)?$"读至{page}页":"未读";
                Label(b.transform,"Status",progress,1194,0,130,69,24,entry.read?verdigris:rubric);
            }
            Pager(r,pageNo,pages,792,Catalogue);
            Btn(r,"Done",end?UI.review_close:"返回值守",555,872,400,61,Done,false,24);
        }

        void CampaignEnding()
        {
            page.gameObject.SetActive(false);
            var r=Modal(UI.end_title,1200,780,ReturnToCover);
            Print(r,"Signet","Seal",517,132,166,164,Color.white,true);
            var path=story.Campaign.endings.Single(e=>e.id==story.Current.value);
            Label(r,"Name","《"+path.title+"》",140,300,920,83,54,rubric);
            Sign(r,"Bottom",Mark.Rule,331,559,538,23,lapis);
            Label(r,"Result",story.Campaign.frame,95,399,1010,120,32,soot);
            // Progress belongs to the title menu. Keep the ending free of scores.
            Btn(r,"Home",UI.end_buttons[0],150,630,420,83,ReturnToCover,true);
            Btn(r,"Review",UI.end_buttons[1],630,630,420,83,()=>Catalogue(0));
        }

        void ReturnDesk()
        {
            if(story.Reading)Reader();
            else if(story.Current.type=="ending")Ending();
            else Close();
        }

        void CampaignPause()
        {
            var items=UI.pause;
            var r=Modal(labels.pause,1076,818,ReturnDesk);
            Label(r,"Moment",ShowTime(story.Current.stamp),365,34,586,64,24,sepia,TextAlignmentOptions.Right,3);
            Sign(r,"Halo",Mark.Glow,33,137,426,612,A(Hex("985F2A"),.18f));
            Sign(r,"KeyRule",Mark.Rule,125,719,272,17,rubric);
            Print(r,"Key","Key",73,169,350,544,Color.white,true).rectTransform.localRotation=Quaternion.Euler(0,0,-11);
            Fill(r,"Fold",460,182,1.5f,535,A(lapis,.38f));
            Btn(r,"Resume",items[0],517,165,466,78,ReturnDesk,true,31);
            Btn(r,"Save",items[1],517,264,466,78,()=>Slots(true));
            Btn(r,"Load",items[2],517,357,466,78,()=>Slots(false));
            Btn(r,"Settings",items[3],517,450,466,78,Settings);
            Btn(r,"Home",items[4],517,543,466,78,ReturnTitle);
            Btn(r,"Quit",labels.quit,517,636,466,78,()=>Confirm(labels.quit,"确定退出游戏吗？",Quit,CampaignPause));
        }
        void ReturnTitle()
        {
            var r=Modal(UI.pause[4],1050,493,CampaignPause);
            Label(r,"Prompt",UI.exit_confirmation,100,171,850,82,31,soot);
            Btn(r,"Store",UI.exit_buttons[0],63,315,290,83,()=>
            {
                try{saves.Save(0,story.State);}
                catch(Exception){Notice(UI.save_failure);return;}
                ReturnToCover();
            },true);
            Btn(r,"Leave",UI.exit_buttons[1],380,315,290,83,ReturnToCover);
            Btn(r,"Return",UI.exit_buttons[2],697,315,290,83,ReturnDesk);
        }
    }
}
