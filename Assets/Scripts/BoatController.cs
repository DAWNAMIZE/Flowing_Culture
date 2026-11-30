using UnityEngine;

/// <summary>
/// Drives the Boathouse_Player houseboat. The player takes control by interacting
/// with the ThrottleLever, then steers with the joystick and sets speed with the throttle.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class BoatController : MonoBehaviour
{
    public static BoatController Instance { get; private set; }
    public static bool IsControlling { get { return Instance != null && Instance.controlling; } }

    [Header("Movement")]
    [Tooltip("Local axis that points toward the bow of the boat.")]
    [SerializeField] private Vector3 localForward = Vector3.right;
    [SerializeField] private float maxSpeed = 9f;
    [SerializeField] private float acceleration = 3.2f;
    [SerializeField] private float deceleration = 1.8f;
    [SerializeField] private float turnSpeed = 34f;
    [SerializeField] private float minimumTurnFactor = 0.28f;

    [Header("River Bounds")]
    [SerializeField] private float waterTopY = 3.74f;
    [SerializeField] private Vector2 waterMin = new Vector2(-141f, -149f);
    [SerializeField] private Vector2 waterMax = new Vector2(158f, 236f);
    [SerializeField] private float edgeMargin = 20f;

    [Header("Floating Motion")]
    [SerializeField] private float bobHeight = 0.05f;
    [SerializeField] private float bobSpeed = 0.9f;
    [SerializeField] private float pitchAmount = 0.7f;
    [SerializeField] private float rollAmount = 1.1f;

    private Rigidbody rb;
    private Transform player;
    private CharacterController playerController;
    private PlayerMovement playerMovement;
    private FPSMouseLook playerLook;
    private Camera playerCamera;
    private BoatCamera boatCamera;
    private GameUI ui;

    private bool controlling;
    private float currentSpeed;
    private float yaw;
    private float baseY;
    private float bobTime;

    public bool HasControl { get { return controlling; } }
    public float Yaw { get { return yaw; } }
    public float CurrentThrottle { get; private set; }

    private void Awake()
    {
        Instance = this;

        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.None;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        yaw = transform.eulerAngles.y;
        baseY = transform.position.y;

        GameObject water = GameObject.Find("WaterVolume");
        if (water != null)
        {
            Renderer waterRenderer = water.GetComponent<Renderer>();
            if (waterRenderer != null)
            {
                Bounds bounds = waterRenderer.bounds;
                waterMin = new Vector2(bounds.min.x, bounds.min.z);
                waterMax = new Vector2(bounds.max.x, bounds.max.z);
                waterTopY = bounds.max.y;
            }
        }
    }

    private void Start()
    {
        boatCamera = Object.FindFirstObjectByType<BoatCamera>();
        ui = Object.FindFirstObjectByType<GameUI>();
    }

    private void Update()
    {
        if (!controlling) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        float throttle = MobileInput.Throttle;
        float keyboardThrottle = Input.GetAxisRaw("Vertical");
        if (Mathf.Abs(keyboardThrottle) > 0.1f) throttle = keyboardThrottle;
        CurrentThrottle = throttle;

        float steer = MobileInput.Move.x;
        float keyboardSteer = Input.GetAxisRaw("Horizontal");
        if (Mathf.Abs(keyboardSteer) > 0.1f) steer = keyboardSteer;

        float targetSpeed = Mathf.Clamp(throttle, -1f, 1f) * maxSpeed;
        float rate = Mathf.Abs(targetSpeed) > Mathf.Abs(currentSpeed) ? acceleration : deceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.deltaTime);

        float speedRatio = Mathf.Abs(currentSpeed) / Mathf.Max(0.01f, maxSpeed);
        float direction = currentSpeed < -0.05f ? -1f : 1f;
        float turnFactor = Mathf.Lerp(minimumTurnFactor, 1f, speedRatio);
        yaw += steer * turnSpeed * Time.deltaTime * turnFactor * direction;

        Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 forward = (yawRotation * localForward).normalized;

        Vector3 nextPosition = rb.position + forward * currentSpeed * Time.deltaTime;
        float minX = waterMin.x + edgeMargin;
        float maxX = waterMax.x - edgeMargin;
        float minZ = waterMin.y + edgeMargin;
        float maxZ = waterMax.y - edgeMargin;

        float clampedX = Mathf.Clamp(nextPosition.x, minX, maxX);
        float clampedZ = Mathf.Clamp(nextPosition.z, minZ, maxZ);
        if (!Mathf.Approximately(clampedX, nextPosition.x) || !Mathf.Approximately(clampedZ, nextPosition.z))
        {
            currentSpeed *= 0.4f;
        }
        nextPosition.x = clampedX;
        nextPosition.z = clampedZ;

        bobTime += Time.deltaTime;
        nextPosition.y = baseY + Mathf.Sin(bobTime * bobSpeed) * bobHeight;

        float pitch = Mathf.Sin(bobTime * 0.75f) * pitchAmount;
        float roll = Mathf.Sin(bobTime * 0.55f + 1.3f) * rollAmount;
        Quaternion targetRotation = Quaternion.Euler(pitch, yaw, roll);

        rb.MovePosition(nextPosition);
        rb.MoveRotation(targetRotation);
    }

    public void EnterControl(PlayerInteractor pilot)
    {
        if (controlling) return;

        if (pilot == null) pilot = Object.FindFirstObjectByType<PlayerInteractor>();
        if (pilot == null)
        {
            Debug.LogWarning("[BoatController] No player found to take the helm.");
            return;
        }

        player = pilot.transform;
        playerController = player.GetComponent<CharacterController>();
        playerMovement = player.GetComponent<PlayerMovement>();
        playerLook = player.GetComponentInChildren<FPSMouseLook>(true);
        playerCamera = player.GetComponentInChildren<Camera>(true);

        controlling = true;
        currentSpeed = 0f;
        CurrentThrottle = 0f;
        yaw = transform.eulerAngles.y;
        baseY = transform.position.y;

        if (playerController != null) playerController.enabled = false;
        if (playerMovement != null) playerMovement.enabled = false;
        if (playerLook != null) playerLook.enabled = false;
        if (playerCamera != null) playerCamera.gameObject.SetActive(false);

        player.SetParent(transform, true);

        if (boatCamera == null) boatCamera = Object.FindFirstObjectByType<BoatCamera>();
        if (boatCamera != null) boatCamera.Activate(transform);

        if (ui == null) ui = Object.FindFirstObjectByType<GameUI>();
        if (ui != null) ui.SetBoatMode(true);

        Debug.Log("[BoatController] Player took the helm.");
    }

    public void ExitControl()
    {
        if (!controlling) return;

        controlling = false;
        currentSpeed = 0f;
        CurrentThrottle = 0f;

        if (player != null)
        {
            player.SetParent(null, true);

            Vector3 position = player.position;
            if (position.y < waterTopY + 0.2f) position.y = waterTopY + 0.2f;
            player.position = position;
        }

        if (playerController != null) playerController.enabled = true;
        if (playerMovement != null)
        {
            playerMovement.enabled = true;
            playerMovement.ResetVerticalVelocity();
        }

        PlayerHealth playerHealth = player != null ? player.GetComponent<PlayerHealth>() : null;
        if (playerHealth != null) playerHealth.ResetFallTracking();
        if (playerLook != null) playerLook.enabled = true;
        if (playerCamera != null) playerCamera.gameObject.SetActive(true);

        Quaternion flatRotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 flatPosition = rb.position;
        flatPosition.y = baseY;
        rb.MovePosition(flatPosition);
        rb.MoveRotation(flatRotation);

        if (boatCamera == null) boatCamera = Object.FindFirstObjectByType<BoatCamera>();
        if (boatCamera != null) boatCamera.Deactivate();

        if (ui == null) ui = Object.FindFirstObjectByType<GameUI>();
        if (ui != null) ui.SetBoatMode(false);

        player = null;
        Debug.Log("[BoatController] Player left the helm.");
    }

    public void ApplyPose(Vector3 position, float yawDegrees)
    {
        if (controlling) ExitControl();

        yaw = yawDegrees;
        baseY = position.y;
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);

        transform.SetPositionAndRotation(position, rotation);
        if (rb != null)
        {
            rb.position = position;
            rb.rotation = rotation;
        }
        currentSpeed = 0f;
        bobTime = 0f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
