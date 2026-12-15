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
            Refuse(()=>m.Restore(oldSlots.Load(1)),"v1.0 into v1.1");
            Check(File.ReadAllBytes(Path.Combine(prev,"slot1.json")).SequenceEqual(raw),"no rewrite");
            var allSounds=new HashSet<string>();
            var restored=new HashSet<string>();
            var manuscripts=new HashSet<string>();
            Debug.Log("[V041] PASS StoryV1 intact, isolated edition");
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
                    if(p.id=="A3_03_L102"||p.id=="A4_06_L012")
                        Check(m.GetVar("letter_custody")=="pending"&&m.Latest("IT_LETTER_OPEN")==-1,"sealed on "+p.id);
                    if(p.id=="A4_06_L013")Check(m.Latest("IT_LETTER_OPEN")>=0&&m.GetVar("letter_custody")=="pending","D24 authorization");
                    if(p.id=="A4_01_menu")Check(m.Latest("IT_PERM_ORDER")>=0&&m.State.read.Contains("D19"),"D20 delivered");
                    if(p.id=="A3_05_L007")Check(p.stamp.Contains("17:40")&&p.pauseAuto,"deadline");
                    if(p.id=="A3_06_L001")Check(p.stamp.Contains("19:00"),"shift");
                    if(p.origin=="A4_03"){
                        if(new[]{"A4_03_L102","A4_03_L103","A4_03_L104"}.Contains(p.id)){
                            Check(p.id=="A4_03_L"+(m.GetVar("family_reply")=="facts"?"102":m.GetVar("family_reply")=="assure"?"103":"104"),"reply");
                            family++;
                        }
                        if(p.id=="A4_03_L101"||p.id=="A4_03_L116")Check(m.State.portrait=="por_dona","Dona");
                        if(p.id=="A4_03_L114")Check(m.State.portrait=="por_olen","Olen");
                        if(p.id=="A4_03_L007"||p.id=="A4_03_L008"||p.id=="A4_03_L009"){
                            Check(lastLine==(p.id.EndsWith("7")?"A4_03_L115":p.id.EndsWith("8")?"A4_03_L007":"A4_03_L008") &&
                                p.stamp.Contains("09:10") && string.IsNullOrEmpty(m.State.portrait) && m.Latest("IT_EXEC_ACK")<0,"report before record");
                        }
                    }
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
                    if(p.id=="A4_01_L002")Check(m.Latest("IT_PERM_ORDER")<0,"D20 leaked");
                    if(p.id=="A4_01_L003")Check(m.State.read.Contains("D19")&&m.Effects.Any(e=>e.asset=="sfx_wax"),"wax");
                    if(p.id=="A4_03_L007")Check(string.IsNullOrEmpty(m.State.portrait)&&m.Effects.Last().asset=="sfx_lock_iron","exit");
                    if(p.id=="A4_06_L012")Check(m.Latest("IT_LETTER_OPEN")<0,"private");
                    if(p.origin=="A5_02"&&p.type=="choice")Check(m.State.portrait==(m.GetVar("refugee_contact")=="1"?"por_risa":"por_celine"),"portrait");
                    if(p.origin=="A5_04"&&p.type=="choice")Check(m.GateMet&&m.Options.Count==1&&m.State.records[m.Latest("IT_FINAL_REPORT")].paper==m.SignedReport,"routing");
                    if(!m.GateMet)Refuse(()=>{if(p.type=="dialogue")m.Advance();else m.ChooseId(m.Options[0].id,m.Epoch);},"gate");
                    if((!string.IsNullOrEmpty(p.feedback)&&path<2)||p.id.Contains("_L1")||p.id.EndsWith("_F101")||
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
                Debug.Log($"[V041] path={path} terminal={m.Current.id} holder={m.GetVar("custody")} reply={m.GetVar("family_reply")} letter={m.GetVar("letter_custody")} aid={m.GetVar("aid_receipt")} commits={m.State.commits.Count} sounds={sounds.Count} records={m.State.records.Count}");
            }
            if(stage==4)Check(branches.Count==3&&slots.Endings.Count==3&&options.Count==55&&visited.Count==34,"coverage "+options.Count);
            Check(allSounds.Count==44 && manuscripts.Count==6 && restored.Count(id=>id.EndsWith("_F101"))==5 && restored.Count(id=>id.Contains("_L1"))==36,
                $"cue/restore coverage {allSounds.Count} {manuscripts.Count} {restored.Count(id=>id.Contains("_L1"))}");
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
            Debug.Log($"[V041] PASS anchors={allSounds.Count} restored={restored.Count} shortPapers={manuscripts.Count} stage={stage} sources={visited.Count+1} options={options.Count+1} endings={branches.Count} files={documents.Count(d=>!string.IsNullOrEmpty(d))}");
        }
    }
}
