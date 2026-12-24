# Marmart Carts GDD v5.0 (repo snapshot)

> Snapshot of the "GDD v5.0" tab of the live Google Doc "Marmart Carts GDD", taken 2026-12-21.
> The Google Doc is the source of truth: https://docs.google.com/document/d/1uUQOxcTcCYiRoNwaBA4hdOgUE7sm-gm9VQ52wf-R-gU/edit
> Change the design there, then refresh this file. Do not edit this copy by hand.
> Not copied: the table of contents and the other tabs of the document.

**Game Design Document**

\-

**Marmart Carts**

Liang Mei

LemonLike Games Inc.

Version 5.0

Last Edited: 2026/12/20   |   Previous edit: 2026/12/15

A DOC for Vision / Production Alignment

# 0.0 Design History

Marmart Carts is a shopping-cart battle about reading your friends, cutting them off and getting away with the groceries. Each version below records what we wanted players to experience and why the design changed.

The newest entry sets the direction for the next playtest. Earlier entries explain the decisions we inherited. Detailed feature specs live separately.

|  |
| :-: |
| **How to read this document** Core Direction = part of the intended product identity. Current Direction = the design we are building or testing toward. Open Question = deliberately not locked yet and should be resolved through prototype or playtest evidence. |

**v5.0 — Post-VGX 2026 | Keep the fight going**

At VGX, players loved growing long chains, robbing rivals and teaming up against the leader. Policies and temporary Abilities gave them new ways to sabotage friends. After a wipeout, though, a player with one cart could struggle to get back into the fight.

Keep the metagame and focus the next test on revenge and recovery. Let Hype refill between boosts, especially for short chains, and restore it after a rival breaks the chain. Reward a sharp drift with a burst on release. Keep Overload so extra carts matter, but replace the cargo meter with a clear slowdown warning. Players should be watching for an opening to cut someone off.

**v4.0 — From a shopping tour to one evolving arena**

We wanted friends to get straight into the next battle and understand who was winning. Round wins became Match Points. One Hypermarket could change as Sections opened, giving players fresh routes without requiring a new map for every stop.

Marmart Policies and a fresh Ability choice each Round brought variety without asking players to manage trades or plan a permanent build. The aliens now treat human shopping as a competitive sport. Gold Carts shifted from the victory currency to a proposed way to protect part of a chain.

**v3.0 — The Earth-Shopping Tour**

We wanted each shopping trip to matter at the next stop. Players would fight over deals, check out, sell their haul to alien tourists and carry upgrades forward. Winning a stop earned a Gold Cart that rivals could rob later, so even the tour leader had something to defend.

# 1.0 Game Vision

**Game Title:** Marmart Carts

**Genre / Tags**: 2–4 Player Party Game | Local Multiplayer | Competitive | Shopping Cart | Drift | Snake-Like | Chaotic | Funny | 3D Isometric

**Platform Direction:** PC first. Local multiplayer is the current core format; broader multiplayer support is a future product decision.

**Logline:**

Marmart Carts is a chaotic 2–4 player party game where you and your friends are future alien visitors who mistake human shopping for a competitive sport. Drift carts through a hypermarket, grow snake-like cart chains, fight over groceries, block rivals to break their chains and rob their goods, weaponize everyday shopping items, and do whatever it takes to check out more than your friends\! Between rounds, new sections open, players gain new abilities, and even the match rules can change, turning every match into its own escalating shopping disaster.

**Essence Statement:**

A simple shopping-cart snake battle that escalates into a ridiculous, chaotic mess as the hypermarket layout, player abilities, and rules change round after round.

**Signature Features**

  - **Shopping-cart driving and drifting:** Players directly control a constantly moving shopping cart, using drifting and positioning to navigate, chase, escape, and fight.
  - **Snake-like cart chains:** Collecting carts grows a visible chain behind the player, increasing cargo capacity and turning the player's own body into a larger blocking weapon and target.
  - **Block, break, and rob:** Players attack primarily through movement. Cutting off a rival can break their cart chain and spill groceries back into the Hypermarket for anyone to take.
  - **Shopping items as ridiculous tools:** Tomatoes, bananas, ice cubes, Cola + Mentos, and other familiar store objects become Powerups and inspire increasingly absurd Abilities and Match Rules.
  - **An evolving Hypermarket:** The arena changes across a Match as new Sections open, temporary Abilities enter play, and Match Rules twist how later Rounds work.

**Audience & Positioning**

Marmart Carts targets a social party-game audience, especially mixed-skill groups who want immediate laughs while still having room to improve at driving, drifting, blocking, and using different Powerups and Abilities. The game should be easy to understand in the first Round, fun in the first Match, and become more expressive and unpredictable over repeated play.

**Non-Goals**

\- Not a realistic supermarket or driving simulation.

\- Not a stat-heavy roguelike where players must calculate builds to compete.

\- Not a collection of unrelated mini-games. The shopping-cart battle remains the main game.

\- Not random chaos without readable cause and effect. Players should usually understand what happened, why it happened, and who caused it.

# 2.0 Design Pillars

**Easy to operate, difficult to outmaneuver.**

**Outmaneuver your friends.** The most impressive play is reading a rival, forcing a turn and cutting them off just in time to rob them. Give players reasons to cross paths, bluff, commit to a head-on duel or team up against the leader.

**Enjoy the drive.** Steering should click quickly and drifting should feel good on its own. The challenge comes from threading a growing chain through gaps that other players keep opening and closing.

**Grow big, risk big.** Make players want a ridiculous cart snake. A long chain can close an aisle, trap its own driver and give rivals more places to strike during a stall. Let players decide when to risk one more pickup before Checkout.

**Fight dirty.** Turn familiar groceries into tactical openings. A tomato can make a rival drive straight. Reading that reaction and cutting across their path is the payoff.

**Stay in the game.** After a wipeout, players should quickly get another chance to cut someone off, recover loose carts or join a fight. A comeback still takes a good play.

**Every match feels different.** New Sections, Marmart Policies and temporary Abilities change how friends play each Round. Keep the cart battle easy to follow as the chaos builds.

|  |
| :-: |
| **Pillar Test** A new feature does not need to support every pillar, but it should clearly strengthen at least one without seriously damaging another. If a feature is funny but makes driving irrelevant, creates long inactive states, or makes the store stop reading as shopping, it is probably the wrong feature. |

  
  

# 3.0 Gameplay Loops

### 3.1 Moment-to-Moment Loop

|  |  |  |  |  |  |
| :-: | :-: | :-: | :-: | :-: | :-: |
| DRIVE / DRIFT | GROW CHAIN | COLLECT | FIGHT / BLOCK | CHECK OUT | RE-ENTER |

Players constantly move between these actions. Combat is not a separate mode: it happens naturally because players want the same carts, groceries, Powerups, routes, Sale Events, and Checkout space.

The core loop should remain recognizable even when later systems add more chaos around it.

### 3.2 Round Loop

  - A Round begins with the current Hypermarket Arena layout, active Marmart Policies, and each player’s current Ability if one has been granted.
  - Sale Events activate important Sections and concentrate players around carts, groceries, Powerups, or other valuable resources.
  - Players grow their chains, collect groceries, fight and block one another, use Powerups and Abilities, and repeatedly check out to secure value.
  - The Round ends when the timer runs out.
  - The player with the highest secured Checkout value wins the Round and gains 1 Match Point.

### 3.3 Match Opening Loop

  - Before the first Round, the Match generates its starting global conditions.
  - The game rolls player count + 1 Opening Policy slots.
  - Each slot randomly reveals an Opening-eligible Marmart Policy.
  - Business as Usual may appear and apply no additional change.
  - All other revealed Opening Policies remain active for the entire Match.
  - Players do not vote on Opening Policies.
  - Players begin the first Round without an Ability Sample by default, keeping the opening Round closer to the baseline cart battle.
  - The purpose of Opening Policies is to give each Match its own identity before the Hypermarket begins escalating further.

### 3.4 Between-Round Loop

After each Round:

  - Show the Round result and current first-to-X Match score.
  - The Hypermarket may open a new Section in an available surrounding slot.
  - A Policy Update rolls one random Marmart Policy for the next Round.
  - By default, this Policy lasts for one Round.
  - Business as Usual means no temporary Policy change.
  - Players do not vote by default.
  - Sample Time begins.
  - Each player receives 2 random Ability Samples.
  - Each player chooses 1 simultaneously.
  - The selected Ability lasts for the next Round only and replaces the previous one.
  - Once all players have chosen, the selected Abilities are revealed to the lobby before play resumes.
  - The next Round begins with a changed combination of space, player capabilities, and shared rules.

|  |
| :-: |
| **Ability Sample Principle** The choice should be quick and playful rather than a deep build-planning phase. Players adapt to a small random selection instead of constructing long-term stat builds. |

Visual Exploration Note: The two-option Ability Sample screen can explore an original Marmart take on the familiar red-versus-blue choice composition: two exaggerated samples presented through Marmart’s own alien, hypermarket, and sample-booth visual language rather than directly reproducing existing film imagery.

### 3.5 Full Match Loop

A Match begins close to the baseline shopping-cart battle but already carries its own identity through Opening Policies.

As the Match continues:

  - New Sections gradually expand and reshape the Hypermarket.
  - Each Round gives players new temporary Abilities through Ability Samples.
  - Policy Updates temporarily twist how individual Rounds behave.
  - Rare or unusual Policies and Abilities create stronger surprises and memorable stories.
  - The first player to reach the required number of Match Points wins the Match.

|  |
| :-: |
| **Core Principle** The Match meta-game should change the context around the cart battle, not replace the cart battle. Even in the final Round, players should still be driving, drifting, growing chains, collecting, blocking, and checking out. |

  
  

# 4.0 Resource Flow

Marmart Carts should use a small number of highly visible resources. Each one should create movement, conflict, growth, or a clear risk-and-reward decision, rather than exist only as a menu number.

|  |  |  |  |
| :-: | :-: | :-: | :-: |
| **Resource** | **How It Is Gained** | **How It Is Used / Lost** | **Gameplay Role** |
| Empty Carts | Cart Restocks, dropped carts, special sources, Emergency Cart Delivery | Attach to the chain; lost through crashes, chain breaks, or other effects | Physical growth: adds Capacity and blocking reach while increasing exposure |
| Load / Capacity | Each chained cart adds Capacity; groceries add Load | Overloading beyond Capacity reduces movement performance until Load is reduced or checked out | Makes chain growth valuable and creates a readable limit on greed |
| Groceries / Goods | Active Sale Events and Section-based spawns | Carried as potential value; secured through Checkout; can be dropped before being secured | Main objective resource that pulls players into contested Sections |
| Hype (VGX build, see 5.1 for changes) | Drifting, hitting NPCs/environment, and other stylish or chaotic actions | Spent to Speed Up; longer chains burn Hype faster while Speeding Up | Rewards expressive driving and provides burst movement |
| Powerups | Contested pickups or baskets linked to Sections and Sale Events | Consumed on use or after a short-duration effect | Immediate tactical tools for disruption, openings, and funny reversals |
| Ability Sample | Between Rounds, each player gets 2 random Ability Samples and chooses 1 | Grants its Ability for the next Round; replaced during the next Sample Time | Temporary personal twist without creating a long-term stat build |
| Gold Cart | Rare special spawn or other limited source | Protects part of a chain from Complete Chain Loss; remains contestable | Rare insurance object that creates protection, attention, and social conflict |
| Match Point | Win a Round by securing the highest Checkout value | Accumulates until a player reaches the required amount | Keeps the full-Match victory condition simple and readable |

### 4.1 Main Value Conversion

**Sale Event → Goods / Carts / Powerups → Carried Potential → Checkout → Secured Round Value → Round Win → 1 Match Point**

Not every resource follows this path directly. Carts, Capacity, Hype, Powerups, and Abilities mainly help players compete over the value moving through it.

### 4.2 Recovery Flow

**Lose Chain → Emergency Cart Delivery becomes available/Collect Carts on the map → Re-enter the active fight**

Emergency Cart Delivery is not a normal resource to optimize. It is a participation safety floor available only when a player has zero or very few chained carts.

### 4.3 Important Direction

• Growing the chain should remain desirable. 

• Normal maximum speed should remain broadly consistent between players. 

• Potential value should remain physically at risk until Checkout. 

• Comeback systems restore participation, not victory. 

• The long-term score is simply Round wins → Match Points → Match victory.

• Avoid hidden economies. Ability Samples, Powerups, and Marmart Policies should preferably create visible rule changes, physical effects, or new actions rather than require players to track small numerical modifiers.

# 5.0 Core Match Direction

### 5.1 Leading Cart, Drift, and Hype

The player directly controls the leading cart while the rest of the chain follows its movement trail. The cart is continuously moving and should feel playful rather than realistic. Drift is the main expressive movement mechanic, and Hype converts stylish or chaotic play into temporary Speed Up.

• Normal top speed should remain broadly shared between players unless a clearly communicated special effect changes it.

**VGX build — Hype and drifting**

• Hype is gained through active play such as drifting, hitting NPC shoppers, and interacting with the environment.

• Holding Speed Up spends Hype. Longer chains burn Hype faster, creating a soft anti-snowball cost without making large chains permanently slow.

• Failed drift execution can lose potential Hype reward and should keep drifting risky enough that blocking remains meaningful.

**Post-VGX direction — Speed Up** Keep the freedom to tap for a last-second block or hold for a chase. Hype refills on its own between boosts. Keep rewards for hitting props and NPC shoppers so chaotic driving can bring the next attack closer.

**Short chains.** Give shorter chains faster Hype recovery. Start with the same burn rate for everyone so a full meter buys a predictable burst. Compare that with the VGX burn rate before settling the balance.

**Drift reward.** A committed drift earns a brief burst on release. Loose turns build charge very slowly and sharp turns build it quickly. Drifting adds no Hype in this playtest. A well-timed corner should feel quicker, while straight driving should beat repeated weaving down an empty aisle.

**Open question.** Try recovering lost speed and briefly exceeding normal speed. Choose the exit that feels rewarding without throwing a long snake into its own tail.

**Revenge.** Restore Hype after a rival breaks the chain, including for both drivers in a mutual wipeout. Leave the timing of Speed Up to the driver. Test a small reward for the blocker separately so winning a fight still leaves room for retaliation.

### 5.2 Chain, Capacity, and Overload

Every empty chained cart increases the player’s carrying Capacity. Groceries consume Capacity based on their Load value. A player may exceed Capacity, but Overload adds a movement penalty that grows as the excess increases.

• Longer chain = more Capacity and more blocking surface.

• Longer chain = harder routing, more self-collision risk, and higher Hype cost while Speeding Up. The higher Hype cost applies to the VGX build. See 5.1 for the new playtest.

• Overload is the main direct speed penalty. A large but correctly loaded chain should still keep up at regular speed.

• Balance should preserve the fantasy that growing a ridiculous cart chain is desirable, not something experienced players learn to avoid.

**Post-VGX direction.** Keep carts and groceries separate. A short snake with a mountain of groceries wants more carts. A long, empty snake wants the haul. Give both players a reason to go after each other.

**Let players get greedy.** Every grocery can still be collected. Keep the physical stacks and Overload slowdown. Tune the penalty so a short chain needs more carts but still has a chance to fight for them. A correctly loaded chain keeps normal driving speed.

### 5.3 Snake Battle

Blocking is the main attack. Cross a rival’s path late enough that your chain is still there when they arrive. Force them to choose between hitting your chain, turning into a shelf or risking a head-on crash.

**Stall vulnerability.** When an obstacle stops the leading cart, a rival can cut the chain by hitting any trailing cart. The chain stays vulnerable throughout reverse until forward driving resumes. Ice alone does not trigger this state.

**Why stalls matter.** Without this rule, players could park nose-first against a wall, hide the leading cart and leave a dangerous chain across the aisle. Both rivals had a reason to stay parked. Recovery should feel responsive while leaving a real opening for the player who forced the stall.

• A head-on crash can cost both players their chains. Anyone can scoop up the loose carts and groceries, including a third player who saw the crash coming. Even the player who set up the block has to drive through the drops to rob the haul.

• Self-collision remains dangerous. A long chain is powerful because it controls space, but the owner must also survive their own geometry.

• Powerups and Abilities should create openings or visible rule-breaking moments around this system, not make the snake battle irrelevant.

**Later playtest.** Make reversing out of a mistake feel responsive. Test recoil only if a driver forced into a shelf still gives the attacker time to strike. Parking nose-first against a wall must remain risky.

### 5.4 Checkout

Checkout is the banking action of the Round. Carried groceries are only potential value until the player successfully reaches a Checkout Station. Once secured, that value cannot be robbed by a later crash. The more players check out at once, the system may reward more free value. This creates the main greed decision: stay out longer for a bigger haul, or check out before somebody breaks the chain. 

**What banking costs.** Checkout takes the carts carrying groceries and leaves empty carts attached. While one player banks a haul, another can use the central Cart Restock to prepare for the next fight or cut off a rival approaching Checkout.

### 5.5 Hypermarket Arena and Sale Events

The Hypermarket Arena centers on a stable central zone, with modular Store Sections surrounding it. Sale Events temporarily make one Section especially important by producing carts, groceries, Powerups, or another valuable opportunity. Their job is to focus the fight and stop players from quietly farming separate corners of the map.

• The center remains the stable navigation anchor across every Match.

• Only a limited number of Sections should be high-value at the same time so players naturally collide.

• Sale Events should tell players where the important opportunity is right now; they are not global rule changes.

• Announcements and strong visual telegraphing should communicate active opportunities without requiring players to read small UI while driving.

### 5.6 Powerups

Powerups are map-contestable, usually grocery- or shopping-themed tools. They are common enough to become part of the standard fight and should be understandable from a single visual gag or short description.

• Projectile Powerups use an aim direction and readable landing/hit presentation.

• Non-aim Powerups apply immediately or for a short duration.

• Sections can own different Powerup pools, making the current Hypermarket layout affect how the Round plays.

• Current prototype families include Tomatoes, Ice, Cola + Mentos, Strong Fan, and Banana-style hazards.

### 5.7 Chain Snowball Protection

Losing every chained cart creates the game's most dangerous dead state: the player loses blocking reach, cargo Capacity, and meaningful access to the player-to-player interaction and Sale Event at the same time. Version 4.0 treats this as a participation problem, not simply a balance problem.

**Emergency UFO Cart Delivery — Current Build**

• Players can call for a delivery when they have fewer than three trailing carts.

• Each call drops five empty carts for the player to collect.

• The ability has a 60-second cooldown.

• Restore enough blocking reach to contest the next pickup or intercept a rival. The player still has to earn the haul.

**Post-VGX recovery.** Keep Emergency Cart Delivery available under the existing rules, including after Checkout. It helps players rebuild. A rival breaking the chain also restores Hype when control returns, so the driver can immediately choose to chase, recover loose carts or escape. Checkout alone grants no revenge refill.

**Gold Cart — Current Direction**

• Gold Carts appear rarely and are never removed by normal Checkout.

• If Complete Chain Loss reaches a Gold Cart, the loss stops at that point; the Gold Cart itself is released and remains contestable rather than disappearing from the Match.

• Gold Cart protection is equally available to all players and should create a memorable shared object, not function as hidden rubber-banding.

**Golden Cart playtest.** Start with one visible Gold Cart that can change hands. On a chain break, the Gold Cart and everything behind it fall where the crash happened. Everything between it and the leading cart stays attached. Anyone can drive through the loose Gold Cart to claim its protection.

**Grab it or gamble?** If the fifth of ten trailing carts is gold, the driver keeps four and drops six. At the very back, gold alone drops. Collecting ordinary carts first protects more of the chain, but a rival might grab gold in the meantime.

**Open question.** Can both players tell what the attacker won, especially when only gold drops? Preserve the thrill of a full wipeout in ordinary fights. Decide later whether multiple Gold Carts belong in a Round.

|  |
| :-: |
| **Version 4.0 Avoids** No default “loser gets a much higher top speed” rule. A short chain may naturally be easier to maneuver, but obvious speed advantages can make interaction impossible for the slower side and risk the core balance. |

# 6.0 Match & Meta-Game Direction

### 6.1 Simple Win Structure

A Match uses a simple first-to-X format. Each Round produces one winner, and that player gains 1 Match Point. The exact target can change by mode or demo format, but players should always understand who is winning without learning a second economy.

### 6.2 The Hypermarket Builds Itself

The long-term Hypermarket Arena centers on 1 central zone plus up to 8 surrounding Section slots. A Match begins with only part of the Hypermarket active. As Rounds finish, new Sections can open in currently unused slots.

• Section choice is system-generated by default rather than player-voted. This preserves variety and avoids repeatedly selecting only favourite content.

• Once the content pool is large enough, use anti-repeat / shuffled-bag logic rather than pure independent randomness.

• Placement can also be randomized among valid empty slots so the same Section does not always occupy the same route relationship.

• Opening more Sections expands the available groceries, Powerups, Sale Events, and visual identity without requiring a completely new full map.

• A Section should follow a shared footprint and gameplay contract so new content stays affordable for a small team.

### 6.3 Ability Samples

Starting after the first Round, each player receives two random Ability Samples and chooses one Ability for the next Round. The choice is personal and simultaneous: there is no shared draft order, no pick priority, and no long-term build stack.

• Each player receives 2 random Ability Samples and chooses 1.

• The selected Ability lasts for the next Round only and replaces the previous Ability at the next Sample Time.

• After all players choose, selected Abilities should be revealed to the whole lobby before play resumes. This can be postponed in the prototype if presentation scope is limited.

• The first Round begins without Abilities by default, keeping the opening closer to the baseline cart battle.

• Abilities should be highly visible and allowed to break normal rules in funny ways: Tomato King, XL Cola, Super Slippy Banana, Stasis, Time Control, telegraphed Laser, short Flight / Jump Engine, etc.

• A separate passive-augment system is postponed. Interesting passive ideas can be folded into an Ability until there is enough content to justify another layer.

  
  

|  |
| :-: |
| **Sample Time Presentation Note** The two-choice screen can explore an original Marmart “pick one of two samples” visual gag. A supermarket sample counter is the primary reference; the familiar two-choice meme composition can inspire staging without directly copying existing film imagery. |

### 6.4 Ability Sample Rarity

|  |  |  |
| :-: | :-: | :-: |
| **Tier** | **Meaning** | **Visual Direction** |
| Silver / Normal | Baseline tier. Every Ability should already feel useful and fun; there is no trash tier. | Silver-grey, clean frame. |
| Gold | Less common; changes a rule or a behaviour rather than adding raw power. | Warm gold, premium frame. |
| Prismatic / Rare | Rarer, more spectacular, specialized, or rule-breaking — not simply double the raw power. Not used until it has a colourful, moving look. | Diamond-like / colourful reflective treatment. |
| Unique | Special Abilities with Match-level identity. A specific Unique can appear only once during the whole Match. | Near-black or dark body, deep red energy, thin gold detail. |

• Some Ability Samples may trade certainty for rarity, such as “replace this with a random Ability one tier higher.” Unique results still obey the once-per-Match rule.

• A Mystery Ability Sample can hide the name, effect, and even rarity until selected. This should be treated as a playful gamble, not the default for every choice.

### 6.5 Marmart Policies

Marmart Policies are global modifiers issued by the Hypermarket. They change how one or more Rounds are played and affect every player. Policies are system-generated by default rather than voted on, letting the whole lobby react to the same shared problem instead of repeatedly optimizing a menu choice.

**Opening Policies**

• Before Round 1, the game rolls player count + 1 Opening Policy slots.

• Each slot reveals a random Opening-eligible Marmart Policy.

• Business as Usual may appear and creates no additional change.

• Every other revealed Opening Policy remains active for the entire Match.

• Only Policies designed to stay fun across a full Match may be Opening-eligible; not every Policy needs a permanent version.

• The Opening Policy combination gives each Match a baseline identity before the Hypermarket begins escalating further.

**Policy Updates**

• After each Round, one random Policy Update is rolled for the next Round.

• By default, the Policy lasts for one Round only.

• Business as Usual means no temporary Policy change for that Round.

• Players do not vote by default. Voting can exist later as a special Policy or mode if it proves fun.

• Policies should preferably preserve the same controls and core verbs. They bend Marmart Carts instead of replacing it with a separate mini-game.

**Example Marmart Policies**

|  |  |  |
| :-: | :-: | :-: |
| **Policy** | **Tier Direction** | **What Changes** |
| Business as Usual | Gold / baseline slot | No additional Policy effect. Used to create naturally calmer Matches or Rounds. |
| Blackout | Gold / Prismatic | Visibility drops for short windows while driving and fighting continue normally. |
| Tomato Rain | Gold | Tomato impacts randomly threaten the Hypermarket and can blind leading carts. |
| Private Checkout | Prismatic / Unique candidate | Checkout Stations belong to players; using another player’s station secures value for that owner. |
| Hot Potato / Infection | Prismatic / Unique | A status transfers through blocking or contact and creates a chase problem inside the normal cart battle. |
| Absolute Chaos | Unique | For the rest of the Match, future compatible Policy Updates no longer expire and begin stacking. |

• Internally, Policies should have compatibility categories so stacking effects such as Absolute Chaos remain readable and do not create contradictory scoring rules.

### 6.6 Match Escalation Curve

The early Match should teach the baseline game. Later Rounds should become visually and mechanically louder. The player should feel the same Hypermarket gradually turning into a ridiculous version of itself rather than being thrown into maximum complexity from the first minute.

• Opening: Opening Policies establish the Match identity; fewer Sections are active; Round 1 has no Ability by default.

• Early / Middle: more Sections open, Silver Abilities dominate, occasional Gold Abilities and stronger Policies enter play.

• Late: the Hypermarket is fuller, Gold, Prismatic and rare Unique moments become more likely, and the Match has developed a story specific to that lobby.

### 6.7 Version 4.0 Simplification from Version 3.0

|  |  |
| :-: | :-: |
| **Version 3.0 System** | **Version 4.0 Direction** |
| Earth-Shopping Tour across separate stops | One evolving Hypermarket Arena across a multi-Round Match |
| Earth Cash + alien trade economy | Removed from the core Match structure |
| Persistent augment build stacking | One temporary Ability chosen from 2 Ability Samples and replaced each Round |
| Super Alien Assist as a separate ultimate economy | Fold spectacular ideas into Abilities, Powerups, or Marmart Policies when useful |
| Mini Tour Activities | Not a core layer; preserve only ideas that bend the main cart battle |
| Action Upgrades | Reframed as shared Marmart Policies |
| Match Events | Replaced by Marmart Policies / Policy Updates; Sale Events remain the in-Round location-focusing system |
| Gold Cart as victory currency | Rare in-Round protection / contest resource |

  

# 7.0 World & Art Direction

### 7.1 World Premise

Long after the human world is no longer around to explain itself, a group of aliens discovers broken records of Earth shopping culture. They understand that humans gathered in enormous stores, pushed carts, chased sales, filled them with objects, and rushed through Checkout, but they completely misunderstand why.

The aliens conclude that shopping was a competitive entertainment activity. Using technology that can construct physical spaces from incomplete cultural data, they rebuild the “human shopping experience” as the Hypermarket Arena and keep “improving” it after every Round: opening new Sections, issuing Marmart Policies, and handing out bizarre Ability Samples like free samples.

This is the main fiction the game needs. The exact historical reason humans disappeared, whether old AI played a role, or how the archive survived can exist as optional deeper lore later, but it should not be required to understand the game or carry a dark tone into the main experience.

### 7.2 Tone

• Delightful, dumb, colourful, toy-like, physical, and slightly wrong.

• Humour comes from ordinary shopping objects and retail behaviour being treated with absurd seriousness.

• Alien technology should feel like over-engineering applied to mundane shopping problems.

• Destruction and collisions should read as slapstick, not injury or cruelty.

• The game can be chaotic without becoming visually dirty, gritty, or cynical.

### 7.3 Player Characters — Aliens

The player characters should be simple enough to animate clearly from a high isometric camera but distinctive enough that somebody can recognize “the Marmart Carts alien” from a short video. The current inspiration direction is the memorable toy-like absurdity of Katamari combined with the simple, readable character appeal of Minions — used as reference points, not as a target to copy.

• Strong silhouette before costume detail.

• Large, readable head/body relationship and exaggerated reactions.

• Simple arms or disconnected bubble-like hands are acceptable if they improve animation readability and production scope.

• Four-player identity must remain readable through player colour, face/accessory variation, or another high-level cue.

### 7.4 NPC Shoppers

NPC shoppers are supporting comedy and traffic, not hero characters. The current preferred direction is cute roly-poly / toy-like animal shoppers, or another similarly soft chibi design that makes being knocked over feel harmless and funny. The fiction does not need to explain them heavily; they can simply be another imperfect reconstruction created by the aliens.

• NPC silhouettes should be simpler and less visually dominant than the player aliens.

• They should wobble, roll, bounce, or recover in ways that communicate toy-like slapstick.

• Their colours should avoid competing with critical player-colour readability.

### 7.5 The Hypermarket as a Misunderstood Human Archive

The Hypermarket Arena is not a perfectly realistic supermarket. It is an alien-built reconstruction assembled from fragments of human culture. This allows normal departments, country-inspired markets, holiday Sections, seasonal displays, electronics, toys, seafood, and other retail ideas to coexist without forcing a completely new map for every theme.

The inconsistency is intentional: the aliens are reconstructing shopping from incomplete information. A Korean market beside Frozen Foods beside a Halloween aisle isn't a lore problem—it's the world's identity.

### 7.6 Visual Hierarchy for Gameplay

**1. Players / Leading Carts:** Highest priority. Direction, ownership, drift state, danger, and active Ability must read immediately.

**2. Cart Chain:** Chain length, Capacity state, dropped carts, and high-value cargo should remain legible in motion.

**3. Powerups / Hazards / Sale Events:** Gameplay objects and active opportunities need strong silhouettes and effects that survive split-screen scale.

**4. Environment / NPC Shoppers**: The Hypermarket should feel alive and charming but must visually support the first three layers rather than compete with them.

**Post-VGX HUD direction.** Remove the numerical cargo meter. Let the grocery pile show the load. When Overload slows the cart, show a clear warning beside the Hype meter and clear it when normal speed returns.

**Keep eyes on the cart.** Show drift readiness through wheel effects and a sound cue. Teach faster Hype recovery on short chains through a brief tip. Leave the HUD free of a permanent rate icon.

### 7.7 Art Direction Guardrail

**Shopping object first; alien misunderstanding second.** A giant tomato summoned by absurd alien technology still reads as Marmart Carts. A generic plasma rifle does not. Sci-fi should amplify the shopping joke instead of replacing the shopping identity.

# 8.0 Content Design Rules

### 8.1 Store Section Template

A new Store Section is the main scalable environment-content unit of Version 4.0. It should fit a shared Section slot and add personality without requiring the whole Hypermarket Arena to be rebuilt.

|  |  |
| :-: | :-: |
| **Section Question** | **Required Answer** |
| Theme / visual hook | What shopping culture, department, food category, country, or festival does this Section represent? |
| Top-down layout hook | What makes navigation through this slot different while still respecting the standard footprint and entrances? |
| Goods | What objects naturally appear here and what Capacity / value roles do they support? |
| Signature Powerup(s) | What 1–2 items from this Section can become funny combat tools? |
| Optional local behaviour | Is there one readable hazard, prop interaction, or Sale Event twist worth adding? |
| Production kit | Which props, materials, signs, shelves, and VFX can be modular and reused? |

### 8.2 Powerup Rule

• Prefer familiar grocery and shopping objects over abstract weapons.

• The effect should be explainable in one sentence and readable from the visual gag.

• Powerups should create openings, movement problems, or positioning decisions rather than direct one-button victory.

• Examples: Tomato Packs, Ice Cubes, Cola + Mentos, Strong Fan, Banana Peels.

### 8.3 Ability Sample / Ability Rule

• An Ability should break or exaggerate one normal rule in a visible way.

• The Ability Sample choice should be quick: 2 random options, choose 1 for the next Round.

• Use cooldowns and clear telegraphing when an effect is strong.

• Avoid invisible stat math. If the effect is numerical, translate it into something physical, oversized, or funny where possible.

• Abilities may enhance familiar shopping items or introduce limited alien nonsense, but the shopping identity should remain dominant.

• Examples: Tomato King, XL Cola, Super Slippy Banana, Stasis, Time Control, telegraphed Laser, short Flight / Jump Engine.

### 8.4 Marmart Policy Rule

• A Marmart Policy is global, easy to announce, and changes how one or more Rounds behave for everyone.

• Opening Policies may last the whole Match; Policy Updates normally last one Round.

• Business as Usual is a valid result and creates no additional rule change.

• Prefer effects that use the same controls and core verbs, creating a new social problem rather than a standalone mini-game.

• Policies that can stack must define compatibility so combinations remain readable.

• Examples: Blackout, Tomato Rain, Private Checkout, Hot Potato, Golden Burger, Absolute Chaos.

**Future Policy idea.** Let players sacrifice tail carts to extend Speed Up. Test whether chasing down a rival feels worth giving up part of the chain. Keep this out of ordinary Rounds.

### 8.5 Sale Event Rule

• A Sale Event is temporary and location-focused: it tells players what area or resource matters right now.

• Its main purpose is to concentrate players into shared spaces and create conflict over carts, groceries, Powerups, or another opportunity.

• Sale Events should be strongly announced and visually telegraphed.

• Unlike Marmart Policies, Sale Events do not redefine the global rules of the Round.

**Later playtest.** Make the last Flash Sale batch easy to recognise. Once the floor clears, players should spot who has the groceries and decide whether to give chase. Tune supply and timing around those encounters.
