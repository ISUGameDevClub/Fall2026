 
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class PigeonManager : MonoBehaviour
{
    private Queue<GameObject> BreadCrumbs = new Queue<GameObject>();
    private readonly Queue<BreadCrumbBehavior> thrownBreadCrumbs = new Queue<BreadCrumbBehavior>();
    /* Odin Understanding: The "Queue<GameObject>" states that this is a queue using GameObject.
     * This Queue's name is BreadCrumbs.*/
    private SpriteRenderer sprite;
    //^ To be able to see the sprite of the pigeon. 
    private bool movement = false;
    //^ For the movement to be in motion. 
    GameObject target;
    private GameObject player;
    bool active = false;
    [SerializeField] private float speed = 8;
    [SerializeField] private Vector2 followOffset = new Vector2(0f, 1.5f);

    private enum ReleasedState { Following, PreparingThrow, FlyingToHook, Perched, Returning, FlyingToCrumb, WaitingAtCrumb }
    private ReleasedState releasedState;
    private bool released;
    private PlayerController owner;
    private SwingController swing;
    private Transform hook;
    private GameObject crumbTarget;
    private bool visitingThrownCrumb;
    private float crumbWaitUntil;
    private Animator animator;
    private static readonly int FlyAnimation = Animator.StringToHash("Base Layer.PigeonFly");
    private static readonly int LandAnimation = Animator.StringToHash("Base Layer.PigeonLand");
    public bool IsReleased => released;
    public bool CanPrepareForHook => released && isActiveAndEnabled &&
        (releasedState == ReleasedState.Following || releasedState == ReleasedState.Returning);
    //^ What the pigeon will go after. Whether that is the player or bread crumbs. The collider. 

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (released)
        {
            return;
        }

        sprite = GetComponent<SpriteRenderer>();
        sprite.enabled = false;
        player = GameObject.FindGameObjectWithTag("Player");
        //^ Meaning that the sprite of the pigeon is off. 

        //^active is button state. When starting the button state is off. 

        if (target != null)
        {
            target = GameObject.Find("BreadCrumb");
            // If the target is not empty, there is breadcrumbs. So, find the game object
            // with the tag "BreadCrumb". 
        }
        else
        {
            target = GameObject.Find("Player");
            // If the target is empty, there is no breadcrumbs left. 
            // Find game object with tag "Player". 
        }

    }


    /*
    --- Pigeon Ability for Crumb Collection --- Odin
    */

    // 1st - Configure Button to Pigeon
    // That is in the input systems. Written here for note. 
    // The instance is to the input system. That is the GameObject. 
    void Update()
    {
        if (released)
        {
            UpdateReleasedPigeon();
            return;
        }

        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.lKey.wasPressedThisFrame)
        {
            
            Debug.Log(BreadCrumbs.Peek());
        }


        if (Keyboard.current.pKey.wasPressedThisFrame)
        {
            // The "p" key is pressed. 
            // "p" due to pigeon. 
            // This is a temp input system

            // Make code for moving pigeon to breadcrumb. 
            // Teleport to player.
            
            /* ^Flips the truth values. Meaning the state of the button flipped. 
             */


            if (!movement)
            {
                while (BreadCrumbs.Count > 0)
                {
                    if (BreadCrumbs.Peek() == null)
                    {
                        BreadCrumbs.Dequeue();
                    }
                    else break;
                }

                if (!active && BreadCrumbs.Count > 0)
                {
                    Debug.Log("Inactive and Queue is not empty: Send out pigeon");
                    active = true;
                    sprite.enabled = true;
                    transform.position = player.transform.position;

                    target = BreadCrumbs.Dequeue();
                    movement = true;

                    /* Works when the push of the function is activated. Along with the queue not being empty.
                     * If the queue is not empty. The target is delegated to the item at the top of the queue. 
                     * Making it where the pigeon starts moving to the target. 
                     */
                }
                else if (active && BreadCrumbs.Count > 0)
                {
                    Debug.Log("Active and Queue is not empty: Send pigeon to next crumb");
                    target = BreadCrumbs.Dequeue();
                    movement = true;
                }
                else if (active && BreadCrumbs.Count == 0)
                {
                    Debug.Log("Active and Queue is empty: Send Pigeon to player");
                    target = GameObject.Find("Player");
                    // Mayber should be "Player"
                    movement = true;
                }
                Debug.Log("Target : " + target.name);

            }
        }

        if (movement)
        {

            // Move to breadcrumb. 
            
            transform.position = Vector2.MoveTowards(transform.position, target.transform.position, speed * Time.deltaTime); 
            if (transform.position == target.transform.position)
            {
                movement = false;
                //If the pigeon overlaps with the breadcrumb they stop moving. 
                if (target == GameObject.Find("Player"))
                {
                    active = false;
                    sprite.enabled = false;
                    //If the pigeon is at the player it disables function. 
                }
                else
                {
                    Destroy(target);
                }
            }

            
            // After task is done, the sprite of the bird turns off. 

        }
    }
    // ^ Update is called once per frame

    public void SpawnedBreadcrumb(GameObject breadCrumb)
    {
        Debug.Log("Bread Crumb: " +  breadCrumb);
        BreadCrumbs.Enqueue(breadCrumb);

        // When we call this function in player controller, it puts that data into "breadCrumb" as a temp variable. 
        // This is for the queue with the spawning bread crumbs. 
    }

    public void SpawnedThrownBreadcrumb(GameObject breadCrumb)
    {
        BreadCrumbBehavior crumb = breadCrumb.GetComponent<BreadCrumbBehavior>();
        if (crumb == null)
        {
            Debug.LogError("Thrown breadcrumb is missing BreadCrumbBehavior.", breadCrumb);
            return;
        }

        thrownBreadCrumbs.Enqueue(crumb);
    }

    public bool Release(PlayerController playerController, SwingController swingController)
    {
        if (released)
        {
            if (owner != playerController)
            {
                Debug.LogError("This pigeon is already assigned to another player.", this);
                return false;
            }
            return true;
        }

        sprite = GetComponent<SpriteRenderer>();
        if (!isActiveAndEnabled || sprite == null || speed <= 0f)
        {
            Debug.LogError("The pigeon must be active and have a SpriteRenderer and a positive flight speed.", this);
            return false;
        }

        owner = playerController;
        player = playerController.gameObject;
        swing = swingController;
        animator = GetComponent<Animator>();
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null ||
            !animator.HasState(0, FlyAnimation) || !animator.HasState(0, LandAnimation))
        {
            Debug.LogWarning("The pigeon needs an enabled Animator with PigeonFly and PigeonLand states.", this);
            animator = null;
        }
        sprite.enabled = true;
        released = true;
        releasedState = ReleasedState.Returning;
        PlayAnimation(FlyAnimation);
        return true;
    }

    public bool PrepareForHook(Transform targetHook)
    {
        if (!CanPrepareForHook || targetHook == null)
        {
            return false;
        }

        hook = targetHook;
        releasedState = ReleasedState.PreparingThrow;
        return true;
    }

    public bool FlyToHook()
    {
        if (!isActiveAndEnabled || releasedState != ReleasedState.PreparingThrow ||
            hook == null || !hook.gameObject.activeInHierarchy)
        {
            return false;
        }

        releasedState = ReleasedState.FlyingToHook;
        return true;
    }

    public void ReturnFromHook()
    {
        if (released && (releasedState == ReleasedState.PreparingThrow ||
                         releasedState == ReleasedState.FlyingToHook || releasedState == ReleasedState.Perched))
        {
            hook = null;
            releasedState = ReleasedState.Returning;
            PlayAnimation(FlyAnimation);
        }
    }

    private void UpdateReleasedPigeon()
    {
        if (owner == null || swing == null)
        {
            Debug.LogError("The released pigeon lost its player or SwingController.", this);
            enabled = false;
            return;
        }

        if (releasedState == ReleasedState.Following)
        {
            SendToNextThrownCrumb();
        }

        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame &&
            (releasedState == ReleasedState.Following || releasedState == ReleasedState.Returning ||
             (releasedState == ReleasedState.WaitingAtCrumb && !visitingThrownCrumb)))
        {
            SendToNextCrumb();
        }

        switch (releasedState)
        {
            case ReleasedState.Following:
                sprite.flipX = !owner.IsFacingRight();
                MoveTowards((Vector2)owner.transform.position + followOffset);
                break;
            case ReleasedState.PreparingThrow:
                if (hook == null || !hook.gameObject.activeInHierarchy)
                {
                    swing.ReleaseSwing();
                }
                else
                {
                    sprite.flipX = !owner.IsFacingRight();
                    MoveTowards((Vector2)owner.transform.position + followOffset);
                }
                break;
            case ReleasedState.Returning:
                sprite.flipX = !owner.IsFacingRight();
                if (MoveTowards((Vector2)owner.transform.position + followOffset))
                {
                    releasedState = ReleasedState.Following;
                }
                break;
            case ReleasedState.FlyingToHook:
                if (hook == null || !hook.gameObject.activeInHierarchy)
                {
                    swing.ReleaseSwing();
                }
                else
                {
                    float horizontalDistance = hook.position.x - transform.position.x;
                    if (horizontalDistance != 0f)
                    {
                        sprite.flipX = horizontalDistance < 0f;
                    }
                    if (MoveTowards(hook.position))
                    {
                        if (swing.AttachPigeonToHook(this, hook))
                        {
                            releasedState = ReleasedState.Perched;
                            PlayAnimation(LandAnimation);
                        }
                        else
                        {
                            swing.ReleaseSwing();
                        }
                    }
                }
                break;
            case ReleasedState.Perched:
                if (hook == null || !hook.gameObject.activeInHierarchy)
                {
                    swing.ReleaseSwing();
                }
                else
                {
                    SetPosition(hook.position);
                }
                break;
            case ReleasedState.FlyingToCrumb:
                if (crumbTarget == null)
                {
                    releasedState = ReleasedState.Returning;
                }
                else if (MoveTowards(crumbTarget.transform.position))
                {
                    releasedState = ReleasedState.WaitingAtCrumb;
                    if (visitingThrownCrumb)
                    {
                        crumbWaitUntil = Time.time + 5f;
                        PlayAnimation(LandAnimation);
                    }
                    else
                    {
                        CollectCrumb();
                    }
                }
                break;
            case ReleasedState.WaitingAtCrumb:
                if (visitingThrownCrumb && Time.time >= crumbWaitUntil)
                {
                    CollectCrumb();
                    releasedState = ReleasedState.Returning;
                    PlayAnimation(FlyAnimation);
                }
                break;
        }
    }

    private void CollectCrumb()
    {
        if (crumbTarget != null)
        {
            BreadCrumbBehavior crumb = crumbTarget.GetComponent<BreadCrumbBehavior>();
            if (crumb != null)
            {
                crumb.CollectByPigeon();
            }
            else
            {
                Debug.LogError("Queued breadcrumb is missing BreadCrumbBehavior.", crumbTarget);
            }
        }
        crumbTarget = null;
    }

    private void SendToNextThrownCrumb()
    {
        while (thrownBreadCrumbs.Count > 0 && thrownBreadCrumbs.Peek() == null)
        {
            thrownBreadCrumbs.Dequeue();
        }

        if (thrownBreadCrumbs.Count > 0 && thrownBreadCrumbs.Peek().collectable)
        {
            crumbTarget = thrownBreadCrumbs.Dequeue().gameObject;
            visitingThrownCrumb = true;
            releasedState = ReleasedState.FlyingToCrumb;
            PlayAnimation(FlyAnimation);
        }
    }

    private void SendToNextCrumb()
    {
        while (BreadCrumbs.Count > 0 && BreadCrumbs.Peek() == null)
        {
            BreadCrumbs.Dequeue();
        }

        if (BreadCrumbs.Count > 0)
        {
            crumbTarget = BreadCrumbs.Dequeue();
            visitingThrownCrumb = false;
            releasedState = ReleasedState.FlyingToCrumb;
            PlayAnimation(FlyAnimation);
        }
        else if (releasedState == ReleasedState.WaitingAtCrumb)
        {
            releasedState = ReleasedState.Returning;
        }
    }

    private bool MoveTowards(Vector2 destination)
    {
        Vector2 position = Vector2.MoveTowards(transform.position, destination, speed * Time.deltaTime);
        SetPosition(position);
        return position == destination;
    }

    private void SetPosition(Vector2 position)
    {
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    private void PlayAnimation(int state)
    {
        if (animator != null)
        {
            animator.Play(state, 0, 0f);
        }
    }

    private void OnDisable()
    {
        if (released && swing != null)
        {
            swing.ReleaseSwing();
        }
    }


    // 2nd - Make pigeon follow the queue/arrary of breadcrumbs. 
    // Grab game object of bread crumb. Name "BCGO"
    
    /*
    void OnTriggerEnter2D(Collider2D coll)
    {
        //^ Script being entered on it, activates it. ^
        if (coll.gameObject == BreadCrumbs.Peek())
        {

            Destroy(coll.gameObject);
            BreadCrumbs.Dequeue(); 
            
        }
    }
    */

    // BreadCrumbLimit: total breadcrumbs in inventory. 
    // BreadCrumbAmount: Amount of bread crumbs on screen. 
    /// Within in the updates account for player picking up breadcrumbs and rats. 
    /// Activating Pigeon, goes to the queued breadcrumb, nulls it, activate again, to the next. Returns when whole queue is null after final input. 
    //// Figure out how to see selected deletion.
    //// Possibly checking a collided object. 
    //// ^ Possibly be checking for null. 

    // 3rd - Bird collison. 
    // No collision of floors and walls. 


    /*
     --- End of Pigeon Ability for Crumb Collection --- Odin
     */
}
