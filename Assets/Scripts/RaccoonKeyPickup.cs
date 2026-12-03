using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class RaccoonKeyPickup : MonoBehaviour
{
    private void Awake()
    {
        Collider2D pickupCollider = GetComponent<Collider2D>();
        if (!pickupCollider.isTrigger)
        {
            Debug.LogError("The raccoon key collider must be a trigger.", this);
            enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            RaccoonKey.Grant();
            gameObject.SetActive(false);
        }
    }
}
