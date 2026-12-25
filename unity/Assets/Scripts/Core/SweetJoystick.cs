using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SweetOnline {
    /// <summary> 通用虚拟摇杆：左下圆形底盘 + 黄色摇杆头，Value 为 -1..1 的方向。 </summary>
    public class SweetJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
        public Vector2 Value { get; private set; }

        public static SweetJoystick Create(RectTransform root, float x, float y, float size = 170f) {
            var circle = UiKit.Circle(root, x, y, size, new Color(1f, 1f, 1f, 0.38f), Color.white, 3);
            circle.raycastTarget = true;
            UiKit.Circle(circle.transform, size * 0.5f - 28f, size * 0.5f - 28f, 56f, Theme.WithAlpha(Theme.Yellow, 0.85f), Color.white, 3);
            return circle.gameObject.AddComponent<SweetJoystick>();
        }

        public static float BottomY(float size = 170f) { return App.H - 56f - size; }

        public void OnPointerDown(PointerEventData data) { UpdateValue(data); }
        public void OnDrag(PointerEventData data) { UpdateValue(data); }
        public void OnPointerUp(PointerEventData data) { Value = Vector2.zero; }

        void UpdateValue(PointerEventData data) {
            var rect = transform as RectTransform;
            if (rect == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out local)) return;
            Vector2 center = rect.rect.center; // pivot 为左上角时，中心不在 (0,0)
            Vector2 delta = local - center;
            Value = Vector2.ClampMagnitude(delta / (rect.rect.width * .5f), 1f);
        }
    }
}
