using System.Collections;
using System.Collections.Generic;




using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    //private float walkSpeed;
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpHoldReduction = 1.1f;// after letting go of jumping how fast to reduce the vertical speed. vertical velocity is divided by this value every frame.
    private int jumpCount = 0;
    private int jumpLimit = 2;
    private bool grounded;
    private float coyoteTimeCounter;
    private readonly HashSet<Collider2D> groundColliders = new HashSet<Collider2D>();

    private Rigidbody2D body;
    private CapsuleCollider2D playerCollider;
    private BoxGrabber boxGrabber;
    private Vector2 originalColliderSize;
    private Vector2 originalColliderOffset;
    private CapsuleDirection2D originalColliderDirection;
    private bool colliderRotated;
    private Vector2 moveInput;
    private bool jumpRequested;
    public bool ableToMove;
    [SerializeField] private float ladderSpeed;
    //
    [SerializeField] private GameObject Reticle;
    private bool aiming;
    private InputAction Aim;
    private bool facingRight;
    private bool doubleJumpActive;

    //private bool jumpRequested;
    [Header("Player Consumables")]
    [SerializeField] private GameObject BreadcrumbPrefab;
    [SerializeField] public int BreadCrumbLimit;
    public int BreadCrumbAmount;//amount of breadcrumbs in game player should start with 0 and it increments when one is placed.
                                //not intuitive at all but at this point i dont feel like changing it
    private List<GameObject> BreadcrumbList = new List<GameObject>();
    //public GameObject[] breadCrumbArray;
    //This inputaction variable is because the "void OnPlant()" wasnt working, 
    //so I did it the way that works in my other project
    private InputAction Drop;
    private InputAction Throw;
    public static PlayerController instance;
    public float range;
    [SerializeField] GameObject RangeCircle;

    // Pigeon stuff
    [SerializeField] private bool spawnWithPigeon;
    private PigeonManager pigeon;
    private readonly List<GameObject> pendingPigeonBreadcrumbs = new List<GameObject>();
    private readonly List<GameObject> pendingThrownPigeonBreadcrumbs = new List<GameObject>();
    /*
     Odin notes understanding the above. 
    PigeonManager: The script name. 
    pigeon: Name of variable in which storing data from PigeonManager. 
     */

    public bool inputDisabled = false; 

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<CapsuleCollider2D>();
        boxGrabber = GetComponent<BoxGrabber>();
        if (boxGrabber == null)
        {
            boxGrabber = gameObject.AddComponent<BoxGrabber>();
        }
        if (playerCollider != null)
        {
            originalColliderSize = playerCollider.size;
            originalColliderOffset = playerCollider.offset;
            originalColliderDirection = playerCollider.direction;
        }
        else
        {
            Debug.LogError("Player requires a CapsuleCollider2D to rotate its collider while moving.", this);
        }
        if (instance == null)
        {
            instance = this;
        }
    }
    //Yeah so the start function is because the "void OnPlant()" wasnt working for some reason
    void Start()
    {
        Application.targetFrameRate = 60;
        Drop = InputSystem.actions.FindAction("Player/Plant");
        Aim = InputSystem.actions.FindAction("Player/Aim");
        Aim.performed += ctx => StartAim();
        Aim.canceled += ctx => EndAim();
        Drop.performed += ctx => Plant();
        Throw = InputSystem.actions.FindAction("Player/Throw");
        Throw.performed += ctx => ThrowObject();
        ableToMove = true;
        aiming = false;

        if (spawnWithPigeon)
        {
            pigeon = GetComponentInChildren<PigeonManager>();
            if (pigeon == null)
            {
                Debug.LogError("Spawn With Pigeon requires an active pigeon child on the player.", this);
            }
            else if (ReleasePigeon(null, pigeon.transform.position))
            {
                pigeon.transform.SetParent(null, true);
            }
        }
        else
        {
            GameObject pigeonObject = GameObject.FindGameObjectWithTag("Pigeon");
            pigeon = pigeonObject != null ? pigeonObject.GetComponent<PigeonManager>() : null;
            if (pigeon == null)
            {
                Debug.LogWarning("No PigeonManager found; breadcrumb collection is unavailable until a pigeon is released.", this);
            }
        }
        //walkSpeed = speed;
        animator = gameObject.GetComponent<Animator>();
        spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
        facingRight = !spriteRenderer.flipX;
        if (RangeCircle == null)
        {
            Debug.LogWarning("No aim range circle is assigned.", this);
        }
    }

    [Header("Momentum")]
    [SerializeField] private float airAcceleration = 25f; // how fast input changes horizontal speed after a swing
    private bool carryMomentum;
    private SwingController swing;

    public Vector2 MoveInput => moveInput;

    public void KeepAirMomentum()
    {
        carryMomentum = true;
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        if (ableToMove)
        {


            moveInput = context.ReadValue<Vector2>();

            // Update which direction player is facing
            if (moveInput.x > 0) facingRight = true;
            else if (moveInput.x < 0) facingRight = false;
        }
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (ableToMove)
        {
            if (context.performed)
            {
                boxGrabber.ReleaseBox();
                jumpRequested = true;
                //doubleJumpActive = false;
            }
            else
            {
                jumpRequested = false;
                    
                doubleJumpActive = true;
            }
        }
    }
    public void Plant()
    {
        if (inputDisabled)
        {
            return;
        }

        //Debug.Log("What");
        if (BreadCrumbAmount < BreadCrumbLimit)
        {
            //BCGO is instantiated Breadcrumbs gameobject 
            GameObject BCGO = Instantiate(BreadcrumbPrefab, new Vector3(transform.position.x, transform.position.y - .75f, transform.position.z), Quaternion.identity);
            BCGO.GetComponent<BreadCrumbBehavior>().parent = gameObject;
            BCGO.GetComponent<BreadCrumbBehavior>().target = Reticle;
            BCGO.GetComponent<BreadCrumbBehavior>().thrown = false;

            Debug.Log("Spawned Breadcrumb: " + BCGO);
            BreadCrumbAmount++;
            BreadcrumbList.Add(BCGO);
            if (pigeon != null)
            {
                pigeon.SpawnedBreadcrumb(BCGO);
            }
            else
            {
                pendingPigeonBreadcrumbs.Add(BCGO);
            }
            // ^Tracking breadcrumb spawns to send to pigeon60.cs
            // Using pigeon instead of Pigeon60 because it is the name of the variable we store data in.^
        }

    }

    public bool ReleasePigeon(PigeonManager prefab, Vector3 position)
    {
        SwingController swing = GetComponent<SwingController>();
        if (swing == null)
        {
            Debug.LogError("Cannot release a pigeon without a SwingController.", this);
            return false;
        }

        bool createdPigeon = false;
        if (pigeon == null)
        {
            if (prefab == null)
            {
                Debug.LogError("Assign a pigeon prefab to the box before releasing it.", this);
                return false;
            }

            pigeon = Instantiate(prefab, position, Quaternion.identity);
            createdPigeon = true;
        }

        bool wasReleased = pigeon.IsReleased;
        if (!pigeon.Release(this, swing))
        {
            if (createdPigeon)
            {
                Destroy(pigeon.gameObject);
                pigeon = null;
            }
            return false;
        }
        if (!wasReleased)
        {
            pigeon.transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        foreach (GameObject crumb in pendingPigeonBreadcrumbs)
        {
            if (crumb != null)
            {
                pigeon.SpawnedBreadcrumb(crumb);
            }
        }
        pendingPigeonBreadcrumbs.Clear();
        foreach (GameObject crumb in pendingThrownPigeonBreadcrumbs)
        {
            if (crumb != null)
            {
                pigeon.SpawnedThrownBreadcrumb(crumb);
            }
        }
        pendingThrownPigeonBreadcrumbs.Clear();
        swing.SetPigeon(pigeon);
        return true;
    }
    public void addBreadCrumbs(int increase)
    {
        if (BreadCrumbAmount < BreadCrumbLimit)
        {
            BreadCrumbAmount += increase;
            if (BreadCrumbAmount > BreadCrumbLimit)
                BreadCrumbAmount -= (BreadCrumbAmount - BreadCrumbLimit);
        }

    }
    void ThrowObject()
    {
        if (inputDisabled)
        {
            return;
        }
        if (aiming && (BreadCrumbAmount < BreadCrumbLimit))
        {
            animator.SetBool("Throwing", true);
            GameObject BCGO = Instantiate(BreadcrumbPrefab, new Vector3(transform.position.x, transform.position.y, transform.position.z), Quaternion.identity);
            BreadCrumbAmount++;
            //BCGO.GetComponent<BreadCrumbBehavior>().thrown = true;
            BCGO.GetComponent<BreadCrumbBehavior>().parent = gameObject;
            BCGO.GetComponent<BreadCrumbBehavior>().target = Reticle;
            BCGO.GetComponent<BreadCrumbBehavior>().thrown = true;
            //BCGO.GetComponent<Rigidbody2D>().AddForce(Vector2.one * 250);
            //BCGO.GetComponent<BreadCrumbBehavior>().thrownRight = true;
            //BCGO.GetComponent<BreadCrumbBehavior>().thrownLeft = true;
            BreadcrumbList.Add(BCGO);
            if (pigeon != null)
            {
                pigeon.SpawnedThrownBreadcrumb(BCGO);
            }
            else
            {
                pendingThrownPigeonBreadcrumbs.Add(BCGO);
            }
        }
    }
    public void FinishThrowing()
    {
        animator.SetBool("Throwing", false);
    }

    private void FixedUpdate()
    {
        SetColliderRotated(ableToMove && !inputDisabled && Mathf.Abs(moveInput.x) > 0.05f);

        if (moveInput.x < -0.05)
        {
            spriteRenderer.flipX = true;
        }
        else if(moveInput.x > 0.05) 
        {
            spriteRenderer.flipX=false;
        }
        if (!grounded)
        {
            animator.SetBool("Falling", true);
        }
        else
        {
            animator.SetBool("Falling", false);
        }

        if (Mathf.Abs(moveInput.x) > 0.05 && grounded)
        {
            animator.SetBool("Walking", true);
        }
        else
        {
            animator.SetBool("Walking", false);
        }

        if(inputDisabled)
        {
            return;
        }
        if (grounded)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter = Mathf.Max(0f, coyoteTimeCounter - Time.fixedDeltaTime);
        }

        if (swing == null)
        {
            swing = GetComponent<SwingController>();
        }
        if (swing != null && swing.IsSwinging)
        {
            return; // the swing owns the velocity so momentum isn't overwritten
        }
        if (grounded)
        {
            carryMomentum = false;
        }

        if (ableToMove)
        {
            if (carryMomentum)
            {
                // Keep flung momentum; input only nudges it instead of snapping to walk speed.
                float targetX = moveInput.x * speed;
                float vx = body.linearVelocity.x;
                if (Mathf.Abs(moveInput.x) > 0.05f &&
                    (Mathf.Abs(vx) < speed || Mathf.Sign(vx) != Mathf.Sign(moveInput.x)))
                {
                    vx = Mathf.MoveTowards(vx, targetX, airAcceleration * Time.fixedDeltaTime);
                }
                body.linearVelocity = new Vector2(vx, body.linearVelocity.y);
            }
            else
            {
                body.linearVelocity = new Vector2(moveInput.x * speed, body.linearVelocity.y);
            }

            bool canGroundJump = jumpCount == 0 && (grounded || coyoteTimeCounter > 0f);
            bool canDoubleJump = jumpCount == 1 && jumpLimit > 1;
            if (jumpRequested && (canGroundJump))
            {
                //body.AddForce(transform.up * jumpHeight, ForceMode2D.Impulse);
                body.linearVelocity = new Vector2(body.linearVelocityX, jumpHeight);
                jumpCount++;
                coyoteTimeCounter = 0f;
                doubleJumpActive = false;
            }
            if (jumpRequested && (canDoubleJump)&&doubleJumpActive)//&&doubleJumpActive)
            {
                //body.AddForce(transform.up * jumpHeight, ForceMode2D.Impulse);
                body.linearVelocity = new Vector2(body.linearVelocityX, jumpHeight);
                jumpCount++;
                coyoteTimeCounter = 0f;
            }
            if (!jumpRequested && body.linearVelocityY > 0)
            {
                body.linearVelocity = new Vector2(body.linearVelocityX, body.linearVelocityY/jumpHoldReduction);
            }


            //jumpRequested = false;
        }
    }

    private void SetColliderRotated(bool rotated)
    {
        if (playerCollider == null || colliderRotated == rotated)
        {
            return;
        }

        playerCollider.size = rotated
            ? new Vector2(originalColliderSize.y, originalColliderSize.x)
            : originalColliderSize;
        playerCollider.offset = rotated
            ? new Vector2(-originalColliderOffset.y,
                originalColliderOffset.y - (originalColliderSize.y - originalColliderSize.x) / 2f)
            : originalColliderOffset;
        playerCollider.direction = rotated
            ? (originalColliderDirection == CapsuleDirection2D.Vertical
                ? CapsuleDirection2D.Horizontal
                : CapsuleDirection2D.Vertical)
            : originalColliderDirection;
        colliderRotated = rotated;
    }

    private void OnDisable()
    {
        SetColliderRotated(false);
    }

    void StartAim()
    {
        animator.SetBool("Aiming", true);
        ableToMove = false;
        aiming = true;
        Reticle.SetActive(true);
        PositionReticleByFacing();
        gameObject.GetComponent<SwingController>().enabled = false;
        body.linearVelocity = new Vector2(0, 0);
        moveInput = new Vector2(0, 0);
        if (RangeCircle != null)
        {
            RangeCircle.SetActive(true);
            RangeCircle.transform.localScale = new Vector3(range * 2, range * 2, range * 2);
        }
        //speed = 0;
    }

    private void PositionReticleByFacing()
    {
        Vector3 localPosition = Reticle.transform.localPosition;
        localPosition.x = Mathf.Abs(localPosition.x) * (facingRight ? 1f : -1f);
        Reticle.transform.localPosition = localPosition;
        Reticle.GetComponent<SpriteRenderer>().flipX = !facingRight;
    }

    void EndAim()
    {
        animator.SetBool("Aiming", false);
        ableToMove = true;
        aiming = false;
        Reticle.SetActive(false);
        gameObject.GetComponent<SwingController>().enabled = true;
        if (RangeCircle != null)
        {
            RangeCircle.SetActive(false);
        }
        //
        //speed = walkSpeed;
        
    }
    void OnCollisionEnter2D(Collision2D Coll)
    {
        TrackGroundContact(Coll);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        TrackGroundContact(collision);
    }

    private void TrackGroundContact(Collision2D collision)
    {
        if ((collision.gameObject.CompareTag("Floor") || collision.gameObject.CompareTag("Grate")) &&
            groundColliders.Add(collision.collider))
        {
            grounded = true;
            jumpCount = 0;
        }
    }

    void OnCollisionExit2D(Collision2D coll)
    {
        if (groundColliders.Remove(coll.collider))
        {
            grounded = groundColliders.Count > 0;
        }
    }

    public bool IsFacingRight()
    {
        return facingRight;
    }
    public void setBreadCrumbLimit(int a)
    {
        BreadCrumbLimit = a;
    }
    public void resetBreadcrumbCount()
    {
        BreadCrumbAmount = 0;// BreadCrumbLimit;
        foreach (GameObject c in BreadcrumbList)
        {
            Destroy(c);
        }
        BreadcrumbList.Clear();
    }
   //public int getBreadcrumbs()
   // {
   //     return BreadCrumbAmount;
   // }

   // public void setBreadcrumbs(int breadcrumbs)
   // {
   //     BreadCrumbAmount = breadcrumbs;
   // }
    public bool getGrounded()
    {
        return grounded;
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.tag == "Ladder")
        {
            body.gravityScale = 0f;
            //body.linearVelocity = new Vector2(body.linearVelocityX, ladderSpeed);
        }
    }
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.tag == "Ladder")
        {
            body.linearVelocity = new Vector2(body.linearVelocityX, ladderSpeed);
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.tag == "Ladder")
        {
            body.gravityScale = 1f;
            //body.linearVelocity = new Vector2(body.linearVelocityX, ladderSpeed);
        }
    }

}
