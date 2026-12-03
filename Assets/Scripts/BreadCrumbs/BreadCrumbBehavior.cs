using UnityEngine;

public class BreadCrumbBehavior : MonoBehaviour
{
    public bool collectable;
    public bool thrown;
    private Rigidbody2D GORB2D;
    [SerializeField] private float speed;
    [SerializeField, Min(0f), Tooltip("Horizontal throw distance in world units.")]
    private float throwDistance = 1.7f;
    [SerializeField] private float arcHeight = 0.75f;
    public GameObject parent, target;
    private Vector2 launchPosition;
    private Vector2 landingPosition;
    private bool hasLandingSurface;
    private bool collected;
    //public float thing;
    //public Vector2 CurrentPosition;
    //private Transform Object;

    private void Awake()
    {
        GORB2D = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        collectable = false;
        launchPosition = transform.position;

        if (!thrown)
        {
            return;
        }

        if (target == null)
        {
            Debug.LogError("A thrown breadcrumb requires a target.", this);
            thrown = false;
            return;
        }

        Vector2 requestedLanding = target.transform.position;
        float direction = Mathf.Sign(requestedLanding.x - launchPosition.x);
        requestedLanding.x = launchPosition.x + direction * Mathf.Max(0f, throwDistance);
        landingPosition = requestedLanding;
        hasLandingSurface = TryFindLandingSurface(requestedLanding.x, out Vector2 floorLanding);
        if (hasLandingSurface)
        {
            landingPosition = floorLanding;
        }

        GORB2D.gravityScale = 0f;
        GORB2D.linearVelocity = Vector2.zero;
        GORB2D.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    void Update()
    {
        if (!thrown)
        {
            return;
        }

        float distance = landingPosition.x - launchPosition.x;
        float nextX = Mathf.MoveTowards(transform.position.x, landingPosition.x, speed * Time.deltaTime);
        float progress = Mathf.Abs(distance) < 0.001f
            ? 1f
            : Mathf.Clamp01((nextX - launchPosition.x) / distance);
        float baseY = Mathf.Lerp(launchPosition.y, landingPosition.y, progress);
        float height = Mathf.Sin(progress * Mathf.PI) * arcHeight;
        Vector3 movePosition = new Vector3(nextX, baseY + height, transform.position.z);

        if (movePosition != transform.position)
        {
            transform.rotation = LookAtTarget(movePosition - transform.position);
        }

        transform.position = movePosition;

        if (progress >= 1f)
        {
            FinishThrow();
        }
    }

    private bool TryFindLandingSurface(float targetX, out Vector2 floorLanding)
    {
        float rayStartY = Mathf.Max(launchPosition.y, target.transform.position.y) + 1f;
        RaycastHit2D[] hits = Physics2D.RaycastAll(
            new Vector2(targetX, rayStartY),
            Vector2.down
        );

        RaycastHit2D closestFloor = default;
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider != null &&
                hit.collider.CompareTag("Floor") &&
                (closestFloor.collider == null || hit.distance < closestFloor.distance))
            {
                closestFloor = hit;
            }
        }

        if (closestFloor.collider == null)
        {
            floorLanding = default;
            return false;
        }

        float colliderHalfHeight = GetComponent<Collider2D>().bounds.extents.y;
        floorLanding = new Vector2(targetX, closestFloor.point.y + colliderHalfHeight);
        return true;
    }

    private void FinishThrow()
    {
        transform.position = new Vector3(landingPosition.x, landingPosition.y, transform.position.z);
        thrown = false;

        if (hasLandingSurface)
        {
            StopAtFloor();
        }
        else
        {
            GORB2D.gravityScale = 1f;
            GORB2D.linearVelocity = Vector2.zero;
        }
    }

    private void StopAtFloor()
    {
        collectable = true;
        GORB2D.gravityScale = 0f;
        GORB2D.linearVelocity = Vector2.zero;
        GORB2D.constraints = RigidbodyConstraints2D.FreezeAll;
        transform.rotation = Quaternion.identity;
    }
    public static Quaternion LookAtTarget(Vector2 rotation)
    {
        return Quaternion.Euler(0, 0, Mathf.Atan2(rotation.y, rotation.x) * Mathf.Rad2Deg);
    }    
    
    void OnTriggerEnter2D(Collider2D coll)
    {
        Debug.Log("Destroy gameobject");
        if (collectable && coll.CompareTag("Player"))
        {
            Collect(coll.GetComponent<PlayerController>());
        }
        else if (collectable && coll.CompareTag("Pigeon"))
        {
            PigeonManager pigeon = coll.GetComponent<PigeonManager>();
            if (pigeon == null || !pigeon.IsReleased)
            {
                CollectByPigeon();
            }
        }

        if (coll.gameObject.CompareTag("Floor"))
        {
            thrown = false;
            StopAtFloor();
        }

        //if (coll.gameObject.CompareTag("Floor") && thrown)
        //{

        //collectable = true;
        //  Debug.Log("Where is the floor");
        //  Debug.Log(coll.transform.position);
        //gameObject.GetComponent<CapsuleCollider2D>().isTrigger = false;
        //GORB2D.linearVelocity = new Vector2(0, 0);
        //}
    }
    public void CollectByPigeon()
    {
        Collect(parent != null ? parent.GetComponent<PlayerController>() : null);
    }

    private void Collect(PlayerController player)
    {
        if (collected)
        {
            return;
        }
        if (player == null)
        {
            Debug.LogError("Cannot collect a breadcrumb without its player.", this);
            return;
        }

        collected = true;
        player.BreadCrumbAmount--;
        Destroy(gameObject);
    }

    void OnTriggerExit2D(Collider2D coll)
    {
        if (coll.gameObject.CompareTag("Player") && !thrown)
        {

            //thrown = true;
            collectable = true;
           // Debug.Log("let the player pickup the breadcrumbs");
            //Debug.Log("Add gameobject to breadcrumbarray")
        }
    }
}
