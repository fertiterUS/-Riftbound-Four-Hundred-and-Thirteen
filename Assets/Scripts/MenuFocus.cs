using UnityEngine;
namespace Gatekeeper
{
    // Preserve the menu's original serialized default action independently of the cursor.
    public sealed class MenuFocus:MonoBehaviour
    {
        public bool pinned;
        void Start()
        {
            if(!TryGetComponent<Filigree>(out var g))return;
            g.highlight=pinned;
            g.Refresh();
        }
    }
}
