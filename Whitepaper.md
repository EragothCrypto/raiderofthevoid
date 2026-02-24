# Raider of the Void — Technical Whitepaper

**Version 1.0**  
**Genre:** Top-Down Space Shooter / Survival Arcade  
**Engine:** Unity (Universal Render Pipeline)  
**Platform:** PC, Console, Web (via Unity)

---

## Executive Summary

**Raider of the Void** is a top-down space shooter where the player pilots a ship through procedurally generated arenas, combating waves of AI-controlled enemies. The game combines arcade-style combat with a ship progression system, NFT-gated content, and tactical reconnaissance mechanics. This whitepaper details all game features, systems, and technical architecture.

---

## Table of Contents

1. [Game Highlights](#1-game-highlights)
2. [Technical Architecture](#2-technical-architecture)
3. [Core Gameplay Systems](#3-core-gameplay-systems)
4. [Combat & Physics](#4-combat--physics)
5. [Progression & Unlock Systems](#5-progression--unlock-systems)
6. [NFT Integration](#6-nft-integration)
7. [UI & Menus](#7-ui--menus)
8. [Persistent Data & Scoring](#8-persistent-data--scoring)
9. [Input & Controls](#9-input--controls)
10. [Visual & Audio Feedback](#10-visual--audio-feedback)

---

## 1. Game Highlights

| Feature | Description |
|---------|-------------|
| **Top-Down Space Combat** | Pilot your ship in a flat XZ arena with Y-up; aim independently via mouse or right stick |
| **Wave-Based Enemy Spawning** | Progressive difficulty: each wave adds more enemies and faster spawn rates |
| **Multi-Ship Progression** | Unlock ships via high score or NFT ownership; each ship has distinct stats |
| **Sonar Reconnaissance** | Automated tactical ping reveals hidden enemies and places blips on the minimap |
| **Combo Scoring** | Rapid successive kills grant double points within a time window |
| **Dash & Shoot** | Responsive movement with aim-direction dash and dual-stick/mouse aiming |
| **Procedural Arenas** | Grid-based obstacle generation with safety zone around player spawn |
| **NFT-Gated Ships** | Solana-based ownership verification for exclusive vessels (e.g., PSG1 Corvette) |
| **Leaderboard & Persistence** | Top 5 scores saved locally; total score accumulates across sessions |
| **Hit Stop & Screen Shake** | Cinematic feedback on enemy death and player damage |

---

## 2. Technical Architecture

### 2.1 Engine & Rendering

- **Engine:** Unity 2022+ (or compatible)
- **Render Pipeline:** Universal Render Pipeline (URP)
- **Coordinate System:** XZ horizontal plane, Y = up; camera looks down the Y-axis
- **Physics:** Rigidbody-based, continuous collision detection, kinematic bullets
- **Rendering:** Sprite-based ships and bullets; sprites rotated 90° X to lie flat for top-down visibility

### 2.2 Project Structure

```
Assets/
├── Scripts/           # Core game logic
├── Prefabs/          # Ships, bullets, enemies, effects
├── ScriptableObjects/# Ship data, NFT config
├── Scenes/           # MainMenu, SampleScene (game), SettingsMenu
├── PSG1_Input*       # Unity Input System actions
└── ...
```

### 2.3 Key Dependencies

- **Unity Input System:** Rebindable controls, gamepad + keyboard/mouse
- **TextMeshPro:** UI text rendering
- **Solana Unity SDK:** Wallet connection and token ownership checks for NFT gating

---

## 3. Core Gameplay Systems

### 3.1 Player Ship (PSG1_PlayerController)

The player controls a ship with:

- **Movement:** 8-directional on XZ plane via stick or WASD; position wrapped at world bounds (±50 units)
- **Aim:** Independent of movement; mouse (raycast to floor) or right stick; deadzone applied
- **Shoot:** Instantiate bullet prefab toward aim direction; fire cooldown per ship
- **Dash:** Velocity-change impulse in aim direction; trail renderer; cooldown separate from shoot

Ship stats (from `ShipData` ScriptableObject) are applied at runtime: move speed, dash force/duration/cooldown, fire cooldown, bullet damage, rotation speed, bank amount, max health.

### 3.2 Level Generation (LevelGenerator)

- **Grid:** Configurable `gridSize` (e.g., 50×50) and `cellSize` (e.g., 1 unit)
- **Obstacles:** Asteroid (or other) prefabs placed at random grid cells with `obstacleDensity` (0–1)
- **Safety Zone:** No obstacles within `safetyRadius` of player start
- **Sprite Setup:** Obstacles rotated 90° X for top-down; sorting order set for correct draw order
- **Collision:** Obstacles made kinematic; colliders aligned so bullets and player collide correctly

### 3.3 Enemy AI (PSG1_EnemyAI)

Enemies use a state machine: **Idle → Aggro → Shoot** (or **Attack**).

| State | Behavior |
|-------|----------|
| **Idle** | Wander between random points within `wanderRadius`; low speed |
| **Aggro** | Player within `detectionRange`; chase at `huntSpeed`; stop at `stopDistanceFromPlayer` |
| **Shoot** | Player within `shootRange`; fire telegraph (sprite flash + light pulse); spawn bullet toward player |
| **Attack** | Player within `attackRange`; melee strike (animator trigger) if no bullet prefab |

- **Rotation:** Sprite rotates to face movement/shoot direction
- **Bobbing:** Vertical sine-wave bob while moving
- **Reveal:** Sonar ping calls `Reveal()` to temporarily show hidden sprites
- **Death:** Spawn death effect prefab (particle or sprite-sheet), add kill score, hit stop, destroy

### 3.4 Enemy Spawner (EnemySpawner)

- **Waves:** Base enemies per wave + increment per wave; capped at `maxEnemiesPerWave`
- **Spawn Rate:** Decreases each wave (faster spawns) down to a minimum
- **Spawn Points:** Only spawns at points ≥ `minDistanceFromPlayerToSpawn` from player
- **Wave Advance:** When all enemies dead, or after `waveTimeoutSeconds`, next wave begins
- **UI:** Wave number and enemy count displayed

---

## 4. Combat & Physics

### 4.1 Bullets (PSG1_Bullet)

- **Movement:** Kinematic rigidbody; `MovePosition` along `transform.forward` each frame
- **Collision:** SweepTest + OverlapSphere for tunneling prevention
- **Player Bullets:** Hit Enemy; call `TakeDamage(damage, forward)` for knockback
- **Enemy Bullets:** Set `SetEnemyBullet(true)`; tint red; hit Player via `IPlayerHealth.TakeDamage`
- **Obstacles:** Both bullet types destroy on Obstacle tag; optional impact effect
- **Lifetime:** Destroy after `maxLifetime` seconds
- **Visibility:** Sprite rotated 90° X for top-down; configurable `sortingOrder`

### 4.2 Damage & Health

- **Player:** `PlayerHealth` implements `IPlayerHealth`; `TakeDamage` triggers camera shake and game over when health ≤ 0
- **Enemy:** `PSG1_EnemyAI` implements `IEnemyHealth`; knockback via `AddForce`; flash routine; death effects
- **Ship Stats:** `maxHealth` from `ShipData` applied by `PlayerShipLoader`

### 4.3 Hit Stop

- **Trigger:** Called when enemy dies
- **Effect:** Time scale drops to ~0.05 for a short duration, then lerps back to 1
- **Purpose:** Subtle “crunchy” feedback for kills

---

## 5. Progression & Unlock Systems

### 5.1 Ship Data (ShipData ScriptableObject)

Each ship defines:

- **Identity:** `shipId`, `displayName`, `shipSprite`
- **Unlock:** `ShipUnlockType` = Score or NFT; `unlockCost` (points) or `requiresPlayer1Or2NFT`
- **Combat:** `bulletPrefab`, `fireCooldown`, `bulletDamage`
- **Movement:** `moveSpeed`, `dashForce`, `dashDuration`, `dashCooldown`, `rotationSpeed`, `bankAmount`
- **Survival:** `maxHealth`
- **Visuals:** `trailPrefab`, `pulseAmplitude`, `pulseFrequency`

### 5.2 Ship Selection (ShipSelectionManager)

- **Storage:** Selected ship index and ID stored in PlayerPrefs
- **Unlock Check:** Score-based via high score; NFT-based via `PSG1NFTService.CachedHasAccess`
- **Resolution:** `GetSelectedShipData(allShips, defaultShip)` returns valid unlocked ship or fallback

### 5.3 Player Ship Loader (PlayerShipLoader)

On `Start`:

1. Resolve selected ship from `ShipSelectionManager`
2. Apply stats to `PSG1_PlayerController` and `PlayerHealth`
3. Apply ship sprite to child `SpriteRenderer`

---

## 6. NFT Integration

### 6.1 Overview

Certain ships (e.g., PSG1 Corvette) are gated by owning a Solana NFT (Player 1 or Player 2 mint).

### 6.2 PSG1NFTService

- **Method:** `GetTokenAccounts` filtered by mint; check balance ≥ 1
- **Config:** `PSG1NFTConfig` ScriptableObject with `player1MintAddress`, `player2MintAddress`, `rpcTimeoutSeconds`
- **Timeout:** 5s default; on timeout, `CachedHasAccess` = false; UI can show “Retry Check”
- **Events:** `OnNFTCheckComplete` when check finishes
- **Singleton:** `DontDestroyOnLoad` for persistence across scenes

### 6.3 NFTGateBootstrap

- Attached to Main Menu; triggers `CheckOwnershipAsync()` on `Start`
- Ensures NFT status is ready before ship selection UI is used

### 6.4 Ship Selection UI

- Locked NFT ships show “Exclusive for Holder of Player NFT” and padlock
- “Retry Check” button visible when timeout or incomplete check
- Unlocked NFT ships selectable like score-unlocked ships

---

## 7. UI & Menus

### 7.1 Main Menu (MainMenuController)

- **Play:** Load game scene (SampleScene)
- **Settings:** Volume slider (PlayerPrefs), controls text
- **Leaderboard:** Top 5 scores
- **Ships:** Opens ship selection panel
- **Controls:** Action | Key mapping overlay
- **Quit:** Application.Quit (or EditorApplication stop in editor)
- **Display:** Total score, best session, version

### 7.2 Ship Select Panel (ShipSelectPanel)

- Lists all ships with sprite, name, unlock status
- Locked score ships: gray tint, “Locked - X pts”
- Locked NFT ships: gray tint, “Exclusive for Holder of Player NFT”, padlock icon
- Select button disabled when locked; enabled when unlocked
- Back returns to main menu

### 7.3 Game HUD (UI_Manager)

- **Health Bar:** Slider 0–1; smooth lerp to current health
- **Low-Health Flicker:** Bar fill flickers red when below threshold (e.g., 20%)
- **Score:** Displayed by GameManager via TMP_Text

### 7.4 Game Over (GameOverOverlay)

- Panel with “GAME OVER”, score, kills
- Time scale transition from 1 to 0.2 for dramatic effect
- Main Menu button: reset time scale, load MainMenu scene

### 7.5 Tactical Minimap (TacticalMinimap)

- Panel (top-right or configurable)
- Player marker (center, blue)
- Red blips for revealed enemies; blips fade out over 1.5s
- World position mapped to panel via `worldRadius`

---

## 8. Persistent Data & Scoring

### 8.1 GameManager

- **Score:** Session score; adds on kill with combo (double points if within `comboWindowSeconds`)
- **High Score:** Persisted in PlayerPrefs; updated when session score exceeds it
- **Total Score:** Cumulative across sessions; incremented on game over
- **Leaderboard:** Top 5 scores in PlayerPrefs; updated on game over
- **Kills:** Session kill count; passed to game over overlay

### 8.2 ScorePersistenceHelper

- `DontDestroyOnLoad`; flushes PlayerPrefs on `OnApplicationPause` and `OnApplicationQuit`
- Ensures scores survive reboots and force-quits

---

## 9. Input & Controls

### 9.1 PSG1_Input (Unity Input System)

| Action | Type | Bindings |
|--------|------|----------|
| Move | Value (Vector2) | Left stick, WASD |
| Aim | Value (Vector2) | Right stick, Mouse |
| Dash | Button | A / X / Space, Left Trigger |
| Shoot | Button | Right Trigger, Left Mouse |
| Sonar | Button | (if bound) |

### 9.2 Aim Behavior

- **Mouse:** Ray from camera through cursor; intersect with Y-plane at player height; direction = hit − player
- **Stick:** Raw aim direction with deadzone (0.15)
- **Fallback:** Last move direction when no aim input

---

## 10. Visual & Audio Feedback

### 10.1 Camera (CameraFollow)

- Follows player with lerp smoothing
- **Shake:** Called on player damage; random XY offset over duration

### 10.2 Player Visuals

- **Sprite Rotation:** Yaw from aim; bank (lean) from turn rate
- **Light Pulse:** Point light intensity ping-pongs for “heartbeat” effect
- **Trail:** Enabled during dash

### 10.3 Enemy Visuals

- **Rotation:** Sprite faces movement/shoot direction
- **Bobbing:** Sine-wave vertical offset while moving
- **Telegraph:** Sprite color and light pulse before firing
- **Reveal:** Sprite enabled and full color for 1.5s after sonar
- **Death:** GlitchExplosion (particle) or GlitchExplosionSprite (sprite-sheet animation)

### 10.4 Sonar System (SonarSystem)

- **Ping:** Expanding sphere trigger; automated every `cooldownDuration` (e.g., 3s)
- **Radar Wave:** Optional child sprite expands and fades with ping
- **Reveal:** Enemies in radius call `Reveal()`; TacticalMinimap gets blips
- **SonarPingTrigger:** Component on ping child; `OnTriggerEnter` for Enemy tag

### 10.5 Sprite Sheet Animation (SpriteSheetAnimation)

- Plays array of sprites at configurable FPS
- One-shot (no loop) for death effects
- Flat 90° X rotation for top-down
- Destroys when animation completes

### 10.6 Destroy After Seconds

- Simple utility to destroy effect GameObjects after a delay
- Safeguard: never destroys if in Player hierarchy

---

## Feature Summary Table

| Category | Feature | Implementation |
|----------|---------|----------------|
| **Movement** | 8-directional, aim-independent | PSG1_PlayerController |
| **Movement** | Dash in aim direction | AddForce, TrailRenderer |
| **Combat** | Player bullets | PSG1_Bullet, ShipData.bulletPrefab |
| **Combat** | Enemy ranged (telegraph) | PSG1_EnemyAI State.Shoot |
| **Combat** | Enemy melee | PSG1_EnemyAI State.Attack |
| **Combat** | Knockback on hit | TakeDamage(damage, direction) |
| **Progression** | Score-unlock ships | ShipSelectionManager, high score |
| **Progression** | NFT-unlock ships | PSG1NFTService, Solana SDK |
| **Level** | Procedural obstacles | LevelGenerator |
| **Level** | Wave spawning | EnemySpawner |
| **Tactical** | Sonar ping | SonarSystem |
| **Tactical** | Minimap blips | TacticalMinimap |
| **UI** | Main menu, settings, leaderboard | MainMenuController |
| **UI** | Ship selection | ShipSelectPanel |
| **UI** | Health, score | UI_Manager, GameManager |
| **Feedback** | Hit stop | HitStop |
| **Feedback** | Screen shake | CameraFollow.Shake |
| **Feedback** | Death effects | GlitchExplosion, SpriteSheetAnimation |
| **Persistence** | Scores, settings | PlayerPrefs, ScorePersistenceHelper |

---

## Appendix: ScriptableObjects & Prefabs

### Ship Data Assets

- `DefaultShip` — Default Scout (0 pts)
- `B01-Corvette` — Score unlock
- `X01-KingRaider` — Score unlock
- `PSG1-Corvette` — NFT unlock (Player 1 or 2)

### Key Prefabs

- **Enemy** — Spaceship AI with shoot/attack
- **Bullet** / **LongBlueBullet** / **ShortRedBullet** — Projectiles
- **Asteroid** — Obstacle
- **GlitchExplosion** — Particle death effect
- **GlitchExplosionSprite** — Sprite-sheet death effect

---

*This whitepaper reflects the current implementation of Raider of the Void. Features and systems may evolve with future updates.*
