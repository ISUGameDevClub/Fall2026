using System.Collections.Generic;
using UnityEngine;

public class PressurePlateDoor : MonoBehaviour
{
    [SerializeField] public GameObject Door;
    [SerializeField] private Sprite unlockedDoorSprite;

    private HashSet<Collider2D> occupantsOnPlate = new HashSet<Collider2D>();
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
        AddOccupant(collision.collider);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        RemoveOccupant(collision.collider);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        AddOccupant(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        RemoveOccupant(other);
    }

    private void AddOccupant(Collider2D other)
    {
        if (isActiveAndEnabled && other != null &&
            (other.CompareTag("Pigeon") || PushPullBox.IsBox(other)) &&
            occupantsOnPlate.Add(other) && EnsureDoorAvailable())
        {
            doorCollider.enabled = false;
        }
    }

    private void RemoveOccupant(Collider2D other)
    {
        if (isActiveAndEnabled && occupantsOnPlate.Remove(other) && occupantsOnPlate.Count == 0 &&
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
