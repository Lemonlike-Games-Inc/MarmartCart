# Game flow and balance

Home for decisions on match flow, the resource economy and numbers. Newest decisions are added under their own dated heading. The assets and the code are the source of truth.

## 2P Round profiles (agreed with Liang, 2026-12-01)

Status: the three assets exist and are assigned in `Gameplay Scene 2P`. Liang tested them in the Editor on 2026-12-01 ("tested good"). Not yet run in a built player.

The timings in this section are those of 2026-12-01. They were revised on 2026-12-05: see "Timeline revision" below for the current lengths and tables. Budgets are unchanged.

### Decisions

- The map is the same in all three Rounds. Each Round has its own `MatchFlowProfile`, in the `MatchFlowDirector` Round Profiles slots.
- Round lengths: 1:33, 2:33, 5:28.
- **Round 1 is a tutorial Round.** Two quick loops, so players learn the order cart drop, zone loot, checkout. The final checkout is open a little longer (18 s).
- **Round 2 runs fast, three loops,** with loot sized to the carts that Cart Over-stock adds.
- **Round 3 is the long, loose one.** Five checkouts, long and short loots mixed, so the lead can change several times.
- Every checkout opens all four stations, as in `MatchFlowProfile_2Players`.
- Only one zone gets loot at a time and carts drop in the centre. That already pulls two players together on the 4P-sized map.
- `MatchFlowProfile_2Players` (6:40) and the other old profiles are unchanged and stay as a fallback.

### Budget rule

A cart holds 2 groceries (`capacityPerCart` in `A Global Cargo System Settings`). The old 6:40 profile feeds about 2 loot per cart; the new profiles keep that.

| Round | Asset | Length | Carts | Loot | Checkouts |
|---|---|---|---|---|---|
| 1 | `MatchFlowProfile_2P_Round1` | 1:33 | 22 | 44 | 2 |
| 2 | `MatchFlowProfile_2P_Round2` | 2:33 | 42 authored, 63 with Cart Over-stock | 126 | 3 |
| 3 | `MatchFlowProfile_2P_Round3` | 5:28 | 88 | 205 | 5 |
| Old | `MatchFlowProfile_2Players` | 6:40 | 105 | 194 | 5 |

### Timelines

Length is warning + active + free play + closing, in seconds.

**Round 1, no Policy**

| # | Session | Length | Ends at | Feeds |
|---|---|---|---|---|
| 1 | FreePlay | 3 | 0:03 | |
| 2 | Cart drop (Checkout + Restock, no station) | 0+8+0+2 | 0:13 | 12 carts, batch 3 |
| 3 | ZoneLoot A | 4+12+0+2 | 0:31 | 24 loot, batch 12 |
| 4 | Checkout + Restock, open 0:35 to 0:47 | 4+12+0+2 | 0:49 | 10 carts, batch 2 |
| 5 | ZoneLoot B | 4+12+0+2 | 1:07 | 20 loot, batch 10 |
| 6 | Final checkout, open 1:11 to 1:29 | 4+18+0+2 | 1:31 | 0 carts |
| 7 | EndGameWrap | 2 | 1:33 | |

**Round 2, Cart Over-stock**

| # | Session | Length | Ends at | Feeds |
|---|---|---|---|---|
| 1 | FreePlay | 3 | 0:03 | |
| 2 | Cart drop | 0+10+0+3 | 0:16 | 12 carts (18 with the Policy), batch 2 |
| 3 | ZoneLoot B | 4+15+0+3 | 0:38 | 36 loot, batch 12 |
| 4 | Checkout + Restock, open 0:42 to 0:57 | 4+15+0+3 | 1:00 | 14 carts (21), batch 3 |
| 5 | ZoneLoot C | 4+15+0+3 | 1:22 | 42 loot, batch 14 |
| 6 | Checkout + Restock, open 1:26 to 1:41 | 4+15+0+3 | 1:44 | 16 carts (24), batch 4 |
| 7 | ZoneLoot D | 4+15+0+3 | 2:06 | 48 loot, batch 16 |
| 8 | Final checkout, open 2:10 to 2:28 | 4+18+0+3 | 2:31 | 0 carts |
| 9 | EndGameWrap | 2 | 2:33 | |

**Round 3, Blackout and Tomato Rain**

Block shapes from the old profile: long loot 5+30+10+5, short loot 5+15+0+5, checkout 5+15+0+5.

| # | Session | Length | Ends at | Feeds |
|---|---|---|---|---|
| 1 | FreePlay | 3 | 0:03 | |
| 2 | Cart drop | 0+12+3+5 | 0:23 | 12 carts, batch 2 |
| 3 | ZoneLoot A, short | 25 | 0:48 | 24 loot, batch 12 |
| 4 | Checkout + Restock, open 0:53 to 1:08 | 25 | 1:13 | 16 carts, batch 4 |
| 5 | ZoneLoot B, long | 50 | 2:03 | 40 loot, batch 10 |
| 6 | Checkout + Restock, open 2:08 to 2:23 | 25 | 2:28 | 20 carts, batch 4 |
| 7 | ZoneLoot C, short | 25 | 2:53 | 30 loot, batch 15 |
| 8 | ZoneLoot D, short | 25 | 3:18 | 30 loot, batch 15 |
| 9 | Checkout + Restock, open 3:23 to 3:38 | 25 | 3:43 | 24 carts, batch 4 |
| 10 | ZoneLoot A, short | 25 | 4:08 | 36 loot, batch 12 |
| 11 | Checkout + Restock, open 4:13 to 4:28 | 25 | 4:33 | 16 carts, batch 4 |
| 12 | ZoneLoot B, short | 25 | 4:58 | 45 loot, batch 15 |
| 13 | Final checkout, open 5:03 to 5:23 | 5+20+0+3 | 5:26 | 0 carts |
| 14 | EndGameWrap | 2 | 5:28 | |

- Rhythm: a quick first bank, one long loot, a double dump in two zones, then checkouts 50 s apart instead of 75.
- Comebacks: every checkout drops new carts, and the last two loops hold 81 of the 205 loot.

### Policy timings

Values on the Policy components in `Gameplay Scene 2P`. A cycle is gap + warning + effect.

| Policy | Value | Result |
|---|---|---|
| Cart Over-stock | Budget multiplier 1.5, unchanged | Round 2 restocks of 12, 14, 16 become 18, 21, 24 |
| Blackout | Gap 35 to 60 s (was 20 to 50). First window 15 to 25 s and window 7 to 15 s unchanged | One window a minute on average, 5 or 6 in Round 3, dark about 18% of the time |
| Tomato Rain | Gap 12 to 20 s, unchanged | 2.8 rains a minute, about 15 in Round 3 |

Liang's targets: Blackout about once a minute, Tomato Rain two to three times a minute.

### Time for a 2P group

| Part | Time |
|---|---|
| Tutorial | 4:00 to 5:00 (estimate, never timed) |
| Play, three Rounds | 9:34 |
| Around the Rounds (pre-rounds, Policy reveal, Sample pick, results) | about 2:40, computed from scene values, not measured |
| Total | about 16:15 to 17:15 |

This is over the 12 to 15 minute booth slot. Liang chose a Round 3 of at least 5 minutes knowing this.

## 4P Round profiles (agreed with Liang, 2026-12-05)

Status: the three assets exist and are assigned in `Gameplay Scene 4P`. Not yet played.

### Decisions

- Built from the 2P profiles. Session order, lengths, zones and stations are the same, so 2P and 4P share one timeline per Round.
- **Opening cart drop x2** (12 to 24), so each player still starts with about 6 carts.
- **Every other restock and all loot x1.5.** A first draft used x1.75, close to the old profiles (`MatchFlowProfile_4Players` is x1.75 carts and x1.63 loot of `MatchFlowProfile_2Players`). Liang lowered it: the old 4P match was too chaotic.
- Batches grow with the budgets, so every session releases in the same number of pulses as in 2P.
- Per player a 4P match is scarcer than 2P: about 70 carts and 141 loot each, against 87 and 188. More players fight over less, on purpose.
- Round 1's opening cart drop opens no station, as in Rounds 2 and 3.

| Round | Asset | Length | Carts | Loot | Checkouts |
|---|---|---|---|---|---|
| 1 | `MatchFlowProfile_4P_Round1` | 1:30 | 39 | 66 | 2 |
| 2 | `MatchFlowProfile_4P_Round2` | 2:30 | 69 authored, 104 with Cart Over-stock | 189 | 3 |
| 3 | `MatchFlowProfile_4P_Round3` | 4:57 | 138 | 308 | 5 |
| Match | | 8:57 | 281 | 563 | |
| Old | `MatchFlowProfile_4Players` | 6:40 | 184 | 317 | 5 |

### Feeds

Session numbers are those of the timelines in "Timeline revision" below.

| # | Round 1 | Round 2 (with Cart Over-stock) | Round 3 |
|---|---|---|---|
| 2 | 24 carts, batch 6 | 24 carts (36), batch 4 | 24 carts, batch 4 |
| 3 | A: 36 loot, batch 18 | B: 54 loot, batch 18 | A: 36 loot, batch 18 |
| 4 | 15 carts, batch 3 | 21 carts (32), batch 5 | 24 carts, batch 6 |
| 5 | B: 30 loot, batch 15 | C: 63 loot, batch 21 | B long: 60 loot, batch 15 |
| 6 | final checkout | 24 carts (36), batch 6 | 30 carts, batch 6 |
| 7 | | D: 72 loot, batch 24 | C: 45 loot, batch 23 |
| 8 | | final checkout | D: 45 loot, batch 23 |
| 9 | | | 36 carts, batch 6 |
| 10 | | | A: 54 loot, batch 18 |
| 11 | | | 24 carts, batch 6 |
| 12 | | | B: 68 loot, batch 23 |
| 13 | | | final checkout |

Heaviest moments: 72 loot in one zone in 15 s (Round 2, Zone D), 36 carts in 10 s (Round 2 opening with Cart Over-stock), 24 loot in one pulse.

### Policy timings

`Gameplay Scene 4P` now matches 2P: Blackout gap 35 to 60 s (was 20 to 50), Tomato Rain gap 12 to 20 s, Cart Over-stock multiplier 1.5.

## Timeline revision (agreed with Liang, 2026-12-05)

Status: applied to all six Round profiles (2P and 4P Rounds 1 to 3). Not yet played.

### Decisions

- Opening FreePlay 3 to 1 s and EndGameWrap 2 to 1 s, in every Round.
- Rounds 1 and 2 are otherwise unchanged. A 1:15 Round 1 was drafted and dropped.
- **Round 3 is cut to about 5 minutes without shortening any window.** Closing goes from 5 to 3 s everywhere (Round 2's value), the cart drop loses its 3 s of free play, and the long loot's free play goes from 10 to 7 s.
- **The first event of every Round is a cart drop only.** It is a Checkout + Restock session with Checkout Stations set to None, so no one can check out. `MatchFlowProfile_2P_Round1` opened all four stations there; fixed.
- `SessionShoutoutView` shows no "CHECKOUT OPEN!" for a checkout session that opens no station. The pop-up follows the session type, so the station setting alone did not hide it.
- `PlayerSessionGuideSystem` shows no "CHECKOUTS OPENING" bubble or arrow while such a session is active. The countdown to the first loot still starts in the cart drop's closing phase. Both rules also apply to the old profiles and to the "Learn to move and collect carts" step of `MatchFlowProfile_Tutorial`.
- Lengths are now 1:30, 2:30 and 4:57. Three Rounds take 8:57 (was 9:34), so a 2P group is about 15:40 to 16:40 by the estimate above.

### Timelines

Length is warning + active + free play + closing, in seconds. 2P and 4P share the times.

**Round 1, 1:30, no Policy**

| # | Session | Length | Ends at | 2P feeds | 4P feeds |
|---|---|---|---|---|---|
| 1 | FreePlay | 1 | 0:01 | | |
| 2 | Cart drop, no station | 0+8+0+2 | 0:11 | 12 carts, batch 3 | 24 carts, batch 6 |
| 3 | ZoneLoot A | 4+12+0+2 | 0:29 | 24 loot, batch 12 | 36 loot, batch 18 |
| 4 | Checkout + Restock, open 0:33 to 0:45 | 4+12+0+2 | 0:47 | 10 carts, batch 2 | 15 carts, batch 3 |
| 5 | ZoneLoot B | 4+12+0+2 | 1:05 | 20 loot, batch 10 | 30 loot, batch 15 |
| 6 | Final checkout, open 1:09 to 1:27 | 4+18+0+2 | 1:29 | 0 | 0 |
| 7 | EndGameWrap | 1 | 1:30 | | |

**Round 2, 2:30, Cart Over-stock** (cart numbers in brackets are with the Policy)

| # | Session | Length | Ends at | 2P feeds | 4P feeds |
|---|---|---|---|---|---|
| 1 | FreePlay | 1 | 0:01 | | |
| 2 | Cart drop, no station | 0+10+0+3 | 0:14 | 12 carts (18), batch 2 | 24 carts (36), batch 4 |
| 3 | ZoneLoot B | 4+15+0+3 | 0:36 | 36 loot, batch 12 | 54 loot, batch 18 |
| 4 | Checkout + Restock, open 0:40 to 0:55 | 4+15+0+3 | 0:58 | 14 carts (21), batch 3 | 21 carts (32), batch 5 |
| 5 | ZoneLoot C | 4+15+0+3 | 1:20 | 42 loot, batch 14 | 63 loot, batch 21 |
| 6 | Checkout + Restock, open 1:24 to 1:39 | 4+15+0+3 | 1:42 | 16 carts (24), batch 4 | 24 carts (36), batch 6 |
| 7 | ZoneLoot D | 4+15+0+3 | 2:04 | 48 loot, batch 16 | 72 loot, batch 24 |
| 8 | Final checkout, open 2:08 to 2:26 | 4+18+0+3 | 2:29 | 0 | 0 |
| 9 | EndGameWrap | 1 | 2:30 | | |

**Round 3, 4:57, Blackout and Tomato Rain**

| # | Session | Length | Ends at | 2P feeds | 4P feeds |
|---|---|---|---|---|---|
| 1 | FreePlay | 1 | 0:01 | | |
| 2 | Cart drop, no station | 0+12+0+3 | 0:16 | 12 carts, batch 2 | 24 carts, batch 4 |
| 3 | ZoneLoot A, short | 5+15+0+3 | 0:39 | 24 loot, batch 12 | 36 loot, batch 18 |
| 4 | Checkout + Restock, open 0:44 to 0:59 | 5+15+0+3 | 1:02 | 16 carts, batch 4 | 24 carts, batch 6 |
| 5 | ZoneLoot B, long | 5+30+7+3 | 1:47 | 40 loot, batch 10 | 60 loot, batch 15 |
| 6 | Checkout + Restock, open 1:52 to 2:07 | 5+15+0+3 | 2:10 | 20 carts, batch 4 | 30 carts, batch 6 |
| 7 | ZoneLoot C, short | 5+15+0+3 | 2:33 | 30 loot, batch 15 | 45 loot, batch 23 |
| 8 | ZoneLoot D, short | 5+15+0+3 | 2:56 | 30 loot, batch 15 | 45 loot, batch 23 |
| 9 | Checkout + Restock, open 3:01 to 3:16 | 5+15+0+3 | 3:19 | 24 carts, batch 4 | 36 carts, batch 6 |
| 10 | ZoneLoot A, short | 5+15+0+3 | 3:42 | 36 loot, batch 12 | 54 loot, batch 18 |
| 11 | Checkout + Restock, open 3:47 to 4:02 | 5+15+0+3 | 4:05 | 16 carts, batch 4 | 24 carts, batch 6 |
| 12 | ZoneLoot B, short | 5+15+0+3 | 4:28 | 45 loot, batch 15 | 68 loot, batch 23 |
| 13 | Final checkout, open 4:33 to 4:53 | 5+20+0+3 | 4:56 | 0 | 0 |
| 14 | EndGameWrap | 1 | 4:57 | | |

## Open

- Time the tutorial and a whole group.
- Rounds 1 and 2 use shorter windows than the old profile (12 to 15 s open, 4 s warning, 2 to 3 s closing). If too tight, add 2 s to each window. Check that the Session Guide still reads well with the short closing phases.
- A Blackout window can cover a whole checkout window.
- Where to win back the time over the booth slot.
- Opening fewer stations per checkout to force clashes. Not tested: whether two players can use one station at the same time.
- `Gameplay Scene 2P`: the fallback Profile is still `MatchFlowProfile_ShortForTest` (2 s). It is unused while all three slots are filled.
- `Gameplay Scene 4P`: the fallback Profile is still the old `MatchFlowProfile_4Players` (6:40). It is unused while all three slots are filled.
- Play the 4P profiles. Watch the heaviest moments for piles and frame rate (spawn points have no crowding check), and whether x1.5 feels too thin or still too busy.
- Nothing points players to the centre during the opening cart drop now, apart from the centre lights. If new players miss the carts, give the cart drop its own guide text.
- Round 3 now uses 3 s closing phases. Check that the Session Guide countdown still reads well there.
- Later reviews: the whole resource loop (carts, groceries, overload, Hype, checkout value), Cart Over-stock numbers, Sample cooldowns and tier weights.
