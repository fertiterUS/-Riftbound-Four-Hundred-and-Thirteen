#if UNITY_EDITOR || GK_ACCEPTANCE
using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        bool crossed,captioned,tremor,dimmed,sawPanel,faded,portraitFade,expanded,contracted;
        bool savedCross,savedCard;
        float lastInspectionScale;
        void LateUpdate()
        {
            if(!stage || !game.InTransition)return;
            var mount=stage.Find("Narrative")?null:stage.Find("BookTransition/Spread/Miniature");
            var live=mount?mount:stage;
            float blend=live.Find(world+"Backdrops/Crossfade").GetComponent<RawImage>().color.a;
            float words=stage.Find("Intertitle").GetComponent<CanvasGroup>().alpha;
            float alpha=live.Find(mount?"Narrative/ReadingLayer/Page":"Narrative/Page").GetComponent<CanvasGroup>().alpha;
            float level=live.Find(world+"Atmosphere/Exposure").GetComponent<Image>().color.a;
            float black=stage.Find("Fade").GetComponent<Image>().color.a;
            float figure=live.Find(world+"Portraits/Portrait").GetComponent<RawImage>().color.a;
            crossed|=blend>.03f && blend<.97f;
            captioned|=words>.8f;
            dimmed|=level>.005f && level<.18f;
            tremor|=live.Find("Narrative/Viewport/Scenery").localScale.x>1.00001f;
            sawPanel|=alpha>.01f && alpha<.99f;
            faded|=black>.01f && black<.99f;
            portraitFade|=figure>.03f && figure<.97f;
            var item=stage.Find(win+"Item");
            if(!item){lastInspectionScale=0;return;}
            float scale=item.localScale.x;
            if(scale>.65f && scale<.999f)
            {
                expanded|=lastInspectionScale>0&&lastInspectionScale<scale;
                contracted|=lastInspectionScale>scale;
            }
            lastInspectionScale=scale;
        }

        void CheckLight()
        {
            var s=Story.State;
            var exposure=Find(world+"Atmosphere/Exposure").GetComponent<Image>();
            var spot=Find(world+"Atmosphere/Lantern").GetComponent<Filigree>();
            Check(Mathf.Abs(exposure.color.a-s.darkness)<.001f,"Brightness matches state");
            Check((spot.color.a>0)==(s.glow>0),"Light enabled matches state");
            if(s.glow>0)
                Check(spot.rectTransform.sizeDelta==new Vector2(s.lightW,s.lightH) &&
                    spot.rectTransform.anchoredPosition==new Vector2(s.lightX+s.lightW/2,-s.lightY-s.lightH/2),"Light location");
        }

        IEnumerator CaptureCue()
        {
            string name=null;
            if(!savedCross)
            {
                float alpha=stage.Find(world+"Backdrops/Crossfade").GetComponent<RawImage>().color.a;
                if(alpha>.4f && alpha<.7f){ savedCross=true;name="11-crossfade"; }
            }
            if(!savedCard && stage.Find("Intertitle").GetComponent<CanvasGroup>().alpha>.98f)
            {savedCard=true;name="12-caption";}
            if(name==null)yield break;
            yield return new WaitForEndOfFrame();
            var frame=CaptureFrame();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),frame.EncodeToPNG());
            Destroy(frame);
        }

        IEnumerator Feedback()
        {
            var button=Find(menu+"Settings");
            var text=(RectTransform)button.Find("Text");
            var rect=(RectTransform)button;
            var at=rect.anchoredPosition;
            var rest=text.anchoredPosition;
            var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
            ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(.23f);
            Check(text.anchoredPosition.y>rest.y,"Button hover");
            ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerDownHandler);
            Check(text.anchoredPosition.y<rest.y,"Button press");
            ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerExitHandler);
            yield return new WaitForSecondsRealtime(.27f);
            Check(text.anchoredPosition==rest && rect.anchoredPosition==at,"Button reset, fixed hitbox");
        }

        #if UNITY_EDITOR
        IEnumerator PreviewChecks()
        {
            const string desk="Development/Inspector/Desk/";
            yield return Ready();
            Check(Node=="TEST_SAVE_B" && Story.GetVar("route")=="B","Launch from selected node");
            Check(Story.State.clues.Count==1 && Story.State.portrait=="shade","Selected node preconditions");
            CheckLight();
            yield return Tap("Development/Toggle");
            Check(Find(desk+"Current").GetComponent<TMP_Text>().text.Contains(Node),"Debug node");
            Check(stage.Find(desk+"StateRows/Clue2")!=null,"Debug clues");
            Find(desk+"Key").GetComponent<TMP_InputField>().text="route";
            Find(desk+"Value").GetComponent<TMP_InputField>().text="A";
            yield return Tap(desk+"Set");
            Check(Story.GetVar("route")=="A","Edit var in tool");
            Find(desk+"NodeInput").GetComponent<TMP_InputField>().text="TEST_CROSS_IN";
            yield return Tap(desk+"Jump");
            Check(game.InTransition,"Jump triggered a cue");
            yield return Tap("Development/Toggle",true);
            yield return Tap(desk+"Skip",true);
            yield return Ready();
            Check(Node=="TEST_EVENT_03" && Story.State.background=="mist" &&
                !stage.Find("Intertitle").gameObject.activeSelf &&
                !Find(world+"Backdrops/Crossfade").GetComponent<RawImage>().enabled,"Skip landed on stable page");
            yield return Tap("Development/Toggle");yield return Tap(desk+"Reset");
            yield return Ready();
            Check(Node=="TEST_EVENT_01"&&Story.State.clues.Count==0&&Story.State.variables.Count==0,"Reset current progress");
        }
        #endif
    }
}
#endif
