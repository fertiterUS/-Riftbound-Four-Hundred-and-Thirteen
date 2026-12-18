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
        RawImage backdrop, actor, dialogueStock;
        Image curtain, toast;
        Filigree embers, indicator;
        Button continueButton,archiveButton;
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
                    pressedAt=(Vector2)stage.InverseTransformPoint(b.transform.position);
                    try{handler();}
                    finally{pressedAt=null;}
                });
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
            Frontispiece();
            play=Box(stage,"Narrative");
            BuildSceneLayers();
            page=Box(play,"Page");
            page.SetAsLastSibling();
            pageGroup=Part<CanvasGroup>(page);
            var band=Fill(page,"Dialogue",0,720,1920,360,ink);
            foreach(string name in new[]{"Wash","GoldRule","Inset"})
                if(band.transform.Find(name))band.transform.Find(name).gameObject.SetActive(false);
            dialogueStock=DeskBand(band.transform);
            advanceTarget=Fill(page,"Advance",0,0,1920,1080,Color.clear);
            Click(advanceTarget,Advance,false);
            Sign(page,"SpeakerGem",Mark.Quill,159,756,42,46,rubric);
            speaker=Label(page,"Speaker","旁白",218,738,730,77,38,rubric,TextAlignmentOptions.Left,7);
            line=Label(page,"Body","",174,815,1572,143,36,soot,TextAlignmentOptions.TopLeft);
            line.lineSpacing=11;
            hint=Label(page,"Prompt","",1176,979,549,58,25,sepia,TextAlignmentOptions.Right,3);
            indicator=Sign(page,"Arrow",Mark.Entry,1744,995,25,20,rubric);
            Btn(page,"History",labels.history,149,977,203,64,History,false,25,Mark.Book,Finish.Link);
            var autoBtn=Btn(page,"Auto",labels.auto,376,977,231,64,ToggleAuto,false,25,Mark.Play,Finish.Link);
            mode=autoBtn.transform.Find("Caption").GetComponent<TextMeshProUGUI>();
            var notes=Btn(page,"Notes",labels.notes,1343,42,327,68,Clues,false,25,Mark.Leaf,Finish.Tool);
            noteCount=notes.transform.Find("Caption").GetComponent<TextMeshProUGUI>();
            Btn(page,"Pause",labels.pause,1683,42,179,68,Pause,false,25,Mark.Pause,Finish.Tool);
            actions=Box(page,"ChoicesAndItems");
            play.gameObject.SetActive(false);

            overlay=Box(stage,"Overlay");
            var blocker=Part<Image>(overlay);blocker.color=A(Hex("04080A"),.88f);blocker.raycastTarget=true;
            veil=Part<CanvasGroup>(overlay);
            overlay.gameObject.SetActive(false);
            toast=Fill(stage,"Notice",610,118,700,80,A(ink,.97f));
            Print(toast.transform,"Paper","Margin",0,0,700,80,Color.white).transform.SetAsFirstSibling();
            Sign(toast.transform,"Frame",Mark.Action,0,0,700,80,gilt).highlight=true;
            toastLabel=Label(toast.transform,"Message","",15,0,670,80,27,bone);
            toast.gameObject.SetActive(false);
            curtain=Fill(stage,"Fade",0,0,1920,1080,Color.clear,false);
            BuildIntertitle();
        }
    }
}
