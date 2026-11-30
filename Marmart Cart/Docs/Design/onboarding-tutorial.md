# Onboarding tutorial

Sequence, presentation and way of working: Liang's plan of 2026-11-28, agreed. The kit below is Claude's proposal; it starts as a skeleton and changes as the sections are built. Class names are proposals until the code exists; the code is the source of truth.

## Why

The old tutorial (`Gameplay Scene Tutorial 2P/4P`, `MatchFlowProfile_Tutorial`, `tutorialGatesController`) runs on a clock for about 2:30 and never checks that a player did anything. Players skip whatever they are not made to do. Its per-player parts are four hand-made copies.

## Rules

- Every beat is a mission the player must do. A section opens when its missions are done.
- One level prefab (a **course**) holds the whole flow. The scene holds 2 or 4 copies, far apart. A copy differs only by its player number.
- Each player runs their own course at their own pace. No loading between sections.
- Text is a guidebook, "How to shop like a human 101": as few lines as possible, cute and curious (the aliens do not quite understand shopping). Real nouns stay (cart, groceries, checkout, Hype). Say "rob", not "steal".
- Round 1 teaches the match flow (events, one at a time). The tutorial does not.
- Ability Samples, Policies and the LB swap are left to their cards and to Round 1.
- The old tutorial scenes and the gameplay scenes stay untouched until Liang decides what replaces them.

## Sequence

| # | Section | Space | Guidebook says | Mission | UI turned on |
|---|---|---|---|---|---|
| 0 | Welcome | Start spot | General game info | Press A | Guidebook |
| 1 | Drive | A maze of shelf aisles with floor arrows | Hold the left stick toward where you want to go | Reach the exit | Hints: left stick, B. The move-backward prompt when stalled. No other HUD |
| 2 | Drift and Hype | Open area with obstacles in a ring | Drift makes Hype; burn Hype to speed up | Drift for 2 s; hold speedup for 2 s | Hints: RB, RT. Hype meter |
| 3 | Carts | Small empty area, groceries on one side | First nothing. After a few seconds or the first bump into a grocery: "we forgot, humans load items in carts" | Collect X empty carts (dropped on the other side; the groceries become carts too) | |
| 4 | Groceries | Small area with groceries in bubbles, plus loose non-collectible props | With carts you can collect the on-sale items | Carry X groceries | Cargo UI |
| 4b | Info page | Shown on entering section 5 | Two icons: too much load slows you; too many carts burn Hype faster | Read | |
| 5 | Checkout | A checkout station | Carried points are not yours until checked out; one entry direction | Bank the carried points | Leaderboard. Hint: X |
| 6 | Battle | Narrow aisles, then a small open space | Others want the same items. Block them to destroy them; if you stall, your chain can be cut | Cut the stalled dummy's flashing chain and take its carts. Then the aisles vanish: block the slow dummy once (it crosses left to right, again and again) | |
| 7 | Items | A dummy trapped in aisles, fixed Powerup spawners | Use these | Hit the dummy at least once | Action bar. Hints: right stick, LT |
| 8 | Free range | Open practice area | You are waiting for the others; practise freely | None | |

## Presentation

- **Guidebook.** A simple uGUI panel per player. D-pad left and right turn pages, A continues. The Menu button reopens the latest section's page; players are not told. Every pop-up is a page of the same book; a new section jumps to its page. Pages are laid out by hand in a prefab, because some need an image.
- **Control hints.** Left middle of the view. Always present; rows appear as they become relevant, and keep the pressed and held feedback.
- **Mission list.** Right middle of the view. Each mission has a checkbox and is crossed out when done. A new section replaces the old list.
- **Gates.** A red collision box between sections. It turns green, then disappears, when the section's missions are done.

## Pacing and staff controls

- A player who finishes waits in the free range (section 8).
- Each mission shows a stronger prompt after a while and completes by itself after a longer while, so nobody blocks the group. A global cap fast-forwards anyone left.
- Holding Y (the existing Reset action) restarts that player's current section, in case of a bug or a stuck cart.
- Staff keys: F3 skips the tutorial to Round 1, F4 returns to the main menu.

## Systems (proposed)

Liang builds the level. Claude builds a kit of components that Liang places inside the course prefab. Every kit component finds its player through the course it sits under, so nothing is set per player except one number on the course root.

| Part | What it does |
|---|---|
| `TutorialCourse` | Root of one course. Holds the player number, the ordered sections and the start spot. Binds to that player's runtime cart. |
| `TutorialSection` | One section: its start spot and start state (carts, cargo), guidebook page, missions, HUD parts and hint rows to turn on, the gate to open. |
| `TutorialGate` | Red box, green, gone. |
| Missions | Small components, one per kind: reach a zone, drift seconds, speedup seconds, own X carts, carry X groceries, bank points, cut a chain, block once, hit the dummy. Each reports done once. |
| `TutorialSceneDirector` | Scene-level. Gives each course a player, puts the players at their start spots, runs the wait, the cap, the staff keys and the load into Round 1. |
| Guidebook, mission list, control hints | Per-player canvas UI through `ViewportCanvasSystem`. The hints reuse `ControlsOverlayUI`. |
| Supply helpers | Spawn spots for groceries, loose carts and fixed Powerup pickups that do not despawn, and refill on a section restart. |
| `TutorialDummyRival` | A scripted chain that belongs to no player: parked and stalled (cuttable), or crossing on a straight line (blockable). Not a real player and no `SnakeCartManager`. |
| Freeze helper | Stops a player while their guidebook is open, without pausing the others and without tripping the stall rule. |

The tutorial scene has no `MatchFlowDirector` and no `GameTimeManager`; they run one global timeline and would freeze or reset every course.

Changes in shared code (each additive):

1. `PlayerHudVisibility` and the HUD drawers: single HUD parts can be hidden per player (`PlayerHudPart`: Hype meter, cargo meter, cart prompts, timer, leaderboard, rival pointers, session guide, action bar, view dividers). **Written 2026-11-28, compiles, not yet run.** The old whole-HUD hide behaves as before.
2. `LeadingCartBattleController`: a cut on a vulnerable cart looks for a chain owner through a small interface, which `SnakeCartManager` and the dummy both implement. Today it requires a `SnakeCartManager`. Made together with the dummy, in section 6.

## How we build it (agreed 2026-11-28)

Section by section. Liang builds a section's space; Claude then adds what that section needs to the kit and wires it; Liang tests; next section. The kit starts as a skeleton and grows.

1. Shared HUD change (above).
2. Liang duplicates `Gameplay Scene Tutorial 2P` as the new tutorial scene and strips the old content. Claude reads the result as the starting ground.
3. Claude drafts the tutorial UI layouts (guidebook, mission list, control hints) through the Unity CLI.
4. Section 1, then each next section in order. What each section adds to the kit:

| Section | Kit added |
|---|---|
| 0-1 | Course, section, gate, scene director, guidebook and freeze, mission list, hints per player, "reach a zone" mission, HUD parts per section |
| 2 | Drift and speedup missions |
| 3-4 | Supply spots, the "bumped a grocery without a cart" trigger, cart and grocery missions |
| 5 | Checkout station set-up, bank mission |
| 6 | Dummy rival, cut and block missions, shared change 2 |
| 7 | Fixed Powerup spots, hit mission |
| 8 | Waiting, load into Round 1, staff keys, Y restart, timeouts |

Last: text pass, the 4P scene, main menu hook-up.

## Starting ground (2026-11-29)

`Assets/Scenes/Liang/Full Indie Summit 2026/VGX Tutorial 2P.unity`: a copy of `Gameplay Scene Tutorial 2P` with the old tutorial removed by Liang.

- **Kept:** `GameMode`, `Match Load`, `PlayerInput Manager`, `InputEventSystem`, `Cameras` (player cameras, follow cameras, 8 + 16 checkout cameras), `Game UIs`, `Game Time & Score Manager` (now `CashScoreManager` and `Debuggers` only), `Powerup Runtime System`, `AudioManager`, the four `Chain of Carts`, the ground plane.
- **Kept for reuse:** `Game Level/Arena Greybox` (meshes and colliders of the four zones, ground tiles, the four checkout stations and `CheckoutStation_Base`), and the empty `Game Level/TutorialLevel_Base`, which becomes the base level prefab.
- **Gone:** `MatchFlowDirector`, `GameTimeManager`, the old tutorial objects (`TutorialSceneManager`, `tutorialGatesController`, `HintsOverlay`), the arena zones, all spawners, the results kit and results cameras.
- **Still to add:** a `PlayerHudVisibility` component (on `Game UIs`); the scene has none.
- **Quiet without a match flow:** the match timer (hidden through the HUD parts) and the session guide.
- **Test timer (Liang, 2026-11-29):** the tutorial gets its own timer that counts up, per player, for the whole course and for the current section, so we can see how long each section takes when testing. It is built with the tutorial UI and does not use the match timer.
- Item use works without a `GameTimeManager`: "Allow Use When Game Time Manager Is Missing" is on.

Checkout cameras: each checkout camera tracks a transform inside its station, so a station can be moved without rewiring. A station inside the level prefab is different: its `CartPitZone` points at scene objects (the four `PlayerCameraManager`s, `CashScoreManager`) and its cameras live in the scene. Section 5 adds a binder that fills these at runtime and one checkout camera per course.

## Open

- Whether a thrown Item can be detected "landing on the dummy" from the projectile events without changing the projectile's target rules. Checked in section 7.
- Dummy carts carrying groceries that survive the cut.
- Checkout camera wiring per course.
- Total length. About ten guidebook pages plus the missions is likely 4 to 5 minutes; Liang will tune it later.
- Cut line if the dummy rival is not solid in time: section 6 keeps the cut on a parked dummy and explains blocking in text.
- A sound for "checkout is open" (none found in `CheckoutStationFlowController`).
