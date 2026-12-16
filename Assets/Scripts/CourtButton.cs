using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gatekeeper
{
    // One source of visual feedback for both saved buttons and generated modal rows.
    // Only the inscription and trim move. The original hit area and click events stay intact.
    [DisallowMultipleComponent]
    public sealed class CourtButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        Button button;
        Filigree trim;
        RectTransform inscription;
        Vector2 rest;
        Vector3 restScale;
        CanvasRenderer[] dimmable;
        bool hovered,held,muted;
        float focus,pressure;
        CourtButton linked;

        public static void Bind(Button b, Filigree externalTrim=null)
        {
            if(!b)return;
            b.transition=Selectable.Transition.None;
            if(!b.TryGetComponent<CourtButton>(out var fx))fx=b.gameObject.AddComponent<CourtButton>();
            fx.button=b;
            fx.trim=externalTrim ? externalTrim : b.GetComponent<Filigree>();
            if(!fx.trim)
            {
                var edge=b.transform.Find("Edge")??b.transform.Find("Cross");
                if(edge)fx.trim=edge.GetComponent<Filigree>();
            }
            fx.inscription=(b.transform.Find("Text")??b.transform.Find("Caption")??b.transform.Find("Cross")) as RectTransform;
            if(fx.inscription)
            {
                fx.rest=fx.inscription.anchoredPosition;
                fx.restScale=fx.inscription.localScale;
            }
        }

        // A transparent item area can reference the inspection button's plate after Bind().
        CourtButton Surface()
        {
            if(trim)return this;
            if(!linked && button && button.targetGraphic && button.targetGraphic.transform!=transform)
                linked=button.targetGraphic.GetComponentInParent<CourtButton>();
            return linked && linked!=this?linked:null;
        }

        void LateUpdate()
        {
            if(!trim || !button)return;
            bool disabled=!button.enabled || !button.interactable;
            if(disabled!=muted)
            {
                muted=disabled;
                if(disabled)ResetMotion();
                // A title row has its own disabled caption color. Slot labels are added after Bind().
                if(dimmable==null)dimmable=trim.kind==Filigree.Mark.Tab?
                    new[]{trim.canvasRenderer}:GetComponentsInChildren<CanvasRenderer>(true);
                foreach(var renderer in dimmable)
                    if(renderer)renderer.SetAlpha(disabled?.56f:1);
            }
            if(muted)return;
            float hoverGoal=hovered?1:0, pressGoal=held?1:0;
            if(focus==hoverGoal && pressure==pressGoal)return;
            float delta=Time.unscaledDeltaTime;
            focus=Mathf.MoveTowards(focus,hoverGoal,delta/(hovered?.14f:.19f));
            pressure=Mathf.MoveTowards(pressure,pressGoal,delta/.13f);
            Paint();
        }

        void Paint()
        {
            float light=Mathf.SmoothStep(0,1,focus);
            if(trim)trim.Emphasize(light,pressure);
            if(!inscription)return;
            inscription.anchoredPosition=rest+Vector2.up*(light*1.5f-pressure*3);
            inscription.localScale=restScale*(1+light*.014f-pressure*.032f);
        }

        void ResetMotion()
        {
            hovered=held=false;
            focus=pressure=0;
            Paint();
        }

        void OnDisable()
        {
            ResetMotion();
            if(linked && linked!=this)linked.ResetMotion();
        }

        void OnApplicationFocus(bool focused)
        {
            if(!focused)ResetMotion();
        }

        public void OnPointerEnter(PointerEventData e)
        {
            var fx=Surface();
            if(fx && button.IsInteractable())fx.hovered=true;
        }

        public void OnPointerExit(PointerEventData e)
        {
            var fx=Surface();
            if(fx)fx.hovered=fx.held=false;
        }

        public void OnPointerDown(PointerEventData e)
        {
            var fx=Surface();
            if(!fx || !button.IsInteractable() || e.button!=PointerEventData.InputButton.Left)return;
            fx.held=true;
            fx.pressure=1;
            fx.Paint();
        }

        public void OnPointerUp(PointerEventData e)
        {
            var fx=Surface();
            if(fx && e.button==PointerEventData.InputButton.Left)fx.held=false;
        }
    }
}
