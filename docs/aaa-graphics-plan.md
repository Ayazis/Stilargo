# AAA graphics plan

Goal: from the RTS camera, the town should reach the **level of visual beauty** of Company of Heroes 3: rich, worn,
lived-in and readable. CoH3 sets the bar, not the content or style; Stilargo keeps its own canal town. Reference shots
are in `ConceptArt/QualityReference/`.

Each step ends with a Windows build and the same PhotoTour screenshots, so looks can be compared shot by shot against
the previous set and the reference board. Claude can't judge looks from code: the user checks every step in the exe.

## What makes the reference beautiful

Checked against our 2026-12-06 shots (`docs/screenshots/2026-12-06/`):

| Quality | Reference | Us (2026-12-06) |
|---|---|---|
| Light and mood | Soft, restrained daylight, aerial haze | Close: golden hour, SSGI, presets |
| Surface wear | Every wall, roof and street is stained, faded, damp, mossy | Clean, even colours; reads procedural |
| Ground | Cobbles blend into dirt, worn paths, layers of decals | One paving texture, hard kerbs, blocky quay walls |
| Composition | Streets and squares readable; trees frame them | Dense trees hide streets and houses |
| Building variety | Strong colour per house, awnings, signs, laundry, balconies | Small colour shifts, uniform windows |
| Small detail density | Clutter, vehicles, barriers, statues at every junction | Props only by house fronts |
| Depth | Haze and backdrop give distance | Hills exist but little depth haze |
| Battle traces | Craters, scorch, rubble | Impact dust only |

Realistic target: about 80% of the reference's polish with code-built houses, CC0 scans and rules. The remaining
gap is hand-crafted signature pieces (hero buildings), see Phase 8.

## Decisions (2026-12-06, FL)

1. **Bounced light:** no ray tracing. Reflection probes per block plus tuned SSGI, replacing the fill light.
2. **Budget:** RTX 4070 at 60 fps in 4K is the target; lower settings must stay possible on weaker GPUs (quality
   levels, upscaling, fewer screen-space effects).
3. **Mood:** presets per match (e.g. morning / golden hour / overcast) from `Config/Lighting.json`.
4. **Houses:** code-built (Blender scripts, modular parts, per-copy variation) plus artist-made or scanned hero
   buildings where they pay off (church, market hall).
5. **Quality bar:** CoH3's level of beauty (2026-12-06). Phases below are ordered by impact on that bar.

## Done so far

- PhotoTour screenshot tool (`-photoTour <folder>`, `Config/PhotoTour.json`).
- Light: golden-hour sun, Neutral tonemapping with warmer grade, SSGI through the match volume, `Lighting.json`
  presets `goldenHour` / `morning` / `overcast` (`MatchLighting`), volumetric fog for misty mornings.
- Upscaling: `Graphics.json` → `renderScalePercent`; below 100 the pipeline upscales with DLSS, then FSR 2, then STP.
- HDRP water for canal and ponds (`Config/Water.json`), rippling.
- Trees with branching skeletons and scanned leaf cards; wind (`Wind.json`, whole-plant lean).
- Houses: per-copy colour tints (`BuildingVariation.json`, `BuildingTinter`); 8 row-house variants
  (`Tools/Art/build_row_house_variants.py`, `HouseVariantPicker`).
- Street detail first pass (`StreetDetail.json`, `StreetDetailPlanner`): grime decals at wall feet (procedural
  placeholders), clutter props by house fronts; puddle, stain and moss decals on streets.
- Chimney smoke from chimney pots (`ChimneyTopsBaker`), impact dust (`ImpactDust`), hills ring (`DistantHills`).
- Scanned CC0 textures for shutters, frames, doors, timber, ironwork; scanned props (crates, barrels, planters, rocks)
  scaled to set heights (`Tools/Art/fetch_cc0_models.py`, `ScannedPropAssets`).

Known issue: block reflection probes (`BlockReflectionProbes`) are off by default; with them on, town views drop to
5–9 fps. Open: find why they keep costing after their one capture, or bake probes in the editor.

## Phase 0: comparison baseline (done 2026-12-06)

- Reference board: the CoH3 shots in `ConceptArt/QualityReference/`.
- PhotoTour shot `08_reference_three_quarter` (45 m, 45° pitch) matches the reference's camera.
- Baseline set: `docs/screenshots/2026-12-06-baseline/`. Compare every later step against it.

## Phase 1: wear and weathering (biggest impact)

**Moved (2026-12-07):** asset quality, including this phase, is now planned in
[aaa-assets-plan.md](aaa-assets-plan.md) (geometry, baked masks, layered materials). The notes below are kept as
history.

Every surface gets age. Clean, even colours are the main reason the town reads procedural.

Status (2026-12-06): roof moss decals done (`BuildingWear.json`), visible but they read as stains; needs a better
texture or the material approach below. Eave run-off decals were tried and dropped: the decal box misses the real
walls or leaves a dark block. Lesson: facade wear has to live in the materials (detail masks / vertex colour from
the Blender scripts), not in decals.

1. **Facade wear:** grime streaks under windows and sills, damp darkening at wall feet, faded and patched plaster.
   Detail masks or vertex colour from the Blender scripts, blended in `HdrpMaterials`; amounts per house from
   `BuildingVariation.json` (the "dirt amount" item).
2. **Roof wear:** moss and lichen on tiles, colour variation per tile, darker valleys and eaves.
3. **Real decals:** replace the procedural placeholders (`Tools/Art/make_atmosphere_textures.py`) with CC0 scanned
   decals: leaks, water stains, patched plaster, posters.
4. **Edge wear:** bevelled and chipped edges on stone trim, kerbs and quay walls.

## Phase 2: ground

1. Cobbles blending into dirt and worn paths where people walk (height-blended layers).
2. Kerbs, drains, moss in cracks, broken setts.
3. Rebuild the quay walls so they stop reading as blocks: capping stones, uneven joints, waterline stain.
4. Ground cover along walls and in yards.

## Phase 3: composition and vegetation

1. **Tree rules:** first pass done (2026-12-06): street trees every 8 cells instead of 3, park trees 14 m apart
   instead of 7, one garden tree per 120 m² instead of 40 (`Vegetation.json`, `Town.json` → `treeSpacingCells`).
   Streets, the bell tower and houses show again from the RTS camera. Still to do: cypresses and low shrubs in the
   mix, keep-clear zones. Note: from the overview the roof moss now reads as green specks on every roof; tone it
   down or replace it in Phase 1.
2. Better tree look: vertex-shader wind bend instead of whole-plant lean.
3. Open spaces: squares and junctions kept clear for set dressing and gameplay.

## Phase 4: building character

1. Stronger colour range per house (palette per street, still seeded).
2. Window state (open/closed shutters, curtains, flower boxes), mirroring (needs `RoofProfile` support).
3. Awnings, shop signs, laundry lines, balconies.
4. Variants for the other house styles; true part-by-part assembly (dormers, mixed storey heights in one row).
   Bigger change to `CitySpawner`: plan it with Ci first.

## Phase 5: set dressing

1. Junction and square rules: carts, bikes, barrels, sandbags, barriers, benches, statues, fountains.
2. Parked vehicles (CC0 or simple).
3. Ambient motion: birds, flags, laundry in the wind.

## Phase 6: depth and atmosphere

1. Aerial haze tuned so distance reads (per preset).
2. Skyline: distant town, towers, mountains behind the hills.
3. Rain with wet surfaces.
4. Optional: hand-made LUT per preset.

## Phase 7: battle traces

1. Scorch, crater and debris decals where explosions land.
2. Rubble and dust piles.
3. Building damage (holes, broken roofs) is a gameplay and architecture decision: plan with Ci first.

## Phase 8: hero buildings

Church, market hall, town hall: made by an artist, or from CC0 scans. These close most of the gap that code-built
houses leave.

## Ongoing: asset quality and performance

- Asset quality (Blender scripts, baked masks, layered materials, CC0 scans): see
  [aaa-assets-plan.md](aaa-assets-plan.md).
- Quality levels per GPU tier; profile after each phase against decision 2.

## Rules that apply to every step

- Tunable values go in `Assets/StreamingAssets/Config/*.json`, not in code.
- Changes to Graphics/Quality settings or volume profiles are logged in `CollaborationNotes.md`.
- Scene and prefab edits are listed as editor steps; check other branches first.
- Profile after each phase; keep the GPU budget agreed in decision 2.
