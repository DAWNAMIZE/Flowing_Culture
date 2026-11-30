using UnityEngine;

/// <summary>
/// Base class for anything the player can use with the interact button.
/// </summary>
public abstract class Interactable : MonoBehaviour
{
    [SerializeField] protected string prompt = "Interact";

    public virtual string Prompt { get { return prompt; } }

    public abstract bool CanInteract(PlayerInteractor player);

    public abstract void Interact(PlayerInteractor player);
}
