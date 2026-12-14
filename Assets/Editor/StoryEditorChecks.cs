using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Gatekeeper.Editor.StoryEditorDocument;

namespace Gatekeeper.Editor
{
    public static class StoryEditorChecks
    {
        [MenuItem("Gatekeeper/检查剧情编辑器")]
        static void RunMenu()=>Debug.Log("[StoryEditor] Passed "+Run()+" checks");

        public static int Run()
        {
            int checks=0;
            void Test(bool ok,string message)
            {
                if(!ok)throw new InvalidOperationException("Story editor: "+message);
                checks++;
            }
            string source=File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"story.json"));
            var copy=new StoryEditorDocument(source);
            Test(copy.Validate().Count==0,"sample schema");
            Test(new StoryEditorDocument(copy.Json)[Nodes].Count==copy[Nodes].Count,"sample round trip");
            // A minimal V0.1 file without optional arrays. Only test files under Library are written.
            const string original=@"{""start"":""OLD"",""ext"":""2026-07-07T00:00:00Z"",""nodes"":[
                {""id"":""OLD"",""type"":""dialogue"",""text"":""TEST_A"",""next"":""END"",""extra"":33},
                {""id"":""END"",""type"":""ending"",""text"":""TEST_END""}]}";
            var d=new StoryEditorDocument(original);
            Test(d.Validate().Count==0 && d[Items].Count==0,"legacy import");
            var first=d.Find(Nodes,"OLD");
            d.Rename(Nodes,first,"ENTRY");
            Test(d.Start=="ENTRY","start rename");
            var inserted=d.Add(Nodes,"dialogue",first,true);
            inserted["speaker"]="TEST_NPC";inserted["text"]="测试编辑";
            Test(Read(first,"next")==Id(inserted) && Read(inserted,"next")=="END","insert dialogue");
            Test(d.Search(Nodes,"test_npc").Single()==inserted && d.Search(Nodes,"测试编辑").Count()==1,"search");
            var dup=d.Add(Nodes,"dialogue",inserted,false,true);
            Test(Id(dup)!=Id(inserted) && Read(dup,"speaker")=="TEST_NPC","duplicate");
            d.Remove(Nodes,dup,false);
            d.Remove(Nodes,inserted,true);
            Test(Read(first,"next")=="END" && d[Nodes].Count==2,"delete and splice");
            var choice=d.Add(Nodes,"choice");
            var condition=d.Add(Nodes,"condition");
            first["next"]=Id(choice);
            choice["text"]="TEST_CHOICE";Options(choice)[0]["next"]=Id(condition);
            AddOption(choice,"END");
            Options(choice)[1]["key"]="flag";Options(choice)[1]["value"]="yes";
            condition["key"]="branch";condition["value"]="A";condition["next"]="END";condition["otherwise"]="END";
            var item=d.Add(Items);item["name"]="TEST_ITEM";item["description"]="测试物品";
            item["image"]="test_img";item["next"]="END";item["openSeconds"]=.25f;item["closeSeconds"]=.18f;
            var clue=d.Add(Clues);clue["name"]="TEST_CLUE";clue["description"]="测试线索";clue["image"]="test_img";
            var unlock=d.Add(Nodes,"unlock");unlock["asset"]=Id(item);
            var investigate=d.Add(Nodes,"investigate");investigate["text"]="TEST_INSPECT";Objects(investigate).Add(Id(item));
            var collect=d.Add(Nodes,"clue");collect["asset"]=Id(clue);collect["next"]="END";
            unlock["next"]=Id(investigate);condition["next"]=Id(unlock);item["next"]=Id(collect);
            d.Rename(Items,item,"TEST_ITEM");d.Rename(Clues,clue,"TEST_CLUE");
            Test(Read(unlock,"asset")=="TEST_ITEM" && Objects(investigate)[0].ToString()=="TEST_ITEM","item references");
            Test(Read(collect,"asset")=="TEST_CLUE","clue reference");
            d.Rename(Nodes,d.Find(Nodes,"END"),"TEST_END");
            Test(Read(condition,"otherwise")=="TEST_END" && Options(choice)[1]["next"].ToString()=="TEST_END","conditional & choice targets");
            d.Rename(Nodes,collect,"DO_COLLECT");
            Test(Read(item,"next")=="DO_COLLECT","item jump");
            Test(d.Validate(_=>true).Count==0,"configured links");
            Test(d.Validate(_=>false).Count>0,"missing image");
            bool failed=false;
            try{d.Rename(Nodes,first,"TEST_CLUE");}catch(ArgumentException){failed=true;}
            Test(failed && Id(first)=="ENTRY","duplicate name blocked");

            string folder=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Library","StoryEditorChecks",Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"story.json");
            File.WriteAllText(path,original);
            first["next"]="MISSING";
            failed=false;
            try{d.Save(path,original,folder,_=>true);}catch(InvalidDataException){failed=true;}
            Test(failed && File.ReadAllText(path)==original,"broken link refused");
            first["next"]=Id(choice);
            string backup=d.Save(path,original,folder,_=>true);
            Test(File.ReadAllText(backup)==original,"backup");
            var saved=new StoryEditorDocument(File.ReadAllText(path));
            Test(saved.Validate(_=>true).Count==0,"saved file reload");
            Test(Read(saved.Root,"ext")=="2026-07-07T00:00:00Z" && saved.Find(Nodes,"ENTRY").Value<int>("extra")==33,"unrecognized fields");
            Test(saved.Find(Items,"TEST_ITEM").Value<float>("openSeconds")==.25f,"animation fields");
            failed=false;
            try{d.Save(path,original,folder,_=>true);}catch(IOException){failed=true;}
            Test(failed && File.ReadAllText(path)==saved.Json,"external edit conflict");

            var view=ScriptableObject.CreateInstance<StoryEditorWindow>();
            try
            {
                view.CheckEditorLayout(new StoryEditorDocument(source),Test);
                view.CheckSourceSwitch(Test);
            }
            finally { view.DiscardChanges();UnityEngine.Object.DestroyImmediate(view); }
            return checks;
        }
    }

    public sealed partial class StoryEditorWindow
    {
        internal void CheckSourceSwitch(Action<bool,string> test)
        {
            Reload(false);
            test(doc.Start=="ACT_01" && FileName=="formal.json","formal file");
            for(int i=1;i<=5;i++)
            {
                string id=$"ACT_{i:00}";
                Go(Nodes,id);
                test(Id(current)==id && rootVisualElement.Query<Button>().ToList().Any(b=>b.text==id),"act button "+id);
            }
            AddRow(true,false);
            SwitchStory();
            test(!sample && hasUnsavedChanges,"keep dirty draft");
            Reload();
            SwitchStory();
            test(sample && doc.Start=="TEST_HALL" && FileName=="story.json" && undo.Count==0,"sample and undo isolation");
            SwitchStory();
            test(!sample && doc.Start=="ACT_01","return to formal");
        }

        // No Show(), Play Mode, real save, or project change. Exercise the same controls and history.
        internal void CheckEditorLayout(StoryEditorDocument data,Action<bool,string> test)
        {
            doc=data;baseline=doc.Json;selection=0;kind=Nodes;LayoutWindow();
            test(rootVisualElement.Q<TextField>()!=null && list.childCount>0,"window controls");
            foreach(var type in EventLabels.Keys)
            {
                var n=doc.Add(Nodes,type);
                selection=doc[Nodes].IndexOf(n);
                FocusSelection();
                test(form.Q<DropdownField>()!=null && current==n,"inspector "+type);
            }
            foreach(string section in new[]{Items,Clues})
            {
                doc.Add(section);Switch(section,doc[section].Count-1);
                test(form.Q<TextField>()!=null && current!=null,"form "+section);
            }
            Switch(Nodes,0);
            int count=doc[Nodes].Count;
            AddRow(true,false);test(doc[Nodes].Count==count+1,"UI duplicate");
            Restore(undo,redo);test(doc[Nodes].Count==count,"undo");
            Restore(redo,undo);test(doc[Nodes].Count==count+1,"redo");
        }
    }
}
