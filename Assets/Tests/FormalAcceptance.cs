#if UNITY_EDITOR || GK_ACCEPTANCE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        string PreviewAct
        {
            get
            {
                var args=Environment.GetCommandLineArgs();
                return args[Array.IndexOf(args,"-test-act")+1];
            }
        }

        #if UNITY_EDITOR
        IEnumerator ActPreviewChecks()
        {
            yield return Ready();
            int number=int.Parse(PreviewAct.Substring(4));
            Check(Node==PreviewAct+"_DIALOGUE","Direct preview "+PreviewAct);
            Check(Story.State.consumed.Count==number-1 && Story.State.variables.Count==number-1,"Prior acts reconstructed");
            Check(Story.State.background=="hall" && Story.State.portrait=="figure","Preview art");
            Check(Story.State.music=="music" && Story.State.ambience=="wind","Preview audio");
            CheckLight();
            yield return Until(PreviewAct+"_INVESTIGATE");
            Check(Story.Hotspots.Single().id==$"ITEM_{number:00}_01","Preview investigation");
        }
        #endif

        IEnumerator FormalPlay()
        {
            yield return Ready();
            string LabelAt(string path)=>Find(path).GetComponent<TMP_Text>().text;
            string title=LabelAt(menu+"GameTitle")+"："+LabelAt(menu+"Subtitle");
            string english=LabelAt(menu+"English");
            Check(title=="断界：四百与十三" && english=="Fractured Realm: The Four Hundred and the Thirteen","Both titles");
            Check(LabelAt(menu+"Version").Contains("V0.3-A"),"Stage version");
            Check(!Find(menu+"Continue").GetComponent<Button>().interactable,"Fresh formal shelf");
            string formal=game.StoragePath, sampleRoot=Directory.GetParent(formal).FullName;
            var oldFiles=Directory.Exists(sampleRoot)?Directory.GetFiles(sampleRoot).ToDictionary(p=>p,File.ReadAllText):
                new System.Collections.Generic.Dictionary<string,string>();
            if(Flag("-from-v02"))Check(oldFiles.ContainsKey(Path.Combine(sampleRoot,"slot3.json")),"Real V0.2 slot exists");
            yield return Shot("F00-menu");
            yield return Tap(menu+"Credits");
            var credits=LabelAt(win+"Credits");
            Check(credits.Contains(title) && credits.Contains(english),"Credits titles");
            yield return Shot("F00-credits");
            yield return Tap(win+"Return");
            yield return Tap(menu+"New");yield return Ready();
            for(int i=1;i<=5;i++)
            {
                string act=$"ACT_{i:00}", item=$"ITEM_{i:00}_01";
                Check(Node==act+"_DIALOGUE" && Story.State.portrait=="figure",act+" entry");
                Check(LabelAt(ui+"Body").StartsWith("【占位】"),"Placeholder visible");
                CheckLight();
                yield return Tap(ui+"Advance");
                Check(Node==act+"_DIALOGUE","Reveal "+act);
                yield return Shot("F0"+i+"-entry");
                yield return Until(act+"_INVESTIGATE");
                if(i==1)
                {
                    yield return Shot("F01-investigation");
                    yield return Tap(world+"Hotspots/"+item);
                    yield return Tap(win+"Close");yield return Ready();
                    Check(Story.State.consumed.Count==0,"Cancel formal inspection");
                }
                yield return Tap(world+"Hotspots/"+item+"/Inspect");
                if(i==1)yield return Shot("F01-item");
                yield return Tap(win+"Collect");yield return Ready();
                Check(Node==act+"_CHOICE" && Story.State.consumed.Count==i && Story.Options.Count==2,act+" choice");
                if(i==1)yield return Shot("F01-choice");
                if(i==3)
                {
                    string saved=JsonUtility.ToJson(Story.State);
                    yield return Tap(ui+"Pause");yield return Tap(win+"Save");yield return Tap(win+"Slot3");
                    yield return Tap(win+"Home");
                    yield return Tap(menu+"SwitchStory");
                    Check(Path.GetFullPath(game.StoragePath)==sampleRoot,"Original save directory "+game.StoragePath+" -> "+sampleRoot);
                    Check(LabelAt(menu+"Version").Contains("V0.2"),"V0.2 menu");
                    Check(Find(menu+"Continue").GetComponent<Button>().interactable==oldFiles.ContainsKey(Path.Combine(sampleRoot,"auto.json")),"Sample has its own progress");
                    yield return Tap(menu+"SwitchStory");
                    yield return Tap(menu+"Continue");yield return Ready();
                    Check(JsonUtility.ToJson(Story.State)==saved && game.StoragePath==formal,"Formal resume");
                    yield return Tap(ui+"Pause");yield return Tap(win+"Load");yield return Tap(win+"Slot3");yield return Ready();
                    Check(JsonUtility.ToJson(Story.State)==saved && Story.Effects.Count==0,"Formal slot 03 restored");
                }
                int index=(i-1)%2;
                yield return Tap(ui+"ChoicesAndItems/Choice"+index);yield return Ready();
                Check(Node==act+(index==0?"_A":"_B"),act+" condition");
                yield return Until(i==5?"ACT_05_EXIT":$"ACT_{i+1:00}_DIALOGUE");
            }
            Check(LabelAt(win+"Title").Contains("预览结束"),"Preview stop");
            Check(!stage.Find("Narrative/Page").gameObject.activeSelf,"No stale page behind preview stop");
            yield return Shot("F05-exit");
            yield return Tap(win+"Home");
            Check(Find(menu+"Continue").GetComponent<Button>().interactable,"Formal return");
            yield return Tap(menu+"Continue");yield return Ready();
            Check(Node=="ACT_05_EXIT" && LabelAt(win+"Title").Contains("预览结束"),"Resume preview stop");
            yield return Tap(win+"Home");
            yield return Tap(menu+"Archive");yield return Tap(win+"Slot3");yield return Ready();
            Check(Node=="ACT_03_CHOICE" && Find(ui+"ChoicesAndItems/Choice0"),"Restore playable page after stop");
            yield return Tap(ui+"Pause");yield return Tap(win+"Home");
            Check(oldFiles.Count==Directory.GetFiles(sampleRoot).Length &&
                oldFiles.All(pair=>File.ReadAllText(pair.Key)==pair.Value),"No writes to sample save files");
            Check(File.Exists(Path.Combine(formal,"slot3.json")) && File.Exists(Path.Combine(formal,"auto.json")),"Formal files isolated");
        }
    }
}
#endif
