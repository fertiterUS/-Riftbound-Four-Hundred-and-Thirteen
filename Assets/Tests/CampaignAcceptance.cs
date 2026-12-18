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
        const string ProductTitle="Worldsunder: Four Hundred and Thirteen";
        string ExpectedCredits=>ProductTitle+Story.Campaign.credits.Substring(
            Story.Campaign.credits.IndexOf("\n\n",StringComparison.Ordinal));
        IEnumerator Stable()
        {
            while(game.InTransition||game.LockInProgress)yield return null;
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
            Check(Story.Campaign.stage==4 && game.StoragePath.EndsWith("Evan1R") && Story.Campaign.version.StartsWith("Evan.1R-4-"),"Isolated shelf");
            Check(!Find(menu+"Continue").GetComponent<Button>().interactable,"Empty shelf");
            Check(stage.Find(menu+"SwitchStory").gameObject.activeSelf==Application.isEditor,"Test entry hidden in player");
            log.Add($"Screen {Screen.width} x {Screen.height}");
            var heading=Find(menu+"GameTitle").GetComponent<TMP_Text>();
            var subtitle=Find(menu+"Subtitle").GetComponent<TMP_Text>();
            Check(Application.productName==ProductTitle && heading.text+" "+subtitle.text==ProductTitle &&
                heading.textInfo.lineCount==1 && subtitle.textInfo.lineCount==1 && !stage.Find(menu+"English"),"Unified title");
            #if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            Check(GatekeeperGame.DataRoot(Application.persistentDataPath).EndsWith(
                Path.Combine("FracturedRealm","Gatekeeper"),StringComparison.OrdinalIgnoreCase),"Original Windows save root");
            #endif
            Check(Find(menu+"Realm").GetComponent<TMP_Text>().text+"："+Find(menu+"Volume").GetComponent<TMP_Text>().text==Story.Campaign.ui.title &&
                Find(menu+"Episode").GetComponent<TMP_Text>().text=="埃文篇" &&
                Find(menu+"Version").GetComponent<TMP_Text>().text=="V"+Application.version,"Evan menu");
            yield return Shot("00-Menu");
            if(Flag("-ui-review"))yield return CoverReview();
            yield return Use(menu+"Credits");
            Check(Find(win+"Credits").GetComponent<TMP_Text>().text==ExpectedCredits,"Menu credits title");
            yield return Shot("00-Credits");
            yield return Use(win+"Return");
            if(!Flag("-ui-quick"))yield return RoomPreviewCheck();
            if(Flag("-art-only"))yield break;
            yield return Use(menu+"Settings");
            if(!Flag("-desk-standard") && (!Flag("-ui-review") || PathName!="merit"))yield return Use(win+"Scale");
            yield return Use(win+"Apply");
            yield return Use(menu+"New");
            Check(Node=="A1_01_L001"&&Story.Current.text=="复桥纪四二二年春。维斯塔王国，盐闸。","Evan opening");
            yield return Use(ui+"Advance");
            yield return Shot("01-Opening");
            if(Flag("-ui-review"))yield return DeskReview();
            bool home=Flag("-evan-home"), family=Flag("-evan-family");
            bool strong=PathName!="testimony" || family;
            var select=new HashSet<string>((strong?
                "names copy_order named_contact separate_failure tell_facts advance_pay signed_petition ask_record copy_execution invite_signature share_risk store_letter official_report":
                "tokens log_order group_contact general_delay promise_notice regular_pay routine_petition ask_duty archive_execution protect_anonymity keep_home_clear return_letter testimony_report").Split(' '));
            string holder=PathName=="merit"?"archive_official":PathName=="copy"?
                (home?"home_official":"family_official"):(home?"home_testimony":family?"family_testimony":"archive_testimony");
            if(home){select.Remove("keep_home_clear");select.Add("share_risk");}
            if(family && PathName=="testimony"){
                select.Remove("tell_facts");select.Add("promise_notice");
                select.Remove("official_report");select.Add("testimony_report");
            }
            select.Add(holder);
            if(PathName=="copy"){select.Remove("tell_facts");select.Add("refer_written");}
            var seen=new HashSet<string>();int retry=0;
            var audio=game.GetComponent<SoundDesk>();
            int played=0,replies=0;
            var portrait=stage.Find(world+"Portraits/Portrait").GetComponent<RawImage>();
            var beat=new List<string>();int sealedGroup=0;
            var allCueIds=new List<string>();
            bool slot3=Flag("-ui-review");
            IEnumerator FullLine(string label)
            {
                var body=Find(ui+"Body").GetComponent<TMP_Text>();
                if(body.maxVisibleCharacters<body.textInfo.characterCount)yield return Use(ui+"Advance");
                Check(!body.isTextTruncated && !body.isTextOverflowing && body.maxVisibleCharacters>=body.textInfo.characterCount,
                    "Full text "+Node);
                yield return Shot(label);
            }
            IEnumerator Recover(string id)
            {
                int count=audio.Played.Count;
                var once=Story.State.once.ToArray();var receipts=Story.State.commits.ToArray();
                yield return Use(ui+"Pause");yield return Use(win+"Save");yield return Use(win+"Slot3");
                if(slot3)yield return Use(win+"Confirm");
                slot3=true;
                yield return Use(win+"Resume");
                yield return Use(ui+"Pause");yield return Use(win+"Load");yield return Use(win+"Slot3");yield return Use(win+"Confirm");
                Check(Node==id && Story.Effects.Count==0 && audio.Played.Count==count && Story.State.once.SequenceEqual(once) &&
                    Story.State.commits.SequenceEqual(receipts),"Restore no replay "+id);
            }
            for(int i=0;i<620;i++)
            {
                var p=Story.Current;
                CheckRoomPage(p);
                if(Flag("-ui-review") && p.id=="A1_01_menu" && p.items.Length>0)
                    yield return PointAt(world+"Hotspots/"+p.items[0],"Object-Hover");
                if(Flag("-ui-review") && p.id=="A1_04_menu")yield return Shot("Long-Label");
                if(Flag("-ui-review") && p.id=="A2_02_L001")
                {
                    yield return Use(ui+"History");yield return Shot("History-Full");
                    var logLines=Story.State.history;
                    for(int j=0;j<4;j++)
                        Check(Find(win+"Line"+j).GetComponent<TMP_Text>().text==logLines[logLines.Count-4+j].text,"Latest history "+j);
                    yield return Use(win+"Prev");
                    Check(Find(win+"Line3").GetComponent<TMP_Text>().text==logLines[logLines.Count-5].text,"Previous history boundary");
                    yield return Use(win+"Next");yield return Use(win+"Close");
                }
                if(p.id=="A1_02_menu" || p.id=="A1_03_menu" || p.id=="A3_01_menu" || p.id=="A4_01_menu" || p.id=="A4_05_menu" ||
                   p.id=="A4_06_menu" || p.id=="E_M02_menu" || p.id=="E_T02_menu" || p.id=="E_C02_menu" ||
                   p.id=="A5_01_menu" || p.id=="A5_04_menu")yield return Shot(p.id);
                if(p.id=="A1_01_menu"||p.id=="A4_06_L024"||p.id=="A3_05_menu")yield return Shot(p.id);
                if(p.id=="A3_05_L008"||p.id=="A3_05_L009"||p.id=="E_T02_L001"||p.id=="E_M02_L001"||p.id=="E_C02_L001")
                    yield return FullLine(p.id);
                var actual=audio.Played.Skip(played).ToArray();
                var cues=Story.Effects.Where(e=>e.type=="sound").ToArray();
                Check(actual.SequenceEqual(cues.Select(e=>e.asset)),"Audio "+p.id+" "+string.Join(",",actual));
                allCueIds.AddRange(cues.Select(e=>e.id));played=audio.Played.Count;
                if(p.id=="A5_04_L001"){
                    Check(Story.GetVar("ending_id")==PathName && actual.SequenceEqual(new[]{"sfx_string"}),"Seal only "+p.id);
                    sealedGroup++;
                }
                if(p.id=="E_C01_L001")Check(actual.SequenceEqual(new[]{"sfx_string","sfx_paper"}),"Independent copy opening");
                if(p.type=="ending")break;
                if(p.id=="A1_02_L009")Check(portrait.texture==RoomArt.Lookup("por_mare"),"Mare marking roster");
                if(p.id=="A1_02_L001" || p.id=="A1_02_L004" || p.id=="A1_02_L011"){
                    Check(portrait.texture==RoomArt.Lookup("por_mare") && p.speaker.Contains("门外"),"Workers offscreen "+p.id);
                    if(p.id=="A1_02_L011")yield return FullLine("02-Workers");
                }
                if(p.id=="A4_01_L001")Check(stage.Find(ui+"Dialogue").gameObject.activeSelf &&
                    stage.Find(ui+"Speaker").gameObject.activeSelf,"Dialogue after night card");
                if(p.id=="A3_03_L008"||p.id=="A4_06_L023")Check(Story.Latest("IT_LETTER_OPEN")<0&&Story.GetVar("letter_custody")=="pending","Sealed "+p.id);
                if(p.id=="A4_06_L024")Check(Story.Latest("IT_LETTER_OPEN")>=0,"D24 authorized");
                if(p.id=="A4_06_L013"){
                    Check(portrait.enabled && portrait.texture==RoomArt.Lookup("por_dona") && Story.Latest("IT_LETTER_OPEN")<0,"Dona");
                    yield return FullLine("09-Dona");
                }
                if(new[]{"A3_06_L006","A3_06_L008","A3_06_L009"}.Contains(p.id)){
                    Check(p.id=="A3_06_L00"+(PathName=="merit"?"8":PathName=="testimony"?"6":"9"),"Reply "+p.id);
                    replies++; yield return FullLine("05-Reply");yield return Recover(p.id);
                }
                if(p.origin=="A4_03")
                {
                    if(p.id=="A4_03_L006")Check(portrait.enabled&&portrait.texture==RoomArt.Lookup("por_olen"),"Olen");
                    if(new[]{"A4_03_L006","A4_03_L007","A4_03_L008","A4_03_L009"}.Contains(p.id)){
                        beat.Add(p.id);
                        Check(p.id=="A4_03_L006"||(!portrait.enabled && Story.Latest("IT_EXEC_ACK")<0 && p.stamp.Contains("09:10")),"Before records "+p.id);
                    }
                    if(p.id=="A4_03_L007"){
                        if(PathName=="merit"){
                            yield return Use(ui+"Auto");yield return Use(ui+"Pause");yield return Use(win+"Load");
                            yield return Use(win+"Slot3");yield return Use(win+"Confirm");
                            Check(Node==p.id && !game.LockInProgress && audio.Played.Count(x=>x=="sfx_lock_iron")==1,"Recover from mid-knock pause");
                        }
                        if(PathName=="testimony")audio.Mix(.8f,.56f,.8f,.65f);
                        yield return FullLine("07-Clock");
                    }
                }
                if(p.id=="A5_01_L001"||p.id=="A4_03_L007"||p.id=="A4_03_L006"||p.id=="A5_04_L001"||
                   p.id=="A3_03_L008"||p.id=="A1_03_store_F001"||p.id=="A2_05_finish_rescue_F001"||
                   p.id=="E_M01_L004"||p.id=="A4_01_L005"||p.id=="A4_06_store_letter_F004"||p.id=="A4_06_return_letter_F001")yield return Recover(p.id);
                if(Flag("-motion-route") && p.id=="A4_01_L005")
                {
                    yield return Use(ui+"Pause");yield return Use(win+"Home");
                    if(Flag("-cover-return"))yield return FilmChange(win+"Store","ReturnIV",6);
                    else yield return Use(win+"Leave");
                    yield return FilmChange(menu+"Continue","Continue",6);
                    Check(Node==p.id,"Continue in Act IV restores its original node");
                }
                if(p.origin=="END_FRAME")Check(!audio.MusicPlaying&&string.IsNullOrEmpty(Story.State.music),"Silent end frame");
                if(p.origin=="CREDITS")Check(Story.State.music=="mus_after"&&Find(desk+"Roll").GetComponent<TMP_Text>().text==ExpectedCredits,"Credit text and music");
                Check(Story.State.endings.Count==0,"Before terminal "+Node);
                if(p.id=="A4_01_L004")Check(Story.Latest("IT_PERM_ORDER")<0,"D19 first");
                if(p.id=="A4_01_L005")Check(Story.State.read.Contains("D19"),"D19 read");
                if(p.id=="A4_03_L007")Check(!stage.Find(world+"Portraits/Portrait").GetComponent<RawImage>().enabled,"Actor left");
                if(p.id=="A4_06_L023")Check(Story.Latest("IT_LETTER_OPEN")==-1,"Sealed");
                if(p.id=="A5_02_menu")
                {
                    Check(stage.Find(world+"Portraits/Portrait").GetComponent<RawImage>().texture==
                        RoomArt.Lookup(strong?"por_risa":"por_celine"),"Conditional portrait");
                    yield return Shot("08-Attachments");
                }
                if(p.id=="A3_02_menu"||p.id=="A5_03_menu")yield return Shot(p.id);
                if(!Story.GateMet&&p.type=="choice"){
                    Check(!Find(desk+(p.origin=="A2_03"?"CountSlips":Story.Options[0].id)).GetComponent<Button>().interactable,"Locked before read");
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
                    Check(Find(world+"Hotspots/"+key).GetComponent<Button>().interactable,"Available "+key);
                    yield return Use(world+"Hotspots/"+key);
                    Check(Story.OpenEntry.item==key,"Opened "+key);
                    var pages=Story.Leaves(Story.OpenEntry);
                    if(key=="IT_ROSTER" && !Story.GateMet)
                    {
                        Check(pages.Length>1,"Roster has a second page");
                        yield return Use(win+"ClosePaper");
                        Check(!Story.GateMet&&!Story.State.read.Contains("D03"),"First page does not unlock roster");
                        Check(Find(desk+key+"Label/State").GetComponent<TMP_Text>().text=="续读","Bookmark on roster");
                        yield return Shot("Desk-Bookmark");
                        yield return Use(world+"Hotspots/"+key);
                        Check(Story.State.leaf==1,"Continue at first unread page");
                        yield return Use(win+"Prev");
                    }
                    CheckDocumentPage();
                    if(new[]{"IT_CUP","IT_TAGS","IT_LETTER_SEALED","IT_CHAIR_SKETCH","IT_CHAIR_FIXED","IT_LETTER_OPEN",
                             "IT_TEMP_ORDER","IT_PERM_ORDER","IT_HOME_LUNCH","IT_SETTLEMENT","IT_EXEC_ACK","IT_ROSTER",
                             "IT_PAY_RECEIPT","IT_REPORT_TESTIMONY","IT_PRIVATE_RECEIPT"}.Contains(key))yield return Shot("View-"+key);
                    if(key=="IT_REPORT_TESTIMONY"){
                        Check(pages.Length>1,"Long document");
                        yield return Use(win+"Next");CheckDocumentPage();yield return Shot("06-Long");
                        yield return Use(win+"Save");yield return Use(win+"Slot2");
                        Check(Story.State.leaf==1,"Saved exact leaf");
                        yield return Use(win+"ClosePaper");
                        yield return Use(ui+"Pause");yield return Use(win+"Load");yield return Use(win+"Slot2");yield return Use(win+"Confirm");
                        Check(Story.Reading&&Story.State.leaf==1&&Story.OpenEntry.paper=="D27","Restore reader");
                        CheckDocumentPage();
                    }
                    while(Story.State.leaf+1<pages.Length){yield return Use(win+"Next");CheckDocumentPage();}
                    if(key=="IT_LETTER_OPEN")yield return Shot("Private-Last");
                    if(new[]{"D06","D07","D19","D20","D26","D27"}.Contains(Story.OpenEntry.paper)){
                        Check(Story.State.leaf==pages.Length-1,"Last leaf "+Story.OpenEntry.paper);
                        yield return Shot("Last-"+Story.OpenEntry.paper);
                    }
                    yield return Use(win+"ClosePaper");Check(Node==p.id,"No time consumed");
                }
                if(p.type=="dialogue")
                {
                    if(p.feedback=="names"&&Node.EndsWith("F002")){
                        yield return Use(ui+"Pause");yield return Use(win+"Save");yield return Use(win+"Slot1");yield return Use(win+"Resume");
                        yield return Use(ui+"Pause");yield return Use(win+"Load");yield return Use(win+"Slot1");yield return Use(win+"Confirm");
                        Check(Node==p.id&&Story.Effects.Count==0&&Story.State.commits.Count(k=>k=="names")==1,"Feedback restore");
                    }
                    if(p.origin=="END_FRAME"){
                        yield return Recover(p.id);
                        Check(!audio.MusicPlaying,"Silent frame restored");
                        Check(!stage.Find(ui+"Dialogue").gameObject.activeSelf && !stage.Find(ui+"Speaker").gameObject.activeSelf &&
                            stage.Find(world+"Foreground/IT_DUTY") && stage.Find(world+"Foreground/IT_TAGS") &&
                            stage.Find(world+"Hotspots").childCount==0,"Last roll call");
                        bool first=p.id=="END_FRAME_L004", outcome=p.speaker=="系统";
                        Check(Find(desk+"Card").GetComponent<TMP_Text>().text==(first?p.text:Story.Campaign.frame) &&
                            (stage.Find(desk+"Outcome")!=null)==outcome,"Epilogue sequence "+p.id);
                        if(outcome)Check(Find(desk+"Outcome").GetComponent<TMP_Text>().text=="《"+p.text+"》","Epilogue title");
                        yield return Shot(outcome?"10-Frame":first?"10-400":"10-13");
                    }
                    if(Flag("-motion-route") && p.id=="A3_06_handover_night_F003")
                    {
                        Check(Find(desk+"Card").GetComponent<TMP_Text>().text==p.text,"Night ends on its intertitle");
                        yield return FilmChange(ui+"Advance","Dawn",3);
                        Check(Node=="A4_01_L001","Act and date share one turn");
                    }
                    else if(p.id=="A4_03_L006"&&PathName=="merit"){
                        yield return Use(ui+"Auto");
                        while(Node==p.id)yield return null;
                    }else{
                        if(p.id=="A4_03_L006"&&PathName=="testimony")audio.Mix(0,0,0,0);
                        yield return Tap(ui+"Advance");
                        if(Node==p.id)yield return Tap(ui+"Advance");
                    }
                    if(p.id=="A4_03_L006"){
                        while(game.InTransition)yield return null;
                        Check(game.LockInProgress && !portrait.enabled && !stage.Find("Narrative/Page").gameObject.activeSelf &&
                            Find("Narrative/Execution/Clock").GetComponent<TMP_Text>().text.Contains("09:10") &&
                            !audio.MusicPlaying && audio.Played.Count(s=>s=="sfx_lock_iron")==1,"Single lock group with no page or portrait");
                        var group=audio.GetComponents<AudioSource>().Single(s=>s.clip&&s.clip.name=="sfx_lock_iron").clip;
                        Check(Mathf.Abs(group.length-1.50f)<.03f,"One spaced clip "+group.length);
                        var samples=new float[group.samples*group.channels];
                        Check(group.GetData(samples,0),"Knock samples");
                        float Peak(float start,float length)=>samples.Skip((int)(start*group.frequency)*group.channels)
                            .Take((int)(length*group.frequency)*group.channels).Max(x=>Mathf.Abs(x));
                        Check(Peak(0,.09f)>.04f && Peak(.31f,.09f)>.04f && Peak(.8f,.09f)>.04f && Peak(.63f,.14f)<.001f,"Three attacks, delayed last");
                        if(PathName=="copy"){game.RequestSkip();Check(game.LockInProgress,"F8 requested");}
                        else if(PathName=="testimony")Check(audio.SilentEffects,"Muted clock");
                        else {
                            yield return Tap("Narrative/Execution/Pause");
                            yield return new WaitForSecondsRealtime(1.65f);
                            yield return Tap(win+"Save");yield return Tap(win+"Slot3");
                            if(slot3)yield return Tap(win+"Confirm");
                            slot3=true;
                            Check(Story.State.once.Count>0 && File.Exists(Path.Combine(game.StoragePath,"slot3.json")),"Save during lock");
                            Check(game.LockInProgress && Node=="A4_03_L007","Auto held during pause");
                            yield return Tap(win+"Resume");
                            yield return Shot("07-Knocks");
                        }
                    }
                    yield return Stable();
                    Check(Node!=p.id,"Advanced "+p.id);
                    continue;
                }
                Check(Story.GateMet,"Gate ready");
                if(Flag("-ui-review") && (p.id=="A3_02_menu"||p.id=="A2_02_menu"||p.id=="A1_02_menu"))
                {
                    yield return Shot(p.id+"-Ready");
                    if(p.id=="A3_02_menu"){
                        yield return PointAt(desk+Story.Options[1].id,"Choice-Hover");
                        if(Flag("-ui-quick"))yield break;
                    }
                }
                var o=Story.Options.FirstOrDefault(c=>select.Contains(c.id))??Story.Options.First();
                if(p.origin=="A2_03"&&retry++<2)o=Story.Options.Single(c=>c.id=="count_399");
                if(p.origin=="CREDITS")yield return Shot("11-Credits");
                if(p.origin=="A5_04"){
                    Check(Story.Options.Count==1,"Only derived seal");
                    string auto=Path.Combine(game.StoragePath,"auto.json");
                    var state=File.ReadAllBytes(auto);var old=Story.Epoch;
                    Directory.CreateDirectory(auto+".tmp");
                    yield return WorkCheck(o.id,true);
                    Check(Node==p.id && Story.Epoch==old && !Story.State.commits.Contains(o.id) && audio.Played.Count==played &&
                        File.ReadAllBytes(auto).SequenceEqual(state),"Failed autosave, unchanged receipt and sound");
                    Directory.Move(auto+".tmp",auto+".test-"+Guid.NewGuid().ToString("N"));
                    yield return Use(win+"Back");
                }
                yield return WorkCheck(o.id,false);
                if(o.id!="count_399")Check(Story.State.commits.Count(k=>k==o.id)==1,"One receipt "+o.id);
            }
            Check(replies==1&&beat.SequenceEqual(new[]{"A4_03_L006","A4_03_L007","A4_03_L008","A4_03_L009"}),"Execution sequence");
            Check(allCueIds.Distinct().Count()==allCueIds.Count && sealedGroup==1 && audio.Played.Count(x=>x=="sfx_string")== (PathName=="copy"?2:1) &&
                audio.Played.Count(x=>x=="sfx_lock_iron")==1,"Single tie and knock group");
            Check(Story.State.commits.Contains(holder) && select.All(Story.State.commits.Contains),"Chosen custody "+holder);
            Check(retry==3 && !Story.State.commits.Contains("count_399") && Story.State.commits.Contains("count_400"),"Corrected count");
            log.Add("CUES "+string.Join(" ",allCueIds));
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
            yield return Use(win+"Done");
            if(Flag("-cover-return"))yield return FilmChange(win+"Home","ReturnEnd",9);
            else yield return Use(win+"Home");
            if(Flag("-ui-review"))yield return Shot("Menu-Progress");
            yield return Use(menu+"Continue");Check(Story.Current.value==PathName,"Terminal resume");
            yield return Use(win+"Home");yield return Use(menu+"New");yield return Use(win+"Confirm");
            Check(Story.State.endings.Count==1&&Story.State.read.Count==0&&Story.GetVar("ending_id")=="unset","New run keeps only profile");
        }
    }
}
#endif
