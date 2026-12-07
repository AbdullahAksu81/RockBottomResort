# Rock Bottom Resort: Paradise, Below

> *"Enjoy your stay. Indefinitely."* — Mr. Buck Vale

![Unity](https://img.shields.io/badge/Unity-6000.3%20LTS-black?logo=unity)
![Render Pipeline](https://img.shields.io/badge/URP-Forward%2B-blue)
![Multiplayer](https://img.shields.io/badge/Networking-Netcode%20for%20GameObjects%202.x-purple)
![Players](https://img.shields.io/badge/Co--op-4--6%20Players-red)
![Status](https://img.shields.io/badge/Status-Active%20Development-brightgreen)

**Rock Bottom Resort: Paradise, Below** is a 3D first-person **4–6 player co-op horror-comedy survival game** built in Unity 6.

You and your friends win an "all-expenses-paid" tropical island getaway. When you check into the faded 1990s package-holiday resort, management reveals the catch: you're working off your stay in the dark, monster-infested caverns directly beneath the hotel lobby—guided only by the cheerful intercom announcements of resort manager **Mr. Buck Vale**.

<!-- Add a gameplay GIF or 2-3 screenshots here for maximum impact:
![Gameplay Preview](Docs/screenshot_lobby.png)
-->

---

## Core Gameplay Loop

Every in-game day runs in real time (`08:00 – 18:00`) between two sharply contrasting worlds: a brightly lit, slightly unsettling **90s resort lobby** above and claustrophobic, **PS1-inspired horror caverns** below.

- **Descend & Salvage:** Take the hotel elevator into subterranean floors (`-1` through `-5`) to recover fragile **Lost Items** (35+ cataloged collectibles with rarity tiers and physical breakage) and **mechanical floor parts** required to unlock deeper levels. Some heavy parts require coordinated two-player carrying.
- **Survive the Caverns:** Navigate vertical rope shafts, flooding rivers, collapsing catwalks, pitch-black zones, and a roster of distinct mechanic-driven monsters (including Spiders, Stone Sharks, Bellboys, Animators, Fake Guests, Disco Eyes, and more).
- **Beat the 18:00 Cutoff:** When the shift ends, a 45-second elevator departure window begins with a team **"Wait" vote**. Getting left behind costs your haul.
- **Pay Daily Rent:** Cash out salvaged items at the front desk to pay escalating daily rent and unlock your hotel room. Miss rent and management removes your bed—forcing you to sleep on the floor and start the next shift exhausted.
- **Risk It at the Resort Casino:** Spend your earnings across **6 working slot machines** to roll for survival gear, cash, firearms (**Revolver**, **Sawn-off Shotgun**), ammunition, and revival items (**Pill Bottles** for downed teammates, **Medkits** for fatal kills). Friendly fire is enabled.

---

## Technical Highlights

- **Engine & Rendering:** Unity `6000.3 LTS` (`6000.3.26f1`), Universal Render Pipeline (URP Forward+), Linear color space, Unity Input System.
- **Multiplayer Architecture:** Built on **Netcode for GameObjects 2.x** using a **host-authoritative** model for game state (time, economy, rent, AI director, monster AI, hit validation, loot/revives) paired with **owner-authoritative** first-person movement (`ClientNetworkTransform`).
- **Custom Cave Baking (`CaveBaker`):** Hand-designed multi-floor cave layouts baked into world geometry via **SDF + Surface Nets** meshing with runtime server-side **NavMesh** generation for enemy pathfinding across 5 distinct Cave 1 floors.
- **Hidden AI Tension Director:** Host-side pacing system cycling through `Calm → Buildup → Peak → Relief` without exposing stress meters on the HUD, paired with noise emission events and layered procedural cave ambience.
- **Custom World-Space Cave Shader (`CaveRockTriplanar.shader`):** UV-free URP Forward+ triplanar shader featuring stochastic anti-tiling, whiteout normal blending, and height-based transitions between cave walls, floors, and ceilings.
- **Automated Asset & Audio Pipelines (`Tools/`):** Python & Blender automation scripts for modular hotel geometry export (`export_hotel.py`), 3D prop/weapon preprocessing, normal/AO/height map generation (`Tools/Textures/`), procedural muzzle flash FX, and sound asset generation.

---

## Project Structure

```text
RockBottomResort/
├── Assets/
│   ├── Scripts/
│   │   ├── Core/         # Game loop, economy, day cycle, director, save system, FX
│   │   ├── Player/       # First-person controller, hotbar, melee, firearms, health, IK
│   │   ├── World/        # Caves, hotel, elevator, slot machines, collectibles, hazards
│   │   ├── Monsters/     # Mechanic-driven enemy AI behaviors
│   │   ├── UI/           # HUD, menus, lobby, developer debug panel (F1)
│   │   ├── Dev/          # Test utilities and tooling
│   │   └── Editor/       # Scene builders, CaveBaker (SDF/Surface Nets), asset importers
│   ├── Shaders/          # Custom URP shaders (CaveRockTriplanar, MuzzleFx, etc.)
│   ├── Hotel/            # Modular Blender-exported resort layout, models, materials
│   └── Resources/        # Caves, collectibles, audio, weapons, prefabs
├── Docs/                 # Game Design Document (GDD.md), Monsters.md, hotel floor plan
└── Tools/                # Blender export scripts, texture generators, audio scripts
```

---

## Getting Started

### Requirements
- **Unity `6000.3.26f1`** (Unity 6 LTS)

### Running Locally
1. Clone the repository and open the project in Unity `6000.3.26f1`.
2. Build/refresh the bootstrap scene via the Unity top menu:
   `Rock Bottom → Build Prototype 0 Bootstrap`
3. Press **Play** to test solo (single-player runs as local host).
4. **Testing Co-op Locally:** Build a Windows standalone executable (`Builds/StandaloneWindows64`) and launch multiple instances:
   - Instance 1: launch normally or with `-host`
   - Additional instances: launch with `-client`
5. Press **`F1`** in-game to open the **Developer Panel** (cheats, balance tuning, lighting, audio, AI director inspection, and spawn tools).

---

## Current Status & Roadmap

**Implemented (Playable Vertical Slice):**
- [x] Co-op networking foundation, main menu, boat lobby, 3-slot save system
- [x] Full day/night cycle, elevator voting window, rent & hotel room lock/bed penalty system
- [x] Cave 1 Floors 1–5 baked with ropes, water hazards, collapsing bridges, dark zones, and nests
- [x] Salvageable Lost Items & reception selling, mechanical floor parts, Casino slot machines
- [x] Melee weapons, Revolver & Sawn-off Shotgun combat, custom muzzle flash FX, Pill/Medkit revive loop
- [x] Modular Blender-exported resort hotel (lobby, rooms, casino, pool hall, elevator shaft)
- [x] Core monster roster & layered ambient audio system

**Planned Next:**
- [ ] Steam Lobby integration & proximity voice chat (plus handheld walkie-talkies)
- [ ] Monster floor distribution & collectible rarity/value balancing
- [ ] Visual polish pass (PS1-style cave shaders & 90s resort details)
- [ ] Localization (`EN`, `TR`, `RU`, `ZH`, `JA`, `KO`)
- [ ] Additional cave biomes (Caves 2–5) and full campaign narrative beats

---

## Documentation
- Full design specs live in `Docs/GDD.md` and `Docs/Monsters.md`.
