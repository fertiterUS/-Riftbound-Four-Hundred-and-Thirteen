using System;
using System.Linq;
using TMPro;
using UnityEngine;
using Mark = Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        // All proof controls live outside Narrative/Page. No archive entries or test entries are opened.
        RectTransform proofs;
        int proofMode, propIndex, stockIndex, proofLeaf, sealIndex=1;
        bool proofLarge;
        string[] proofKeys;
        readonly Material[] comparisons=new Material[3];
        static readonly string[] front={
            "IT_CUP","IT_TAGS","IT_HOME_LUNCH","IT_DUTY",
            "IT_LETTER_SEALED","IT_LETTER_OPEN","IT_CHAIR_SKETCH","IT_CHAIR_FIXED",
            "IT_TEMP_ORDER","IT_PERM_ORDER","IT_PAY_RECEIPT","IT_PACKET_LIST"
        };
        // Neutral typesetting copy. Deliberately unrelated to any story, signature or outcome.
        static readonly string[] samplesText={
            "排版样张    /    长文与行距\n\n"+
            "先看整张纸的明暗，再沿左侧页边逐行读到最下方。\n"+
            "纸面保留细小的纤维与自然的磨痕，字迹应当比这些纹理更醒目。\n"+
            "换到大字时，每一行仍会从同一个位置开始，段落之间留有空行。\n"+
            "请留意这一行的末尾，检查句号是否完整显示在正文与右侧印记栏之间。\n"+
            "字形对照　春夏秋冬，东西南北。\n"+
            "数字对照　0123456789　　08:20　　17:40\n"+
            "标点对照　“引号”与《书名》，以及问号和感叹号。\n"+
            "这里是本页的最后一行，可翻页核对续页的位置。",
            "排版样张    /    续页与落款\n\n"+
            "翻到这一页时，底纸、字级和右侧印记应当与前一页一致。\n"+
            "切换纸张，可以比较细密的纸纹、浅色折痕和凭据联的分隔线。\n"+
            "再翻回上一页，检查长行末尾的标点和页码。\n\n"+
            "署名：排版示例"
        };

        void ReloadProof()
        {
            RoomArt.Reload();
            SetArt(backdrop,"hall");
            RenderPreview();
        }

        void CloseProof()
        {
            proofMode=0;
            if(!proofs)return;
            proofs.gameObject.SetActive(false);
            ClearRows(proofs);
        }

        void BackToRoom()
        {
            CloseProof();
            previewPanel.gameObject.SetActive(true);
            RenderPreview();
        }

        void ShowProof(int mode)
        {
            if(!previewingArt)return;
            proofMode=mode;
            if(proofKeys==null)proofKeys=front.Concat(story.Campaign.objects.Select(o=>o.id).Except(front)).ToArray();
            if(!proofs)proofs=Box(stage,"ArtProofs");
            ClearRows(proofs);
            proofs.gameObject.SetActive(true);
            previewPanel.gameObject.SetActive(false);
            guides.gameObject.SetActive(false);
            actor.enabled=false;
            partner.enabled=false;
            actor.texture=partner.texture=null;
            SetRoomLight(RoomArt.Grade((RoomArt.Light)weatherIndex,0),previewLamp[weatherIndex],0);
            var bar=Box(proofs,"Bar",0,720,1920,360);
            Fill(bar,"Ground",0,0,1920,360,ink);
            Fill(bar,"Line",0,0,1920,2,brass);
            Sign(bar,"Trim",Mark.Frame,30,17,1860,318,A(brass,.65f));
            string caption=mode==3?"文书样张":mode==2?"光照对照":"道具图录";
            Label(bar,"Title",caption,86,42,280,74,41,ivory,TextAlignmentOptions.Left,9);
            Btn(bar,"Desk","值守室",1477,46,160,66,BackToRoom,false,26);
            Btn(bar,"Exit","退出   Esc",1656,46,166,66,LeavePreview,false,25);
            Fill(bar,"Rule",90,140,1730,1,A(brass,.50f));
            Btn(bar,"Other",mode==3?"道具图录":"文书样张",1477,253,165,54,()=>ShowProof(mode==3?1:3),false,23);
            Btn(bar,"Reload","重载   F5",1656,253,166,54,ReloadProof,false,23);
            if(mode==3) PaperProof(bar);
            else PropProof(bar,mode==2);
        }

        void PropProof(RectTransform bar,bool compare)
        {
            int group=propIndex/4;
            int length=proofKeys.Length,groups=(length+3)/4;
            string[] ids=compare?new[]{proofKeys[propIndex]}:proofKeys.Skip(group*4).Take(4).ToArray();
            DressDesk(ids);
            for(int i=0;i<4;i++)
            {
                int v=i;
                Btn(bar,"Light"+i,lightNames[i],476+i*221,47,198,64,()=>
                    { weatherIndex=v;ShowProof(proofMode); },i==weatherIndex,27);
            }
            var frame=Box(proofs,"Gallery",133,53,1654,446);
            Fill(frame,"Ground",0,0,1654,446,A(Hex("161310"),.965f));
            Sign(frame,"Trim",Mark.Frame,0,0,1654,446,brass);
            int columns=compare?3:ids.Length;
            float step=1600f/columns;
            for(int i=0;i<columns;i++)
            {
                int pick=group*4+i;
                string key=ids[compare?0:i];
                var tex=RoomArt.Lookup(story.ObjectFor(key).image,key);
                var tile=Box(frame,"Slot"+i,27+step*i,22,step,403);
                if(i>0) Fill(tile,"Stroke",0,42,1,316,A(brass,.44f));
                Sign(tile,"Glow",Mark.Glow,8,7,step-16,312,A(Hex("856347"),.37f));
                var pic=Plate(tile,"Art",tex,30,18,step-60,266);
                if(compare)
                {
                    if(!comparisons[i])comparisons[i]=new Material(roomMaterials[2]){hideFlags=HideFlags.DontSave};
                    var mat=comparisons[i];
                    mat.SetVector("_Grade",RoomArt.Grade((RoomArt.Light)i,0));
                    mat.SetFloat("_Lamp",previewLamp[i]);
                    mat.SetFloat("_Dim",0);
                    pic.material=mat;
                }
                else pic.material=roomMaterials[2];
                string idLabel=compare?lightNames[i]:key;
                Label(tile,"Key",idLabel,9,298,step-18,50,compare?30:24,gold);
                Label(tile,"Status",ArtName(key)+"   ·   "+RoomArt.Source(key,tex),12,351,step-24,39,22,dim);
                if(!compare)
                {
                    var hit=Fill(tile,"Compare",0,0,step,403,Color.clear);
                    Click(hit,()=>{propIndex=pick;ShowProof(2);},false);
                }
            }
            void Move(int delta)
            {
                propIndex=compare?(propIndex+delta+length)%length:((group+delta+groups)%groups)*4;
                ShowProof(proofMode);
            }
            Btn(bar,"Prev","<",93,163,95,66,()=>Move(-1));
            Btn(bar,"Next",">",556,163,95,66,()=>Move(1));
            string counter=compare?"物件   "+(propIndex+1)+"   /   "+length:"图录   "+(group+1)+"   /   "+groups;
            Label(bar,"Counter",counter,200,163,343,66,29,ivory);
            Btn(bar,"Compare",compare?"返回图录":"三种光照对照",720,163,292,66,()=>ShowProof(compare?1:2),true,26);
            if(!compare)
                Label(bar,"Count","共 "+length+" 个物件    ·    点击上方任一物件查看光照对照",1052,163,761,66,25,dim,TextAlignmentOptions.Right);
            else
                Label(bar,"Selected",proofKeys[propIndex],1052,163,761,66,28,gold,TextAlignmentOptions.Right);
            var current=RoomArt.Lookup(story.ObjectFor(ids[0]).image,ids[0]);
            string guide=compare?"当前素材    "+(current?current.name+".png":"缺失")+"     /     下方桌面随光照切换":
                "将同名 PNG 放入 RoomArt / Props 后按 F5    ·    通用图可用物件专图替换";
            Label(bar,"Status",guide,94,251,1360,58,23,dim,TextAlignmentOptions.Left);
        }

        static string ArtName(string key)
        {
            switch(key)
            {
                case "IT_CUP": return "缺釉水杯";
                case "IT_TAGS": return "入闸木牌";
                case "IT_HOME_LUNCH": return "午饭布包";
                case "IT_LETTER_SEALED": return "密封私信";
                case "IT_LETTER_OPEN": return "拆开私信";
                case "IT_CHAIR_SKETCH": return "修理草图";
                case "IT_CHAIR_FIXED": return "小木椅";
                case "IT_TEMP_ORDER": return "黄带文书";
                case "IT_PERM_ORDER": return "蓝带文书";
                case "IT_PACKET_LIST": return "附卷";
                case "IT_BASE_EXTRACT": return "摘录";
                case "IT_DAMAGE": return "报修片";
                case "IT_SAFETY_CARD": return "说明卡";
                case "IT_REPORT_OFFICIAL": return "结报";
                case "IT_REPORT_TESTIMONY": return "手稿";
                case "IT_FINAL_REPORT": return "公文袋";
                default: return RoomArt.Shared(key) switch {
                    "OBJ_BOOK"=>"登记簿", "OBJ_RECEIPT"=>"凭据", "OBJ_NOTE"=>"便笺", _=>"卷宗" };
            }
        }

        void PaperProof(RectTransform bar)
        {
            ClearRows(foreground);
            Fill(proofs,"Backdrop",0,0,1920,720,A(Color.black,.69f));
            string stock=RoomArt.Stock[stockIndex],seal=RoomArt.Seals[sealIndex];
            SheetFace(Box(proofs,"Folio",160,30,1600,660),stock,seal,samplesText[proofLeaf],proofLarge,proofLeaf==0);
            for(int i=0;i<3;i++)
            {
                int n=i;
                Btn(bar,"Paper"+i,RoomArt.Stock[i]+"    "+paperNames[i],385+348*i,47,316,64,()=>
                    {stockIndex=n;ShowProof(3);},stockIndex==i,27);
                Btn(bar,"Seal"+i,RoomArt.SealName(RoomArt.Seals[i]),94+i*209,163,188,66,()=>
                    {sealIndex=n;ShowProof(3);},sealIndex==i,26);
            }
            Btn(bar,"Large",proofLarge?"切换标准字":"切换大字",797,163,259,66,()=>{proofLarge=!proofLarge;ShowProof(3);},false,26);
            Btn(bar,"Page","翻页    "+(proofLeaf+1)+"  /  2",1111,163,286,66,()=>{proofLeaf=1-proofLeaf;ShowProof(3);},true,26);
            Label(bar,"Size",proofLarge?"大字    34":"标准字    31",1478,163,341,66,27,dim,TextAlignmentOptions.Right);
            string detail=stock+"    "+RoomArt.Source(stock,RoomArt.Document(stock));
            if(seal!="") detail+="      /      "+seal+"    "+RoomArt.Source(seal,RoomArt.Document(seal));
            Label(bar,"Status",detail+"      /      外置目录   RoomArt / Documents",94,251,1360,58,23,dim,TextAlignmentOptions.Left);
        }
    }
}
