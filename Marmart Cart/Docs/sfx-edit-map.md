# SFX edit map (VGX booth build)

Written 2026-12-04 from a scan of the 5 build scenes (MainMenu, VGX Tutorial 2P / 4P, Gameplay Scene 2P / 4P) and every prefab and asset they use. Values are what was set at that time.

## How sound works here
- Almost every sound is a **name** looked up in one asset: `Assets/SO_Variables/Sounds/SFXManager.asset` (list Sfx Entries: Name, Clip, Volume). To swap a sound or change its volume, edit the entry there. It applies to every scene.
- **Which moment plays which name** is set in one of three places: an Inspector hook on a relay (a UnityEvent that calls `SFXManager.PlaySFX`), an Inspector text field, or a name written in a script.
- Three things hold their own clip instead: the checkout beep, the drift loops and the music.
- Clip files are in `Assets/AudioClips/` (newer) and `Assets/MusicSFX/` (older).

## 1. The sound list: `Assets/SO_Variables/Sounds/SFXManager.asset`

| Name (exact) | Clip | Volume | Used by |
|---|---|---|---|
| `CrashWalls` | metal-hit-94-200422 | 0.3 | Leading cart hits a wall |
| `Detach` | bang-crash-103775 | 1 | A chain detaches (crash, vulnerable cut); tutorial dummy loses its carts |
| `CollectCart` | cash-register-purchase-87313 | 0.5 | A cart joins a chain |
| `CollectPowerup` | collect-5930 | 1 | Ability pick: card flips, highlight moves |
| `CheckoutSingle` | store-scanner-beep-90395 | 0.15 | Powerup collected, item swapped, Ability ready |
| `CheckoutComplete` | Checkout Complete SFX | 0.75 | Checkout finished; swap failed |
| `CheckoutOpen` | Checkout Open SFX | 0.2 | A checkout station opens |
| `Projectile Throw` | ProjectileThrowSFX | 1 | Tomato thrown, Ice Cube thrown |
| `Tomato Hit Impact` | TomatoImpactSFX | 0.5 | Tomato hits |
| `CokeBubbling` | CokeBubblingSFX | 1 | Cola effect starts or is refreshed |
| `HitCharacter1`, `HitCharacter2` | kung-fu-punch-4-105262, punch-2-37333 | 1 | AI shoppers only (old system) |
| `CheckoutCarts` | drop-collect-384918 | 1 | Not used |
| `CollectGroceryItem` | retro-coin-4-236671 | 1 | Not used |
| `UnstoppableCharge` | power-drill-90294 | 1 | Not used |

## 2. Where each moment picks its sound (wired today)

### Set once, in a prefab, asset or script (applies to every scene)

| Moment | Open this | Component and field | Plays now |
|---|---|---|---|
| A cart joins a chain | `Assets/Prefabs/FollowingCart.prefab`, root | `ChainedCartManager`: Collect Cart Sfx Key | `CollectCart` |
| Cargo spills | same | `ChainedCartManager`: Cargo Spill Sfx Key | empty (silent) |
| Leading cart hits a wall | `Assets/Prefabs/Leading Carts/Leading Cart Base.prefab`, child `Physics Colliders` | `LeadingCartCollisionFeedback`: Feedback Rules, element 0: Sfx Name (also Layers, Min Impact Speed, Cooldown) | `CrashWalls` |
| A chain detaches | script `SnakeCartManager.cs`, lines 1270 and 1301 | name written in code | `Detach` (change the clip in the sound list instead) |
| Powerup collected | `Assets/Prefabs/Chain of Carts/Chain of Carts Base.prefab`, root | `PlayerItemSfxRelay`: On Powerup Collected | `CheckoutSingle` |
| Item swapped (LB) | same | `PlayerItemSfxRelay`: On Swapped | `CheckoutSingle` |
| Swap failed | same | `PlayerItemSfxRelay`: On Swap Failed | `CheckoutComplete` |
| Ability ready | same | `PlayerItemSfxRelay`: On Ability Ready | `CheckoutSingle` |
| Checkout: beep per cart | `Assets/Prefabs/Checkout Pits/CheckoutStation_Base.prefab`, child `PitBehaviors` | `CheckoutPitAudioController`: Checkout Beep Clip, Checkout Beep Volume, First Beep Pitch, Pitch Increase Per Cart, Maximum Beep Pitch | clip store-scanner-beep-90395 (its own clip, not the sound list) |
| Checkout finished | same | `CheckoutPitAudioController`: Checkout Complete Sfx Key | `CheckoutComplete` |
| A checkout station opens | same | `CheckoutPitAudioController`: Station Open Sfx Key | `CheckoutOpen` |
| Drift loops | `Assets/SO_Variables/Sounds/CartDriftAudioProfile.asset` | Normal Drift Loop, Tight Drift Loop, Normal / Tight Loop Volume, pitch, fades, 3D settings | DriftWideSFX, DrfitTightSFX, both at volume 0.75. Output Mixer Group points into Feel's `MMSoundManagerAudioMixer` |
| Music | `Assets/SO_Variables/Sounds/MusicManager.asset` | entry `BackgroundMusic`: Clip, Volume, Loop | good mood, 0.2, loop. The name is written in `GameTimeManager.cs` line 243: starts with the Round, stops at post-game |
| Tutorial dummy loses its carts | `Assets/Prefabs/Tutorial/TutorialLevel_Base.prefab`, 8 dummy objects (first one: `Section_6_Battle/Dummy Parked`) | `TutorialDummyChain`: Loose Carts Sfx Key | `Detach` |

### Set per scene (repeat the edit in each scene listed)

| Moment | Scenes | Object | Component and hook | Plays now |
|---|---|---|---|---|
| Tomato thrown | all 4 gameplay and tutorial scenes | `Powerup Runtime System/Powerup Event Listener/Tomato` | `PowerupLifecycleUnityEventRelay`: On Activated | `Projectile Throw` |
| Tomato hits | all 4 | same | On Projectile Impacted | `Tomato Hit Impact` |
| Ice Cube thrown | all 4 | `Powerup Runtime System/Powerup Event Listener/Ice Cube` | On Activated | `Projectile Throw` |
| Cola effect starts, is refreshed | all 4 | `Powerup Runtime System/Powerup Event Listener/Cola` | On Effect Started, On Effect Refreshed | `CokeBubbling` |
| Cola effect ends | all 4 | same | On Effect Ended | `StopSFX("CokeBubbling")` |
| Ability pick: a card flips | Gameplay Scene 2P, 4P | `Game UIs/Ability Pick Presenter` | `AbilityPickSfxRelay`: On Card Revealed (and the Reveal Once Per Flip tick box) | `CollectPowerup` |
| Ability pick: highlight moves | Gameplay Scene 2P, 4P | same | On Highlight Moved | `CollectPowerup` |

## 3. Empty hooks: ready, but no sound yet

| Moment | Open this | Component and hook |
|---|---|---|
| Crash; crash into own chain; crash into a rival; caused a crash (a block) | `Assets/Prefabs/Cart Feedback/Cart Feedback.prefab`, root (Mercer's prefab) | `CartFeedbackEvents`: On Crashed, On Crashed Into Own Chain, On Crashed Into Rival, On Caused Crash. Each has one call to a placeholder visual; add a second call for the sound |
| Speedup starts, stops; Cola boost starts, stops | same | On Speedup Started / Stopped, On Cola Boost Started / Stopped (one placeholder call each) |
| Drift starts, stops (any side, left, right) | same | On Drift Started / Stopped (empty), On Drift Left / Right Started / Stopped (one placeholder call each) |
| Item equipped | `Chain of Carts Base.prefab`, root | `PlayerItemSfxRelay`: On Item Equipped |
| Ability pick: a player picked; everyone picked | Gameplay Scene 2P, 4P: `Game UIs/Ability Pick Presenter` | `AbilityPickSfxRelay`: On Picked, On Everyone Picked |
| Policy reveal: starts, card flips, cards collapse, finished | Gameplay Scene 2P, 4P: `Meta Game Controller/Policy Reveal` | `PolicyRevealUnityEventRelay`: On Reveal Started, On Card Revealed, On Collapse Started, On Reveal Finished. No Policy has an Announcer Clip set |
| One Policy: revealed, started, Round ended, cues | Gameplay Scene 2P, 4P: `Meta Game Controller/Marmart Policies/Cart Over-stock`, `/Blackout`, `/Tomato Rain` | `PolicyUnityEventRelay`: On Revealed, On Started, On Round Ended; Cues is empty (add an element and type the cue name: Blackout `lights-warning`, `lights-out`, `lights-on`; Tomato Rain `rain-warning`, `rain-start`, `rain-end`) |
| Tomato: throw cancelled, effect starts / refreshed / ends | all 4 scenes: `Powerup Runtime System/Powerup Event Listener/Tomato` | `PowerupLifecycleUnityEventRelay`: the other hooks |
| Ice Cube: hits, cancelled, effect starts / refreshed / ends | all 4 scenes: `.../Ice Cube` | same |
| Cola: activated | all 4 scenes: `.../Cola` | On Activated |
| Session shoutout ("FLASH SALE!" and the others) | `Assets/Prefabs/UI/Session Shoutout.prefab`, root | `SessionShoutoutView`: On Shoutout |
| Post-game: results start; all score reveals done | Gameplay Scene 2P, 4P: `Match Results Presentation Controller` | `MatchResultsPresentationController`: On Results Presentation Started, On All Score Reveals Completed |
| Post-game, per player: reveal starts, a score token lands, reveal done | `Assets/Prefabs/Post Game/Player Results Slot.prefab`, root | `FinalScoreCargoTower`: On Reveal Started, On Score Token Landed, On Reveal Completed |

No Inspector hook exists today for: the countdown and Round banners, the Round and Match result, Emergency Cart Delivery, and the Hype pops (drift and block). Those need code.

## How to wire a hook
1. Press + on the hook.
2. Drag `Assets/SO_Variables/Sounds/SFXManager.asset` into the object slot.
3. Pick `SfxManager > PlaySFX (string)`.
4. Type the name exactly as it is in the sound list.

## Things to know before editing
- **Names must match exactly**, capitals and spaces included (`Projectile Throw`, `Tomato Hit Impact`). A wrong name plays nothing and only logs a warning.
- **One shared speaker per scene.** Each of the 4 gameplay and tutorial scenes has an `AudioManager` object with two AudioSources (music and SFX, both at volume 1, no mixer). The one in the `AudioManager` component's Source Sfx slot is that scene's master SFX volume.
- **`StopSFX` stops everything** playing on that shared source, not only the named sound. Today only the Cola end uses it.
- **MainMenu has no `AudioManager`**, so nothing plays in the menu.
- **No scene overrides any sound field today**, so prefab and asset edits reach every scene. Scene hooks (section 2, second table) must be repeated per scene.
- **Music volume** is the entry's Volume (0.2), applied when the music starts.
