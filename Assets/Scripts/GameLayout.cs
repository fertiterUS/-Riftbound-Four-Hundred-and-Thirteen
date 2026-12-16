using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mark = Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    [Serializable]
    public sealed class InterfaceText
    {
        public string title, version, cover, theme, start, resume, preferences, team, quit;
        public string sampleVersion, toSample, toFormal;
        public string narrator, notes, history, pause, auto, next, inspect, ending, returnMenu;
    }

    public sealed partial class GatekeeperGame
    {
        [SerializeField] TMP_FontAsset typeface;
        [SerializeField] RectTransform stage;
        [SerializeField] SoundDesk audioDesk;
        InterfaceText labels;
        RectTransform menu, play, page, actions, overlay;
        TextMeshProUGUI speaker, line, hint, mode, toastLabel, noteCount, versionLabel, storySwitchLabel;
        RawImage backdrop, actor;
        Image curtain, toast;
        Filigree embers, indicator;
        Button continueButton,archiveButton;
        static readonly Color gold=Hex("E4C38B"), ivory=Hex("F6EBD2"), brass=Hex("BB9862"), dim=Hex("BDB5A3"),
            ink=Hex("100F10"), panel=Hex("1A1919");
        static Color Hex(string s) { ColorUtility.TryParseHtmlString("#"+s,out var c); return c; }
        static Color A(Color c,float alpha) { c.a=alpha;return c; }

        static T Part<T>(Component target) where T:Component =>
            target.TryGetComponent<T>(out var part)? part:target.gameObject.AddComponent<T>();

        static void Place(RectTransform r,float x,float y,float w,float h)
        {
            r.anchorMin=r.anchorMax=Vector2.up;
            r.pivot=new Vector2(.5f,.5f);
            r.anchoredPosition=new Vector2(x+w*.5f,-y-h*.5f);
            r.sizeDelta=new Vector2(w,h);
        }

        // Rebind to the saved scene hierarchy on launch. Only transient rows are created on demand.
        static RectTransform Box(Transform parent,string id,float x=0,float y=0,float w=1920,float h=1080)
        {
            var r=parent.Find(id) as RectTransform;
            if(!r) {
                r=(RectTransform)new GameObject(id,typeof(RectTransform)).transform;
                r.SetParent(parent,false);
            }
            Place(r,x,y,w,h);
            return r;
        }

        static Image Fill(Transform p,string id,float x,float y,float w,float h,Color color,bool blocks=false)
        {
            var img=Part<Image>(Box(p,id,x,y,w,h));
            img.color=color; img.raycastTarget=blocks;
            return img;
        }

        static Texture2D Art(string key) => string.IsNullOrEmpty(key)?null:Resources.Load<Texture2D>("Art/"+key);

        static RawImage ArtBox(Transform p,string id,float x,float y,float w,float h,string key)
        {
            var img=Part<RawImage>(Box(p,id,x,y,w,h));
            img.raycastTarget=false; img.texture=Art(key); img.enabled=img.texture;
            return img;
        }

        static Filigree Sign(Transform p,string id,Mark kind,float x,float y,float w,float h,Color color)
        {
            var g=Part<Filigree>(Box(p,id,x,y,w,h));
            g.kind=kind;g.color=color;g.raycastTarget=false;g.Refresh();
            return g;
        }

        TextMeshProUGUI Label(Transform p,string id,string text,float x,float y,float w,float h,float size,Color color,
            TextAlignmentOptions align=TextAlignmentOptions.Center,float spacing=0)
        {
            var t=Part<TextMeshProUGUI>(Box(p,id,x,y,w,h));
            t.font=typeface;t.text=text;t.fontSize=size;t.color=color;t.richText=false;
            t.alignment=align;t.raycastTarget=false;t.characterSpacing=spacing;
            t.textWrappingMode=TextWrappingModes.Normal;
            t.overflowMode=TextOverflowModes.Ellipsis;
            t.enableAutoSizing=true;t.fontSizeMax=size;t.fontSizeMin=Mathf.Min(size,22);
            return t;
        }

        Button Click(Graphic target,Action handler,bool visible=true)
        {
            target.raycastTarget=true;
            var b=Part<Button>(target);
            b.targetGraphic=target;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            var c=ColorBlock.defaultColorBlock;
            c.normalColor=Color.white;c.highlightedColor=new Color(1.75f,1.72f,1.58f,1);
            c.pressedColor=new Color(1.14f,.91f,.6f,1);c.fadeDuration=.12f;
            c.disabledColor=new Color(.5f,.5f,.5f,.5f);
            b.colors=c;
            b.transition=visible?Selectable.Transition.ColorTint:Selectable.Transition.None;
            if(visible) CourtButton.Bind(b);
            if(Application.isPlaying)
                b.onClick.AddListener(()=>
                {
                    #if UNITY_EDITOR || DEBUG
                    if(InTransition && (!tools || !b.transform.IsChildOf(tools)))return;
                    #else
                    if(InTransition)return;
                    #endif
                    if(!b || !b.isActiveAndEnabled || !b.interactable)return;
                    audioDesk.Play("click");
                    handler();
                });
            return b;
        }

        Button Btn(Transform p,string id,string title,float x,float y,float w,float h,Action handler,
            bool primary=false,float size=29,Mark? icon=null)
        {
            var r=Box(p,id,x,y,w,h);
            Fill(r,"Base",0,0,w,h,primary?Hex("362B1C"):A(panel,.95f));
            Sign(r,"Edge",Mark.Frame,0,0,w,h,primary?gold:A(brass,.68f));
            if(icon.HasValue) Sign(r,"Icon",icon.Value,24,h/2-12,26,24,gold);
            Label(r,"Caption",title,icon.HasValue?49:12,0,w-(icon.HasValue?61:24),h,size,primary?gold:ivory);
            var hit=Part<Image>(r);
            hit.color=Color.clear;
            var b=Click(hit,handler);
            b.targetGraphic=r.Find("Base").GetComponent<Image>();
            return b;
        }

        Button MenuRow(string id,string caption,int n,Action action)
        {
            var g=Sign(menu,id,Mark.Tab,190,485+n*88,434,76,n==0?gold:brass);
            g.highlight=n==0;
            Label(g.transform,"Text",caption,10,0,414,76,34,n==0?Hex("FFE2A8"):ivory,TextAlignmentOptions.Center,14);
            var b=Click(g,action);
            Part<MenuFocus>(g).pinned=n==0;
            return b;
        }

        public void Configure(RectTransform root, TMP_FontAsset font,SoundDesk sound)
        {
            stage=root;typeface=font;audioDesk=sound;
            labels=JsonUtility.FromJson<InterfaceText>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"ui.json")));
            Layout();
        }

        void Layout()
        {
            menu=Box(stage,"TitleScreen");
            ArtBox(menu,"Cover",0,0,1920,1080,labels.cover);
            Sign(menu,"Falloff",Mark.Shade,0,0,1130,1080,A(ink,.4f));
            Sign(menu,"Ground",Mark.Mist,0,820,1920,260,A(ink,.53f));
            embers=Sign(menu,"Sparks",Mark.Embers,710,100,1190,950,A(gold,.85f));
            Sign(menu,"Border",Mark.Frame,28,26,1864,1028,A(brass,.68f));
            Sign(menu,"Emblem",Mark.Crest,307,79,200,106,gold);
            var words=(labels.title??Application.productName).Split(new[]{' '},2);
            var title=Label(menu,"GameTitle",words[0],57,190,700,155,98,ivory,TextAlignmentOptions.Center,2);
            title.textWrappingMode=TextWrappingModes.NoWrap;
            title.enableVertexGradient=true;
            title.colorGradient=new VertexGradient(Color.white,Color.white,Hex("B7945E"),Hex("B7945E"));
            Label(menu,"Subtitle",words.Length==2?words[1]:"",141,344,532,65,37,gold,TextAlignmentOptions.Center,3)
                .textWrappingMode=TextWrappingModes.NoWrap;
            Sign(menu,"West",Mark.Rule,56,365,80,24,brass);
            Sign(menu,"East",Mark.Rule,678,365,80,24,brass);
            MenuRow("New",labels.start,0,NewRun);
            continueButton=MenuRow("Continue",labels.resume,1,Resume);
            archiveButton=Btn(menu,"Archive","读取存档",650,582,202,59,()=>Slots(false),false,24,Mark.Book);
            archiveButton.gameObject.SetActive(false);
            MenuRow("Settings",labels.preferences,2,Settings);
            MenuRow("Credits",labels.team,3,Credits);
            MenuRow("Quit",labels.quit,4,AskQuit);
            Btn(menu,"ArtPreview","美术预览    F6",1510,856,333,66,OpenArtPreview,false,25,Mark.Compass);
            versionLabel=Label(menu,"Version",labels.version,55,982,704,43,21,A(dim,.85f),TextAlignmentOptions.Center,7);
            storySwitchLabel=Btn(menu,"SwitchStory",labels.toSample,1510,944,333,66,SwitchStory,false,24,Mark.Book)
                .transform.Find("Caption").GetComponent<TextMeshProUGUI>();

            play=Box(stage,"Narrative");
            BuildSceneLayers();
            page=Box(play,"Page");
            page.SetAsLastSibling();
            pageGroup=Part<CanvasGroup>(page);
            var band=Fill(page,"Dialogue",0,720,1920,360,ink);
            Sign(band.transform,"Wash",Mark.Mist,0,0,1920,360,A(Hex("24221F"),.47f));
            Fill(band.transform,"GoldRule",0,0,1920,2,A(brass,.87f));
            Sign(band.transform,"Inset",Mark.Frame,30,17,1860,318,A(brass,.52f));
            advanceTarget=Fill(page,"Advance",0,0,1920,1080,Color.clear);
            Click(advanceTarget,Advance,false);
            Sign(page,"SpeakerGem",Mark.Compass,109,778,18,23,gold);
            speaker=Label(page,"Speaker","旁白",148,753,875,69,35,gold,TextAlignmentOptions.Left,6);
            line=Label(page,"Body","",147,825,1626,142,36,ivory,TextAlignmentOptions.TopLeft);
            line.lineSpacing=12;
            hint=Label(page,"Prompt","",1278,978,460,50,25,dim,TextAlignmentOptions.Right,4);
            indicator=Sign(page,"Arrow",Mark.Arrow,1755,995,24,15,gold);
            Btn(page,"History",labels.history,117,971,202,62,History,false,25,Mark.Book);
            var autoBtn=Btn(page,"Auto",labels.auto,340,971,214,62,ToggleAuto,false,25);
            mode=autoBtn.transform.Find("Caption").GetComponent<TextMeshProUGUI>();
            var notes=Btn(page,"Notes",labels.notes,1455,45,228,69,Clues,false,26,Mark.Book);
            noteCount=notes.transform.Find("Caption").GetComponent<TextMeshProUGUI>();
            Btn(page,"Pause",labels.pause,1703,45,176,69,Pause,false,25,Mark.Pause);
            actions=Box(page,"ChoicesAndItems");
            play.gameObject.SetActive(false);

            overlay=Box(stage,"Overlay");
            var blocker=Part<Image>(overlay);blocker.color=A(Hex("090707"),.81f);blocker.raycastTarget=true;
            veil=Part<CanvasGroup>(overlay);
            overlay.gameObject.SetActive(false);
            toast=Fill(stage,"Notice",610,118,700,80,A(ink,.97f));
            Sign(toast.transform,"Frame",Mark.Frame,0,0,700,80,gold);
            toastLabel=Label(toast.transform,"Message","",15,0,670,80,27,gold);
            toast.gameObject.SetActive(false);
            curtain=Fill(stage,"Fade",0,0,1920,1080,Color.clear,false);
            BuildIntertitle();
        }
    }
}
