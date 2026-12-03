using System.Collections.Generic;
using UnityEngine;

public class MPButton : MonoBehaviour
{
    [SerializeField] private MovingPlatform platform;
    private readonly HashSet<Collider2D> occupants = new HashSet<Collider2D>();

    private void Start()
    {
        Collider2D buttonCollider = GetComponent<Collider2D>();
        if (platform == null || buttonCollider == null || !buttonCollider.isTrigger)
        {
            Debug.LogError("The moving platform button needs a platform and a trigger collider.", this);
            enabled = false;
            return;
        }

        platform.ConfigureForButton();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if ((PushPullBox.IsBox(other) || (!(other is CircleCollider2D) &&
            (other.CompareTag("Pigeon") || other.CompareTag("Rat")))) && occupants.Add(other))
        {
            platform.PowerPlatform(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (occupants.Remove(other) && occupants.Count == 0)
        {
            platform.PowerPlatform(false);
        }
    }

    private void OnDisable()
    {
        occupants.Clear();
        if (platform != null)
        {
            platform.PowerPlatform(false);
        }
    }
}
