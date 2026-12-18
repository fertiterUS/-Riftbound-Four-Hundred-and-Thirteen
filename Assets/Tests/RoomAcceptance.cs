#if UNITY_EDITOR || GK_ACCEPTANCE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        RawImage Surface(string path) => stage.Find(world+path).GetComponent<RawImage>();
        void CheckPose(RawImage raw)
        {
            RectTransform rect=raw.rectTransform;
            Check(raw.enabled && !raw.raycastTarget && !raw.material.shader.name.Contains("Error") &&
                  Mathf.Abs(rect.rect.width*raw.texture.height/raw.texture.width-rect.rect.height)<.1f &&
                  Mathf.Abs(rect.rect.height/2-rect.anchoredPosition.y-RoomArt.DeskEdge)<.1f,
                  "Portrait proportional, left key, ends at desk "+raw.texture.name);
        }
        IEnumerator RoomPreviewCheck()
        {
            const string controls="RoomPreview/";
            string[] Snapshot() => Directory.Exists(game.StoragePath) ?
                Directory.GetFiles(game.StoragePath,"*",SearchOption.AllDirectories)
                    .Select(f=>f+":"+File.GetLastWriteTimeUtc(f).Ticks+":"+File.ReadAllText(f)).OrderBy(f=>f).ToArray() : Array.Empty<string>();
            var files=Snapshot();
            var state=Story.State;
            yield return Use(menu+"ArtPreview");
            var scene=(RectTransform)Find("Narrative/Viewport");
            Check(scene.rect.size==new Vector2(1920,720) && ((RectTransform)stage).rect.size==new Vector2(1920,1080),"Design rectangles");
            var bounds=new Vector3[4];
            scene.GetWorldCorners(bounds);
            if(!Application.isEditor)
            {
                float scale=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
                Check(Mathf.Abs(bounds[2].x-bounds[0].x-1920*scale)<1 && Mathf.Abs(bounds[2].y-bounds[0].y-720*scale)<1 &&
                      Mathf.Abs(bounds[1].y-(Screen.height+1080*scale)/2)<1, "Viewport "+bounds[1]+" to "+bounds[3]);
            }
            var bg=Surface("Backdrops/Background");
            var one=Surface("Portraits/Portrait");
            var two=Surface("Portraits/PreviewPartner");
            Check(bg.texture==RoomArt.Lookup("hall") && bg.material.shader.name=="Gatekeeper/RoomLight" &&
                  !one.enabled && !two.enabled && !bg.raycastTarget, "Room source "+bg.texture.name);
            if(Flag("-test-room-files"))
            {
                Check(RoomArt.External(bg.texture) && RoomArt.External(RoomArt.Lookup("por_celine")) &&
                      RoomArt.External(RoomArt.Lookup("book","IT_DUTY")) &&
                      !RoomArt.External(RoomArt.Lookup("letter","IT_LETTER_OPEN")) &&
                      !RoomArt.External(RoomArt.Lookup("por_noel")) && RoomArt.Lookup("por_noel") &&
                      RoomArt.Lookup("letter","IT_LETTER_OPEN"), "External PNG overrides and invalid fallback");
            }
            yield return Shot("Art-01-Room");
            for(int i=1;i<4;i++)
            {
                yield return Use(controls+"Light"+i);
                Check(bg.material.GetVector("_Grade")[i]>.99f,"Preset "+i);
                yield return Shot("Art-0"+(i+1)+"-Room");
            }
            yield return Use(controls+"Light0");
            for(int i=1;i<=6;i++)
            {
                yield return Use(controls+"Next0");
                CheckPose(one);
                Check(one.texture==RoomArt.Lookup(RoomArt.People[i]),"Preview ID "+i);
                if(Flag("-ui-review"))yield return Shot("Portrait-"+i);
            }
            yield return Use(controls+"Next1");
            yield return Use(controls+"Prev2");
            CheckPose(one);CheckPose(two);
            Check(one.texture!=two.texture &&
                  two.rectTransform.anchoredPosition.x-one.rectTransform.anchoredPosition.x>one.rectTransform.rect.width &&
                  stage.Find(world+"Foreground").childCount==4 && stage.Find(world+"Hotspots").childCount==0,"Pair and non-interactive props");
            yield return Shot("Art-05-Pair");
            yield return Use(controls+"Guides");
            Check(Find("Narrative/ArtGuides/Desk").GetComponent<RectTransform>().anchoredPosition.y==-575,"Desk guide");
            yield return Shot("Art-07-Guides");
            yield return Use(controls+"Guides");
            yield return Use(controls+"Light2");
            yield return Shot("Art-06-Night");
            yield return Use(controls+"Empty");
            Check(!one.enabled&&!two.enabled&&stage.Find(world+"Foreground").childCount==0,"Empty reset");
            yield return Use(controls+"Light0");
            yield return ReviewArt();
            yield return Use(controls+"Return");
            Check(Find(menu+"New") && state==Story.State && Snapshot().SequenceEqual(files) &&
                  !stage.Find("Narrative/ArtGuides").gameObject.activeSelf,"Art preview preserves story and files");
        }

        void CheckRoomPage(StoryNode page)
        {
            var props=stage.Find(world+"Foreground");
            var hits=stage.Find(world+"Hotspots");
            var background=Surface("Backdrops/Background");
            if(page.type=="ending")return;
            if(!string.IsNullOrEmpty(Story.State.portrait))
            {
                var actor=Surface("Portraits/Portrait");
                Check(actor.enabled && actor.texture==RoomArt.Lookup(Story.State.portrait) &&
                    actor.rectTransform.sizeDelta==new Vector2(402,536) && actor.rectTransform.anchoredPosition.y==-307,
                    "Story pose "+Node);
            }
            string[] active=page.items??Array.Empty<string>();
            Check(hits.childCount==active.Length && !Surface("Portraits/PreviewPartner").enabled &&
                background.texture==RoomArt.Lookup(Story.State.background),"Desk authority and BG "+Node);
            foreach(string item in active)
            {
                var prop=Surface("Foreground/"+item+"/Object");
                var button=hits.Find(item).GetComponent<Button>();
                var label=stage.Find(desk+item+"Label");
                var zone=(RectTransform)button.transform;
                var bounds=new Vector3[4];
                prop.rectTransform.GetWorldCorners(bounds);
                Check(bounds.All(c=>zone.rect.Contains(zone.InverseTransformPoint(c))) &&
                      Mathf.Abs(zone.anchoredPosition.x-((RectTransform)label).anchoredPosition.x)<.01f,"Aligned zone "+item);
                Check(prop.enabled && !prop.raycastTarget && prop.texture==RoomArt.Lookup(Story.ObjectFor(item).image,item) &&
                      button.targetGraphic.transform.parent==label && button.GetComponent<Image>().color.a==0 &&
                      label.GetComponentsInChildren<Graphic>().All(g=>!g.raycastTarget),"Separated art, label and hit "+item);
            }
            if(page.id=="A1_03_L007"||page.id=="A4_06_L019")
                Check(props.Find("IT_LETTER_SEALED") && hits.childCount==0,"Sealed decoration");
            if(page.id=="A1_03_store_F001" || page.id=="A4_03_L007" || page.id=="A4_06_return_letter_F001" || page.id=="A4_06_store_letter_F004")
                Check(props.childCount==0,"Cleared "+Node);
            if(page.id=="A4_06_L023" || page.id=="A4_06_L024")
                Check(props.Find("IT_LETTER_OPEN") && hits.childCount==(page.id=="A4_06_L024"?1:0),"Open letter gate "+Node);
            if(page.id=="A4_01_L004")Check(!props.Find("IT_PERM_ORDER"),"Order withheld before title");
            if(page.id=="E_M01_L001" || page.id=="E_T01_L001" || page.id=="E_T01_L002" || page.id=="E_C01_L001")Check(props.childCount==0,"Stored packet");
            if(page.origin!="E_M02")Check(!props.Find("IT_CHAIR_FIXED"),"No early repaired chair "+Node);
            if(page.id=="E_M02_menu" || page.id=="E_T02_menu" || page.id=="E_C02_menu")
                Check(props.childCount==2 && props.Find(page.origin=="E_M02"?"IT_CHAIR_FIXED":page.origin=="E_T02"?
                    "IT_RECEIPT_TESTIMONY":"IT_BASE_EXTRACT"),"Epilogue table "+page.origin);
            if(page.id=="A3_05_L008"||page.id=="A3_05_L009")
                Check(Mathf.Abs(background.material.GetFloat("_Lamp")-(page.id=="A3_05_L008"?.07f:.55f))<.001f,"Night light "+Node);
            if(page.origin=="E_M02"||page.origin=="E_T02"||page.origin=="E_C02")
                Check(background.material.GetVector("_Grade").w>.99f,"Day 35 "+Node);
        }
    }
}
#endif
