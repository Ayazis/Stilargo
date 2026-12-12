# Ivy plan: ivy as its own object, with variants

Status (2026-12-12): run 1 (steps 1-3) done, not committed; run 2 is set aside by FL for later. Pilot: the House 1 ruin, branch `feature/house1-ruin`.
Part of [post-apocalyptic-look-plan.md](post-apocalyptic-look-plan.md) (Step 8 and City scale). Where the two disagree
about ivy, this file is newer.

"Measured" was read from the FBX or a log; "estimate" was calculated.

## Goal

- The ivy's leaves, shell and trunks leave the house mesh and get renderers of their own, so Unity can set their LOD,
  shadows and visibility apart from the house.
- Copies of a house type get one of three ivy variants, so neighbours don't look identical.
- The walls carry painted ivy, so distant houses still read as overgrown.
- Everything is priced for the town: each type stands 10-16 times, with dozens of houses in view from 10-60 m up.

**Target look:** at 26-60 m each ruin reads as one century of lacy Boston ivy, and neighbouring copies have visibly
different outlines and hanging growth.

## Decisions (FL, 2026-12-12)

| # | Question | Decision |
| --- | --- | --- |
| I1 | May copies share the same old, painted ivy and differ only in young growth? | Yes. If copies still look alike at 40-60 m, try option D below. |
| I2 | May the paint step make distant walls greener before the variants arrive? | Yes, but paint only the ivy that is there now. Growing more towards 47 % cover is a separate decision. |
| I3 | Should the weeds leave the house mesh too? | Yes, as a follow-up with the same mechanism, after step 3's numbers. |

Still open: leaf shadows on or off, to be decided from step 3's pictures and numbers.

## Where it stands

Ivy and weeds are joined into the house after the bake and exported as one object (`build_house_1_ruin.py`,
`with_plants`).

**The walls have far less painted ivy than the older docs say.** `kit/ivy_paint.py` paints only the field of the thick
dark shell (`kit/ivy_mass.py`). The leaf cards (`kit/ivy_canopy.py`) also grow on thin strands that have no paint.

| Wall | Painted | Leaf cards |
| --- | --- | --- |
| Front | 0 % | 20 % |
| Right | 13 % | 17 % |
| Back | 11 % | 25 % |
| Left | 0 % | 29 % |

Triangles in the current FBX (measured; 89,993 in total, 10 material slots):

| Part | Triangles |
| --- | --- |
| Ivy cards (560 wall cards, 320 fallen leaves) | 1,760 |
| Ivy shell | 656 |
| Ivy trunks | 490 |
| **Ivy total** | **2,906** |
| Weeds | 13,452 |

The ivy's cost is overdraw, not triangles: 182 m² of card area per house, 48 % of it leaf.

No existing tour log is a valid baseline: they predate the Unity 6000.7 upgrade, and the district logs that were checked
also predate the ivy rework.

## Design

One FBX, with the ivy as child objects:

| Object | Holds | Slots |
| --- | --- | --- |
| `House1Ruin` | House and weeds | 7 |
| `IvyBody` | Shell and trunks; shared by all variants because it matches the paint | 2 |
| `IvyLeavesA/B/C` | Leaf cards and fallen leaves; one is active per house | 1 |

One FBX lets the import rule see the house and ivy meshes together and copy LOD settings across. Atlases and materials
stay shared.

### Old and young growth

- **Old growth:** strands two or more lanes wide, with their cards. Painted on the walls, identical in every variant.
- **Young growth:** single-lane strands, hanging tips, heads on broken tops and fallen leaves. Drawn from a seed per
  variant.
- **Rule:** a variant may add ivy where there is no paint, but never leaves painted wall bare. Cards over bare brick look
  right; paint without cards reads as a green stain.

Options compared (costs are estimates):

| Option | Extra texture memory | Verdict |
| --- | --- | --- |
| **A. Old growth shared and painted, young growth varies** | 0 | **Chosen** |
| B. Mask or decal per variant | ~1.3 MB per 1024 mask | Rejected: breaks the shared-textures rule; ~4 projectors per house, and decals also hit cards and rubble |
| C. Bake per variant | ~107 MB per house type | Rejected: ~1.8 GB over 17 types |
| D. No paint, one shell per variant | 0 | Fallback: ~650 more triangles in memory per variant, and no painted walls |

### LOD, shadows and culling

- A mesh of loose cards may get only one level from Unity's LOD generator, and `WildPlants` then silently stops
  thinning. So the ivy meshes skip the generator: the import rule gives them the house's `lodCount` and
  `lodSelectionCurve`, plus the thinning shares.
- At spawn, house and ivy renderers get the same combined `localBounds`, so they should switch level together. Unity
  doesn't document which bounds it uses; step 2 checks it in the exe.
- Don't add a LODGroup: Unity advises against combining it with Mesh LOD.
- `IvyBody` always casts shadows. Leaf shadows are a switch in `Ivy.json`, on at first so the split stays neutral.
- Frustum culling gains almost nothing, because ivy and house share the same space.

## Steps

All steps are look level L1 (outline, value) or cost. No new assets are needed.

### Run 1: split and measure

1. **Fresh baseline**
   - Build the current branch (unity-build)
   - Run `RuinDistrict` twice, then `RuinDistrictIntact` and `House1Ruin` (photo-tour)
   - Done when: all logs are on Unity 6000.7 and the two district runs show the noise band.
2. **Split with one variant, same look**
   - `kit/ivy.py`: split `build_ivy` into body and leaves, and store looseness (see Later). `kit/build.py`: `export` takes
     optional child objects. Update `build_house_1_ruin.py` (blender-builder)
   - C# (main session):
     - Import: `MeshLodImportRule` (version 14), `WildPlants`, `BlenderHouseAssets`, `House1RuinAssets`.
     - New: `Gameplay/City/HouseIvy.cs`, `Core/City/IvySettings.cs`, `Infrastructure/Config/IvyConfig.cs`.
     - New `StreamingAssets/Config/Ivy.json`: `isShown`, `variantsInUse` (1), `leavesCastShadows` (true).
     - Wiring: `GameConfig`, `GameConfigLoader`, `CityPlan`, `WorldInstaller`, `CitySpawner`. The showcase house and its
       copies use the same call.
   - New EditMode tests: ivy meshes get the house's level count and curve; cards thin even when the generator gives one
     level; config defaults and validation; the same seed gives the same variant (unity-tests)
   - Run `Stilargo → Rebuild House 1 Ruin`, then build the exe (unity-build)
   - Run the tours and cut side-by-side images against step 1 (photo-tour)
   - Done when: tests pass, triangles per slot match the table above, the import log shows the ivy levels, house and ivy
     switch level together, and the shots match step 1.
3. **Measure the ivy on its own**
   - Run `RuinDistrict` three times from the same exe, editing only `Ivy.json`: as is, leaf shadows off, ivy hidden
     (photo-tour)
   - Done when: there is a table of ms per shot and FL has seen the shadows on/off pair.

**FL approves before run 2 starts.**

### Run 2: paint and variants

4. **Match the paint to the old growth**
   - `kit/ivy_curtains.py`: mark old and young strands. `kit/ivy_canopy.py`: draw their cards from separate random
     streams. `kit/ivy_paint.py`: stamp the old cards' leaves into the paint, about 128 px/m. Re-bake (blender-builder)
   - Build the exe (unity-build)
   - Run the tours with the ivy shown and hidden (photo-tour)
   - The separate streams shift some cards, so this step changes the look a little.
   - Done when: with the ivy hidden, the 40 and 60 m shots still show ivy on all four walls, openings are clear, and no
     green stain shows up close.
5. **Variants B and C**
   - Young growth per variant seed. The build log prints cards and cover per variant, and the build fails if a variant
     leaves painted wall bare (blender-builder)
   - Set `variantsInUse` to 3, and pick the variant from the plot's seed (`BuildingVariationSettings.SeedFor`) with a salt
     of its own: `HouseVariantPicker` already uses `seed % count`, so without a salt the same house model always gets the
     same ivy. Add the tour `RuinIvyVariants.json`: neighbouring copies at 20 m from two sides, plus 40 and 60 m (main
     session)
   - New EditMode tests: the pick is stable, stays in range, spreads over all variants and is independent of the house
     pick (unity-tests)
   - Build the exe (unity-build)
   - Run the tours with `variantsInUse` 1 and 3 (photo-tour)
   - Done when: neighbours differ in outline at 20-26 m, the cost meets the budget, and FL has judged it in the exe.
6. **Write it down**
   - Update the look plan, the Plants section of `house-rollout-checklist.md` and `CollaborationNotes.md` (main session)

## Budget

| | Now | After the split | With 3 variants |
| --- | --- | --- | --- |
| Ivy triangles drawn per house, LOD0 | 2,906 | same | ≤ 4,000 |
| Renderers per house | 1 | 3 | 3 |
| Draws per house per pass | 10 | 10 | 10 |
| Renderers, 16-house district / 40 houses in view | 16 / 40 | 48 / 120 | same |
| Texture memory | 921 MB (older build) | +0 | +0 |
| Leaf mesh memory per house type (estimate) | 0.2 MB | same | 0.6 MB |
| GPU time, district | measured in step 1 | within noise | ≤ +0.5 ms over one variant |

**Expect no frame-time gain from the split itself.** Gains come from leaf shadows (up to about 160 draws per shadow
cascade for 40 houses, estimate) and from the LOD shares.

## Risks

- **The house itself still repeats.** Every copy has the same collapsed corner; ivy variants only soften that.
- **LODs may not switch together** if Unity uses the mesh's own bounds. Fallback: write the same bounds into the ivy
  meshes in the import rule.
- **The house's own LODs and z-fighting fix (`CoplanarFaceFix`) may shift slightly** once the ivy leaves its mesh. Compare
  the import logs.
- **Other house types:** `RoofProfileBaker` measures roofs from every child mesh, so it must skip ivy before this reaches
  garrisoned buildings.
- **Shared with Ci:** the new import rule version re-imports every model once; `GameConfig`, `CityPlan`, `WorldInstaller`
  and `CitySpawner` get small additions; `House1Ruin.prefab` is regenerated. `World.prefab` should not change; check that
  its reference survives. Log this in `CollaborationNotes.md` when step 2 lands.

## Later, not in this plan

- **Reactive leaves:** wind flutter first, then leaf bursts and shockwaves with combat effects. Step 2 prepares for it by
  storing how loose each leaf is in a second UV channel (0 at the stem, 1 at a hanging tip; about 28 KB per variant,
  estimate). It needs a custom HDRP shader, which FL has to approve first. Painted ivy can't move, so movement must fade
  out with distance.
- **Weeds as their own object** (I3).
- **Open look items:** old trunks, the wall foot and roof ivy stay in the look plan.

## Run 1 results (2026-12-12)

- Split: `IvyBody` 1,146 and `IvyLeavesA` 1,760 triangles, house 87,087; 1771 EditMode tests green; 921 MB textures
  before and after.
- Frame times drift 3-7 ms between identical runs here, more than the effects looked for.
- `RuinDistrict`: split is within noise of the baseline.
- Leaf shadows off: -1 to -4 ms on average, but the two rounds disagree by as much, so **the cost is not established**.
  Ivy hidden: within noise.
- **Open:** `RuinDistrictIntact` is slower after the split in both pairs of runs (+3 to +11 ms). Cause not investigated.
- Found, not fixed: all 47 hanging-strand cards are upside down (`tail_cards`). Candidate for step 4.
- Leaf looseness values chosen: hanging tips 1.0, wall mats 0.35, fallen leaves 0.
- Logs and pictures: `Builds/PhotoTour/ivy-*`, `Builds/Review/ivy_split_*` and `ivy-s3`.

## Out of date elsewhere (fixed in step 6)

- Look plan, Step 8 and City scale: "the cards are painted into the bake" (only the shell is); 15.8k and 27k ivy triangles
  (now 2.9k); about 47 % cover (that is a cap the growth doesn't reach); the "uncommitted" handover.
- `house-rollout-checklist.md`: ivy "covers about two thirds".
- `asset-rollout-plan.md`, R4: counts on the GPU Resident Drawer, which is off in `HdrpPipeline.asset`.
- `CollaborationNotes.md`: an old entry is pasted into the header's format line.
