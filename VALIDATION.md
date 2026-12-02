# Validation record

Last updated: 2026-12-02

## Verified environment

- Unity 6.3 LTS **6000.3.29f1 (96d2fe17529c)**, verified from the installed executable.
- Windows x64 development player, Mono scripting backend; screenshot run used Direct3D 11 at 1280×720.
- PowerShell 7 C# compiler for the independent simulation checks. A .NET SDK and external test packages are not required for this runner.
- Committed `ProjectVersion.txt`, package manifest/lock, scene, Unity settings and `.meta` files reproduce the project configuration. Required modules are built into the verified editor.

## Simulation and source checks

Command:

```powershell
.\Tests\Run-Checks.ps1
```

Actual output:

```text
PASS: 57 simulation checks (no Unity runtime).
PASS: Unity-facing C# syntax (Roslyn parser only; not Unity compilation).
```

The checks cover deployment validation, energy accounting, regeneration/caps, movement, tower attacks, simultaneous kills, timeout/destroyed-tower results, frozen final states, real-target attack notifications, deterministic AI, counters, Rally cost/cooldown/duration/scope, actual movement and attack acceleration, final-push energy transition, and match statistics.

Included in those 57 checks is a 24-seed full-match scenario suite: mixed player policies use Rally, preserve energy and unit invariants, finish each match, and exercise AI Rally. These are rule checks, not human balance tests. All PowerShell scripts also pass PowerShell parser checks.

## Real Unity validation

- Unity batch validation exited **0**: script compilation, Battle scene generation and an editor-side deployment/movement smoke check passed.
- Actual marker: `TOWERDUEL_VALIDATION_PASS: Unity compiled scripts, created the battle scene and ran a simulation smoke check.`
- Windows x64 player build exited **0**, with `TOWERDUEL_PLAYER_BUILD_PASS`.
- The Windows player ran the real Battle scene through a complete scripted match, including the final 30-second phase.
- Actual runtime marker: `TOWERDUEL_CAPTURE_PASS: completed real-player scripted match; result=EnemyWon`.
- The scripted scenario uses seed 123, tries a Tank-frontline/Ranger-support policy every 20 simulation steps, deploys at position 22, and tries Rally every 80 steps when at least 6 energy remains.
- The scenario ended at the 90-second time limit: player tower **640**, enemy tower **1000**; player stats **22 deployed**, **24 defeated**, **0 tower damage**. A defeat is kept in the screenshots rather than replacing the result with an invented victory.

## Rendered screenshots

Four **1280×720** PNGs were captured inside the actual development player and visually inspected:

| File | Match state |
| --- | --- |
| `docs/screenshots/01-briefing.png` | Initial field orders and Start button |
| `docs/screenshots/02-battlefield.png` | Combat at 67 seconds remaining |
| `docs/screenshots/03-final-push.png` | Double-energy phase at 30 seconds remaining |
| `docs/screenshots/04-result.png` | Completed match and actual statistics |

The images show real procedural game rendering, not generated concept art. The development build watermark is retained. No desktop, unrelated app, account or private content is included. The first hidden-window attempt produced black images; those were discarded. The final run opens the player normally, uses Direct3D 11 and captures the framebuffer as a texture. The capture code rejects low-content frames and incomplete phase coverage.

Reproduce the build and images with `Tools/Capture-Portfolio.ps1`. The match advances one fixed step per rendered coroutine iteration rather than waiting 90 wall-clock seconds, so this is an automated runtime smoke/capture test, not a performance benchmark or manual gameplay recording. Capture mode is explicit through `--portfolio-capture`; normal launches retain user input and the normal clock. Capture audio is muted.

Local evidence is written under ignored `Logs/`; builds are under ignored `Builds/`. Raw logs are not published because they include environment-specific paths and machine details. Reproduction commands and exact pass markers are documented here instead.

## Known limitations and remaining checks

- Input Manager deprecation notice appears in the editor; it did not block compilation or building. Gameplay currently uses IMGUI events.
- Play Mode interaction, human mouse/keyboard play, pause/resume and focus behavior still need the manual checklist in `BASLANGIC.md`.
- Sound synthesis compiled, but no listening/volume/latency test is claimed; capture was muted.
- Visual review was performed at 1280×720. 1920×1080, resized Game view, alternate OS fonts and reduced-motion interaction need manual verification.
- No long-session stability test, measured frame-rate benchmark, accessibility certification or human balance signoff is claimed.
- No public downloadable executable/release has been attached; only source and screenshot artifacts are published.
