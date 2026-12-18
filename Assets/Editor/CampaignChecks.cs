using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;

namespace Gatekeeper.Editor
{
    public static class CampaignChecks
    {
        static void Check(bool value,string msg) { if(!value)throw new BuildFailedException(msg); }
        static void Refuse(Action call,string name)
        {
            try { call(); } catch(InvalidOperationException) { return; } catch(FormatException) { return; }
            throw new BuildFailedException("Unexpected success "+name);
        }
        // Run the actual shipping campaign through the same state machine as the player.
        // Reuse common prefixes only. Even decisions with identical effects get their own run.
        public static void AllRoutes()
        {
            string stream=Path.Combine("Builds","Windows",PlayerSettings.productName.Replace(": "," - ")+"_Data","StreamingAssets","campaign.json");
            var json=File.ReadAllText(stream);
            Check(json==File.ReadAllText("Assets/StreamingAssets/campaign.json"),"shipping campaign differs");
            var root=new NarrativeManager(json);
            Check(root.Campaign.stage==4 && root.Campaign.version.StartsWith("Evan.1R-4-"),"campaign revision");
            var lines=new HashSet<string>();
            var choices=new HashSet<string>();
            var chapters=new HashSet<string>{"P00"};
            var documents=new HashSet<string>();
            var counts=new Dictionary<string,int>{{"merit",0},{"testimony",0},{"copy",0}};
            var packets=new HashSet<string>();
            int retries=0, paths=0;
            void Walk(NarrativeManager m,int depth)
            {
                Check(depth<40,"unexpected loop");
                for(int i=0;i<100;i++)
                {
                    var p=m.Current;
                    chapters.Add(p.origin);
                    if(p.type=="dialogue")lines.Add(p.id);
                    if(p.type=="ending")
                    {
                        lines.Add("END_SCREEN_L001");
                        var expected=m.State.commits.Contains("testimony_report")?"testimony":
                            m.State.commits.Contains("archive_official")?"merit":"copy";
                        Check(p.value==expected && m.GetVar("ending_id")==expected &&
                            m.State.endings.Count==1 && m.State.endings[0]==p.id &&
                            m.State.commits.Contains("seal_"+expected) &&
                            m.State.records[m.Latest("IT_FINAL_REPORT")].paper==m.SignedReport &&
                            m.State.records[m.Latest("IT_PACKET_LIST")].paper=="D28" &&
                            m.State.records.Count(e=>e.result)==4,"ending "+p.id);
                        counts[p.value]++;
                        if(++paths%4096==0)Debug.Log("[Evan] paths="+paths);
                        return;
                    }
                    foreach(var item in p.items??Array.Empty<string>())
                    {
                        var index=m.Latest(item);
                        if(!string.IsNullOrEmpty(m.State.records[index].paper))documents.Add(m.State.records[index].paper);
                        if(!m.GateMet)
                        {
                            m.OpenPaper(index,false,m.Epoch);
                            m.Turn(m.Leaves(m.OpenEntry).Length-1,m.Epoch);
                            m.ClosePaper(m.Epoch);
                        }
                    }
                    Check(m.GateMet,"required documents "+p.id);
                    if(p.type=="dialogue"){m.Advance();continue;}
                    Check(p.type=="choice" && m.Options.Count>0,"no choice at "+p.id);
                    var options=m.Options.Select(o=>o.id).ToArray();
                    if(p.id=="A5_02_menu")packets.Add(Tests.GameAcceptance.ValidateDocket(m));
                    if(p.id=="A5_03_menu")
                    {
                        Check(options.Any(o=>o.StartsWith("home_"))==m.State.commits.Contains("share_risk"),"home consent");
                        Check(options.Any(o=>o.StartsWith("family_"))==
                            (m.State.commits.Contains("tell_facts")||m.State.commits.Contains("advance_pay")),"family consent");
                    }
                    for(int j=0;j<options.Length;j++)
                    {
                        var option=options[j];
                        choices.Add(option);
                        var next=j+1==options.Length && option!="count_399"?m:m.Fork();
                        next.ChooseId(option,next.Epoch);
                        if(option=="count_399")
                        {
                            for(int k=0;k<2;k++){
                                Check(next.Current.feedback=="count_399","count correction");
                                lines.Add(next.Current.id);
                                next.Advance();
                            }
                            Check(next.Current.id==p.id && !next.State.commits.Contains(option) &&
                                next.Options.Select(o=>o.id).SequenceEqual(options) &&
                                next.State.variables.Select(v=>v.value).SequenceEqual(m.State.variables.Select(v=>v.value)),
                                "recount changed state");
                            retries++;
                        }
                        else Walk(next,depth+1);
                    }
                    return;
                }
                throw new BuildFailedException("Dialogue loop "+m.Current.id);
            }
            root.Start();choices.Add(root.State.commits.Single());
            Walk(root,0);
            string result=$"paths={paths} merit={counts["merit"]} testimony={counts["testimony"]} copy={counts["copy"]} retries={retries} chapters={chapters.Count} choices={choices.Count} lines={lines.Count} papers={documents.Count}";
            Check(counts["merit"]==6144 && counts["testimony"]==13312 && counts["copy"]==7168 &&
                retries==4 && chapters.Count==35 && choices.Count==56 && lines.Count==541 && documents.Count==37,result);
            Check(packets.Count==64,"Attachment variants: "+packets.Count);
            Debug.Log("[Evan] PASS "+result+" packets="+packets.Count);
        }

        public static void Run()
        {
            ProjectBuild.Validate();
            string json=File.ReadAllText("Assets/StreamingAssets/campaign.json");
            var f=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/GateSerif.ttf");
            var missing=string.Concat(json.Where(c=>!char.IsControl(c)&&!f.HasCharacter(c)).Distinct());
            Check(missing.Length==0,"缺字 "+missing);
            var m=new NarrativeManager(json);
            int stage=m.Campaign.stage;
            var folder=Path.Combine(Application.temporaryCachePath,"V041Tests",Guid.NewGuid().ToString("N"));
            var slots=new SaveShelf(folder,json);
            var original=File.ReadAllText("Design/V04/Archived/campaign.json");
            var old=new NarrativeManager(original);
            old.Start();old.Advance();
            string prev=Path.Combine(folder,"StoryV1");
            var oldSlots=new SaveShelf(prev,original);
            oldSlots.Save(1,old.State);
            var raw=File.ReadAllBytes(Path.Combine(prev,"slot1.json"));
            Check(oldSlots.Info(1).valid && !new SaveShelf(prev,json).Info(1).valid,"reject old shelf");
            m.Start();
            Refuse(()=>m.Restore(oldSlots.Load(1)),"v1.0 into Evan");
            Check(File.ReadAllBytes(Path.Combine(prev,"slot1.json")).SequenceEqual(raw),"no rewrite");
            var previous=File.ReadAllText("Design/V041/Archived/campaign.json");
            var former=new NarrativeManager(previous);
            former.Start();former.Advance();
            var v11=new SaveShelf(Path.Combine(folder,"StoryV1_1"),previous);
            v11.Save(1,former.State);
            Refuse(()=>m.Restore(v11.Load(1)),"v1.1 into Evan");
            Check(v11.Info(1).valid && GatekeeperGame.EvanShelf=="Evan1R","old profile preserved");
            var allSounds=new HashSet<string>();
            var restored=new HashSet<string>();
            var manuscripts=new HashSet<string>();
            Debug.Log("[Evan] PASS StoryV1 intact, isolated edition");
            var visited=new HashSet<string>();
            var options=new HashSet<string>();
            var sounds=new HashSet<string>();
            var documents=new HashSet<string>();
            var branches=new HashSet<string>();
            for(int path=0;path<(stage==1?2:9);path++)
            {
                var want=new HashSet<string>(new []{
                   "names copy_order named_contact separate_failure tell_facts advance_pay signed_petition ask_record copy_execution invite_signature share_risk store_letter official_report archive_official",
                   "tokens log_order group_contact general_delay promise_notice regular_pay routine_petition ask_duty archive_execution protect_anonymity keep_home_clear return_letter testimony_report archive_testimony",
                   "tokens copy_order named_contact separate_failure refer_written advance_pay routine_petition ask_duty copy_execution invite_signature share_risk return_letter official_report family_official",
                   "names copy_order group_contact general_delay tell_facts regular_pay signed_petition ask_record copy_execution protect_anonymity share_risk store_letter testimony_report home_testimony",
                   "tokens log_order named_contact general_delay tell_facts regular_pay routine_petition ask_record archive_execution invite_signature share_risk return_letter official_report home_official",
                   "names log_order group_contact separate_failure promise_notice advance_pay signed_petition ask_duty archive_execution protect_anonymity keep_home_clear return_letter testimony_report family_testimony",
                   "tokens log_order group_contact general_delay refer_written regular_pay routine_petition ask_duty archive_execution protect_anonymity keep_home_clear return_letter official_report archive_official",
                   "names copy_order named_contact separate_failure tell_facts advance_pay signed_petition ask_duty copy_execution invite_signature share_risk store_letter testimony_report family_testimony",
                   "tokens log_order group_contact general_delay tell_facts regular_pay routine_petition ask_record archive_execution protect_anonymity keep_home_clear store_letter official_report family_official"
                }[path].Split(' '));
                m.Start();sounds.Clear();
                var before=m.State.node;
                var corrupt=m.Fork().State;corrupt.edition="old";
                Refuse(()=>m.Restore(corrupt),"edition");
                corrupt=m.Fork().State;corrupt.variables[0].value="true";
                Refuse(()=>m.Restore(corrupt),"type");
                Check(before==m.State.node,"invalid restore mutated page");
                var loop=0;var family=0;var lastLine="";
                for(int step=0;step<600;step++)
                {
                    var p=m.Current;
                    if(p.origin!="stop")visited.Add(p.origin);
                    foreach(var sound in m.Effects.Where(e=>e.type=="sound")){
                        Check(sounds.Add(sound.id)&&m.State.once.Contains(sound.id),"repeat sound "+sound.id);
                        allSounds.Add(sound.id);
                    }
                    if(p.id=="A3_03_L008"||p.id=="A4_06_L023")
                        Check(m.GetVar("letter_custody")=="pending"&&m.Latest("IT_LETTER_OPEN")==-1,"sealed on "+p.id);
                    if(p.id=="A4_06_L024")Check(m.Latest("IT_LETTER_OPEN")>=0&&m.GetVar("letter_custody")=="pending","D24 authorization");
                    if(p.id=="A4_01_menu")Check(m.Latest("IT_PERM_ORDER")>=0&&m.State.read.Contains("D19"),"D20 delivered");
                    if(p.id=="A3_05_L008")Check(p.stamp.Contains("17:40")&&p.pauseAuto,"deadline");
                    if(p.id=="A3_06_L001")Check(p.stamp.Contains("19:00"),"shift");
                    if(new[]{"A3_06_L006","A3_06_L008","A3_06_L009"}.Contains(p.id)){
                        Check(p.id=="A3_06_L00"+(m.GetVar("family_reply")=="facts"?"8":m.GetVar("family_reply")=="assure"?"6":"9"),"reply");
                        family++;
                    }
                    if(p.id=="A4_06_L013")Check(p.text=="知道咱们不去接他了。" && m.State.portrait=="por_dona" && m.Latest("IT_LETTER_OPEN")<0,"Dona");
                    if(p.id=="A4_03_L006")Check(m.State.portrait=="por_olen","Olen");
                    if(p.id=="A4_03_L007"||p.id=="A4_03_L008"||p.id=="A4_03_L009")
                        Check(lastLine==(p.id.EndsWith("7")?"A4_03_L006":p.id.EndsWith("8")?"A4_03_L007":"A4_03_L008") &&
                            p.stamp.Contains("09:10") && string.IsNullOrEmpty(m.State.portrait) && m.Latest("IT_EXEC_ACK")<0,"report before record");
                    if(p.id=="A5_01_menu")Check(m.Options.Any(x=>x.id=="testimony_report"),"testimony allowed");
                    if(p.id=="A5_03_menu"){
                        bool familyAllowed=m.GetVar("family_reply")=="facts" || m.GetVar("aid_receipt")=="1";
                        Check(m.Options.Any(x=>x.id.StartsWith("home_"))==(m.GetVar("home_consent")=="1") &&
                            m.Options.Any(x=>x.id.StartsWith("family_"))==familyAllowed,"holder consent");
                    }
                    if(p.origin=="END_FRAME")Check(string.IsNullOrEmpty(m.State.music),"silent frame");
                    if(p.origin=="CREDITS")Check(m.State.music=="mus_after","credits");
                    lastLine=p.id;
                    if(p.type=="ending")break;
                    Check(m.State.endings.All(slots.Endings.Contains),"premature ending");
                    if(p.id=="A4_01_L004")Check(!m.GateMet && m.Latest("IT_PERM_ORDER")<0,"D20 leaked");
                    if(p.id=="A4_01_L001")Check(m.Effects.Any(e=>e.asset=="sfx_wax"),"wax");
                    if(p.id=="A4_01_L005")Check(m.State.read.Contains("D19")&&m.State.portrait=="por_olen","order received");
                    if(p.id=="A4_03_L007")Check(string.IsNullOrEmpty(m.State.portrait)&&m.Effects.Last().asset=="sfx_lock_iron","exit");
                    if(p.id=="A4_06_L023")Check(m.Latest("IT_LETTER_OPEN")<0,"private");
                    if(p.origin=="A5_02"&&p.type=="choice")Check(m.State.portrait==(m.GetVar("refugee_contact")=="1"?"por_risa":"por_celine"),"portrait");
                    if(p.origin=="A5_04"&&p.type=="choice")Check(m.GateMet&&m.Options.Count==1&&m.State.records[m.Latest("IT_FINAL_REPORT")].paper==m.SignedReport,"routing");
                    if(!m.GateMet)Refuse(()=>{if(p.type=="dialogue")m.Advance();else m.ChooseId(m.Options[0].id,m.Epoch);},"gate");
                    if((!string.IsNullOrEmpty(p.feedback)&&path<2)||p.origin=="END_FRAME"||p.origin=="A3_06"||
                        p.origin=="A4_03"||p.origin=="A4_06"||m.Effects.Any(e=>e.type=="sound"))
                    {
                        var once=m.State.once.ToArray();var receipts=m.State.commits.ToArray();
                        slots.Save(1,m.State);
                        m.Restore(slots.Load(1));Check(m.Current.id==p.id&&m.Effects.Count==0,"feedback restore");
                        Check(once.SequenceEqual(m.State.once)&&receipts.SequenceEqual(m.State.commits),"one-shot restore");restored.Add(p.id);
                    }
                    foreach(var key in p.items??Array.Empty<string>())
                    {
                        if(path>=6&&new[]{"IT_FAMILY_INQUIRY","IT_PAY_RECEIPT","IT_PETITION","IT_PRIVATE_RECEIPT"}.Contains(key))continue;
                        m.OpenPaper(m.Latest(key),false,m.Epoch);
                        var rec=m.OpenEntry;
                        documents.Add(rec.paper);
                        var leaves=m.Leaves(rec);var last=leaves.Length-1;
                        if(new[]{"D06","D07","D19","D20","D26","D27"}.Contains(rec.paper)){
                            var body=string.Concat(m.Campaign.papers.Single(x=>x.id==rec.paper).blocks.Where(b=>rec.selected.Contains(b.id)).Select(b=>b.text));
                            Check(string.Concat(leaves).Replace("\n","").EndsWith(body.Replace("\n","")),"last line "+rec.paper);
                            manuscripts.Add(rec.paper);
                        }
                        m.Turn(last,m.Epoch);
                        if(last>0||key=="IT_DUTY"){
                            slots.Save(2,m.State);m.Restore(slots.Load(2));
                            Check(m.OpenEntry.item==key&&m.State.leaf==last,"leaf");
                        }
                        m.ClosePaper(m.Epoch);
                        Check(m.Current.id==p.id,"time");
                        if(key=="IT_TEMP_ORDER"&&p.origin=="A2_02")Check(m.GetVar("copy_temp")=="0","evidence");
                    }
                    foreach(var result in m.State.records.Where(e=>e.result))
                        Check(!result.read&&m.State.records.Any(e=>e.item==result.item&&e.read==(path<6)&&!e.result&&e.selected.SequenceEqual(result.selected)==(result.paper=="D13"&&m.GetVar("aid_receipt")=="0")),"revision "+result.paper);
                    if(p.type=="dialogue"){m.Advance();continue;}
                    var o=m.Options.FirstOrDefault(c=>want.Contains(c.id))??m.Options[0];
                    if(p.origin=="A2_03"&&loop++<2)o=m.Options.Single(x=>x.id=="count_399");
                    var epoch=m.Epoch;
                    Refuse(()=>m.ChooseId("missing",epoch),"stale");
                    m.ChooseId(o.id,epoch);options.Add(o.id);
                    Refuse(()=>m.ChooseId(o.id,epoch),"double click");
                }
                Check(m.Current.type=="ending","no end");
                if(stage>=2)Check(m.State.records.Count(e=>e.result)==4,"published results");
                if(stage==4){
                    Check(family==1,"one reply");branches.Add(m.Current.value);
                    string outcome=want.Contains("archive_official")?"merit":want.Contains("testimony_report")?"testimony":"copy";
                    Check(m.Current.value==outcome && want.All(m.State.commits.Contains),"path "+path);
                }
                slots.Save(0,m.State);slots.Save(3,m.State);
                m.Restore(slots.Load(3));Check(m.Current.type=="ending","resume ending");
                Debug.Log($"[Evan] path={path} terminal={m.Current.id} holder={m.GetVar("custody")} reply={m.GetVar("family_reply")} letter={m.GetVar("letter_custody")} aid={m.GetVar("aid_receipt")} commits={m.State.commits.Count} sounds={sounds.Count} records={m.State.records.Count}");
            }
            if(stage==4)Check(branches.Count==3&&slots.Endings.Count==3&&options.Count==55&&visited.Count==34,"coverage "+options.Count);
            Check(allSounds.Count==41 && manuscripts.Count==6 &&
                new[]{"A3_06_L006","A3_06_L008","A3_06_L009","A4_06_L024","END_FRAME_L001","END_FRAME_L002","END_FRAME_L003"}.All(restored.Contains),
                $"cue/restore coverage {allSounds.Count} {manuscripts.Count} {restored.Count}");
            var blocked=Path.Combine(folder,"blocked");File.WriteAllText(blocked,"test");
            var retry=new SaveShelf(blocked,json);
            bool failed=false;try{retry.Save(0,m.State);}catch(IOException){failed=true;}
            Check(failed,"IO failure injection");
            File.Move(blocked,blocked+".done");retry.Save(0,m.State);
            Check(retry.Load(0).node==m.State.node,"IO retry");
            // A valid JSON edit must still trigger recovery, even if the edited value has a legal domain.
            string primary=Path.Combine(folder,"slot3.json");
            var disk=JsonUtility.FromJson<StoryState>(File.ReadAllText(primary));
            disk.variables[0].value=disk.variables[0].value=="1"?"0":"1";
            File.WriteAllText(primary,JsonUtility.ToJson(disk));
            Check(slots.Info(3).valid && slots.Info(3).error.Length>0,"checksum recovery");
            Debug.Log($"[Evan] PASS anchors={allSounds.Count} restored={restored.Count} shortPapers={manuscripts.Count} stage={stage} sources={visited.Count+1} options={options.Count+1} endings={branches.Count} files={documents.Count(d=>!string.IsNullOrEmpty(d))}");
        }
    }
}
