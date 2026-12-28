# Stilargo — Scenario: Pharmacy

Status: **all steps (1–12) are in code, and FL is content with it for now** (2026-12-28). Act 1 has not been measured again on the real rules.

## Handover (2026-12-24)
- The exe has played the whole run by itself to a win, with weakened mutants (see "Self-played run"). FL has started
  playing it.
- **Act 1 may be too hard.** With the real rules the self-player got the bandages nearly every time and then mostly died,
  before zombies stayed distracted longer. Measure or play it again.
- **Frames outdoors** late in a run were slow because every mutant's step had its sound traced (`PlayerEars`). Fixed on
  2026-12-24, but not measured again with 40 mutants.
- Step 9 (window barricades) has been read through and its tests pass. Its numbers and the siege's are calculated, not
  played.
- Climbing and peeking work in the exe (self-played run). Mutants still use their walking animation on the sill.
- A knife does 1.5 of a mutant's 60 health on purpose, so one that has noticed you has to be escaped, not fought.
- Look rounds: 9 of 10 used. Light values are in `Lighting.json` (`flashlight…`, `soldierGlow…`, `darkHouse…`). Round 7
  made the sight cones fainter (`SightCones.json` `opacity`) and hid the scavenger's health bar while out of sight;
  rounds 8 and 9 were for the light over the bandages.
- Bandages: one in the guarded room, in a white first-aid case on top of the low furniture furthest from the door, with
  the key beside it and a soft light over it. The case is a stand-in built in code (`FirstAidCase`).
- Found on the way, not changed: with the hill off in `Hill.json`, the normal match has no running clock, rival AI or
  win and lose, because `HillRivalInstaller` switches off the object they are on.

## Goal
A short commando-style mission that explores early gameplay: patch yourself up in a dark house, prepare it as a safe
house, sneak out, take something, get back and hold. It reuses the start house, stealth, doors, sound and first aid
that already exist.

## The run

**Act 1: the dark house** (new)
1. You wake up hurt in the start room. It is almost dark. You limp, and one zombie hit takes you down.
2. A flashlight lies on the floor, still on. Pick it up: from now on it is your light, also when you peek past a door.
3. A zombie patrols the room with the bandages. You have no weapon and can't knock it out: sneak past it or lure it away.
4. Use the bandages: the limp is gone and you survive one hit.
5. With the bandages lies a key. It opens a cupboard in another room with the knife in it.
6. With the knife you can take zombies down. The one upstairs stands between you and your companion.

**Act 2: the pharmacy** (as agreed on 2026-12-23)

7. Your companion is hurt too, and bandages don't help. Their condition gets worse over time.
8. Search for planks and barricade the house.
9. Sneak to the rowing boat, cross the canal and sneak to the pharmacy.
10. Meet a rival scavenger who is after the same medicine.
11. Find the key to the locked storeroom, or force it (loud).
12. Take the medicine. Mutants are drawn in.
13. Row back, get home, hold the house and treat the companion.

**Win:** the companion is treated and alive, and the attack on the house is over.
**Lose:** the companion dies, or all the soldiers you control die. In act 1 that is only you.

## Decided
- Scenario name: Pharmacy.
- You start hurt: low health and a leg wound, no timer (2026-12-24).
- A leg wound makes a soldier limp at 70 % speed, in every match, now that there is a limp animation (FL, 2026-12-24). They
  can still jog, limping.
- Zombies notice the flashlight; L switches it off and on (FL, 2026-12-24, see "Expansion").
- No bare-hand knock-out without a knife. The knife unlocks both the knock-out and the takedown (2026-12-24).
- Barricading and listed-but-unbuilt early features are wanted.
- Rival scavenger you can choose to trust and take along. Once trusted they stay loyal.
- Locked storeroom, companion worsening in stages, companion joins as a soldier after winning.
- Other scavenger choices: trade and part (give supplies, they leave), or take them down.
- Barricades can break, so the defence has tension (`Doors.json` `barricadesCanBreak` is now `false`).
- Match timer, rival AI and territory are off during the scenario.

## Where the code stands
Found by searching the code; nothing was played.

| Exists | Missing |
| --- | --- |
| Searching, keys, bandages, the knife and its popup | Finds in a fixed order; a key that fits a cupboard in another room |
| Leg wounds that slow you down | Starting hurt, no jogging while hurt, bandages that treat the leg (they only give 60 health) |
| Takedown (needs the knife), knock-out with bare hands, pebble and bottle distraction | Knock-out that needs the knife; carrying and hiding bodies |
| A zombie in a random ground-floor room, another upstairs | A zombie in a chosen room |
| A lantern light that hangs over the soldier indoors | A flashlight: beam, model in the hand, lying on the floor |
| Sound waves, door peeking (100° view), slamming | Sight cones on screen, window and corner peeking, window climbing |
| Barricading outside doors with planks | Barricading windows |
| One walkable start house, the same every match (five rooms downstairs) | A second walkable building |
| Human soldiers and rival units | A neutral person you can talk to and recruit on the spot |
| | Medicine item, scenario flow, goal line, win and lose |

## How act 1 works

**Being hurt.** You start with 30 % health (75 of 250; a zombie hit does 85) and a leg wound, so you limp at
70 % speed. Below 40 % you don't heal by yourself. New: no forcing locks while hurt. A bandage gives 60 health and now
also treats the wounded arm or leg. That last rule applies to every match, not only this scenario.

**The order of the finds.** Nothing stops you from walking to the knife first, so the knife's cupboard is locked, its key
lies with the bandages, and you are too weak to force it while hurt. Every room now holds bandages and the first drawer
holds the knife; in the scenario only the rooms below do. Bottles and planks stay where they are.

| Find | Where |
| --- | --- |
| Flashlight | On the floor of the start room, switched on |
| Bottle (to lure the zombie) | Drawer in the start room, as now |
| Bandages and the key | Guarded ground-floor room, in plain sight on the piece of furniture furthest from its door |
| Knife | Locked cupboard in another ground-floor room |
| Companion | Upstairs, in the room of the second zombie |

**The flashlight.**
- It replaces the lantern in the scenario. In a normal match the lantern stays.
- The beam starts at the soldier's hand and points where the soldier faces. It casts shadows, so furniture and door
  frames show. A faint glow around the soldier keeps them readable from the high camera.
- Before you have it there is only that faint glow, the light from the windows and the flashlight on the floor.
- While peeking, the beam starts just past the door and covers what the peek shows. It turns along with A and D.
- It is on inside walkable buildings and off outside. No key and no battery, since light has no downside yet.
- It is held in the left hand; the right hand keeps the knife or pistol. With a rifle it sits under the barrel.
- The fog of war doesn't change: what the soldier can see is the same with and without the flashlight.

**Settings.** New `Assets/StreamingAssets/Config/Pharmacy.json`: scenario on or off, start health, and the rooms for the
bandages, knife and companion. The flashlight's brightness, angle, range and colour go in `Lighting.json` next to the
lantern, because they must match each preset's exposure. Look rounds then need no rebuild.

## Steps, in build order
Each step ends with EditMode tests for its new Core rules, a Windows build and something to try in the exe.

| # | Step | Done when | Agents |
| --- | --- | --- | --- |
| **Act 1** | | | |
| 1 | **Hurt start:** scenario switch, `Pharmacy.json`, wounded start, bandage treats the wound, going down ends the run | You limp until you use a bandage; with the switch off a match plays as before | main session, unity-tests, unity-build |
| 2 | **Fixed finds:** chosen rooms, key for another room's cupboard, knock-out needs the knife, goal line on screen | Light, bandages and knife can only be found in that order | main session, unity-tests, unity-build |
| 3 | **Flashlight:** pick it up, beam, peeking; a simple stand-in shape for the model | The house is dark before and readable after; a peek lights the next room | main session, unity-tests, unity-build |
| 4a | **Flashlight model:** free CC0 model, or a small one made in Blender if none fits | It lies on the floor and sits in the hand | asset-scout, blender-builder, unity-build |
| 4b | **Look rounds** on the dark house and the beam, fixed cameras, up to ten | FL likes it in the exe | main session (whole loop) |
| **Act 2** | | | |
| 5 | **Pharmacy building:** a second walkable house from the start-house generator, smaller, at a fixed spot and seed | You can walk in, search and use its doors; the start house still works | main session, unity-tests, unity-build |
| 6 | **Scenario flow:** companion upstairs with worsening stages, medicine item, win and lose | The run can be won and lost without the steps below | main session, unity-tests, unity-build |
| 7 | **Scavenger:** meeting, three choices, trusted scavenger is a selectable soldier | Each choice works in the exe | main session, unity-tests, unity-build |
| 8 | **Storeroom and return:** key or forced door, mutants drawn to the house, breakable barricades | The defence happens after taking the medicine | main session, unity-tests, unity-build |
| **Extra** | | | |
| 9 | **Window barricades** | Mutants can attack windows; planks stop them | main session, unity-tests, unity-build |
| 10 | **Sight cones** | Cones show what each nearby mutant can see | main session, unity-tests, unity-build |
| 11 | **Carry and hide bodies** | A found body alerts mutants; a hidden one doesn't | main session, unity-tests, unity-build |
| 12 | Window climbing, then corner and window peeking | Only if there is time | main session, unity-tests, unity-build |

Cut from the bottom. Steps 1–4 are act 1 and playable on their own; steps 1–8 are the whole scenario. Act 1 goes first
because it needs only the start house, while step 5 is the biggest risk.

## Changes from FL, in code since 2026-12-24
1. **Limp:** first switched off for want of an animation, back since there is one: see "Decided".
2. **Drawer sound and animation line up:** both started together, but the drawer moved for 0.5 s while its recordings ran
   for about 0.8 and 1.1 s. Drawers now take 0.7 s and cupboards 1.1 s (`StartHouse.json`), and the recordings are trimmed
   to that. Still to check by ear in the exe.

3. **The bandages near the zombie are clearly visible:** see "Handover". The light is `findGlow…` in `Lighting.json`.
4. **The run is a tutorial:** below the goal, one hint at a time says what to do and with which key or click. It goes once
   the player has done it, and never pauses the game. Hints about things that can be skipped go after 20 s
   (`Pharmacy.json` `tutorial`, which also switches them off). The texts are in `PharmacyTutorial`.

## How step 12 works
- **Climbing:** left-click a ground-floor window from either side. The clip is made in code (`ClimbClipAsset`). It takes 2 s and is heard 5 m away (`Pharmacy.json`
  `windows`). Not while wounded, and not through planks.
- **The storeroom's windows are boarded up from inside**, or a climb would make its key pointless.
- **Peeking (V):** also over a window sill, round the frame of an open door, and round the outside corners of a house.

## Expansion (FL, 2026-12-24)
- **Light gives you away.** With the light on, indoors, you are 1.6 times as visible, and a zombie that is shone on for
  0.6 s goes to look where the light comes from, also when it is lit from behind or from under a door. L switches it.
  Ordering a takedown switches it off. `Pharmacy.json` `flashlight`.
- **Longer distracted** (FL, 2026-12-24, after playing). A lured zombie stays distracted for 20 s, in every match
  (`Mutants.json` `searchSeconds`), and in the scenario keeps its back turned for the first 8 (`Pharmacy.json`
  `mutantInspectSeconds`). They also search 20 s for a soldier they lost.
- **Lured zombies avoid you** (FL, 2026-12-24, after playing). One that only heard something turns towards it the way that
  doesn't sweep its view over the nearest soldier, and looks round with its back to them (`AvertedLook`), in every match.
  One that has seen you searches all round as before. Built, not yet played.
- **Difficulty** (FL, 2026-12-24). Easy, Normal and Hard at the top of the Esc settings page, saved per player, counting
  from the next restart. `Difficulty.json` multiplies the numbers of the other files (Normal is 1): notice time (light
  included), sight range, distraction time, mutant damage, companion time, plus or minus mutants per siege wave. The mutant
  numbers count in every match. Photo tours and self-played runs always use Normal. The numbers of Easy and Hard are a
  first guess, not yet played.
- **Story difficulty** (FL, 2026-12-25). God mode, before Easy in the same setting: the player's soldiers take no damage
  (`isPlayerInvulnerable`) and the companion doesn't get worse (`isCompanionStable`). The first wound still needs its
  bandage, and mutants are as on Easy. God mode counts as soon as Story is picked (2026-12-26); the mutant numbers
  need a restart.
- **The companion is in plain sight** (FL, 2026-12-25, after playing). They lay a metre too low, under
  the upstairs floor. They now lie on open floor, clear of walls, furniture, solid props and doorways (`CasualtyPlacement`), under the same soft
  light as the bandages (`findGlow…` in `Lighting.json`) until they are treated.
- **Light button.** The light has a button with its key among the orders, once a selected soldier carries a flashlight.
- **The way to the pharmacy.** Thickets nobody sees over stand left and right of the straight line in turn; three mutants
  walk up and down across it. `Pharmacy.json` `way`.
- **Across the canal** (FL, 2026-12-28). The pharmacy stands on the other bank and the small rowing boat is the only way
  there and back: left-click it and everyone selected walks to it and rows over. It stays where it was left, and mutants
  can't follow. Thickets and patrols now cover both stretches, from the house to the boat and from the boat to the
  pharmacy. `Pharmacy.json` `crossing` and `way`. The companion gets 40 s more per stage for the longer trip.
- **More to find.** Three notes that tell what happened and where the storeroom key is, and a few extra supplies.
  `Pharmacy.json` `hiddenFinds`; a note must stay true when the key's room changes.

## Starting anywhere
`Tools/PlayTest.cmd` asks where to start and with how many soldiers, and opens the built game there to play by hand. The
same without the menu: `Stilargo.exe -start <House|Boat|Pharmacy|Storeroom|WayBack|Home> -soldiers <1-3>`. Whatever comes
before that place counts as done. `start` in `Pharmacy.json` is what the exe does without `-start`.

## Self-played run
The exe can play the whole scenario by itself, with the clicks and orders of a player, and logs each step, hint and hit:

```
Builds/Windows/Stilargo.exe -playtest <folder> -playtestSpeed 4 -playtestDamage 0.01 -logFile <log>
```

`-playtestDamage` and `-playtestSight` are the shares of a mutant's damage and sight that count: 0.01 and 0.1 to try every
step, 1 and 1 for the real rules. `-playtestFirstAct` stops at the knife; `-playtestCrossing` only takes the
boat to the pharmacy and back, and `-playtestSquad` takes two soldiers over and three back.
Lines start with `[Playtest]`. It plays clumsily, so its hits say little about how hard a person finds it.

On 2026-12-28 it played from start to a saved companion with the boat both ways (weakened mutants, speed 4). The
medicine reached the companion with about 6 of the 14 minutes left. Only the takedown failed: a mutant kept noticing it.
It runs from hunters to either floor, past none of them, and selects its soldier again after a stray click in the window.

## Risks
- **Darkness (step 3).** Too dark and you can't play from the high camera, too light and the flashlight doesn't matter.
  Expect to tune this in the look rounds.
- **The guarded room (step 2).** It must have room to pass behind the zombie. Try the candidate rooms in the exe and pick
  the best; if none works, shorten the patrol.
- **Pharmacy building (step 5).** `CitySpawner`, `CombatInstaller`, the cutaway, fog, sound and doors appear to assume one
  start house. Check how far that goes before starting act 2. Fallback: the pharmacy is a second wing or ground floor
  near enough to share the start house's systems.
- **Window openings (steps 9 and 12).** Barricading and climbing them touches the NavMesh and sight through windows.
- **Little new art.** The flashlight is the only new model; more Blender runs would use much of the time.

## Before starting
- Add a `CollaborationNotes.md` entry with step 1: this changes shared systems.

## Open questions
The assumed answer is used unless FL says otherwise.
1. Is the flashlight lying on the floor, switched on (assumed, so you can find it in the dark), or in a drawer?
2. Does the beam point where the soldier faces (assumed), or follow the mouse while standing still?
3. Is the companion upstairs behind the second zombie (assumed), so the knife has a use right away?
4. How should the scenario start: a config switch, on by default (assumed), or a menu entry?
5. How does the scavenger talk: a few buttons with one line of text each (assumed)?

## Ideas for later
**Zombies notice the flashlight** (built on 2026-12-24, see "Expansion"; what is left of the idea):
- Zombies could walk towards a light they see in another room, which also makes it a lure.

---

# Second scenario: Generator (idea)

The safe house needs power. A generator part sits in a workshop across the canal.

1. Take the ferry over.
2. Sneak through the workshop and find the part.
3. It is too heavy to fight with: whoever carries it walks slowly and can't shoot. Put it down to fight.
4. Setting it down or dropping it makes noise.
5. Call the ferry and hold the quay until it arrives.

**What it explores:** splitting roles between two soldiers, carry or fight, and holding ground in the open.
**Reuses from Pharmacy:** scenario flow, second walkable building, companion as second soldier.
**New:** a heavy item (the carrying of wounded soldiers may be a starting point), ferry calling and waiting
(the ferry exists; how it is called has not been checked).
