using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Controls the 3-column Canvas UI slot machine using pure Unity Coroutines (no DOTween required),
/// weighted cryptographic RNG, per-symbol payout multipliers, mid-spin bet locking,
/// and optional bonus Free Spins.
/// </summary>
public class SlotMachineController : MonoBehaviour
{
    [Serializable]
    public class SlotColumnRenderer
    {
        [Tooltip("UI Image components ordered from top to bottom. The middle Image is the payline.")]
        public List<Image> slotImages = new List<Image>();

        [Tooltip("Optional parent RectTransform for vertical landing bounce (leave empty to use layout-safe scale bounce).")]
        public RectTransform reelContainer;

        private SlotColumn _slotColumnData;

        public void SetSampleData(SlotColumn sampleData)
        {
            _slotColumnData = new SlotColumn();
            _slotColumnData.slotItems = new List<SlotItem>();

            if (sampleData?.slotItems == null)
            {
                return;
            }

            foreach (SlotItem item in sampleData.slotItems)
            {
                if (item == null) continue;

                _slotColumnData.slotItems.Add(new SlotItem
                {
                    displayName = item.displayName,
                    icon = item.icon,
                    id = item.id,
                    weight = Mathf.Max(1, item.weight),
                    payoutMultiplier = Mathf.Max(1, item.payoutMultiplier),
                    isJackpotSymbol = item.isJackpotSymbol,
                    awardsFreeSpin = item.awardsFreeSpin
                });
            }
        }

        public void ApplyRandomOffset()
        {
            int count = GetItemCount();
            if (count <= 0) return;

            int randomOffset = GetSecureRandomInt(0, count);
            _slotColumnData.OffsetSlots(randomOffset);
        }

        public void StepOffset(int by = 1) => _slotColumnData?.OffsetSlots(by);

        public void UpdateRenderers()
        {
            if (_slotColumnData?.slotItems == null) return;

            int count = _slotColumnData.slotItems.Count;
            if (count == 0) return;

            for (int i = 0; i < slotImages.Count; i++)
            {
                if (slotImages[i] != null)
                {
                    slotImages[i].sprite = _slotColumnData.slotItems[i % count]?.icon;
                }
            }
        }

        public int GetItemCount() => _slotColumnData?.slotItems?.Count ?? 0;

        public SlotItem GetPaylineItem()
        {
            if (_slotColumnData?.slotItems == null || slotImages.Count == 0)
            {
                return null;
            }

            int paylineIndex = slotImages.Count / 2;
            if (paylineIndex < _slotColumnData.slotItems.Count)
            {
                return _slotColumnData.slotItems[paylineIndex];
            }

            return null;
        }

        public int GetPaylineItemId() => GetPaylineItem()?.id ?? -1;

        public Image GetPaylineImage()
        {
            if (slotImages.Count == 0) return null;
            return slotImages[slotImages.Count / 2];
        }

        /// <summary>
        /// Computes how many steps of StepOffset(1) are needed to place targetItemId
        /// onto the center payline slot.
        /// </summary>
        public int GetStepsToItemId(int targetItemId)
        {
            if (_slotColumnData?.slotItems == null || _slotColumnData.slotItems.Count == 0)
            {
                return 0;
            }

            int count = _slotColumnData.slotItems.Count;
            int paylineIndex = slotImages.Count / 2;

            for (int i = 0; i < count; i++)
            {
                if (_slotColumnData.slotItems[i] != null && _slotColumnData.slotItems[i].id == targetItemId)
                {
                    return (paylineIndex - i + count) % count;
                }
            }

            return 0;
        }
    }

    [Header("Reels (Left to Right)")]
    public SlotColumnRenderer slotColumnRenderer1;
    public SlotColumnRenderer slotColumnRenderer2;
    public SlotColumnRenderer slotColumnRenderer3;

    [Header("Spin Animation Settings")]
    public float spinDuration = 1.6f;
    public float columnStopDelay = 0.45f;
    [Min(4)] public int baseSymbolCycles = 18;
    [Min(1)] public int extraCyclesPerColumn = 6;

    [Header("UI Polish")]
    [Tooltip("Vertical bounce distance in Canvas pixels when reelContainer is assigned.")]
    public float landingBouncePixels = 16f;
    public float landingBounceDuration = 0.18f;
    public float winPunchScale = 0.22f;
    public float winPunchDuration = 0.3f;

    [Header("RNG Fairness Guards")]
    [Tooltip("Prevents hitting two jackpots back-to-back on consecutive spins.")]
    [SerializeField] private bool preventBackToBackJackpots = true;

    [Tooltip("Maximum consecutive winning spins allowed before forcing a non-matching reel (0 = disabled).")]
    [Min(0)]
    [SerializeField] private int maxConsecutiveWins = 2;

    [Header("Bet System")]
    public int currentBet = 10;

    [Header("UI & Effects")]
    public TextMeshProUGUI statusText;
    public ParticleSystem jackpotParticlesPrefab;
    public GameObject slotMachineRootPanel;

    [Header("Audio (Optional)")]
    public AudioSource sfxSource;
    public AudioClip spinStartClip;
    public AudioClip reelStopClip;
    public AudioClip winClip;
    public AudioClip jackpotClip;
    public AudioClip loseClip;

    [Header("Events")]
    public UnityEvent<int> onWin;
    public UnityEvent<int> onJackpot;
    public UnityEvent onLose;
    public UnityEvent onExitRequested;

    public bool IsSpinning { get; private set; }
    public int FreeSpinsRemaining { get; private set; }

    private SlotColumnRenderer[] _columns;
    private int _consecutiveWinCount;
    private bool _lastSpinWasJackpot;

    private void Start()
    {
        _columns = new[] { slotColumnRenderer1, slotColumnRenderer2, slotColumnRenderer3 };
        InitialiseSlotRenderers();
        SetStatus("Pull the lever or pick a bet!");
    }

    private void InitialiseSlotRenderers()
    {
        if (SlotMachineData.Instance == null || SlotMachineData.Instance.sampleColumnData == null)
        {
            Debug.LogError("[SlotMachineController] SlotMachineData.Instance is missing in the scene!");
            return;
        }

        foreach (SlotColumnRenderer col in _columns)
        {
            col.SetSampleData(SlotMachineData.Instance.sampleColumnData);
            col.ApplyRandomOffset();
            col.UpdateRenderers();
        }
    }

    /// <summary>
    /// Safely updates currentBet only when the reels are idle.
    /// </summary>
    public bool SetBet(int newBet)
    {
        if (IsSpinning || newBet <= 0)
        {
            return false;
        }

        currentBet = newBet;
        SetStatus($"Bet set to {currentBet}G");
        return true;
    }

    public void Spin(LeverController lever = null)
    {
        if (IsSpinning)
        {
            return;
        }

        if (SlotMachineData.Instance == null || SlotMachineData.Instance.sampleColumnData.slotItems.Count == 0)
        {
            Debug.LogWarning("[SlotMachineController] No SlotItems configured in SlotMachineData.");
            lever?.UnlockLever();
            return;
        }

        bool usingFreeSpin = FreeSpinsRemaining > 0;
        int activeBet = currentBet;

        if (!usingFreeSpin)
        {
            if (CurrencyManager.Instance == null || !CurrencyManager.Instance.Spend(activeBet))
            {
                SetStatus("Not enough coins!");
                PlaySfx(loseClip);
                lever?.UnlockLever();
                return;
            }
            SetStatus($"Spinning ({activeBet}G)...");
        }
        else
        {
            FreeSpinsRemaining--;
            SetStatus($"FREE SPIN! ({FreeSpinsRemaining} left)");
        }

        StartCoroutine(SpinAllColumnsRoutine(activeBet, lever));
    }

    public void ExitSlotMachine()
    {
        if (IsSpinning)
        {
            return;
        }

        onExitRequested?.Invoke();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        if (slotMachineRootPanel != null)
        {
            slotMachineRootPanel.SetActive(false);
        }
        Application.Quit();
#endif
    }

    #region Coroutine Spin Animation

    private IEnumerator SpinAllColumnsRoutine(int activeBet, LeverController lever)
    {
        IsSpinning = true;
        PlaySfx(spinStartClip);

        SlotItem[] targetOutcome = GenerateWeightedOutcome();
        int finishedColumns = 0;

        for (int i = 0; i < _columns.Length; i++)
        {
            int colIndex = i;
            StartCoroutine(SpinSingleColumnRoutine(colIndex, targetOutcome[colIndex].id, () => finishedColumns++));
        }

        while (finishedColumns < _columns.Length)
        {
            yield return null;
        }

        EvaluateWin(activeBet);
        IsSpinning = false;
        lever?.UnlockLever();
    }

    private IEnumerator SpinSingleColumnRoutine(int columnIndex, int targetItemId, Action onFinished)
    {
        SlotColumnRenderer col = _columns[columnIndex];
        int itemCount = col.GetItemCount();
        float duration = spinDuration + (columnIndex * columnStopDelay);

        int minSteps = baseSymbolCycles + (columnIndex * extraCyclesPerColumn);
        int deltaToTarget = col.GetStepsToItemId(targetItemId);
        int remainder = minSteps % itemCount;
        int totalSteps = minSteps + ((deltaToTarget - remainder + itemCount) % itemCount);

        float elapsed = 0f;
        int lastAppliedStep = 0;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Smooth cubic ease-out deceleration (1 - (1 - t)^3).
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            int currentStep = Mathf.FloorToInt(eased * totalSteps);
            if (currentStep > lastAppliedStep)
            {
                int delta = currentStep - lastAppliedStep;
                lastAppliedStep = currentStep;
                col.StepOffset(delta);
                col.UpdateRenderers();
            }

            yield return null;
        }

        // Guarantee exact alignment onto the RNG target ID.
        int remaining = col.GetStepsToItemId(targetItemId);
        if (remaining != 0)
        {
            col.StepOffset(remaining);
            col.UpdateRenderers();
        }

        PlaySfx(reelStopClip);

        if (landingBounceDuration > 0f)
        {
            yield return StartCoroutine(PlayColumnLandingBounceRoutine(col));
        }

        onFinished?.Invoke();
    }

    private IEnumerator PlayColumnLandingBounceRoutine(SlotColumnRenderer col)
    {
        float halfDuration = landingBounceDuration * 0.5f;

        // If a parent reelContainer is assigned, bounce the container without touching child LayoutGroup positions.
        if (col.reelContainer != null && landingBouncePixels > 0f)
        {
            Vector2 startPos = col.reelContainer.anchoredPosition;
            Vector2 downPos = startPos + Vector2.down * landingBouncePixels;
            float t = 0f;

            while (t < halfDuration)
            {
                t += Time.deltaTime;
                col.reelContainer.anchoredPosition = Vector2.Lerp(startPos, downPos, Mathf.Clamp01(t / halfDuration));
                yield return null;
            }

            t = 0f;
            while (t < halfDuration)
            {
                t += Time.deltaTime;
                col.reelContainer.anchoredPosition = Vector2.Lerp(downPos, startPos, Mathf.Clamp01(t / halfDuration));
                yield return null;
            }

            col.reelContainer.anchoredPosition = startPos;
            yield break;
        }

        // Layout-safe fallback: subtle squash-and-stretch scale settle on the symbols (never modifies anchoredPosition).
        Vector3 squashScale = new Vector3(1.06f, 0.92f, 1f);
        float elapsed = 0f;

        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            SetColumnScales(col, Vector3.Lerp(Vector3.one, squashScale, Mathf.Clamp01(elapsed / halfDuration)));
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            SetColumnScales(col, Vector3.Lerp(squashScale, Vector3.one, Mathf.Clamp01(elapsed / halfDuration)));
            yield return null;
        }

        SetColumnScales(col, Vector3.one);
    }

    private static void SetColumnScales(SlotColumnRenderer col, Vector3 scale)
    {
        for (int i = 0; i < col.slotImages.Count; i++)
        {
            if (col.slotImages[i] != null)
            {
                col.slotImages[i].rectTransform.localScale = scale;
            }
        }
    }

    private IEnumerator PlayWinPunchRoutine()
    {
        if (winPunchScale <= 0f || winPunchDuration <= 0f)
        {
            yield break;
        }

        float halfDuration = winPunchDuration * 0.5f;
        Vector3 peakScale = Vector3.one * (1f + winPunchScale);
        float t = 0f;

        while (t < halfDuration)
        {
            t += Time.deltaTime;
            float factor = Mathf.Clamp01(t / halfDuration);
            SetPaylineScales(Vector3.Lerp(Vector3.one, peakScale, factor));
            yield return null;
        }

        t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            float factor = Mathf.Clamp01(t / halfDuration);
            SetPaylineScales(Vector3.Lerp(peakScale, Vector3.one, factor));
            yield return null;
        }

        SetPaylineScales(Vector3.one);
    }

    private void SetPaylineScales(Vector3 scale)
    {
        foreach (SlotColumnRenderer col in _columns)
        {
            Image paylineImg = col.GetPaylineImage();
            if (paylineImg != null)
            {
                paylineImg.rectTransform.localScale = scale;
            }
        }
    }

    #endregion

    #region Weighted Cryptographic RNG

    private SlotItem[] GenerateWeightedOutcome()
    {
        List<SlotItem> pool = SlotMachineData.Instance.sampleColumnData.slotItems;
        SlotItem[] outcome = new SlotItem[_columns.Length];

        for (int i = 0; i < outcome.Length; i++)
        {
            outcome[i] = RollWeightedItem(pool);
        }

        bool isAllMatch = IsAllMatching(outcome);
        if (isAllMatch && pool.Count > 1)
        {
            SlotItem matched = outcome[0];
            bool blockJackpot = preventBackToBackJackpots && _lastSpinWasJackpot && matched.isJackpotSymbol;
            bool blockStreak = maxConsecutiveWins > 0 && _consecutiveWinCount >= maxConsecutiveWins;

            if (blockJackpot || blockStreak)
            {
                int lastIdx = outcome.Length - 1;
                SlotItem rerolled = outcome[lastIdx];
                int safety = 0;

                while (rerolled.id == matched.id && safety < 16)
                {
                    rerolled = RollWeightedItem(pool);
                    safety++;
                }

                if (rerolled.id == matched.id)
                {
                    foreach (SlotItem item in pool)
                    {
                        if (item.id != matched.id)
                        {
                            rerolled = item;
                            break;
                        }
                    }
                }

                outcome[lastIdx] = rerolled;
            }
        }

        return outcome;
    }

    private static SlotItem RollWeightedItem(List<SlotItem> pool)
    {
        int totalWeight = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            totalWeight += Mathf.Max(1, pool[i].weight);
        }

        int roll = GetSecureRandomInt(0, totalWeight);
        int cumulative = 0;

        for (int i = 0; i < pool.Count; i++)
        {
            cumulative += Mathf.Max(1, pool[i].weight);
            if (roll < cumulative)
            {
                return pool[i];
            }
        }

        return pool[pool.Count - 1];
    }

    private static int GetSecureRandomInt(int minInclusive, int maxExclusive)
    {
        if (minInclusive >= maxExclusive)
        {
            return minInclusive;
        }

        uint range = (uint)(maxExclusive - minInclusive);
        uint limit = uint.MaxValue - (uint.MaxValue % range);
        byte[] buffer = new byte[4];

        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
        {
            while (true)
            {
                rng.GetBytes(buffer);
                uint value = BitConverter.ToUInt32(buffer, 0);
                if (value < limit)
                {
                    return (int)(minInclusive + (value % range));
                }
            }
        }
    }

    private static bool IsAllMatching(SlotItem[] outcome)
    {
        if (outcome == null || outcome.Length == 0 || outcome[0] == null)
        {
            return false;
        }

        int firstId = outcome[0].id;
        for (int i = 1; i < outcome.Length; i++)
        {
            if (outcome[i] == null || outcome[i].id != firstId)
            {
                return false;
            }
        }

        return true;
    }

    #endregion

    #region Win Evaluation

    private void EvaluateWin(int activeBet)
    {
        int id1 = slotColumnRenderer1.GetPaylineItemId();
        int id2 = slotColumnRenderer2.GetPaylineItemId();
        int id3 = slotColumnRenderer3.GetPaylineItemId();

        bool isWin = (id1 != -1) && (id1 == id2) && (id2 == id3);

        if (isWin)
        {
            SlotItem winningItem = slotColumnRenderer1.GetPaylineItem();
            int multiplier = winningItem != null ? Mathf.Max(1, winningItem.payoutMultiplier) : 2;
            int reward = activeBet * multiplier;

            CurrencyManager.Instance?.Add(reward);
            _consecutiveWinCount++;
            _lastSpinWasJackpot = winningItem != null && winningItem.isJackpotSymbol;

            if (winningItem != null && winningItem.awardsFreeSpin)
            {
                FreeSpinsRemaining++;
            }

            StartCoroutine(PlayWinPunchRoutine());
            SpawnJackpotParticles();

            if (_lastSpinWasJackpot)
            {
                SetStatus($"JACKPOT! Won {reward}G!");
                PlaySfx(jackpotClip != null ? jackpotClip : winClip);
                onJackpot?.Invoke(reward);
            }
            else
            {
                string freeSpinNote = (winningItem != null && winningItem.awardsFreeSpin) ? " +1 Free Spin!" : string.Empty;
                SetStatus($"WIN! Won {reward}G!{freeSpinNote}");
                PlaySfx(winClip);
            }

            onWin?.Invoke(reward);
        }
        else
        {
            _consecutiveWinCount = 0;
            _lastSpinWasJackpot = false;
            SetStatus("No match. Try again!");
            PlaySfx(loseClip);
            onLose?.Invoke();
        }
    }

    private void SpawnJackpotParticles()
    {
        if (jackpotParticlesPrefab == null) return;

        ParticleSystem ps = Instantiate(jackpotParticlesPrefab, transform.position, Quaternion.identity);
        ps.Play();
        Destroy(ps.gameObject, ps.main.duration + ps.main.startLifetime.constantMax);
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    private void PlaySfx(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    #endregion
}