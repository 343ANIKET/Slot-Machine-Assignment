using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Represents a single slot symbol with its sprite, unique ID, RNG weight,
/// payout multiplier, and optional Jackpot / Free Spin flags.
/// </summary>
[Serializable]
public class SlotItem
{
    public string displayName = "Symbol";
    public Sprite icon;
    public int id;

    [Tooltip("Higher weight = appears more often on each reel. Lower weight = rarer.")]
    [Min(1)]
    public int weight = 25;

    [Tooltip("Multiplier applied to the player's bet when all 3 payline slots match this symbol.")]
    [Min(1)]
    public int payoutMultiplier = 3;

    [Tooltip("Check for the top-tier Jackpot symbol (e.g., Triple 7).")]
    public bool isJackpotSymbol = false;

    [Tooltip("Optional bonus feature: matching this symbol awards +1 Free Spin.")]
    public bool awardsFreeSpin = false;
}

/// <summary>
/// Holds a reel's ordered list of SlotItems and supports circular rotation.
/// </summary>
[Serializable]
public class SlotColumn
{
    public List<SlotItem> slotItems = new List<SlotItem>();

    public List<SlotItem> OffsetSlots(int by)
    {
        if (slotItems == null || slotItems.Count == 0)
        {
            return slotItems;
        }

        int length = slotItems.Count;
        by = ((by % length) + length) % length;

        List<SlotItem> offsetList = new List<SlotItem>(length);
        for (int i = 0; i < length; i++)
        {
            offsetList.Add(null);
        }

        for (int i = 0; i < length; i++)
        {
            offsetList[(i + by) % length] = slotItems[i];
        }

        slotItems = offsetList;
        return slotItems;
    }
}

/// <summary>
/// Singleton storing the master sample column data cloned by each reel at startup.
/// </summary>
public class SlotMachineData : MonoBehaviour
{
    public static SlotMachineData Instance { get; private set; }

    [Header("Master Reel Symbol Pool")]
    public SlotColumn sampleColumnData = new SlotColumn();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}