using UnityEngine;
using UnityEngine.InputSystem;

public class BoxRemover : MonoBehaviour
{
    [SerializeField] private PigeonManager pigeonPrefab;
    private bool playerInside;
    private PlayerController player;
    public bool PlayerInside => playerInside;

    void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            PreparePlayer(playerObject.GetComponent<PlayerController>());
        }
    }

    void Update()
    {
        if (playerInside && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (player != null && player.ReleasePigeon(pigeonPrefab, transform.position))
            {
                Destroy(gameObject);
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PreparePlayer(other.GetComponent<PlayerController>());
            playerInside = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
        }
    }

    private void PreparePlayer(PlayerController playerController)
    {
        if (playerController == null)
        {
            Debug.LogError("The Player needs a PlayerController to release the pigeon.", this);
            return;
        }

        player = playerController;
        SwingController swing = player.GetComponent<SwingController>();
        if (swing == null)
        {
            Debug.LogError("The Player needs a SwingController to use the pigeon.", player);
            return;
        }

        swing.RequirePigeon();
    }
}
