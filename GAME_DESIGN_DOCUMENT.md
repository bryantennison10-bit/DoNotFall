# 🎮 Do Not Fall .io — Game Design & Technical Architecture Document

> **Project Type:** Casual .io 3D Survival Arcade (Mobile-first Android / iOS & PC)  
> **Core Concept:** 20 competitors (1 Human Player + 19 AI Bots) spawn on a multi-floor hexagonal tile arena. Every tile stepped on shakes, flashes warning colors, and drops into the abyss. Last player standing wins!

---

## 📑 Table of Contents
1. [Game Overview & Loop](#1-game-overview--loop)
2. [Player Flow & Match Lifecycle](#2-player-flow--match-lifecycle)
3. [Hex Arena System](#3-hex-arena-system)
4. [Tile State Machine](#4-tile-state-machine)
5. [Player Controller & Auto-Jump](#5-player-controller--auto-jump)
6. [Bot AI System](#6-bot-ai-system)
7. [Match Rules & Win/Lose Detection](#7-match-rules--winlose-detection)
8. [Economy, Skins & Save System](#8-economy-skins--save-system)
9. [UI & HUD Architecture](#9-ui--hud-architecture)
10. [Audio, FX & Polish](#10-audio-fx--polish)
11. [Recommended Tuning Values](#11-recommended-tuning-values)
12. [Technical Code Architecture](#12-technical-code-architecture)

---

## 1. Game Overview & Loop

* **Genre:** Hypercasual / Arcade .io Survival Battle Royale.
* **Camera:** 3rd-person isometric camera (`CameraFollow.cs`) tracking player/spectated bot.
* **Match Size:** 20 Players (1 Human + 19 AI Bots).
* **Game Loop:**
  1. Players spawn on Top Floor tiles during Countdown (`3.. 2.. 1.. GO!`).
  2. Movement unlocks on `GO!`. Stepping on tiles starts their collapse timer.
  3. Falling through holes drops players to Floor 2, then Floor 3.
  4. Falling below lowest floor triggers **Elimination** (Splash + Ragdoll / Destroy).
  5. Last survivor triggers **VICTORY!**

---

## 2. Player Flow & Match Lifecycle

```
[Main Menu / Skin Select]
          │
          ▼ (Tap to Start)
[Countdown State (3-2-1)] ───> Movement locked, tiles safe
          │
          ▼ ("GO!")
[Playing State] ─────────────> Run, Auto-Hop Gaps, Bump Rivals, Tiles Collapse
          │
          ├── [Falling] ─────> Floor 1 ──> Floor 2 ──> Floor 3
          │
          ▼ [KillZone / Abyss Trigger]
[Elimination Check]
   ├── Human Died ───────────> Defeat Screen (#Rank), Spectate Bot
   └── 1 Player Left ────────> Victory Screen (#1 Winner), Coin Reward
          │
          ▼
[Next Level / Play Again]
```

---

## 3. Hex Arena System

* **Generator:** `ArenaGenerator.cs` builds pointy-topped hexagonal grids in concentric rings (Radius 0 to 4 = 1 to 61 tiles per floor).
* **Multi-Layer Stacking:** 3 vertical floors separated by `floorHeightSpacing = 7.5f`.
* **Tile Palette Themes:**
  * Floor 1: Lush Grass Green
  * Floor 2: Golden Sand Yellow
  * Floor 3: Slate Stone / Earth Dirt
* **Abyss KillZone:** A large trigger box + water visual at the base (`KillZone.cs`) with an automatic $Y < -35$ threshold fallback.

---

## 4. Tile State Machine

Each hexagon tile transitions through 4 deterministic phases (`Tile.cs`):

```
┌──────────┐   Step / Contact    ┌─────────────┐
│ 1. IDLE  │ ──────────────────> │2. TRIGGERED │
└──────────┘  (Active Game Only) └─────────────┘
                                        │
                                        ▼ (fallDelay: 0.65s - 1.0s)
┌──────────────┐  Disable Cols   ┌─────────────┐
│  4. FALLING  │ <────────────── │ 3. WARNING  │
│ (Destroy 2s) │   Enable Grav   │(Shake+Flash)│
└──────────────┘                 └─────────────┘
```

* **Idle:** `isKinematic = true`, `isTriggered = false`.
* **Triggered:** Detected via `OnCollisionEnter` or `OnCollisionStay` (only when `GameManager.IsGameActive == true`).
* **Warning:** Horizontal vibration (`Mathf.Sin` shake) + smooth color interpolation to Red warning tint. Zero runtime material allocations (cached materials).
* **Falling:** Colliders disabled immediately to prevent physics snagging; $Y$-impulse kick ($-12\,\text{m/s}$) + gravity; destroyed after 2.5s.

---

## 5. Player Controller & Auto-Jump

* **Movement:** Rigidbody velocity control with zero-friction capsule collider (prevents getting snagged on hex tile seams).
* **Input Support:**
  * **PC:** WASD / Arrow Keys + Spacebar.
  * **Mobile:** On-screen Virtual Dynamic Joystick (`VirtualJoystick.cs`).
* **Intelligent Auto-Jump:**
  * Uses forward `SphereCast` sensors (lookahead $\approx 1.4\,\text{m}$).
  * Automatically hops when encountering a collapsing tile ahead or a 1-tile gap with a safe landing tile across.
  * Does NOT jump unnecessarily on intact, safe tiles.
* **Player Push Mechanic (`PlayerPush.cs`):**
  * Bumps adjacent rivals with a balanced horizontal impulse when colliding.

---

## 6. Bot AI System

* **Architecture:** Decentralized Reactive Sensor-Based AI (`BotController.cs`).
* **Sensor Logic:**
  * Probes $1.7\,\text{m}$ ahead using `Physics.SphereCast`.
  * If the path is blocked by a hole or triggered tile, searches alternative candidate angles ($+45^\circ, -45^\circ, +90^\circ, -90^\circ, 135^\circ, 180^\circ$).
  * If gap detected with safe landing across $\rightarrow$ triggers jump.
* **Anti-Stuck Fail-safe:**
  * Checks position delta every $0.5\,\text{s}$. If pinned against an edge/rival, executes an emergency 90°–180° pivot and hop.
* **Human-like Dynamics:**
  * Randomized decision interval ($0.15\,\text{s} - 0.22\,\text{s}$).
  * Organic curve wandering.
  * Bot speeds tuned to 85%–95% of human player speed for fair, engaging balance.

---

## 7. Match Rules & Win/Lose Detection

* **GameManager:** Singleton controller managing match state machine:
  * `PreMatch` $\rightarrow$ `Countdown` $\rightarrow$ `Playing` $\rightarrow$ `GameOver`.
* **Elimination Tracking:**
  * Alive counter updated live (`ALIVE: X / 20`).
  * If Player is eliminated: Sets rank = current remaining count, switches camera to spectate bot, displays Defeat panel.
  * If Bot is eliminated: Bot GameObject cleanly destroyed, alive counter decremented.
  * If 1 contestant remains (Player): Displays Victory panel (`WINNER! #1 of 20`).

---

## 8. Economy, Skins & Save System

* **Economy:**
  * 1st Place: +100 Coins.
  * Top 5: +50 Coins.
  * Participation: +10 Coins.
* **Pickups:** Optional collectible coins floating over risky single tiles.
* **Save Data (PlayerPrefs):**
  * `Coins`: Total earned gold.
  * `CurrentLevel`: Level progression index (1, 2, 3...).
  * `SelectedSkin`: Equipped character skin ID.
  * `UnlockedSkins`: Bitmask or string list of purchased skins.

---

## 9. UI & HUD Architecture

* **HUD Elements:**
  * **Alive Counter Banner:** Centered top banner (`ALIVE: 20 / 20`).
  * **Floor Badge:** Dynamic floor tracker (`FLOOR 1 / 3` with matching color tint).
  * **Countdown Display:** 3-2-1-GO animated text with drop shadow outline.
  * **Mobile Joystick:** Floating bottom-left virtual thumbstick.
* **Game Over Modal:**
  * Gold `VICTORY!` or Red `ELIMINATED`.
  * Placement display (`You placed #X of 20`).
  * `PLAY AGAIN` / `NEXT LEVEL` button.

---

## 10. Audio, FX & Polish

* **Sound Effects (`AudioManager.cs`):**
  * Procedural synthesized audio fallbacks (works 100% out-of-the-box even without external audio files).
  * `Countdown` (high/low beeps).
  * `Jump` (arcade boing).
  * `Tile Warning` (rumble/click).
  * `Tile Drop` (whoosh).
  * `Water Splash` (elimination plunge).
  * `Victory / Defeat` fanfare.
* **Visual Effects:**
  * Tile warning color flash and horizontal vibration.
  * Water trigger plane at the bottom with translucent blue material.

---

## 11. Recommended Tuning Values

| Parameter | Recommended Value | Script Location |
|---|---|---|
| **Total Competitors** | 20 (1 Player + 19 Bots) | `BotSpawner.cs` (`botCount = 19`) |
| **Tile Fall Delay** | 0.65s – 1.0s (scales down by level) | `Tile.cs` (`fallDelay`) |
| **Player Move Speed** | 6.0 – 6.5 m/s | `PlayerMovement.cs` (`moveSpeed`) |
| **Bot Move Speed** | 5.2 – 5.8 m/s (85–90% of Player) | `BotController.cs` (`moveSpeed`) |
| **Jump Force** | 4.8 m/s | `PlayerMovement.cs` / `BotController.cs` |
| **Push Force** | 5.5 m/s | `PlayerPush.cs` (`pushForce`) |
| **Floor Height Spacing** | 7.5 m | `ArenaGenerator.cs` (`floorHeightSpacing`) |
| **Abyss Elimination Y** | $Y < -35.0$ | Fallback in `PlayerMovement` / `BotController` |

---

## 12. Technical Code Architecture

```
Assets/Scripts/
├── ArenaGenerator.cs       # Hex grid multi-floor procedural builder
├── Tile.cs                 # 4-stage shake, flash, fall & collider lifecycle
├── PlayerMovement.cs       # Physics glide, WASD + Mobile joystick, auto-jump
├── BotController.cs        # SphereCast AI, obstacle evasion, anti-stuck
├── BotSpawner.cs           # Auto-spawning & palette styling of 19 bots
├── PlayerPush.cs           # Balanced impulse collision mechanic
├── GameManager.cs          # State machine, countdown, elimination, win/loss
├── KillZone.cs             # Trigger plane for bottom elimination
├── CameraFollow.cs         # Smooth 3rd-person isometric camera tracking
├── UIManager.cs            # HUD, alive banner, floor badge, modals
├── VirtualJoystick.cs      # Mobile touch joystick
└── AudioManager.cs         # FX and synthesized procedural sounds
```
