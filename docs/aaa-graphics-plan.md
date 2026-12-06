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

1. Real bounced light, as decided above (probes + SSGI, or ray tracing + DLSS/FSR), replacing the fill light.
2. ~~Low sun~~ done (golden hour). Still to do: move sun and fill values to `Config/Lighting.json`, optional presets.
3. ~~Warmer grade~~ done. Optional: hand-made LUT per preset.

## Phase 2: houses stop repeating

1. **Variation per copy:** plaster, shutter, door and roof colours, dirt amount, mirroring and window state,
   picked per house from a seed. Palettes and ranges in `Config/BuildingVariation.json`.
2. **Modular houses:** build houses from parts (ground floor, storeys, window bays, roof shape, chimneys, dormers,
   balconies) so widths and rooflines differ along a street. Starts as Blender CLI parts plus a Core assembler with
   EditMode tests. Bigger change to `CitySpawner`: plan it with Ci first.
3. **Storytelling detail:** HDRP decals (leaks, grime, patched plaster, posters) and clutter (bins, laundry, plants,
   bikes) placed by rules.

## Phase 3: ground and vegetation

1. Ground variety: cobbles blending into dirt, worn paths, kerbs, drains, moss in cracks, puddles, street decals.
2. ~~Trees with scanned leaf cards~~ done. Still to do: wind, ground cover scattered by rule along walls and in yards.
3. ~~HDRP water for the canal and ponds~~ done.

## Phase 4: life and atmosphere

1. Ambient motion: chimney smoke, birds, flags, laundry, rippling water.
2. Combat traces: muzzle flash, dust, debris, scorch decals.
3. Weather (overcast, rain with wet surfaces), morning fog, light shafts at low sun.
4. Skyline beyond the play area (hills, distant town, towers).

## Phase 5: asset quality pass (runs alongside phases 2–4)

- Better Blender scripts: trim sheets, bevelled edges, random edge damage, vertex-colour blended materials.
- More and better texture sets (Poly Haven CC0) and scanned props.
- Optional: hero buildings (church, market hall, town hall) made by an artist or from scans.

## Rules that apply to every step

- Tunable values go in `Assets/StreamingAssets/Config/*.json`, not in code.
- Changes to Graphics/Quality settings or volume profiles are logged in `CollaborationNotes.md`.
- Scene and prefab edits are listed as editor steps; check other branches first.
- Profile after each phase; keep the GPU budget agreed in decision 2.
