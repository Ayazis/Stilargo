# Start house: model names, sizes and slots

What the Blender scripts must deliver and the C# code expects (steps L1 and L2 of
[the visual plan](start-house-visual-plan.md)). Change a name or size here first, then in both places.

Quality first: no triangle or texture limits. Model what the camera can see; skip only faces nobody can ever see.

## Rules for every model

- 1 unit = 1 m, FBX, no colliders, exported like the script's existing models (same axis settings, smoothing, UV in metres).
- Wall-foot, wall and floor modules keep the pivot and orientation of today's modules in `build_start_house_shell.py`.
- Props: pivot at floor centre, front towards -Y in Blender, as in `build_search_furniture.py`. The model fits inside the
  listed size; nothing sticks out except where noted.
- Material slots are named, never numbered (`Brick`, not `Brick.001`). New slots are listed at the bottom.

## Shell: `Assets/_Project/Art/Models/StartHouse/` (builder A)

Length suffixes `_200`, `_150`, `_100`, `_050` are the true length in centimetres. Each module tiles with every other
module of its height: brick courses, plaster height lines and mortar meet at the joint, and no joint line shows.

`LLL` is every length: 200, 150, 100 and 050. Letters are variants.

| Models | Height (m) | Notes |
|---|---|---|
| `Ground<Wear>_LLL`, `Upper<Wear>_LLL` | 3.3 | Outer walls. Front is the facade, back is a room face |
| `Inner<Wear>_LLL` | 3.3 | Inner wall: a room face on both sides |
| `GroundHoled`, `UpperHoled`, `InnerHoled` with `_200A/B/C`, `_150A/B`, `_100A` | 3.3 | Walls with a hole right through; both ends open |
| `InnerHoled_200D/E`, `InnerHeldHoled_LLL`, `InnerEdgeHoled_LLL` with `_200A/B/C/D`, `_150A/B`, `_100A` | 3.3 | Inner walls with a hole, by their ends |
| `UpperRuin_LLL`, `InnerRuin_LLL` | 3.3 | Walls under the fallen part of the roof, with a crumbled top |
| `GroundSill_150`, `Sill_150` | 0.9 | Under windows |
| `GroundLintel_150` | 0.5 | Over ground-floor windows |
| `GroundDoorLintel_150`, `Lintel_150`, `RuinLintel_150` | 1.0 | Over the front door; over upper windows; the same under the fallen roof |
| `InnerHeader_150`, `InnerRuinHeader_150` | 1.0 | Over inner doors |
| `Cut_LLL` | 0.6 | Outer wall cut down for the camera |
| `StringCourse_LLL`, `Plinth_LLL` | as now | Muted weathered stone |

`<Wear>` is `Held`, `Edge`, `Island` or `Bare`. Variants: `_200A/B/C`, `_150A/B`, `_100A/B`, `_050A` for every wear and for the ruins.

- Walls are 0.2 m thick. The tops are seen from above all the time: worn bricks and mortar, dark and matte, never a clean slab.
- Outer modules at a house corner are stretched by up to 10% in length; nothing else is scaled.
- Room faces use slot `RoomPaintFront` (front) and `RoomPaintBack` (back) for what is left of the plaster. The code swaps these two
  per room, so nothing else may use them, and each must be a single slot per side.
- **There is no plaster on the facade.** Outer walls are bare old brick outside, and only have `RoomPaintBack`.

Moss cushions (slot `MossClump`) grow on wall tops (more on `Ruin` and `Cut` models, none within 6 cm of a joint),
on the ledges of `StringCourse` and `Plinth` and on window sills.

**A hundred years of damage.** Evenly spread patches read as camouflage. Plaster is only left indoors, in large torn sheets that run
on over several models, and it is always gone along the top and the foot of the wall and beside every window and door,
and where a wall ends in a corner.

- A model's end is *held* (a sheet runs across the joint) or *open* (bare brick from floor to top). At a held end the plaster reaches
  from 0.5 to 2.8 m, the same on every model and both faces, free of noise; at an open end there is none within 6 cm of the joint.
- `Held`: both ends held. `Edge`: open at the -X end (Blender), held at +X; the game mirrors it in X for the other hand.
  `Island`: both ends open, one large sheet between them. `Bare`: both ends open, scraps at most.
- Sheets are 1 to 2.5 m high with a torn, flaking outline and some render showing round it. No row of equal, separate blobs.
- `Ruin` models have open ends and a top that falls in brick steps to between 2.4 and 3.2 m, exactly 3.0 m at both ends (also on the ruin
  lintel and header, which drop at most 0.4 m). `_200C` and `_150A` have a deep notch from the top down to about 1.6 m.
  `_200B` and `_150B` still hold a sheet; the others are bare.
- Sills, lintels, headers and stubs are bare on both sides.
- `Holed`: one ragged hole through both faces, 0.5 to 1.1 m wide (0.4 to 0.6 m in `_100A`) and 0.6 to 1.4 m high, between 0.6 and 2.6 m
  above the floor and at least 0.2 m from both ends. The broken brick core shows all round it, some bricks hang loose.
  Sight, shots and sound go through it, people don't. A change of its place or width also goes into `WallHoleShape`.
- `InnerHeldHoled` and `InnerEdgeHoled` are the same with ends like `Held` and `Edge`. Of every inner family with holes, `_200B`, `_200D` and `_150B`
  are broken from the top instead: a bite of 0.8 to 1.6 m deep and 0.7 to 1.4 m wide, full height again 0.2 m from both ends.
- `WallWearPlan` decides which goes where. The part of the storey without a roof is `StartHouseShell`'s open-roof outline, which
  must match the fallen part of `StartHouseRoof`.

**Wall stains** (`Tools/Art/make_stain_decals.py`, textures in `Art/Textures/room_stains`): `wall_runoff_a/b` 2.0 x 3.0 m, hanging from a
wall top; `wall_sill_runoff` 2.0 x 1.2 m, hanging from a sill; `wall_damp_a/b` 2.0 x 1.4 m, moss and damp rising from the ground.

Floor boards run along X. A strip of floor is Start, any number of Middle, Finish; a strip of one is Single.
All are 3 m long, 2 m wide and 0.2 m thick, with the walking surface where it is now.

| Models | Ends |
|---|---|
| `FloorStartA/B` | Straight at -X, staggered at +X |
| `FloorMiddleA/B` | Staggered at both ends |
| `FloorFinishA/B` | Staggered at -X, straight at +X |
| `FloorSingleA/B` | Straight at both ends |
| `Floor<Part>C/D` | As `Floor<Part>A/B`, with their small damage in other places |
| `Floor<Part>Hole1` to `Hole6` | As `Floor<Part>`, with a hole right through; on the ground floor the old brick floor shows in it |

`<Part>` is `Start`, `Middle`, `Finish` or `Single`. Every hole has a shape and size of its own and fills most of its area, in metres from
the middle of the model (Blender axes). The code keeps that area clear of walls, stairs, furniture and props (`FloorHoleShape`):

| Hole | X | Y | Looks like |
|---|---|---|---|
| 1 | -1.10 to 0.35 | -0.75 to 0.60 | A large collapse, a joist gone in the middle |
| 2 | -0.80 to 1.05 | 0.20 to 0.65 | Three boards gone over a long stretch |
| 3 | 0.35 to 0.95 | -0.70 to -0.35 | Two short boards |
| 4 | 0.05 to 1.10 | -0.25 to 0.80 | Broken through, boards hanging down |
| 5 | -1.05 to -0.50 | 0.30 to 0.80 | A small ragged hole |
| 6 | -1.10 to 0.45 | -0.80 to -0.50 | One or two boards missing along the grain |

People walk over the holes on the ground floor and round them upstairs, up to the very edge (`floorHoleOverhangMetres` in
`StartHouseWear.json`). Joists still cross all but the middle of hole 1.

Every staggered end uses the same offsets per board, so any +X end interlocks with any -X end and no seam runs across the
floor. `StartHouseRoof`, `GroundWindow`, `UpperWindow`, `Balcony`, `Stairs` and `Ivy` keep their names and sizes.

## Ground and litter: `Assets/_Project/Art/Models/StartHouseGround/` (builder B)

| Models | Size (m) | Notes |
|---|---|---|
| `WallFootA_200`, `WallFootB_200` | 2.0 x 1.2 deep | Against the outside wall; wall face at y = 0, soil fades to ground level. Tiles along X |
| `WallFootCorner` | 1.2 x 1.2 | Fills the outer corner between two strips. Pivot on the house corner; the ground lies towards +X and -Y |
| `LitterPlasterA/B`, `LitterBrickA/B` | 1.2 x 0.4 | Fallen pieces against an inside wall; back edge at the wall |
| `LitterLeavesA/B/C` | 1.2 x 0.4 | Leaf strip against an inside wall |
| `LitterLeavesCorner` | 0.5 x 0.5 | Drift in an inside corner; the corner is at -X, +Y |

Litter pivots: floor level, middle of the piece's footprint, wall behind it at +Y.

## Props: `Assets/_Project/Art/Models/RoomProps/` (builder C)

W along X, D along Y. The back stands against the wall.

| Model | W x D x H (m) | Row |
|---|---|---|
| `Television` | 0.60 x 0.47 x 0.46 | H20 |
| `Armchair` | 0.70 x 0.75 x 0.85 | H22 |
| `Stove` | 0.55 x 0.50 x 0.75, pipe to 2.4 | H23; the pipe bends back into the wall |
| `KitchenCounter` | 1.50 x 0.55 x 0.88 | H26, with ceramic sink and tap |
| `Cooker` | 0.50 x 0.65 x 0.86 | H27 |
| `Fridge` | 0.60 x 0.62 x 1.55 | H28; the open door may stick out in front |
| `TableSet` | 1.40 x 1.30 x 0.96 | H29: table against the wall, one chair standing in front |
| `ChairFallen` | 0.95 x 0.50 x 0.45 | H29, lying on its back |
| `BedSingle`, `BedDouble` | 0.90 / 1.40 x 2.00 x 1.00 | H31, head end against the wall |
| `BedsideTable` | 0.45 x 0.40 x 0.55 | H32, collapsed |
| `Radiator` | 1.00 x 0.15 x 0.65 | H38 |
| `LoosePlanks` | 1.80 x 0.45 x 0.12 | H13 |
| `Toolbox` | 0.40 x 0.29 x 0.35 | H14, closed |

## Search furniture: `Assets/_Project/Art/Models/SearchFurniture/` (builder D)

Same names, sizes, sockets, hinges and moving parts as now. Only shape detail and materials change.

## New material slots

Added once, before the builders start, at the end of the tables in `canal_kit.py` and `kit/materials.py`.

| Slot | Surface |
|---|---|
| `RoomPaintFront`, `RoomPaintBack` | Peeling wall paint, neutral grey so the code can tint it |
| `PlasterEdge` | Broken plaster thickness, pale grey |
| `OldBrick`, `OldBrickDark`, `OldBrickPale` | Modelled bricks of the walls: dull clay, sooty or damp, and washed with lime |
| `WallCut` | Cut wall top, dark and matte |
| `GreyBoards`, `GreyBoardsDark` | Silver-grey floor boards |
| `GreyWood`, `GreyWoodDark` | Grey furniture and prop wood |
| `RustedMetal`, `CastIron` | Bed, armchair, stove, radiator |
| `ChippedEnamel` | Cooker, fridge, sink rim |
| `FadedPlastic`, `DarkGlass` | Television |
| `Ceramic`, `KitchenTile` | Sink, counter |
| `GardenSoil` | Wall-foot soil, house pad |
| `LitterPlaster`, `LitterLeaf` | Fallen plaster; leaf cards |

Scanned models (`Television`, `Cooker`, `Toolbox`, the chair and the table) may keep their own scan material, one slot each,
named `Scan<Model>` (for example `ScanCooker`). Unity finds its maps by the slot name: write them to
`Assets/_Project/Art/Textures/Scan<Model>/Scan<Model>_albedo.jpg`, `_normal.jpg` and `_mask.png` (HDRP packing, as
`pack_mask_maps.py`), after painting out brand names and logos. The model keeps the scan's own UVs for that slot.
