using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class WhackARatManager : MonoBehaviour
{
    [Header("Modal UI")]
    [SerializeField] private GameObject puzzleView;
    [SerializeField] private GameObject puzzlePanel;
    [SerializeField] private GameObject openPuzzleButton;
    [SerializeField] private Selectable firstSelected;

    [Header("Gameplay")]
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private string puzzleActionMap;
    [SerializeField] private bool pauseGameplay = true;

    [Header("Whack-A-Rat")]
    [SerializeField, Min(1)] private int hitsToWin = 10;
    [SerializeField, Min(0.01f)] private float roundDuration = 30f;
    [SerializeField] private GameObject rewardKey;

    [Header("Round Status Text")]
    [SerializeField] private TextMeshProUGUI readyStatus;
    [SerializeField] private TextMeshProUGUI playingStatus;
    [SerializeField] private TextMeshProUGUI winStatus;
    [SerializeField] private TextMeshProUGUI retryStatus;

    [Header("Rat Timing (seconds)")]
    [SerializeField, Min(0f)] private float minimumWaitTime = 1f;
    [SerializeField, Min(0f)] private float maximumWaitTime = 6f;
    [SerializeField, Min(0f)] private float minimumVisibleTime = 1f;
    [SerializeField, Min(0f)] private float maximumVisibleTime = 3f;

    private float previousTimeScale = 1f;
    private string previousActionMap;
    private PopUpRat[] rats;
    private TextMeshProUGUI[] statusLabels;
    private string[] statusTemplates;
    private double roundEndTime;
    private double winCloseTime;
    private float remainingTime;
    private int displayedSeconds = -1;
    private bool won;
    private bool lost;
    private bool viewActive;
    private bool pausedForView;
    private bool switchedActionMap;

    public bool IsOpen { get; private set; }

    private int score = 0;

    private void Awake()
    {
        if (puzzleView == null || puzzlePanel == null || openPuzzleButton == null)
        {
            Debug.LogError("Assign the Whack-A-Rat view, puzzle board, and start button.", this);
            enabled = false;
            return;
        }

        puzzlePanel.SetActive(true);
        rats = puzzlePanel.GetComponentsInChildren<PopUpRat>(true);
        if (rats.Length == 0)
        {
            Debug.LogError("The Whack-A-Rat puzzle board has no rat holes.", this);
            enabled = false;
            return;
        }

        foreach (PopUpRat rat in rats)
        {
            rat.ResetPuzzle();
            rat.enabled = false;
        }

        if (readyStatus == null || playingStatus == null || winStatus == null || retryStatus == null)
        {
            Debug.LogError("Assign all four Whack-A-Rat round status text objects.", this);
            enabled = false;
            return;
        }
        statusLabels = new[] { readyStatus, playingStatus, winStatus, retryStatus };
        statusTemplates = new string[statusLabels.Length];
        for (int i = 0; i < statusLabels.Length; i++)
        {
            statusTemplates[i] = statusLabels[i].text;
        }
        remainingTime = roundDuration;
        UpdateScore();
    }

    private void OnEnable()
    {
        if (puzzleView != null && puzzleView.activeInHierarchy)
        {
            SuspendGameplay();
        }
    }

    private void Update()
    {
        if (puzzleView.activeInHierarchy)
        {
            SuspendGameplay();
        }
        else if (viewActive)
        {
            if (IsOpen)
            {
                if (won)
                {
                    CompleteWin();
                }
                else
                {
                    ClosePuzzle();
                }
            }
            RestoreGameplay();
        }

        if (!IsOpen)
        {
            return;
        }

        if (won)
        {
            if (Time.unscaledTimeAsDouble >= winCloseTime)
            {
                CompleteWin();
            }
            return;
        }

        remainingTime = Mathf.Max(0f, (float)(roundEndTime - Time.unscaledTimeAsDouble));
        if (remainingTime <= 0f)
        {
            FinishRound(false);
        }
        else if (Mathf.CeilToInt(remainingTime) != displayedSeconds)
        {
            UpdateScore();
        }
    }

    public void StartPuzzle()
    {
        if (!isActiveAndEnabled || !puzzleView.activeInHierarchy || IsOpen || won)
        {
            return;
        }

        if (hitsToWin < 1 || !(roundDuration > 0f) || float.IsInfinity(roundDuration) ||
            !IsValidRange(minimumWaitTime, maximumWaitTime) ||
            !IsValidRange(minimumVisibleTime, maximumVisibleTime))
        {
            Debug.LogError("Set a positive hit target and round duration, and valid finite rat timing ranges.", this);
            return;
        }

        SuspendGameplay();

        score = 0;
        lost = false;
        remainingTime = roundDuration;
        roundEndTime = Time.unscaledTimeAsDouble + roundDuration;
        IsOpen = true;
        UpdateScore();
        foreach (PopUpRat rat in rats)
        {
            rat.SetTimingRanges(minimumWaitTime, maximumWaitTime, minimumVisibleTime, maximumVisibleTime);
            rat.ResetPuzzle();
            rat.enabled = true;
        }
        if (openPuzzleButton != null)
        {
            openPuzzleButton.SetActive(false);
        }

        if (EventSystem.current != null && firstSelected != null)
        {
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }
    }

    public void OpenPuzzle()
    {
        StartPuzzle();
    }

    public void ClosePuzzle()
    {
        if (won)
        {
            return;
        }

        if (IsOpen)
        {
            StopRound();
        }

        won = false;
        lost = false;
        score = 0;
        remainingTime = roundDuration;
        UpdateScore();
        if (openPuzzleButton != null)
        {
            openPuzzleButton.SetActive(true);
        }
    }

    private void FinishRound(bool playerWon)
    {
        won = playerWon;
        lost = !playerWon;
        if (won)
        {
            StopRats();
            winCloseTime = Time.unscaledTimeAsDouble + 3.0;
        }
        else
        {
            StopRound();
        }
        UpdateScore();
        if (!won)
        {
            openPuzzleButton.SetActive(true);
        }
    }

    private void StopRound()
    {
        IsOpen = false;
        StopRats();

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void SuspendGameplay()
    {
        if (viewActive)
        {
            return;
        }

        viewActive = true;
        pausedForView = pauseGameplay;
        if (pausedForView)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        if (playerInput != null && !string.IsNullOrWhiteSpace(puzzleActionMap))
        {
            previousActionMap = playerInput.currentActionMap?.name;
            playerInput.SwitchCurrentActionMap(puzzleActionMap);
            switchedActionMap = true;
        }
    }

    private void RestoreGameplay()
    {
        if (!viewActive)
        {
            return;
        }

        viewActive = false;
        if (pausedForView)
        {
            Time.timeScale = previousTimeScale;
            pausedForView = false;
        }

        if (switchedActionMap && playerInput != null && !string.IsNullOrWhiteSpace(previousActionMap))
        {
            playerInput.SwitchCurrentActionMap(previousActionMap);
        }
        switchedActionMap = false;
    }

    private void StopRats()
    {
        foreach (PopUpRat rat in rats)
        {
            rat.ResetPuzzle();
            rat.enabled = false;
        }
    }

    private void CompleteWin()
    {
        if (rewardKey != null)
        {
            rewardKey.SetActive(true);
        }
        else
        {
            Debug.LogError("Assign the Whack-A-Rat reward key.", this);
        }
        StopRound();
        puzzleView.SetActive(false);
        RestoreGameplay();
    }

    public void TogglePuzzle()
    {
        if (IsOpen)
        {
            ClosePuzzle();
        }
        else
        {
            StartPuzzle();
        }
    }

    // method called when rat is clicked/hit
    public void HitRat()
    {
        if (!IsOpen || won)
        {
            return;
        }

        remainingTime = Mathf.Max(0f, (float)(roundEndTime - Time.unscaledTimeAsDouble));
        if (remainingTime <= 0f)
        {
            FinishRound(false);
            return;
        }

        score++;
        if (score >= hitsToWin)
        {
            FinishRound(true);
        }
        else
        {
            UpdateScore();
        }
    }

    private void UpdateScore()
    {
        if (statusLabels == null)
        {
            return;
        }

        displayedSeconds = Mathf.CeilToInt(Mathf.Max(0f, remainingTime));
        int currentStatus = won ? 2 : IsOpen ? 1 : lost ? 3 : 0;
        for (int i = 0; i < statusLabels.Length; i++)
        {
            statusLabels[i].gameObject.SetActive(i == currentStatus);
        }

        statusLabels[currentStatus].text = statusTemplates[currentStatus]
            .Replace("{hits}", Mathf.Max(0, hitsToWin - score).ToString())
            .Replace("{seconds}", displayedSeconds.ToString());
    }

    private static bool IsValidRange(float minimum, float maximum)
    {
        return minimum >= 0f && maximum >= minimum && !float.IsInfinity(maximum);
    }

    private void OnDisable()
    {
        if (IsOpen)
        {
            if (won)
            {
                CompleteWin();
            }
            else
            {
                ClosePuzzle();
            }
        }
        RestoreGameplay();
    }
}
