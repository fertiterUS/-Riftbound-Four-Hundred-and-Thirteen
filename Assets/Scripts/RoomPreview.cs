using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Mark = Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    // Uses the title screen's resource catalogue, never starts or advances a story.
    public sealed partial class GatekeeperGame
    {
        static readonly string[] names = { "无", "赛琳", "玛蕾", "诺尔", "芮莎", "朵娜", "奥伦" };
        static readonly string[] lightNames = { "晨间", "阴天", "夜间", "尾声" };
        static readonly float[] previewLamp = { .16f, .12f, .48f, .16f };
        static readonly string[] deskNames = { "空桌", "交班簿", "密封信", "拆封信", "交班物件", "附卷四件" };
        static readonly string[][] samples = {
            Array.Empty<string>(), new[]{"IT_DUTY"}, new[]{"IT_LETTER_SEALED"}, new[]{"IT_LETTER_OPEN"},
            new[]{"IT_DUTY","IT_HOME_NOTE","IT_CUP"},
            new[]{"IT_PACKET_LIST","IT_BASE_EXTRACT","IT_SETTLEMENT_ACK","IT_WITNESS"}
        };
        bool previewingArt;
        RectTransform previewPanel, guides;
        int primaryPerson, secondPerson, weatherIndex, deskIndex;
        readonly RectTransform[] lightTabs = new RectTransform[4];
        readonly TextMeshProUGUI[] readouts = new TextMeshProUGUI[3];
        TextMeshProUGUI artSource;

        void BuildArtPreview()
        {
            var r = previewPanel = Box(stage,"RoomPreview",0,720,1920,360);
            Fill(r,"Ground",0,0,1920,360,ink);
            DeskBand(r);
            Label(r,"Title","值守室",85,46,167,70,40,soot,TextAlignmentOptions.Left,8);
            Btn(r,"Props","道具图录",255,52,149,62,()=>ShowProof(1),false,26);
            Btn(r,"Papers","文书样张",421,52,150,62,()=>ShowProof(3),false,26);
            for(int i=0;i<4;i++)
            {
                int selected=i;
                lightTabs[i]=Btn(r,"Light"+i,lightNames[i],606+202*i,52,182,62,()=>
                    {weatherIndex=selected;RenderPreview();},false,27).transform as RectTransform;
            }
            Btn(r,"Return","返回标题   Esc",1552,52,272,62,LeavePreview,false,25,Mark.Back);
            Fill(r,"Divider",93,139,1730,1,A(lapis,.55f));
            string[] roles={"人物一","人物二","桌面"};
            for(int i=0;i<3;i++)
            {
                int index=i;
                float x=96+i*595;
                Label(r,"Role"+i,roles[i],x,168,120,65,25,sepia,TextAlignmentOptions.Left,5);
                Btn(r,"Prev"+i,"<",x+132,168,74,65,()=>Cycle(index,-1),false,29);
                readouts[i]=Label(r,"Value"+i,"",x+206,168,256,65,31,soot);
                Btn(r,"Next"+i,">",x+462,168,74,65,()=>Cycle(index,1),false,29);
            }
            artSource=Label(r,"Source","",96,256,955,48,22,sepia,TextAlignmentOptions.Left,2);
            Btn(r,"Reload","重载素材  F5",1060,254,210,53,ReloadProof,false,23);
            guides=Box(play,"ArtGuides",0,0,1920,720);
            Fill(guides,"Desk",0,RoomArt.DeskEdge-1,1920,2,A(gilt,.92f));
            Fill(guides,"Center",959,0,2,720,A(bone,.64f));
            Fill(guides,"Legend",40,518,331,51,A(ink,.94f));
            Label(guides,"Edge","桌沿   Y 575    /    中线   X 960",40,518,331,51,22,bone);
            guides.gameObject.SetActive(false);
            Btn(r,"Guides","构图线",1300,254,182,53,()=>guides.gameObject.SetActive(!guides.gameObject.activeSelf),false,23);
            Btn(r,"Empty","清空人物与道具",1505,254,316,53,()=>
                {primaryPerson=secondPerson=deskIndex=0;RenderPreview();},false,23);
        }

        void OpenArtPreview()
        {
            if(!Official || previewingArt || !menu.gameObject.activeSelf || overlay.gameObject.activeSelf || InTransition)return;
            #if UNITY_EDITOR || DEBUG
            if(workshop && workshop.gameObject.activeSelf)return;
            if(tools)tools.gameObject.SetActive(false);
            #endif
            if(!previewPanel)BuildArtPreview();
            previewingArt=true;
            menu.gameObject.SetActive(false);
            play.gameObject.SetActive(true);
            page.gameObject.SetActive(false);
            toast.gameObject.SetActive(false);
            previewPanel.gameObject.SetActive(true);
            ClearRows(regions);
            scenery.localScale=Vector3.one;
            scenery.anchoredPosition=restPoint;
            SetArt(backdrop,"hall");
            SetArt(incoming,null);
            RenderPreview();
        }

        void Cycle(int slot,int delta)
        {
            int n=names.Length;
            if(slot==2)deskIndex=(deskIndex+delta+samples.Length)%samples.Length;
            else if(slot==0)
            {
                do {primaryPerson=(primaryPerson+delta+n)%n;} while(primaryPerson!=0 && primaryPerson==secondPerson);
            }
            else
            {
                do {secondPerson=(secondPerson+delta+n)%n;} while(secondPerson!=0 && secondPerson==primaryPerson);
            }
            RenderPreview();
        }

        void RenderPreview()
        {
            if(proofMode!=0){ShowProof(proofMode);return;}
            bool pair=primaryPerson!=0 && secondPerson!=0;
            Pose(actor,RoomArt.People[primaryPerson],pair?676:960);
            Pose(partner,RoomArt.People[secondPerson],pair?1244:960);
            DressDesk(samples[deskIndex]);
            var mood=(RoomArt.Light)weatherIndex;
            SetRoomLight(RoomArt.Grade(mood,0),previewLamp[weatherIndex],0);
            for(int i=0;i<lightTabs.Length;i++)
            {
                bool selected=weatherIndex==i;
                var tab=lightTabs[i];
                tab.Find("Base").GetComponent<UnityEngine.UI.Image>().color=Color.clear;
                var edge=tab.Find("Edge").GetComponent<Filigree>();
                edge.highlight=selected;
                edge.Refresh();
                var tint=tab.Find("Pigment").GetComponent<UnityEngine.UI.RawImage>();
                tint.color=selected?wax:Hex("875922");
                tint.canvasRenderer.SetAlpha(selected?1:.105f);
                tab.Find("Edge").GetComponent<Filigree>().color=selected?gilt:A(lapis,.55f);
                tab.Find("Caption").GetComponent<TextMeshProUGUI>().color=selected?bone:soot;
            }
            readouts[0].text=names[primaryPerson];
            readouts[1].text=names[secondPerson];
            readouts[2].text=deskNames[deskIndex];
            var bg=backdrop.texture;
            string source=bg.name=="BG_ROOM"?"BG_ROOM":"背景占位";
            bool placeholder=(actor.enabled && actor.texture.name.StartsWith("por_",StringComparison.Ordinal)) ||
                (partner.enabled && partner.texture.name.StartsWith("por_",StringComparison.Ordinal));
            bool external=RoomArt.External(bg) || RoomArt.External(actor.texture) || RoomArt.External(partner.texture);
            foreach(var prop in foreground.GetComponentsInChildren<UnityEngine.UI.RawImage>())
            {
                placeholder|=prop.texture.name=="book" || prop.texture.name=="letter";
                external|=RoomArt.External(prop.texture);
            }
            artSource.text=source+"  "+bg.width+"×"+bg.height+"   /   场景 1920×720   /   1–4 光照"+
                (external?"   /   外置素材":"")+(placeholder?"   /   含占位素材":"");
        }

        void LeavePreview()
        {
            previewingArt=false;
            CloseProof();
            guides.gameObject.SetActive(false);
            previewPanel.gameObject.SetActive(false);
            partner.enabled=false;
            SetArt(actor,null);
            ClearRows(foreground);
            play.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            #if UNITY_EDITOR || DEBUG
            if(tools)tools.gameObject.SetActive(true);
            #endif
        }

        bool TickArtPreview()
        {
            var k=Keyboard.current;
            if(!previewingArt)
            {
                if(k?.f6Key.wasPressedThisFrame==true)OpenArtPreview();
                return previewingArt;
            }
            TickAtmosphere();
            if(k==null)return true;
            if(k.escapeKey.wasPressedThisFrame || k.f6Key.wasPressedThisFrame)LeavePreview();
            else if(k.f5Key.wasPressedThisFrame)ReloadProof();
            else if(proofMode!=3)for(int i=0;i<4;i++)
                if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame){weatherIndex=i;RenderPreview();break;}
            return true;
        }
    }
}
