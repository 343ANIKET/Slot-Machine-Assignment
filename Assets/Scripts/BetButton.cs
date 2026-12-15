using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI button helper for selecting a bet tier (e.g., 10G, 50G, 100G)
/// and optionally triggering a spin immediately.
/// </summary>
public class BetButton : MonoBehaviour
{
    [Header("Bet Settings")]
    public int betAmount = 10;
    public SlotMachineController slotMachine;

    [Tooltip("If true, clicking this button sets the bet AND immediately spins (like classic RPG slot menus).")]
    [SerializeField] private bool spinOnClick = false;

    [Tooltip("Optional Button component to auto-disable when spinning or when coins are insufficient.")]
    [SerializeField] private Button uiButton;

    private void Awake()
    {
        if (uiButton == null)
        {
            uiButton = GetComponent<Button>();
        }
    }

    private void OnEnable()
    {
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.onCoinsChanged.AddListener(HandleStateChanged);
        }
        RefreshInteractable();
    }

    private void OnDisable()
    {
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
        if (slotMachine == null)
        {
            Debug.LogWarning("[BetButton] SlotMachineController reference is missing.", this);
            return;
        }

        if (!slotMachine.SetBet(betAmount))
        {
            return;
        }

        if (spinOnClick)
        {
            slotMachine.Spin();
        }
    }

    private void HandleStateChanged(int _) => RefreshInteractable();

    private void RefreshInteractable()
    {
        if (uiButton == null || slotMachine == null)
        {
            return;
        }

        bool hasFreeSpin = slotMachine.FreeSpinsRemaining > 0;
        bool canAfford = CurrencyManager.Instance == null || CurrencyManager.Instance.CanAfford(betAmount);
        uiButton.interactable = !slotMachine.IsSpinning && (hasFreeSpin || canAfford);
    }
}