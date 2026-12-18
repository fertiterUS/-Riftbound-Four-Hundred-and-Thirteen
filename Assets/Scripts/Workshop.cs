#if UNITY_EDITOR || DEBUG
using System;
using System.Linq;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Mark=Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    // This file, its UI, and the corresponding jump/edit methods are absent from retail players.
    public sealed partial class GatekeeperGame
    {
        RectTransform tools, workshop, nodeRows, stateRows;
        TextMeshProUGUI currentNode, toolStatus;
        TMP_InputField nodeSearch, variable, newValue;
        int nodeOffset,stateOffset;
        bool lastTransition;
        string lastNode;

        void BuildWorkshop()
        {
            tools=Box(stage,"Development");
            Btn(tools,"Toggle","调试  F2",893,20,150,57,ToggleWorkshop,false,23,null,Finish.Tool);
            workshop=Fill(tools,"Inspector",0,0,1920,1080,A(ink,.74f),true).rectTransform;
            var r=Fill(workshop,"Desk",305,102,1310,876,ink,true).rectTransform;
            Skin(r,1310,876);
            Label(r,"Title","剧情调试",46,32,230,65,36,rubric,TextAlignmentOptions.Left,6);
            currentNode=Label(r,"Current","",280,34,785,61,26,soot,TextAlignmentOptions.Left);
            Btn(r,"Return","关闭  F2",1091,34,167,58,ToggleWorkshop,false,23);
            Fill(r,"Rule",48,115,1214,2,A(lapis,.66f));
            Fill(r,"Divider",654,140,1,542,A(lapis,.55f));
            Label(r,"Target","跳转到剧情节点",50,133,554,52,27,rubric,TextAlignmentOptions.Left);
            nodeSearch=EditField(r,"NodeInput","输入 ID 筛选，或在下方选取",50,199,432);
            nodeSearch.onValueChanged.AddListener(_=>{nodeOffset=0;RefreshIds();});
            Btn(r,"Jump","跳转",498,199,111,58,()=>JumpForPreview(nodeSearch.text.Trim()),true,24);
            nodeRows=Box(r,"NodeRows",50,275,563,345);
            Btn(r,"Earlier","上一页",50,625,175,54,()=>{nodeOffset=Mathf.Max(0,nodeOffset-6);RefreshIds();},false,23);
            Btn(r,"Later","下一页",434,625,175,54,()=>{nodeOffset+=6;RefreshIds();},false,23);
            Label(r,"Properties","变量与已收集线索",695,133,550,52,27,rubric,TextAlignmentOptions.Left);
            variable=EditField(r,"Key","变量名",695,199,215);
            newValue=EditField(r,"Value","值",923,199,198);
            Btn(r,"Set","写入",1134,199,122,58,SetVariable,true,24);
            stateRows=Box(r,"StateRows",695,275,561,344);
            Btn(r,"Previous","上一页",695,625,175,54,()=>{stateOffset=Mathf.Max(0,stateOffset-6);RefreshState();},false,23);
            Btn(r,"More","下一页",1081,625,175,54,()=>{stateOffset+=6;RefreshState();},false,23);
            toolStatus=Label(r,"Info","调试进度独立保存。更改变量后将重新计算选项。",50,699,1200,61,24,sepia);
            Btn(r,"Reset","从头测试",263,773,331,66,ResetPreview,false,26);
            Btn(r,"Skip","跳过演出  F8",716,773,331,66,SkipCue,true,26);
            workshop.gameObject.SetActive(false);
        }

        TMP_InputField EditField(Transform parent,string id,string hint,float x,float y,float w)
        {
            var bg=Fill(parent,id,x,y,w,58,Hex("D3B991"),true);
            var view=Box(bg.transform,"View",12,3,w-24,52);
            Part<RectMask2D>(view);
            var content=Label(view,"Text","",0,0,w-24,52,24,soot,TextAlignmentOptions.Left);
            content.enableAutoSizing=false;
            content.textWrappingMode=TextWrappingModes.NoWrap;
            content.overflowMode=TextOverflowModes.Overflow;
            var ghost=Label(view,"Hint",hint,0,0,w-24,52,22,sepia,TextAlignmentOptions.Left);
            var input=Part<TMP_InputField>(bg);
            input.textViewport=view;input.textComponent=content;input.placeholder=ghost;
            input.targetGraphic=bg;input.richText=false;input.customCaretColor=true;input.caretColor=rubric;
            input.characterLimit=192;input.navigation=new Navigation {mode=Navigation.Mode.None};
            return input;
        }

        void ToggleWorkshop()
        {
            DropFocus();
            workshop.gameObject.SetActive(!workshop.gameObject.activeSelf);
            if(!workshop.gameObject.activeSelf)return;
            lastTransition=InTransition;
            lastNode=story.State?.node;
            toolStatus.text="调试进度独立保存。点击变量可编辑，点击节点可直接开测。";
            RefreshIds();RefreshState();
        }

        bool TickWorkshop()
        {
            if(!tools)return false;
            var keyboard=Keyboard.current;
            if(keyboard?.f2Key.wasPressedThisFrame==true)ToggleWorkshop();
            if(keyboard?.f8Key.wasPressedThisFrame==true)SkipCue();
            if(!workshop.gameObject.activeSelf)return false;
            if(keyboard?.escapeKey.wasPressedThisFrame==true)ToggleWorkshop();
            if(lastTransition!=InTransition || lastNode!=story.State?.node)
            {
                lastTransition=InTransition;lastNode=story.State?.node;
                RefreshState();
            }
            return true;
        }

        void RefreshIds()
        {
            var ids=story.DebugIds.Where(s=>s.IndexOf(nodeSearch.text.Trim(),StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            nodeOffset=Mathf.Min(nodeOffset,Mathf.Max(0,(ids.Length-1)/6*6));
            ClearRows(nodeRows);
            for(int i=nodeOffset;i<Mathf.Min(ids.Length,nodeOffset+6);i++)
            {
                string id=ids[i];
                Btn(nodeRows,"Row"+i,id,0,(i-nodeOffset)*57,559,49,()=>JumpForPreview(id),false,22);
            }
            Label(nodeRows,"Matches",ids.Length+" 个节点",171,350,215,54,22,sepia);
        }

        void RefreshState()
        {
            ClearRows(stateRows);
            var s=story.State;
            currentNode.text="当前节点    "+(s?.node??"未开始")+(InTransition?"    ·    演出中":"");
            if(s==null)return;
            int total=s.variables.Count+s.clues.Count;
            stateOffset=Mathf.Min(stateOffset,Mathf.Max(0,(total-1)/6*6));
            for(int i=stateOffset;i<Mathf.Min(total,stateOffset+6);i++)
            {
                int y=(i-stateOffset)*57;
                if(i<s.variables.Count)
                {
                    var v=s.variables[i];
                    Btn(stateRows,"Variable"+i,v.key+"   =   "+v.value,0,y,560,49,()=>
                        {variable.text=v.key;newValue.text=v.value;},false,22);
                }
                else
                {
                    string id=s.clues[i-s.variables.Count];
                    Label(stateRows,"Clue"+i,"线索    "+id+"    "+story.GetClue(id).name,0,y,560,49,23,rubric);
                }
            }
            Label(stateRows,"Count",s.variables.Count+" 变量   "+s.clues.Count+" 线索",172,350,219,54,21,sepia);
        }

        bool ReadyForChanges()
        {
            if(!InTransition)return true;
            toolStatus.text="演出进行中，可以按 F8 跳过，再修改进度。";
            return false;
        }

        void SetVariable()
        {
            if(!ReadyForChanges())return;
            try
            {
                story.DebugSet(variable.text.Trim(),newValue.text);
                saves.Save(0,story.State);
                if(Official)RefreshDesk();
                else if(story.Current.type=="choice")Options(0);
                RefreshState();
                toolStatus.text="已更新变量    "+variable.text;
            }
            catch(Exception e){toolStatus.text=e.Message;}
        }

        void JumpForPreview(string id)
        {
            if(!ReadyForChanges())return;
            try
            {
                story.DebugJump(id);
                Mix(preferences);
                workshop.gameObject.SetActive(false);
                autoplay=false;
                ApplyState(story.DebugBefore,0);
                Run(null);
            }
            catch(Exception e)
            {
                if(!workshop.gameObject.activeSelf)ToggleWorkshop();
                toolStatus.text=e.Message;
            }
        }

        void ResetPreview()
        {
            if(!ReadyForChanges())return;
            workshop.gameObject.SetActive(false);
            Mix(preferences);
            // Clear current-run variables and clues. Leave manual checkpoints and profile unlocks intact.
            Begin();
        }

        void SkipCue()
        {
            if(InTransition)skipRequested=true;
            if(workshop.gameObject.activeSelf)ToggleWorkshop();
        }
    }
}
#endif
