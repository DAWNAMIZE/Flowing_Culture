using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Third-person chase camera for the houseboat. Touch-drag on the right side of the
/// screen to orbit around the boat while it is being driven.
/// </summary>
public class BoatCamera : MonoBehaviour
{
    public static BoatCamera Instance { get; private set; }

    [Header("Framing")]
    [SerializeField] private float distance = 52f;
    [SerializeField] private float height = 5f;
    [SerializeField] private float lookHeight = 5f;
    [SerializeField] private float lookAhead = 6f;
    [SerializeField] private float smoothTime = 0.25f;

    [Header("Orbit")]
    [SerializeField] private float defaultYaw = 25f;
    [SerializeField] private float defaultPitch = 9f;
    [SerializeField] private float minPitch = 8f;
    [SerializeField] private float maxPitch = 55f;
    [SerializeField] private float touchSensitivity = 0.16f;

    [Header("World")]
    [SerializeField] private float waterTopY = 3.74f;
    [SerializeField] private float minHeightAboveWater = 3.5f;

    private Transform target;
    private Camera cam;
    private AudioListener audioListener;
    private Vector3 velocity;
    private float orbitYaw;
    private float orbitPitch;
    private int orbitFinger = int.MinValue;
    private bool active;

    private void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        audioListener = GetComponent<AudioListener>();
        SetComponentsEnabled(false);
    }

    public void Activate(Transform boat)
    {
        target = boat;
        orbitYaw = defaultYaw;
        orbitPitch = defaultPitch;
        orbitFinger = int.MinValue;
        active = true;
        SetComponentsEnabled(true);
        SnapToTarget();
    }

    public void Deactivate()
    {
        active = false;
        target = null;
        orbitFinger = int.MinValue;
        SetComponentsEnabled(false);
    }

    private void SetComponentsEnabled(bool enabledState)
    {
        if (cam != null) cam.enabled = enabledState;
        if (audioListener != null) audioListener.enabled = enabledState;
    }

    private void LateUpdate()
    {
        if (!active || target == null) return;

        HandleOrbitInput();

        Vector3 desired;
        Quaternion lookRotation;
        ComputePose(out desired, out lookRotation);

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
    }

    private void SnapToTarget()
    {
        if (target == null) return;

        Vector3 desired;
        Quaternion lookRotation;
        ComputePose(out desired, out lookRotation);

        transform.position = desired;
        transform.rotation = lookRotation;
        velocity = Vector3.zero;
    }

    private void ComputePose(out Vector3 position, out Quaternion rotation)
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(target.right, Vector3.up);
        if (flatForward.sqrMagnitude < 0.0001f) flatForward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
        if (flatForward.sqrMagnitude < 0.0001f) flatForward = Vector3.forward;
        flatForward.Normalize();

        Vector3 lookPoint = target.position + Vector3.up * lookHeight + flatForward * lookAhead;

        Quaternion orbit = Quaternion.AngleAxis(orbitYaw, Vector3.up);
        Vector3 back = orbit * (-flatForward);

        float pitchRad = orbitPitch * Mathf.Deg2Rad;
        float horizontalDistance = distance * Mathf.Cos(pitchRad);
        float verticalDistance = height + distance * Mathf.Sin(pitchRad);

        position = lookPoint + back * horizontalDistance + Vector3.up * verticalDistance;
        if (position.y < waterTopY + minHeightAboveWater) position.y = waterTopY + minHeightAboveWater;

        rotation = Quaternion.LookRotation(lookPoint - position, Vector3.up);
    }

    private void HandleOrbitInput()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);

            if (touch.phase == TouchPhase.Began)
            {
                if (orbitFinger == int.MinValue &&
                    touch.position.x > Screen.width * 0.4f &&
                    !IsPointerOverUI(touch.fingerId))
                {
                    orbitFinger = touch.fingerId;
                }
            }
            else if (touch.fingerId == orbitFinger && (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary))
            {
                Vector2 delta = touch.deltaPosition;
                orbitYaw += delta.x * touchSensitivity;
                orbitYaw = Mathf.Clamp(orbitYaw, -80f, 80f);
                orbitPitch = Mathf.Clamp(orbitPitch - delta.y * touchSensitivity, minPitch, maxPitch);
            }
            else if (touch.fingerId == orbitFinger &&
                     (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled))
            {
                orbitFinger = int.MinValue;
            }
        }
    }

    private static bool IsPointerOverUI(int fingerId)
    {
        if (EventSystem.current == null) return false;
        return EventSystem.current.IsPointerOverGameObject(fingerId);
    }
}
