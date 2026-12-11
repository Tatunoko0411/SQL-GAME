using UnityEngine;
using UnityEngine.EventSystems;

namespace Common
{
    /// <summary>クレジット画面の Viewport 上のタッチを CreditsController に伝える（押している間は早送り）。</summary>
    public class CreditsPointerRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public CreditsController target;
        public void OnPointerDown(PointerEventData e) => target.SetHeld(true);
        public void OnPointerUp(PointerEventData e) => target.SetHeld(false);
    }
}
