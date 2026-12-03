using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(PlayerController))]
[DefaultExecutionOrder(100)]
public class BoxGrabber : MonoBehaviour
{
    private const float GrabDistance = 0.65f;

    private PlayerController player;
    private Rigidbody2D playerBody;
    private Collider2D playerCollider;
    private SwingController swing;
    private SliderJoint2D joint;
    private PushPullBox grabbedBox;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        playerBody = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        swing = GetComponent<SwingController>();
        joint = gameObject.AddComponent<SliderJoint2D>();
        joint.enabled = false;
        joint.autoConfigureConnectedAnchor = true;
        joint.angle = 90f;
        joint.enableCollision = true;
    }

    private void Update()
    {
        if (joint.enabled && (grabbedBox == null || !grabbedBox.isActiveAndEnabled ||
            !player.isActiveAndEnabled || !player.ableToMove ||
            player.inputDisabled || (swing != null && swing.IsSwinging) ||
            !HasVerticalOverlap(grabbedBox.BoxCollider)))
        {
            ReleaseBox();
        }

        if (Time.timeScale == 0f || !player.isActiveAndEnabled || !player.ableToMove ||
            player.inputDisabled || (swing != null && swing.IsSwinging) ||
            Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        ToggleBox();
    }

    private void ToggleBox()
    {
        foreach (BoxRemover pigeonBox in FindObjectsByType<BoxRemover>())
        {
            if (pigeonBox.isActiveAndEnabled && pigeonBox.PlayerInside)
            {
                return;
            }
        }

        if (grabbedBox != null)
        {
            ReleaseBox();
            return;
        }

        PushPullBox nearest = null;
        float nearestDistance = GrabDistance;
        Bounds playerBounds = playerCollider.bounds;
        foreach (PushPullBox box in FindObjectsByType<PushPullBox>())
        {
            if (!box.isActiveAndEnabled || !box.BoxCollider.enabled || !box.Body.simulated ||
                !HasVerticalOverlap(box.BoxCollider))
            {
                continue;
            }

            Bounds boxBounds = box.BoxCollider.bounds;
            float distance = Mathf.Max(0f, Mathf.Max(boxBounds.min.x - playerBounds.max.x,
                                                    playerBounds.min.x - boxBounds.max.x));
            if (distance <= nearestDistance)
            {
                nearestDistance = distance;
                nearest = box;
            }
        }

        if (nearest != null)
        {
            grabbedBox = nearest;
            grabbedBox.SetGrabbed(true);
            joint.connectedBody = grabbedBox.Body;
            joint.enabled = true;
        }
    }

    private void FixedUpdate()
    {
        if (grabbedBox != null && grabbedBox.isActiveAndEnabled && joint.enabled)
        {
            Vector2 velocity = grabbedBox.Body.linearVelocity;
            velocity.x = playerBody.linearVelocity.x;
            grabbedBox.Body.linearVelocity = velocity;
        }
    }

    private bool HasVerticalOverlap(Collider2D box)
    {
        Bounds playerBounds = playerCollider.bounds;
        Bounds boxBounds = box.bounds;
        return playerBounds.min.y < boxBounds.max.y && playerBounds.max.y > boxBounds.min.y;
    }

    public void ReleaseBox()
    {
        joint.enabled = false;
        joint.connectedBody = null;
        if (grabbedBox != null && grabbedBox.isActiveAndEnabled)
        {
            grabbedBox.SetGrabbed(false);
        }
        grabbedBox = null;
    }

    private void OnDisable()
    {
        ReleaseBox();
    }

    private void OnDestroy()
    {
        if (joint != null)
        {
            Destroy(joint);
        }
    }
}
