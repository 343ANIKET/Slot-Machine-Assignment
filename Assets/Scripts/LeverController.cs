using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles a Canvas UI Button lever with zero external dependencies.
/// Disables itself while spinning or while the result popup panel is open.
/// </summary>
public class LeverController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("UI Button on the lever (auto-detected if attached to the same GameObject).")]
    public Button leverButton;

    [Tooltip("Optional Animator for a custom lever pull animation.")]
    public Animator leverAnim;

    [Tooltip("Reference to the SlotMachineController to trigger Spin().")]
    public SlotMachineController SMC;

    [Header("Animation Settings")]
    [SerializeField] private string pullTriggerName = "IsClicked";
    [Tooltip("Downward pixel pull used when no Animator is assigned.")]
    [SerializeField] private float pullDropPixels = 28f;
    [SerializeField] private float pullAnimDuration = 0.22f;

    [SerializeField] private bool isSpinning = false;

    [Header("Audio")]
    [SerializeField] private AudioSource leverAudioSource;
    [SerializeField] private AudioClip leverPullClip;
    [Range(0f, 10f)]
    [SerializeField] private float leverVolume = 1.5f;

    private RectTransform _rectTransform;
    private Vector2 _initialAnchoredPos;
    private Coroutine _pullRoutine;

    private void Awake()
    {
        if (leverButton == null)
        {
            leverButton = GetComponent<Button>();
        }

        _rectTransform = GetComponent<RectTransform>();
        if (_rectTransform != null)
        {
            _initialAnchoredPos = _rectTransform.anchoredPosition;
        }

        if (leverAudioSource == null)
        {
            leverAudioSource = GetComponent<AudioSource>();
        }

    }

    private void Start()
    {
        if (SMC == null)
        {
            SMC = SlotMachineController.Instance != null
                ? SlotMachineController.Instance
                : FindFirstObjectByType<SlotMachineController>();
        }
    }

    private void OnEnable()
    {
        if (leverButton != null)
        {
            leverButton.onClick.RemoveListener(PullLever);
            leverButton.onClick.AddListener(PullLever);
        }
    }

    private void OnDisable()
    {
        if (leverButton != null)
        {
            leverButton.onClick.RemoveListener(PullLever);
        }
    }

    private void Update()
    {
        if (leverButton != null && SMC != null)
        {
            leverButton.interactable = !isSpinning && !SMC.IsSpinning && !SMC.IsPopupOpen;
        }
    }

    public void PullLever()
    {
        if (isSpinning || SMC == null || SMC.IsSpinning || SMC.IsPopupOpen)
        {
            return;
        }

        isSpinning = true;
        if (leverButton != null)
        {
            leverButton.interactable = false;
        }

        PlayPullAnimation();
        if (leverAudioSource != null && leverPullClip != null)
        {
            leverAudioSource.PlayOneShot(leverPullClip, leverVolume);
        }
        SMC.Spin(this);
    }

    private void PlayPullAnimation()
    {
        if (leverAnim != null && !string.IsNullOrEmpty(pullTriggerName))
        {
            leverAnim.SetTrigger(pullTriggerName);
            return;
        }

        if (_rectTransform != null && pullDropPixels > 0f && pullAnimDuration > 0f)
        {
            if (_pullRoutine != null)
            {
                StopCoroutine(_pullRoutine);
            }
            _pullRoutine = StartCoroutine(PullBounceRoutine());
        }
    }

    private IEnumerator PullBounceRoutine()
    {
        float halfDuration = pullAnimDuration * 0.5f;
        Vector2 droppedPos = _initialAnchoredPos + Vector2.down * pullDropPixels;
        float t = 0f;

        while (t < halfDuration)
        {
            t += Time.deltaTime;
            _rectTransform.anchoredPosition = Vector2.Lerp(_initialAnchoredPos, droppedPos, Mathf.Clamp01(t / halfDuration));
            yield return null;
        }

        t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            _rectTransform.anchoredPosition = Vector2.Lerp(droppedPos, _initialAnchoredPos, Mathf.Clamp01(t / halfDuration));
            yield return null;
        }

        _rectTransform.anchoredPosition = _initialAnchoredPos;
        _pullRoutine = null;
    }

    /// <summary>
    /// Called by SlotMachineController when all columns have stopped.
    /// </summary>
    public void UnlockLever()
    {
        isSpinning = false;
        if (leverButton != null && SMC != null)
        {
            leverButton.interactable = !SMC.IsPopupOpen;
        }
    }
}