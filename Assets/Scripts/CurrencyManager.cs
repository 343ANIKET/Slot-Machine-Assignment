using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Singleton managing the player's Gold/Coin balance and updating the HUD.
/// </summary>
public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    [Header("Currency")]
    [SerializeField] private int startingCoins = 50;
    public int currentCoins { get; private set; }

    [Header("UI")]
    public TextMeshProUGUI coinText;
    [SerializeField] private string coinPrefix = "";

    [Header("Events")]
    public UnityEvent<int> onCoinsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        currentCoins = Mathf.Max(0, startingCoins);
        UpdateUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool CanAfford(int amount)
    {
        return amount >= 0 && currentCoins >= amount;
    }

    public bool Spend(int amount)
    {
        if (amount < 0 || !CanAfford(amount))
        {
            return false;
        }

        currentCoins = Mathf.Max(0, currentCoins - amount);
        UpdateUI();
        onCoinsChanged?.Invoke(currentCoins);
        return true;
    }

    public void Add(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        currentCoins += amount;
        UpdateUI();
        onCoinsChanged?.Invoke(currentCoins);
    }

    private void UpdateUI()
    {
        if (coinText != null)
        {
            coinText.text = string.IsNullOrEmpty(coinPrefix)
                ? currentCoins.ToString()
                : coinPrefix + currentCoins;
        }
    }
}