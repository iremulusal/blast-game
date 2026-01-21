# Blast Game

A performance-optimized Collapse/Blast puzzle game built with Unity 2D.

![Unity](https://img.shields.io/badge/Unity-2021.3%2B-black?logo=unity)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)

## About

Players tap groups of same-colored blocks to remove them from the board. Larger groups create powerful power-ups with spectacular combo effects!

## Features

- **Configurable Board** — 2-10 rows/columns, 1-6 colors
- **Power-Up System** — Rockets, Bombs, and Disco Balls
- **6 Combo Types** — Combine power-ups for massive effects
- **Smart Shuffle** — Guaranteed solvable boards (no blind retries)
- **Zero-Allocation Gameplay** — Optimized for mobile performance

## Power-Ups

| Power-Up | Trigger | Effect |
|----------|---------|--------|
| Rocket | 5-6 blocks | Clears entire row or column |
| Bomb | 7-8 blocks | Clears 3×3 area |
| Disco Ball | 9+ blocks | Clears all blocks of one color |

### Combinations

| Combo | Effect |
|-------|--------|
| Rocket + Rocket | Cross pattern (row + column) |
| Bomb + Bomb | 5×5 explosion |
| Disco + Disco | Clears entire board |
| Rocket + Bomb | 3 rows + 3 columns |
| Disco + Rocket | All same-color → Rockets |
| Disco + Bomb | All same-color → Bombs |

## Setup

1. Clone the repository
2. Open in Unity Hub (2021.3 LTS or newer)
3. Open `Assets/Scenes/SampleScene.unity`
4. Press Play

## Debug Mode

Press **F1** to toggle debug panel:
- Keys **1-4**: Select power-up type
- **Right-click**: Place power-up on board
- Quick test buttons for all combinations

## Project Structure
```
Assets/
├── Scripts/
│   ├── BoardManager.cs      # Game controller
│   ├── Block.cs             # Block entity
│   ├── GroupManager.cs      # BFS group finding
│   ├── PowerUpManager.cs    # Power-up creation
│   ├── PowerUpCombiner.cs   # Combo effects
│   ├── BlockAnimator.cs     # Animations & pooling
│   ├── SpriteManager.cs     # O(1) sprite lookup
│   └── GameConfig.cs        # Settings
├── Sprites/                 # Custom artwork
├── Prefabs/
└── Scenes/
```

## Performance

| Operation | Complexity | Allocations |
|-----------|------------|-------------|
| Grid Access | O(1) | None |
| Sprite Lookup | O(1) | None |
| Group Finding | O(M×N) | None |
| Combo Detection | O(1) | None |

**Key optimizations:**
- **Zero GC Pressure** — All lists and arrays pre-allocated at startup
- **Object Pooling** — Particles reused, no Instantiate/Destroy during gameplay
- **Aggressive Inlining** — Hot-path methods marked with [MethodImpl] attribute
- **Bit Manipulation** — Power-up combos detected via bitwise OR in O(1)
- **Cache-Friendly** — Row-major iteration, encoded grid positions

## Testing

35 unit tests covering:
- Power-up combinations
- Group finding (BFS)
- Threshold boundaries
- Gravity system

Run via Unity Test Runner (~0.03s execution time).

## Assets

All game sprites (blocks, rockets, bombs, disco balls, and color variants) were custom-created by me using Midjourney AI.

---

This was my first Unity project! Feel free to reach out for feedback or questions.

**Contact:** [LinkedIn](https://www.linkedin.com/in/iremulusal/)
