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

| Models | Height (m) | Notes |
|---|---|---|
| `GroundPier_200/_150/_100/_050`, `GroundSpall_200` | 3.3 | Outer wall, ground floor. Front is the facade, back is a room face |
| `Pier_200/_150/_100/_050`, `Fracture_200`, `Spall_200`, `Breach_200` | 3.3 | Outer wall, upper floor |
| `GroundSpall_150/_100`, `Spall_150/_100` | 3.3 | Outer walls with one large loss of plaster |
| `GroundCorner_200/_150/_100/_050`, `Corner_200/_150/_100/_050` | 3.3 | Outer walls at a broken house corner |
| `GroundSill_150`, `Sill_150` | 0.9 | Under windows |
| `GroundSillSpall_150`, `SillSpall_150` | 0.9 | Under windows, plaster gone from sill to foot |
| `GroundLintel_150` | 0.5 | Over ground-floor windows |
| `GroundDoorLintel_150`, `Lintel_150` | 1.0 | Over the front door; over upper windows |
| `Inner_200A/B/C/D`, `Inner_150A/B`, `Inner_100A/B`, `Inner_050A/B` | 3.3 | Inner wall: a finished room face on both sides |
| `InnerSpall_200A/B`, `_150A/B`, `_100A/B` | 3.3 | Inner wall with one large loss: A on the front, B on the back |
| `InnerHeader_150A/B` | 1.0 | Over inner doors, both faces finished |
| `Cut_200/_150/_100/_050` | 0.6 | Outer wall cut down for the camera; same front and back as the pier |
| `StringCourse_200/_150/_100/_050`, `Plinth_200/_150/_100/_050` | as now | Muted weathered stone |

- Walls are 0.2 m thick. The tops of the 3.3 m inner and outer panels and of `Cut` are seen from above all the time:
  a clean cut through brick core and plaster edges, dark and matte.
- Outer modules at a house corner are stretched by up to 10% in length; nothing else is scaled.
- Room faces use slot `RoomPaintFront` (front) and `RoomPaintBack` (back). The code swaps these two per room, so nothing
  else may use them, and each must be a single slot per side.
- Outer panels only have `RoomPaintBack`.

**Damage.** Evenly spread patches read as camouflage, so walls are calm or broken, never a bit of both:

- *Calm* models (`GroundPier`, `Pier`, `Inner`, `Cut`, the sills, the outer lintels, `InnerHeader_150A`) have whole plaster and at
  most hairline cracks.
- *Broken* models (`GroundSpall`, `Spall`, `Breach`, `Fracture`, `InnerSpall`, the `SillSpall`s, `InnerHeader_150B`) have one large loss
  that grows out of an edge of the wall and fades out before both ends, so they join any other model.
- *Corner* models lose their plaster at the -X end (Blender), at the same heights on all of them, so two walls meet at a
  house corner. The game mirrors them in X for the other hand.
- `WallWearPlan` decides which goes where: the south-east and north-west house corners, and at most one loss per 7 m of outer or 5 m of inner wall.

Floor boards run along X. A strip of floor is Start, any number of Middle, Finish; a strip of one is Single.
All are 3 m long, 2 m wide and 0.2 m thick, with the walking surface where it is now.

| Models | Ends |
|---|---|
| `FloorStartA/B` | Straight at -X, staggered at +X |
| `FloorMiddleA/B` | Staggered at both ends |
| `FloorFinishA/B` | Staggered at -X, straight at +X |
| `FloorSingleA/B` | Straight at both ends |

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
| `PlasterCream` | The facade plaster; stone trim stays `Stone` and `StoneDark` |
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
