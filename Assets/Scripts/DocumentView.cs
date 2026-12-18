using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark = Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        static readonly Color textInk=Hex("241E19"), sienna=Hex("65342A"), indigo=Hex("2A3C45");
        static Material LetterStock => Resources.Load<Material>("Press/LetterTone");
        static readonly string[] paperNames={"军务公文","私人信纸","回联与凭据"};

        static RawImage Plate(Transform parent,string key,Texture texture,float x,float y,float w,float h,bool fit=true)
        {
            var image=ArtBox(parent,key,x,y,w,h,null);
            image.color=Color.white;
            image.texture=texture;
            image.enabled=texture;
            if(texture && fit)
            {
                float scale=Mathf.Min(w/texture.width,h/texture.height);
                float width=texture.width*scale,height=texture.height*scale;
                Place(image.rectTransform,x+(w-width)*.5f,y+(h-height)*.5f,width,height);
            }
            return image;
        }

        // Change vertex colour on lines already on the authorised leaf. Never insert rich-text tags,
        // concatenate other blocks, or repeat a signature on a page where the author did not place it.
        static void Accents(TextMeshProUGUI body,string contents,Color32 accent,bool intro)
        {
            string[] lines=contents.Split('\n');
            var marks=new bool[lines.Length];
            bool description=intro;
            for(int i=0;i<lines.Length;i++)
            {
                string s=lines[i];
                if(s.Length==0)description=false;
                marks[i]=description || s.StartsWith("签发：",StringComparison.Ordinal) ||
                    s.StartsWith("执行：",StringComparison.Ordinal) || s.StartsWith("决定并执行：",StringComparison.Ordinal) ||
                    s.StartsWith("经手：",StringComparison.Ordinal) || s.StartsWith("署名：",StringComparison.Ordinal) ||
                    s.StartsWith("签收：",StringComparison.Ordinal) ||
                    (s.Length==2 && s[0]>='\u4e00' && s[0]<='\u9fff' && s[1]>='\u4e00' && s[1]<='\u9fff' &&
                     (i==lines.Length-1 || lines[i+1].StartsWith("又：",StringComparison.Ordinal)));
            }
            body.OnPreRenderText += info =>
            {
                for(int i=0;i<info.characterCount;i++)
                {
                    var ch=info.characterInfo[i];
                    if(!ch.isVisible || ch.lineNumber>=marks.Length || !marks[ch.lineNumber]) continue;
                    var colors=info.meshInfo[ch.materialReferenceIndex].colors32;
                    for(int n=0;n<4;n++) colors[ch.vertexIndex+n]=accent;
                }
            };
        }

        // 1600 x 660, reused verbatim by the F6 proof reader. Only the margin holds imprints.
        void SheetFace(RectTransform r,string stock,string seal,string contents,bool large,bool first)
        {
            var texture=RoomArt.Document(stock);
            bool receipt=stock=="P3";
            Color accent=seal==RoomArt.Seals[2] || receipt ? indigo : sienna;
            Fill(r,"Support",60,48,1480,563,stock=="P2"?Hex("D9C6A8"):Hex("D8CDB8"));
            Plate(r,"Sheet",texture,0,0,1600,660,false).material=LetterStock;
            if(stock!="P2")
            {
                Fill(r,"Margin",90,69,2,521,A(accent,.56f));
                Fill(r,"Hairline",96,69,1,521,A(accent,.31f));
            }
            if(receipt)
            {
                for(int i=0;i<34;i++)Fill(r,"Stub"+i,1374,64+i*16,2,8,A(accent,.32f));
                Sign(r,"Counterfoil",Mark.Rule,1380,311,156,22,A(accent,.75f));
            }
            if(!string.IsNullOrEmpty(seal))
            {
                var stamp=Plate(r,"Stamp",RoomArt.Document(seal),1380,355,150,150);
                stamp.material=PrintedStock("Stamp");
                stamp.color=A(Color.white,.90f);
                stamp.rectTransform.localRotation=Quaternion.Euler(0,0,seal==RoomArt.Seals[1]?-6:3);
                Label(r,"StampName",RoomArt.SealName(seal),1364,520,182,47,26,accent,TextAlignmentOptions.Center,7);
            }
            var body=Label(r,"Body",contents,122,77,1234,508,large?34:31,textInk,TextAlignmentOptions.TopLeft);
            body.textWrappingMode=TextWrappingModes.NoWrap;
            body.enableAutoSizing=false;
            body.lineSpacing=6;
            Accents(body,contents,accent,first);
        }

        void DisplayDocument(Entry e,string text,int index,int count,string version,Action close,Action<int> turn,
            string filing=null,Action pairedRecord=null)
        {
            var r=Modal(story.DocumentName(e),1700,990,close);
            var shade=Fill(overlay,"ReaderShade",0,0,1920,1080,A(Hex("0C0A09"),.92f));
            shade.transform.SetAsFirstSibling();
            var title=(RectTransform)r.Find("Title");
            Place(title,150,31,844,72);
            title.GetComponent<TMP_Text>().alignment=TextAlignmentOptions.Left;
            r.Find("Ornament").gameObject.SetActive(false);
            Label(r,"Version",ShowTime(e.stamp)+"    ·    "+version,1006,41,556,61,25,sepia,TextAlignmentOptions.Right);
            Fill(r,"HeadRule",149,115,1465,1.5f,A(lapis,.52f));
            string stock=RoomArt.PaperFor(e.paper);
            var face=Box(r,"Folio",50,137,1600,660);
            if(stock!="") SheetFace(face,stock,RoomArt.SealFor(e.paper),text,preferences.large,index==0);
            else
            {
                // A physical examination has no paper or implied signature.
                PlainPaper(face,"Backing",28,23,1544,614).color=Hex("F1DFC6");
                Sign(face,"Glow",Mark.Glow,32,15,808,630,A(Hex("805636"),.25f));
                var texture=RoomArt.Lookup(story.ObjectFor(e.item).image,e.item);
                Plate(face,"Object",texture,100,80,670,500);
                Fill(face,"Spine",827,108,1,444,A(lapis,.65f));
                Sign(face,"Pin",Mark.Quill,877,176,29,29,rubric);
                Label(face,"Kind","物件细节",925,163,525,51,27,rubric,TextAlignmentOptions.Left,9);
                var body=Label(face,"Body",text,879,242,615,300,preferences.large?36:32,soot,TextAlignmentOptions.TopLeft);
                body.lineSpacing=14;
            }
            Fill(r,"FootRule",85,821,1530,1.5f,A(lapis,.52f));
            Label(r,"Position",(index+1)+"    /    "+count,86,852,169,78,29,rubric);
            for(int n=0;n<count;n++)Fill(r,"Tick"+n,171-count*21+n*42,927,33,3,n==index?rubric:A(lapis,.32f));
            if(index>0)Btn(r,"Prev",UI.document_previous,290,857,210,78,()=>turn(index-1),false,27);
            if(index+1<count)Btn(r,"Next",UI.document_next,525,857,210,78,()=>turn(index+1),true,27);
            if(filing!=null)
            {
                Label(r,"Filing",filing,746,858,280,74,26,sepia);
                if(pairedRecord!=null)
                    Btn(r,"Pair",e.item=="IT_PERM_ORDER"?"对照回单":"对照军令",1040,857,240,78,pairedRecord,false,27);
                Btn(r,"ReturnPacket","返回附卷",1304,857,309,78,close,index+1==count,27,Mark.Back);
                return;
            }
            if(index+1<count && !e.read && story.Current.type!="ending")
                Label(r,"More","翻完才算已阅",744,862,266,68,25,rubric);
            Btn(r,"Save",UI.pause[1],1040,857,240,78,()=>Slots(true),false,27);
            Btn(r,"ClosePaper",UI.document_close,1304,857,309,78,close,index+1==count,27);
        }
    }
}
