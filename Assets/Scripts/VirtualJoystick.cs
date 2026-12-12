using UnityEngine;
using UnityEngine.EventSystems;

// Fixed-position on-screen joystick (UGUI). Put this on the joystick base
// image; drag the handle, Value returns a -1..1 vector. While no touch is
// active, Value falls back to WASD / arrow keys so desktop testing works
// through the exact same code path as mobile.
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform handle;
    public float radius = 90f;

    Vector2 _value;
    bool _touchActive;
    int _pointerId = int.MinValue;

    public Vector2 Value
    {
        get
        {
            if (_touchActive) return _value;
            float x = 0f, y = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            Vector2 kb = new Vector2(x, y);
            return kb.sqrMagnitude > 1f ? kb.normalized : kb;
        }
    }

    RectTransform BaseRect => (RectTransform)transform;

    public void OnPointerDown(PointerEventData eventData)
    {
        _touchActive = true;
        _pointerId = eventData.pointerId;
        UpdateFromEvent(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_touchActive || eventData.pointerId != _pointerId) return;
        UpdateFromEvent(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != _pointerId) return;
        _touchActive = false;
        _pointerId = int.MinValue;
        _value = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
    }

    void UpdateFromEvent(PointerEventData eventData)
    {
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                BaseRect, eventData.position, eventData.pressEventCamera, out local))
            return;

        Vector2 clamped = local;
        if (clamped.magnitude > radius) clamped = clamped.normalized * radius;
        _value = clamped / radius;
        if (handle != null) handle.anchoredPosition = clamped;
    }
}
