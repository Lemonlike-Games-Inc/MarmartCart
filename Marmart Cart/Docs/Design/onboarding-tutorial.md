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
- **Mission list.** Top left of the view (first planned at the right middle). Each mission has a checkbox and is crossed out when done. A new section replaces the old list.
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
| `TutorialSection` | One section: its start spot and start state (carts, cargo), guidebook page, missions, HUD parts and hint rows to turn on, the gate to open. It starts when the leading cart drives into its enter trigger, and only after the section before it is complete. A section without a trigger (Welcome) starts at once. |
| `TutorialTriggerZone` | A trigger box that reports the course's leading cart once. Used as a section's enter trigger and as the goal of a "reach" mission (the `Exit` box). Its renderer is hidden in Play Mode. |
| `TutorialSectionGate` | Red box, green, gone. Optional per section. (The name `TutorialGate` belongs to an old tutorial script.) |
| Missions | Small components, one per kind: reach a zone, drift seconds, speedup seconds, own X carts, carry X groceries, bank points, cut a chain, block once, hit the dummy. Each reports done once. |
| `TutorialSceneDirector` | Scene-level. Gives each course a player, puts the players at their start spots, runs the wait, the cap, the staff keys and the load into Round 1. |
| Guidebook, mission list, control hints | Per-player canvas UI through `ViewportCanvasSystem`, with UniText. The hints are new rows; the old TMP `Control Hints` prefab and `ControlsOverlayUI` are not used. |
| Supply helpers | Spawn spots for groceries, loose carts and fixed Powerup pickups that do not despawn, and refill on a section restart. |
| `TutorialDummyRival` | A scripted chain that belongs to no player: parked and stalled (cuttable), or crossing on a straight line (blockable). Not a real player and no `SnakeCartManager`. |
| Freeze helper | Stops a player while their guidebook is open, without pausing the others and without tripping the stall rule. |

The tutorial scene has no `MatchFlowDirector` and no `GameTimeManager`; they run one global timeline and would freeze or reset every course.

Changes in shared code (each additive):

1. `PlayerHudVisibility` and the HUD drawers: single HUD parts can be hidden per player (`PlayerHudPart`: Hype meter, overweight icon (the cargo meter until 2026-12-23), cart prompts, timer, leaderboard, rival pointers, session guide, action bar, view dividers). **Written 2026-11-28, compiles, not yet run.** The old whole-HUD hide behaves as before.
2. `CartControlScript`: control locks (`CartControlPart`: Drift, Speedup; `AddControlLock`, `SetControlLock`, `RemoveControlLock`). A lock is separate from the Allow/Disallow permissions, because Stall and Checkout switch those back on by themselves. Written 2026-11-30 and run: the lock holds through a stall. A third part, Drive, holds the cart for the guidebook: input reads as none, and `LeadingCartBehaviour` sets the target speed to zero the way it does for checkout.
3. `LeadingCartBattleController`: a cut on a vulnerable cart looks for a chain owner through a small interface, which `SnakeCartManager` and the dummy both implement. Today it requires a `SnakeCartManager`. Made together with the dummy, in section 6.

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
| 6 | Dummy rival, cut and block missions, shared change 3 |
| 7 | Fixed Powerup spots, hit mission |
| 8 | Waiting, load into Round 1, staff keys, Y restart, timeouts |

Last: text pass, the 4P scene, main menu hook-up.

**Skeleton (2026-11-29), in `Assets/Scripts/Tutorial/Course/`:** `TutorialCourse`, `TutorialSection`, `TutorialTriggerZone`, `TutorialMission` (base), `TutorialReachZoneMission`, `TutorialSectionGate`, `TutorialSceneDirector`. Compiles; not yet run. No UI yet: progress and the course and section times go to the Console with the `[Tutorial]` prefix. A course starts every player with empty hands (no Ability Sample, no Item) and with every HUD part hidden except the view dividers; each section lists the parts it turns on.

Wired in `VGX Tutorial 2P` on 2026-11-29 and run once: the course starts and "Drive" starts when P1 crosses the enter trigger. `TutorialSceneDirector` sits on `Game Time & Score Manager/Tutorial Director`. Carts always drive forward by themselves (the stick only steers), so a player rolls into section 1 about 2 s after spawning; the Welcome page needs the freeze helper.

Level convention, from Liang's section 1: `TutorialLevel_Base` (course root) holds one `Section_N_Name` object per section, each with `StartSpot`, `EnterSection_Trigger`, its mission objects (`Exit`), `Obstacles` and, where wanted, a gate.

**Start spots and restart (2026-11-29).** Every section has a `StartSpot` child: position and facing. The player spawns at the first section's spot; there is no course-level start. Holding Reset (Y) for 1 s puts the leading cart back at the spot of the section the player is in (the last one that started; a section without a spot uses the nearest earlier one) and starts that section's missions again if it is still running. The section time keeps counting. Only the leading cart is moved so far; putting carts and cargo back to a section's start state comes with section 3. Run once in Play Mode through a direct call; the Y hold itself is not yet tested.

**Controls per section (2026-11-30).** A course keeps Drift and Speedup locked on its player's cart until a section turns them on (`TutorialSection` Controls On, kept for the rest of the course, like HUD parts). Section 1 turns on none; section 2 turns on both. Moving, steering and move backward are never locked. The control hint rows will follow the same per-section list once the hints UI exists.

**Gates and test start (2026-11-30).**

- `Assets/Prefabs/Tutorial/Tutorial Section Gate.prefab`: a red, see-through block with a solid collider on the Obstacles layer (a cart that drives into it stalls, as on a shelf) and a `TutorialSectionGate`. Place one as a child of a section, at its way out, and scale it to fit; the section finds it by itself. When the section's missions are done it is passable at once, turns green, fades and disappears. Where the mission is "reach the exit", put the `Exit` trigger a few units before the gate.
- `TutorialSceneDirector`, Debug Start Section: the section every course starts at, counted from 0 in course order (0 = Welcome = the normal start). Players spawn at that section's `StartSpot`; the sections before it count as done, so their HUD parts, controls and hint rows are on and their gates are open. Back to 0 before a build; the Console warns while it is not.

**Section 2 and more missions (2026-11-30).**

- An `Exit` trigger is only needed where the mission is "reach the exit" (section 1). Elsewhere the gate alone closes the section; missions that have no place in the level sit on child objects of a `Missions` object in the section.
- `TutorialHoldActionMission`: drift or speed up for a number of seconds. Drift counts while the cart really drifts, Speedup while it burns Hype. The seconds add up unless One Hold is on. Section 2 uses two of them, 2 s each.
- `TutorialCollectCartsMission` (collect X different carts; see section 3) and `TutorialCollectGroceriesMission` (see section 4).
- Section start state: a section can set the player's Hype when it starts and on a restart (`TutorialSection`, Set Hype On Start). Section 2 starts at 0%, so the player has to drift before they can speed up: at 5 Hype per second of drift and 10 per second of speedup, 2 s of speedup takes 4 s of drifting.
- Missions report progress (0 to 1); the mission row shows it as a bar that fills behind the text.
- Section 2 turns on Drift and Speedup, their two hint rows and the Hype meter. Its guidebook page is `Hype` ("Chapter2. HYPE"), a copy of the `Drive` page with draft text.

**Section 3, Carts (2026-11-30).**

- Liang's level: a row of 5 groceries right after the start spot, 9 loose carts placed in the scene (no respawn), a gate.
- The enter trigger opens the `Shopping` page ("Chapter 3. SHOPPING"): the loop of the game (chain carts, fill them with items on sale, check out for points) and how a match is won (most points when the Hypermarket closes).
- `TutorialGuidebookZone` (on a trigger box with a `TutorialTriggerZone`): opens guidebook pages in the middle of a section when the leading cart drives in, and can switch objects off at that moment (Turn Off When Fired; they stay off, also after a restart). Options: only while the player owns no cart, and opening by itself after a number of seconds. `Section_3_Cart/Loot Zone` surrounds the groceries, opens the `Carts` page ("Oops. CARTS FIRST") and switches `Loots` off, so this section is about carts only.
- `TutorialCartSupply` (on the parent of the placed carts): holds them from despawning and puts them back at their placed spots on a restart. A section that has a supply restarts without carts: the course detaches the player's followers, then the supply resets them two physics steps later (a detached cart is still being pushed away).
- The mission is `TutorialCollectCartsMission` with 9 (it was `TutorialOwnCartsMission`). It counts different carts that have joined the chain since the mission began, not carts held now: a player who crashes and loses the chain keeps the count and only needs the carts not collected yet. A restart starts the count again. The cargo meter turns on here.
- The placed groceries had Self Clean Time 15 s and would have vanished; it is 0 (never) on these five.
- Seen in a test run: `SnakeCartManager.HoldPendingFollowersAtStoredPose` logs "Setting linear velocity of a kinematic body is not supported" every physics step while it holds carts that wait to join the chain. That is existing game code, not the tutorial.

**Section 4, Groceries (2026-11-30).**

- Liang's level: a walled area with 24 groceries in a 3 by 8 grid, 8 loose props that cannot be collected (`Decorations`), one extra loose cart and a gate. It began as a copy of section 3; the copied `Loot Zone` (it would have switched the groceries off) was removed.
- The enter trigger opens the `Groceries` page ("Chapter 4. ON SALE").
- Liang then cut the groceries to 18, set the mission to 16 ("Collect 16+ groceries") and added an `Exit` box right in front of the gate.
- The exit is not a mission (a "Reach the exit" mission was tried and dropped; collecting is enough). It carries a `TutorialGuidebookZone` with After Section Done on: the box only works once the section's missions are done, so brushing it early does nothing. When the player then drives to the open gate it opens the `Overload` page ("Chapter 6. BE GREEDY OR NOT": too many items slow the chain; more than 10 carts burn Hype faster, the Safe Owned Follower Count on `Leading Cart Base`). This is the info page 4b. Text only so far, no icons.
- The mission is `TutorialCollectGroceriesMission`. Like the cart mission it counts groceries loaded since the mission began, not groceries carried now, so a crash does not undo it. Carts that come back with their old cargo are not counted again. `TutorialCarryGroceriesMission` (carry X at the same time) is not used.
- `TutorialGrocerySupply` (on the parent of the placed groceries): a restart removes what is left and places the full set again. The placed groceries need Self Clean Time 0.
- **Restart, all sections.** A restart never moves a chain. The followers go loose; carts placed in the section return to their spots (`TutorialCartSupply`), and every other cart the player has collected during the course is lined up in front of the start spot, so the player rolls straight back into them (`TutorialCourse`: Restart Cart Row Start 4, Restart Cart Row Spacing 2.5). A section with a grocery supply also empties those carts and refills the groceries. Run in Play Mode: after a restart the cart picked up all nine carts of the row by itself.
- Loose carts of the course never disappear: nothing ends the hold the supply puts on them.

**Section 5, Checkout (2026-12-01).**

- Liang's level: `CheckoutStation_South` moved into the section (the scene's own station, so its score manager, camera managers and lane 3 cameras are still wired), two loose carts and two groceries on the way to it, floor arrows, a gate.
- The enter trigger opens two pages: `Checkout` (how to check out) and `Points` (carried against banked points). A goes from the first to the second.
- `TutorialCheckoutStation` (on the station root) stands in for the match flow: the station is closed from the start, and opens 0.5 s after the player has closed the section's guidebook (Open Delay), so they see it open. It stays open for the rest of the course. Entry follows the normal rule: one direction, with cargo.
- The mission is `TutorialCheckoutMission`: done when a checkout of this player banks points (`CashScoreManager.OnCheckoutSessionCommitted`). The gate opens as the cart leaves the lane.
- The section turns on the leaderboard (not the timer) and the Check out (X) hint row.
- A restart is ignored while the cart is inside a checkout lane.
- Run in Play Mode by script: station closed while reading, open 0.5 s after; a loaded chain from the wrong side is not taken; from the entrance side it is driven in, X checks a cart out, 2 points banked, mission done, gate open.
- **Open for 2P and 4P:** this works for one course because the scene has one South station. Each further course needs its own station with its own lane (the scene has four: North, East, South, West, one lane and one camera set each), and a station inside a level prefab loses its scene references. To solve when the level is copied per player.

**Section 6, Battle, piece 1 (2026-12-01).** Built piece by piece. Missions planned: cut one vulnerable chain, then block one dummy. Guidebook pages come after both work.

- Liang's level: an aisle that turns into an open room, toy shelves, a gate. No dummy markers; `Dummy Parked` was placed by Claude and is Liang's to move.
- `TutorialDummyChain` (on an empty object; its position and blue arrow are the front cart's): builds a front cart and N follower carts in a straight line behind it when the scene starts, all from the normal `FollowingCart` prefab. The chain and leading cart prefabs are not touched and the dummy is not a player: no `SnakeCartManager`, no input, no HUD. Its carts count as collected, so the real crash rules apply without any change: driving into one is a crash for the player. Fields: Follower Count, Cart Spacing, Stalled, Cargo Pool and Cargo Per Cart (random from X to Y per follower), Cart Colour.
- Stalled: the followers flash and can be cut, the front cart cannot (hitting it is a crash, as with a real stalled rival). A cut frees the hit cart and every cart behind it; they keep their safe cargo and spill what is above 2, and the player can collect them. They never disappear by themselves.
- Shared change 3 is made: `ICartChainOwner` (one method, `DetachFromVulnerableCart`), implemented by `SnakeCartManager` and by the dummy. `LeadingCartBattleController` looks for it on the parents of the vulnerable cart it hit, where it asked for a `SnakeCartManager` before. Nothing else in the crash code changed.
- `TutorialCutChainMission`: done when the player's leading cart hits a vulnerable cart and at least one cart comes loose (`LeadingCartBattleController.OnVulnerableCartHit`).
- A restart rebuilds the dummy's full line and removes its old carts, also the ones the player had taken.
- Seen in a test: a player who drives straight along the line from behind the tail cuts cart after cart and ends in the front cart, which is a crash that costs them what they just took. Parked across the aisle (as placed now) the player hits it from the side, cuts, and drives through.
- The front cart is a normal follower cart for now; it does not look like a leading cart.

**Section 6, piece 2 (2026-12-01).**

- `TutorialDummyPatrol` (next to a `TutorialDummyChain`, not stalled): the line drives straight from where the object is placed to a Destination object, at Speed, and starts over from the placed spot when it arrives. The object turns to face the destination by itself. The object does not move; the carts are kinematic bodies and are moved one by one (moving the parent left them far behind).
- Blocked: a box in front of the front cart looks for a player's leading cart or collected cart on the Cart layer. On a hit the dummy loses its chain the way a player does (`TutorialDummyChain.LoseChain`): the followers come loose with their cargo and can be collected, the "Detach" sound plays, and the front cart blinks as a ghost for Front Fade Seconds (1.5) before it is removed; it cannot be hit while it fades. The dummy stays gone until a section restart. (The first version removed every cart at once, which did not read as a block.) A player who has just crashed (ghost) does not block. The box is tall on purpose: a leading cart's solid collider is a thin slab near the floor.
- If the player is stalled and the cart the dummy hits is flashing (vulnerable), the dummy does not lose: it cuts that player's chain from that cart back (`SnakeCartManager.DetachFromVulnerableCart`) and drives on, as a real rival would. Hitting the stalled player's leading cart still blocks the dummy.
- Dummy colour: the carts a dummy owns are painted with Cart Colour (near black by default), not a player colour, and carry no player tag or outline. A cart that comes loose turns back to the normal loose colour. Shared code: `ChainedCartManager.SetCustomTeamColor` (the colour code was split into a shared private method; player colours work as before).
- Rival tag: `TutorialRivalTagRenderer` (on `Game UIs/Tutorial UI`) draws a "RIVAL" tag, white text on a black rounded box, above the front cart of every dummy in each player's view. It is a Shapes drawer like the other-player marker, built on the `HudShapes` helpers, with no profile asset: its few values are on the component. A dummy that is gone has no tag; there is no line-of-sight test. The Font Size value is on the Shapes HUD scale (230 gives letters about 20 px high).
- Guidebook: the enter trigger opens two pages. `Rivals` ("Chapter 9. RIVALS"): who the black carts are, what a crash costs, and what a block is. `Stalled` ("Chapter 10. STALLED"): a stalled chain flashes and can be cut without a crash, and it works on the player too.
- A player who drives into any cart of the moving dummy crashes by the normal rules; the dummy drives on.
- `TutorialBlockDummyMission`: done when a patrol of its section is blocked by this course's player.
- Placed by Claude, Liang's to move: `Dummy Moving` crosses the open room from north to south (3 followers, speed 5), `Dummy Moving Destination` is its end point.
- Run in Play Mode by script: the dummy crosses and starts over; the player's cart driven into its side crashes; a cart held on its path blocks it (dummy gone, mission done, no crash for the player); a restart brings it back.

**Section 7, Powerups (2026-12-01).**

- Liang's level: three `Powerup Spawner` prefab instances with a fixed item each (Tomato, Ice Cube, Cola with Mentos), countdown 1 s, and a one-cart parked dummy as a target. The spawners run by themselves (Activate On Enable) and put a new pickup out after each collect; the tutorial adds nothing to them.
- The mission is `TutorialUseItemMission`, "Throw a Powerup": done when a use press is accepted (`PlayerItemHand.OnItemUseRequested`: an item in hand and a valid aim). It does not have to hit anything; aiming is left to the player (Liang, 2026-12-01).
- The enter trigger opens one page, `Powerups` ("Chapter 11. POWERUPS"): pick up, hold the right stick to aim, LT to throw. The action bar is not explained.
- The section turns on the action bar and the Aim and Use item hint rows.
- Run in Play Mode by script: the page opens, the cart driven over the Tomato spawner picks it up and the action bar shows it, the spawner puts out a new one, and an accepted use ticks the mission and opens the gate. The real aim-and-LT press was not simulated, and whether a thrown Item affects a dummy cart is not checked.

**Section 8, Free range, and the ending (2026-12-01).**

- Liang's level: an open room with 20 loose carts, 9 groceries, three Powerup spawners and a moving dummy. No gate: it is the last section.
- The enter trigger opens `WrapUp` ("Chapter 12. NOW YOU SHOP"): the core loop once more, and "practise here until everyone is ready".
- The mission is `TutorialWaitMission`, "Wait for the others". It never completes by itself.
- `TutorialSceneDirector` ends the tutorial. Once every course that has a player is in its last section with the guidebook closed, it counts down Start Countdown Seconds (5) and loads Next Scene Name (`Gameplay Scene 2P`), with `Time.timeScale` set back to 1. While it counts, the wait mission's line reads "Round 1 starts in N" and its bar fills. A mission may now change its line while it runs (`TutorialMission.MissionText` is virtual; the list refreshes it each frame).
- Staff keys (on the director, can be switched off): F3 loads the next scene at once, F4 loads `MainMenu`.
- Run in Play Mode with the one course the scene has: page, wait, countdown 5 to 1, then `Gameplay Scene 2P` loaded. F3 and F4 were not pressed in a test.
- Not built: the per-mission time caps and the global cap from "Pacing and staff controls". F3 is the way out if a player is stuck.

**Level prefab and the second player (2026-12-01).**

- The level is the prefab `Assets/Prefabs/Tutorial/TutorialLevel_Base.prefab` (made by Liang). `VGX Tutorial 2P` holds two live instances under `Game Level`: `TutorialLevel_P1` and `TutorialLevel_P2`, 400 units to the +X side, so neither is in the other's view. Since 2026-12-03 there is also a switched-off instance `TutorialLevel_Base` (a copy of P1's, Player Index 1, at P1's place) as the one to copy for more players; nothing finds it while it is off. The old `Arena Greybox` is switched off.
- What an instance needs on top of the prefab, because a prefab cannot hold references to scene objects:
  - `TutorialCourse`, Player Index (2 on the second instance).
  - On its checkout station: `CartPitZone` Player Camera Managers (the four `Camera P1` to `P4`), Cash Score Manager and Player World HUD System; `CheckOutManager` Cash Score Manager.
  - The player's own South-lane checkout cameras must follow that instance's station: `CheckoutLane South Cam P2_2p` and `P2_4p` have `TutorialLevel_P2/Section_5_Checkout/CheckoutStation_South` as Tracking Target. Both stations keep lane 3: each player only ever uses the station of their own level, so only that player's lane-3 camera has to point at it. This settles the open point from section 5 for 2P.
- Everything else already works per course: guidebook, hints, mission list, missions, dummies, restart, score. Nothing in the scripts changed for P2.
- Run in Play Mode: from section 0 both courses start with their own Welcome page, and P2 moved on while P1 was still reading. Started at section 5, P2's station opened for P2 only, P2 checked out with its own checkout camera and banked 2 points, P2's gate opened; P1's station, score and gate did not change.
- For 4P: two more instances, Player Index 3 and 4, the same station references, and `CheckoutLane South Cam P3_4p` and `P4_4p` retargeted. Done on 2026-12-03, see below.

**4P scene (2026-12-03).**

- `VGX Tutorial 4P` is Liang's copy of `VGX Tutorial 2P`. On top of it:
  - `Game Level/TutorialLevel_P3` and `TutorialLevel_P4`: copies of the switched-off `TutorialLevel_Base`, at local (800, 0, 0) and (1200, 0, 0), Player Index 3 and 4. They carry the base's station references, which are the same shared scene objects for every player.
  - `CheckoutLane South Cam P3_4p` and `P4_4p` follow the station of their own level.
  - `GameMode`, `GMode` Current Mode: `freeForAll4P`. `Tutorial Director`, Next Scene Name: `Gameplay Scene 4P`.
  - `Chain of Carts P3` and `Chain of Carts P4` are switched on in the scene. They must be: `TutorialSceneDirector` binds each course to an active chain in Awake, and the scene's mode set-up only switches P3 and P4 on later, in Start. With them off, the director logs "No active chain for P3" and those players drive around with no course.
- Main menu and build list: `MainMenu`, `Canvas`, `MainMenuTutorialLauncher`, Four Player Tutorial Scene is `VGX Tutorial 4P` (pad B or key 2). The scene is in the build list after `VGX Tutorial 2P`. The old `Gameplay Scene Tutorial 2P` and `4P` are still in the list and no longer reached from the menu.
- No script changed for 4P.
- Run in Play Mode: all four courses start with their own Drive page in their own quarter of the screen, no errors. Sections 2 to 8 were not driven for P3 and P4.
- Open for 4P: the field note and the controller picture labels are very small in a quarter screen. A player whose pad is missing gets their chain switched off by `PlayerInputManager`; whether the end countdown then still starts is not checked.
- Debug Start Section is 0 since this step.

**Guidebook rewrite after the first playtest (2026-12-03).**

What the 2P playtest on 2026-12-01 showed (Liang): nobody reads more than about three lines, and pops that arrive without warning or one after another break the flow. The book had 13 pages, 11 stops and about 490 words, and no page fitted in three lines.

Agreed rules:
- Pauses stay: a tip that does not stop the cart would not be read at all.
- One pop per section, at its entry. No pops in the middle of a section or at its exit. A pop may have more than one page.
- Main text is instruction only, three lines or fewer. The alien tone moves to a small "field note" at the foot of the page (the aliens are studying human shopping), which nobody has to read and which never holds anything a player needs.
- Sections 3 to 5 are headed Step 1, Step 2 and Final Step, so the core loop reads as one sequence.
- Section 0 (Welcome) goes; the first page opens at spawn.
- Each gate will carry a floating "SECTION n / 8" with the next headline, and the page repeats it, so a player sees the pause coming.

Step 1, built 2026-12-03 (the page; not yet the level or the gates):
- `Tutorial Guidebook` prefab: the panel is 840 wide and fully opaque; the book title is size 20. A page is Section Label, Headline, Body (size 30), Note Line and Note (size 15, dim, set low so the middle of the page has room). The Pages hint uses `tutorial_dpad_horizontal_green.png`, a green copy of the Kenney D-pad picture kept next to the prefab; the Kenney file is not changed. Ten pages: `Drive`, `Hype`, `Carts`, `Groceries`, `Checkout`, `Points`, `Rivals`, `Stalled`, `Powerups`, `WrapUp`. The old `Welcome`, `Shopping` and `Overload` pages stay at the end of the book until the level stops opening them (step 2).
- A pop is the set of pages one section opens. A walks through the pop and closes on its last page; the counter counts inside the pop ("1 / 2"), and the counter and the Pages hint are hidden when a pop has one page. The Menu button reopens the latest pop from its first page.
- Step 2, built 2026-12-03 (the level prefab): `Section_0_Welcome` is removed and `Section_1_Drive` starts at spawn (Start Mode Immediately), so the course has eight sections and Debug Start Section 0 is Drive. `Section_3_Cart` lost its `Loots` (the five bait groceries) and `Loot Zone`; `Section_4_Groceries` lost its `Exit` pop. No `TutorialGuidebookZone` is left in the level. Pages per section: Drive; Hype; Carts; Groceries; Checkout and Points; Rivals and Stalled; Powerups; WrapUp. The old `Welcome`, `Shopping` and `Overload` pages are out of the book. `TutorialReadGuidebookMission` and `TutorialGuidebookZone` are no longer used by the level.
- Step 3, built 2026-12-03 (the gate labels): `TutorialGateLabelRenderer` (on `Game UIs/Tutorial UI`, a Shapes drawer like the RIVAL tag) draws a two-line label above the gate at the end of the section each player is in: "SECTION n / 8" and the next section's headline. It is dim while the gate is closed (Closed Strength 0.6), lit once the gate opens, and gone when the next section starts. It draws in a later pass than the cart's HUD rings so they do not cut through the text. The headline comes from the new `TutorialSection` field Headline (empty: the Display Name), set in the level prefab to the first page's headline of each section. The first section has no gate before it and no label: its page opens at spawn.
- Gate arrows, 2026-12-03: every section with a gate has a `Gate Arrow` object, a copy of the `flair_arrow_long` floor arrow from section 1. It lies on the floor where the gate stands and is hidden until the gate opens (`TutorialSectionGate`, Show When Open); it stays on afterwards. The arrows are active in the prefab and placed and turned by hand: the gate only hides them when play starts and shows them when it opens. The arrow is a child of the section, not of the gate: the gate is stretched and would stretch it.
- Controller pictures, 2026-12-03: players did not know where RB, RT and LT are. The `Hype` page shows `tutorial_controller_rb_rt.png` and the `Powerups` page `tutorial_controller_lt_rightstick.png` (a `Controller Image` Raw Image in the page's top right corner). Both are our own drawings, 1024 x 512, kept next to the guidebook prefab.
- Gate titles need not repeat the page headline any more: the gate before section 6 says "HOW TO ROB" (Liang, for a more competitive feel), while its pages are headed "Battle: BLOCK" and "Battle: Cut". Liang also reworded several pages by hand; the prefab holds the current text.
- Found on the way: section 6 asked for a page named `Rivals` while the page object was named `Battles`, so in the playtest build section 6 opened only its second page. The new page is named `Rivals` again.

**Player skip (2026-12-01).**

- Holding Check Out (X on a pad) for Skip Hold Seconds (2, on `TutorialCourse`; 0 turns it off) takes that player to the last section, to wait for the others or join them (`TutorialCourse.SkipToLastSection`). A tap of X is still a normal checkout press. It does nothing while the guidebook is open, inside a checkout lane, or once the player is already heading for the last section. Keyboard players have no skip; staff has F3.
- Every section before the last counts as done: HUD parts, controls and hint rows are on, gates open, running missions stop (`TutorialSection.Skip` now also handles a section that is armed or running).
- The cart is put at the last section's start spot with its carts lined up in front, as on a restart, and the section starts when it rolls into the enter trigger, so the wrap-up page still opens.
- Players are not told on screen; like the Y restart it is for staff to mention.
- Run in Play Mode from the main menu with both players (the hold itself was called by script): P2 skipped while P1 was still on Welcome and waited; then P1 skipped, and once both books were closed the countdown ran for both and `Gameplay Scene 2P` loaded.

**Main menu hook-up (2026-12-01).**

- `VGX Tutorial 2P` is in the build's scene list, enabled, right after `MainMenu`. The one build profile (`New Windows Profile`) uses the global list.
- `MainMenu`, `Canvas`, `MainMenuTutorialLauncher`: Two Player Tutorial Scene is `VGX Tutorial 2P` (it was `Gameplay Scene Tutorial 2P`). The 2P choice is pad A or key 1. The 4P choice still loads the old `Gameplay Scene Tutorial 4P`.
- The old tutorial scenes stay in the build list, untouched.
- Run in Play Mode: `MainMenu`, then the menu's own 2P load gave `VGX Tutorial 2P` with both courses on their Welcome page, then the director's load gave `Gameplay Scene 2P` with two chains. No errors. The pad press itself was not simulated.
- The test timer stays on for now (Liang, 2026-12-01).

**Tutorial UI, first part (2026-11-30).** Control hints (left middle), mission list (right middle) and the test timer (top right), one copy per player in the HUD layer. Liang set the sizes (2P: missions 0.75, hints 0.9). The mission list was tried in the top left (hard to see in this game) and at the bottom middle (where the action bar sits) before it went to the right middle, on the hints' opposite side: 8 px from the right edge and 350 px above the middle in 2P (Liang's tuning; 4P is 6 px and untuned), text right-aligned with the checkbox on the right. In the Editor the profile's offsets and scales apply at once during Play Mode; in a build they apply on course events. The timer is switched off for the demo (`TutorialUIPresenter`, Show Test Timer).

- Scripts in `Assets/Scripts/Tutorial/UI/`: `TutorialUIPresenter` (scene; reads each `TutorialCourse` and the player's pad), `TutorialControlHintsView` and `TutorialControlHintRowView`, `TutorialMissionListView` and `TutorialMissionRowView`, `TutorialTestTimerView`, `TutorialUIProfile`.
- Prefabs in `Assets/Prefabs/UI/Tutorial/`; the profile is `Assets/SO_Variables/Player HUD/TutorialUIProfile.asset`. It holds the view prefabs, the hint rows (control, button picture, text) and the 2P and 4P position and scale of each panel.
- A section lists the hint rows it turns on (`TutorialSection`, Hints On); they stay for the rest of the course. A row lights up while its control is pressed, read from the pad itself, so it also reacts while that control is still locked.
- The button pictures are the Kenney Xbox prompts. They are plain textures, not sprites, so the rows use `RawImage`.
- Shared code: `CartControlScript.PairedDevice` (the player's input device).
- Wired in `VGX Tutorial 2P`: `Game UIs/Tutorial UI` holds the presenter; section 1 turns on the Steer and Move Backward rows. Seen in Play Mode.

**Guidebook (2026-11-30).** `Tutorial Guidebook` prefab, one copy per player in the Banner layer, run by `TutorialGuidebookPresenter` (on `Game UIs/Tutorial UI`).

- Each page is a child object of `Content/Pages` in the prefab, laid out by hand. The child order is the page order; the object name is how a section refers to the page (`TutorialSection`, Guidebook Pages). Two sample pages exist: `Welcome` and `Drive`.
- When a section with pages starts, the book opens on its first page and those pages count as unlocked. D-pad left and right turn through the unlocked pages (the existing TutorialPrev and TutorialNext actions, so the stick does not turn pages). A goes to the next page, and closes the book on the last one. The Menu button reopens the latest page.
- While a book is open, that player's course is reading (`TutorialCourse.SetReading`): the cart gets a Drive lock, its speed is cleared once, and its stall check is suppressed. A restart (hold Y) is ignored while reading. The other players are not affected.
- Welcome is `Section_0_Welcome`: it starts at once, opens the `Welcome` page, and its mission (`TutorialReadGuidebookMission`) is done when the book closes. It has no start spot, so the player spawns at section 1's.
- Run in Play Mode by raising the player's A and D-pad events from a script; not yet tried with a pad.

## Starting ground (2026-11-29)

`Assets/Scenes/Liang/Full Indie Summit 2026/VGX Tutorial 2P.unity`: a copy of `Gameplay Scene Tutorial 2P` with the old tutorial removed by Liang.

- **Kept:** `GameMode`, `Match Load`, `PlayerInput Manager`, `InputEventSystem`, `Cameras` (player cameras, follow cameras, 8 + 16 checkout cameras), `Game UIs`, `Game Time & Score Manager` (now `CashScoreManager` and `Debuggers` only), `Powerup Runtime System`, `AudioManager`, the four `Chain of Carts`, the ground plane.
- **Kept for reuse:** `Game Level/Arena Greybox` (meshes and colliders of the four zones, ground tiles, the four checkout stations and `CheckoutStation_Base`), and the empty `Game Level/TutorialLevel_Base`, which becomes the base level prefab.
- **Gone:** `MatchFlowDirector`, `GameTimeManager`, the old tutorial objects (`TutorialSceneManager`, `tutorialGatesController`, `HintsOverlay`), the arena zones, all spawners, the results kit and results cameras.
- **Added 2026-11-29:** a `PlayerHudVisibility` component on `Game UIs`, `Tutorial Director` (root) and `Section_1_Drive/StartSpot`.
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
