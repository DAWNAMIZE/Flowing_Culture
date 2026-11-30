using UnityEngine;

/// <summary>
/// Finds the closest Interactable around the player and drives the interact prompt/button.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float interactRange = 4.5f;
    [SerializeField] private float heightOffset = 0.8f;

    public Interactable Current { get; private set; }

    private GameUI ui;
    private string lastPrompt;
    private bool lastVisible;

    private void Start()
    {
        ui = Object.FindFirstObjectByType<GameUI>();
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            SetCurrent(null);
            return;
        }

        if (BoatController.IsControlling)
        {
            SetCurrent(null);
            return;
        }

        Scan();

        bool interactPressed = MobileInput.InteractRequested || Input.GetKeyDown(KeyCode.E);
        if (interactPressed)
        {
            MobileInput.InteractRequested = false;
            if (Current != null && Current.CanInteract(this)) Current.Interact(this);
        }
    }

    private void Scan()
    {
        Interactable best = null;
        float bestDistance = float.MaxValue;

        Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * heightOffset, interactRange,
            ~0, QueryTriggerInteraction.Collide);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider hit = hits[i];
            if (hit == null) continue;

            Interactable interactable = hit.GetComponentInParent<Interactable>();
            if (interactable == null || !interactable.CanInteract(this)) continue;

            float distance = Vector3.Distance(transform.position, interactable.transform.position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = interactable;
            }
        }

        SetCurrent(best);
    }

    private void SetCurrent(Interactable interactable)
    {
        Current = interactable;

        if (ui == null) ui = Object.FindFirstObjectByType<GameUI>();
        if (ui == null) return;

        bool visible = interactable != null;
        string prompt = visible ? interactable.Prompt : string.Empty;

        if (visible != lastVisible || prompt != lastPrompt)
        {
            lastVisible = visible;
            lastPrompt = prompt;
            ui.SetInteractPrompt(prompt, visible);
        }
    }
}
