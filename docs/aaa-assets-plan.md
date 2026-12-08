# AAA assets plan

Goal: from the RTS camera, our houses, streets and props reach the **level of visual beauty** of Company of Heroes 3
(reference board: `ConceptArt/QualityReference/`). CoH3 sets the bar, not the content or style.

Scope (decided 2026-12-07, FL): **no paid assets and no artist for now.** Everything stays code-built (Blender
scripts) plus free CC0 sources (Poly Haven, ambientCG). We upgrade the *asset pipeline* so code-built assets get the
qualities that AAA assets have: real geometry detail, baked masks and layered, weathered materials.

This plan sits next to [aaa-graphics-plan.md](aaa-graphics-plan.md). That plan covers light, composition, set dressing,
atmosphere and battle traces. This plan covers how the assets themselves are made, and it replaces that plan's
Phase 1 (wear and weathering) and its "Ongoing: asset quality" section.

## Why our assets look the way they do

Checked against a close RTS shot of a row house (2026-12-07) and the CoH3 board:

| Element | Ours | Reference |
|---|---|---|
| Facade | One tiled stone texture on a flat plane; brick patches read as stickers; no dirt, damp or fading | Plaster coloured per house, peeling to show stone; grime under every sill; damp band at the wall foot |
| Stone trim (quoins, surrounds, steps) | Flat beige boxes with no texture: they look like plastic | Textured stone with chipped, worn edges |
| Shutters | Flat olive slabs | Louvred, with depth and faded paint |
| Flower boxes | Icosphere balls: Lego | Leaf and petal cards, trailing plants |
| Lamp post, bench | Faceted prisms with flat-shaded panes; the bench is two boxes | Proper shapes, metal and wood materials |
| Street | One cobble texture, evenly tiled; hard seam where it meets the wall | Cobbles blending into dirt, worn paths, stains, broken setts, moss in cracks |
| Garden wall, grass | Boxes with black square holes; flat green tile | Rubble walls with coping; mixed grass with dirt |

Root causes in the pipeline (`Tools/Art/canal_kit.py`):

1. **Geometry:** shapes are boxes, prisms and icospheres. Bevels are 1.2 cm (`BEVEL_WIDTH`), too small to catch light
   at RTS distance. Faces are flat-shaded (`mesh_smooth_type="FACE"`) with no weighted normals, so every part reads as
   a hard-edged block.
2. **No baked information:** no second UV set, no ambient occlusion, curvature or dirt masks. Materials cannot know
   where a corner, crease, edge or wall foot is, so they cannot age it.
3. **One material per surface:** each part gets one box-projected tileable scan plus a shared detail map. There is no
   blending between materials (plaster over stone, grime, moss), which is where most AAA richness comes from.
4. **Placeholder elements** that no parameter tuning can fix (icosphere flowers, box benches, prism lamps).

Lesson already learned (aaa-graphics Phase 1): facade wear does not work as decals on these models; it has to live in
the materials.

## Target pipeline

```
Blender script (per building)            Unity (editor build step)              Runtime
───────────────────────────────          ─────────────────────────────          ─────────────────────
detailed, bevelled, smooth-shaded mesh → layered HDRP material per part      →  per-house amounts from
UV0: metric, for tileable scans          (base / exposed stone / grime / moss)   BuildingVariation.json
UV1: unique, for baked masks             blended by baked masks + height        (tint, dirt, moss)
baked mask texture (AO, curvature,       CC0 decal library for leaks, posters,
  drip, wall-foot gradient)              cracks
```

## Decisions needed before Phase 1

| # | Question | Proposal |
|---|---|---|
| D1 | Which shader does the layering? | **HDRP `LayeredLit`**: built into HDRP 17.6, no new package, 4 layers, height-based blending, blend mask on UV1 or vertex colour. Shader Graph (new package) only if LayeredLit can't do something we need. Either way, `CLAUDE.md` must allow it next to `HDRP/Lit`/`HDRP/Unlit`. |
| D2 | Where do the masks come from? | A **baked mask texture per building model** on UV1 (AO, curvature, drip, wall-foot gradient), plus vertex colour for per-part hints from the scripts. Textures give sharp, detailed wear; vertex colour alone is too coarse on our low-density walls. |
| D3 | Closest camera zoom and texel density? | **Decided 2026-12-07.** Closest zoom is 10 m high (`CameraSettings._minHeight`), 60° vertical field of view, tilt 25–85°: surfaces are 10–24 m away, 85–190 screen px/m at 4K. Tileables 256 px/m (512 only for close-up trim if the budget allows); baked masks 64 px/m. |
| D4 | Budget | Unchanged from aaa-graphics decision 2: RTX 4070, 4K, 60 fps. LayeredLit costs more per pixel than Lit; measure on the test house before rolling out. |

D1 and D2 change shared architecture (materials, model import, `CLAUDE.md`): agree them with Ci first.

## Phase 0: test house and street segment (done 2026-12-07)

The test house is the **showcase house** (`House1`, `Tools/Art/build_house_1.py`), which stands on its own cobble pad
in the southernmost field (`ShowcaseHouse`). Decided 2026-12-07 (FL): focus on this one house; it doesn't have to be in
the town. Phases 1–6 are proved on it first, and Phase 7 carries what works over to `canal_kit.py` and the town.

- PhotoTour shots of it: `Tools/PhotoTours/AssetsTestHouse.json` (tour entries with `isShowcaseHouse`). Run with
  `Stilargo.exe -photoTour <folder> -photoTourFile Tools/PhotoTours/AssetsTestHouse.json`. The house is near the south
  map edge, so the high view (`a3`) shows a little of the grey edge.
- Baseline: `docs/screenshots/2026-12-07-assets-baseline/`.
- Reference crops and side-by-sides: `Tools/Art/crop_quality_reference.py <tour folder> <output>`, baseline pairs in
  `docs/screenshots/2026-12-07-assets-baseline/reference/`.
- D3 decided (table above).

## Phase 1: geometry

In `build_house_1.py` first (the test house); Phase 7 moves what works into `canal_kit.py`, so every building that
uses the kit gets it.

1. **Shading:** smooth shading with weighted normals on bevelled parts, so edges catch light instead of reading as
   boxes. Bevels sized for RTS distance (proposal 2–4 cm on stone trim, more on kerbs and copings).
2. **Walls:** slight unevenness (bulge and lean noise per wall), plaster as a real layer a few cm thick over the stone,
   with broken edges where it has fallen (extends `build_fallen_plaster`).
3. **Stone trim:** quoins and surrounds as irregular blocks with chamfers, not single boxes.
4. **Openings:** deeper reveals, real frame and mullion profiles, sills with a drip edge.
5. **Shutters:** louvred (slat geometry at the closest zoom, or a slat trim texture with normal map if the
   triangle count hurts).
6. **Doors:** panelled leaves, a proper step with worn edges.

Done when: the test house reads as modelled, not as boxes, in untextured clay renders and in the exe.

Status (2026-12-08, on `House1`): **done**, checked by FL in the exe.
- Masonry (quoins, surrounds, arches, plinth, cornice, doorstep) is its own part: 4.5 cm bevels weighted per edge,
  blocks knocked off true with chipped corners, edges broken up by noise (vertices every 6 cm along hard edges),
  3 cm joints with a set-back mortar bed. Reads as worn stone, not boxes or soap.
- Shutters hinge at the edges of the opening, fold back over the surround and stand off it at 5–25°, deeper louvres.
  Window boxes sit between them (window width).
- Windows in layers: outer frame, two casements proud of it, thin glazing bars; every pane of glass tipped up to 1.5°.
- Iron ring knocker; roof faces sag 2.5–5 cm between eave, hips and ridge (barely visible in game).
- Not done, on purpose: wall bulge (invisible on a brick wall at RTS distance, would open gaps behind the stones).
- Cost: 313k → 570k faces for this house; frame rate not measured yet.
- What still reads as CG is material, for Phase 3: one flat beige for all stone, flat pale green moss stones, one even
  saturated orange over the roof.
- Review tools: `Tools/Art/compare_closeups.py` (before/after close-ups per element from two tour runs). The PhotoTour
  now keeps running when its window loses focus.

## Phase 2: unique UVs and baked masks

1. Script a second UV set (UV1) per building: non-overlapping, packed, a fixed margin.
2. Bake per building into one RGBA mask texture (packed like `pack_mask_maps.py`):
   - R: ambient occlusion (creases, under eaves and sills, wall feet),
   - G: curvature (convex edges for chipping, concave for dirt),
   - B: drip / run-off (AO dragged downward below sills, cornices and window corners),
   - A: wall-foot and height gradient (damp, splash-back).
3. Write the mask next to the FBX; the model importer assigns it to the building's materials.
4. Bake resolution from D3; the bake runs in the existing script flow so every re-run rebuilds it.

Done when: masks exist for the test house and look right overlaid in Blender.

## Phase 3: layered facade materials

1. `HdrpMaterials` gets a creator for the layered material (D1), still the only place that builds materials.
2. Facade layers: **base** (plaster or stone, per house), **exposed** (stone or brick where plaster has gone),
   **grime/damp** (darker, rougher), **moss/lichen** (on ledges, wall feet, north faces). Blended by the baked
   masks plus height-based blending for crisp edges.
3. Stone trim gets its own scanned stone, with edge wear from curvature (lighter, rougher chips).
4. Roof tiles: per-tile colour variation, moss in valleys and along eaves, darker under the ridge. This replaces the
   roof moss decals (`BuildingWear.json`), which read as stains.
5. Per-house amounts in config: extend `BuildingVariation.json` with dirt, damp and moss amounts (with defaults and
   validation, applied through `BuildingTinter`'s property blocks or per-variant materials, whichever profiles better).
6. Gather the CC0 scans needed: plasters, stones, grime and moss sets from Poly Haven and ambientCG
   (`fetch_cc0_textures.py`).

Done when: the test house facade holds up next to the CoH3 crop at the closest zoom (per-element review, below).

## Phase 4: replace the toy elements

1. **Flower boxes:** leaf and petal alpha cards (existing leaf-card pipeline, `make_flower_textures.py`), trailing
   plants hanging over the edge, a textured box.
2. **Lamp post:** rebuilt with round profiles, smooth shading and metal material; glass panes with a lit, not flat,
   look. Or a CC0 scan if Poly Haven has a fitting one.
3. **Bench and other kit props** (`build_bench`, `build_crate`, `build_barrel`): swap for the CC0 scans we already have
   (`ScannedPropAssets`) wherever a scan exists.
4. **Garden walls:** coursed or rubble stone with coping, no box holes.
5. Audit every other kit primitive for the same problem and list what's left.

## Phase 5: ground

1. Street material as a layered material: cobbles, packed dirt, worn path. Blended by a mask from the city plan
   (busier routes wear more, dirt gathers at wall feet and in corners), with height-based blending so dirt fills the
   joints first.
2. Kerbs, drains and gutters as geometry; broken and missing setts; moss in cracks from the height map.
3. A damp, dirty band where walls meet the street, in the ground material (not decals).
4. Grass areas: mixed grass with dirt patches, no flat green tile.
5. Quay walls: rebuilt with the Phase 1 rules (capping stones, uneven joints, waterline stain from the height mask).

## Phase 6: decal library

Replace the procedural placeholders (`make_atmosphere_textures.py`) with CC0 scanned decals: leaks, water stains,
cracks, patched plaster, posters, painted signs. Placed by rules (near downpipes, under sills, by doors), with the same
seeded variety as the rest of the town.

## Phase 7: roll-out

1. Apply Phases 1–6 to all row-house variants, then the other buildings (corner house, townhouse, tavern, workshop,
   school, farmhouse, church, market hall).
2. Profile against D4; add lower-quality fallbacks (fewer layers, smaller masks) for weaker GPUs.
3. New full PhotoTour set compared against the 2026-12-06 baseline.

## Review method for every step

- Build the exe and run the PhotoTour; the user checks the look in the exe.
- Compare **element by element** (facade, trim, shutters, flowers, lamp, street, walls) at the same zoom as the CoH3
  crop. For each element say plainly "still reads as toy-like" or "holds up", and why (shape, material, wear).
- List what is still wrong before what improved. If an element is still wrong because of how it is built, change
  how it is built; don't keep retuning values.

## Rules that apply to every step

- Free CC0 sources only (Poly Haven, ambientCG); record each source in the fetch scripts.
- Tunable values (wear amounts, tints, densities) go in `Assets/StreamingAssets/Config/*.json`, not in code.
- Materials only through `HdrpMaterials`; any new shader (D1) is agreed with Ci and added to `CLAUDE.md`.
- Changes to Graphics/Quality settings, volume profiles or the pipeline asset are logged in `CollaborationNotes.md`.
- Scene and prefab rebuilds are listed as editor steps; check other branches first.
- New Core logic (mask planning, config) gets EditMode tests.

## Related, outside this plan

- Selection circles and move lines are thick and saturated; CoH3 keeps them thin and subtle so they don't fight the
  art. That's a UI task.
