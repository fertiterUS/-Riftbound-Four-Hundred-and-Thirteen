#if UNITY_EDITOR || GK_ACCEPTANCE
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        IEnumerator PointAt(string id,string name)
        {
            var go=Find(id).gameObject;
            var e=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
            ExecuteEvents.Execute(go,e,ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(.17f);
            yield return Shot(name);
            ExecuteEvents.Execute(go,e,ExecuteEvents.pointerDownHandler);
            yield return Shot(name+"-Down");
            ExecuteEvents.Execute(go,e,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(go,e,ExecuteEvents.pointerExitHandler);
            yield return new WaitForSecondsRealtime(.18f);
        }

        IEnumerator TypeKey(Keyboard kb,Key key)
        {
            InputSystem.QueueStateEvent(kb,new KeyboardState(key));
            yield return null;
            log.Add($"Virtual device {key} enabled={kb.enabled} current={Keyboard.current==kb} pressed={kb[key].isPressed} focus={EventSystem.current.currentSelectedGameObject}");
            InputSystem.QueueStateEvent(kb,new KeyboardState());
            yield return null;
            yield return Stable();
        }

        IEnumerator KeyReview()
        {
            // A hidden capture player must accept its own virtual device even if Windows has
            // focused the user's desktop. The real player retains the project's input settings.
            var previous=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var kb=InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(kb);
            var events=EventSystem.current;
            try
            {
                yield return null;
                kb.MakeCurrent();
                events.SetSelectedGameObject(null);
                yield return TypeKey(kb,Key.Tab);
                Check(events.currentSelectedGameObject==Find(menu+"New").gameObject,"Keyboard starts on new game. Focus: "+events.currentSelectedGameObject);
                yield return TypeKey(kb,Key.DownArrow);
                Check(events.currentSelectedGameObject==Find(menu+"Settings").gameObject,"Disabled continue skipped");
                yield return TypeKey(kb,Key.Enter);
                var master=Find(win+"Master").GetComponent<Slider>();
                yield return TypeKey(kb,Key.Tab);
                Check(events.currentSelectedGameObject==master.gameObject,"First settings slider focused");
                yield return TypeKey(kb,Key.LeftArrow);
                Check(master.value==79,"Keyboard decrements by one, got "+master.value);
                yield return TypeKey(kb,Key.RightArrow);
                Check(master.value==80,"Keyboard restores slider, got "+master.value);
                yield return Shot("Keyboard-Settings");
                yield return TypeKey(kb,Key.Escape);
                Check(!stage.Find("Overlay").gameObject.activeSelf,"Keyboard dismiss");
            }
            finally { InputSystem.RemoveDevice(kb); InputSystem.settings.backgroundBehavior=previous; }
        }

        IEnumerator WorkshopReview()
        {
            yield return Use(menu+"New");
            yield return Use("Development/Toggle");
            yield return Shot("Workshop");
            yield return Use("Development/Inspector/Desk/Later");
            yield return Use("Development/Inspector/Desk/More");
            yield return Shot("Workshop-Next");
            yield return Use("Development/Inspector/Desk/Return");
            Check(Node=="A1_01_L001","Developer navigation preserves current page");
        }

        IEnumerator CoverReview()
        {
            Check(FindObjectsByType<EventSystem>().Length==1,"One event system");
            Check(game.GetComponent<GraphicRaycaster>()!=null,"Canvas raycaster");
            if(!Flag("-ui-quick"))yield return KeyReview();
            // Start the measurement with neither keyboard nor pointer focus. A stationary pointer
            // can be over Settings again when Escape uncovers the title; leave the 140 ms fade time.
            var setting=Find(menu+"Settings");
            EventSystem.current.SetSelectedGameObject(null);
            ExecuteEvents.Execute(setting.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerExitHandler);
            yield return new WaitForSecondsRealtime(.22f);
            Check(((RectTransform)setting.Find("Text")).anchoredPosition==new Vector2(276,-38),"Menu settled at layout position");
            yield return Feedback();
            yield return PointAt(menu+"Settings","Title-Hover");
            yield return Use(menu+"Quit");yield return Shot("Quit");yield return Use(win+"Cancel");
            yield return Use(menu+"Settings");yield return Shot("Settings");
            var master=Find(win+"Master").GetComponent<Slider>();
            master.value=0;
            Find(win+"Speed").GetComponent<Slider>().value=45;
            yield return Use(win+"Scale");yield return Use(win+"Larger");
            yield return Use(win+"ModeToggle");
            yield return Shot("Settings-Draft");
            yield return Use(win+"Cancel");yield return Use(menu+"Settings");
            Check(Find(win+"Master").GetComponent<Slider>().value==80,"Draft changes discarded");
            yield return Use(win+"Close");
        }

        IEnumerator DeskReview()
        {
            yield return Use(ui+"History");yield return Shot("History");yield return Use(win+"Close");
            yield return Use(ui+"Notes");yield return Shot("Records-First");yield return Use(win+"Done");
            yield return Use(ui+"Pause");yield return Shot("Pause");
            yield return Use(win+"Save");yield return Shot("Save");yield return Use(win+"Slot3");
            yield return Shot("Saved");
            yield return Use(win+"Save");yield return Use(win+"Slot3");yield return Shot("Overwrite");
            yield return Use(win+"Cancel");yield return Use(win+"Close");
            yield return Use(win+"Load");yield return Shot("Load");
            yield return Use(win+"Slot3");yield return Shot("Load-Confirm");
            yield return Use(win+"Cancel");yield return Use(win+"Close");
            yield return Use(win+"Home");yield return Shot("Home-Confirm");yield return Use(win+"Return");
            Check(Node=="A1_01_L001","Modal navigation preserves current page");
        }
    }
}
#endif
