using UnityEngine;

public class BoathouseMovementParenting : MonoBehaviour
{
    private Transform playerTransform;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerTransform = other.transform;
            playerTransform.SetParent(this.transform);
            Debug.Log("Player parented to boat.");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && playerTransform == other.transform)
        {
            playerTransform.SetParent(null);
            Debug.Log("Player unparented from boat.");
            playerTransform = null;
        }
    }
}
