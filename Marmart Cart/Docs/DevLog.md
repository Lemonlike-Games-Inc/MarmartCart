# Dev Log

Newest entries at the top. Keep entries brief; never rewrite old ones.
Entry header: `## YYYY-MM-DD HH:MM (UTC offset): title`, then `Model` and `Summary` lines.

## 2026-12-23 18:21 (UTC-7): HUD cleanup: one Hype arc and an overweight icon
- Model: Claude Opus 5.6 (`claude-opus-5-6`), effort low
- Summary: The HUD at the cart is now the Hype arc alone. When overload slows a player, an icon of a cart carrying a weight appears at the start of the arc; its color and one to three arrows show how much. Liang tested and approved it in the Editor.
- Changed (branch `cl_feature_DriftBurstAndHypeRework`):
  - Removed the cargo arc with its numbers, the burn rate warning, the old low-speed icon, and the cargo numbers the HUD collected for them (about 2,200 lines).
  - New `OverweightIcon`, drawn by `PlayerWorldHUDRenderer`. It follows the arc's curve and uses the arc's background as its rim. Numbers and colors on `PlayerWorldHUDLayoutProfile`, toggle on `PlayerWorldHUDFeatureProfile`.
  - The Hype pop texts have an outline instead of a soft shadow.
  - `PlayerHudPart.CargoMeter` is now `OverweightIcon` (same number, so tutorial prefabs keep working).
- Why:
  - The groceries in the carts already show the load; only the slowdown needs a warning.
  - All chain lengths burn Hype at the same rate now, so a burn warning has nothing to say. If length-based burn is switched on again, it has no HUD warning.
- Decisions:
  - The arc stays as it was. Longer arcs, moon shapes, a 3/4 ring, a floor ring and a bar were mocked up and dropped.
  - Still Shapes, as a clean prototype until the art direction is set.
- Open questions:
  - The icon covers a cart of the chain when driving up the screen, and the Speed Up wind draws over it.
  - Tutorial steps that showed the cargo meter now show the overweight icon. Not tested in the tutorial or a built player.

## 2026-12-23 15:33 (UTC-7): Speed Up and drift burst effects: wheel flames, wind, black speed lines
- Model: Claude Opus 5.6 (`claude-opus-5-6`), effort low
- Summary: Speed Up now looks and feels fast: a player-colour flame on the rear wheels, wind streaming over the cart and its chain, and black manga lines at the screen edge. The drift burst gets a lighter version of it in its heat colours. Liang tuned and approved it in the Editor.
- Changed (branch `cl_feature_DriftBurstAndHypeRework`):
  - New `CartBoostFxProfile` (`SO_Variables/Player Cart`): every number and toggle for both effects, including the camera.
  - New `CartWheelFlames` on `Cart Feedback/Wheel Flames`: a flame on each rear wheel, in the level colour for a burst and the player's colour for Speed Up.
  - New `CartSpeedWind` on `Cart Feedback/Speed Wind`: wind lines that follow the outline of the leading cart, then the path of the chain (reads `SnakePathHistory`).
  - Black speed lines in the blur pass of `MarmartFXPostFXFeature`, under the HUD.
  - The Speed Up zoom, shake and blur settings moved from `MarmartFX_VFX` to the new profile. `MarmartFXCartJuice` still runs them.
  - `RunningBurstLevel` and `DriftBurstProgress` on `LeadingCartFeedbackRelay`.
- Why:
  - Mario Kart and Crash Team Racing give both boosts fire and make the spent one bigger. After trying Speed Up, a burst with only a flame felt like nothing.
  - A trail behind the leading cart is hidden by the chain, so the wind runs over the carts instead.
- Decisions:
  - The burst is the smaller reward: it uses a share of the Speed Up values per level (Burst Shares 0.3, 0.45, 0.6), so it follows when Speed Up is retuned.
  - The black lines and the constant shake are for Speed Up only.
  - Tried and dropped: white edge lines, wind that parts ahead of the cart, stretching the picture at the screen edge.
  - Mercer's Speed Up trail and wheel sparks are switched off, not removed.
- Open questions:
  - P2's and P4's Speed Up flames are close to the burst's heat colours.
  - The speed lines are in the blur shader, which is only found by name, so a built game may leave them out.
  - Not tested in 4P or in a built player.

## 2026-12-23 00:18 (UTC-7): New drift sparks: glowing dots that heat up with the burst level
- Model: Claude Opus 5.6 (`claude-opus-5-6`), effort low
- Summary: The drift sparks were redone and now belong to the cart's own feedback prefab. They heat up from white to yellow, orange and orange red as the drift charges. Liang tuned the final numbers in the Editor.
- Changed (branch `cl_feature_DriftBurstAndHypeRework`):
  - New `CartDriftSparks` on `Cart Feedback/Drift Sparks`: one spark emitter per rear wheel and a ring on both wheels at each new level. Numbers and toggles on `SO_Variables/Player Cart/CartDriftSparkProfile`.
  - New shaders `DriftSparkGlow` (hot centre and halo) and `DriftRing`, in `Prefabs/Cart Feedback/Drift Sparks`.
  - `DriftLevelProgress` on `LeadingCartFeedbackRelay`: how close the drift is to the next level.
  - The old drift sparks and pops are gone from `MarmartFXCartJuice` and its settings.
- Why:
  - Levels go by in about half a second each, so Mario Kart's separate colours felt too sudden and too colourful.
  - Mercer's glow washes orange and red out to pink on our bright floor. The halo is painted into the spark instead; Bloom does not reach these effects.
- Decisions:
  - Sparks only while drifting, not during the burst. No flames, no big flash.
  - The wheel outside the turn sparks more, because it carries the weight.
  - The ring on release is off for now, until the burst look is decided.
- Open questions:
  - Speed Up and drift burst looks: should they differ, and how?
  - Not tested in 4P or in a built player.

## 2026-12-22 16:36 (UTC-7): Post-VGX prototype: Hype refills, faster reverse, drift burst, and a cleanup of Mercer's cart FX
- Model: Claude Opus 5.6 (`claude-opus-5-6`), effort high (low for the drift burst tuning and FX work)
- Summary: Crashing into a rival or losing carts to one now pays Hype back, reverse is quicker, and drifting far enough gives a speed burst with three levels. Mercer's Speed Up and drift effects were fixed, tied to the burst levels and trimmed. Liang tested every step in the Editor.
- Changed (branch `cl_feature_DriftBurstAndHypeRework`):
  - Revenge refill (8592df6e): a player who crashes into a rival and loses carts gets Hype back, 30% for 1 cart up to 50% for 5 or more. `CartRevengeHypeReward`, numbers and toggle on `HypeProfile`.
  - Chain-cut refill (350c2674): the same refill, once, for a player whose chain a rival cuts. The cut carts now fly apart like in a crash.
  - Faster reverse (1825a064): new `CartReverseProfile` with Liang's curve (8 m in 0.65 s), an early B press counts, and the reverse goes on after a cut.
  - Drift burst (35a0a999): new `CartDriftBurst` on `Leading Cart Base`. Turning 55, 125 or 230 degrees in one drift reaches level 1, 2 or 3; letting go kicks the cart to 20, 22 or 24 m/s. Numbers, toggle and kick toggle on `CartMovementProfile`. New level and burst events on `LeadingCartFeedbackRelay` and `CartFeedbackEvents`.
  - Mercer's cart FX (this commit), settings on `MarmartFX_VFX`:
    - Speed Up zoom goes through `CameraManager.AddZoomOffset` (new `GetBaseOrthographicSize`), and the blur is drawn before the HUD.
    - Drift sparks follow the burst level: white, then blue, orange, pink, with a pop at each level and a bigger one on release (Drift Pops toggle). The tyre lines are back to normal.
    - Removed, all switched off or unused: cart highlight, "+1" pickup effect, shelf shake, paint outline, three trail styles. His debug log is off.
- Why:
  - A drift costs about half the speed, and the engine needed most of the burst to win it back. The kick makes the burst feel strong at a low top speed.
  - The HUD slid and shrank during Speed Up because the camera was zoomed after the HUD had worked out its positions.
  - Spark colours turned white because particle colours are 8-bit and were multiplied above 1.
- Decisions:
  - Drifting gives no Hype. Only a real button release gives the burst, and Speed Up replaces it and stays the fastest (25 m/s).
  - Burst levels depend on turn angle, not time; time felt too slow. No launch without steering.
  - Drift colours are the same for every player; Speed Up will use the player colour.
- Open questions:
  - The Speed Up look is postponed. Its trail sits behind the leading cart.
  - The speed blur, hit flash and painted loot bubble shaders are only found by name, so a built game may leave them out. Not tested in a build.
  - `MarmartFXPlayerHighlight`, `MarmartFXHighlightMask` and `MarmartFXPaintDrip` are now unused shaders.
  - `Docs/Design/cart-feedback-hooks.md` does not list the new drift events yet.
  - 4P and a built player are not recorded as tested.

## 2026-12-22 03:16 (UTC-7): Post-VGX prototype: whole-player ghost mode and a new crash effect
- Model: Claude Opus 5.6 (`claude-opus-5-6`), effort high
- Summary: Ghost mode now covers the whole player, and a crash throws the chain apart with a force that depends on the impact speed. Liang tested and tuned both in the Editor. The numbers were also checked with Editor physics simulations of the real prefabs.
- Changed (branch `cl_feature_DriftBurstAndHypeRework`):
  - Ghost mode (60a0e09e): nobody can crash into, bump or cut a ghosted player, head or chain. It ends only when the player overlaps nobody they could crash with; 4 s after a crash and 2 s after a checkout are minimums. The chain blinks after a checkout too. Two players who crash into each other within 0.1 s still both lose. `LeadingCartBattleController`, `CartMaterialManager`, `ChainedCartManager`.
  - Loose carts stop at walls (60a0e09e): Walls removed from Exclude Layers on the solid box of `FollowingCart` and `FollowingCart InfiniteLIfeTime`.
  - Stall detection pauses during the 2 s crash stop, plus 0.35 s (`LeadingCartStallController`).
  - New crash effect, all numbers and the on/off toggle on `SO_Variables/Player Cart/CartCrashProfile`:
    - `CartCrashEffect` (on `Leading Cart Base`): short braked knock-back, and a kinematic plow that shoves loose carts but cannot be shoved back. The hit runs down the chain and fades per cart (Energy Passed On), with a random strength and side for each cart.
    - `LooseCartMotion` (on `FollowingCart`): every loose cart is solid to other loose carts, rolls to a stop, and pops with a hop and spin. Uses a tall invisible bumper on the new layer 18, `LooseCart`.
    - Crash power by impact speed, as a curve. A chain counts as an obstacle; a leading cart driving toward you adds its own speed. New `CartCrashInfo.ImpactSpeed`, also in the cart feedback docs.
    - Max Scatter Distance: only a cart that would stop past the limit brakes harder.
- Why:
  - Rivals were blocked by, or crashed into, players who were still ghosts.
  - The old crash deleted the chain's speed and added a weak random push, then carts glided through each other without ever stopping. The leading cart had no brake during the crash stop.
- Decisions:
  - Not a full physics simulation, and the snake itself is unchanged: this is an effect after the crash. With real links, the chain's momentum shoves the leading cart forward, so the knock-back stays scripted.
  - Players and chains still drive through loose carts and collect them on touch, also in mid-air.
  - The old crash stays behind Enable New Crash for a comparison video.
  - The bumper is tall because overlapping carts with normal boxes separated upward.
- Open questions:
  - Next for the crash: a short freeze on impact, a visual tilt, and effects that follow the wave.
  - A stalled chain that gets cut keeps the old weak push.
  - The checks were done in `Gameplay Scene 2P`; 4P and a built player are not recorded as tested.
  - Remove the old crash once the video is recorded.

## 2026-12-21 17:39 (UTC-7): Post-VGX prototype: Hype economy
- Model: Claude Opus 5.6 (`claude-opus-5-6`), effort high
- Summary: Hype now comes from time and combat instead of drifting. Entry written on 2026-12-22 from commit 73156c62.
- Changed (branch `cl_feature_DriftBurstAndHypeRework`, from the VGX build `cl_vgx2026_baseline`):
  - New `HypeProfile`, shared by all players, with a toggle per mechanic; the Hype numbers moved there from `Leading Cart Base`. It sits with `CartMovementProfile` in `SO_Variables/Player Cart`.
  - Passive regeneration, faster for short chains and shaped by a curve. It pauses during Speed Up and for 0.5 s after.
  - One burn rate for every chain length. Speed Up costs 5 Hype to start, which covers the first part of the boost; below 5 it takes what is left.
  - Drift pays no Hype. The blocker reward is 10% of max Hype instead of 50.
  - Every fixed reward goes through `CartControlScript.PayHypeReward`: a light preview bar and the text, then the fill. Speed Up shows a draining cost bar and a sinking text.
  - `ArenaMapRevealStage` has Debug Skip Reveal (Editor only), on in `Gameplay Scene 2P`.
- Why: Hype should reward fighting and help short chains, and drifting will get its own reward, a burst.
- Decisions:
  - No Hype from props or NPCs. Hype is passive regeneration plus the two combat rewards.
  - The old drift payout and the length-based burn stay behind toggles.
- Open questions:
  - Known break: the tutorial's Hype section expects drifting to pay Hype.
  - Next: a revenge Hype refill for the player who crashed (30% for 1 cart lost, up to 50% for 5 or more), then the drift charge and burst.

## 2026-12-05 00:47 (UTC-8): Demo final prep 2: Emergency Cart Delivery, double-point final Round, Block Hype, SFX; laptop set-up
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort setting 80
- Summary: The last features and the sound pass for the booth build, and the move to Liang's laptop. This entry was written on the laptop from the git history; the build sessions ran on the desktop, so nothing below was run or seen by this session.
- Changed (branch `cl_VGX_demoTest`):
  - Emergency Cart Delivery (14eae0ca, 53c13cc6): a player with fewer than 3 follower carts presses X (keyboard H) and 5 empty carts drop in front of them. 60 s cooldown, 20 s at Round start, counted only while the match plays. Blocked in a checkout and outside the match; not in the tutorial scenes. New `EmergencyCall` input action, `CartControlScript.OnEmergencyCallPressed`, and `EmergencyCartDeliverySystem` with `EmergencyCartWorldHUDAdapter` on an `Emergency Cart Delivery` object in `Gameplay Scene 2P` and `4P`. Action bar: a black Emergency card with its own icon; the bar now always shows in the gameplay scenes. Cart HUD: "X for Emergency Carts" above "B to Reverse".
  - Icons (53c13cc6): new art for the Powerup, Ability Sample and Policy icons; icon slots 15% bigger (the compact Policy banner stays at 32).
  - Main Menu (14eae0ca): "PRESS A FOR 2 PLAYERS / PRESS B FOR 4 PLAYERS". Tutorial scenes: test timer off; 4P Debug Start Section back to 0.
  - Final Round (bca37818): worth 2 Match Points (`MatchSession.FinalRoundPoints`). Each view shows "DOUBLE POINTS!" and the Match Points so far under the Round title; texts on `RoundResultTextProfile`. The live leaderboard is hidden for the whole post-game (`MatchViewportOverlayRenderer`, Show Leaderboard In Results).
  - Block Hype reward (c8417918): new `CartBlockHypeReward` on `Leading Cart Base` pays 50 Hype and a "BLOCK!" pop when a rival crashes into this player's chain or leading cart, from `OnCausedCrash`.
  - Build settings (11405b65): the old `Gameplay Scene Tutorial 2P` and `4P` are disabled in the build list. Company name `Lemonlike Games`, product name `Marmart Carts`.
  - Mercer (merge of `Mercer-lighting` 1ef4f921, 096314c4): his MarmartFX lighting scripts (`MarmartFXStoreLighting` replaces `MarmartFXLightMood`) and his scene work in `Gameplay Scene 2P`, `VGX Tutorial 2P` and `VGX Tutorial 4P`.
  - SFX, Liang's own pass (ed79f2f5, 0c1e3b38):
    - New `Docs/sfx-edit-map.md`: where each sound is set. Its values are from before the pass below.
    - `SFXManager.asset`: new `ActionBar_Equip`, `Card_Reveal`, `Cart_Speedup`; a new clip for `CollectGroceryItem`; volumes retuned (`CrashWalls` 0.5, `CheckoutOpen` 0.5, `CheckoutSingle` 0.01; the checkout beep on `CheckoutStation_Base` 1 to 0.2).
    - Music: `BackgroundMusic` now starts at pre-game, not at match start; new `DrumLoop` plays in post-game (`GameTimeManager`, `MusicManager.asset`).
    - `GroceryLootPickup` plays `CollectGroceryItem` on collect, through a new `sfxManager` field set on `GroceryLoot_Empty`.
    - `Cart Feedback` prefab: speedup start and stop play and stop `Cart_Speedup`; Cola boost adds `CokeBubbling`. Their placeholder calls are gone.
    - `Chain of Carts Base`, `PlayerItemSfxRelay`: collected plays `CollectPowerup`; equipped, swapped and Ability ready play `ActionBar_Equip`; swap failed is silent.
    - Gameplay scenes: the Ability pick's card flip and highlight, and the Policy reveal's card flip, play `Card_Reveal`.
    - `Leading Cart Base`, wall hit sound: Min Impact Speed 1 to 0.01.
    - `GameplayDebugger`: the teleport keys moved from 1-4 to U, I, O, P; `Gameplay Scene 2P` got debug respawn point objects. `MatchFlowProfile_ShortForTest` is shorter.
  - Laptop (this session): Unity CLI 1.3.0 installed with `winget install Unity.CLI`. It reaches the open Editor (port 7800, Pipeline package 1.0.0); Console and compile status reads work without sign-in. The install changed no project file.
  - Speedup sound fix (this session, 00:53; Liang tested it in the Editor): `SfxManager.StopSFX(name)` stops the whole shared SFX source, so each speedup stop cut every other sound playing. The `Cart Feedback` prefab now has two child objects, `Speedup Audio` and `Cola Boost Audio`, each a looping 2D AudioSource with the speedup clip (volume 1, Play On Awake off). The speedup and Cola boost events call their Play and Stop in place of `PlaySFX` / `StopSFX("Cart_Speedup")`. The `Cart_Speedup` entry in `SFXManager.asset` is no longer used. Made with a one-off Editor script through the CLI.
- Why:
  - Booth demo on 2026-12-05.
  - Losing every cart is the game's worst dead state (GDD 5.7); Emergency Cart Delivery lets that player play again.
  - No leaderboard in post-game so the score reveal is a surprise.
  - The commits do not record the reasons for the double-point final Round or the Block reward.
- Decisions:
  - Emergency Cart Delivery is its own action on its own button, not an Ability and not automatic. This settles the question open since 2026-11-15.
  - Tied winners of the final Round all get the 2 Match Points.
  - A mutual crash (both players crash into each other within 0.1 s) pays no Block Hype. Hype that does not fit in the meter is lost.
- Open questions:
  - `Gameplay Scene 4P`: the Round 1 slot still holds `MatchFlowProfile_ShortForTest`; Rounds 2 and 3 use the 2P Round 2 and 3 profiles.
  - `Listen For Return To Menu` (`GameplayDebugger`) is still on in both gameplay scenes.
  - A Cola end still calls `StopSFX("CokeBubbling")`, from the Cola relay in each scene and from `Cart Feedback`, so it still cuts every other sound playing at that moment. `CokeBubbling` also plays twice at a Cola start, for the same reason.
  - `GroceryLootPickup` calls `sfxManager.PlaySFX` with no null check. The live loot prefabs get the reference from `GroceryLoot_Empty`; the three unused `Prototype Debugs` prefabs do not have it.
  - `CLAUDE.md` is behind the code: the milestone section, the build scene list, "no comeback system" and the bindings.
  - Laptop: the CLI is not signed in (`unity auth login`) and Unity's skill for Claude Code is not installed. A Pipeline package update is offered; the project stays on 1.0.0.

## 2026-12-04 04:54 (UTC-7): Demo final prep: readability and fixes for the booth build
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort setting 80
- Summary: Two days of small fixes and readability work on the booth build, one item at a time. Liang tested each in the Editor before its commit. Nothing was run in a built player.
- Changed (branch `cl_VGX_demoTest`):
  - Merged `cl_feature_GameFlowBalance` (db846c82). This also turned the Cart Feedback placeholders off.
  - Stall (867edcd4): `SnakeCartManager` makes every owned follower vulnerable while stalled, including carts collected during the stall. New tick box `makeWholeChainVulnerable`, default on.
  - Cart colour (86cd243f): `MarmartFX_VFX.asset` `keepFollowerOwnColor` off, so collected carts keep the player colour.
  - Cart team outlines off (e6ef6939): `CartTeamOutlineController` `Team Outline Enabled`, default off.
  - Checkout stations (c7e4fbff, c4cf9b37): `CheckoutStationFlowController` has a state, an event and seconds-to-open. On `CheckoutStation_Base`: `CheckoutStationOutline` (gold QuickOutline before opening and while open) and `CheckoutStationLabelRenderer` (`CLOSED` / `OPENS IN n` / `OPEN`). The outlined models lost Batching Static and got Read/Write.
  - Session shoutout (ef4562be, 3abaf85f, 2a56712b): `SessionShoutoutView` shows `CHECKOUT OPEN!` / `FLASH SALE!` in every player's Banner layer for 2.5 s. The letters pop in through a UniText Reveal style on the label prefab.
  - Arena map reveal (ed4d65a7, 2a56712b): before Round 1 only, one full-screen camera on the map centre. `CART RESTOCK AREA`, `FLASH SALE AREA`, `CHECKOUT` and the player pins appear 3 s apart, then a hard cut to the split screen and the 3-2-1. `ArenaMapRevealStage`, `PreRoundMapLabelRenderer`, `CameraManager.SetSingleView` and `SnapCamera`. The split-screen lines now also draw during the pre-round (`PlayerHudVisibility`).
  - Hype HUD: the over-chained warning icon draws its bolt and arrow head (bcda58dc). New reward pop, `DRIFT!` over `+N` at the Hype ring, bigger and longer for a bigger reward (b2ae4cb3): `CartDriftHypeReward.OnHypeRewardPaid`, `CartWorldHUDHypeAdapter`, `PlayerWorldHUDStateSystem.OnHypeRewarded`, `PlayerWorldHUDRenderer`. Cart HUD scale for 4K, Liang's values: 2P 0.75, 4P 0.55 (46750050).
  - UniText threading off (c4625e08): new `UniTextMainThreadOnly` sets `UniTextBase.UseParallel = false` before the first scene loads.
- Why:
  - Booth demo on 2026-12-05: players must see where to go and what just happened without staff help.
  - UniText: one random player's shoutout froze half way through its pop. UniText 3.5.12 parses texts on worker threads when two or more are dirty in one frame. A Reveal style then adds and removes its per-frame callback in `CoreLoop.Updating` from those threads, and that list is not thread-safe. Reproduced in 4P (a label with no callback, doubled callbacks, `IndexOutOfRangeException` in `Phase.Add` and `Phase.Remove`). With threading off: 135 test showings in 2P and 4P, none frozen.
- Decisions:
  - Pre-round: a tip line, labels popping on the countdown numbers and a four-camera overview were built and dropped for the single-camera reveal. In 4P the map was rendered four times and lagged, and the small views were hard to read.
  - Cart outlines stay off. Outlines behind shelves only would need a stencil renderer feature; after the demo.
  - No edit to the UniText package: the threading switch is its own public setting.
  - Shapes: two or more flat shapes of the same mesh drawn back to back in one `Draw.Command` do not render here. One command per piece.
- Open questions:
  - No build check yet. In a build QuickOutline on the checkout models depends on the Read/Write import change.
  - `Gameplay Scene 2P` has none of Mercer's lighting or VFX; only 4P got them (Liang knows).
  - Checkout labels are small in 4P, and nothing points to an open station that is off screen.
  - UniText: report the race to the author or check for an update, then remove `UniTextMainThreadOnly`. Main-thread cost was not profiled.
  - Mercer should be told that `keepFollowerOwnColor` is off.

## 2026-12-03 04:34 (UTC-7): Onboarding tutorial: 4P scene and main menu hook-up
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort setting 30
- Summary: The tutorial now runs for four players from the main menu. Liang tested it with pads in the Editor. It has not been run in a built player.
- Changed (branch `cl_feature_OnboardingTutorial`):
  - `VGX Tutorial 2P` (2506e62e): P1's level instance is named `TutorialLevel_P1`. A switched-off copy stays as `TutorialLevel_Base`, the one to copy for more players.
  - `VGX Tutorial 4P` (c9fa8c7e), Liang's copy of the 2P scene: `TutorialLevel_P3` and `TutorialLevel_P4` (copies of the base, 400 units apart, Player Index 3 and 4), `CheckoutLane South Cam P3_4p` and `P4_4p` following their own station, `GMode` set to `freeForAll4P`, next scene `Gameplay Scene 4P`, and `Chain of Carts P3` and `P4` switched on.
  - `MainMenu`: the 4P choice (pad B, key 2) loads `VGX Tutorial 4P`. The scene is in the build list after `VGX Tutorial 2P`.
- Why:
  - The booth build needs both 2P and 4P.
- Decisions:
  - No script changed for 4P: everything was already per course.
  - `Chain of Carts P3` and `P4` must be on in the 4P scene. `TutorialSceneDirector` binds each course to an active chain in Awake, and the scene's mode set-up only switches P3 and P4 on in Start. With them off, those players get a cart but no course.
- Open questions:
  - The field note and the controller picture labels are very small in a quarter screen.
  - A player whose pad is missing gets their chain switched off; whether the end countdown still starts then is not checked.
  - The old `Gameplay Scene Tutorial 2P` and `4P` are still enabled in the build list, though the menu no longer reaches them.
  - Time caps for a stuck player are not built.

## 2026-12-03 04:07 (UTC-7): Onboarding tutorial: guidebook rewrite after the first playtest
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort setting 30
- Summary: The guidebook is cut down to one short pop per section, and each gate now announces the next one. Liang tested the new flow with a pad in the Editor (2P).
- Changed (branch `cl_feature_OnboardingTutorial`, e02c9127):
  - `Tutorial Guidebook` prefab: ten pages of instruction only, with a small "field note" at the foot for the alien tone. Opaque panel, green Pages glyph. `TutorialGuidebookView` and `TutorialGuidebookPresenter`: A walks through one section's pages and closes; the counter counts inside that pop.
  - `TutorialLevel_Base` prefab: section 0 removed (the first page opens at spawn), section 3's bait groceries and the two mid-section pops removed. Eight sections.
  - Gates: `TutorialGateLabelRenderer` (new, on `Game UIs/Tutorial UI`) draws "SECTION n / 8" and the next title above the gate. `TutorialSection` has a Headline field for it. `TutorialSectionGate` shows a hand-placed floor arrow once it opens (Show When Open).
  - Controller pictures on the `Hype` page (RB, RT) and the `Powerups` page (LT, right stick): our own drawings, next to the guidebook prefab.
- Why:
  - Playtest on 2026-12-01 (Liang): nobody reads more than about three lines, and pops that come without warning or back to back break the flow. Players also did not know where RB, RT and LT are.
- Decisions:
  - Pauses stay: a tip that does not stop the cart would not be read.
  - One pop per section, at its entry; none in the middle or at the exit.
  - Sections 3 to 5 are headed Step 1, Step 2 and Final Step, so the core loop reads as one sequence.
  - The gate before section 6 says "HOW TO ROB" for a more competitive feel (Liang); a gate title need not repeat the page headline.
- Open questions:
  - 4P is still not built, and the field note (size 15) and the controller labels will be very small there.
  - Not run in a built player. Time caps for a stuck player are not built.
  - `TutorialReadGuidebookMission`, `TutorialGuidebookZone` and `TutorialCarryGroceriesMission` are no longer used by the level and are still in the project.
  - Not committed on purpose: the three font assets the Editor rewrites, and a line-endings-only change to `EditorBuildSettings.asset`.

## 2026-12-01 16:08 (UTC-7): Onboarding tutorial: second player, main menu hook-up, player skip
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort setting 30 (the level name is not shown to the session)
- Summary: The new tutorial runs for two players from the main menu to Round 1. Liang tested it with a pad in the Editor. It has not been run in a built player.
- Changed (branch `cl_feature_OnboardingTutorial`, c24e2bd6):
  - `VGX Tutorial 2P`: a second instance of the level prefab, `TutorialLevel_P2`, 400 units from P1's. Per instance: `TutorialCourse` Player Index, the checkout station's scene references, and that player's South-lane checkout cameras following its own station.
  - Build scene list: `VGX Tutorial 2P` added after `MainMenu`. `MainMenuTutorialLauncher`: the 2P choice loads it.
  - `TutorialCourse`: holding Check Out (X) for 2 s skips that player to the last section. `TutorialSection.Skip` works on a section that is armed or running.
- Why:
  - Liang takes a 2P build out to test tonight.
- Decisions:
  - No script changed for P2: everything was already per course. Both stations keep lane 3, because each player only uses their own.
  - The skip is pad only and not shown on screen, like the Y restart. Staff has F3 and F4.
  - The test timer stays on for now.
- Open questions:
  - 4P: two more level instances, their checkout cameras, and the 4P menu choice (it still loads the old tutorial).
  - Time caps for a stuck player are not built.
  - Not committed on purpose: `Inconsolata-SemiBold SDF.asset` (Shapes font, rewritten when the RIVAL tag drew its letters), `Oswald Bold SDF.asset`, `LevelGreyBoxScene/LightingData.asset`.
  - `MainMenu` logs QuickOutline errors about two meshes that are not readable.

## 2026-12-01 15:45 (UTC-7): Onboarding tutorial: sections 7 and 8, and the ending
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort setting 30
- Summary: Powerups, the free range and the hand-over to Round 1 work. Liang tested each with a pad.
- Changed:
  - Section 7 (363f50f2): `TutorialUseItemMission`, done when a use press is accepted; it does not have to hit. The action bar and the Aim and Use item hints turn on. The level's three Powerup spawners run by themselves.
  - Section 8 (48811638): `TutorialWaitMission` and the `WrapUp` page. `TutorialSceneDirector` counts down 5 s once every player waits in the last section with the guidebook closed, then loads `Gameplay Scene 2P`. F3 loads it at once, F4 the main menu.
  - A mission can change its line while it runs (the countdown).
  - The level became the prefab `Assets/Prefabs/Tutorial/TutorialLevel_Base.prefab` (Liang).
- Decisions:
  - Section 7's mission is "throw a Powerup", no hit needed: the goal is the input, aiming is practice (Liang).
- Open questions:
  - Whether a thrown Item affects a dummy cart is not checked.

## 2026-12-01 05:35 (UTC-7): Onboarding tutorial: section 6, Battle, with scripted dummy rivals
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort setting 30
- Summary: Two kinds of dummy teach the cut and the block: a parked, stalled chain and one that crosses the room again and again. Liang tested both.
- Changed (8a1b67af):
  - `TutorialDummyChain`: a front cart and followers built from the `FollowingCart` prefab. No player, no `SnakeCartManager`; the chain and leading cart prefabs are untouched. Its carts count as collected, so the normal crash rules apply to the player.
  - `TutorialDummyPatrol`: drives A to B and starts over. Blocked by a player's cart, it drops its followers and the front cart fades out. It cuts a stalled player's flashing chain instead of losing.
  - `TutorialCutChainMission`, `TutorialBlockDummyMission`, `TutorialRivalTagRenderer` (a "RIVAL" tag over each dummy), pages `Rivals` and `Stalled`.
  - Shared code: `ICartChainOwner`, so a cut finds a scripted chain as well as a player's (`LeadingCartBattleController`, `SnakeCartManager`). `ChainedCartManager.SetCustomTeamColor` for the dummy's colour.
- Why:
  - A real fifth chain needs a player number, input, a camera and HUD slots, and many systems only know four players.
- Decisions:
  - Dummies are near black, not a player colour.
  - The patrol moves each cart's body itself. Moving the parent left the kinematic carts far behind.
- Open questions:
  - The cut path in the battle controller and the cart colour code changed: one cut and one collect between two real players in a gameplay scene are worth a check.
  - A head-on hit on a moving dummy's front cart is not tested.

## 2026-12-01 02:42 (UTC-7): Onboarding tutorial: sections 3 to 5, carts, groceries, checkout
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort setting 30
- Summary: Players collect carts, load groceries and bank them at a checkout station that opens by itself. Liang tested each section.
- Changed:
  - Section 3 (ef3580d8): `TutorialCollectCartsMission`, `TutorialCartSupply`, `TutorialGuidebookZone` (a trigger box that opens pages mid-section). The mission list moved to the right side, right-aligned.
  - Section 4 (33c54b10): `TutorialCollectGroceriesMission`, `TutorialGrocerySupply`, an exit box that opens the load and Hype page once the mission is done.
  - Section 5 (b0a17a88): `TutorialCheckoutStation` opens the station 0.5 s after the player closes the guidebook, standing in for the match flow. `TutorialCheckoutMission` is done when a checkout banks points. The leaderboard turns on.
- Decisions:
  - Missions count what was collected, not what is held, so a crash never undoes one (Liang).
  - A restart (hold Y) never moves a chain: followers go loose, placed carts return to their spots, the player's other carts line up in front of the start spot, and a section with groceries refills them and empties the carts.
- Open questions:
  - Restart inside section 5 was not run.

## 2026-11-30 12:32 (UTC-7): Onboarding tutorial: the kit, the guidebook, the tutorial UI, sections 0 to 2
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort setting not recorded for this part
- Summary: A new tutorial replaces the old one for the booth build. Each player gets their own copy of one level and learns each step by doing it. Design: `Docs/Design/onboarding-tutorial.md`.
- Changed:
  - Shared HUD (656928fe): `PlayerHudVisibility` can hide single HUD parts per player.
  - Scene (753bae38): `VGX Tutorial 2P`, a copy of the old tutorial scene with the old content removed. No `MatchFlowDirector`, no `GameTimeManager`.
  - Kit (93909031) in `Assets/Scripts/Tutorial/Course/`: `TutorialCourse`, `TutorialSection`, `TutorialTriggerZone`, `TutorialMission`, `TutorialSectionGate`, `TutorialSceneDirector`. First UI in `Assets/Scripts/Tutorial/UI/`: control hints, mission list, test timer.
  - Guidebook (d90c8f78, 1c7e62c6): one book per player, pages laid out in a prefab. While it is open that player's cart is held; the others keep playing.
  - Sections 0 to 2 (e1eb2170, 166f22e7): Welcome, Drive, Drift and Hype. `TutorialHoldActionMission`, gates that turn green and fade, Debug Start Section for test runs.
  - `CartControlScript`: control locks (Drift, Speedup, Drive) and `PairedDevice`.
- Why:
  - The old tutorial did not teach the current game, and the booth gives each group 12 to 15 minutes.
- Decisions:
  - Section by section: Liang builds a section's level, Claude adds what it needs to the kit and wires it, Liang tests, then it is committed.
  - Tone: curious aliens studying human shopping. Player-facing text says "rob", not "steal".
- Open questions:
  - Text pass: `Carts` and `Groceries` both say "Chapter 4".

## 2026-11-25 22:41 (UTC-7): Cart feedback hooks for Mercer (crash, speedup, drift, camera)
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort low
- Summary: Mercer can now build the crash, speedup and drift feedbacks without touching core cart scripts, `Leading Cart Base` or scenes. A relay reports each moment once, his `Cart Feedback` prefab holds the Inspector events, anchors and coloured placeholders, and each player's camera can shake and zoom on its own. Liang tested Steps 2 and 3 in Play Mode.
- Changed (branch `cl_feature_CartFeedbackHooks`):
  - Step 2 (acebeabf):
    - `LeadingCartBattleController`: `CartCrashInfo` (cause, players, hit point and direction, speed before the hit, carts lost), new `OnCrashed` and `OnCausedCrash` events. `OnBattleLost` and `LoseBattle()` unchanged.
    - `CartDriftController`: `OnDriftSideChanged`.
    - `LeadingCartFeedbackRelay` on the `Leading Cart Base` root: crash, caused crash, speedup, Cola boost and drift events, once per change.
    - New nested prefab `Prefabs/Cart Feedback/Cart Feedback` under the `Leading Cart Base` root: `CartFeedbackEvents` (Inspector events, Hit Anchor, rear tyre anchors), 8 temporary placeholders with a master Show Placeholders box and a Show box each.
  - Step 3 (3f3aaf9d):
    - `CameraManager`: per-player zoom offset handles (`AddZoomOffset`/`RemoveZoomOffset`) on top of the cart-count size, `ShakePlayerCamera`, scene-local `Instance`.
    - `PlayerCameraShake`: Cinemachine extension that `CameraManager` adds at runtime; no scene edits.
    - `PlayerScreenEffectMount` on `Cart Feedback/Screen Effects` (empty), for a UI effect in the player's Effects layer.
    - Removed the old `VFXs/SpeedUp_Vfx` (and its trail sound) and `CartSpeedupVFXController` from `Leading Cart Base`. Drift lines kept.
  - Step 4 (f20ac156): `Docs/Design/cart-feedback-guide-for-mercer.md` (short), `cart-feedback-guide-for-mercer-claude.md` (detailed, to copy as `CLAUDE.local.md`), `cart-feedback-hooks.md` updated, `CLAUDE.md` architecture line.
- Why:
  - Mercer's Claude should not edit core cart scripts. Hooks and placeholders first; he designs on top.
- Decisions:
  - Inspector events live in Mercer's prefab, not on `Leading Cart Base`, so his wiring never touches the base prefab.
  - `OnCausedCrash` sits on the battle controller, so a later gameplay reward (for example Hype for a block) can use it.
  - Drift effects go on the outer tyre: left drift shows on the rear right.
  - Cut for now: cut-chain feedback, post-processing effects, rumble, hit-stop.
  - Mercer's scripts go in `Assets/Scripts/CartFeedback/`.
- Open questions:
  - Mercer's art folder.
  - Delete the unused `CartSpeedupVFXController.cs`?
  - Nothing calls `CameraManager.SetPlayerCartCount`, so the cart-count zoom is not driven.
  - Merge `cl_feature_CartFeedbackHooks` into `cl_VGX_demo` (Liang).

## 2026-11-25 16:48 (UTC-7): Marmart Policies Step 6: stacking check, sound and announcer hooks
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: The last Policies step. Liang tested Round 3 with Blackout and Tomato Rain together in 2P and 4P; they work side by side. The reveal and each Policy now have empty Inspector hooks for sound, VFX and announcer lines.
- Changed (f1c0d686):
  - `PolicyRevealUnityEventRelay` on `Meta Game Controller/Policy Reveal`: hooks for reveal started, card revealed, collapse started and reveal finished, plus an optional Announcer Source that plays each Policy's Announcer Clip as its card flips.
  - `PolicyUnityEventRelay` on each Policy object under `Meta Game Controller/Marmart Policies` (Cart Over-stock, Blackout, Tomato Rain): its card revealed, Round started, Round ended, and named cue hooks. Blackout cues: `lights-warning`, `lights-out`, `lights-on`. Tomato Rain cues: `rain-warning`, `rain-start`, `rain-end`.
  - `PolicyRevealStage.WasCancelled`: "reveal finished" is not called after a skip, load or teardown.
  - `Docs/Design/marmart-policies.md`: Hooks section.
- Why:
  - Liang wires sounds in the Inspector, the same way as other SFX (`SfxManager.PlaySFX`). The planned announcer system can subscribe to `MarmartPolicyDirector` and `PolicyRevealStage` in code instead.
- Decisions:
  - In-Round reminder: the compact banners stay through the Round and fade out at its end.
  - The hooks fire only on a real Round end or a finished reveal, so teardown never calls sound targets that may be gone.
  - Editor writes to `Camera P1` (and `Camera P2`) in Gameplay Scene 2P are discarded on sight.
- Open questions:
  - The random Policy pool is not built; "Use Fixed Schedule" stays on.
  - More Policies (Private Checkout, Hot Potato, Golden Burger, Absolute Chaos) are held for later.

## 2026-11-25 11:25 (UTC-7): Marmart Policies Steps 4-5: Blackout and Tomato Rain
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: Round 3's two Policies work. Blackout darkens each view in short windows, except a lit circle around the player's own cart, with a setting per HUD part. Tomato Rain marks a red circle near the players and rains Tomatoes into it. Liang tested both in 2P and 4P.
- Changed:
  - Step 4 (c4815cbf):
    - `BlackoutPolicyEffect`: random windows with a three-blink warning. Liang's tuning: first window 15 to 25 s after "GO", windows 7 to 15 s, gaps 20 to 50 s, lit radius 7 m.
    - `PlayerViewDarkness` on `Game UIs/Player View Darkness`: per-player handles, each with a strength, a lit radius and `DarknessHudRules`.
    - `PlayerDarknessView`: a Shapes drawer in each player camera.
    - `HudShapes` has three passes: normal HUD, darkness, and On Top HUD.
    - HUD While Dark: Covered, Hidden or On Top for each part (rival pointers, timer and leaderboard, rings, action bar, Policy banners). The action bar and banners fade through `PlayerViewDarkness.CanvasAlpha`. Both scenes: pointers Hidden, everything else On Top.
  - Step 5 (36359e42):
    - `TomatoRainPolicyEffect` launches the normal Tomato item through the new `PowerupProjectilePool.TryLaunch`, with owner 0.
    - Liang's tuning: 8 m radius, 3 s fill, 2.5 s rain at 10 drops per second, gaps 12 to 20 s.
    - `TomatoRainZoneRenderer` draws the circle.
    - Both Policies are on `Meta Game Controller/Marmart Policies` in Gameplay Scene 2P and 4P.
- Why:
  - HUD on top of the darkness needs the darkness drawn in the camera; a canvas overlay always draws over Shapes.
  - Reusing the Tomato item gives the normal hit, splat and splash with no copies.
- Decisions:
  - The darkness moved from a canvas overlay to the camera. The first canvas version and its shader were dropped before commit.
  - One dropdown per HUD part replaced the two toggle groups first asked for, so "hide" and "draw on top" cannot both be on.
  - An E.M.P. Sample later adds darkness handles for everyone but its user; per HUD part the stricter setting wins.
  - The Tomato Rain circle draws before transparent effects. The Tomato splash materials `GlowExplosion_TomatoVFX` and `Drops_TomatoVFX` write depth and cut it into squares otherwise.
  - Editor writes to `Camera P2` in Gameplay Scene 2P are discarded on sight, with no need to ask.
- Open questions:
  - Next: Step 6. Check Round 3 with both Policies together, add sound and announcer hooks, and decide the in-Round reminder (compact banners stay on trial).
  - The projectile pool and lifecycle logs write one line per landed drop (about 25 per rain).
  - Should the two Tomato splash materials stop writing depth? That is art's call.

## 2026-11-24 01:35 (UTC-7): Marmart Policies Steps 1-3, pre-round HUD hide, card polish
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: Policies have a core, a fixed schedule and their first effect (Cart Over-stock in Round 2). Each Round with Policies opens with a reveal in every view, and the Policies then stay as top-left banner cards. The player HUD is hidden until "GO". Prismatic cards got a colour-band rim. Liang tested each step in Play Mode.
- Changed:
  - Step 2 (5eeda4cd):
    - `PolicyDefinition` (name, tier, description, icon and announcer slots) and `PolicyRoundSource`, with `PolicySchedule` as the fixed source.
    - `MarmartPolicyDirector` on `Meta Game Controller/Marmart Policies`, with one `PolicyEffect` child per Policy.
    - `CartOverstockPolicyEffect` (restocks x1.5) through a budget handle on `CartRestockSpawner`.
    - New events `GameTimeManager.OnMatchStarting` and `MetaRoundController.LoadStarted`.
    - Assets in `SO_Variables/Policies`.
  - Step 3 (4366f165):
    - `PolicyRevealStage`, the first pre-round stage: the cards flip one by one, then collapse into the banners.
    - `PolicyRevealPresenter`/`View`, `PolicyCardView` (its own copy of the pick card's flip), `PolicyBannerPresenter`/`View`/`CardView`, `PolicyUIProfile`; prefabs in `Prefabs/UI/Policies`.
    - Banners: compact (icon slot and a one-line scrolling name) during the pick and during the Round, full during the title and countdown.
    - `MetaRoundController.PreRoundStageBegan`.
    - `PlayerHudVisibility` (per-player hide handles) hides the player HUD from load until the match starts; a check in the six Shapes drawers and the Player Action Bar.
  - Card polish (3383f7ce):
    - `UIRimGradient` gives the Prismatic rim, glow and ready ring a pastel colour band that flows while the card is selected.
    - `AbilityTierStyleProfile` Prismatic entry is now `PrismaticCardStyle` (Rim Colors, Body, Inner Line, Select Glow).
    - Gold select glow is golden (`ActionBarCardStyle.selectGlow`).
    - Shine: width 20, sweep 0.3 s.
    - Liang's tuning: U-shape Magnet is Prismatic; Sample Pool weights R2 Silver 50 / Gold 50, R3 Silver 10 / Gold 50 / Prismatic 40.
- Why: Policies are the next meta feature: shared rules that change where players go. The reveal comes before the pick so players choose knowing the Round. A HUD drawn through the pre-round cluttered the reveal, pick and countdown. A flat purple Prismatic read as weaker than Gold.
- Decisions:
  - The fixed schedule for now (Round 2 Cart Over-stock; Round 3 Blackout and Tomato Rain). A "Use Fixed Schedule" toggle leaves room for a random pool by tier, like the Sample Pool.
  - Policies have a tier (the Sample tiers) and no kind.
  - Policies start right before the match flow starts, so the first restock already counts.
  - Every exit stops them: Round end, a failed start, any load (F1 to F4, next Round) and teardown.
  - The tutorial gets no Policies.
  - Compact banners during the pick, because full ones do not fit beside the pick header. Keeping them compact through the Round is on trial ("Keep Compact During Round").
  - The audit session routed the card polish here, as its own commit.
  - The Prismatic profile entry changed type at Liang's request; Body and Inner Line carried over by name.
- Open questions:
  - Next: Step 4 Blackout (warning before a window? the gap between windows), Step 5 Tomato Rain, Step 6 stacking check, hooks and the in-Round reminder decision.
  - Policy icons do not exist yet.
  - Saving Gameplay Scene 2P keeps writing Cinemachine `Camera P2` values; they were left out of the commits each time.

## 2026-11-23 05:43 (UTC-7): Sample pool rule, Item folders, Upgrade kind; Ability Samples paused
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: Housekeeping after the pick screen. The Ability Samples session pauses here; it can return for more Samples before the demo.
- Changed:
  - Pool rule (cd73a639): "No Baseline With Its Upgrade", on. A hand never holds a supply and its own upgrade (Tomato supply with Rolling Tomato).
  - Folders (09c18cc9): `SO_Variables/Items` has one folder per item with its use, effects and variants; the base effects moved out of `SO_Variables/Powerup`. Liang renamed the Sample files by kind (`Supply_`, `Upgrade_`, `Gadget_`), Cola to "Cola with Mentos", and the card names and descriptions.
  - Kind rename (73852c41): `AbilitySampleKind.Adjective` is now `Upgrade`.
- Why: A supply next to its upgrade wastes a card. Item parts were spread over two folders.
- Decisions: every item folder keeps its own use asset, also Instant Use.
- Open questions: before the booth, see the 04:46 entry (Magnet timings, Debug Starting Samples, 4P Match Flow test profile); Gameplay Scene 2P has the pick's Debug Mode on (uncommitted).

## 2026-11-23 04:46 (UTC-7): Ability Samples Steps 9-10, card polish, pick screen, pre-round shade
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: The first Ability Sample set is complete. Before Rounds 2 and 3 every player gets three Sample cards that flip over, picks one, and plays the Round with it. The action bar cards got their polish and system sound hooks. Liang tested each step in 2P and 4P.
- Changed:
  - Card polish (19373a93): rim, body, outline and glow, radial cooldown wipe, tier motion (Gold shine, Prismatic colours, Unique pulse); new `UIVertexGradient`; placeholder card sprites in `2D Arts/Player Action Bar/`.
  - Step 9 (c386325d): `PlayerItemSfxRelay` on `Chain of Carts Base`: powerup collected, item equipped, swapped, swap failed, Ability ready. `PlayerItemHand.OnSwapPressed`.
  - Step 10a (14d4a5be): `MetaRoundController` runs Pre-Round Stages (`PreRoundStage`) before the Round title. `AbilitySamplePickController` on `Meta Game Controller/Ability Sample Pick` deals, reveals, takes input, times and sets the Sample. `AbilitySamplePool` asset with tier weights per Round. Menu input from the UI map through `CartControlScript` (`OnMenuHorizontalStep`, `OnMenuSubmitPressed`).
  - Tier styles (7337e718): shared `Ability Tier Styles` asset for the bar and the pick.
  - Step 10b-c (ae1e5288): `AbilityPickPresenter`, `AbilityPickView`, `AbilityPickCardView`, `AbilityPickProfile`; prefabs `Ability Pick` and `Ability Pick Card`; flip, pop and one tier motion on reveal; tier motion only on the highlighted card; `AbilityPickSfxRelay`; Sample Description and Card Icon fields.
  - Pre-round shade (df873be4): `PreRoundShadeView` darkens every view while any pre-round stage runs (`PreRoundStagesStarted` / `PreRoundStagesEnded`).
- Why: The demo needs a visible, exciting moment between Rounds where each player chooses their Sample. The stage list and the shade let the Policy pop and Section reveal plug in later without reopening the Round controller.
- Decisions:
  - Each card rolls its tier with that Round's weights (Round 2 Silver 60 / Gold 40, Round 3 Silver 30 / Gold 70). Three different Samples per hand; players may get the same ones. The "at most one Baseline" pity rule is a toggle, off.
  - 20 s to pick after the last reveal; the highlighted card is picked at 0. Once all have picked: hold 3 s and skip the rest. The Sample is set when the pick ends.
  - Pick Debug Mode: 99999 s and F5 (or "Deal New Cards") deals new cards.
  - Header "FREE SAMPLES!" / "One per customer". Cooldown shown as text.
  - One generic reveal sound, fired per flip in each view (stacks in 4P). Try Reveal Once Per Flip if it sounds bad.
  - Input reads the UI map, so the input asset did not change.
- Open questions:
  - Before the booth: U-shape Magnet back to 45 s / 10 s (its card reads "Cooldown 1s"); clear the Debug Starting Samples (Base Tomato Supply, P1 U-shape Magnet, P2 Ice Cube Supply); reset 4P Match Flow Round Profiles[0] (MatchFlowProfile_ShortForTest).
  - Uncommitted: Liang's PlayerActionBarProfile 2P offset/scale; Cinemachine camera values in 2P.
  - The Magnet icon is the Fan placeholder and has no own sound. Unique-once-per-Match is not built.
  - The GDD Policy table still uses the old tier names.

## 2026-11-22 19:24 (UTC-7): Ability Samples Steps 4-8, cart outside forces, Silver/Gold tiers
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: The first Ability Sample set is playable and shown in a new Player Action Bar: Tomato, Ice Cube and Cola supply, Really Really Cold Ice Cube, Rolling Tomato and the U-shape Magnet. A side quest gave leading carts one entry point for outside forces. The tiers are now Silver, Gold, Prismatic, Unique. Liang tested each step.
- Changed:
  - Step 4 (9ead82be): Ice Cube supply and Cola supply Samples (Baseline). No code.
  - Step 5 (f8465bf3): Really Really Cold Ice Cube and the Adjective passive. `IceCubeEffect` can stay until triggered, with an optional per-player cap; `AbilitySampleDefinition.Upgrades Map Item` swaps the player's map pickups through a hand handle.
  - Step 6 (ff4d4d92): Rolling Tomato. `ProjectileRollEffect` rolls a landed item until it hits a cart or a wall. Tomato self-hit (`HitsThrower`, Blinds Thrower on).
  - Step 7 (75e7e5b3): U-shape Magnet. `ConeItemUse` (aimed cone) and `MagnetPullEffect` + `MagnetPullEffectSystem`, which pull loose carts with a clear line to the player.
  - Side quest (0c2e6ac0): overspeed settle (`LeadingCartBehaviour`, `CartMovementProfile`); new `LeadingCartExternalForces` on Leading Cart Base; the Magnet also pulls rival leading carts. New `cart-movement.md`.
  - Step 8 (6c8e7360): Player Action Bar. The held-powerup HUD became `PlayerActionBarPresenter` + `PlayerActionBarProfile` (renamed, same GUIDs), with new `PlayerActionBarView` and `ActionBarCardView`, prefabs `Player Action Bar Base` + P1-P4 variants, and the profile asset in `SO_Variables/Player HUD`. LB and the swap arrow imported as Sprites.
  - Tiers (b6bc5b9e): `AbilitySampleTier` is Silver, Gold, Prismatic, Unique; the Sample assets moved with it (supplies Silver; Rolling Tomato, Really Really Cold Ice Cube, Magnet Gold). `ability-samples.md` and `GDD_v4.md` updated.
  - Magnet cone (f51bd45d): 45° instead of 70°.
- Why: The first set covers all three kinds (Baseline, Adjective, Gadget) for the demo. Outside forces need one place that respects the cart's speed rules. The bar must show both slots and the Ability cooldown. A flat purple frame did not read as prismatic.
- Decisions:
  - A pulled leading cart is never dragged backward, only slowed to 3 m/s and slid sideways; backward pulls folded the chain into a self-crash. Kept as the current Magnet design.
  - Every outside force on a leading cart goes through `LeadingCartExternalForces`.
  - Action bar: fixed slots; the equipped card is larger and alone shows prompts; the LB swap hint shows only when both are loaded; the Ability card shows whenever a Sample is held; an empty Powerup slot is a faint frame; the bar hides with neither. Base prefab plus per-player variants for later player colours.
  - Silver = baselines and stat-only adjectives, Gold = behaviour changes, Prismatic unused until it has a moving colourful look, Unique dark red.
- Open questions:
  - Before the booth: restore the U-shape Magnet Sample to 45 s / 10 s (test values 1 / 1) and clear the Debug Starting Samples (Base Tomato Supply, P1 U-shape Magnet, P2 Ice Cube Supply).
  - The Magnet icon is the Fan placeholder.
  - The GDD Policy table still uses the old tier names.
  - Next: card polish, then Step 9 (pick screen).

## 2026-11-21 16:03 (UTC-7): Item library and hand (R1-R3); Ability core (Step 3)
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: Map powerups now run on a shared Item library and a per-player hand, and `PowerupId` is gone. On top of that, the Ability core: two hand slots, LB swap, Sample charge and cooldown. Liang tested each step; map powerups behave as before.
- Changed:
  - R1 (0531f369): `PlayerPowerupController` became `PlayerItemHand` in `Scripts/Items/` (same GUID). The blockers and the use check live on the hand.
  - R2a (8919918a): Item types (`ItemDefinition`, `ThrowItemUse`, `InstantItemUse`, `ItemEffectDefinition`, `ItemLibrary`) and Item assets in `SO_Variables/Items`. The Tomato, Ice and Cola profiles became effect parts (`TomatoBlindEffect`, `IceCubeEffect`, `ColaBoostEffect`).
  - R2b (8cd263d3): aim, launcher, projectile pool and the three effect systems read the equipped Item and its parts. The scene effect profiles were removed.
  - R3 (47a1b0c7): pickups, spawner, random pool, visual catalog, HUD profile and event relays use Items. Data migrated in the four build scenes and the pickup prefab variants. `PowerupId.cs` deleted with its `.meta`. The scene saves also kept Camera P2 edit-mode values in Gameplay Scene 2P and three empty Round Profile slots in the other three scenes.
  - Liang's test setup (af354d3b): Gameplay Scene 2P values for easier Ability testing (a random map slot cooldown of 1 s, the Round profile).
  - Step 3 (df7a3316): `SwapItem` input action (LB, keyboard R) and `CartControlScript.OnSwapItemPressed`; map and ability slots and swap on the hand; new `AbilitySampleDefinition`, `PlayerAbilityController` and the `Tomato Supply` asset. The controller sits on `Chain of Carts Base` with Debug Starting Sample = Tomato Supply.
- Why: Powerups and Abilities give the same things from different sources. One library and one hand keep the Ability code out of the map powerup code and let variants reuse parts.
- Decisions:
  - The term is "Item".
  - Each duration effect decides whether it blocks the other slot (4f861d8d). Cola does not.
  - The slot loaded last is equipped; when it empties, the other one is. LB swaps when both are loaded, also while use is blocked.
  - A charge counts only while the match is playing, and the cooldown starts when the charge is used. Tomato supply: first charge 10 s, cooldown 20 s.
  - The held-item HUD shows the map slot only until the Ability HUD step.
- Open questions:
  - Clear the Debug Starting Sample on `Chain of Carts Base` before the booth build.
  - Deferred renames (such as the serialized `playerPowerupController` field) are listed in `item-library.md`.

## 2026-11-21 05:14 (UTC-7): Ability Samples plan; Item library and hand before the Abilities
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh. The first code read was done with Claude Fable 5.2 (`claude-fable-5-2`).
- Summary: Read the live powerup system (code, the 2P/4P/tutorial scene setup and the cart prefabs) for Ability Samples Step 1. Agreed to refactor it into a shared Item library and a per-player hand before any Ability code. No project code changed.
- Changed:
  - New `Docs/Design/item-library.md`: terms, layers, the Item asset shape, variants, the passive, the hand, refactor steps R1-R3 and risks.
  - `Docs/Design/ability-samples.md`: Item/Powerup terms, swap on LB, revised 9-step build order, Open list updated.
- Why: `PowerupId` means both "what the player holds" and "what the map hands out", per-item data is spread over several profiles keyed by it, and the blockers sit on the map-slot controller although they describe the player. Abilities should not reach into the map powerup code; both sources should point at one library.
- Decisions:
  - Terms: Item = what a player holds and uses; Powerup = a map pickup that gives an Item; Ability Sample = gives an Item on a charge. "Product" is not a code term.
  - New per-player hand (`PlayerItemHand`, proposed): equipped Item, swap, LT, aim permission and the blockers.
  - Item assets are built from one use part (throw, instant, cone) and a list of effect parts; each scene system handles only Items with its effect. A variant (Rolling Tomato, Really Really Cold Ice Cube) is its own asset that reuses the base Item's parts.
  - Adjective passive = an Item replacement on that player's map pickups.
  - Swap on LB, as a new action in the input asset. LT fires both slots; un-aimed Items fire at once.
  - R1 (hand), R2 (Item library), R3 (map side on Items, `PowerupId` retired) all come before the Ability steps; each keeps today's behaviour and is tested with map Items.
  - The Ability HUD and the powerup icon changes are their own later step, on Liang's instructions.
- Open questions:
  - Rolling Tomato: the whole volley rolls, or one big tomato?
  - R1-R3 plus six Samples, the HUD and the pick screen before the content freeze (about 2026-12-02) is tight.
  - Gameplay Scene Tutorial 4P setup not checked yet; check in R1.

## 2026-11-20 05:22 (UTC-7): Per-Round flow profiles; Round spine code complete
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: Each Round can now have its own length. With that, the Round spine (Match data and Round loop) is code-complete: Steps 1 to 3 plus per-Round profiles. Step 4 and the look polish come later.
- Changed:
  - `MatchFlowDirector` (fbc3ec40): new Round Profiles slots (Round 1, 2, 3). In Awake the director swaps in the Round's profile before anything reads it, so the timer, session guide and debug HUD follow. An empty slot uses Profile; with no slots assigned nothing changes. It logs which profile each Round uses. Tested in 4P (short, fallback 400 s, short); the scene was restored afterwards.
  - `round-spine-plan.md`: Step 4 rewritten for per-Round lengths; new "Later: look and polish" list.
  - Liang's test setup in Gameplay Scene 2P (82c725ee): Profile = `MatchFlowProfile_ShortForTest`, Round 3 slot = `MatchFlowProfile_2Players`.
- Why: Liang wants Rounds to grow longer (about 2:00, 3:00, 5:00) rather than all being the same length.
- Decisions:
  - Per-Round profiles live on `MatchFlowDirector`, since a flow profile is a Round's level design (its loot sessions already name the zones).
  - Step 4 (Round profile design, booth toggle, timing) is deferred until the more important features are done.
  - This work session stays open: Liang will come back to it to finish the look of the Round banners, the final screen and the 4P retune.
- Open questions:
  - At 2:00 + 3:00 + 5:00, plus about 20 s per Round outside play, the Match is about 11 min. With the tutorial and the menu that is close to the top of the 12 to 15 minute budget.

## 2026-11-20 04:27 (UTC-7): Round spine Step 3, Round results and end of Match
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: A Match now plays end to end on screen. Rounds fade between loads, every player sees who won each Round and the Match Points, and after Round 3 each player gets their own rank line. F4 leaves to the main menu. Liang tested both parts.
- Changed:
  - 3a (b31d987c):
    - `MetaRoundController`: every gameplay-scene load fades in; every load it starts (next Round, F1/F2/F3) fades out first. Fades advance at most 1/30 s per frame so the slow first frames after a load can't skip them.
    - New F4: fade out, clear Match data, end `GMode`, load MainMenu.
    - New `ScreenFadeView` on `Game UIs/Screen Fade` (2P and 4P scenes), drawing on the full-screen canvas root.
  - 3b (c5dbfb20):
    - `MetaRoundController`: `RoundResultShown` and `MatchResultShown` events; Round winners, Match Points after the Round (stored once, so the fade can't double-count), Match winners and dense ranks.
    - New `RoundResultView` on `Game UIs/Round Result`: per-player UniText title and detail labels on the Banner layer, built like the Round start banner.
    - New `RoundResultTextProfile` asset with every result text and rank line, editable in the Inspector; new `Round Result Title` and `Round Result Detail` label prefabs.
  - Liang added `MatchFlowProfile_ShortForTest` (0ae557ae): about 2 s per Round, a full Match in under 30 s.
  - `ui-tuning.md` lists the result banner and fade settings; `round-spine-plan.md` marks Step 3 done.
- Why: the booth needs a complete 3-Round Match with clear results and a clean exit for staff.
- Decisions:
  - Result banner per player view, in the lower part of the view; winners see "YOU WIN" or "YOU SHARE", others see the winners' names in player colours.
  - After Round 3 each player gets a rank line (winner, tied 1st, 2nd, 3rd, 4th, no winner); ties share a rank (1, 1, 2), like the podium. Lines are playful and shop-themed, and Liang can edit them in one asset.
  - Plain numbers for Match Points for now; game title and QR link on the final screen wait for art.
  - F4 works any time in a gameplay scene, keyboard only.
- Open questions:
  - With tall score towers, the result title can sit over them; move it in the prefab if needed.
  - QuickOutline logs errors on two meshes ('Box299', 'Object124') without Read/Write enabled (unrelated, seen in a long test run).
  - Still open from Step 2: the deferred 4P retune and a 4K check in a real booth build.

## 2026-11-20 03:12 (UTC-7): UI foundation 2e-2j; Round spine Step 2 closed
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: Finished the UI foundation. The Round banner and pre-round countdown were added. Every Shapes HUD drawer now uses one toolkit, the UI scale and the view service. HUD player binding lives in one place, and 2P/4P values live in each widget's profile. Checked at 1080p and 4K in all four gameplay scenes. Liang tested each sub-step.
- Changed:
  - 2e: UniText global style preset `Assets/Fonts/UniText/Marmart Text Styles.asset`, set in `UniTextSettings`. No custom font yet (OS font).
  - 2f:
    - `MetaRoundController` pre-round: "ROUND N" ("FINAL ROUND"), 3-2-1, "SHOP!", in unscaled time, with events.
    - `GameTimeManager.TakeOverMatchStart` and `PrepareForSceneLoad`.
    - New `RoundBannerView` and `Round Banner Label.prefab` on each player's banner layer.
    - Player cameras ignore time scale (Liang).
  - 2g: `HudShapes` toolkit and `PlayerIdentityProfile` (player colours and labels). The pointer, marker and aim drawers were migrated.
  - 2h: The session guide and viewport overlay were migrated. 4P dividers fixed (one draw command per strip) and `Bar_tempfix` removed. Liang retuned the overlay's master scale and root offset.
  - 2i:
    - World HUD drawer migrated: UI scale, toolkit, no runtime state on its profile. P4's hype fill now animates.
    - New `PlayerHUDAnchor` on `Leading Cart Base/HUDWorldAnchor` registers each cart with `PlayerWorldHUDSystem`. Tag polling and the HUD camera map were removed.
    - The three HUD adapters read the player from `SnakeCartManager`.
  - 2j:
    - The world HUD, pointer and marker 2P/4P factors moved from `MatchSceneModeProfile` into their own profiles. `MatchSceneModeProfile` keeps cameras only.
    - Stale serialized fields were removed from the build scenes and chain prefabs.
    - New `Docs/Design/ui-tuning.md` (where each UI value lives).
- Why: one consistent UI base (scale, views, binding, profiles) before Step 3's result banner and the meta features.
- Decisions:
  - The leaderboard keeps its own colour palette; other single-colour UI uses `PlayerIdentityProfile`.
  - Each widget's profile holds its 2P/4P values; drawers get the view count from `PlayerViewService`.
  - `SnakeCartManager` owns the player number; UI never searches tags or object names.
  - Shapes pitfall: back-to-back flat rectangles in one draw command don't render. Give each its own command.
  - The final retune was deferred by Liang.
- Open questions:
  - Deferred 4P layout items: the guide arrow over the cart ring, the power-up icon over the "B to Reverse" prompt, timer and leaderboard contrast over the dark area outside the map, the results leaderboard against the top edge.
  - A 4K check in a real exclusive-fullscreen build on the booth monitor.
  - The UniText display font is still not chosen.
  - Older: `LevelGreyBoxScene` missing script; Bakery missing-script warning.

## 2026-11-19 03:00 (UTC-7): UI foundation 2a-2d: views service, dead UI removed, one canvas
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: Built the base of the new UI system: one service that knows each player's view and the UI scale, and one canvas with a clipped box per player. The power-up HUD, Tomato splat and tutorial hints now use it. Dead UI was removed. Liang tested each step in the editor.
- Changed:
  - 2a: `Docs/Design/ui-architecture.md` (rules and migration table); `round-spine-plan.md` Step 2 split into 2a-2j; CLAUDE.md points to the doc.
  - 2b: new `PlayerViewService` (cameras, viewport rects, `UiScale`, player count, `LayoutChanged`) on `Match Load` in all four gameplay scenes; `MatchSceneModeController` feeds it.
  - 2c:
    - `Leading Cart Base.prefab` lost its inactive old UI Canvas (CartUISwitcher, 2 CartControlPromptManager, 2 old PowerupUIController) and the inactive Grabber and Bowling Ball children.
    - Unused overrides were removed from Leading Cart P1/P2 and the scenes.
    - Dead HUD code was removed from `GameTimeManager`, and `WorldAnchorUIFollower` was deleted.
  - 2d:
    - New `ViewportCanvasSystem` on `Game UIs/Viewport Canvas System`: one overlay canvas scaled from 1920x1080 (Expand), a clipped root per player with Effects/HUD/Banner layers, and a full-screen root.
    - Power-up and Tomato presenters use it; `PowerupViewportCanvasSystem` was deleted.
    - Tutorial hints build on each player's HUD layer (hard-coded rects and the `HintsOverlay` canvas components removed).
    - `PowerupHudProfile`: 2P held icon lowered (300 to 150), 4P layout scaled to about 56%.
- Why: a stable UI base before the Round banner, Ability pick and Policy UI; editor and build now match for canvas UI.
- Decisions:
  - Never commit or push without Liang's OK for that commit. Before a CLI edit, the target files must have no uncommitted changes. Reports name every editor change (scene, GameObject, component, fields, assets). CLAUDE.md and memory updated.
  - Scene and prefab cleanups run as one-off CLI editor scripts with a read-only report first.
  - Canvas structure is built at runtime; presenters own their widgets; profiles hold look and layout.
  - The scripts used by old prefabs and test scenes (CartControlPromptManager, CartUISwitcher, PowerupUIController) were kept.
- Open questions:
  - `LevelGreyBoxScene` (test scene) now has a missing `PowerupViewportCanvasSystem` script.
  - `!ftraceLightmaps` (Bakery) has a missing script in the gameplay scenes (older issue).
  - Possible leftovers on the cart: inactive Drill, Tomato, MushRoom and SimpleCrown.
  - Display font for UniText (2e).

## 2026-11-18 02:25 (UTC-7): UI architecture review; Step 2 expanded into a UI foundation
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: Reviewed every live UI/HUD system, Shapes 4.6, UniText 3.5 and the render setup, and ran Gameplay Scene 2P once in Play Mode. Agreed a long-term UI direction and expanded Step 2 to rebuild the HUD on it. No project code changed.
- Findings:
  - All six live Shapes drawers (world HUD, viewport overlay, pointers, markers, session guide, aim) size everything in fixed screen pixels. Builds run at native resolution, so the HUD shrinks on bigger screens: the cart ring is 36% of viewport height in the 1348x759 editor view, 25% at 1080p, 12.5% at 4K.
  - The power-up canvas keeps its CanvasScaler at Constant Pixel Size.
  - Helper code is copied across the drawers; "2P or 4P" is decided in about eight places; player colours live in three profiles; four HUD profiles hold runtime values on shared assets; 4P scenes draw the divider twice (`Bar_tempfix`).
  - UniText needs a Canvas (or its own world-text batcher), has no console support, and is not used in any scene yet. It comes from the Asset Store.
- Decisions:
  - Two layers. Shapes for procedural HUD (meters, rings, bars, pointers, aim, timer, leaderboard), treated as prototype UI until the art direction is settled. A per-player canvas with UniText for art, real text, cards, results and menus. A widget lives in one layer.
  - Draw order: world, Shapes HUD inside each camera, per-player canvas, full-screen canvas.
  - One reference resolution, 1920x1080; scale = min(width/1920, height/1080) for Shapes and every CanvasScaler. Tune with a fixed 1920x1080 Game view.
  - One `PlayerViewService` for cameras, viewport rects, UI scale and player count, with views separate from players.
  - Profiles hold style only. One player-identity profile. Presentation animations use real time. `GameTimeManager` owns game time.
  - The Round banner is canvas + UniText.
  - Step 2 now runs as 2a-2j: docs, view service, dead-UI removal, viewport canvas, UniText setup, Round banner, Shapes toolkit and the three small drawers, session guide and overlay, player world HUD, final retune. Each sub-step stops for testing.
  - Standing OK for this work: Play Mode for before/after HUD captures, and scene/prefab edits through the CLI after a commit.
- Out of scope: spawn-time player tags, results cameras, keyboard aim from screen centre, a one-view layout for online.
- Open questions: display font for UniText (CarterOne or Kids Magazine); the schedule impact on the remaining meta features (about 6-9 days for Step 2).

## 2026-11-17 02:46 (UTC-7): Round spine Step 1, Match data and Round loop
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort xhigh
- Summary: A Match now runs as 3 Rounds, one gameplay-scene reload each, with Match Points kept across loads. Console logs only, no UI. Liang tested it in Play Mode.
- Changed:
  - New `Assets/Scripts/Meta/MatchSession.cs` (static Match data: Round number, Match Points, banked value per Round) and `MetaRoundController.cs` (scene-local Round loop; staff keys F1 Restart Match, F2 Restart Round, F3 Skip Round).
  - `MainMenuSessionReset`: clears Match data.
  - `GameplayDebugger`: keyboard R removed; F2 is the only reload key.
  - `PlayerPowerupController.OnDisable`: Unity null check instead of `?.`. Fixes the `PowerupCartTarget` MissingReferenceException seen on most scene loads (an older teardown-order bug).
  - Gameplay Scene 2P and 4P: a Meta Game Controller object with `MetaRoundController` (set up by Liang).
  - `meta-round-flow.md`: R removed, load time filled in.
- Why: Step 1 of `round-spine-plan.md`; proves reload-per-Round before any UI.
- Decisions:
  - Round 3 is never saved to Match data (no next load); F2 after the Match result replays Round 3.
  - F3 does nothing in Round 3.
  - Match winners: ties share; nobody wins at 0 Match Points (confirm in Step 3).
  - Return to menu stays the gamepad hold Y (3 s) until F4 in Step 3.
  - Branch `cl_feature_MetaGameRoundSpine`. The architecture audit session now coordinates the meta-game work; Step 2 continues in this session.
- Tested by Liang: F1, F2, F3, a Round commit with the right Match Points, pad hold Y to the menu. Load time 0.5-0.8 s (Editor, 2P).
- Open questions: the Console log shows 2P runs only, so 4P and pad order after loads are not confirmed there.

## 2026-11-16 16:50 (UTC-7): Unity CLI installed and smoke-tested
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort high
- Summary: Added the Unity CLI and Pipeline package so Claude Code can read the open Editor; added usage rules to `CLAUDE.md`.
- Changed: `Packages/manifest.json` and `packages-lock.json` (`com.unity.pipeline` 1.0.0, pushed in `056a9f01`); `CLAUDE.md` (one Tech line, one usage rule). Unity CLI 1.0.1 and Unity's skills are installed on Liang's machine, outside the repo.
- Why: Unity deprecated its in-Editor MCP server; the CLI is the current official route for agents.
- Smoke test (read-only) passed on 6000.0.84f1: command list, Console (0 errors, 27 warnings, compile OK), hierarchy of Gameplay Scene 4P. Play Mode and editing commands were not tested.
- Decisions: reading is free; Play Mode and any edit need approval, with a commit first; no `eval` changes without approval; never read a whole scene hierarchy (about 1 MB).
- Also: `round-spine-plan.md` and its four defaults were accepted; the flow doc now says "no snapshot".
- Open questions: does the CLI behave in Play Mode and for edits; the 14 CLAUDE.md corrections from the audit are still not applied.

## 2026-11-15 20:10 (UTC-7): Architecture audit, Nov plan review, meta Round flow
- Model: Claude Fable 5.2 (`claude-fable-5-2`), effort high
- Summary: Read-only audit and plan review for the Dec 5 demo; agreed the 3-Round flow; drafted the Round spine code plan.
- Changed: new `Docs/Design/architecture-audit.md`, `nov-plan-review.md` (decisions in section 8), `meta-round-flow.md`, `round-spine-plan.md` (draft, not approved). New project skills in `.claude/skills/`: `grill-me`, `grilling`, `simple-english` (typed by hand to turn on). No code, scene or prefab changes. Nothing committed.
- Why: the code assumes one match per scene load and has no reset path, so the Round model had to be chosen before any meta feature.
- Decisions:
  - Demo: Dec 5, attended booth at Vancouver Game Expo, 12 to 15 minutes per group including the tutorial.
  - One Round is one reload of the gameplay scene. Plain static Match data survives the loads. Nothing else carries over.
  - Phases per Round map to the existing PreGame, Playing, PostGame.
  - 3 fixed Rounds. Most Match Points wins, no tiebreaker, ties share the win. Banked value is tracked for display only.
  - Round 1 has no Ability and no Policy. One Ability slot, replaced each Round. One Policy for the demo; Policies may stack later.
  - Ability pick is simultaneous with a timeout; Policy pop is on a fixed timer.
  - Staff controls are keyboard only: Restart Match, Restart Round, Skip Round. The final screen leaves on staff input.
  - Core loop rules (self-collision, own-cart cut, vulnerable rule, 15 s expiry) are intended and stay.
  - Tutorial rebuild is wanted, after the meta game is playable.
- Open questions:
  - Approval of `round-spine-plan.md` and its four decisions.
  - Load time between Rounds (not measured), music across loads, pad order across loads.
  - Which Sections open in which Round, the Ability Sample pool, Policies beyond Blackout.
  - Emergency Cart Delivery: Ability or automatic system.
  - The 14 CLAUDE.md corrections listed in the audit are not applied.

## 2026-11-14 16:16 (UTC-7): DevLog format
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort high
- Summary: Added timestamp, model/effort and summary lines to every entry; newest entries now go on top.
- Rewrote the two earlier entries once, with approval, to add the new header fields, and reversed the entry order. Updated the DevLog rule in `CLAUDE.md`.

## 2026-11-14 16:13 (UTC-7): Follow-up on open questions
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort high
- Summary: Answered the MercerMade and debugger questions.
- `ImportedAssests/MercerMade` is team-made art; treat it like imported assets (do not edit). Added to the CLAUDE.md plugin list.
- Debug helpers (`Debuggers.cs` vs `GameplayDebugger`) will be updated later; no change now.

## 2026-11-14 16:04 (UTC-7): Codebase audit and CLAUDE.md correction
- Model: Claude Opus 5.5 (`claude-opus-5-5`), effort high
- Summary: Audited scripts and build scenes; rewrote CLAUDE.md to match the real code.
- Changed: `CLAUDE.md` (architecture map, tech notes, new Project layout and Legacy code sections). Created this log. No code, scene or prefab changes.
- Why: CLAUDE.md was written from older notes. Read-only audit of `Assets/Scripts/` plus a reference scan of the 5 build scenes: 140 of 247 project scripts are reachable from them.
- Decisions (confirmed in review):
  - `MapEventManager` / `MapEvents/` is obsolete; its design now lives in MatchFlowDirector + MatchFlowProfile.
  - Team battle is not wanted; only 2P and 4P. `teamBattle4P` references to be removed later.
  - `MatchBalanceManager` cart assist is abandoned; there is no comeback system now.
  - Live leaderboard is the Shapes `MatchViewportOverlay*`; `LeaderboardUIs/` is obsolete.
  - Old power-up system is unused. New system sits on the `Chain of Carts P1-P4` prefab roots; the leading cart and followers are spawned at runtime.
  - Most scripts unreachable from the build scenes are obsolete leftovers.
- Open questions:
  - Cleanup pass: remove `teamBattle4P`, the old `PowerupUIController` components and inactive old power-up children on `Leading Cart Base.prefab`, and obsolete scripts. Needs a plan first.
  - Is `ImportedAssests/MercerMade` team-made art or a store asset?
  - Legacy `Debuggers.cs` is still in the tutorial scenes and Gameplay 4P (not 2P), next to `GameplayDebugger`. Keep or remove?
