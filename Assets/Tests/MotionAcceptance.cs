#if UNITY_EDITOR || GK_ACCEPTANCE
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        bool observeLeaves;
        Transform lastStack;

        void ObserveLeaves()
        {
            var stack=stage.Find("BookTransition/Spread/Leaves");
            if(!stack || stack==lastStack)return;
            lastStack=stack;
            log.Add("Turn "+Node+" leaves="+stack.childCount+" frame="+Time.frameCount);
        }

        IEnumerator FilmChange(string path,string clip,int expected)
        {
            string destination=Path.Combine(folder,clip);
            Directory.CreateDirectory(destination);
            int frame=0;
            Time.captureFramerate=30;
            IEnumerator RecordChange(int count)
            {
                for(int i=0;i<count;i++)
                {
                    yield return new WaitForEndOfFrame();
                    var pic=CaptureFrame();
                    File.WriteAllBytes(Path.Combine(destination,frame.ToString("D4")+".jpg"),pic.EncodeToJPG(95));
                    Destroy(pic);
                    frame++;
                    yield return null;
                }
            }
            bool returning=clip.StartsWith("Return",System.StringComparison.Ordinal);
            var trigger=Find(path);
            var evt=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
            if(returning)
            {
                yield return RecordChange(8);
                ExecuteEvents.Execute(trigger.gameObject,evt,ExecuteEvents.pointerEnterHandler);
                yield return RecordChange(7);
                ExecuteEvents.Execute(trigger.gameObject,evt,ExecuteEvents.pointerDownHandler);
                yield return RecordChange(3);
                ExecuteEvents.Execute(trigger.gameObject,evt,ExecuteEvents.pointerUpHandler);
            }
            else yield return RecordChange(15);
            yield return Tap(path);
            Check(game.InTransition,"Input guarded on "+clip);
            yield return RecordChange(returning?12:4);
            var opened=Find("BookTransition/Spread");
            Check(opened.Find("Leaves").childCount==expected,clip+" expected turns "+expected);
            var stamp=opened.Find("Moment").GetComponent<TMPro.TMP_Text>();
            if(returning)
            {
                var original=Find("BookTransition/Spread/Miniature/Narrative");
                if(clip=="ReturnEnd")
                {
                    string title=original.Find("Overlay/Window/Name").GetComponent<TMPro.TMP_Text>().text;
                    Check(title==stamp.text && title.StartsWith("《"),"Ending miniature is captioned with the result");
                }
                float early=opened.localScale.x;
                yield return RecordChange(18);
                Check(early>opened.localScale.x && opened.localScale.x<1.3f,"Room recedes to right page");
                var continued=Find(menu+"Continue").GetComponent<Button>();
                continued.onClick.Invoke();
                Check(game.InTransition && original.parent==opened.Find("Miniature"),"Input held until cover rests");
            }
            if(clip=="Dawn")
            {
                Check(!stamp.enabled,"Night clock hidden beneath daybreak card");
                yield return RecordChange(15);
                Check(stamp.enabled && stamp.text.Contains("08:35"),"New leaf uses morning clock");
            }
            while(game.InTransition && frame<220)yield return RecordChange(1);
            Check(!game.InTransition && !stage.Find("BookTransition"),clip+" completed");
            if(returning)
            {
                Check(Find(menu+"Continue").GetComponent<Button>().interactable && !stage.Find("Narrative").gameObject.activeSelf,
                    "Usable menu over inactive story");
                Check(!stage.Find("Overlay").gameObject.activeSelf && stage.Find("Narrative/Page") &&
                    stage.Find("Narrative").localScale==Vector3.one,"Restored hierarchy on "+clip);
            }
            yield return RecordChange(35);
            Time.captureFramerate=0;
            yield return Stable();
        }

        IEnumerator Film()
        {
            yield return Stable();
            yield return KeyReview();
            yield return Stable();
            var title=Find(menu+"New").GetComponent<Button>();
            var play=Find(menu+"Settings").GetComponent<Button>();
            var room=stage.Find("Narrative") as RectTransform;
            var camera=room.Find("Viewport") as RectTransform;
            var input=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
            Time.captureFramerate=30;
            int index=0;
            string frames=Path.Combine(folder,"Frames");
            Directory.CreateDirectory(frames);
            IEnumerator Record(int count)
            {
                for(int i=0;i<count;i++)
                {
                    yield return new WaitForEndOfFrame();
                    var pic=CaptureFrame();
                    File.WriteAllBytes(Path.Combine(frames,index.ToString("D4")+".jpg"),pic.EncodeToJPG(95));
                    Destroy(pic);
                    index++;
                    yield return null;
                }
            }
            IEnumerator ClickTarget(Button b,string path)
            {
                ExecuteEvents.Execute(b.gameObject,input,ExecuteEvents.pointerEnterHandler);
                yield return Record(8);
                ExecuteEvents.Execute(b.gameObject,input,ExecuteEvents.pointerDownHandler);
                yield return Record(3);
                ExecuteEvents.Execute(b.gameObject,input,ExecuteEvents.pointerUpHandler);
                log.Add("Click "+path+" frame="+index+" delta="+Time.unscaledDeltaTime);
                yield return Tap(path);
                Check(game.InTransition,"Motion on click "+path);
                ExecuteEvents.Execute(b.gameObject,input,ExecuteEvents.pointerExitHandler);
            }
            yield return Record(12);
            yield return ClickTarget(play,menu+"Settings");
            title.onClick.Invoke();
            yield return Record(34);
            Check(!game.InTransition && Story.State==null,"Duplicate click ignored while unfolding");
            yield return ClickTarget(Find(win+"Cancel").GetComponent<Button>(),win+"Cancel");
            yield return Record(17);
            Check(!stage.Find("Overlay").gameObject.activeSelf,"Window rolled away");
            yield return ClickTarget(title,menu+"New");
            play.onClick.Invoke();
            yield return Record(16);
            var spread=Find("BookTransition/Spread");
            Check(spread.Find("Leaves").childCount==3,"Opening turns three leaves");
            Check(!stage.Find("Overlay").gameObject.activeSelf,"No re-entry during the turn");
            yield return Record(27);
            Check(room.parent==spread.Find("Miniature") && room.gameObject.activeInHierarchy,"Original room in the page");
            yield return Record(87);
            Check(!game.InTransition && Node=="A1_01_L001","Opening stays on the first line");
            Check(room.parent==stage && room.localScale==Vector3.one && camera.localScale==Vector3.one &&
                camera.anchoredPosition==new Vector2(960,-360) && !stage.Find("BookTransition"),"Camera and hierarchy restored");
            Time.captureFramerate=0;
            log.Add("Frames "+index);
            yield return Use(ui+"Pause");
            yield return Use(win+"Settings");
            yield return Use(win+"Cancel");
            yield return Use(win+"Home");
            if(Flag("-cover-return"))
            {
                yield return Use(win+"Return");
                Check(Node=="A1_01_L001" && room.gameObject.activeSelf && !stage.Find("BookTransition"),"Cancel stays in room");
                yield return Use(ui+"Pause");
                yield return Use(win+"Home");
                string auto=Path.Combine(game.StoragePath,"auto.json");
                var writeTime=File.GetLastWriteTimeUtc(auto);
                var data=File.ReadAllText(auto);
                yield return FilmChange(win+"Leave","Return",3);
                Check(File.GetLastWriteTimeUtc(auto)==writeTime && File.ReadAllText(auto)==data,"Leave without saving does not touch auto");
            }
            else yield return Use(win+"Leave");
            yield return Use(menu+"New");
            yield return Use(win+"Cancel");
            Check(!stage.Find("Overlay").gameObject.activeSelf,"Existing save confirmation cancelled");
            yield return Tap(menu+"Continue");
            yield return null;
            game.RequestSkip();
            yield return Stable();
            Check(Node=="A1_01_L001" && room.parent==stage && room.localScale==Vector3.one,"Continue can skip to the same saved page");
            if(Flag("-cover-return"))
            {
                yield return Use(ui+"Pause");yield return Use(win+"Home");
                yield return Tap(win+"Store");
                game.RequestSkip();
                yield return Stable();
                Check(stage.Find("TitleScreen").gameObject.activeSelf && !room.gameObject.activeSelf &&
                    !stage.Find("BookTransition"),"Skip return to usable cover");
                yield return Use(menu+"Settings");yield return Use(win+"Close");
            }
        }
    }
}
#endif
