using UnityEngine;
using UnityEngine.EventSystems;

public class FPSMouseLook : MonoBehaviour
{
    [SerializeField] private float mouseSensitivity = 100f;
    [SerializeField] private float touchSensitivity = 0.16f;
    [SerializeField] private Transform playerBody;

    private float xRotation = 0f;
    private int lookFinger = int.MinValue;

    void Start()
    {
        if (playerBody == null) playerBody = transform.root;
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            UnlockCursor();
            return;
        }

        if (BoatController.IsControlling) return;

        bool mobile = Application.isMobilePlatform || Input.touchCount > 0;

        if (mobile)
        {
            HandleTouchLook();
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            LockCursor();
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;
        ApplyLook(mouseX, mouseY);
    }

    private void HandleTouchLook()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);

            if (touch.phase == TouchPhase.Began)
            {
                if (lookFinger == int.MinValue &&
                    touch.position.x > Screen.width * 0.4f &&
                    !IsPointerOverUI(touch.fingerId))
                {
                    lookFinger = touch.fingerId;
                }
            }
            else if (touch.fingerId == lookFinger && touch.phase == TouchPhase.Moved)
            {
                Vector2 delta = touch.deltaPosition;
                ApplyLook(delta.x * touchSensitivity, delta.y * touchSensitivity);
            }
            else if (touch.fingerId == lookFinger &&
                     (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled))
            {
                lookFinger = int.MinValue;
            }
        }
    }

    private void ApplyLook(float deltaX, float deltaY)
    {
        xRotation -= deltaY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        if (playerBody != null) playerBody.Rotate(Vector3.up * deltaX);
    }

    private static bool IsPointerOverUI(int fingerId)
    {
        if (EventSystem.current == null) return false;
        return EventSystem.current.IsPointerOverGameObject(fingerId);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && GameManager.Instance != null && GameManager.Instance.IsPlaying && !Application.isMobilePlatform)
        {
            LockCursor();
        }
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
