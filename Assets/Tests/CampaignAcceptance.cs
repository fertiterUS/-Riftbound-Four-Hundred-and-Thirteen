#if UNITY_EDITOR || GK_ACCEPTANCE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        string PathName=>Flag("-merit")?"merit":Flag("-copy")?"copy":"testimony";
        const string desk=ui+"ChoicesAndItems/";
        IEnumerator Stable()
        {
            while(game.InTransition)yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            foreach(var t in game.GetComponentsInChildren<TextMeshProUGUI>())
                if(t.isTextTruncated || t.isTextOverflowing)
                    throw new Exception("Overflow "+t.name+" "+t.text);
        }
        IEnumerator Use(string path){yield return Tap(path);yield return Stable();}

        IEnumerator CampaignWalk()
        {
            yield return Stable();
            Check(Story.Campaign.stage==4 && game.StoragePath.EndsWith("StoryV1"),"Isolated shelf");
            Check(!Find(menu+"Continue").GetComponent<Button>().interactable,"Empty shelf");
            Check(stage.Find(menu+"SwitchStory").gameObject.activeSelf==Application.isEditor,"Test entry hidden in player");
            log.Add($"Screen {Screen.width} x {Screen.height}");
            yield return Shot("00-Menu");
            yield return Use(menu+"Settings");
            yield return Use(win+"Scale");
            yield return Use(win+"Apply");
            yield return Use(menu+"New");
            Check(Node=="A1_01_L001","Start from title");
            yield return Use(ui+"Advance");
            yield return Shot("01-Opening");
            bool strong=PathName!="testimony";
            var select=new HashSet<string>((strong?
                "names copy_order named_contact separate_failure tell_facts advance_pay signed_petition ask_record copy_execution invite_signature share_risk store_letter official_report":
                "tokens log_order group_contact general_delay promise_notice regular_pay routine_petition ask_duty archive_execution protect_anonymity keep_home_clear return_letter testimony_report").Split(' '));
            select.Add(PathName=="merit"?"archive_official":PathName=="testimony"?"archive_testimony":"family_official");
            var seen=new HashSet<string>();int retry=0;
            for(int i=0;i<490;i++)
            {
                var p=Story.Current;
                if(p.type=="ending")break;
                Check(Story.State.endings.Count==0,"Before terminal "+Node);
                if(p.id=="A4_01_L002")Check(Story.Latest("IT_PERM_ORDER")<0,"D19 first");
                if(p.id=="A4_01_L003")Check(Story.State.read.Contains("D19"),"D19 read");
                if(p.id=="A4_03_L007")Check(!stage.Find(world+"Portraits/Portrait").GetComponent<RawImage>().enabled,"Actor left");
                if(p.id=="A4_06_L012")Check(Story.Latest("IT_LETTER_OPEN")==-1,"Sealed");
                if(p.id=="A5_02_menu")
                {
                    Check(stage.Find(world+"Portraits/Portrait").GetComponent<RawImage>().texture.name==
                        (strong?"por_risa":"por_celine"),"Conditional portrait");
                    yield return Shot("08-Attachments");
                }
                if(p.id=="A3_02_menu"||p.id=="A5_03_menu")yield return Shot(p.id);
                if(!Story.GateMet&&p.type=="choice"){
                    Check(!Find(desk+Story.Options[0].id).GetComponent<Button>().interactable,"Locked before read");
                    if(p.origin=="A2_02")yield return Shot("03-Orders");
                }
                if(p.id=="A3_03_menu"){
                    var d=Story.State.records.Where(e=>e.paper=="D11").ToArray();
                    Check(d.Length==2&&d[0].read&&d[1].result&&!d[1].read,"Versions");
                    yield return Use(ui+"Notes");
                    yield return Shot("04-Records");
                    yield return Use(win+"Record"+Story.State.records.IndexOf(d[1]));
                    yield return Use(win+"ClosePaper");
                    yield return Use(win+"Done");
                    Check(Node==p.id,"Catalogue returns");
                }
                foreach(string key in p.items??Array.Empty<string>())
                {
                    if(!seen.Add(key) && Story.GateMet && key!="IT_WITNESS" && key!="IT_CUSTODY_NOTE")continue;
                    Check(Find(desk+key).GetComponent<Button>().interactable,"Available "+key);
                    yield return Use(desk+key);
                    Check(Story.OpenEntry.item==key,"Opened "+key);
                    var pages=Story.Leaves(Story.OpenEntry);
                    if(key=="IT_REPORT_TESTIMONY"){
                        Check(pages.Length>1,"Long document");
                        yield return Use(win+"Next");yield return Shot("06-Long");
                        yield return Use(win+"Save");yield return Use(win+"Slot2");
                        Check(Story.State.leaf==1,"Saved exact leaf");
                        yield return Use(win+"ClosePaper");
                        yield return Use(ui+"Pause");yield return Use(win+"Load");yield return Use(win+"Slot2");yield return Use(win+"Confirm");
                        Check(Story.Reading&&Story.State.leaf==1&&Story.OpenEntry.paper=="D27","Restore reader");
                    }
                    while(Story.State.leaf+1<pages.Length)yield return Use(win+"Next");
                    yield return Use(win+"ClosePaper");Check(Node==p.id,"No time consumed");
                }
                if(p.type=="dialogue")
                {
                    if(p.feedback=="names"&&Node.EndsWith("F002")){
                        yield return Use(ui+"Pause");yield return Use(win+"Save");yield return Use(win+"Slot1");yield return Use(win+"Resume");
                        yield return Use(ui+"Pause");yield return Use(win+"Load");yield return Use(win+"Slot1");yield return Use(win+"Confirm");
                        Check(Node==p.id&&Story.Effects.Count==0&&Story.State.commits.Count(k=>k=="names")==1,"Feedback restore");
                    }
                    if(p.origin=="END_FRAME")yield return Shot("10-Frame");
                    yield return Tap(ui+"Advance");
                    if(Node==p.id)yield return Tap(ui+"Advance");
                    yield return Stable();
                    Check(Node!=p.id,"Advanced "+p.id);
                    continue;
                }
                Check(Story.GateMet,"Gate ready");
                var o=Story.Options.FirstOrDefault(c=>select.Contains(c.id))??Story.Options.First();
                if(p.origin=="A2_03"&&retry++<2)o=Story.Options.Single(c=>c.id=="count_399");
                if(p.origin=="CREDITS")yield return Shot("11-Credits");
                var button=Find(desk+o.id).GetComponent<Button>();
                yield return Tap(desk+o.id);
                button.onClick.Invoke();
                yield return Stable();
                if(o.id!="count_399")Check(Story.State.commits.Count(k=>k==o.id)==1,"One receipt "+o.id);
            }
            Check(Story.Current.type=="ending"&&Story.Current.value==PathName&&Story.State.endings.Count==1,"End "+PathName);
            yield return Shot("12-End");
            yield return Use(win+"Review");
            Check(stage.Find(win+"Window")==null&&stage.Find(win.TrimEnd('/')).Cast<Transform>().Count(t=>t.name.StartsWith("Record"))==2,"Only final report and list");
            foreach(var item in new[]{"IT_FINAL_REPORT","IT_PACKET_LIST"}){
                int index=Story.Latest(item);
                yield return Use(win+"Record"+index);
                Check(Story.OpenEntry.paper==(item=="IT_PACKET_LIST"?"D28":Story.SignedReport),"Final item "+item);
                yield return Use(win+"ClosePaper");
            }
            yield return Use(win+"Done");yield return Use(win+"Home");
            yield return Use(menu+"Continue");Check(Story.Current.value==PathName,"Terminal resume");
            yield return Use(win+"Home");yield return Use(menu+"New");yield return Use(win+"Confirm");
            Check(Story.State.endings.Count==1&&Story.State.read.Count==0&&Story.GetVar("ending_id")=="unset","New run keeps only profile");
        }
    }
}
#endif
