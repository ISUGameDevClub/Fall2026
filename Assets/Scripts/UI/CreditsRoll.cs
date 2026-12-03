using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(Animator))]
public class CreditsRoll : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float rollProgress;

    private RectTransform content;
    private RectTransform viewport;
    private Animator animator;
    private float normalSpeed;
    private float viewportWidth = -1f;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        normalSpeed = animator.speed;
    }

    private void Start()
    {
        content = (RectTransform)transform;
        viewport = content.parent as RectTransform;
        if (viewport == null)
        {
            Debug.LogError("CreditsContent needs a RectTransform viewport parent.", this);
            enabled = false;
            return;
        }

        UpdatePosition();
    }

    private void Update()
    {
        bool fastForward = (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) ||
                           (Mouse.current != null && Mouse.current.leftButton.isPressed);
        animator.speed = normalSpeed * (fastForward ? 3f : 1f);
    }

    private void OnDisable()
    {
        if (animator != null)
            animator.speed = normalSpeed;
    }

    private void LateUpdate()
    {
        UpdatePosition();
    }

    private void UpdatePosition()
    {
        if (!Mathf.Approximately(viewportWidth, viewport.rect.width))
        {
            viewportWidth = viewport.rect.width;
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(viewportWidth * 0.9f, 1000f));
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }

        Vector2 position = content.anchoredPosition;
        position.y = Mathf.Lerp(-viewport.rect.height, content.rect.height, rollProgress);
        content.anchoredPosition = position;
    }
}
