using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI button helper for selecting a bet tier (e.g., 50G, 60G, 100G)
/// and automatically pulling the lever to spin on click.
/// Automatically disables while spinning or while the result popup is open.
/// </summary>
public class BetButton : MonoBehaviour
{
    [Header("Bet Settings")]
    public int betAmount = 10;
    public SlotMachineController slotMachine;

    [Tooltip("Automatically pulls the lever and spins as soon as this bet button is clicked.")]
    [SerializeField] private bool spinOnClick = true;

    [Tooltip("Optional Button component (auto-detected on this GameObject if left empty).")]
    [SerializeField] private Button uiButton;

    private void Awake()
    {
        if (uiButton == null)
        {
            uiButton = GetComponent<Button>();
        }
    }

    private void Start()
    {
        if (slotMachine == null)
        {
            slotMachine = SlotMachineController.Instance != null
                ? SlotMachineController.Instance
                : FindFirstObjectByType<SlotMachineController>();
        }
    }

    private void OnEnable()
    {
        if (uiButton != null)
        {
            uiButton.onClick.RemoveListener(SetBet);
            uiButton.onClick.AddListener(SetBet);
        }

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.onCoinsChanged.AddListener(HandleStateChanged);
        }

        RefreshInteractable();
    }

    private void OnDisable()
    {
        if (uiButton != null)
        {
            uiButton.onClick.RemoveListener(SetBet);
        }

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.onCoinsChanged.RemoveListener(HandleStateChanged);
        }
    }

    private void Update()
    {
        RefreshInteractable();
    }

    public void SetBet()
    {
        SlotMachineController targetController = SlotMachineController.Instance != null
            ? SlotMachineController.Instance
            : slotMachine;

        if (targetController == null)
        {
            Debug.LogWarning("[BetButton] SlotMachineController reference is missing.", this);
            return;
        }

        if (!targetController.SetBet(betAmount))
        {
            return;
        }

        if (spinOnClick)
        {
            targetController.TriggerSpinWithLever();
        }
    }

    private void HandleStateChanged(int _) => RefreshInteractable();

    private void RefreshInteractable()
    {
        SlotMachineController targetController = SlotMachineController.Instance != null
            ? SlotMachineController.Instance
            : slotMachine;

        if (uiButton == null || targetController == null)
        {
            return;
        }

        bool hasFreeSpin = targetController.FreeSpinsRemaining > 0;
        bool canAfford = CurrencyManager.Instance == null || CurrencyManager.Instance.CanAfford(betAmount);
        uiButton.interactable = !targetController.IsSpinning && !targetController.IsPopupOpen && (hasFreeSpin || canAfford);
    }
}