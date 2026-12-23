# Start house visual upgrade

Planned 2026-12-22 for branch `feature/improve_iter_1`. Decisions that apply to everything below:

- **Quality first (FL, 2026-12-22).** 60 fps at 4K stays the goal, but it is reached by optimizing later. Never lower the
  quality of an asset to save frame time: no triangle, texture, draw or decal limits. Measure and report the cost.
- Choices 1-3 in section 8 follow the recommended answers. Choice 4: this run stops after L1 and L2, and FL judges
  the exe before L3 starts.
- FL's uncommitted work was archived in `Builds/Backups/` before the run started.

**Target:** a grey-daylight, century-old room that reads at a glance. Painted plaster fallen to brick, silver-grey boards, dark corners, and litter along the walls with a clear middle.
**Judge by:** `ConceptArt/PostApocalyptic/House_1_living_room_100_years_closeup.png` for light and colour, and `House_1_living_room_100_years.png` for layout. Company of Heroes 3 sets the quality bar only.

I ran no builds or tours. "Measured" comes from logs, FBX files or image pixels. "Est." is my estimate.

## 1. Current state

**What it's made of**
- C# (`StartHouseBuilder`, `StartHouseShell`) places invisible boxes for colliders and NavMesh, and hangs Blender modules on them.
- Modules are 2 m wall panels, 3 x 2 m floor modules, windows, stairs, roof, plinth and string course.
- Rooms hold only chests, cupboards, doors, one rubble strip and ivy.

**When a player sees the closed, roofed house**
- `StartHouseCutaway.ViewedFloor()` opens the house while any living player soldier is inside the footprint at any camera distance, or while a peeking soldier's eye is inside it.
- The match starts with a soldier inside. The closed house therefore appears only once everyone has left. AI vs AI never adds the cutaway, so it is always closed there.
- The roofless "facade" shots are the code working as written: every tour starts with a soldier in the hall. **No tour of the current shell shows its roof or closed facade.**
- When open, the camera-side walls are 0.6 m stubs and the far walls show their inside faces.
- **Effort split I recommend:** about 75% interior, 15% ground and wall foot (visible in both states), 10% closed exterior.

**Why it looks poor, by impact at the game camera**
1. **Brown, dark light.** Even under `ashenOvercast`, the background beyond the map is sRGB (129,106,87) and lit paving is (137,106,73). The game floor is (55,43,37); the concept floor is about (123,115,105). All measured. The normal game also picks a random preset, and `mistyMorning` looks orange.
2. **Half the inner wall faces are bare brick.** `plaster()` in `build_start_house_shell.py` covers one face only, so each partition gives one of its two rooms a dark brick wall.
3. **Empty rooms.** There is no dressing and no difference between room kinds.
4. **Wrong furniture and floor colour.** Cupboards are cream and look like new pine. Boards are chocolate brown, with a straight seam every 3 m.
5. **Clean stone rim.** The string course stays on top of the opened walls and reads as a tan picture frame.
6. **Surroundings.** Clean paving, a ring of blocks, and plane-tree crowns over the house.
7. **Distorted modules.** Every panel is a 2 m model scaled to fit, so 0.5 m and 1.5 m stretches get squashed bricks.
8. **Ivy and ferns in the wrong places.** Ivy hangs on inner walls, away from windows.
9. **Closed exterior.** Roof tiles have flat colour with no scan. Its in-game look is unreviewed.

**Hidden cost:** a 2 m tall wall panel is 21,000-28,600 triangles (measured). The house is about 2.3 M at full detail (est.), before Mesh LODs. Much of that may be faces nobody can see. Remove only those; anything visible keeps its detail or gains more.

## 2. Asset-list rows

| Group | Rows |
|---|---|
| Exists, keep | H04, H05, H06, H07, H12, H19 |
| Exists, rework | H01, H02, H03, H10, H11, H44 (sills only), E01 |
| New, L1-L2 | H13, H14, H20-H24, H26-H29, H31, H32, H38, H40, H41, H45 |
| New, L3 | H08, H25, H30, H33, H34, H35, H37, H42, H43, H47 |
| Left out: P3 | H09, H36, H46 |
| Left out: weapon or animation code, no effect on the room | H15-H18, A02-A05, A11 |
| Left out: separate door-effects, sound and HUD jobs | E03, E04, V03, V08, U03 |
| Left out: people | C01 |

## 3. Build steps

"C#" means the main session, since no project agent covers it. Rebuild `World.prefab` once, at the end.

### Step 0: free checks on today's exe (parallel)
- **0a. Light trial (photo-tour).** Edit only the exe's `StreamingAssets/Config/Lighting.json` and shoot 3 variants of `ashenOvercast`. Start from sun 6500 K, pitch 55, 15,000 lux, softness 8; fill 6,000 lux at 7000 K; fog 600 m.
- **0b. Cast question (art-diagnoser), only if 0a stays brown.** Does the cast come from the sky/fog colour or from the split toning in `PhotorealVolumeProfile`?
- **0c. Closed baseline (photo-tour).** Set `"enabled": true` in the exe's `AiVsAi.json`. By the code this shows the closed house; untested with a tour. Restore both files afterwards.

### L1: massing, value, light

**L1.1 Light (C#/config).** Put the winning values in `ashenOvercast` and set `presetName` to it (Q1). Touch the shared volume profile only if 0b points there, through `PhotorealRenderingSetup`, with a `CollaborationNotes.md` entry.

**L1.2 Wall and floor logic (C#).**
- New pure Core `WallModules`: fills a stretch with 2.0, 1.5, 1.0 and 0.5 m modules at true scale.
- New pure Core `RoomSides`: which room is on each side of a wall, split where rooms meet.
- `StartHouseShell` picks a paint material per side by room kind:

| Room kind | Paint |
|---|---|
| Living | green-grey |
| Kitchen | off-white |
| Bedroom | blue-grey |
| Hall and stairs | ochre-grey |

- Hide the string course on the viewed floor. No ivy on inner walls.
- `StartHouseParts.ShowUpTo` switches only renderers and colliders. It must also switch decal projectors and lights, or hidden floors will still project and shine.

**L1.3 Shell models (blender-builder A).** `build_start_house_shell.py`, new `kit/room_wall.py`.
- *Inner panels:* both faces finished, using the approach of `kit/shell.py` `build_plaster_mosaic`. Big irregular patches, 55-65% paint, 1.5-2.5 cm modelled plaster edge, bricks modelled only where bare. Variants: 4 at 2 m, 2 each at 1 m and 0.5 m, 2 door headers.
- *Outer panels:* same inside face; leave out only faces that can never be seen. Bevels and modelled joints stay wherever the camera can see them.
- *Ground-floor wall tops:* a clean cut showing brick core and plaster edges, dark and matte.
- *Floor:* middle and end modules with staggered joints, 2 variants each, a few gaps and lifted boards. The walking surface stays at the same height.

**L1.4 Ground (blender-builder B + C#).** New `build_start_house_ground.py`, using `kit/wall_foot.py`, `kit/weeds.py`, `kit/rubble.py`.
- 2 m wall-foot strips: soil bank, fallen brick and tile, grass. Two variants and a corner; gap at the front door.
- The house pad changes from paving to soil and meadow (Q2). Its collider and height stay.

**L1.5 Dressing planner (C#).** New Core `RoomDressingPlanner`, new `Config/RoomDressing.json`, new Gameplay `RoomDresser`.
- It uses its own random stream and runs after the furniture, so rooms, furniture and loot stay identical per seed.
- *Solid pieces* stand against walls and block the NavMesh with an invisible box (Q3). *Loose pieces* stay within 0.4 m of a wall, with no collider; the NavMesh agent radius is 0.5 m.
- Keep-clear zones: door fronts, stairs, every container's approach cell plus the 3 x 3 cells around it, start cells, the plank-pile cell, and 1.5 m between solid pieces.
- Dressing goes in a separate list, not in `IsBlocked`, so approach sides can't move. `HousePatrols` must skip dressed cells.
- If a piece doesn't fit, leave it out.

**L1.6 Large props (blender-builder C).** New `build_room_props.py`, new `kit/props.py` (tube, lathe, rounded sheet-metal box, dents). Pivot at floor centre, front -Y as in `build_search_furniture.py`.

| Row | Model | Size W x D x H (m) | Tris (guide, not a limit) | Source |
|---|---|---|---|---|
| H20 | TV shell, screen removed, dark cavity | 0.60 x 0.47 x 0.46 | 1.5k | Scan |
| H22 | Tube armchair frame, springs | 0.70 x 0.75 x 0.85 | 2k | Build |
| H23 | Iron stove; pipe to 2.4 m, bends into wall | 0.55 x 0.50 x 0.75 | 2.5k | Build |
| H26 | Tiled counter with ceramic sink | 1.50 x 0.55 x 0.88 | 2k | Build |
| H27 | Cooker | 0.50 x 0.65 x 0.86 | 2.5k | Scan |
| H28 | Fridge, door open 70 degrees | 0.60 x 0.62 x 1.55 | 1.5k | Build |
| H29 | Table; chair standing; chair collapsed | 1.40 x 0.80 x 0.76; 0.43 x 0.54 x 0.96 | 1k each | Scan |
| H31 | Bed frames, single and double | 0.90 / 1.40 x 2.00 x 1.00 | 2.5k each | Build |
| H32 | Bedside table, collapsed | 0.45 x 0.40 x 0.55 | 0.6k | Build |
| H38 | Cast-iron radiator, under about half the windows | 1.00 x 0.15 x 0.65 | 1.5k | Build |
| H13 | 3 loose grey boards | 1.80 x 0.45 x 0.12 | 0.3k | Build |
| H14 | Toolbox, closed and open | 0.40 x 0.29 x 0.35 | 1.5k | Scan |

H13 and H14 replace the canvas pack in `SearchViews.AddPack`, using the existing `IsWoodPile` flag.

### L2: materials

**L2.1 Walls and floor (A + C#).** Desaturate one peeling-paint scan, then tint it per room. Boards get metric UVs with a random plank offset each, so grain follows the board. This needs a new non-parallax `SurfaceMapping` value; `HdrpMaterials.ApplyMetricUvTextures` already exists.
*Check:* floor average in `living_1` between sRGB 95 and 125, neutral within 12 between channels.

**L2.2 Furniture (blender-builder D).** `build_search_furniture.py`, `SearchFurnitureAssets.cs`.
- Give the set its own grey-wood materials; today it shares the town's `Timber` and `Wood`.
- Move the cupboard's Z-brace to the inside and give the front a frame and planks, as in the concept.
- Sockets, hinges, sizes and names stay.

**L2.3 Prop materials (C).** Shared: rusted iron, cast iron, chipped enamel, faded plastic, ceramic/tile, dark glass, grey wood. New editor script `RoomPropAssets.cs` with menu `Stilargo -> Rebuild Room Props`, in the style of `SearchFurnitureAssets`.

**L2.4 Litter and damp (B + C#).**
- H40: 4 plaster and brick clusters, about 1.2 x 0.4 m.
- H41: 3 leaf strips and 1 corner drift, as cards.
- H45: damp at wall feet, rust below iron, dust outlines. Large, soft decals that also give the dark corners.

**L2.5 Roof and facade (A).** Bake `StartHouseRoof` to a 2048 sheet with `bake_specs`, as on House 1. Mute the stone trim. Add run-off under sills and the string course.

### L3: detail. Don't start until L1 and L2 pass (Q4)
- **H08:** handles, hinges, latch (`kit/doors.py`); scuff decals under the swing.
- **Small props** (new `build_room_small_props.py`):
  - H21 radio, 0.28 x 0.09 x 0.18 m, on a chest top
  - H24 pot, pan and bucket
  - H25 three bottles, whole and broken
  - H30 crockery
  - H33 mirror, 0.60 x 0.90 m
  - H34 hooks and umbrella stand
  - H35 telephone
  - H37 fallen lamp with cable
- **Plants:** H42 ferns, 2 sizes, under windows only; H43 moss decals; H44 two sill pieces from the existing Boston ivy cards.
- **H47:** dust motes at windows.

### What can run in parallel
- **First, alone:** one builder adds every new material slot at the end of the `canal_kit.py` and `kit/materials.py` tables. After that, nobody edits those two files.
- **Then together:** builders A, B, C and D share no scripts. C# steps L1.2 and L1.5 run alongside them; both touch `StartHouseBuilder`, so one author does both.
- **Last, in order:** Unity import, prefab rebuild, NavMesh check, tests, exe, tour.

## 4. Shopping list for asset-scout

**Already in the project** (`Assets/_Project/Art/Textures`, not `Tools/Art/Sources`): `red_brick`, `brick_4`, `painted_plaster_wall`, `weathered_planks`, `weathered_brown_planks`, `rusty_painted_metal`, `dry_decay_leaves`, `forest_leaves_02`, `fern_02`, `grass_medium_02`, `farm_soil`, `ivy_cards`, `rubble`. `Tools/Art/Sources` has only leaf sets, island-tree leaves and periwinkle.

**Textures to fetch**

| Use | Candidate | Resolution |
|---|---|---|
| Floor, grey furniture | Poly Haven `wood_planks_grey` | 4K |
| Wall paint, to desaturate | Poly Haven `peeling_painted_wall`; alternative `worn_plaster_wall` | 4K |
| Stove, bed, armchair | Poly Haven `rusty_metal_04` | 2K |
| Chipped white enamel | ambientCG `PaintedMetal012` (tagged white, rust) | 2K |
| Kitchen tile | Poly Haven `long_white_tiles`, or ambientCG `Tiles133D` (tagged broken, dirty) | 2K |
| Damp and rust streaks | ambientCG `Leaking012A`-`019C`, `Rust001` (tagged decal); check for alpha | 2K, one 4K atlas |
| Moss decals | ambientCG `Moss001`-`Moss004` | 2K, same atlas |

**Models to fetch (Poly Haven, 2K or better, full polygon count; Unity's Mesh LODs handle distance).** Check each is single-material, because `fetch_cc0_models.py` handles only those. Remove logos.

| Model | Polygons | Note |
|---|---|---|
| `Television_01` | 1.9k | shows a "VTECH" logo |
| `electric_stove` | 13.9k | clean white; needs rust and logo removal |
| `metal_toolbox` | 14.2k | |
| `painted_wooden_chair_02` | 1.2k | |
| `painted_wooden_table` | 0.6k | 2.4 m long; shorten |

**No good match in my Poly Haven search, so build:** fridge, sink, radiator, telephone, iron stove, tube armchair. `old_bed_frame` (50k) is reference only. `pot_enamel_01` has flame artwork, so skip it.

## 5. Performance: measure, don't limit

**Baseline, measured (High, 4K, RTX 4070):** shell poses 12.3-16.3 ms, interior poses 12.1-14.3 ms, textures 1009 MB.
`facade_yaw90` is the slowest at 16.3 ms.

- Report triangles, materials, texture memory and GPU ms after the run, next to this baseline, as input for a later
  optimization pass. Going over 16.7 ms does not fail the step.
- Keep the measures that don't change the look: automatic Mesh LODs, shared materials, instancing, nothing drawn on
  hidden floors, no faces that can never be seen.
- Only an opened house needs room walls and props, so in the town they cost once. The wall-foot strips are the part
  that multiplies per house; note their cost separately.

## 6. Interior light

- **Daylight:** the overcast preset does most of the work. At sun pitch 55 a 3.3 m wall shades about 2.3 m of floor, against 4.7 m at today's 35.
- **Windows:** one area light per window on the viewed floor, range 4 m, starting at 4,000 nits. Values go in `RoomDressing.json`. Est. 0.2-0.4 ms.
- **Dark corners:** damp and dirt decals plus the existing ambient occlusion. Don't let the hidden roof cast shadows; the rooms would go black.
- **Exposure:** keep it automatic and shared. Interior exposure volumes follow the camera, not the room, so they would pump.
- **Dust:** soft particles at each window, viewed floor only. Est. under 0.1 ms. No local volumetric fog.

## 7. Checking

**New tour setting (C#):** `startHouseView`: `asPlayed` (default), `closed`, `ground`, `upper`. It pins the cutaway and ignores soldiers. Without it neither the closed house nor the upper floor can be photographed reliably. Files: `PhotoTourSettings`, `PhotoTourConfig`, `StartHouseCutaway`, `CombatInstaller`.

**New tour files,** all with `ashenOvercast`, `graphicsPresetName: "High"`, HUD hidden:

| Tour | Poses (focus east, north / height / pitch / yaw) |
|---|---|
| `StartHouseClosed` | `se` 19,189/22/43/-54; `east` 22,188.6/17/49/-90; `west` 19,189/15/40/90; `south_near` 24.5,182/7/40/0; `north_near` 18,196/7/40/180; `rts_45` 19,189/45/60/20 |
| `StartHouseRooms` (ground) | hall 25,186; kitchen 19,186; living_1 24.7,193.1; living_2 13,186; living_stairs 16,193; all /9/55/0. Repeat living_1 and kitchen at yaw 90. Whole floor 19,189/26/60/20 |
| `StartHouseUpper` (upper) | bedrooms 25,192; 19,185; 25,185; 13,185; all /9/55/0 |

- `south_near` and `north_near` replace `facade_yaw0` and `facade_yaw180`. They put the camera about 8 m from the wall, meant to sit inside the tree line. I haven't tested them. If a crown still intrudes, move the focus along the wall.
- **Before/after:** rerun `StartHouseShell.json` and `StartHouseSearch.json` unchanged against `StartHouseBefore_Shell` and `StartHouseBefore_Interior`. Use the Step 0c shots for the closed house. Show FL `living_1` beside the close-up concept.
- **Also run:** `StartHouseDoors.json`, `StartHouseSearchOpen.json` (opened doors must clear props), and `PerformanceHigh.json`.

**Tests that could break:** `StartHouseShellTests` (child order, part names, the 1.5 m test wall), `PhotoTourSettingsTests`, `MatchLightingSettingsTests`. Layout, search, door and fog tests must pass unchanged.

**New EditMode tests**
- `WallModules` fills every length exactly.
- `RoomSides` gives the right room on both sides and splits at junctions.
- Dressing leaves layout, furniture and approach cells identical across 10 seeds, keeps clear zones free, and keeps every room reachable.
- `RoomDressing.json` is validated on load.
- Hidden floors switch off decals and lights.
- `closed` ignores soldiers inside.

Extend `Stilargo -> Check Start House NavMesh` to include dressing, and run its ten seeds.

## 8. Risks and questions

**Risks**
- **Large single run.** If it must shrink, drop L3 first, then L2.5.
- **Clean scans among ruined props.** The cooker, chairs and TV need rust and fading in Blender, or they will look new.
- **`World.prefab` and FL's ~250 uncommitted files.** Regenerate the prefab once. I recommend FL commits first, so the run can be undone.
- **Fridge and stovepipe** won't block sight in the fog rules, though they look as if they should.

**Questions for FL**
1. **Should grey overcast become the light for every match, replacing the random choice?** It changes the whole town. *Recommended: yes; asset-list row E01 already says so.*
2. **May the ground around the house become overgrown soil and meadow, with the trees that cover it moved back to about 9 m?** *Recommended: yes. The house already stands on a former field or meadow plot, and crowns hide part of it in play.*
3. **May large props (beds, stove, table, counter) block walking?** Rooms, loot and search spots stay the same, but there is less free floor. *Recommended: yes; otherwise soldiers walk through them.*
4. **Do you want to see the house after L1 and L2, before the small details go in?** That version already has new walls, floors, light, ground, large props and litter. *Recommended: yes; details built on a wrong base would be wasted.*
