# AAA graphics plan

Goal: the town should stop looking generic and procedural from the RTS camera. Each step ends with a Windows build
and the same PhotoTour screenshots, so we can compare looks shot by shot. Claude can't judge looks from code: the
user checks every step in the exe.

## Where we stand (2026-12-05, uncommitted work on `feature/aaa-graphics`)

Done in this pass (see `CollaborationNotes.md`, 2026-12-05):
- PhotoTour screenshot tool (`-photoTour <folder>`, `Config/PhotoTour.json`).
- Golden-hour sun (25°, 4500 K), a shadowless bounce fill light, Neutral tonemapping with a warmer grade.
- HDRP water for canal and pond (`Config/Water.json`).
- Trees rebuilt with branching skeletons and scanned leaf cards; new CC0 plaster, bark, grass and soil textures.
- Corner house inside-out faces fixed.

Still open:
- Bounced light is faked by the fill light: SSGI, ray tracing and reflection probes are all off, nothing is baked.
- Houses still repeat: about a dozen whole-house models, placed one per plot (`CitySpawner` →
  `BuildingModels.For(plot)`), no per-copy variation, no decals, no clutter rules.
- No wind on vegetation, no upscaling (DLSS/FSR off), no dynamic resolution.

## Decisions (2026-12-06, FL)

1. **Bounced light:** no ray tracing. Reflection probes per block plus tuned SSGI, replacing the fill light.
2. **Budget:** RTX 4070 at 60 fps in 4K is the target; lower settings must stay possible on weaker GPUs (quality
   levels, upscaling, fewer screen-space effects).
3. **Mood:** presets per match (e.g. morning / golden hour / overcast) from `Config/Lighting.json`.
4. **Houses:** code-built (Blender scripts, modular parts, per-copy variation) plus artist-made or scanned hero
   buildings where they pay off (church, market hall).

## Phase 0: comparison baseline

- ~~PhotoTour tool~~ done. Still to do: commit the current pass, capture a "baseline" shot set, and collect a small
  reference board (same camera heights) to compare against.

## Phase 1: light and mood (changes the whole frame)

1. ~~Real bounced light~~ done (2026-12-06): SSGI on through the match's own volume; the fill light is off unless
   a preset sets it. Block reflection probes (`BlockReflectionProbes`, 32 of them) exist but are **off by default**:
   with them on, town views drop to 5–9 fps (countryside stays at 60), even at 128 px cubes. Open: find why they
   keep costing after their one capture (cache thrash?), or bake probes in the editor instead.
2. ~~Low sun~~ done. ~~Lighting.json~~ done (2026-12-06): presets `goldenHour`, `morning`, `overcast`, picked by
   name or at random per match (`MatchLighting`).
3. ~~Warmer grade~~ done. Optional: hand-made LUT per preset.

## Phase 2: houses stop repeating

1. **Variation per copy:** ~~plaster, shutter, door and roof colours~~ done (2026-12-06, `BuildingVariation.json`,
   `BuildingTinter`, seeded by plot corner). Still to do: dirt amount, mirroring (needs `RoofProfile` support) and
   window state.
2. **Modular houses:** first pass done (2026-12-06): 8 row-house variants (`Tools/Art/build_row_house_variants.py`:
   6/8/10 m frontage, 3 or 4 storeys, gable or hip roofs, door left/right, shops, balconies, chimney positions).
   `HouseVariantPicker` picks per plot by frontage, storeys and seed. Still to do: variants for the other house
   styles, true part-by-part assembly (dormers, mixed storey heights inside one row). Originally: build houses from parts (ground floor, storeys, window bays, roof shape, chimneys, dormers,
   balconies) so widths and rooflines differ along a street. Starts as Blender CLI parts plus a Core assembler with
   EditMode tests. Bigger change to `CitySpawner`: plan it with Ci first.
3. ~~Storytelling detail~~ first pass done (2026-12-06, `StreetDetail.json`): grime decals at the foot of building
   fronts, clutter props on the pavement by house fronts, chosen by rule (`StreetDetailPlanner`). Still to do:
   leaks, patched plaster, posters, laundry; the decal textures are procedural placeholders
   (`Tools/Art/make_atmosphere_textures.py`). Originally: HDRP decals (leaks, grime, patched plaster, posters) and clutter (bins, laundry, plants,
   bikes) placed by rules.

## Phase 3: ground and vegetation

1. Ground variety: ~~puddles, stains, moss decals on streets~~ done (2026-12-06). Still to do: cobbles blending into dirt, worn paths, kerbs, drains, moss in cracks, puddles, street decals.
2. ~~Trees with scanned leaf cards~~ done. ~~Wind~~ done (2026-12-06, `Wind.json`: whole plants lean about their
   foot; a vertex-shader bend would look better). Still to do: ground cover scattered along walls and in yards.
3. ~~HDRP water for the canal and ponds~~ done.

## Phase 4: life and atmosphere

1. Ambient motion: ~~chimney smoke~~ done (from the chimney pot itself since 2026-12-06: `canal_kit.py` writes
   `<model>.chimneys.json`, `ChimneyTopsBaker` bakes it into `ChimneyTops`; models without it fall back to the roof top), ~~rippling water~~ done. Still to do: birds, flags, laundry.
2. Combat traces: ~~muzzle flash~~ (existing), ~~dust where shots land~~ done (`ImpactDust`). Still to do: debris,
   scorch decals.
3. Weather: ~~overcast with clouds, misty morning fog, light shafts (volumetric fog)~~ done as `Lighting.json`
   presets. Still to do: rain with wet surfaces.
4. Skyline: ~~rolling hills ring~~ done (`Skyline.json`, `DistantHills`). Still to do: distant town, towers.

Upscaling (decision 2): ~~`Graphics.json` → `renderScalePercent`~~ done; below 100 the pipeline upscales with
DLSS, then FSR 2, then STP. Quality levels per GPU tier are still open.

## Phase 5: asset quality pass (runs alongside phases 2–4)

Started (2026-12-06): shutters, frames, doors, timber and ironwork now use Poly Haven CC0 scans
(`distressed_painted_planks`, `weathered_planks`, `weathered_brown_planks`, `rusty_painted_metal`) instead of flat
colours. Roof tiles stay untextured geometry. Street clutter (`CrateStack`, `BarrelGroup`, `StreetPlanter`) now uses scanned
Poly Haven models, as do `ParkBench`, `Planter`, `RockA` and `RockB`; each scan is scaled to a set height in metres (`Tools/Art/fetch_cc0_models.py`, `ScannedPropAssets`). Phase 2.2's first pass (row-house variants) is done without waiting on Ci (FL, 2026-12-06).


- Better Blender scripts: trim sheets, bevelled edges, random edge damage, vertex-colour blended materials.
- More and better texture sets (Poly Haven CC0) and scanned props.
- Optional: hero buildings (church, market hall, town hall) made by an artist or from scans.

## Rules that apply to every step

- Tunable values go in `Assets/StreamingAssets/Config/*.json`, not in code.
- Changes to Graphics/Quality settings or volume profiles are logged in `CollaborationNotes.md`.
- Scene and prefab edits are listed as editor steps; check other branches first.
- Profile after each phase; keep the GPU budget agreed in decision 2.
