using UnityEngine;
using UnityEngine.InputSystem;

public class SwingController : MonoBehaviour
{
    [SerializeField] private float maxHookDistance = 20f;
    [SerializeField] private string hookTag = "Hook";

    [Header("Momentum")]
    [Tooltip("Sideways force applied along the swing arc while holding left/right (pumping).")]
    [SerializeField] private float pumpForce = 40f;
    [Tooltip("Maximum speed the player can reach by pumping.")]
    [SerializeField] private float maxSwingSpeed = 18f;
    [Tooltip("Speed multiplier applied when letting go, to fling the player.")]
    [SerializeField] private float releaseBoost = 1.15f;
    [Tooltip("Speed added along the rope direction on attach so the swing starts with a pull.")]
    [SerializeField] private float attachPull = 3f;
    [Tooltip("Rope shortening speed while holding up/down (0 disables).")]
    [SerializeField] private float reelSpeed = 3f;
    [SerializeField] private float minRopeLength = 2f;

    private DistanceJoint2D swingJoint;
    private Rigidbody2D body;
    private Animator animator;
    private static readonly int PigeonThrowAnimation = Animator.StringToHash("Base Layer.PidgeonThrow");
    private PigeonManager pigeon;
    private Transform pendingHook;
    private bool pigeonRequired;
    private bool swingRequested;
    private GameObject highlightedHook;
    private SpriteRenderer highlightedRenderer;
    private Color originalHookColor;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        body = GetComponent<Rigidbody2D>();
        swingJoint = gameObject.AddComponent<DistanceJoint2D>();
        swingJoint.enabled = false;
        swingJoint.autoConfigureDistance = false;
        swingJoint.autoConfigureConnectedAnchor = false;
        // A rope can go slack, so the player isn't snapped to a rigid rod.
        swingJoint.maxDistanceOnly = true;
    }

    public bool IsSwinging => swingJoint != null && swingJoint.enabled;

    private void Update()
    {
        bool canSwing = PlayerController.instance != null &&
                        PlayerController.instance.ableToMove && !PlayerController.instance.inputDisabled;
        if (pigeonRequired)
        {
            canSwing = canSwing && pigeon != null && pigeon.CanPrepareForHook &&
                       animator != null && animator.isActiveAndEnabled &&
                       animator.runtimeAnimatorController != null && animator.HasState(0, PigeonThrowAnimation);
        }

        SetHighlightedHook(canSwing ? FindNearestHook() : null);
    }

    private void SetHighlightedHook(GameObject hook)
    {
        if (highlightedHook == hook)
        {
            return;
        }

        if (highlightedRenderer != null)
        {
            highlightedRenderer.color = originalHookColor;
        }

        highlightedHook = hook;
        highlightedRenderer = null;
        if (hook != null)
        {
            highlightedRenderer = hook.GetComponent<SpriteRenderer>();
            if (highlightedRenderer == null)
            {
                Debug.LogWarning("A hook needs a SpriteRenderer to show its targeting highlight.", hook);
                return;
            }

            originalHookColor = highlightedRenderer.color;
            highlightedRenderer.color = originalHookColor * new Color(1f, 1f, 0.35f, 1f);
        }
    }

    private void FixedUpdate()
    {
        if (!IsSwinging || body == null)
        {
            return;
        }

        Vector2 anchor = swingJoint.connectedBody != null
            ? (Vector2)swingJoint.connectedBody.transform.TransformPoint(swingJoint.connectedAnchor)
            : swingJoint.connectedAnchor;
        Vector2 toAnchor = anchor - body.position;
        float ropeLength = toAnchor.magnitude;
        if (ropeLength < 0.01f)
        {
            return;
        }

        Vector2 ropeDir = toAnchor / ropeLength;
        Vector2 input = PlayerController.instance != null ? PlayerController.instance.MoveInput : Vector2.zero;

        // Pump along the arc, in the direction the player is pushing.
        Vector2 tangent = new Vector2(-ropeDir.y, ropeDir.x);
        if (tangent.x < 0f)
        {
            tangent = -tangent;
        }
        if (Mathf.Abs(input.x) > 0.05f && body.linearVelocity.sqrMagnitude < maxSwingSpeed * maxSwingSpeed)
        {
            body.AddForce(tangent * (Mathf.Sign(input.x) * pumpForce));
        }

        // Reel the rope in or out with up/down.
        if (reelSpeed > 0f && Mathf.Abs(input.y) > 0.5f)
        {
            float length = swingJoint.distance - input.y * reelSpeed * Time.fixedDeltaTime;
            swingJoint.distance = Mathf.Clamp(length, minRopeLength, maxHookDistance);
        }
    }

    public void OnSwing(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            ReleaseSwing();
        }
        else if (context.performed && PlayerController.instance != null &&
                 PlayerController.instance.ableToMove && !PlayerController.instance.inputDisabled)
        {
            GameObject hook = FindNearestHook();
            if (hook == null)
            {
                return;
            }

            if (pigeonRequired)
            {
                if (pigeon == null)
                {
                    return;
                }
                if (animator == null || !animator.isActiveAndEnabled ||
                    animator.runtimeAnimatorController == null || !animator.HasState(0, PigeonThrowAnimation))
                {
                    Debug.LogWarning("The player needs an enabled Animator with a PidgeonThrow state.", this);
                    return;
                }
                if (pigeon.PrepareForHook(hook.transform))
                {
                    pendingHook = hook.transform;
                    swingRequested = true;
                    animator.Play(PigeonThrowAnimation, 0, 0f);
                }
            }
            else
            {
                AttachToHook(hook);
            }
        }
    }

    public void FinishPigeonThrow()
    {
        if (!swingRequested || pendingHook == null || !isActiveAndEnabled)
        {
            return;
        }

        if (!pendingHook.gameObject.activeInHierarchy || PlayerController.instance == null ||
            !PlayerController.instance.ableToMove || PlayerController.instance.inputDisabled ||
            pendingHook.position.y < transform.position.y ||
            ((Vector2)(pendingHook.position - transform.position)).sqrMagnitude > maxHookDistance * maxHookDistance ||
            pigeon == null || !pigeon.FlyToHook())
        {
            ReleaseSwing();
            return;
        }

        pendingHook = null;
    }

    public void RequirePigeon()
    {
        pigeonRequired = true;
        if (pigeon == null)
        {
            ReleaseSwing();
        }
    }

    public void SetPigeon(PigeonManager releasedPigeon)
    {
        pigeonRequired = true;
        pigeon = releasedPigeon;
    }

    public bool AttachPigeonToHook(PigeonManager arrivingPigeon, Transform hook)
    {
        if (!swingRequested || arrivingPigeon != pigeon || hook == null ||
            !isActiveAndEnabled || PlayerController.instance == null ||
            !PlayerController.instance.ableToMove || PlayerController.instance.inputDisabled ||
            ((Vector2)(hook.position - transform.position)).sqrMagnitude > maxHookDistance * maxHookDistance)
        {
            return false;
        }

        AttachToHook(hook.gameObject);
        return true;
    }

    private void AttachToHook(GameObject hook)
    {
        Rigidbody2D hookBody = hook.GetComponent<Rigidbody2D>();
        swingJoint.connectedBody = hookBody;
        swingJoint.connectedAnchor = hookBody != null
            ? (Vector2)hookBody.transform.InverseTransformPoint(hook.transform.position)
            : (Vector2)hook.transform.position;
        swingJoint.distance = Vector2.Distance(transform.position, hook.transform.position);
        swingJoint.enabled = true;
        swingJoint.enableCollision = true;

        if (body != null && attachPull > 0f)
        {
            Vector2 toHook = ((Vector2)hook.transform.position - body.position).normalized;
            body.linearVelocity += toHook * attachPull;
        }
    }

    private GameObject FindNearestHook()
    {
        GameObject nearestHook = null;
        float nearestDistance = maxHookDistance * maxHookDistance;

        foreach (GameObject hook in GameObject.FindGameObjectsWithTag(hookTag))
        {
            if (pigeonRequired && hook.transform.position.y < transform.position.y)
            {
                continue;
            }

            float distance = ((Vector2)(hook.transform.position - transform.position)).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestHook = hook;
            }
        }

        return nearestHook;
    }

    public void ReleaseSwing()
    {
        swingRequested = false;
        pendingHook = null;
        if (IsSwinging && body != null)
        {
            body.linearVelocity *= releaseBoost;
            if (PlayerController.instance != null)
            {
                PlayerController.instance.KeepAirMomentum();
            }
        }
        swingJoint.enabled = false;
        swingJoint.connectedBody = null;
        if (pigeon != null)
        {
            pigeon.ReturnFromHook();
        }
    }

    private void OnDisable()
    {
        SetHighlightedHook(null);
        ReleaseSwing();
    }

    private void OnDestroy()
    {
        if (swingJoint != null)
        {
            Destroy(swingJoint);
        }
    }

    public float getMaxHookDistance() { return maxHookDistance; }

    public bool isNearHook() { return null != FindNearestHook(); }
}