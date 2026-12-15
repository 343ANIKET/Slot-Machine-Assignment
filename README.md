# 🎰 3-Reel Jackpot Slot Machine (Unity)

[[https://img.shields.io/badge/Play%20Live-WebGL%20Build-brightgreen?style=for-the-badge]](https://343aniket.github.io/Slot-Machine-Assignment/)

👉 **Play the Game Live:** [https://343aniket.github.io/Slot-Machine-Assignment/](https://343aniket.github.io/Slot-Machine-Assignment/)

A 3-reel Canvas UI slot machine game built in Unity with pure Coroutines, cryptographic weighted RNG, an animated pull lever, custom coin-rain jackpot particles, and sound effects.

---

## ✨ Features

- 🎞️ **Smooth 3-Reel Spin Animation:** Staggered reel stops with cubic ease-out deceleration, layout-safe landing bounce, and payline win punch.
- 🔐 **Cryptographic Weighted RNG:** Uses `System.Security.Cryptography.RandomNumberGenerator` with rejection sampling for unbiased symbol selection, plus Inspector-configurable guards against back-to-back jackpots and win streaks.
- 💰 **Bet & Currency System:** Supports multiple bet tiers (`50G`, `60G`, `100G`), automatic lever pull on bet selection, live coin balance updates, and optional Free Spin rewards.
- 🕹️ **Animated Lever:** Triggers a Unity `Animator` (`IsClicked`) with a Coroutine fallback bounce and dedicated lever-pull audio.
- 🪟 **Modal Result Popup:** Displays spin outcomes (`Jackpot!!!`, `You won!!!`, `Try Again!`) and locks out background controls while open. When the player runs out of coins, it displays `"no more money"` and disables **Bet Again**, leaving **Exit** active.
- 🪙 **Jackpot VFX & SFX:** Spawns a falling-coins `ParticleSystem` from the top of the screen alongside lever-pull, spin-start, reel-stop, and jackpot audio clips.

---

## 🏆 Win & Jackpot Conditions

- **Win Condition:** All **3 center payline symbols** match (`id1 == id2 == id3`), awarding `bet × payoutMultiplier`.
- **Jackpot Condition (`7 - 7 - 7`):** Landing 3 matching symbols flagged with `isJackpotSymbol` triggers the jackpot celebration, plays `jackpotClip`, fires `onJackpot`, and spawns the falling-coin particle effect.

---

## 🧠 Key Challenges & Solutions

- **Independent Reel Data:** Deep-copied `SlotColumn` items per `SlotColumnRenderer` and randomized starting offsets so each reel spins and lands independently without mutating shared data.
- **Zero-Dependency Animation:** Replaced DOTween with pure Unity Coroutines (`SpinSingleColumnRoutine`, scale-based landing bounce, and payline win punch) to avoid external package/assembly conflicts.
- **WebGL Scaling & Particle Visibility:** Switched the Canvas to `Screen Space - Camera` with `Scale With Screen Size (Expand)` so coin particles render cleanly in front of the UI and no HUD elements clip on different browser viewports.

---

## 🧩 Architecture & Scripts (`Assets/Scripts/`)

| Script | Responsibility |
| :--- | :--- |
| `SlotMachineController.cs` | Central singleton managing reel cloning, weighted RNG, Coroutine spin animation, win/jackpot evaluation, VFX/SFX, and the modal Result Popup. |
| `SlotMachineData.cs` | Defines `SlotItem` (symbol sprite, weight, payout multiplier, jackpot/free-spin flags) and `SlotColumn` circular list rotation. |
| `LeverController.cs` | Controls the UI lever button, triggers the `Animator` / Coroutine pull animation, plays the lever SFX, and prevents spam-clicking during spins. |
| `BetButton.cs` | Wires bet buttons (`50G`, `60G`, `100G`), validates affordability against `CurrencyManager`, and triggers a spin via the lever. |
| `CurrencyManager.cs` | Singleton tracking player coin balance (`Spend`, `Add`, `CanAfford`) and broadcasting `onCoinsChanged` updates to the UI. |

---

## 📁 Project Folder Structure

```text
├── Assets/
│   ├── Animations/     # Lever Animator Controller & animation clips
│   ├── Prefabs/        # JackpotCoinRain particle prefab & UI prefabs
│   ├── Scenes/         # Main slot machine scene
│   ├── Scripts/        # OOP C# gameplay scripts
│   ├── Sounds/         # Lever, spin, reel-stop, and jackpot SFX
│   └── UI/             # Slot symbols, panels, buttons, and coin sprites
├── Build/
│   └── WebGL/          # WebGL playable build (index.html, Build/, TemplateData/)
├── Packages/
├── ProjectSettings/
├── index.html          # Root redirect to /Build/WebGL/ for GitHub Pages
└── README.md
