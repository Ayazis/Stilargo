# House roll-out checklist

The steps every model goes through to reach House 1's standard (`Tools/Art/build_house_1.py`, the showcase house).
A building script is a layout on the shared kit (`Tools/Art/kit`): its `HouseLayout`, openings and fittings; the
techniques below are the kit's, so a new building mostly picks and places them.
Built from the House 1 sessions and reviews of 2026-11-26 to 2026-12-09 and from
[aaa-assets-plan.md](aaa-assets-plan.md). The order, the shared work and the open decisions are in
[asset-rollout-plan.md](asset-rollout-plan.md).

## Per building

### 1. Prepare

- [ ] `git fetch`, check branches; nobody else is changing this building, its prefab or `World.prefab`.
- [ ] Pick the reference (R5) and say in one line what the building should look like.
- [ ] Add PhotoTour shots for it (`Tools/PhotoTours/*.json`): the closest zoom, a 26 m view, the CoH3 reference
      angle. Capture a baseline before changing anything.
- [ ] Note the current triangle count, material slots and GPU ms at the closest zoom.

### 2. Geometry (as on House 1)

**Masonry** (quoins, surrounds, arches, plinth, cornice, doorstep) as its own part:
- [ ] 4.5 cm bevels, weighted per edge; each block a little off true, some corners chipped.
- [ ] Edge breakup noise (a vertex every 6 cm along hard edges), big faces stay flat.
- [ ] 3 cm joints with the block set into a mortar bed, so joints read as mortar, not slits.
- [ ] Smooth shading with a crease angle: hard creases stay, round parts (tiles, pipes, arches) shade smooth.

**Windows:**
- [ ] Layered: outer frame, two casements proud of it, glazing bars. Old proportions: fewer, larger panes (~62 cm),
      chunky sashes and bars. Each pane tipped up to 1.5°.
- [ ] Glass 45% see-through, pleated curtains, a dark room behind.
- [ ] Each window lived in differently: shutter state (open, ajar, one closed, both closed), shutter paint (green,
      faded, bleached grey, bare wood), frame paint (chipped off-white, green, bare brown), curtains.
- [ ] A few exceptions per building: a window without shutters, one bricked up, one broken (missing panes and a
      shutter, stair-step cracks through the brick joints, on a different wall from the others).
- [ ] Storeys differ in their big shapes: French window with balcony over the door, smaller attic windows with a
      near-flat head.

**Shutters, balcony, flowers:**
- [ ] Shutters hinge at the opening's edges, fold back over the surround and stand off it at 5–25°; deep louvres.
- [ ] Balcony wide enough that opened shutters fold inside the railing; its planter hangs outside the railing.
- [ ] Window boxes sit between the shutters; scanned periwinkle plants, trailing ones spilling over the front lip;
      nothing visible behind the box below the soil.

**Door and fittings:**
- [ ] Panelled door, worn doorstep, knocker; lantern, plaque or house number where it fits.

**Roof:**
- [ ] Every tile modelled (`kit.roof`), hip (`roof="hip"`) or gable (`roof="gable"`: brick gables, mortared verges
      with round verge tiles); hips or ridge, gutters, drainpipes, chimney.
- [ ] Faces sag 2.5–5 cm between eave, hips and ridge.

**Wall foot:**
- [ ] Bank of soil and grit lumps along the plinth (own random stream).
- [ ] Ragged damp and splash band on the lowest ~35 cm of wall (not on the debris).

**Plastered walls** (`HouseLayout(wall="plaster")`, `kit.plaster`):
- [ ] Render 2.5 cm proud of brick; fallen patches (brick, or the lime core where only the top coat went) in the
      detailed build, clear of openings; party walls plain (`build_party_wall`, not baked).
- [ ] Stucco band surrounds (`opening.surround = "band"`) or stone; a string course between storeys.
- [ ] Plaster colour checked against the scan: the scan is already beige, the wear map darkens ~14%.
- [ ] Facade grime image painted (`paint_facade_grime`): streaks under every ledge, damp and tide mark, repairs, cracks.

**Skip:** wall bulge (invisible at RTS distance, opens gaps behind the stones).

### 3. Bake (option A)

- [ ] Build twice from the same random streams: detailed (bake source) and slim (no edge breakup, slats, hidden
      core or roof deck). Wear and debris get their own streams so the two builds stay in step.
- [ ] Drop hidden faces: backs against the wall, undersides at the ground.
- [ ] One unique UV layout on the slim build (smart project, fixed 0.0006 gap, box packing).
- [ ] Cycles bakes colour, normal and roughness from the detailed build; occlusion (0.4 m reach) from the slim one
      with a ground plane, into `Art/Textures/<Name>Baked` at the size from R3.
- [ ] Blender preview materials match what Unity showed before baking (plaster under mortar, grime under weathered
      parts). They are now the source of the look; a missing layer bakes too pale.
- [ ] Glass, plants, lamp glow and roof tiles keep their own materials.
- [ ] Stone uses `worn_rock_natural_01`, desaturated, with its own colour and scan patch per block
      (`kit.materials.BLOCK_PALETTES`); moss grows in patches over it (`moss_cover`). CC0 only; new scans recorded in
      `fetch_cc0_textures.py`.
- [ ] Tiled roofs: tiles modelled in both builds (coarse curves in the game model) and baked into a roof sheet of
      their own (`kit.build.bake_specs`). A flat sheet with the tiles only baked on reads as a picture from the RTS camera.

### 4. Unity

- [ ] Material looks: `BakedBuildingLooks.For("<Name>")` (both sheets, glass, plants, lamp glow, roof deck), as in
      `House1Assets`. A slot the kit doesn't bake or cover needs a look added there, for every building.
- [ ] Plants only on the full-detail LOD (`HousePlants` import rule); check the import log.
- [ ] Wall-foot decal on the measured footprint (`BuildingFootprint`), not the plot.
- [ ] Tunable values in `Assets/StreamingAssets/Config/*.json`, with defaults and validation.
- [ ] New Core logic has EditMode tests; list any prefab or scene rebuild as an editor step.

### 5. Check

- [ ] Numbers against step 1: triangles (House 1: 90k), material slots (House 1: 6), import time, GPU ms at the
      closest zoom and the 26 m view, video memory.
- [ ] Build the exe, run the PhotoTour, `compare_closeups.py` before vs after.
- [ ] Element by element against the CoH3 crop (facade, trim, windows, shutters, flowers, door, roof, wall foot):
      "holds up" or "still reads as toy-like", and why. What's still wrong first.
- [ ] FL reviews it in the exe; iterate until it's up to par before the next building.
- [ ] All EditMode tests pass; `CollaborationNotes.md` entry if shared files changed.

## Decay (a ruin, as on House 1)

A building a century abandoned is a second script beside its intact one, as `build_house_1_ruin.py` is beside
`build_house_1.py`: it imports the layout and openings and builds them through the ruin kit. The reasons and the
look are in [post-apocalyptic-look-plan.md](post-apocalyptic-look-plan.md); these are the steps.

- [ ] **Profile** (`kit/ruin.py`): a `Ruin` with its shell, openings, floors, roof and overgrowth decay. Draw every
      cause once in the damage plan (`kit/damage_plan.py`): corner breaks, wall tops, floor holes, failed lintels,
      crater, cracks, scars, ivy roots. Both builds draw the same numbers, so they match part for part.
- [ ] **Walls**: a `WallGrid` per side (`kit/broken_wall.py`), carved by the plan and the profile's wear (missing
      bricks, small holes, face losses, scars); `build` returns its faces for the facade UVs (`ruin_atlas`).
- [ ] **Dressed stone, roof, chimney**: `kit/ruined_masonry.py` (stone fates, broken arches, sills, balcony, frame
      remnants) and `kit/ruined_roof.py` (fallen part, rafters, battens, chimney).
- [ ] **Inside**: storeys with rooms (`kit/shell.py`), floors rotted through and sagging, rubble mounds
      (`kit/rubble.py`) under the breaks and under the floor holes, on the first floor still there.
- [ ] **Ground**: the soil banked against the walls (`kit/wall_foot.SoilBank`, the profile's
      `soil_build_up_metres`), weeds lifted onto it, a fallen shutter or two (`kit/ruin_litter.py`).
- [ ] **Colour**: `make_materials(layout, colours, Weathering(...))`: moss cover, faded saturation per slot (brick
      about 0.5, tiles about 0.7), lichen on stone, tiles and brick, and `grimed` for the brick, which shows the grime
      `kit/ruin_grime.py` paints: run-off below broken tops, sills and pockets, algae low on the shaded walls, damp
      under the ivy, soot above a few windows, rust below iron.
- [ ] **Plants**: weeds (`kit/weeds.py`) and ivy (`kit/ivy.py`) join the game model after the bake, so they cast no
      baked shadow; their slots are in `kit.build.UNBAKED_SLOTS` and get looks in `BakedBuildingLooks.ForRuin`.
      Ivy covers about two thirds and keeps out of openings; check the damage still reads.
- [ ] **Bake**: house 4096, roof 2048 and inside 2048 sheets (`bake_specs(..., inside_sheet=2048)`).
- [ ] **Unity**: `<Name>RuinAssets` like `House1RuinAssets`; the ground round it is grass, not paving.
- [ ] **Check**: the PhotoTour against the intact building under the same light; triangles (House 1 ruin: about
      69k game faces with plants), texture memory (+60 MB at most), GPU ms; FL reviews it in the exe.

## After the roll-out

- Full PhotoTour set against the 2026-12-06 baseline.
- Profile the town view against the budget (RTX 4070, 4K, 60 fps; DLSS on by default now) and add lower-quality
  fallbacks if needed.
