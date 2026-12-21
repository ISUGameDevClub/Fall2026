using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using FMODUnity;

public class SwingController : MonoBehaviour
{
    [SerializeField] private float maxHookDistance = 20f;
    [SerializeField] private string hookTag = "Hook";
    [SerializeField] private EventReference hookSound;

    private DistanceJoint2D swingJoint;

    private void Awake()
    {
        swingJoint = gameObject.AddComponent<DistanceJoint2D>();
        swingJoint.enabled = false;
        swingJoint.autoConfigureDistance = false;
        swingJoint.maxDistanceOnly = false;
    }

    public void OnSwing(InputAction.CallbackContext context)
    {
        if (PlayerController.instance.ableToMove)
        {


            if (context.performed)
            {
                AttachToNearestHook();
                RuntimeManager.PlayOneShot(hookSound, transform.position);
            }
            else if (context.canceled)
            {
                ReleaseSwing();
            }
        }
    }

    private void AttachToNearestHook()
    {
        GameObject nearestHook = FindNearestHook();

        if (nearestHook == null)
        {
            return;
        }

        Rigidbody2D hookBody = nearestHook.GetComponent<Rigidbody2D>();
        swingJoint.connectedBody = hookBody;

        if (hookBody == null)
        {
            swingJoint.connectedAnchor = nearestHook.transform.position;
        }

        swingJoint.distance = Vector2.Distance(transform.position, nearestHook.transform.position);
        swingJoint.enabled = true;
        swingJoint.enableCollision = true;
    }

    private GameObject FindNearestHook()
    {
        GameObject nearestHook = null;
        float nearestDistance = maxHookDistance * maxHookDistance;

        foreach (GameObject hook in GameObject.FindGameObjectsWithTag(hookTag))
        {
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
        swingJoint.enabled = false;
        swingJoint.connectedBody = null;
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