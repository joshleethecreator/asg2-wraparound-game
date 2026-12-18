# DESIGN_CHANGES.md — LOOPBOUND Harder Design & Level 01 Upgrade

Branch: `alex/harder-design` (branched from `origin/level-02`, which includes `feature/level03-sync-tower` + `feature/loopbound-hazard-prefabs`)

## Motivation & Context

- **Lecturer / Team Feedback** (`LOOPBOUND-Assignment2-Level-Sketches-v2.pdf`, 2026-12-17):
  Every level needed to be lengthened with additional hazards and obstacles while preserving the player movement/jump physics, screen-wrap rules, and UI, culminating in Level 03 as the hardest stage.
- **Campaign Difficulty Curve**:
  - **Level 01 (`01 / Calibration Room`)** — *upgraded in this branch*: 1.0 -> **1.6 screens**, 6 -> **11 platforms** (`Calib 01`–`Calib 11`), 0 -> **2 hazards** (`H1 ElectrifiedFloor`, `H2 SecurityScanner`), 2 -> **3 screen wraps** (`W1`–`W3`), 1 key checkpoint (`Calib 03`), target 20–30 s.
  - **Level 02 (`02 / Transit Depot`)** — *inherited from `origin/level-02` (PR #5)*: 2.2 screens, 15 platforms, 5 hazards (`ElectrifiedFloor`, 2 `SecurityScanner`s, `ElectricArc`, `Laser`), 4 wraps, 2 checkpoints, target 35–50 s.
  - **Level 03 (`03 / Sync Hub`)** — *inherited from `origin/feature/level03-sync-tower`*: 3.0 screens, 21 platforms, 8 hazards (`ElectrifiedFloor`, 4 `SecurityScanner`s, 2 `Laser`s, `ElectricArc`), 5 wraps, dual cores + lift + shuttle + 2 checkpoints, target 55–80 s.

## What Changed for Level 01 (`01 / Calibration Room`)

1. **Vertical 1.6-Screen Tower Layout (`wraparound/Assets/Scenes/Level01.unity`, `wraparound/Assets/Level01/Level01Demo.unity`, `wraparound/Assets/Level01/Editor/Level01Builder.cs`)**
   - Replaced the single-screen 6-platform Observation Room with 11 staggered platforms (`Calib 01`–`Calib 11`) spanning 1.6 screens (`orthographicSize = 5.625`, `CamMinY = 0.00`, `CamMaxY = 6.75`).
   - Enforced sequential progression (`Calib 01` -> `02` -> ... -> `11`): bottom gap (`9.0 U`) forces wrap `W1`; step heights `0.80–1.35 U` (`<= 1.55 U`); overlapping headroom `>= 3.21 U` (`>= 2.95 U`); non-adjacent skips blocked (`dy >= 2.15 U > 2.00 U` max jump height or horizontal gap `> max reach`).
   - Kept `PlayerController2D` (`moveSpeed = 6`, `jumpSpeed = 9.5`), `ScreenWrap2D` (`reentryInset = 0.1`), and `Loopbound` HUD/UI unchanged.

2. **Hazards & Checkpoint Recovery (`wraparound/Assets/Scripts/CalibrationRoom.cs`, `wraparound/Assets/Loopbound/Hazards/LoopHazard.cs`)**
   - **H1 (`ElectrifiedFloor`, `Always`)**: `1.20 U` wide (`scale.x = 0.91`) at `(-7.10, -4.20)` on `Calib 01`, forcing an initial jump before walking out the left boundary (`W1`), with `2.30 U` safe landing clearance before the wrap edge.
   - **H2 (`SecurityScanner`, `AfterKey`)**: placed at `(0.35, 5.35)` (`scale = 0.90, 0.90`) on `Calib 10` with `3.0 s` safe / `1.0 s` warning / `1.2 s` danger timing; powers on when Pip collects the key on `Calib 03` and is safely observable from `Calib 09` and the right half of `Calib 10`.
   - **Key Checkpoint (`Calib 03`) & Camera Follow (`CalibrationRoom.cs`)**: Y-only camera follow with `30%–60%` stability dead zone (`[pos.y - 2.25, pos.y + 1.125]`) so standing jumps do not bounce the camera, parallax backdrop/Dawn sky, 3 wrap beacons (`W1`–`W3`), checkpoint flag (`Calib 03`), and post-key hazard/fall recovery to `Calib 03` (`R` still resets the full stage).

3. **LOOPBOUND Campaign & Watch Demo Integration (`LoopStage.cs`, `Loopbound.cs`, `LoopInterface.cs`, `LoopRoutes.cs`, `Level01AutomatedPlaytest.cs`, `Level01Demo.cs`)**
   - Hooked `CalibrationRoom` into `LoopStage` (platform art mapping for `Calib 01`–`11`, parallax backdrop, reset counter), `LoopInterface.Hint()` (`RouteHint()`), `Loopbound.DemoStep()` (`ScannerSafe(2)`), and `LoopHazard.Hit()`.
   - Updated `LoopRoutes.Steps[0]` with a verified 50 Hz `Watch Demo` route (simulated 14.98 s, 3 wraps, 0 hits/resets) and updated `Level01AutomatedPlaytest.cs` (`QueueJump` + new 11-platform route).

## Verification Status

- **C# Build**: Compiled all 25 runtime scripts (`Assembly-CSharp.dll`) and 2 editor scripts (`Assembly-CSharp-Editor.dll`) using Unity `2022.3.62f1`'s Roslyn compiler (`csc.dll` `-langversion:9.0 -nowarn:0649 -warnaserror+`) -> **0 errors, 0 warnings**.
- **Scene & Physics Checks**: Validated `Level01.unity` (656 YAML objects) and `Level01Demo.unity` (659 YAML objects) with 0 dangling references; verified all platform transitions, `>= 3.21 U` headroom, anti-skip invariants, and 50 Hz `Watch Demo` route in Python simulation.
- **Note on Unity Batchmode / Runtime Player**: `Unity.exe -batchmode` exited with code 1 on this machine because Unity Hub is not running/authenticated (`No ULF license found`), so live Unity Editor playmode and a new Windows `.exe` export should be run once with Unity Hub signed in.
