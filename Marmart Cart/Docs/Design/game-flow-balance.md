# Game flow and balance

Home for decisions on match flow, the resource economy and numbers. Newest decisions are added under their own dated heading. The assets and the code are the source of truth.

## 2P Round profiles (agreed with Liang, 2026-12-01)

Status: the three assets exist and are assigned in `Gameplay Scene 2P`. Liang tested them in the Editor on 2026-12-01 ("tested good"). Not yet run in a built player.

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

## Open

- Time the tutorial and a whole group.
- Rounds 1 and 2 use shorter windows than the old profile (12 to 15 s open, 4 s warning, 2 to 3 s closing). If too tight, add 2 s to each window. Check that the Session Guide still reads well with the short closing phases.
- A Blackout window can cover a whole checkout window.
- Where to win back the time over the booth slot.
- Opening fewer stations per checkout to force clashes. Not tested: whether two players can use one station at the same time.
- `Gameplay Scene 2P`: the fallback Profile is still `MatchFlowProfile_ShortForTest` (2 s). It is unused while all three slots are filled.
- `Gameplay Scene 4P`: Round 1's slot holds `MatchFlowProfile_ShortForTest`; Rounds 2 and 3 use `MatchFlowProfile_4Players`. 4P Round profiles are not made. The 4P Blackout gap is still 20 to 50 s.
- Later reviews: the whole resource loop (carts, groceries, overload, Hype, checkout value), Cart Over-stock numbers, Sample cooldowns and tier weights.
