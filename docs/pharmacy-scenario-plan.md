# Stilargo — Scenario: Pharmacy

Status: **scope agreed** (2026-12-23). To be built in one 5-hour usage window on 2026-12-24.

## Goal
A short commando-style mission that explores early gameplay: prepare a safe house, sneak out, take something,
get back and hold. It reuses the start house, stealth, doors, sound and first aid that already exist.

## The run
1. Your companion is hurt in the start house. Their condition gets worse over time.
2. Search for planks and barricade the house.
3. Sneak to the pharmacy.
4. Meet a rival scavenger who is after the same medicine.
5. Find the key to the locked storeroom, or force it (loud).
6. Take the medicine. Mutants are drawn in.
7. Get home, hold the house and treat the companion.

**Win:** the companion is treated and alive, and the attack on the house is over.
**Lose:** the companion dies, or all the soldiers you control die.

## Decided
- Scenario name: Pharmacy.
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
| Barricading outside doors with planks | Barricading windows |
| Takedown, knock-out, pebble and bottle distraction | Carrying and hiding bodies |
| Sound waves, door peeking, slamming | Sight cones on screen, window and corner peeking, window climbing |
| Searching, keys, bandages | Medicine item, scenario flow, win and lose |
| One walkable start house | A second walkable building |
| Human soldiers and rival units | A neutral person you can talk to and recruit on the spot |

## Steps, in build order
Each step ends with EditMode tests for its new Core rules, a Windows build and something to try in the exe.
Tunables go in a new `Assets/StreamingAssets/Config/Pharmacy.json`.

| # | Step | Done when | Agents |
| --- | --- | --- | --- |
| 1 | **Pharmacy building:** a second walkable house from the start-house generator, smaller, at a fixed spot and seed | You can walk in, search and use its doors; the start house still works | main session, unity-tests, unity-build |
| 2 | **Scenario flow:** start switch, companion with worsening stages, medicine item, win and lose | The run can be won and lost without the steps below | main session, unity-tests, unity-build |
| 3 | **Scavenger:** meeting, three choices, trusted scavenger is a selectable soldier | Each choice works in the exe | main session, unity-tests, unity-build |
| 4 | **Storeroom and return:** key or forced door, mutants drawn to the house, breakable barricades | The defence happens after taking the medicine | main session, unity-tests, unity-build |
| 5 | **Window barricades** | Mutants can attack windows; planks stop them | main session, unity-tests, unity-build |
| 6 | **Sight cones** | Cones show what each nearby mutant can see | main session, unity-tests, unity-build |
| 7 | **Carry and hide bodies** | A found body alerts mutants; a hidden one doesn't | main session, unity-tests, unity-build |
| 8 | Window climbing, then corner and window peeking | Only if the window allows | main session, unity-tests, unity-build |

Cut from the bottom. Steps 1–4 are the playable scenario; I doubt all eight fit in one window.

## Risks
- **Step 1.** `CitySpawner`, `CombatInstaller`, the cutaway, fog, sound and doors appear to assume one start house.
  Check how far that goes before building anything else. Fallback: the pharmacy is a second wing or ground floor
  near enough to share the start house's systems.
- **Window openings.** Barricading and climbing them touches the NavMesh and sight through windows.
- **No new art.** Blender runs would use much of the window.

## Before starting
- `feature/lighting-panel` has many uncommitted changes, including C# files. Commit or set them aside first.
- Then branch `feature/pharmacy-scenario`, after checking for conflicts with `main`.
- Add a `CollaborationNotes.md` entry: this changes shared systems.

## Open questions
1. How should the scenario start: a config switch (assumed) or a menu entry?
2. How does the scavenger talk: a few buttons with one line of text each (assumed)?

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
