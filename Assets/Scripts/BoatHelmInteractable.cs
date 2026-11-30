using UnityEngine;

/// <summary>
/// Sits on the boat's ThrottleLever. Taking the helm hands control to the BoatController.
/// </summary>
public class BoatHelmInteractable : Interactable
{
    private BoatController boat;

    private void Awake()
    {
        boat = GetComponentInParent<BoatController>();
        if (string.IsNullOrEmpty(prompt) || prompt == "Interact") prompt = "Take the Helm";
    }

    public override bool CanInteract(PlayerInteractor player)
    {
        return boat != null && !BoatController.IsControlling && isActiveAndEnabled;
    }

    public override void Interact(PlayerInteractor player)
    {
        if (boat == null) boat = GetComponentInParent<BoatController>();
        if (boat != null) boat.EnterControl(player);
    }
}
