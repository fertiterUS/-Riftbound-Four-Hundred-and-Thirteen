using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Gatekeeper
{
    public sealed class MenuFocus:MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public bool pinned;
        void Focus(bool hovered)
        {
            var g=GetComponent<Filigree>();
            g.highlight=pinned||hovered;
            g.Refresh();
            transform.localScale=Vector3.one*(hovered?1.045f:1);
        }
        public void OnPointerEnter(PointerEventData e) => Focus(GetComponent<Button>().interactable);
        public void OnPointerExit(PointerEventData e) => Focus(false);
        void OnDisable() => Focus(false);
    }
}
