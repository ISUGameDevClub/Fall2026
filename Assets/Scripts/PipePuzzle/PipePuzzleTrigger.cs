using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class PipePuzzleTrigger : MonoBehaviour
{
    [SerializeField] private GameObject puzzle;
    [SerializeField] private GameObject rewardKey;

    private PuzzleManager modal;
    private PipePuzzleManager board;
    private bool puzzleOpen;
    private float completionTime = -1f;

    private void Awake()
    {
        if (puzzle == null || rewardKey == null || !GetComponent<BoxCollider2D>().isTrigger)
        {
            Debug.LogError("Assign the pipe puzzle and reward key, and set the collider as a trigger.", this);
            enabled = false;
            return;
        }

        modal = puzzle.GetComponentInChildren<PuzzleManager>(true);
        board = puzzle.GetComponentInChildren<PipePuzzleManager>(true);
        if (modal == null || board == null)
        {
            Debug.LogError("The pipe puzzle must contain a puzzle modal and pipe board.", this);
            enabled = false;
            return;
        }

        puzzle.SetActive(false);
        rewardKey.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || puzzleOpen || !other.CompareTag("Player"))
        {
            return;
        }

        puzzle.SetActive(true);
        modal.OpenPuzzle();
        if (!modal.IsOpen)
        {
            Debug.LogError("The pipe puzzle modal could not be opened.", this);
            puzzle.SetActive(false);
            return;
        }

        puzzleOpen = true;
    }

    private void Update()
    {
        if (!puzzleOpen)
        {
            return;
        }

        if (!puzzle.activeInHierarchy || !board.isActiveAndEnabled)
        {
            ClosePuzzle();
            return;
        }

        if (!board.PuzzleSolved)
        {
            return;
        }

        if (completionTime < 0f)
        {
            completionTime = Time.unscaledTime + 3f;
        }
        else if (Time.unscaledTime >= completionTime)
        {
            rewardKey.SetActive(true);
            ClosePuzzle();
            enabled = false;
        }
    }

    private void ClosePuzzle()
    {
        if (!puzzleOpen)
        {
            return;
        }

        modal.ClosePuzzle();
        puzzle.SetActive(false);
        puzzleOpen = false;
        completionTime = -1f;
    }

    private void OnDisable()
    {
        ClosePuzzle();
    }
}
