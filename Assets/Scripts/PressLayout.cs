using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mark=Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        // Manuscript inks. Reserve light lettering for cloth, night cards and wax.
        static readonly Color rubric=Hex("5C2421"), soot=Hex("231D19"), lapis=Hex("2D3E46"),
            sepia=Hex("392E27"), ink=Hex("191512"), wax=Hex("733731"),
            bone=Hex("F3E6CD"), faded=Hex("655342"), verdigris=Hex("203F36"),
            gilt=Hex("CEAC77"), washInk=Hex("765941");
        static Material PrintedStock(string key) => key switch
        {
            "Chronicle" => Resources.Load<Material>("Press/PaintingTone"),
            "Scribe" => Resources.Load<Material>("Press/VellumTone"),
            "Headband" or "Marginalia" or "Bookmark" or "Stamp" => Resources.Load<Material>("Press/TrimTone"),
            "Seal" or "Bridge" or "Key" => Resources.Load<Material>("Press/PaintingTone"),
            _ => null
        };

        enum Finish { Action, Tool, Index, Choice, Link }

        static string ShowTime(string stamp)
        {
            if(string.IsNullOrEmpty(stamp) || stamp.Length<=3 || stamp[0]!='D'||stamp[2]!=' ')return stamp;
            string day=stamp[1] switch { '1'=>"第一日", '2'=>"第二日", '3'=>"第三日", _=>null };
            return day==null?stamp:day+"  ·  "+stamp.Substring(3);
        }

        static RawImage Print(Transform p,string id,string key,float x,float y,float w,float h,Color tint,bool fit=false)
        {
            var decal=Plate(p,id,Resources.Load<Texture2D>("Press/"+key),x,y,w,h,fit);
            decal.material=PrintedStock(key);
            decal.color=tint;
            return decal;
        }

        // Place the printed corners outside the live text area. A binding and stacked edges
        // follow panel dimensions, including short confirmation slips and the wide art gallery.
        static void Skin(Transform r,float w,float h)
        {
            Fill(r,"Cast", -8,9,w+24,h+17,A(ink,.52f));
            Fill(r,"Leather",-10,-9,w+20,h+24,Hex("36241F"));
            Fill(r,"TextBlock",-3,1,w+6,h+7,Hex("927856"));
            Fill(r,"Rim",-3,0,w+6,h+3,Hex("49372A"));
            // Nine pieces of the same illumination. Never stretch a corner across a Chinese title.
            const float corner=82;
            float[] xs={0,corner,w-corner,w}, ys={0,corner,h-corner,h};
            float[] us={0,.16f,.84f,1}, vs={1,.76f,.24f,0};
            for(int y=0;y<3;y++)
            for(int x=0;x<3;x++)
            {
                var section=Print(r,"Folio"+x+y,"Scribe",xs[x],ys[y],xs[x+1]-xs[x],ys[y+1]-ys[y],Color.white);
                section.uvRect=new Rect(us[x],vs[y+1],us[x+1]-us[x],vs[y]-vs[y+1]);
            }
        }

        static RawImage PlainPaper(Transform p,string name,float x,float y,float w,float h)
        {
            var g=Print(p,name,"Scribe",x,y,w,h,Color.white);
            // Sample unpainted vellum, keeping its scale across differently sized slips.
            float u=.8f*Mathf.Min(1,w/1620),v=.7f*Mathf.Min(1,h/1010);
            g.uvRect=new Rect(.5f-u/2,.5f-v/2,u,v);
            return g;
        }

        static RawImage DeskBand(Transform r)
        {
            var stock=PlainPaper(r,"Binding",0,0,1920,360);
            Print(r,"TopEdge","Headband",0,-2,1920,20,Color.white);
            if(r.Find("LowerLight"))r.Find("LowerLight").gameObject.SetActive(false);
            bool storyBand=r.name=="Dialogue";
            float w=storyBand?100:69;
            Print(r,"InsideMargin","Marginalia",storyBand?18:3,30,w,315,Color.white,true);
            var right=Print(r,"OuterMargin","Marginalia",1920-(storyBand?18:3)-w,30,w,315,Color.white,true);
            right.uvRect=new Rect(1,0,-1,1);
            float inset=storyBand?127:74;
            foreach(int side in new[]{0,1}){
                float x=side==0?inset:1920-inset;
                Fill(r,"Ruling"+side,x,26,1.7f,316,A(rubric,.64f));
                Fill(r,"Gilt"+side,x+3,26,1,316,A(lapis,.32f));
            }
            Fill(r,"Horizon",142,244,1636,1.5f,A(rubric,.52f));
            return stock;
        }

        static RawImage Pigment(Transform r,bool centered,float w,float h,Color tint)
            => Print(r,"Pigment",centered?"Livery":"Swash",0,0,w,h,tint);

        Button Btn(Transform p,string id,string title,float x,float y,float w,float h,Action handler,
            bool primary=false,float size=29,Mark? icon=null,Finish finish=Finish.Action)
        {
            var r=Box(p,id,x,y,w,h);
            bool tool=finish==Finish.Tool, row=finish==Finish.Index || finish==Finish.Choice;
            var ground=Fill(r,"Base",0,0,w,h,Color.clear);
            var pigment=Pigment(r,!row,w,h,tool?lapis:primary?wax:washInk);
            pigment.transform.SetSiblingIndex(1);
            pigment.canvasRenderer.SetAlpha(primary||tool?1:row||finish==Finish.Link?0:.105f);
            var edge=Sign(r,"Edge",row?Mark.Row:finish==Finish.Action?Mark.Action:Mark.Utility,
                0,0,w,h,primary||tool?gilt:lapis);
            edge.highlight=primary||tool;
            edge.Refresh();
            if(icon.HasValue)Sign(r,"Icon",icon.Value,tool?27:18,h/2-13,25,26,primary||tool?gilt:rubric);
            var caption=Label(r,"Caption",title,icon.HasValue?49:12,0,w-(icon.HasValue?59:24),h,size,
                primary||tool?bone:soot,TextAlignmentOptions.Center,finish==Finish.Action && title.Length<=6?5:1);
            caption.transform.SetAsLastSibling();
            var hit=Part<Image>(r);
            hit.color=Color.clear;
            var b=Click(hit,handler);
            b.targetGraphic=ground;
            return b;
        }

        Button MenuRow(string id,string caption,int n,Action action)
        {
            const float width=552,height=76;
            var g=Sign(menu,id,Mark.Tab,222,432+n*75,width,height,gilt);
            g.highlight=n==0;
            var cloth=Pigment(g.transform,true,width,height,lapis);
            cloth.transform.SetAsFirstSibling();
            cloth.canvasRenderer.SetAlpha(g.highlight?1:0);
            Sign(g.transform,"Thread",Mark.Tab,0,0,width,height,gilt);
            Label(g.transform,"Text",caption,64,0,width-128,height,34,n==0?bone:soot,TextAlignmentOptions.Center,12);
            var b=Click(g,action);
            Part<MenuFocus>(g).pinned=n==0;
            return b;
        }

        static void CreditsLeaf(RectTransform r)
        {
            Sign(r,"Light",Mark.Glow,17,106,468,658,A(lapis,.16f));
            Print(r,"Key","Key",95,178,318,509,Color.white,true).rectTransform.localRotation=Quaternion.Euler(0,0,-12);
            Fill(r,"Division",448,185,1.5f,493,A(lapis,.40f));
        }

        void Frontispiece()
        {
            menu=Box(stage,"TitleScreen");
            Print(menu,"Cover","Chronicle",0,0,1920,1080,Color.white);
            foreach(string name in new[]{"Border","Emblem","Falloff","Ground","SaltGate","EpisodeTab"})
                if(menu.Find(name))menu.Find(name).gameObject.SetActive(false);
            embers=Sign(menu,"Sparks",Mark.Embers,1070,79,688,347,A(gilt,.43f));
            // Blank field of the actual double leaf is x=172..824, y=107..960. Nothing covers the bridge.
            Label(menu,"Episode","埃文篇",336,122,324,52,31,lapis,TextAlignmentOptions.Center,14);
            Sign(menu,"West",Mark.Rule,251,141,151,21,rubric);
            Sign(menu,"East",Mark.Rule,594,141,151,21,rubric);
            var masthead=Label(menu,"Realm","断界",193,157,610,164,143,rubric,TextAlignmentOptions.Center,13);
            masthead.fontStyle=FontStyles.Bold;
            masthead.fontSharedMaterial=typeface.material;
            Label(menu,"Volume","四百与十三",202,319,592,62,47,soot,TextAlignmentOptions.Center,22);
            var words=(labels.title??Application.productName).Split(new[]{' '},2);
            var title=Label(menu,"GameTitle",words[0],223,382,185,37,22,sepia,TextAlignmentOptions.Right,3);
            var sub=Label(menu,"Subtitle",words.Length==2?words[1]:"",416,382,396,37,22,sepia,TextAlignmentOptions.Left,3);
            title.fontStyle=sub.fontStyle=FontStyles.SmallCaps;
            title.textWrappingMode=sub.textWrappingMode=TextWrappingModes.NoWrap;
            title.enableVertexGradient=sub.enableVertexGradient=false;
            Fill(menu,"HeaderLine",282,426,432,1.6f,A(rubric,.6f));
            MenuRow("New",labels.start,0,NewRun);
            continueButton=MenuRow("Continue",labels.resume,1,Resume);
            archiveButton=MenuRow("Archive","读取存档",5,()=>Slots(false));
            archiveButton.gameObject.SetActive(false);
            MenuRow("Settings",labels.preferences,2,Settings);
            MenuRow("Credits",labels.team,3,Credits);
            MenuRow("Quit",labels.quit,4,AskQuit);
            Btn(menu,"ArtPreview","美术预览    F6",447,873,240,57,OpenArtPreview,false,23,Mark.Leaf,Finish.Link);
            versionLabel=Label(menu,"Version",labels.version,290,874,196,57,22,sepia,TextAlignmentOptions.Left,7);
            storySwitchLabel=Btn(menu,"SwitchStory",labels.toSample,1251,966,336,66,SwitchStory,false,24,Mark.Book,Finish.Tool)
                .transform.Find("Caption").GetComponent<TextMeshProUGUI>();
            Print(menu,"Signet","Seal",686,823,128,176,Color.white,true);
            Sign(menu,"FootRule",Mark.Rule,294,850,408,19,rubric);
        }

        void ArrangeTitle(bool manual,bool canLoad)
        {
            // A manual archive participates in the same list; no floating side action over the art.
            var ids=new[]{"New","Continue","Archive","Settings","Credits","Quit"};
            int slot=0;
            foreach(string id in ids)
            {
                if(!manual && id=="Archive")continue;
                var row=(RectTransform)menu.Find(id);
                float y=(manual?433:440)+slot++*(manual?68:78);
                if(!manual && !canLoad && slot>=3)y+=21;
                Place(row,222,y,552,manual?68:76);
                Place((RectTransform)row.Find("Text"),64,0,424,manual?68:76);
                Place((RectTransform)row.Find("Pigment"),0,0,552,manual?68:76);
                Place((RectTransform)row.Find("Thread"),0,0,552,manual?68:76);
                row.GetComponent<CourtButton>().TitleInk(id=="Continue" && !canLoad?faded:soot,bone);
            }
            var empty=Label(menu,"Empty",Official?UI.no_continue:"",250,577,496,35,24,soot,TextAlignmentOptions.Center);
            empty.gameObject.SetActive(Official && !manual && !canLoad);
            menu.Find("New").GetComponent<MenuFocus>().pinned=!canLoad;
            continueButton.GetComponent<MenuFocus>().pinned=canLoad;
            menu.Find("Episode").gameObject.SetActive(Official);
        }
    }
}
