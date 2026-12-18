using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark = Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        readonly Material[] roomMaterials = new Material[3];
        Vector4 grade = new Vector4(1,0,0,0);
        float dimFrame;
        RectTransform atmosphere;
        RawImage partner;
        bool InRoom => Official || previewingArt;

        void BindRoom(bool useRoom)
        {
            if (useRoom && !roomMaterials[0])
            {
                var shader = Resources.Load<Shader>(RoomArt.Root + "Lighting/RoomLight");
                for (int i = 0; i < roomMaterials.Length; i++)
                {
                    roomMaterials[i] = new Material(shader) { hideFlags = HideFlags.DontSave };
                    roomMaterials[i].SetFloat("_Layer", i);
                }
            }
            backdrop.material = incoming.material = useRoom ? roomMaterials[0] : null;
            actor.material = partner.material = useRoom ? roomMaterials[1] : null;
            partner.enabled = false;
            Place(advanceTarget.rectTransform,0,0,1920,1080);
            night.enabled = glow.enabled = !useRoom;
            atmosphere.Find("Vignette").gameObject.SetActive(!useRoom);
            motes.color = A(Hex("FFD290"), useRoom ? .16f : .58f);
            atmosphere.SetSiblingIndex(useRoom ? 3 : 1);
        }

        void OnDestroy()
        {
            foreach (var material in roomMaterials) if (material) Destroy(material);
            foreach (var material in comparisons) if (material) Destroy(material);
            RoomArt.Reload();
        }

        void SetRoomLight(Vector4 weights, float lamp, float shade)
        {
            grade = weights;
            // Match the page to the existing daylight mix, preserving a reading light
            // after dusk. Only the dialogue paper responds, not the text or room art.
            if(dialogueStock)dialogueStock.color=Color.white*weights.x+
                new Color(.912f,.93f,.955f)*weights.y+new Color(.806f,.827f,.867f)*weights.z+
                new Color(.986f,.962f,.924f)*weights.w;
            intensity = lamp;
            dimFrame = shade;
            void Apply(Material material)
            {
                material.SetVector("_Grade",weights);
                material.SetFloat("_Lamp",lamp);
                material.SetFloat("_Dim",shade);
            }
            foreach(var material in roomMaterials)Apply(material);
            if(!turningBook)return;
            // Unity's stencil mask holds a material copy per layer. Keep its light in
            // sync during a scene change so removing the book cannot change exposure.
            void Masked(RawImage image)
            {
                if(!image || !image.enabled || image.canvasRenderer.materialCount==0)return;
                var active=image.canvasRenderer.GetMaterial(0);
                if(active && active!=image.material && active.shader==roomMaterials[0].shader)Apply(active);
            }
            Masked(backdrop);Masked(incoming);Masked(actor);Masked(partner);
            for(int i=0;i<foreground.childCount;i++)
                if(foreground.GetChild(i).Find("Object") is Transform prop)Masked(prop.GetComponent<RawImage>());
        }

        Vector4 PageLight => RoomArt.Grade(RoomArt.Mood(story.Current.origin, story.State.darkness), story.State.darkness);

        IEnumerator ChangeRoomLight(StoryNode cue)
        {
            Vector4 before = grade, after = PageLight;
            float shade = dimFrame, lamp = intensity;
            float nextLamp = cue.type == "light" ? cue.amount : intensity;
            float target = story.State.darkness > .6f ? 1 : 0;
            yield return Animate(cue.seconds, t =>
            {
                float f = Mathf.SmoothStep(0,1,t);
                SetRoomLight(Vector4.Lerp(before,after,f), Mathf.Lerp(lamp,nextLamp,f), Mathf.Lerp(shade,target,f));
            });
        }

        static void Pose(RawImage image, string key, float center)
        {
            image.texture = RoomArt.Lookup(key);
            image.enabled = image.texture;
            image.color = Color.white;
            if (!image.enabled) return;
            const float height = 536;
            float width = height * image.texture.width / image.texture.height;
            Place(image.rectTransform, center - width/2, RoomArt.DeskEdge - height, width, height);
        }

        void RoomClock(Transform parent, string id, string time)
        {
            time=ShowTime(time);
            var ground=Fill(parent,"TimeGround",59,42,715,68,Color.clear);
            var stamp=Label(parent,id,time,131,42,672,68,27,bone,TextAlignmentOptions.Left,4);
            float width=Mathf.Clamp(stamp.GetPreferredValues(time).x+128,232,798);
            Place(ground.rectTransform,59,42,width,68);
            Print(ground.transform,"Braid","Livery",0,0,width,68,lapis);
            Sign(ground.transform,"Sand",Mark.Hourglass,36,18,25,32,gilt);
            Fill(ground.transform,"End",48,7,width-96,1.65f,A(gilt,.92f));
            Fill(ground.transform,"Bottom",48,59,width-96,1.65f,A(gilt,.92f));
        }

        void DressDesk(string[] keys)
        {
            ClearRows(foreground);
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var tex = RoomArt.Lookup(story.ObjectFor(key).image, key);
                bool upright = key=="IT_CUP" || key=="IT_CHAIR_FIXED" || key=="IT_HOME_LUNCH";
                float scale = Mathf.Min(240f / tex.width, (upright ? 116f : 109f) / tex.height);
                float w = tex.width * scale, h = tex.height * scale;
                var slot = Box(foreground, key, RoomArt.Center(i, keys.Length)-144, 564, 288, 156);
                float depth=upright ? h*.27f : h*.85f;
                Sign(slot,"Shadow",Mark.Glow,148-w*.64f,137-depth,w*1.36f,depth+4,A(Color.black,.91f));
                var img = ArtBox(slot,"Object",144-w*.5f,128-h,w,h,null);
                img.texture = tex;
                if(tex.name=="book" || tex.name=="letter")img.color=Hex("C1C4C6");
                img.material = roomMaterials[2];
                img.enabled = true;
            }
        }

        void RoomItem(string key, int i, int count, long token)
        {
            int index = story.Latest(key);
            var entry = story.State.records[index];
            bool required = !entry.read && Array.IndexOf(story.Current.required ?? Array.Empty<string>(),entry.paper) >= 0;
            string state = entry.read ? "已阅" : nextUnread.ContainsKey(index) ? "续读" : required ? "必读" : "查阅";
            if (key == "IT_FINAL_REPORT") state = story.GetVar("report_mode") == "official" ? "救援结报" : "亲历陈述";
            float x = RoomArt.Center(i,count)-184;
            var name=story.ObjectFor(key).name;
            float tag=state.Length==2?76:115;
            float width=Mathf.Clamp(61+name.Length*25+tag,240,368);
            var plaque=Box(actions,key+"Label",RoomArt.Center(i,count)-width/2,510,width,60);
            Fill(plaque,"Surface",0,0,width,60,Hex("442A17"));
            PlainPaper(plaque,"Manuscript",2,2,width-4,56);
            Pigment(plaque,false,width,60,washInk);
            var edge=Sign(plaque,"Edge",Mark.Row,0,0,width,60,lapis);
            Fill(plaque,"Docket",width-tag,0,tag,60,required?wax:entry.read?verdigris:lapis);
            // Drop the decorative mark before shrinking long titles. Keep the state and hit area fixed.
            bool showMark = name.Length * 24 <= width - tag - 51;
            float left = showMark ? 43 : 10;
            if(showMark)Sign(plaque,"Point",entry.read?Mark.Tick:Mark.Leaf,14,20,18,20,entry.read?verdigris:rubric);
            Label(plaque,"Name",name,left,0,width-tag-left-8,60,25,soot,TextAlignmentOptions.Left);
            Label(plaque,"State",state,width-tag,0,tag,60,23,bone);
            Fill(plaque,"Underline",0,58,width,2,required?rubric:A(lapis,.46f));
            Sign(plaque,"Pin",Mark.Compass,width*.5f-9,54,18,16,gilt);
            var glow=Sign(foreground.Find(key),"Focus",Mark.Glow,-3,6,294,151,A(gilt,0));
            glow.transform.SetAsFirstSibling();
            // Keep every label and prop non-interactive. One clear rectangle spans both.
            var hit = Fill(regions,key,x,506,368,207,Color.clear);
            var b = Click(hit,()=>ReadAt(index,false,token),false);
            b.targetGraphic = edge;
            CourtButton.Bind(b,edge);
            b.GetComponent<CourtButton>().SetPool(glow);
        }
    }
}
