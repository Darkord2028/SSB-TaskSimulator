using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

public class OnScreenTouchpad : OnScreenControl, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [InputControl(layout = "Vector2")]
    [SerializeField] private string m_ControlPath = "<Gamepad>/rightStick";

    private Vector2 m_CurrentDelta;

    protected override string controlPathInternal
    {
        get => m_ControlPath;
        set => m_ControlPath = value;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        m_CurrentDelta = Vector2.zero;
        SendValueToControl(m_CurrentDelta);
    }

    public void OnDrag(PointerEventData eventData)
    {
        m_CurrentDelta = new Vector2(eventData.delta.x / Screen.width, eventData.delta.y / Screen.height);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        m_CurrentDelta = Vector2.zero;
        SendValueToControl(m_CurrentDelta);
    }

    private void Update()
    {
        SendValueToControl(m_CurrentDelta);
        m_CurrentDelta = Vector2.zero;
    }
}