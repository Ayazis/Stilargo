# Asset roll-out plan: everything to House 1's standard

Goal: every building, prop and canal piece in the town gets the same treatment as House 1 (`Tools/Art/build_house_1.py`,
approved by FL 2026-12-09), and the town still runs within budget (RTX 4070, 4K with DLSS, 60 fps).

This plan replaces Phase 7 of [aaa-assets-plan.md](aaa-assets-plan.md) and absorbs its Phases 4–6 (toy elements,
ground, decals). [house-rollout-checklist.md](house-rollout-checklist.md) is the step list each model goes through;
this document is the order, the shared work and the decisions.

## Principles (what made House 1 work)

1. **Big shapes as geometry, small detail baked.** Anything that catches light or casts a shadow at RTS distance
   (about 5 cm and up: stones proud of the wall, window layers, shutters, tile barrels, course steps) is low-poly
   geometry in the game model. Chips, slats, planks, mortar and paint wear are baked from a detailed copy into one
   texture sheet. A roof with its tiles only baked on read as a flat picture.
2. **Nothing identical.** Every stone, tile and window differs: colour per block, scan patch per block, per-window
   shutter state, paint, curtains, a few exceptions (bricked up, broken, shutterless). Seeded, so a model rebuilds
   the same.
3. **Age where water and people would put it.** Damp and splash at the wall foot, moss low and on ledges, grime under
   sills, debris along the plinth, a wall-foot decal on the measured footprint.
4. **Real materials only.** CC0 scans (Poly Haven, ambientCG), desaturated or tinted to physical values; no flat colour
   on anything bigger than a hand.
5. **Judged in the exe, per element.** PhotoTour at the closest zoom, 26 m and the reference angle; each element "holds
   up" or "still reads as toy-like"; FL approves before the next model starts.

## Decisions needed before Phase A

| # | Question | Proposal |
|---|---|---|
| R1 | How do the other buildings get House 1's techniques? | **A shared kit, not 17 copies of an 86 KB script.** Phase A moves House 1's builders (masonry, windows, shutters, plants, tiled roof, wall foot, materials, two-fidelity build, bake) into kit modules. Each building script stays a short layout. |
| R3 | Bake sheet sizes | 4096 for the church, market hall, school and townhouse; 2048 for the rest; a 2048 roof sheet per building. Shared prop atlases (Phase F). About 0.9 GB of video memory in all; measured on the pilot. |
| R4 | The same model stands 10–16 times in town (House 1: 16). Baked looks make copies obvious. | Per copy: mirror where the plot allows, a plaster tint and dirt amount from `BuildingVariation.json` on the baked colour, and its own wall-foot decal. More bake variants only if that still reads as copies. Tinting keeps one material per model, so the GPU Resident Drawer can still batch them. |
| R5 | Reference per building | Only House 1 and the corner house have a concept image. For the rest, work from the CanalTown overviews and the CoH3 board, or FL supplies concept art per building first. |
| R7 | Triangle budget | House 1 is 94k faces at full detail (12k of them roof tiles, 59k plants removed in LODs). Proposal: 60–100k full detail per house, LOD1 ≤ 50%, plants and tiles thinned in LOD2+. Set from the pilot's measurement. |

(R2, the pilot, and R6, House 1's material flaws, are settled: the pilot is Phase B, and the flaws are fixed.)

## Phase A: shared kit (no visual change) — done 2026-12-09

Done on `feature/house-kit-phase-a`: the kit is `Tools/Art/kit` (`state`, `fidelity`, `layout` added to the modules
below; window and door builders are in `openings`, chimney and downpipes in `roof`). The rebuilt House 1 matches
today's face for face (detailed 410,303 and slim 94,474 faces, same geometry and slots; bake sheets equal up to bake
noise), so its FBX, sheets and prefab were left as committed. Unity: `BakedBuildingLooks.For(model)`. Gable roofs
(`HouseLayout(roof="gable")`) were checked on a test build of House 1's facades under a gable roof.


1. Split `build_house_1.py` into kit modules under `Tools/Art/kit/`: `mesh` (Mesh, Side, wear_blocks, edge
   breakup), `masonry` (quoins, surrounds, arches, plinth, cornice, mortar beds), `openings` (frames, panes, curtains,
   dark room, shutters, louvres, cracks, bricked-up and broken windows), `plants` (window boxes, balcony planters),
   `roof` (modelled tiles for hip and gable roofs, hips, ridges, gutters, chimneys), `wall_foot` (debris, damp),
   `materials` (scans, block palettes, moss, damp, wear) and `build` (two-fidelity build, hidden faces, bake, export).
   `house_bake.py` stays as it is.
2. `build_house_1.py` becomes a layout on the kit. Check: the rebuilt House 1 matches today's (face count, a
   side-by-side of the bake sheets and the PhotoTour shots).
3. Unity: one generic set of looks for every baked building (baked sheet, roof sheet, glass, plants, deck, lamp glow),
   so a new building needs no C# of its own; `House1Assets` uses it. EditMode tests for it.
4. Gable roofs, ridge tiles and verges in the kit roof (House 1 only has a hip roof).

Done when: House 1 looks the same and `canal_kit.py` is no longer needed by the scripts moved so far.

## Phase B: pilot, one row house — done 2026-12-09

Built on `feature/row-house-mid-a` (now `Tools/Art/build_row_houses.py`): render over brick (`kit.plaster`) with
fallen patches (brick or the lime core showing), stucco bands, a string course, Juliet railings, window boxes, a
gable roof with flush verges, and plain party walls left out of the bake. Grime (streaks under every ledge, rising
damp with a tide mark, patch repairs, hairline cracks) is painted per facade into an image the render reads.

Measured (PhotoTour frame timing, same exe code with the old and new model, RTX 4070, 1080p):

| | Old `RowHouseMidA` | New |
|---|---|---|
| Triangles | 145k | 106k (plants on the full-detail LOD only) |
| Material slots | 71 | 8 |
| Texture memory (whole game) | 537 MB | 564 MB (+27 MB: a 2048 house and roof sheet) |
| Row-house views / town tour | 7.1–7.9 / 12.3–22.1 ms | 7.3–8.0 / 11.9–22.0 ms (no change) |

So per type: ~27 MB of sheets at 2048 (R3 holds: about 0.5 GB for the 17 types at this size), and the new triangle
count is below the old one (R7 holds). The town tour's overview, canal and low views already run at 20–22 ms
(below 60 fps) before this change; that is not the houses and needs its own look.

`RowHouseMidA` (most row-house plots, 3 storeys, plaster, balconies).

1. **New technique: plaster walls.** Most buildings are plaster, House 1 is brick. Plaster as a real layer a few cm
   proud of brick or rubble, with fallen patches showing what is under it, per-house tint, damp tide marks, grime
   streaks down from sills and cornices, hairline cracks. Proved here, then a kit module.
2. Build, bake, review per the checklist.
3. Measure the town view (Profiling tour: 26 m view and the town overview) before and after with all
   `RowHouseMidA` copies swapped: GPU ms, video memory, triangle count, import time. Sets R3 and R7.

Gate: FL approves the look, and the measurement fits the budget (or the plan changes before Phase C).

## Phase C: the other row houses — done 2026-12-09

Done on `feature/row-houses`: all nine row houses (the old `RowHouse` too) come from one layout script,
`Tools/Art/build_row_houses.py` (`VARIANTS`), on the kit; `build_row_house.py` and `build_row_house_variants.py` are
gone. New kit technique: shopfronts (`kit.shopfront`: pilasters, fascia with the shop's name, display window with
goods, glazed door, striped awning). Hip roofs on row houses stop flush at the party walls. R4: a `RowHouse` tint slot
in `BuildingVariation.json` tints each copy's baked sheets (render tone and dirt); mirroring was left out (it would
mirror the lettering). 35k–97k triangles per variant; texture memory 564 → 777 MB (+27 MB per type); town tour frame
times unchanged (11.8–21.6 ms).

`RowHouseNarrowA/B`, `RowHouseMidB`, `RowHouseMidShop`, `RowHouseWideA/B`, `RowHouseWideShop`, plus the old
`RowHouse` (replace or retire). New elements: shopfronts (glazed shop windows, painted fascia with a name, awning
cloth), hip and gable variants. R4's per-copy variation goes in here, as row houses repeat most.

## Phase D: the corner house and street-facing buildings — built 2026-12-09, awaiting FL's review

Done on `feature/phase-d-street-buildings`: `Tools/Art/build_street_buildings.py` builds all four on the kit, through
the new `kit.house` (a building = `Building` + `openings(side)` + optional extras; the row houses use it too and
rebuild face for face). The corner house follows `stilargo-finished-gameplay.png` (weathered ochre render over brick,
wide fallen patches, quoins, stone architraves) with a 4096 sheet, as the town's most common building (56 plots).
New kit parts: `kit.arcade` (arches with rusticated piers into a vaulted gallery with shops), hanging sign, café
tables, per-building plaster damage and plant thinning. Triangles vs the old models: corner 149k (153k), townhouse
118k (329k), tavern 91k (224k), detached 108k (192k). Texture memory 777 → 937 MB; town frame times unchanged.

1. `CornerHouse` (already bespoke; rebuild it on the kit), two street facades.
2. `Townhouse`: arcade of shops on the ground floor (vaults, piers, deep shade), balconies.
3. `Tavern`: shopfront, striped awning, hanging sign, café tables (tables become props, Phase F).
4. `DetachedHome`: four finished facades, garden side.

## Phase E: the special buildings

1. `Workshop`: brick, big arched timber doors, loft hatch and hoist beam. New: heavy timber, iron straps.
2. `School`: pedimented entrance, steps, carved "SCHOOL" inscription, long symmetrical facade.
3. `Farmhouse`: rubble stone (new: irregular stones as geometry, deep joints), low gable roof, big chimney.
4. `Church`: the largest model. Rose window tracery, columned portal, buttresses, tall round-headed windows, the
   bell tower with open belfry and bell. Probably two house sheets at 4096.
5. `MarketHall` and `MarketStall`: timber frame on stone piers, tiled hip roof, trestle tables, awning cloth.

## Phase F: props

The aaa-assets-plan Phase 4 list, done to the same rules:

1. Swap for CC0 scans where one fits (crates, barrels, planters, rocks are already scanned).
2. Build the rest with the kit and bake them into **shared prop atlases** (one 2048 sheet per family) instead of a
   sheet each: street (`StreetLamp`, `ParkBench`, `StoneBench`, bollards, `TownSign`, `Milestone`,
   `WaysideShrine`), square (`Fountain`, `Well`, `Monument`, `Gazebo`, `SquareInlay`, `CafeTerrace`), yard and garden
   (`Handcart`, `FarmCart`, `WoodPile`, `HayStack`, `WashingLine`, `FenceSegment`, `GardenWall`, `VegetableBed`),
   canal (`RowingBoat`).
3. Every prop gets wear where hands and weather touch it (polished handles, rust under rain lines, rotten feet).

## Phase G: canal and ground

1. `QuayWall`, `QuaySteps`, `Bridge`, `PondEdge`/`PondCorner`: coursed stone with the masonry rules, waterline stain,
   algae band, iron rings and chains.
2. Ground (aaa-assets-plan Phase 5): layered cobbles, dirt and worn paths, kerbs and gutters as geometry, broken setts,
   moss in cracks, a damp band at every wall foot in the ground material.
3. Decals (aaa-assets-plan Phase 6): CC0 leaks, stains, posters, painted signs, placed by rule.

## Phase H: whole town

1. Full PhotoTour set against the 2026-12-06 baseline.
2. Profile against the budget; lower-quality fallbacks (smaller sheets, fewer LODs) on the Graphics menu presets.
3. Update `CollaborationNotes.md` for Ci with what changed in the import rules and materials.

Out of scope here: trees, fields and leaf cards (aaa-graphics-plan), units and weapons.

## How each model is done

Follow [house-rollout-checklist.md](house-rollout-checklist.md): prepare (baseline shots and numbers), geometry,
bake, Unity, check. One model per feature branch, merged under the merge rule (build, tests and game still work), so
Ci can follow along and scenes and prefabs don't pile up conflicts.
