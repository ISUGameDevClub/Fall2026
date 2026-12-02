using UnityEngine;
using UnityEngine.SceneManagement;

public class RaccoonKeyLevelExit : MonoBehaviour
{
    [SerializeField] private string destinationScene;
    private bool loading;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(destinationScene) || !Application.CanStreamedLevelBeLoaded(destinationScene))
        {
            Debug.LogError("Assign a destination scene included in Build Settings.", this);
            enabled = false;
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!loading && RaccoonKey.HasKey && other.CompareTag("Player"))
        {
            loading = true;
            SceneManager.LoadScene(destinationScene);
        }
    }
}
