using System;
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
            Label(r,"Text",prompt,75,144,820,119,29,ivory);
            Btn(r,"Confirm",buttons[0],140,304,318,80,yes,true);
            Btn(r,"Cancel",buttons[1],512,304,318,80,no);
        }

        void CampaignPage()
        {
            var p=story.Current;
            var token=story.Epoch;
            noteCount.text=UI.clue_title+"  "+story.State.records.Count;
            bool selecting=p.type=="choice", credits=p.origin=="CREDITS", frame=p.origin=="END_FRAME";
            bool cardPage=p.speaker=="黑屏字幕"||credits||frame;
            if(!cardPage && p.type!="ending")
            {
                Fill(actions,"TimeGround",145,46,715,65,A(ink,.85f));
                Label(actions,"Time",p.stamp,168,46,672,65,27,gold,TextAlignmentOptions.Left,4);
            }
            if(cardPage)
            {
                Fill(actions,"Black",0,0,1920,720,credits||p.speaker=="黑屏字幕"?Color.black:A(ink,.67f));
                if(credits)
                {
                    Label(actions,"Roll",story.Campaign.credits,224,26,1472,661,32,Color.white);
                }
                else
                {
                    Sign(actions,"Rule",Mark.Rule,590,186,740,20,brass);
                    Label(actions,"Card",frame?story.Campaign.frame:p.text,145,235,1630,189,47,ivory);
                    if(frame)Label(actions,"Outcome",selecting?story.State.history.Last().text:p.text,435,483,1050,83,41,gold);
                    if(!selecting){line.gameObject.SetActive(false);count=0;letters=0;}
                }
                // Keep pause and records above the opaque card.
                page.Find("Pause").SetAsLastSibling();
                page.Find("Notes").SetAsLastSibling();
            }
            if(p.type=="ending")return;
            if(p.items!=null && p.items.Length>0)
            {
                var keys=p.items;
                int num=keys.Length;
                float w=Mathf.Min(367,1660f/num-18);
                float start=960-(w*num+18*(num-1))/2;
                for(int i=0;i<num;i++)
                {
                    string key=keys[i];int index=story.Latest(key);
                    var entry=story.State.records[index];
                    var t=story.ObjectFor(key);
                    bool mandatory=p.required!=null && p.required.Contains(entry.paper);
                    var x=start+i*(w+18);
                    var b=Btn(actions,key,"",x,553,w,125,()=>ReadAt(index,false,token),mandatory&&!entry.read);
                    ArtBox(b.transform,"Seal",12,28,94,65,t.image);
                    Label(b.transform,"Name",t.name,105,15,w-115,56,25,ivory,TextAlignmentOptions.Left);
                    string mark=entry.read?"已阅":mandatory?"必读":"查阅";
                    if(key=="IT_FINAL_REPORT")mark=story.GetVar("report_mode")=="official"?"救援结报":"亲历陈述";
                    Label(b.transform,"State",mark,106,69,w-121,41,23,mandatory&&!entry.read?gold:dim,TextAlignmentOptions.Left);
                }
                if(!story.GateMet)
                {
                    Fill(actions,"Need",516,477,888,57,A(ink,.92f));
                    Label(actions,"Required",UI.read_gate_prompt,529,477,862,57,26,gold);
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
                tip=(story.GetVar("report_mode")=="official"?"救援结报":"亲历陈述")+"　·　附卷清单　·　"+
                    (where=="family"?"家属保管":where=="home"?"家中保管":"随卷封存");
            }
            Label(actions,"Prompt",tip,520,753,1250,65,25,dim,TextAlignmentOptions.Right);
            int total=story.Options.Count;
            float width=Mathf.Min(793,(1620-22*(total-1))/total);
            for(int i=0;i<total;i++)
            {
                var option=story.Options[i];
                float left=960-(width*total+22*(total-1))/2;
                var button=Btn(actions,option.id,option.text,left+i*(width+22),833,width,115,()=>
                {
                    if(story.Epoch==token && story.GateMet && !story.Reading)Run(()=>story.ChooseId(option.id,token));
                },true,29);
                button.interactable=story.GateMet;
                if(!story.GateMet)button.transform.Find("Caption").GetComponent<TextMeshProUGUI>().color=A(dim,.65f);
            }
        }

        void RefreshDesk()
        {
            ClearRows(actions);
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

        void ReadAt(int index,bool archive,long token)
        {
            if(EditReader(t=>t.OpenPaper(index,archive,token)))Reader();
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
                Close();
                if(story.Current.type!="ending")RefreshDesk();
                if(archive)Catalogue(Array.IndexOf(RecordOrder(),index)/8);
                else if(story.Current.type=="ending")Ending();
            }
            void Leaf(int k)
            {
                if(EditReader(t=>t.Turn(k,token))){audioDesk.Play("page");Reader();}
            }
            var r=Modal(story.DocumentName(e),1510,980,Shut);
            string version=story.IsPast(e)?"历史快照":e.result?"提交结果":e.item=="IT_FINAL_REPORT"?"送交件":"经手记录";
            if(e.paper=="D06"||e.paper=="D20")
            {
                var stamp=e.paper=="D06"?"桥务":"河防";
                Sign(r,"Stamp",e.paper=="D06"?Mark.Frame:Mark.Compass,88,128,86,70,brass);
                Label(r,"StampName",stamp,94,142,74,39,22,gold);
            }
            Label(r,"Version",e.stamp+"      ·      "+version,110,138,1290,54,26,dim);
            Fill(r,"Sheet",102,205,1306,541,Hex("E2D5B8"));
            Fill(r,"Margin",140,219,2,510,Hex("A87358"));
            var body=Label(r,"Body",sheets[leaf],178,228,1184,497,preferences.large?34:30,Hex("28221E"),TextAlignmentOptions.TopLeft);
            body.textWrappingMode=TextWrappingModes.NoWrap;
            if(leaf>0)Btn(r,"Prev",UI.document_previous,110,774,205,70,()=>Leaf(leaf-1),false,26);
            if(leaf+1<sheets.Length)Btn(r,"Next",UI.document_next,1195,774,205,70,()=>Leaf(leaf+1),false,26);
            Label(r,"Position",(leaf+1)+"    /    "+sheets.Length,590,762,330,73,27,gold);
            Btn(r,"Save",UI.pause[1],426,856,301,78,()=>Slots(true),false,27);
            Btn(r,"ClosePaper",UI.document_close,783,856,301,78,Shut,true,27);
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
            if(records.Count==0)Label(r,"Empty","尚无经手记录",120,420,1270,85,34,ivory);
            for(int i=0;i<8;i++)
            {
                int cursor=i+pageNo*8;
                if(cursor>=order.Length)break;
                int index=order[cursor];
                var entry=records[index];
                var b=Btn(r,"Record"+index,"",80,154+78*i,1350,69,()=>ReadAt(index,true,token));
                string tag=story.IsPast(entry)?"历史":entry.result?"结果":entry.item=="IT_FINAL_REPORT"?"送交件":"经手";
                Label(b.transform,"Name",story.DocumentName(entry),32,0,618,69,26,ivory,TextAlignmentOptions.Left);
                Label(b.transform,"When",entry.stamp,645,0,420,69,23,dim);
                Label(b.transform,"Status",tag+"    "+(entry.read?"已阅":"未读"),1083,0,232,69,24,entry.read?dim:gold);
            }
            Pager(r,pageNo,pages,792,Catalogue);
            Btn(r,"Done",end?UI.review_close:"返回值守",555,872,400,61,Done,false,24);
        }

        void CampaignEnding()
        {
            page.gameObject.SetActive(false);
            var r=Modal(UI.end_title,1200,780,Home);
            Sign(r,"Crest",Mark.Crest,505,163,190,107,gold);
            var path=story.Campaign.endings.Single(e=>e.id==story.Current.value);
            Label(r,"Name","《"+path.title+"》",140,293,920,83,51,gold);
            Label(r,"Result",story.Campaign.frame,95,399,1010,120,32,ivory);
            // Progress belongs to the title menu. Keep the ending free of scores.
            Btn(r,"Home",UI.end_buttons[0],150,630,420,83,Home,true);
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
            var r=Modal(labels.pause,712,830,ReturnDesk);
            Btn(r,"Resume",items[0],131,165,450,80,ReturnDesk,true);
            Btn(r,"Save",items[1],131,264,450,80,()=>Slots(true));
            Btn(r,"Load",items[2],131,363,450,80,()=>Slots(false));
            Btn(r,"Settings",items[3],131,462,450,80,Settings);
            Btn(r,"Home",items[4],131,561,450,80,ReturnTitle);
            Btn(r,"Quit",labels.quit,131,660,450,80,()=>Confirm(labels.quit,"确定退出游戏吗？",Quit,CampaignPause));
        }
        void ReturnTitle()
        {
            var r=Modal(UI.pause[4],1050,493,CampaignPause);
            Label(r,"Prompt",UI.exit_confirmation,100,171,850,82,31,ivory);
            Btn(r,"Store",UI.exit_buttons[0],63,315,290,83,()=>
            {
                try{saves.Save(0,story.State); Home();}
                catch(Exception){Notice(UI.save_failure);}
            },true);
            Btn(r,"Leave",UI.exit_buttons[1],380,315,290,83,Home);
            Btn(r,"Return",UI.exit_buttons[2],697,315,290,83,ReturnDesk);
        }
    }
}
