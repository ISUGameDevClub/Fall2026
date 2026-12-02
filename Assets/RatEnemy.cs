using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class RatEnemy : MonoBehaviour
{
    private static readonly int StealingParameter = Animator.StringToHash("Stealing");
    private static readonly int StealingState = Animator.StringToHash("RatCrumbStealing");

    private readonly List<BreadCrumbBehavior> breadcrumbList = new List<BreadCrumbBehavior>();
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private BreadCrumbBehavior currentBreadcrumb;
    private bool isStealing;

    [SerializeField] private float speed = 3f;
    [SerializeField] private float stealingDistance = 0.25f;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        breadcrumbList.RemoveAll(breadcrumb => breadcrumb == null);

        if (isStealing)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (!animator.IsInTransition(0) &&
                state.shortNameHash == StealingState &&
                state.normalizedTime >= 1f)
            {
                FinishStealing();
            }

            return;
        }

        if (breadcrumbList.Count == 0)
        {
            return;
        }

        currentBreadcrumb = breadcrumbList[0];
        Vector3 crumbPosition = currentBreadcrumb.transform.position;
        if (Mathf.Abs(transform.position.x - crumbPosition.x) <= stealingDistance)
        {
            isStealing = true;
            animator.SetBool(StealingParameter, true);
            return;
        }

        Vector2 currentPosition = transform.position;
        Vector2 nextPosition = Vector2.MoveTowards(
            currentPosition,
            new Vector2(crumbPosition.x, transform.position.y),
            speed * Time.deltaTime
        );
        if (nextPosition.x != currentPosition.x)
        {
            spriteRenderer.flipX = nextPosition.x > currentPosition.x;
        }
        transform.position = nextPosition;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TrySenseBreadcrumb(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TrySenseBreadcrumb(other);
    }

    private void TrySenseBreadcrumb(Collider2D other)
    {
        BreadCrumbBehavior breadcrumb = other.GetComponent<BreadCrumbBehavior>();
        if (breadcrumb == null || !breadcrumb.collectable || breadcrumb.thrown)
        {
            return;
        }

        if (!breadcrumbList.Contains(breadcrumb))
        {
            breadcrumbList.Add(breadcrumb);
        }
    }

    private void FinishStealing()
    {
        if (currentBreadcrumb != null)
        {
            currentBreadcrumb.collectable = false;
            if (currentBreadcrumb.parent != null)
            {
                PlayerController player = currentBreadcrumb.parent.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.BreadCrumbAmount = Mathf.Max(0, player.BreadCrumbAmount - 1);
                }
            }

            breadcrumbList.Remove(currentBreadcrumb);
            Destroy(currentBreadcrumb.gameObject);
        }

        currentBreadcrumb = null;
        isStealing = false;
        animator.SetBool(StealingParameter, false);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            gameObject.SetActive(false);
        }
    }
}
