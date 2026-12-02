using System.Collections.Generic;
using UnityEngine;

public class PressurePlateDoor : MonoBehaviour
{
    [SerializeField] public GameObject Door;
    [SerializeField] private Sprite unlockedDoorSprite;

    private HashSet<Collider2D> ratsOnPlate = new HashSet<Collider2D>();
    private BoxCollider2D doorCollider;
    private SpriteRenderer doorRenderer;
    private Sprite lockedDoorSprite;
    private bool lastDoorColliderEnabled;

    private void Awake()
    {
        if (Door == null)
        {
            Debug.LogError("Pressure plate requires a door reference.", this);
            enabled = false;
            return;
        }

        doorCollider = Door.GetComponent<BoxCollider2D>();
        doorRenderer = Door.GetComponent<SpriteRenderer>();
        if (doorCollider == null || doorRenderer == null || unlockedDoorSprite == null)
        {
            Debug.LogError("Pressure plate requires a door with a BoxCollider2D and SpriteRenderer, and an unlocked door sprite.", this);
            enabled = false;
            return;
        }

        lockedDoorSprite = doorRenderer.sprite;
        lastDoorColliderEnabled = doorCollider.enabled;
        if (!lastDoorColliderEnabled)
        {
            doorRenderer.sprite = unlockedDoorSprite;
        }
    }

    private void Update()
    {
        if (!EnsureDoorAvailable())
        {
            return;
        }

        bool colliderEnabled = doorCollider.enabled;
        if (colliderEnabled != lastDoorColliderEnabled)
        {
            lastDoorColliderEnabled = colliderEnabled;
            doorRenderer.sprite = colliderEnabled ? lockedDoorSprite : unlockedDoorSprite;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        AddRat(collision.collider);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        RemoveRat(collision.collider);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        AddRat(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        RemoveRat(other);
    }

    private void AddRat(Collider2D other)
    {
        if (isActiveAndEnabled && other != null && !other.isTrigger &&
            other.CompareTag("Rat") && ratsOnPlate.Add(other) && EnsureDoorAvailable())
        {
            doorCollider.enabled = false;
        }
    }

    private void RemoveRat(Collider2D other)
    {
        if (isActiveAndEnabled && ratsOnPlate.Remove(other) && ratsOnPlate.Count == 0 &&
            EnsureDoorAvailable())
        {
            doorCollider.enabled = true;
        }
    }

    private bool EnsureDoorAvailable()
    {
        if (doorCollider != null && doorRenderer != null)
        {
            return true;
        }

        enabled = false;
        return false;
    }
}
