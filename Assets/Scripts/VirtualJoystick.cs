using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Mobile touch joystick for Do Not Fall .io.
// Handles pointer drag and returns normalized (X, Y) input.
public class VirtualJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    public static Vector2 InputDirection { get; private set; } = Vector2.zero;

    [Tooltip("The outer ring / background of the joystick")]
    public RectTransform background;

    [Tooltip("The inner handle knob of the joystick")]
    public RectTransform handle;

    [Tooltip("Maximum distance the handle can move from center")]
    public float handleRange = 50f;

    private Canvas canvas;
    private Camera cam;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        if (background == null) background = GetComponent<RectTransform>();
        if (handle == null && transform.childCount > 0)
        {
            handle = transform.GetChild(0).GetComponent<RectTransform>();
        }

        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            cam = canvas.worldCamera;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 pos;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, cam, out pos))
        {
            float radius = (handleRange > 0) ? handleRange : (background.sizeDelta.x * 0.5f);
            pos = Vector2.ClampMagnitude(pos, radius);

            if (handle != null)
            {
                handle.anchoredPosition = pos;
            }

            InputDirection = pos / radius;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        InputDirection = Vector2.zero;
        if (handle != null)
        {
            handle.anchoredPosition = Vector2.zero;
        }
    }

    void OnDisable()
    {
        InputDirection = Vector2.zero;
        if (handle != null)
        {
            handle.anchoredPosition = Vector2.zero;
        }
    }
}
