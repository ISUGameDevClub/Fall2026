using UnityEngine;


/*
 * ANIMAL CONTROL SETUP:
 *
 * Animal Control GameObject:
 *      - Make sure it has a "AnimalControl" tag!!!
 *      - Make sure it has a Rigidbody2D
 *      - Make sure it has a CapsuleCollider2D or BoxCollider2D (NOT a trigger!!!)
 *      - SpriteRenderer
 *      - Animator using the AnimalControl controller
 *      - This AnimalControlAI script
 * Player: Tag = "Player" If the player does not have the "Player" tag, this ain't gonna work right.
 * Animator parameters: MoveSpeed (float), Spotted (trigger), Chasing (bool).
 *
 * Level geometry:
 *      - Needs a Collider2D
 *      - The "AI" recognizes all surfaces that have the "ground" layer. If it does not have a "ground" layer, the AI won't detect it.
 * Patrol Range is the distance to either side of the starting position.
 * Select the enemy in the Scene view to see its patrol limits. Chasing can
 * leave this range; after losing sight, the enemy returns to it.
 *
 * The AI finds the Player by tag(!!!), checks its distance, then uses a
 * Raycast to see whether a wall or other Ground object is blocking its view.
 */

/*
 * The Design Document only had two sentences.
 * "If player enters radius of animal control, they go back to last checkpoint"
 * and
 * "Must get evade or block their line of sight"
 * So, the enemy is really simple.
 * The Enemy will turn around and change its velocity when it encounters: A ledge, a wall (classified with a "ground" layer!), or another "AnimaControl" tagged enemy.
 * Since I don't know where anything about any checkpoints, I've assumed "they go back to last checkpoint" as "not my job."
 * When the enemy first sees the player, it plays its spot animation and chases.
 * The player can be spotted on either side as long as line of sight is clear.
 */

public class AnimalControlAI : MonoBehaviour
{
    private static readonly int MoveSpeedParameter = Animator.StringToHash("MoveSpeed");
    private static readonly int SpottedParameter = Animator.StringToHash("Spotted");
    private static readonly int ChasingParameter = Animator.StringToHash("Chasing");

    //AI variables
    /* [SerializeField] keeps the variable private
     * while still allowing us to change it from Unity's Inspector tab.
     */

    //How fast Animal Control moves while patrolling.
    [SerializeField] private float moveSpeed = 3.0f;

    [SerializeField] private float chaseSpeed = 4.0f;

    [SerializeField, Min(0f)] private float patrolRange = 5.0f;

    //-1 and +1 for direction. -1 for left, +1 for right.
    private int moveDirection = 1;


    //How far ahead of Animal Control we check for a wall.
    [SerializeField] private float wallCheckDistance = 0.6f;

    //How far ahead of Animal Control we check for a player.
    //[SerializeField] private float playerCheckDistance = 0.6f;

    //Which physics layer(s) count as solid level geometry.
    //Set this to the "Ground" layer in Unity's Inspector panel!!!
    [SerializeField] private LayerMask groundLayer = 1 << 3;


    //How far IN FRONT of Animal Contorl's foot we begin checking for a ledge.
    [SerializeField] private float ledgeCheckForwardDistance = 0.1f;

    //How far DOWN we check for ground.
    [SerializeField] private float ledgeCheckDistance = 0.4f;


    //How close the Player needs to be before Animal Control can see them.
    //This replaces the old CircleCollider2D detection radius.
    [SerializeField] private float detectionRadius = 5.0f;

    //Raises the start of our sight Raycast above Animal Control's feet.
    //Basically tells the Raycast approximately where Animal Control's "eyes" are.
    [SerializeField] private float eyeHeight = 0.3f;


    //Retrieve a reference to the RigidBody2D
    //We will use this to control movement.
    private Rigidbody2D rigidBody;

    //Reference to the Animal Control's SpriteRenderer.
    //We will use this to visually flip the enemy when changing directions.

    private SpriteRenderer spriteRenderer;

    //Reference to the Animal Control's physical collider.
    //We use its size when checking for walls and ledges.
    private Collider2D bodyCollider;

    //Reference to the Player's Transform.
    //We use this to know where the Player currently is.
    private Transform playerTransform;

    private PlayerRespawn playerRespawn;
    private Animator animator;
    private bool isChasing;
    private bool wasPlayerVisible;
    private float patrolCenterX;

    public float timeBeforeFree;
    // Kept serialized so existing prefab values remain intact.

    private void Awake() //Upon initialization of this particular component.
                         //"Start()" would be closer to UE5's "BeginPlay"
                         //"Awake()" would start *sooner* than "BeginPlay"
                         //"FixedUpdate()" is used for physics behavior and runs on the physics timestep.
    {
        /*
         * Find the components attached to this same GameObject (~Actor)
         * and store references to them.
         *
         * Because of this, the Rigidbody2D, SpriteRenderer, and physical collider
         * all need to be attached to the same GameObject as this script.
         */
        rigidBody = GetComponent<Rigidbody2D>();

        spriteRenderer = GetComponent<SpriteRenderer>();

        bodyCollider = GetComponent<CapsuleCollider2D>();
        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<BoxCollider2D>();
        }
        if (bodyCollider == null || !bodyCollider.enabled || bodyCollider.isTrigger)
        {
            Debug.LogError("Animal Control requires an enabled, non-trigger CapsuleCollider2D or BoxCollider2D.", this);
            enabled = false;
            return;
        }
        patrolCenterX = rigidBody.position.x;
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            Debug.LogError("Animal Control requires an Animator component.", this);
            enabled = false;
            return;
        }

        /*
         * Search the scene for the GameObject tagged "Player."
         * If we find it, save a reference to its Transform.
         *
         * This means Animal Control can keep track of where the Player is
         * without needing a CircleCollider2D trigger around itself.
         */
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            playerTransform = playerObject.transform;
            playerRespawn = playerObject.GetComponent<PlayerRespawn>();
            if (playerRespawn == null)
            {
                Debug.LogError("The Player object requires a PlayerRespawn component.", playerObject);
            }
        }
    }



    private void FixedUpdate() //Good for physics-related behavior
    {
        bool playerVisible = CanSeePlayer();
        if (playerVisible && !wasPlayerVisible)
        {
            animator.SetTrigger(SpottedParameter);
        }
        wasPlayerVisible = playerVisible;

        isChasing = playerVisible;
        animator.SetBool(ChasingParameter, isChasing);

        float speed = isChasing ? chaseSpeed : moveSpeed;
        if (isChasing)
        {
            float horizontalDifference = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(horizontalDifference) > 0.05f)
            {
                SetFacingDirection(horizontalDifference > 0f ? 1 : -1);
            }

            if (CheckForLedge(speed))
            {
                speed = 0f;
            }
        }
        else
        {
            float range = Mathf.Max(0f, patrolRange);
            float offset = rigidBody.position.x - patrolCenterX;
            if (range == 0f && Mathf.Approximately(offset, 0f))
            {
                speed = 0f;
            }
            else
            {
                if (IsAtPatrolLimit(offset, range, speed))
                {
                    TurnAround();
                }

                if (CheckForWall() || CheckForLedge(speed))
                {
                    TurnAround();
                    if (offset * moveDirection >= range || CheckForWall() || CheckForLedge(speed))
                    {
                        TurnAround();
                        speed = 0f;
                    }
                }
            }

            float distanceToLimit = range - offset * moveDirection;
            speed = Mathf.Min(speed, Mathf.Max(0f, distanceToLimit) / Time.fixedDeltaTime);
        }

        rigidBody.linearVelocity = new Vector2(
            moveDirection * speed,
            rigidBody.linearVelocity.y
        );
        animator.SetFloat(MoveSpeedParameter, Mathf.Abs(rigidBody.linearVelocity.x));

    }

    private bool IsAtPatrolLimit(float offset, float range, float speed)
    {
        // Reverse within one physics step rather than relying on an exact float position.
        float tolerance = Mathf.Min(range * 0.5f, Mathf.Max(0.001f, Mathf.Max(0f, speed) * Time.fixedDeltaTime));
        return offset * moveDirection >= range - tolerance;
    }



    //Turns the AI around.
    private void TurnAround()
    {
        //Multiply the current direction by -1
        //Every call reverses the movement direction.
        SetFacingDirection(-moveDirection);
    }

    private void SetFacingDirection(int direction)
    {
        moveDirection = direction;
        spriteRenderer.flipX = moveDirection < 0;
    }



    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("AnimalControl"))
        {
            TurnAround();
        }
        else if (collision.gameObject.CompareTag("Player") && playerRespawn != null)
        {
            playerRespawn.Respawn();
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player") && playerRespawn != null)
        {
            playerRespawn.Respawn();
        }
    }

    //Checks whether Animal Control can currently see the Player.
    private bool CanSeePlayer()
    {
        /*
         * If Awake() never found a Player GameObject, then we have no
         * Player position to check against.
         */
        if (playerTransform == null)
        {
            return false;
        }


        /*
         * STEP 1: Is the Player close enough?
         *
         * Subtract Animal Control's position from teh Player's position.
         * This gives us a Vector pointing FROM Animal Control TO the Player.
         */
        Vector2 differenceToPlayer =
            (Vector2)playerTransform.position -
            (Vector2)transform.position;


        /*
         * "sqrMagnitude" gives us the squared length of that Vector.
         *
         * Since distanceSquared is squared, detectionRadius also needs to
         * be squared before the two values can be compared.
         */
        float distanceSquared = differenceToPlayer.sqrMagnitude;

        float detectionRadiusSquared =
            detectionRadius * detectionRadius;

        //Too far away = Animal Control CANNOT see the Player.
        if (distanceSquared > detectionRadiusSquared)
        {
            return false;
        }


        /*
         * STEP 2: Is a wall blocking Animal Control's view?
         * First, make an approximate "eye position." 
         * Maybe play around with this value, cuz I never really checked.
         * See "eyeHeight" variable.
         * This is just Animal Control's position moved upward by approximate eyeHeight.
         */
        Vector2 eyePosition = new Vector2(
            transform.position.x,
            transform.position.y + eyeHeight
        );

        //Save the player's current position as a Vector2.
        Vector2 playerPosition = playerTransform.position;
        /*
         * Subtract the eye position from the Player position.
         * This gives us the direction FROM Animal Control's eyes TO the Player.
         */
        Vector2 directionToPlayer =
            playerPosition - eyePosition;

        //Get the actual distance between Animal Control's eyes and the Player.
        float distanceToPlayer =
            directionToPlayer.magnitude;
        /*
         * Normalize() changes the Vector's length to 1 without changing
         * the direction it points.
         *
         * Physics2D.Raycast() wants a direction, while distanceToPlayer
         * separately tells it how far to cast.
         */
        directionToPlayer.Normalize();


        /*
         * Raycast is similar to UE5's Line Trace.
         *
         * We cast FROM Animal Control's eyes TOWARD the Player.
         *
         * IMPORTANT:
         * This Raycast ONLY checks the "Ground" layer.
         * We already know where the Player is, so we do NOT need the
         * Raycast to hit the Player.
         *
         * We only care whether a wall, floor, platform, etc. on the
         * Ground layer is sitting BETWEEN Animal Control and the Player.
         * 
         * THIS IS WHY OBSTACLES NEED TO HAVE THE "ground" LAYER!!!
         */
        RaycastHit2D obstacleHit = Physics2D.Raycast(
            eyePosition,             //Origin
            directionToPlayer,       //Direction
            distanceToPlayer,        //Distance
            groundLayer              //Layers to detect (Ground!)
        );


        /*
         * Draw the same sight-line in Unity's Scene view for debugging.
         * This does NOT appear on the player's actual game screen.
         */
        Debug.DrawRay(
            eyePosition,
            directionToPlayer * distanceToPlayer,
            Color.green
        );


        //If the Raycast hit "Ground," something is blocking Animal Control's view.
        if (obstacleHit.collider != null)
        {
            return false; //There's an obstacle in the way. Player is NOT seen.
        }
        /*
         * If we reached this point:
         * The Player exists. Yes
         * The Player is close enough. Yes
         * Nothing on the Ground layer is blocking the view. Yes
         * Therefore, Animal Control can see the Player.
         */
        return true; //Seen!
    }



    //Makes the AI check for a wall (Knows when to turn around)
    private bool CheckForWall()
    {
        /*
         * We create a smaller BoxCast using Animal Control's physical collider.
         * The cast is only 20% as wide and 70% as tall as the real collider. Hence my 0.2f and0.7f
         * (Maybe play around with these values too).
         * This keeps the wall check concentrated in front of Animal Control
         * instead of using its entire physical body.
         */
        Vector2 wallCheckSize = new Vector2(
            bodyCollider.bounds.size.x * 0.2f,
            bodyCollider.bounds.size.y * 0.7f
        );


        /*
         * BoxCast is similar to UE5's Box Trace.
         * Unlike a Raycast (UE5's Line Trace), a BoxCast checks using
         * a rectangular area instead of one thin line.
         * We cast in whatever direction moveDirection currently points.
         */
        RaycastHit2D wallHit = Physics2D.BoxCast(
            bodyCollider.bounds.center,         //Origin
            wallCheckSize,                      //Size of box
            0.0f,                               //rotation
            Vector2.right * moveDirection,      //Direction
            wallCheckDistance,                  //Distance
            groundLayer                         //Layers to detect (Ground)!
        );

        //If the BoxCast hit something on Ground, there is a wall ahead.
        return wallHit.collider != null;
    }



    //Makes the "AI" check whether there is still floor in front of it.
    private bool CheckForLedge(float speed)
    {
        /*
         * Find a point slightly IN FRONT of Animal Control's front foot.
         *
         * bodyCollider.bounds.extents.x is HALF the collider's width.
         * We add ledgeCheckForwardDistance so the point is placed a little
         * farther forward than the collider itself.
         *
         * moveDirection makes that point move to the correct side:
         * +1 = right side
         * -1 = left side
         */
        Vector2 ledgeCheckOrigin = new Vector2(
            bodyCollider.bounds.center.x +
            (
                (bodyCollider.bounds.extents.x +
                 ledgeCheckForwardDistance + Mathf.Max(0f, speed) * Time.fixedDeltaTime)
                * moveDirection
            ),
            //Start just slightly above the very bottom of the collider.
            bodyCollider.bounds.min.y + 0.05f
        );


        /*
         * Raycast straight DOWN from the point in front of Animal Control.
         * If we hit Ground, there is still floor there.
         * If we hit nothing, Animal Control is about to walk off a ledge.
         * Don't let em' walk off the edge. No bueno.
         */
        RaycastHit2D groundHit = Physics2D.Raycast(
            ledgeCheckOrigin,        //Origin
            Vector2.down,            //Direction
            ledgeCheckDistance,      //Distance
            groundLayer              //Layers to detect (Ground!)
        );

       // Debug.Log("Found Ledge: " + groundHit == null);
        //No Ground layer underneath the forward point = there is a ledge ahead.
        return groundHit.collider == null;
    }

    private void OnDrawGizmosSelected()
    {
        float centerX = Application.isPlaying ? patrolCenterX : transform.position.x;
        float range = Mathf.Max(0f, patrolRange);
        Vector3 left = new Vector3(centerX - range, transform.position.y, transform.position.z);
        Vector3 right = new Vector3(centerX + range, transform.position.y, transform.position.z);
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(left, right);
        Gizmos.DrawWireSphere(left, 0.15f);
        Gizmos.DrawWireSphere(right, 0.15f);
    }
}
