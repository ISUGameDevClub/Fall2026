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
    private Vector2 moveInput;
    private bool jumpRequested;
    public bool ableToMove;
    //
    [SerializeField] private GameObject Reticle;
    private Vector3 mousePos;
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
    private PigeonManager pigeon;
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

        pigeon = GameObject.FindGameObjectWithTag("Pigeon").GetComponent<PigeonManager>();
        //walkSpeed = speed;
        animator = gameObject.GetComponent<Animator>();
        spriteRenderer = gameObject.GetComponent<SpriteRenderer>();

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
            pigeon.SpawnedBreadcrumb(BCGO);
            // ^Tracking breadcrumb spawns to send to pigeon60.cs
            // Using pigeon instead of Pigeon60 because it is the name of the variable we store data in.^
        }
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
            //BCGO.GetComponent<BreadCrumbBehavior>().CurrentPosition = new Vector2(mousePos.x, mousePos.y);
            //BCGO.GetComponent<BreadCrumbBehavior>().thrown = true;
            BCGO.GetComponent<BreadCrumbBehavior>().parent = gameObject;
            BCGO.GetComponent<BreadCrumbBehavior>().target = Reticle;
            BCGO.GetComponent<BreadCrumbBehavior>().thrown = true;
            //BCGO.GetComponent<BreadCrumbBehavior>().mousePos = new Vector2(mousePos.x, mousePos.y);
            //BCGO.GetComponent<Rigidbody2D>().AddForce(Vector2.one * 250);
            //BCGO.GetComponent<BreadCrumbBehavior>().thrownRight = true;
            //BCGO.GetComponent<BreadCrumbBehavior>().thrownLeft = true;
            BreadcrumbList.Add(BCGO);
        }
    }
    public void FinishThrowing()
    {
        animator.SetBool("Throwing", false);
    }

    private void FixedUpdate()
    {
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

        if (ableToMove)
        {
                body.linearVelocity = new Vector2(moveInput.x * speed, body.linearVelocity.y);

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
        else if (aiming)
        {
            
            //if (Vector2.Distance(transform.position, Reticle.transform.position) > range)
            //{
                //Debug.Log("Out of range");
            //}
            //else
             mousePos = Camera.main.ScreenToWorldPoint(new Vector3(Mouse.current.position.ReadValue().x, Mouse.current.position.ReadValue().y, Camera.main.nearClipPlane));
            
            if (Vector2.Distance(transform.position, mousePos) < range)
            {
                Reticle.transform.position = mousePos;
                if (mousePos.x > transform.position.x)
                {
                    spriteRenderer.flipX = false;
                    facingRight = true;
                }
                else if (mousePos.x < transform.position.x)
                {
                    spriteRenderer.flipX = true;
                    facingRight = false;
                }
            }
        }
    }
    void StartAim()
    {
        animator.SetBool("Aiming", true);
        ableToMove = false;
        aiming = true;
        Reticle.SetActive(true);
        gameObject.GetComponent<SwingController>().enabled = false;
        body.linearVelocity = new Vector2(0, 0);
        moveInput = new Vector2(0, 0);
        mousePos = Camera.main.ScreenToWorldPoint(new Vector3(Mouse.current.position.ReadValue().x, Mouse.current.position.ReadValue().y, Camera.main.nearClipPlane));
        Reticle.transform.position = mousePos;
        RangeCircle.SetActive(true);
        //range = (RangeCircle.transform.localScale.x/2);
        RangeCircle.transform.localScale = new Vector3(range * 2, range * 2, range * 2);
        //speed = 0;
    }
    void EndAim()
    {
        animator.SetBool("Aiming", false);
        ableToMove = true;
        aiming = false;
        Reticle.SetActive(false);
        gameObject.GetComponent<SwingController>().enabled = true;
        RangeCircle.SetActive(false);
        //
        //speed = walkSpeed;
        
    }
    void OnCollisionEnter2D(Collision2D Coll)
    {
        if (Coll.gameObject.CompareTag("Floor")|| Coll.gameObject.CompareTag("Grate"))
        {
            groundColliders.Add(Coll.collider);
            grounded = true;
            jumpCount = 0;
        }
    }

    void OnCollisionExit2D(Collision2D coll)
    {
        if (coll.gameObject.CompareTag("Floor"))
        {
            grounded = false;
            groundColliders.Remove(coll.collider);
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

}
