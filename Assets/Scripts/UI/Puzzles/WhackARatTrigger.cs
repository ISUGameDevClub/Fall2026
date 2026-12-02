using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class WhackARatTrigger : MonoBehaviour
{
    [SerializeField] private GameObject puzzle;

    private void Awake()
    {
        if (puzzle == null)
        {
            Debug.LogError("Assign the Whack-A-Rat puzzle instance.", this);
            enabled = false;
            return;
        }

        puzzle.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            puzzle.SetActive(true);
            enabled = false;
        }
    }
}
