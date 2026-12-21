# Stilargo — Phase 3: The stealth opening

## Context
Phase 2 is done (PRs up to #50). PR #51 (FL) gives each match one unarmed starting soldier, turns the hill off, adds more monsters and splits the sides with a bridgeless river.

Phase 3 changes **how a match starts**. You begin with one character in one room of a big, walkable house. At first you see only that character and that room. You search outward room by room, then the floor, then the building, then the street, and the existing territory game grows from there. The opening plays like a small-squad stealth and tactics game (vision cones, sneaking, noise, line of sight through doors and windows, precise control of a few characters). These are mechanics only; no names, art, characters or levels from existing games.

**Phase 3 goal:** a match that opens as solo stealth inside the start house, with mutants as the threat, and turns into the current RTS territory game without a mode switch.

## Decisions (Ci, 2026-12-09)
| # | Topic | Decision |
|---|---|---|
| 1 | Phasing | This is phase 3. Reassessment ideas (day-night, fatigue, work assignments) come later. |
| 2 | Interior geometry | Mix: layout and grey-box generated in code from `InteriorLayout`; FL's kit pieces swap in later. |
| 3 | Size | Only the start house is big at first (rooms ~6–10 m, storeys ~3.5 m, all in config). The whole town scales later (step 10). |
| 4 | Which interiors | Only the start house is walkable at first. Movement inside uses the Unity NavMesh through its doors. |
| 5 | Camera inside | Cutaway: roof and floors above the viewed floor hidden, walls facing the camera cut to low stubs, back walls full height. RTS camera stays. |
| 6 | Vision inside | True line of sight on a fine grid. Walls, closed doors and tall furniture block sight. |
| 7 | Searching | A character inside a room searches it (time and loot). A weapon can be found. The building-wide order stays for the RTS game. |
| 8 | Enemies | Mutants inside and around the start house. |
| 9 | Stealth set | Vision cones, crouch/prone, noise, suspicion; plus knock-outs, hiding bodies and distractions. Alarms later. |
| 10 | Rival | Starts as now (no opening). |
| 11 | Timing | Recruitment, economy, rival AI and the match timer run from minute 0. |
| 12 | River | Crossed by boats. |
| 13 | AI vs AI / headless `[Match]` | Skip the opening: both sides start as now. |
| 14 | Control | Clicks only. Context actions: doors, stairs, peek, windows. |
| 15 | Visuals | Grey-box interiors first; FL is told afterwards (CollaborationNotes) and dresses them later. |
| 16 | Design docs | `GameConcept.md` 5.1 updated: furniture now blocks movement and sight. |

Consequence of 10 + 11 + 12: the rival can cross by boat while you are still inside. The boat timing and cost (config) decide how much quiet time the opening gets.

## Steps (in build order)
Each step is one playable change with EditMode tests for its Core rules, tunables in JSON config, a Windows build and a CollaborationNotes entry. Ci decides on commits after each step.

### Part A: The start house
1. **Interior layout (Core only)**
   - `InteriorLayout`: per floor a cell grid; rooms as rectangles; walls, doors, windows and stairs as edges between cells; furniture as cells that block movement and/or sight (tall vs low).
   - A seeded planner builds it from the plot and the `Interiors.json` templates. Existing `BuildingInterior` rooms map onto layout rooms, so search, garrison slots and the building panel keep working.
   - Config: `Interiors.json` gains a layout section (cell size, room sizes, storey height, door and window widths, furniture density per room kind).
   - **Work on one isolated house first.** The layout targets a single start house standing alone on open ground somewhere on the map (on the player's side of the river, away from other buildings; position and size from config). With no neighbours around it, the progress is much easier to see in the exe. Interiors for town houses come later (step 10).
   - Nothing visible yet beyond that house's plot being reserved.
2. **Start house: big, built and walkable**
   - The isolated house from step 1 becomes the start house, larger than the town's houses (size from config).
   - Grey-box geometry generated from the layout with `HdrpMaterials`: walls, doors, stairs, windows, furniture. Placeholder materials are easy to swap for FL's kit.
   - NavMesh through its doors and stairs. The starting soldier spawns in one room.
   - Camera cutaway: roof and upper floors hidden, near walls cut to stubs, one floor viewed at a time.
   - AI vs AI and the headless check skip this and start as now.
   - **Status (2026-12-11): steps 1 and 2 built together** on `feature/start-house`. Differences from the text above: the layout and look live in their own `StartHouse.json` (room names still come from an `Interiors.json` template); the house is built at runtime with HDRP/Lit placeholder materials (`StartHouseMaterials`), since `HdrpMaterials` is editor-only; mapping `BuildingInterior` rooms onto the layout moves to step 4, when the house can be searched.
3. **Interior vision and fog**
   - Units get a floor. Indoors, sight is ray-cast over the layout grid; open doors and windows connect rooms and the outside.
   - At the start, only the character and their room are visible; the outdoor fog stays black.
   - Hooks into the existing two-layer fog (`Core/Fog`) so seen/explored work the same indoors and out.
4. **Searching by the character**
   - A "search room" action for a character in an unsearched room (time and loot by room kind, as now). Loot can include a weapon, which arms the unarmed starting soldier.
   - Room → floor → building progress shows in the building panel; the building-wide order stays for other buildings.

### Part B: The river
5. **Boats across the river**
   - Boats at set landing spots let units cross the canal (crossing time, capacity, spots and any cost in config).
   - The rival AI and AI vs AI use them, which ends the stall from PR #51.
   - Touches FL's canal and river work; see "Touches FL's work".

### Part C: Stealth
6. **Stealth core**
   - Vision cones on enemies (angle, range, close-range awareness, blocked by the layout).
   - Stances: standing, crouched, prone (speed, noise, visibility).
   - Noise events reuse `Sound`; closed doors muffle them.
   - Suspicion per enemy: unaware → suspicious → detected, rising with visibility and noise.
   - HUD: cones and noise rings for the selection.
7. **Mutants that sneak and search**
   - Mutants in and around the start house get idle posts, patrols, investigate-noise and search-last-seen behaviour, driven by the step 6 rules.
8. **Precise actions**
   - Click context actions: open/close door, take stairs, peek (around a corner or through a door), climb through a window.
   - **Status (2026-12-19):** doors that open and close are built on `feature/doors`, with outside doors that can be barricaded using planks and mutants that bash shut doors. Peeking past shut doors is built (V, 2026-12-21). Peeking around corners and climbing through windows are still open.
9. **Knock-outs, bodies and distractions**
   - Knock out an unaware mutant from behind; carry and hide bodies (found bodies raise suspicion); throw an object to make noise and lure enemies.

### Part D: Growing into the RTS
10. **Scale up**
    - Bigger plots and storeys for the whole town; walkable interiors for more buildings; FL dresses the interiors and adapts the building kit to cutaway shells.
    - Needs a profiling pass first (FL measured ~30 fps at 4K, GPU-bound).

## Touches FL's work
- **Building kit and baked houses** (`Tools/Art/canal_kit.py`, `house_bake.py`, the house roll-out): those shells are closed, and the windows fake an interior with glass, curtains and a dark room behind. The start house uses its own cutaway grey-box instead (step 2); step 10 needs the kit to support cutaway shells.
- **`World.prefab` and NavMesh bake** (`WorldPrefabBuilder`): steps 2 and 5. Regenerate, never merge YAML.
- **`MainSceneCreator` / `Main.unity`** (FL changed them in PR #51): step 2 spawns the start soldier inside the start house.
- **Fog** (`Core/Fog`, fog render pass): step 3.
- **River and canal** (`CanalTownGenerator`, `Town.json`): step 5.

## Out of scope (later)
- Alarms (building, block, area); infiltrating rival buildings with the same stealth rules.
- Light and darkness, the day-night cycle, fatigue, work assignments (GDD addendum v0.3).
- A rival opening, a stealth AI for the player's side.
- Dressed, photoreal interiors (FL, after step 10).

## Verification
- EditMode tests for every new Core rule (layout, interior sight, search action, boats, suspicion, stances, noise, knock-outs).
- In the exe: start in one room seeing only that room; search outward through floor and building; sneak past or knock out mutants; find a weapon; leave the house; the rival arrives by boat; the territory match goes on as before.
- AI vs AI and the headless `[Match]` check still run to an end.
