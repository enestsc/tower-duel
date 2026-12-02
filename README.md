# TowerDuel — The Siege Atlas

[![Simulation checks](https://github.com/enestsc/tower-duel/actions/workflows/simulation-checks.yml/badge.svg)](https://github.com/enestsc/tower-duel/actions/workflows/simulation-checks.yml)

A single-lane tactical card battle built with **Unity 6.3 LTS and C#**. Build a frontline, counter the opposing formation, and time a Rally to win a 90-second duel against an energy-limited AI.

![TowerDuel gameplay: a single stone bridge, opposing citadels and a three-card tactical hand](docs/screenshots/02-battlefield.png)

**Status:** playable portfolio prototype. Built with **Unity 6000.3.29f1**; the Windows development player has been built and run locally. This repository contains source, Unity settings and screenshots. Generated builds are excluded; there is no downloadable release attached.

Screenshots show the actual Windows player rendering a reproducible scripted match, rather than mockups or concept art. The demo uses seed 123 and accelerates simulation steps to capture key match phases. It is not a recording of manual play or a frame-rate benchmark.

<details>
<summary>Briefing, final push and match result</summary>

![Opening field briefing and game controls](docs/screenshots/01-briefing.png)

![Final thirty-second double-energy phase](docs/screenshots/03-final-push.png)

![Match result with tower health and combat statistics](docs/screenshots/04-result.png)

</details>

The visual direction is a weathered siege atlas: dark stone, jade enamel, vermilion and parchment with brass accents. Serif display typography contrasts with compact interface text, with OS font fallbacks. Survey marks, trees, a compass rose, an animated river, a stone bridge and damaged citadels give the arena context. Shield, sword and bow silhouettes identify unit roles independently of color. Cards show counters, health, attack and energy cost. Placement previews, hit flashes, real-target projectile trails, melee slashes, damage numbers, spawn/death particles, trailing tower health bars and a final-push banner provide feedback. All artwork and sound cues are generated in code. See `DESIGN.md` for design rationale and the requested repository references.

## Play loop

- Click **Enter the Arena** on the opening briefing; the match clock waits until you are ready.
- Choose Tank (5 energy), Fighter (3), or Ranger (4).
- Click the blue deployment zone. Units advance and attack automatically.
- Both sides start with 5 energy, regenerate 0.8 per second, and cap at 10. The final 30 seconds double regeneration to 1.6 per second for both sides.
- **Q / Rally** spends 2 energy to boost currently deployed allies: +35% attack speed and +20% movement for 4 seconds. Cooldown: 18 seconds. Requires at least one ally. Later reinforcements do not inherit the buff.
- Towers have 1,000 health and defend against nearby enemies.
- Destroy the opposing tower to win. At 90 seconds, the higher tower health wins; equal health is a draw.
- Use **1/2/3** to select, **Space** to deploy at the friendly front (position 40), **Esc** to pause, **R** to restart. **Enter** starts the briefing, resumes a paused match, or replays a finished match. **M** toggles sound; **V** toggles reduced motion. These preferences are also available as labeled buttons on the briefing and pause/result panels. Losing window focus pauses the match; resume explicitly.

| Role | Tactical advantage | Tradeoff |
| --- | --- | --- |
| Tank | Takes 30% less damage from Ranger attacks | Slow and vulnerable to Fighters |
| Fighter | Deals 35% extra damage to Tanks | Exposed to Ranger fire |
| Ranger | Deals 25% extra damage to Fighters | Low health; Tank reduces its damage |

These modifiers affect unit attacks only. Tower shots and attacks against towers keep base damage. The AI builds a frontline, adds ranged support, reacts to approaching Tanks and uses Rally when contesting with a formation; it pays the same energy costs as the player. Match results show deployments, enemies defeated and actual tower damage.

## Run locally

Install **Unity 6.3 LTS / 6000.3.29f1** through Unity Hub and complete license setup. Add Windows Build Support if you want to reproduce the Windows player build. PowerShell 7 is used for the standalone check runner; it is not required to play in the editor.

```bash
git clone https://github.com/enestsc/tower-duel.git
cd tower-duel
```

In Unity Hub, choose **Add → Add project from disk** and select the cloned folder containing `Assets`, `Packages` and `ProjectSettings`. Open it with 6000.3.29f1. After import, open **Assets/TowerDuel/Scenes/Battle.unity** and press **Play**. If the scene is missing or an Untitled scene is open, use **Tools → TowerDuel → Create or Open Battle Scene**.

Run this from the repository root in PowerShell:

```powershell
.\Tools\Open-Unity.ps1
```

The launcher detects a single editor in the standard locations. If detection is ambiguous or the editor is elsewhere, provide its actual executable:

```powershell
.\Tools\Open-Unity.ps1 -EditorPath 'C:\Program Files\Unity\Hub\Editor\<installed-version>\Editor\Unity.exe'
```

The optional launcher verifies the editor with `-version` and checks the built-in IMGUI, Audio and Screen Capture module metadata. Existing manifest entries are preserved; only missing required modules are added. Implicit editor version migrations are rejected. The repository includes the verified project version, package lock, scene, settings and asset metadata.

In Unity, choose **Tools > TowerDuel > Create or Open Battle Scene**, then press **Play**. The tool creates the scene and adds it to Build Settings. No Inspector wiring, external assets, or package downloads are needed for the game implementation. The runtime also bootstraps the game when playing an empty scene. Use a landscape Game view, preferably 1280×720 or 1920×1080; the interface preserves its aspect ratio at other sizes.

For a standalone build, use Unity's **Build Profiles** window, select Windows and enable the Battle scene. The validated local build is a Windows x64 development player using the Mono scripting backend. Build artifacts, caches and machine-specific settings are excluded by `.gitignore`.

## Controls

| Input | Action |
| --- | --- |
| 1 / 2 / 3 | Select Tank / Fighter / Ranger |
| Left click in the friendly zone | Deploy at that horizontal position |
| Space | Deploy the selected card at the friendly front |
| Q | Rally current allies for 2 energy |
| Esc | Pause / resume |
| Enter | Start, resume, or replay according to match state |
| R | Restart the match |
| M | Toggle synthesized sound cues |
| V | Toggle reduced cosmetic motion |

## Technical design

The project separates deterministic battle rules from Unity presentation. `BattleSimulation` is ordinary C# with no `UnityEngine` dependency. Its data-driven cards, energy accounting, target selection, simultaneous damage resolution, tactical AI and match results can be checked without the editor. A seed makes AI decisions reproducible.

The Unity view consumes attack notifications and draws procedural art with IMGUI; visuals do not determine damage. The match uses 0.05-second simulation steps with capped render-frame catch-up. Shared movement and damage buffers avoid allocating new arrays on every tick. The implementation has no navigation, physics-based combat, network or asset-store dependency.

This is a small original portfolio implementation covering gameplay programming, testable domain modeling, stateful AI, editor tooling, procedural presentation/audio and build verification. AI-assisted development is part of its workflow; this README makes no claim that it is a production game or that the code was written entirely without assistance.

## Code map

| Location | Responsibility |
| --- | --- |
| `Assets/TowerDuel/Scripts/Simulation/BattleSimulation.cs` | Data, energy, deployment validation, fixed-step combat, AI, result |
| `Assets/TowerDuel/Scripts/BattleGame.cs` | Input, fixed-step clock, procedural 2D presentation, HUD, restart |
| `Assets/TowerDuel/Scripts/BattleGame.Drawing.cs` | Arena, character illustrations, cards, deployment preview, effects and overlays |
| `Assets/TowerDuel/Scripts/BattleGame.Design.cs` | Atlas art direction, briefing, Rally control and preferences |
| `Assets/TowerDuel/Scripts/BattleGame.Audio.cs` | Original synthesized selection, deployment, combat, Rally and result cues |
| `Assets/TowerDuel/Editor/BattleSceneSetup.cs` | One-command scene creation |
| `Tools/Open-Unity.ps1` | Verified editor selection and initial project configuration |
| `Tests/Run-Checks.ps1` | Standalone C# simulation checks through PowerShell |
| `Assets/TowerDuel/Scripts/BattleGame.Capture.cs` | Explicit command-line-only scripted player capture |
| `Tools/Capture-Portfolio.ps1` | Rebuild the Windows player and reproduce screenshot artifacts |

Card differences are data rather than subclasses. Combat reads a snapshot and then applies damage together, allowing simultaneous kills without side priority. Per-tick attack notifications identify real sources, targets and damage so effects follow combat without controlling its outcome. Simulation uses 0.05-second steps and reusable movement/damage buffers; long rendering frames are capped to avoid a catch-up spiral. Cosmetic effects are capped at 300 and combat sounds are rate-limited to avoid dense sound stacking. Application focus loss pauses simulation and its cosmetic clock. Reduced motion removes card lift, unit bob, particles, moving damage numbers and impact flashes while preserving meaningful projectile traces. The seeded enemy makes reproducible simulation checks possible, while each new interactive match uses a fresh seed.

The first presentation uses Unity's built-in immediate-mode GUI, procedural shapes, and no third-party assets. This keeps the initial import independent of UI, input, render-pipeline, and navigation packages. It is deliberately a prototype presentation; later milestones can replace the view without moving combat rules into scene objects.

## Validation

Run in a fresh modern PowerShell process (PowerShell 7 on the current machine):

```powershell
.\Tests\Run-Checks.ps1
```

No .NET SDK or test packages are needed for this runner. It compiles the simulation and checks together using PowerShell's C# compiler. See `VALIDATION.md` for actual results and the pending editor checklist.

The current suite reports **57 simulation checks**, including a 24-seed full-match scenario suite. It covers deployment bounds, energy, counters, Rally, simultaneous kills, AI, time limits and result/statistic invariants. The runner also parses Unity-facing source with Roslyn; that syntax check is separate from actual Unity compilation.

GitHub Actions runs this same simulation/syntax runner on Windows for pushes and pull requests. It does not run Unity, build the player, or replace the local runtime checks documented in `VALIDATION.md`.

To reproduce the Windows build and screenshots, close the editor for this project and run from PowerShell 7:

```powershell
.\Tools\Capture-Portfolio.ps1 -EditorPath 'D:\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe'
```

Use the installed editor path on your machine. The command writes its build to `Builds/Portfolio`, logs to `Logs`, and images to `docs/screenshots`. It opens the actual player for capture and exits after the scripted match. The capture flag is opt-in; regular launches have normal player-controlled matches. Local logs/builds stay untracked.

Validated locally: Unity script compilation, battle scene generation, editor-side movement smoke check, Windows player build and scripted runtime match. Manual input, audio listening, balance, prolonged play and performance measurements remain separate checks. [Validation record](VALIDATION.md) · [Design rationale and references](DESIGN.md) · [Türkçe başlangıç rehberi](BASLANGIC.md).

Not included: multiplayer, backend, deck cycling, upgrades, complex navigation, music, saved progression or external art. The current procedural view favors a compact prototype and clear roles; broader screen support, content depth and production presentation remain future work.
