using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using static Gatekeeper.Editor.StoryEditorDocument;

namespace Gatekeeper.Editor
{
    public static class FormalChecks
    {
        // Logical IDs are production metadata. The existing player still loads the actual resource key.
        internal static void CheckBindings(string json)
        {
            var path=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Design","素材登记表.json");
            var register=JArray.Parse(File.ReadAllText(path)).Children<JObject>().ToDictionary(Id);
            var used=new HashSet<string>();
            var doc=new StoryEditorDocument(json);
            void CheckAsset(JObject row,string prefix,string field)
            {
                string key=Read(row,field), id=Read(row,"resourceId");
                bool art=prefix=="BG" || prefix=="POR" || prefix=="OBJ";
                string folder=art?"Art/":"Audio/", ext=art?".png":".wav";
                string expected=folder+key+ext;
                if(!Regex.IsMatch(id,"^"+prefix+"_[A-Z0-9]+(_[A-Z0-9]+)*$") ||
                   !register.TryGetValue(id,out var asset) ||
                   Read(asset,"target")!=folder+id.ToLowerInvariant()+ext ||
                   expected!=Read(asset,"placeholder") && expected!=Read(asset,"target") ||
                   !File.Exists(Path.Combine(Application.dataPath,"Resources",expected)))
                    throw new InvalidDataException("素材登记与绑定不一致  "+Id(row)+"  "+id+"  "+expected);
                used.Add(id);
            }
            foreach(var row in doc.Rows(Items).Concat(doc.Rows(Clues)))CheckAsset(row,"OBJ","image");
            foreach(var row in doc.Rows(Nodes))
            {
                if(Read(row,"asset")=="")continue;
                switch(TypeOf(row))
                {
                    case "background": case "crossfade": CheckAsset(row,"BG","asset");break;
                    case "portrait": CheckAsset(row,"POR","asset");break;
                    case "music": CheckAsset(row,"BGM","asset");break;
                    case "ambience": CheckAsset(row,"AMB","asset");break;
                    case "sound": CheckAsset(row,"SFX","asset");break;
                }
            }
            if(!used.SetEquals(register.Keys))
                throw new InvalidDataException("有未绑定的登记项  "+string.Join(", ",register.Keys.Except(used)));
            Debug.Log("[Formal] Resource register matched "+used.Count+" IDs.");
        }

        [MenuItem("Gatekeeper/检查五幕骨架")]
        public static void Run()
        {
            int count=0;
            void Check(bool ok,string where)
            {
                if(!ok)throw new InvalidDataException("五幕检查失败  "+where);
                count++;
            }
            string json=File.ReadAllText(Path.Combine(Application.streamingAssetsPath,GatekeeperGame.FormalFile));
            var doc=new StoryEditorDocument(json);
            Check(doc.Validate().Count==0 && doc.Start=="ACT_01","start and links");
            CheckBindings(json);
            foreach(var field in doc.Root.Descendants().OfType<JProperty>()
                .Where(p=>new[]{"name","text","speaker","description"}.Contains(p.Name)))
                Check(field.Value.ToString().StartsWith("【占位】"),field.Path);
            Check(!json.Contains("TEST_") && doc.Rows(Nodes).Single(n=>TypeOf(n)=="ending").Value<string>("id")=="ACT_05_EXIT",
                "separate content, single preview stop");
            var stages=new[]{"DUSK","NIGHT","NIGHT","DAWN","EPILOGUE"};
            for(int i=1;i<=5;i++)
            {
                string act=$"ACT_{i:00}";
                var preview=new NarrativeManager(json);
                preview.DebugJump(act);
                Check(preview.Current.id==act+"_DIALOGUE" && preview.State.consumed.Count==i-1,
                    act+" preview with earlier events");
                Check(Read(doc.Find(Nodes,act),"resourceId")=="BG_GATEHOUSE_"+stages[i-1],act+" variant");
                Check(TypeOf(doc.Find(Nodes,act+"_EXIT"))==(i==5?"ending":"jump"),act+" exit");
            }
            var story=new NarrativeManager(json);
            for(int mask=0;mask<32;mask++)
            {
                story.Start();
                for(int i=1;i<=5;i++)
                {
                    string act=$"ACT_{i:00}", item=$"ITEM_{i:00}_01";
                    int option=(mask>>(i-1))&1;
                    string route=option==0?"A":"B";
                    Check(story.Current.id==act+"_DIALOGUE" && story.State.portrait!="" &&
                        story.State.ambience!="" && story.State.music!="",act+" scene");
                    story.Advance();
                    Check(story.Current.id==act+"_INVESTIGATE" && story.Hotspots.Single().id==item,act+" hotspot");
                    story.Inspect(item);
                    Check(story.Current.id==act+"_CHOICE" && story.Options.Count==2,act+" choice");
                    story.Choose(option);
                    Check(story.Current.id==act+"_"+route && story.GetVar($"act_{i:00}_route")==route,act+" condition");
                    story.Restore(JsonUtility.FromJson<StoryState>(JsonUtility.ToJson(story.State)));
                    Check(story.Effects.Count==0 && story.State.consumed.Count==i,act+" restore");
                    story.Advance();
                }
                Check(story.Current.id=="ACT_05_EXIT" && story.State.endings.Single()=="ACT_05_EXIT","route "+mask);
            }
            Debug.Log($"[Formal] PASS {count} checks, 5 previews and 32 complete paths.");
        }
    }
}
