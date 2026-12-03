using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private Animator quitAnimator;
    [SerializeField] private AnimationClip quitAnimation;
    private bool quitting;

        public void goToCredits()
    {
        SceneManager.LoadScene("Credits");
    }

    public void goToStart()
    {
        SceneManager.LoadScene("Lvl.1 Alley Katelyn");
    }

    public void goToSettings()
    {
        SceneManager.LoadScene("Settings");
    }

    public void QuitGame()
    {
        if (!quitting)
        {
            quitting = true;
            StartCoroutine(QuitAfterAnimation());
        }
    }

    private IEnumerator QuitAfterAnimation()
    {
        int quitState = Animator.StringToHash("Base Layer.Quit");
        if (quitAnimator == null || quitAnimation == null || quitAnimator.runtimeAnimatorController == null ||
            !quitAnimator.gameObject.activeInHierarchy)
        {
            Debug.LogError("Assign an active quit animator and its animation clip.", this);
        }
        else
        {
            quitAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            quitAnimator.speed = 1f;
            quitAnimator.enabled = true;
            if (quitAnimator.HasState(0, quitState) &&
                System.Array.IndexOf(quitAnimator.runtimeAnimatorController.animationClips, quitAnimation) >= 0)
            {
                quitAnimator.Play(quitState, 0, 0f);
                yield return null;
                yield return new WaitForSecondsRealtime(quitAnimation.length);
            }
            else
            {
                Debug.LogError("The quit animator must contain the Quit state and assigned clip.", this);
            }
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
