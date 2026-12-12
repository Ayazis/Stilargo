# Post-apocalyptic look: plan (House 1 first)

Goal: Stilargo looks like the GDD's post-apocalyptic city, not a sunny Mediterranean town. House 1, the showcase house
(`Tools/Art/build_house_1.py`, placed by `ShowcaseHouse`), goes first and sets the standard. The rest of the town
follows the same way the asset roll-out did ([asset-rollout-plan.md](asset-rollout-plan.md)).

The damage is **static**: built into the model and its bake, the same in every match and every gameplay state.
Damage that reacts to the game is out of scope for now (see the end of this plan). House 1 will be repaired and
occupied one day, so the ruin keeps the structure a repair would build on: its walls, about half its roof and all
its floors.

References:

| | |
|---|---|
| Target | `ConceptArt/PostApocalyptic/House_1_ruined_100_years.webp`: House 1 after 100 years, from the reference angle (`a6`). Follow it for damage, colour and light. The plan still asks for what it lacks: rubble mounds below the collapsed corner, fireplaces inside and ivy as lacy curtains over about 47 % of the side walls (the concept shows brick through the leaves, not a blanket). |
| Earlier impression | `ConceptArt/PostApocalyptic/House_1_ruined.png`: the first artist's impression, roughly 10–20 years of decay. Mood only. |
| Now | `ConceptArt/PostApocalyptic/House_1_before.webp`: House 1 in the exe, 2026-12-09 |
| Quality bar | `ConceptArt/QualityReference/coh3-ruined-house-sherman.webp`: ruined masonry, rubble and roof damage at RTS distance. Use it to judge quality only. Copy nothing from it. |

This plan adds to the existing pipeline: the Blender kit (`Tools/Art/kit`), the two-fidelity build and bake,
`BakedBuildingLooks`, PhotoTours and FL's review in the exe. It does not replace any of it. The rules in
[house-rollout-checklist.md](house-rollout-checklist.md) still apply. This plan adds a decay layer on top of them.

## Look statement

> Stilargo, about 100 years after a war. The war left shell holes and scars. Then a century of rain, frost and
> growth did the rest: roofs fell in, floors sagged and rotted, everything exposed to the weather wore away, iron
> rusted thin, soil built up and trees grew tall beside the houses. People live in the city again (the players'
> organisations, scavengers), and mutants roam it, but House 1 shows nothing recent: only the war and 100 years of
> nature.

Every choice follows from this statement:
- **Wood** survives only where the remaining roof kept it dry: grey, sagging floors and rafters. Exposed wood
  (frames, shutters, doors, timbers in the open) is gone or left as a few grey, rotten fragments.
- **Iron** (railings, brackets, gutters) is rusted thin, partly gone, with rust stains below where it was.
- **Glass, paint, curtains and lamps** are gone.
- **Masonry** survives but is worn: eroded mortar, frost-spalled bricks, ragged wall tops where the roof is gone,
  one collapsed corner.
- **Nature** is mature: a full-grown tree, ivy trunks as thick as an arm, soil, grass and brambles over the rubble.
- **Nothing looks fresh.** No sharp, bright breaks, no shiny metal, no fresh soot. Every edge is weathered,
  rounded and overgrown.

## What changes on House 1

The chimney stands at the front-right (`CHIMNEY_XY`). The camera usually sees the front and right faces.

| Element | Now | Target (100 years) |
|---|---|---|
| Roof | Intact tiled hip roof | About half survives: the back and right slopes and the chimney corner, sagging, mossy, tiles missing. The front-left part has fallen in. Broken grey rafters stick out along the break; the fallen tiles and timbers lie on the top floor. |
| Corner | Intact | The front-left upper corner has collapsed in a stepped break down to about the first floor. The floors' edges are exposed there: joist ends and hanging boards, rooms open to view. |
| Wall tops | Cornice under the eaves | Under the fallen roof: ragged, 0.3–1 m lost, cornice gone, plants on top. Under the surviving roof: eaves and cornice still there, gutters gone. |
| Chimney | Pot and smoke | Rises from the surviving roof corner; top courses lost, no pot, no smoke |
| Floors and inside | A solid core and fake dark rooms behind the windows | Real storeys. Every floor is still there but sagging and rotten, with holes; the top floor carries the fallen roof. Inside walls have old plaster with faded paint per storey, fireplaces on the chimney wall. |
| Tree | None | None (P11). |
| Brick | Warm, clean, hairline cracks | Eroded mortar joints, frost-spalled faces, lichen and algae, rust stains, wide cracks, the weathered shell crater with plants in it |
| Quoins, surrounds | Chipped | Some blocks fallen, heavily worn, moss |
| Windows | Glass, frames, curtains, a dark room behind | Empty holes with stone surrounds. Behind them, real rooms: dark under the surviving roof, lit where the roof and corner are open. A hinge pin, a fragment of frame here and there. |
| Shutters | Painted, open or closed | Gone. One rotted leaf lies on the ground. |
| Door | Panelled door | Gone. A soil and debris ramp in the opening. |
| Balcony | Planter, railing | The stone slab survives on its corbels; the railing is rusted thin, partly hanging; a plant grows on the slab |
| Gutters, downpipes, lantern | Intact | Gone. A bracket or two and rust stains remain. |
| "24" plaque | Clean | Kept: an enamel plaque that survived, faded and rust-edged. It is the one sign of the old life outside. |
| Ivy | None | Lacy curtains over about 47 % of the side walls (brick showing through, windows clear): thick old trunks, bushy heads at the broken wall tops, hanging into the openings |
| Wall foot | Soil lumps, moss cushions | 10–30 cm of soil built up over the plinth; overgrown rubble mounds; grass, brambles, nettles |
| Around it | Clean cobble pad | The pad mostly buried under soil and grass, cobbles showing in patches, leaf litter under the tree. No war debris. |
| Light | Sunny, golden, hard shadows | Hazy overcast, soft shadows, muted but green and alive, not monochrome |

## Decisions (answered 2026-12-10)

| # | Question | Decision |
|---|---|---|
| P1 | Story and time since the fall | About 100 years after a war, decayed realistically (the look statement). House 1 keeps enough structure to be repaired later (P9–P12). |
| P2 | Is every building damaged the same? | No: four tiers, mixed per district. Renamed for 100 years (a burnt-out house and a roofless one look alike after a century): **Holding** (roof on but sagging and holed; frames gone; heavy ivy), **Partly fallen** (about half the roof down; House 1), **Roofless shell**, **Collapsed** (wall stumps and overgrown mounds). The mix is set at roll-out. |
| P3 | House 1 models | Keep both. A new model, `House1Ruin`, is what the game uses; there is no switch. The intact House 1's code (`build_house_1.py`, `House1Assets`) stays and keeps building; the game no longer references it, so it isn't in the exe. |
| P4 | Lighting | A new `ashenOvercast` preset, used only by the House 1 tours for now. The game's default light and colour grade change in R1. |
| P5 | Rubble outside the footprint | Visual only. House 1 is decorative: it stands on its own pad and units walk past it (`PropFactory.IgnoredByNavigation`), so nothing in gameplay changes. |
| P6 | Licences | Anything free, including non-commercial (NC) licences, plus our own Blender work. Every asset that isn't CC0 or our own gets a line in `docs/asset-credits.md` (source, author, licence). |
| P7 | Survivor traces on House 1 | None: pure abandonment. |
| P8 | War debris around House 1 | None. The war shows only in the house: the old shell crater and scars. |
| P9 | How much roof survives | About half: the back and right slopes and the chimney corner. The front-left part has fallen in. |
| P10 | Floors | All floors are still there, damaged: sagging, rotten, with holes, debris on top. |
| P11 | The tree | None (FL, 2026-12-10). A tree beside the house read as a separate tree; grown inside, up through the floors, its crown hid the open rooms from above. House 1 has no tree. |
| P12 | The collapsed corner | Kept: the front-left upper corner has fallen down to about the first floor. |

## Do

- **Decay follows the 100 years.** Ask of every part: what was it made of, was it sheltered, and what does a century
  do to that? Wood lasts only under the roof, iron is rusted thin, glass and paint are gone, soil builds up, and
  plants are mature.
- **Weather every break.** Old breaks are rounded and darkened, with moss, lichen and plants in them. The shell
  crater is 100 years old too.
- **Tell a decay story, cause → effect.**
  - The shell hit weakened the front-left, so that corner collapsed.
  - The roof above it lost its support and fell in, onto the top floor.
  - Rain got in there, so those floors are the most rotten and holed, with moss and plants where light reaches.
  - The roof still shelters the back and right, so there the floors and cornice survive.
  - The tree's roots push, so a crack runs up the left wall from its foot.
  - The gutters went, so rust stains mark where the brackets were.

  A damage plan decides these causes once, and every builder reads it (Step 2).
- **Concentrate the big losses.** The fallen roof part and the collapsed corner are together at the front-left; the
  back and right stay more complete. The eye needs rest to read the story.
- **Make the inside worth looking into.** The camera sees the inside through the roof break, the collapsed corner
  and the windows. Give it faded paint per storey, fireplaces, sagging floors with holes, debris and plants where
  light falls.
- **Big shapes as geometry, small detail baked.** This is House 1's rule: anything about 5 cm and up that catches
  light (ragged wall tops, the collapsed corner, rafters, joist ends, floor holes, fallen stones, rubble) is
  geometry. Eroded mortar, spalling, lichen and stains go in the bake.
- **Let nature grow where it would.** Ivy roots at corners and on the damp side. Moss grows on shaded faces and under
  drips. Grass, valerian and small shrubs grow on the broken wall tops and ledges. Inside, ferns and moss grow where
  the rain gets in.
- **Keep some memory of life.** The "24" plaque, faded paint colours per room, a fireplace surround. The contrast with
  what used to be there makes the house look abandoned and sad, not just old.
- **Keep it repairable.** House 1 will be repaired and occupied one day: keep its walls, half its roof and all its
  floors recognisable as the house it was.
- **Keep it green and alive.** After 100 years nature dominates: greens, the brick reds and greys, ochre lichen,
  orange rust. Not a brown, dusty filter.
- **Stay physically plausible.** 1 unit = 1 m. PBR albedo: nothing darker than about 0.03–0.04 linear, nothing
  pure black or white. Overcast light in physical lux.
- **Everything is seeded.** Decay draws come from their own random stream (`ruin_rng`), so the detailed and slim
  builds stay in step and other buildings rebuild face for face.
- **Make decay opt-in in the kit.** `Ruin.NONE` is the default. A building opts in with its own profile. Use new
  modules and types, not `if ruined:` branches spread through existing builders.
- **Judge in the exe**, at the closest zoom, at 26 m and at the reference angle, under both `ashenOvercast` and
  `clearAfternoon`. Element by element: "holds up" or "still reads as toy-like". FL approves.
- **Measure before and after**: triangles, material slots, texture memory, GPU ms.
- **Record every source.** CC0 sources go in `fetch_cc0_textures.py` / `fetch_cc0_models.py`. Everything else also
  gets a line in `docs/asset-credits.md`. Log shared-file changes in `CollaborationNotes.md`.

## Don't

- **Don't make it look freshly damaged.** Sharp broken bricks, bright fresh breaks, splintered pale wood, shiny metal
  and black soot all say "last week", not "a century ago".
- **Don't leave exposed wood that couldn't survive.** No frames, shutters or doors; no fresh timber where the rain
  reaches. Surviving floors and rafters are grey, sagging and rotten at the edges.
- **Don't keep the fake dark rooms.** The house has real storeys now. Through a window you see a real room: its
  floor, walls and ceiling, dark under the roof and lit where it is open.
- **Don't let the inside look thin.** Walls need their real thickness in the openings, at the broken tops and at the
  collapsed corner. Floors need their real depth (boards on joists) where their edges show.
- **Don't apply a brown filter.** Darkening and desaturating everything is not post-apocalyptic. It is just dull.
- **Don't spread decay evenly.** The same missing stones everywhere, or uniform cracks, read as a pattern, not
  as history.
- **Don't fake big shapes with a normal map.** A roof whose tiles were only baked on already read as a flat picture.
  A roof break or a collapsed corner baked into a normal map would read the same way.
- **Don't let the tree hide the house.** It grows from the left half, the side the camera sees least, and its crown stays
  clear of the front and right facades at the reference angle.
- **Don't use transparent (alpha-blended) materials for leaves or plants.** Use alpha clip. Blended materials break
  depth (the fog pass, TAA/DLSS, SSR) and sort badly.
- **Don't depend on Blender add-ons or extensions in the build scripts.** They run with `--factory-startup`, so
  add-ons don't load. Ivy Gen and Cell Fracture are fine for look-development, but the pipeline must be kit Python
  or a committed source file in `Tools/Art/Sources`.
- **Don't mix in stylised or low-poly packs** (Kenney, Quaternius, Synty, etc.) next to the photoreal scans.
- **Don't break other buildings.** Every kit building must still rebuild face for face until it opts in.
- **Don't change the intact House 1.** `build_house_1.py` and its assets stay as they are; the ruin is its own model.
- **Don't add life signs**: no chimney smoke, no lamp glow, no flowers in boxes, no survivor traces, no war debris
  (P7, P8).
- **Don't overdo foliage density.** Too many alpha cards cost overdraw and shimmer under DLSS. Use sprig cards
  (many leaves per card), not one leaf per card.
- **Don't double the shadows.** Ivy, plants and the tree stay real-time geometry, so don't also bake their occlusion
  into the house sheet. Only paint the dirtier, greener wall under the ivy.
- **Don't hand-edit prefabs, scenes or volume profiles.** Rebuild through the menus (`Stilargo → Build World Prefab`,
  `Apply Photoreal Rendering Settings`).
- **Don't add Unity packages without asking.** None should be needed.
- **Don't copy reference games.** CoH3 and The Last of Us are quality and mood references only: no assets, layouts
  or recognisable designs from them.

## House 1: steps

Each step ends with: the Blender build, the bake, the Unity rebuild, EditMode tests, a Windows build, the House 1
tours and FL's verdict in the exe. Work on one feature branch, `feature/house1-ruin`.

### Step 0: Prepare

1. Run `git fetch`. Check that nobody else is changing `build_house_1.py`, the kit, the House 1 assets or
   `WorldPrefabBuilder`. Ci's phase 3 work (the start house) touches `WorldPrefabBuilder` and `MainSceneCreator`.
2. Optional but recommended: a new concept image of House 1 after 100 years, with half the roof, the collapsed
   corner and the tree beside it. The current impression shows roughly 10–20 years, so FL would otherwise judge
   against this plan's text alone.
3. Add three poses to `Tools/PhotoTours/AssetsTestHouse.json`:
   - one that matches the impression's framing (high front-right three-quarter view, about 14 m up, pitch about 40°);
   - one from the front-left into the collapsed corner;
   - one top-down into the roof break.

   Run the tour. Note the baseline: 94,474 triangles (slim), 6 material slots, texture memory, and GPU ms at the
   closest zoom and the 26 m view.
4. Add a new tour, `Tools/PhotoTours/House1Ruin.json`: the same poses with `lightingPresetName: "ashenOvercast"`.

**Baseline (2026-12-10)**, intact House 1, `AssetsTestHouse` tour, 3840×2160 screenshots, frame rate uncapped:

- Slim model: 94,474 faces = 122,893 triangles, 7 material slots (the figures above and in the budget count faces
  as triangles and say 6 slots).
- Texture memory: 864 MB.
- Mean frame time (whole frame, not GPU only): 52.9 ms closest (`a1`), 37.8 ms at 26 m (`a3`), 45.8 ms reference
  (`a6`) and corner (`a7`), 47.1 ms roof top-down (`a8`).

### Step 1: Target light (config only)

1. Add to `Lighting.json` a preset `ashenOvercast`, starting from the existing `overcast` and `mistyMorning`:
   sun pitch ~35°, 5000 K, ~25,000 lux, shadow softness ~8; fill ~4,000 lux at 6500 K; exposure +0.5 EV; fog mean
   free path ~300 m with volumetric fog on; clouds on.
2. Don't change the game's `presetName` or the volume profile's grade yet (P4, R1).

Done when: the exe shows today's House 1 in the new light through the new tour, and FL accepts it as the light to
judge in.

### Step 2: Kit scaffolding and the new model (no visual change yet)

1. `kit/ruin.py`: a `Ruin` profile made of small frozen dataclasses, defaulting to `Ruin.NONE`. Sketch:

   ```python
   HOUSE_1_RUIN = Ruin(
       roof=RoofDecay(fallen=FRONT_LEFT, surviving_share=0.5, sag_metres=(0.1, 0.25), missing_tiles=0.06,
                      broken_rafters=(5, 8)),
       shell=ShellDecay(collapsed_corner=FRONT_LEFT, collapse_down_to_storey=1, wall_top_loss_metres=(0.3, 1.0),
                        paint_per_storey=PAINT_PER_STOREY),
       floors=FloorDecay(sag_metres=(0.05, 0.15), rot_holes=(2, 4), carries_fallen_roof=True),
       walls=WallDecay(mortar_erosion_metres=0.015, spalled_brick_share=0.08, shell_hits=1, wide_cracks=4,
                       quoins_lost=4),
       openings=OpeningDecay(frame_fragments=2, lintel_collapses=2, surround_stones_lost=3, door="gone"),
       nature=Overgrowth(tree=TreeBeside(LEFT, height_metres=(14, 18)), ivy_cover=0.47, wall_top_plants=20,
                         soil_build_up_metres=(0.1, 0.3)),
   )
   ```

2. `kit/state.py`: add a `ruin_rng` stream with its own seed to `SEEDS`, so the other streams don't shift.
3. `kit/damage_plan.py`: decides the causes once per building: the fallen roof area and its break line, the collapsed
   corner, which floors have holes, which lintels failed, where the tree, the ivy roots and the rubble mounds are.
   The roof, shell, floor, wall, opening, grime, ivy and rubble builders all read from it, so the story stays
   consistent. A repaired variant can later read the same plan.
4. Refactor (larger, tell the user before starting): move `kit.plaster`'s `FacadePainter` into a shared
   `kit/grime.py`, so brick walls (outside and inside) can read a painted grime image too. Today
   `FACADE_GRIME_SLOTS` is `("Plaster",)` only. Plaster keeps its current output.
5. `Tools/Art/build_house_1_ruin.py`: a new layout script that imports House 1's layout, openings and fittings from
   `build_house_1.py` (unchanged) and adds `HOUSE_1_RUIN`. It exports `House1Ruin`
   (`Assets/_Project/Art/Models/House1Ruin/`, `Tools/Art/Blend/House1Ruin.blend`).
6. Regression check: House 1 rebuilds to 410,303 detailed and 94,474 slim faces. Every row house and street building
   rebuilds to its committed face counts.

Done when: the intact models are unchanged (all face counts match), and `House1Ruin` builds (still looking like
House 1 at this point).

### Step 3: Shell with storeys

1. **No core, no fake rooms**: the ruin has no solid core and no dark-room boxes behind the windows. Openings are
   holes through the wall into real rooms.
2. **Real wall thickness**: about 0.45 m at the ground floor and 0.35 m above (brick, thinning per storey). It shows
   in every opening's reveal, at the broken wall tops and at the collapsed corner.
3. **Floors**: one per storey, boards on joists, with their real depth where an edge shows.
   - They sag 5–15 cm, most under the roof break.
   - Two to four rot holes, the biggest in the top floor under the fallen roof, with a smaller one below it, so you
     see down through the storeys.
   - At the collapsed corner the floors end in broken joist ends and hanging boards.
4. **Inside faces**, in both builds:
   - Patches of old plaster with a faded paint colour per storey (for example faded blue, ochre, green), the rest
     bare brick.
   - Ceilings: the undersides of the floors above, seen through the windows.
   - The chimney breast with a fireplace opening and surround on each storey.
   - One brick partition wall per storey where it helps the rooms read.
5. **Bake space**: the inside faces need UV space. Try a separate 2048 "inside" sheet before growing the 4096 house
   sheet. Inside detail goes only where the camera sees it: through the roof break, the corner and the windows.
6. **Cutaway and repair**: this is also what phase 3 step 10 (cutaway shells) and a later repaired House 1 build on.
   Keep the parts per storey, and the roof separate, so a cutaway can hide them.

Done when: through the windows, the roof break and the collapsed corner, the inside reads as a real house that lost
part of its roof, not as a box.

### Step 4: Roof, wall tops, corner, chimney

**Status (2026-12-10):** built, with most of steps 5 and 6 and the rubble of step 9, in Blender only (not yet in the
exe, step 10). The walls are brick-cell grids (`kit/broken_wall.py`): the corner breaks in chunks along bed joints,
windows the break cut through are notched down to their sills, and crater, stair cracks, a rotted lintel's V and
missing bricks are real recesses and holes. Openings are brick-lined holes with shifted, tilted, slipped and lost
stones and a few frame remnants; the balcony rail is rusted and half hanging. The walls under the surviving roof
also have small holes, frost-eaten patches, war scars and clusters of missing bricks. Weeds from step 8 are in
(`kit/weeds.py`): grass and fern clumps on broken tops, sills, holes, the roof, rubble and the wall foot, ~29k
triangles, about twice the budget below until ivy and the tree are measured. Still open: the surface weathering of
step 5 (grime image on brick, lichen, rust stains), ivy and the tree (step 8) and soil build-up (step 9).


1. **Surviving roof** (back and right slopes, chimney corner):
   - Tiles from the kit's roof builder with an aged palette (browner, greyer, heavy moss and lichen).
   - Sag 10–25 cm, more than the intact house's 2.5–5 cm.
   - About 6 % of tiles missing in clusters, more slipped, and ridge and hip tiles missing in runs.
2. **The break**: a ragged line across the front and left slopes.
   - Five to eight grey, cracked rafter ends stick out past the last tiles. Battens hang, and the tiles at the edge
     have slipped.
   - The fallen part's tiles, rafters and battens lie on the top floor, grown over with moss and grass. Some have
     dropped through its hole to the floor below.
3. **Collapsed corner**: the front-left upper corner fallen in a stepped break down to about the first floor. It
   follows the brick courses and is rounded by weather. Its rubble lies below, outside and inside, overgrown.
4. **Wall tops**:
   - Under the fallen roof: 0.3–1 m lost unevenly, cornice gone, grass, valerian and small shrubs on top.
   - Under the surviving roof: the eaves and cornice stay, with the gutters gone and rust stains below.
5. **Chimney**: rises from the surviving roof corner. 3–6 courses lost in a stepped top, no pot. It gets no
   `chimney_tops` entry, so no smoke.

Done when: from 26 m the silhouette reads as half a roof over a broken corner, with the chimney as a landmark.

### Step 5: Wall surfaces

1. **Masonry**:
   - Mortar eroded 1–2 cm deep, so joints read as shadow lines in the bake.
   - About 8 % of bricks frost-spalled (face gone, rounded).
   - Lichen spots and green algae bands under drips and on the shaded side.
   - Rust stains where gutter and downpipe brackets were.
   - Faint soot only in sheltered spots under a few window heads.
   - All painted through the shared grime image.
2. **Shell crater**: one, on the front's left bay, as in the impression, beside the collapsed corner it weakened.
   0.5–0.9 m, stepping along the brick courses, with its edges rounded and darkened by a century and moss and a plant
   growing in it. Its radial cracks have widened.
3. **Cracks**: 3–5 wide stair-step cracks (3–6 cm). One runs from the crater into the collapsed corner, one up the
   left wall from the tree's roots.
4. **Missing masonry**: 3–5 quoin blocks gone, heavy wear on the rest. Missing bricks near the broken tops and the
   collapsed corner, in clusters.
5. **Colour**: weathered and slightly lighter where the faces eroded, darker and greener where damp. Still within the
   PBR range.

Done when: the walls read as a century old (worn, overgrown), not freshly damaged.

**Status (2026-12-10):** geometry (crater, cracks, holes, missing bricks, spalls, scars) and colour are in. The brick
reads a grime image painted per wall (`kit/ruin_grime.py`, through the walls' facade UVs): run-off below the broken
tops, sills and pockets, algae low on the shaded walls, damp brick under the ivy, soot above a few windows, rust below
the gutter brackets and the balcony. Lichen speckles the stone, tiles and brick (`Weathering.lichen`), and the brick,
tiles and stone are faded towards grey. Eroded mortar joints come from a mortar mask cut from the scan (`make_mortar_mask.py`).

### Step 6: Openings

1. **Window holes**: the stone surrounds and segmental heads survive. Above one or two openings the inner leaf's
   brick has dropped in a V where a timber lintel rotted. A few surround stones have fallen and lie at the foot.
2. **Rooms behind them**: real rooms from Step 3, dark under the surviving roof and lit on the open side, so the two
   halves of the house read differently from outside.
3. **Fragments**: hinge pins in most openings, a piece of frame in one or two, one rotted shutter leaf on the ground
   (grey wood, half sunk in the soil).
4. **Door**: gone. The arched opening has a soil and debris ramp, grass on it.
5. **Balcony**: the stone slab survives on its corbels, one end chipped. The railing is rusted thin, with a section
   gone and one hanging. A small plant grows on the slab.
6. **Plaque**: "24" stays, faded enamel with rusted edges. Its lantern bracket is a rust stub, and the lantern is
   gone.

Done when: no opening looks like it ever had glass recently, and the rooms behind them read.

**Status (2026-12-10):** done except the hinge pins (too small to read from the RTS camera); the plaque's enamel is
faded. One rotted shutter leans on the right wall and one lies in the grass by the back wall, and the lantern
bracket is a rusted stub beside the door (`kit/ruin_litter.py`).

### Step 7: Debris and plants inside

1. **On the top floor**: the fallen roof (tiles, rafters, battens) with soil and leaf litter from the tree, moss and
   grass on it, one small shrub where the light is best.
2. **Below**: debris that dropped through the floor holes; the corner's rubble on the ground and first floors.
3. **Plants**: ferns and moss in damp corners where the rain gets in. The rooms under the surviving roof stay mostly
   bare: dust, a little debris, damp stains.

**Status (2026-12-10):** the fallen roof's rafters and tiles, the corner's rubble, plants on the open floors, and a
heap of what fell through each floor hole, on the first floor below it that is still there. Moss cushions grow in the
damp room corners.

Done when: looking in through the roof break and the corner reads as a century of decay, and the sheltered rooms
read as sheltered.

### Step 8: Nature (tree, ivy, weeds)

1. **The tree**: dropped (P11). The crack up the left wall now starts from its damp foot.
2. **Ivy atlas**: `Tools/Art/make_ivy_cards.py`, built on `card_atlas.py` like `make_leaf_cards.py`.
   - Climbing ivy leaves of 5–10 cm with 3–5 lobes, plus the rounder, unlobed leaves and berry clusters of old,
     bushy ivy.
   - Mostly dark glossy green, some yellow, red-brown or dead.
   - Sprigs of 8–15 leaves per card, in a 2048 atlas with albedo, normal and mask.
   - For the leaves, model them in Blender or use a free scan (P6).
3. **`kit/ivy.py`**: a seeded grower, with no add-on.
   - Roots come from the damage plan: corners, the damp side.
   - Stems climb with an upward bias, 2–4 cm off the wall, and branch. They grow over the broken wall tops and into
     the collapsed corner, up onto the surviving eaves, and hang into the openings.
   - Three or four old trunks, 10–20 cm thick, are geometry. Bushy heads of old ivy (0.5–1.5 m) sit on the broken
     wall tops.
   - Sprig cards (25–40 cm) face out from the wall with jitter. About 10 % are dead or brown.
   - Coverage is about 75 % of the walls, thinner around the openings so they still read.
4. **The wall under the ivy** is darker and greener in the grime image, so gaps between leaves don't show clean brick.
5. **Weeds and wall-top plants**: grass, valerian, small shrubs and brambles from a weed atlas made with the same card
   pipeline.
6. **Unity**: `Ivy` and `Weeds` looks in `BakedBuildingLooks` through `HouseMaterialLook.LeafCards`: alpha-clipped,
   double-sided, slight transmission.
   - LOD rule: thin the ivy, don't drop it. LOD1 keeps 50 %, LOD2 keeps 25 % on bigger cards, and the ivy is culled
     only at the last LOD.
   - This is unlike `HousePlants`, which drops flowers below full detail. A large mass of ivy disappearing would pop.
   - EditMode tests for the new rule.

Done when: from 26 m the ivy and the tree read as one century of growth around the house, not stickers, and LOD
switches don't pop.

**Status (2026-12-10):** the ivy is in. Ivy (`kit/ivy.py`) grows from roots at every corner and along each
wall, steers round openings so they still read, forms bushy, draping heads on the broken tops, and covers roughly two
thirds of the walls. Its atlas is our own modelled ivy (`make_ivy_cards.py`). The ash is `build_trees.py`'s `RuinAsh`,
was tried beside and inside the house and then dropped (P11). FL found the first in-game look too colourful: the
ivy is now a dark, slightly blue green, and the ruin fades its brick, tiles, stone and rubble towards grey
(`FADED` in `build_house_1_ruin.py`, `make_materials`' weathering). Not done: ivy on the tree's trunk, the darker wall under the ivy (needs step 5's grime
on brick), the LOD thinning (ivy stays whole at every level for now), brambles and valerian.

**Rework (2026-12-11), after FL's review ("something looks off"):** the sprig cards leaned 20–55° out from the wall,
which at the RTS camera's pitch pointed them at the camera (54–80 % within 15° of edge-on), and 58 % of them faced
down, lit as if they faced the street (the foliage look shades both faces with the mesh normal, and the ivy wrote
none). The heads were flat rosettes facing down. Now:

- Ivy is a mat: mat cards (`make_ivy_cards.py`: overlapping leaves of 5–9 cm, tips hanging, no stem showing) lie
  nearly flat on the wall in two or three layers along every shoot; sprigs only at growing tips, hanging strands and
  drapes. Heads and ground ivy are domes of mat cards facing out.
- Every card carries bent normals (out from the wall and up, or out from its dome) and a `Keep` rank for the LODs
  (City scale). Only the old trunks are tubes. Colour: muted olive instead of blue green, young leaves lighter at a
  mat's edge; smoothness 0.42.
- The cards on the walls are painted into the bake (`kit.ivy_paint`), so the far LODs keep the walls covered.
- First pass: 5,225 cards, ivy 15.8k triangles (was 28.7k), trunks 5.4k (was 15.9k); but a uniform blanket, flat-lit,
  and +10.5 ms GPU at the closest zoom, +2 to +8 ms over the 16-ruin district (overdraw of the layered flat cards).
- Second pass: one mat layer (`MAT_LAYERS`), mats only on orders 0-1, `COVER_CELL` 0.36, wider opening margin, normals
  with more jitter and less up-lean, painted ivy darker (`PAINT_SHADE` 0.65): 4,528 cards; brick shows between runs.
- Third pass: darker, more saturated olive (`GREENS`, `YOUNG`), smoothness 0.3, painted ivy roughness 0.7.

**Handover (2026-12-11, uncommitted on `feature/house1-ruin`):**
- Measured (all views GPU-bound, CPU 3-4 ms): showcase within -0.6 to +1.5 ms of the original ivy; 16-ruin
  district +0.4 to +2.1 ms vs the original. Logs: `Builds/PhotoTour/house1_ruin_iter3.log`, `district_iter2.log`;
  baselines `house1_ruin_before.log`, `district_split.log`. Comparisons in `Builds/House1RuinReview/ivy_iter*.jpg`.
- Open: (1) the shaded side wall (a6) still reads as grey scales, not green; not the leaf colour (darkening didn't
  change it): suspects are card shading on the unlit side (`_DoubleSidedNormalMode` None + transmission), the
  painted layer in the bake, or grazing-angle reflection. (2) District still up to 2 ms slower than the original.
  (3) FL to decide: plants in a renderer of their own per house (shadow and cull settings), an architecture change.
  (4) Wall-foot lumps (squashed spheres read as coins), brambles' round leaves, felt-like moss: from the first review,
  not started. (5) `CollaborationNotes.md` conflicts with `main` (both added entries); not resolved.

### Step 9: Wall foot and ground

1. **Soil build-up**: 10–30 cm of soil against the walls, burying the plinth in places, with grass, brambles and
   nettles.
2. **Overgrown rubble**: mounds below the collapsed corner and the broken tops, made in `kit/rubble.py`. Each is a
   soil mound with bricks, tile shards and fallen stones, half sunk, mossy and grown over.
3. **The pad**: `CitySpawner` puts House 1 on its own cobble pad. Bury it mostly under soil and grass, with cobbles
   showing in patches and leaf litter under the tree, using ground decals and grass. Small Unity change; its numbers
   go in config.
4. No props and no war debris (P8).

Done when: the house sits in the ground like it has for a century.

**Status (2026-12-10):** soil is banked 10–30 cm against the walls (`kit.wall_foot.SoilBank`), mossy, round the
corners and flat in front of the door, with the foot weeds on it. The cobble pad is gone and the ruin stands on its
site's own ground (a grass square over the site was tried and removed, FL). The ruin has no measured footprint and
so no wall-foot decal; its bank does that job. Brambles (`bramble_cards`) and ground ivy grow on the rubble and the shaded wall foot.

### Step 10: Bake, export, Unity

1. Bake sizes: house sheet 4096, inside sheet 2048 (Step 3) and roof sheet 2048. Measure texture memory.
2. Update the Blender preview materials with the decay layers. They are the source of the baked look: a missing
   layer bakes too pale.
3. Add `Ivy` and `Weeds` to `kit.build.UNBAKED_SLOTS`. The ruin has no `Glass`, `LampGlow`, `PlantPink` or
   `PlantRed` slots, and `BlenderHouseAssets` drops remaps for slots a model doesn't have.
4. Unity:
   - `House1RuinAssets`, like `House1Assets`, using `BakedBuildingLooks.For("House1Ruin")` plus the ivy, weed and
     tree looks.
   - `WorldPrefabBuilder` assigns it as the showcase house.
   - Run `Stilargo → Build World Prefab`. This regenerates `World.prefab`: tell Ci in `CollaborationNotes.md`.
   - `House1Assets` and the intact model stay; they are no longer referenced, so they aren't in the exe.
5. Check that `BuildingWear.json` roof moss decals land only on the surviving roof, not over the break, and that the
   wall-foot decal doesn't float over missing parts.
6. EditMode tests for any new C#.

### Step 11: Review and measure

1. Run both tours (`AssetsTestHouse`, `House1Ruin`). Run `compare_closeups.py` for before vs after.
2. Give a verdict per element: roof, break, corner, wall tops, chimney, inside, floors, walls, crater, openings,
   balcony, plaque, tree, ivy, weeds, rubble, ground. List what is still wrong first.
3. Check the budget (below).
4. Check readability: the fog-of-war edge and click picking around House 1.
5. FL approves.
6. Add a "Decay" section to `house-rollout-checklist.md`, so the roll-out copies the steps. Add a
   `CollaborationNotes.md` entry.

## City scale (FL, 2026-12-11)

House 1 is the pilot: every house in town gets this treatment. The town has about 17 building types standing 10–16
times each (122 buildings), and the RTS camera (10–60 m high, 60° pitch by default) shows dozens of them at once,
mostly from afar. So every technique is priced per house × the houses in the busiest view, and the coarse Mesh LODs
carry the look; LOD0 is the exception.

- **Measure a district, not one house.** `Tools/PhotoTours/RuinDistrict.json` puts the ruin's model on the 16
  buildings nearest building 8 (`showcaseCopies`, `ShowcaseCopies`) and shoots them at 13, 26, 40 and 60 m;
  `RuinDistrictIntact.json` is the same views with the town's own houses.
- **Read the frame split.** The tour logs each shot's CPU main and render thread times and how long the main thread
  waited on the GPU (Frame Timing Stats is on in the Player settings). When the wait is most of the frame, the frame
  is GPU-bound and its time is the GPU's. Unity's own GPU time is not used: with DX12's split graphics jobs it covers
  only a sliver of the frame.
- **Plants thin with distance** (`WildPlants`): each coarser Mesh LOD keeps a smaller share of the ivy (65/40/25/15 %)
  and weed cards (60/35/20/10 %), ranked in Blender (a `Keep` colour per card): the outline first (heads, drapes,
  hanging strands, ground ivy, plants on the broken tops and rubble), floor tufts last; weeds go by whole clumps. The
  ivy trunks are dropped past the first coarser level.
- **The walls keep their ivy without cards**: the cards that lie on a wall are painted into its bake
  (`kit.ivy_paint`, the slots in `Weathering.ivied`), so the far LODs show covered walls, not bare brick.
- **Shared textures only** for plants: one ivy atlas (1024) and the weed atlases for the whole town.

## Budget (House 1)

| | Now | Limit |
|---|---|---|
| Triangles, LOD0 | 94k | ≤ 180k in all: house ~90k (half the roof's tiles, floors, inside faces, rubble), ivy ≤ 50k, weeds and plants ≤ 15k, tree ≤ 25k |
| LOD1 | | ≤ 50 % of LOD0 |
| Plants at the coarsest LOD | | ≤ 15 % of their LOD0 triangles: most of the game sees the town from afar (City scale) |
| Material slots | 6 | ≤ 10 (house, inside and roof sheets, ivy, weeds, tree bark and leaves) |
| Texture memory | 937 MB town | + ≤ 60 MB (inside sheet, shared ivy and weed atlases; the tree reuses the tree textures) |
| GPU, closest zoom | baseline | + ≤ 0.7 ms |
| Town tour frame times | 11.8–21.6 ms | unchanged |

## After House 1: rolling the look out

| Phase | What | Notes |
|---|---|---|
| R1 | **Town-wide cheap pass** (no new models): `ashenOvercast` as default; grade (saturation from +5 to about −10, warm-grey highlights and cool-olive shadows, slightly lower contrast); no chimney smoke or lamp glow; window boxes become weeds; denser street decals (cracks, puddles, moss, soil); no clutter that couldn't last a century. | Shared settings and the volume profile: log it. |
| R2 | **Decay profiles for the kit buildings**, tier by tier (P2). Plaster buildings: render mostly fallen off, brick and rubble showing. | **Open question first**: Roofless and Collapsed buildings have no floors, but town buildings are garrisoned and phase 3 plans walkable interiors. Which buildings may lose their floors? Memory: 17 types × extra tiers at about 27 MB each is too much, so bake tier variants only for the most common types (corner house: 56 plots). |
| R3 | **Ground and roads**: streets turned to meadow with tracks, cobbles in patches, kerbs buried, puddles, mud. | Absorbs roll-out Phase G. |
| R4 | **Vegetation**: mature trees in streets, squares and gardens, shrubs and brambles, overgrown gardens, ivy on garden walls. | Trees already have their own plan (aaa-graphics-plan). |
| R5 | **Remains that last a century**: rusted car shells with trees through them, fallen lamp posts, collapsed walls; on the canal, sunken boats, reeds and silt. No war debris unless decided then. | Shared prop atlases (Phase F). |
| R6 | **Atmosphere**: haze, drifting seeds and dust, darker water, birds. | |
| R7 | **Whole town**: full PhotoTour set, profiling, Graphics-menu fallbacks. | |

## Tools and free assets

Licences (P6): anything free, including non-commercial (NC), plus our own Blender work. Keep `docs/asset-credits.md`
up to date (source, author, licence) for everything that isn't CC0 or ours.

| Need | Use | Avoid |
|---|---|---|
| Modelling, bake | Blender, headless kit scripts, Cycles bake (as now) | Manual one-off edits that the scripts can't rebuild |
| Look-dev experiments | Ivy Gen and Cell Fracture extensions, Geometry Nodes (interactive only) | Using them in the build scripts (`--factory-startup`) |
| Rubble chunk library | Optional: fracture once in Blender and commit to `Tools/Art/Sources/rubble_chunks.blend`; the kit instances the chunks | Fracturing at build time |
| Textures | Poly Haven and ambientCG (CC0) first: mossy and weathered brick, rust, rotten wood, soil, decals; other free sources with a credits line | Textures whose licence or author can't be found |
| Models and scans | Poly Haven (CC0); Sketchfab and similar free models with a credits line | Stylised packs; "no derivatives" (ND) licences, since every asset gets tinted and baked |
| Leaf and weed atlases | Our own Blender-modelled leaves via `card_atlas.py`, or free scans | Single-leaf cards (too many triangles) |
| Masks and decals by hand | Krita or GIMP (free); Material Maker (free) for procedural masks | |
| Unity | HDRP Lit (alpha clip, transmission), HDRP decals, Mesh LODs | New packages without asking |

## Risks

| Risk | Mitigation |
|---|---|
| Alpha-card overdraw and DLSS shimmer on ivy, plants and the tree | Sprig cards, alpha clip, LOD thinning; check the closest zoom with DLSS on |
| Random draws shift and change other buildings | Separate `ruin_rng`; Step 2 face-count regression check |
| Real storeys and inside faces need much more modelling and UV space than a closed house | A separate inside sheet; inside detail only where the camera sees it |
| The tree hides the house from the RTS camera | It grows from the left half; check every tour pose |
| Texture memory grows with tier variants | Bake variants only for the common types |
| Longer bakes (inside faces, floors, rubble) | Measure in Step 10; keep chunks simple in the slim build |
| A ruin judged in sunshine looks wrong | Judge in `ashenOvercast` and `clearAfternoon` both |
| NC assets stop the game from being sold | `docs/asset-credits.md` lists them, so they can be found and replaced |
| A brown, monochrome result | Keep it green and alive (Do list); FL reviews in the exe |

## Touches other work

- **Phase 3 (Ci)**: the start house is a separate grey box for now. House 1's real storeys and per-storey shell
  (Step 3) are a first step towards the cutaway shells that phase 3 step 10 needs.
- **`World.prefab`**: regenerated in Step 10 to use `House1Ruin`. Tell Ci; don't merge its YAML.
- **Shared configs**: `Lighting.json` (Step 1), and in R1 `StreetDetail.json` (`chimneySmokeShare`,
  `clutterKinds`), `BuildingWear.json`, `BuildingVariation.json` and the volume profile through
  `PhotorealRenderingSetup`. Log each in `CollaborationNotes.md`.
- **Kit buildings** (row houses, street buildings): unchanged until they opt in; the Step 2 regression check
  protects them.

## Out of scope for now

- **Repairing and occupying House 1**: one day House 1 will be repaired and occupied. When that comes, a repaired
  variant is built from the same layout and damage plan: a patched roof over the fallen part, mended floors, the
  corner rebuilt, windows boarded or glazed. The ruin keeps its walls, half its roof and all its floors so that
  repair is believable.
- **Reactive damage**: looks that change with the game, such as a heavier look when a house hits the gameplay Ruin
  state (`ClaimedHouse`, `HouseRepair`), a patched look after claiming or repair, or chimney smoke as a sign that a
  house is occupied. Later, once the static look is approved. It needs code, so it needs Ci.

## Ivy rework, fix 1 (2026-12-11)

The review found the ivy an opaque, saturated, sheared lime hedge swallowing the side-wall windows. The concept shows lacy
curtains, so the coverage target is about 47 % of the side walls, not 75 % (`Overgrowth.ivy_cover` is now the most any
wall is grown over; the field is thinned evenly to it). Reflection and smoothness were tested and are not the cause; hue
was: the leaves' mean albedo is now about (0.067, 0.100, 0.040), blue 0.40 and red 0.67 of green, with darker, more varied
leaves (`boston_ivy.py` palette).
- The mass (`kit/ivy_mass.py`) is a thin dark shell with noise holes (`HOLE_*`); the leaf clumps are gone.
- Leaf cards stand 8-20 cm off it (`kit.ivy.STANDOFF`): the canopy (`kit/ivy_canopy.py`), the rim fringe, festoon strands
  off lower rims (never into a clear opening), and mats on the eave climbs.
- Draping heads are back on broken wall tops (`kit/ivy_canopy.py`): a crown of mats, one across the top, hanging strands.
- The dark cavity colour is `kit.ivy_atlas.CAVITY_ALBEDO`, in one place only.
- Still to do: old trunks, the wall foot (bramble, ground ivy, soil apron), roof ivy.
