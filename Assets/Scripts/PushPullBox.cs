using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PushPullBox : MonoBehaviour
{
    private Rigidbody2D body;
    private RigidbodyConstraints2D originalConstraints;

    public Collider2D BoxCollider { get; private set; }
    public Rigidbody2D Body => body;

    public static bool IsBox(Collider2D other)
    {
        return string.Equals(other.tag, "box", System.StringComparison.OrdinalIgnoreCase) ||
               (other.attachedRigidbody != null &&
                string.Equals(other.attachedRigidbody.tag, "box", System.StringComparison.OrdinalIgnoreCase)) ||
               other.GetComponentInParent<PushPullBox>() != null;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        BoxCollider = GetComponent<Collider2D>();
        originalConstraints = body.constraints;
    }

    private void OnEnable()
    {
        SetGrabbed(false);
    }

    public void SetGrabbed(bool grabbed)
    {
        body.constraints = grabbed ? originalConstraints : originalConstraints | RigidbodyConstraints2D.FreezePositionX;
        if (!grabbed)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }
    }

    private void OnDisable()
    {
        body.constraints = originalConstraints;
    }
}
