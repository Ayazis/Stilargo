# Post-apocalyptic look: plan (House 1 first)

Goal: Stilargo looks like the GDD's post-apocalyptic city, not a sunny Mediterranean town. House 1, the showcase house
(`Tools/Art/build_house_1.py`, placed by `ShowcaseHouse`), goes first and becomes the standard. The rest of the town
follows the same way the asset roll-out did ([asset-rollout-plan.md](asset-rollout-plan.md)).

The damage is **static**: built into the model and its bake, the same in every match and every gameplay state.
Damage that reacts to the game is out of scope for now (see the end of this plan).

References:

| | |
|---|---|
| Target | `ConceptArt/PostApocalyptic/House_1_ruined.png` (the artist's impression of House 1, years after the fall) |
| Now | `ConceptArt/PostApocalyptic/House_1_before.webp` (House 1 in the exe, 2026-12-09) |
| Quality bar | `ConceptArt/QualityReference/coh3-ruined-house-sherman.webp`: roof holes with rafters, rubble, damaged render at RTS distance. Use it to judge quality only. Copy nothing from it. |

This plan only adds to the existing pipeline: the Blender kit (`Tools/Art/kit`), the two-fidelity build and bake,
`BakedBuildingLooks`, PhotoTours and FL's review in the exe. It does not replace any of it. The rules in
[house-rollout-checklist.md](house-rollout-checklist.md) still apply. This plan adds a damage layer on top of them.

## What changes on House 1

| Element | Now | Target (impression) |
|---|---|---|
| Roof tiles | Clean orange, a few slipped tiles | Darker and browner, moss and lichen, grass in the channels, missing and broken tiles |
| Roof structure | Intact | One or two holes showing rafters and battens. Some timbers are broken or hanging. It is dark inside. |
| Chimney | Intact, with a pot and smoke | Top broken off in steps, no pot, loose bricks below, no smoke |
| Gutters, downpipes | Intact | One run sagging or fallen, a pipe section missing, a rain streak where the water now runs |
| Brick | Warm, clean, hairline cracks | Sooty and streaked, wide stair-step cracks, one shell crater, bullet pockmarks, missing bricks |
| Quoins | Chipped | Some blocks gone, heavier chips, moss |
| Windows | Glass, curtains, a dark room behind | Glass gone (a few shards), torn rags, one burned, one boarded, deeper dark rooms |
| Shutters | Open/closed, painted | Hanging off one hinge, missing, louvres broken out, paint faded to bare wood |
| Balcony | Flower planter, clean railing | Rusted railing with one section bent, dead or weedy planter |
| Door | Intact panelled door | Planks broken out, ajar, dark behind |
| Lantern, plaque | Lantern glows; "24" | Rusty lantern with broken glass and no glow; "24" stays, dirty |
| Ivy | None | One heavy mass up the right side and the front-right corner, over the eaves, hanging down |
| Wall foot | Soil lumps, moss cushions | Rubble piles below what fell (bricks, tiles, quoins), tall weeds, debris |
| Around it | Clean cobbles, intact town | Cracked paving with grass, puddles, mud, military debris (barrel, ammo crate, helmet, shell casings, anti-tank obstacles) |
| Light | Sunny, golden, hard shadows | Hazy overcast, soft shadows, muted but not monochrome, smoke in the distance |

## Look statement (to confirm, P1)

> Stilargo, about 15 years after the fall. The town was fought over once: shell and bullet scars, burned-out windows,
> military debris. Then it was left to nature: ivy, weeds, saplings, moss, rust. Now survivors pick through it
> (boarded windows, barricades) and mutants roam it.

Every damage choice follows from this statement. Fifteen years is long enough for ivy to reach the eaves, saplings to
grow from gutters and iron to rust through. It is not long enough for roofs to have fully collapsed everywhere.

## Decisions needed before Step 2

| # | Question | Proposal |
|---|---|---|
| P1 | Story and time since the fall | As in the look statement: war, then about 15 years of abandonment. |
| P2 | Is every building damaged the same? | No: four tiers. **Weathered**: abandoned, intact roof, broken glass, grime, weeds. **Damaged**: roof holes, shell hits, ivy (this is House 1). **Burnt-out**: no roof, charred, soot. **Collapsed**: partial walls and rubble mounds. Mixed per district, e.g. 40 / 35 / 15 / 10 %. |
| P3 | Change `House1` in place or add a new model? | Change it in place: same prefab GUID, so `World.prefab` isn't regenerated. The intact house can still be built with `Ruin.NONE` and is kept in git history. |
| P4 | Lighting | Add an `ashenOvercast` preset now, as a config-only change, and use it in the House 1 tours. Making it the game's default and changing the colour grade comes in R1, after FL has seen it. |
| P5 | Rubble outside the footprint | For now it is visual only: no collider, and it stays within `wallFootReachMetres` (0.7 m) except for the pile under the shell crater. Rubble as cover (`Cover`) is a later gameplay decision. |
| P6 | "Any free assets": which licences? | CC0 first (Poly Haven, ambientCG, own Blender work). CC-BY is allowed if it gets an entry in a new `docs/asset-credits.md`. No NC, ND, editorial, "engine-only" or ripped assets. |
| P7 | Military debris | Generic designs: no real insignia, unit markings, brands or number plates. |
| P8 | How much ivy on House 1 | About 40 % of the right facade and the front-right corner, reaching the eaves. 10–15 % on the front. The back stays mostly clean, because the camera rarely sees it. |

## Do

- **Tell a damage story per building, cause → effect.** A shell hit leaves a crater, radial cracks, missing bricks
  and a rubble pile directly below. A fire leaves soot fanning up from the window head, a charred frame, no curtain
  and charred rafter ends if the roof burned. A roof hole lets water in: moss and damp below its edge, a rain streak
  down the wall under it, saplings at its rim. A missing gutter leaves a black-green streak and algae where the water
  now runs. A damage plan decides these causes once, and every builder reads it (Step 2).
- **Concentrate damage.** One or two heavy areas per facade, with calmer wall between them. The eye needs rest to
  read the story.
- **Big damage as geometry, small damage baked.** This is House 1's rule: anything about 5 cm and up that catches
  light (roof holes, rafters, the crater, missing quoins, hanging shutters, rubble) is geometry. Pockmarks, chips,
  soot and lichen go in the bake.
- **Let nature grow where it would.** Ivy grows from roots at corners, downpipes and the damp side. Moss grows on
  shaded faces and under drips. Weeds grow in cracks, gutters, ledges, the wall foot and rubble. Saplings grow at
  roof holes and gutters.
- **Keep some memory of life.** Keep the "24" plaque, a shutter that still shows its green, a torn curtain. The
  contrast with what used to be there makes the house look abandoned and sad, not just dirty. The impression does this.
- **Keep colour accents.** Green ivy, faded green shutters, orange rust, terracotta, a little purple from flowers.
  The impression is quite colourful.
- **Stay physically plausible.** 1 unit = 1 m. PBR albedo: soot and char no darker than about 0.03–0.04 linear,
  nothing pure black or white. Overcast light in physical lux.
- **Everything is seeded.** Damage draws come from their own random stream (`ruin_rng`), so the detailed and slim
  builds stay in step and other buildings rebuild face for face.
- **Make damage opt-in in the kit.** `Ruin.NONE` is the default. A building opts in with its own profile. Use new
  modules and types, not `if ruined:` branches spread through existing builders.
- **Judge in the exe**, at the closest zoom, at 26 m and at the impression's angle, under both the target light and
  `clearAfternoon`. Element by element: "holds up" or "still reads as toy-like". FL approves.
- **Measure before and after**: triangles, material slots, texture memory, GPU ms.
- **Keep gameplay readable.** Owner rings, selection, health bars, garrison markers, the fog-of-war edge and the
  entrance must still read against the darker, busier house.
- Record new CC0 sources in `fetch_cc0_textures.py` / `fetch_cc0_models.py`. Log shared-file changes in
  `CollaborationNotes.md`.

## Don't

- **Don't apply a brown filter.** Darkening and desaturating everything is not post-apocalyptic. It is just dull.
- **Don't spread damage evenly.** The same broken window everywhere, bullet holes evenly spread over the wall, or a
  uniform crack texture reads as a pattern, not as history.
- **Don't cut a hole without anything behind it.** A roof hole needs rafters, an attic floor and dark inner walls.
  Otherwise the house looks paper-thin, or you can see through it.
- **Don't fake big damage with a normal map.** A roof whose tiles were only baked on already read as a flat picture.
  A shell crater baked into a normal map would read the same way.
- **Don't use transparent (alpha-blended) materials for leaves, rags or glass shards.** Use alpha clip or modelled
  cut-outs. Blended materials break depth (the fog pass, TAA/DLSS, SSR) and sort badly.
- **Don't depend on Blender add-ons or extensions in the build scripts.** They run with `--factory-startup`, so
  add-ons don't load. Ivy Gen and Cell Fracture are fine for look-development, but the pipeline must be kit Python
  or a committed source file in `Tools/Art/Sources`.
- **Don't mix in stylised or low-poly packs** (Kenney, Quaternius, Synty, etc.) next to the photoreal scans.
- **Don't break other buildings.** Every kit building must still rebuild face for face until it opts in.
- **Don't leave life signs on a dead house.** No chimney smoke, no lamp glow, no fresh flowers, no clean glass.
- **Don't overdo foliage density.** Too many alpha cards cost overdraw and shimmer under DLSS. Use sprig cards
  (many leaves per card), not one leaf per card.
- **Don't double the shadows.** Ivy and weeds stay real-time geometry, so don't also bake their occlusion into the
  house sheet. Only paint the dirtier, greener wall under the ivy.
- **Don't hand-edit prefabs, scenes or volume profiles.** Rebuild through the menus (`Stilargo → Rebuild House 1`,
  `Apply Photoreal Rendering Settings`).
- **Don't add Unity packages without asking.** None should be needed.
- **Don't copy reference games.** CoH3 and The Last of Us are quality and mood references only: no assets, layouts
  or recognisable designs from them.

## House 1: steps

Each step ends with: the Blender build, the bake, `Stilargo → Rebuild House 1`, EditMode tests, a Windows build, the
House 1 tours and FL's verdict in the exe. Work on one feature branch, `feature/house1-ruin`.

### Step 0: Prepare

1. Run `git fetch`. Check that nobody else is changing `build_house_1.py`, the kit, `House1` assets or
   `WorldPrefabBuilder`. Ci's phase 3 work (the start house) touches `WorldPrefabBuilder` and `MainSceneCreator`.
2. Add a pose to `Tools/PhotoTours/AssetsTestHouse.json` that matches the impression's framing (high front-right
   three-quarter view, about 14 m up, pitch about 40°). Run the tour. Note the baseline: 94,474 triangles (slim),
   6 material slots, texture memory, and GPU ms at the closest zoom and the 26 m view.
3. Add a new tour, `Tools/PhotoTours/House1Ruin.json`: the same poses with `lightingPresetName: "ashenOvercast"`
   (Step 1).

### Step 1: Target light (config only)

1. Add to `Lighting.json` a preset `ashenOvercast`, starting from the existing `overcast` and `mistyMorning`:
   sun pitch ~35°, 5000 K, ~25,000 lux, shadow softness ~8; fill ~4,000 lux at 6500 K; exposure +0.5 EV; fog mean
   free path ~300 m with volumetric fog on; clouds on.
2. Don't change the game's `presetName` or the volume profile's grade yet (P4, R1).

Done when: the exe shows today's House 1 in the new light through the new tour, and FL accepts it as the light to
judge in.

### Step 2: Kit scaffolding (no visual change)

1. `kit/ruin.py`: a `Ruin` profile made of small frozen dataclasses, defaulting to `Ruin.NONE`. Sketch:

   ```python
   HOUSE_1_RUIN = Ruin(
       roof=RoofDamage(holes=2, hole_metres=(1.2, 2.6), missing_tiles=0.05, slipped_tiles=0.06,
                       chimney_courses_lost=(3, 6), fallen_gutter_runs=1, roof_weeds=14, saplings=1),
       walls=WallDamage(shell_hits=1, pock_clusters=4, wide_cracks=4, quoins_lost=3, missing_bricks_per_m2=0.3),
       openings=OpeningDamage(glass_left=0.12, burned=2, boarded=1, shutters=SHUTTER_RUIN_STATES, rags=True,
                              door="broken"),
       ivy=IvyGrowth(roots=((RIGHT, 0.95), (FRONT, 0.9)), cover=0.4, dead_share=0.1),
       foot=Rubble(piles=3, weeds_per_metre=4),
   )
   LAYOUT = HouseLayout(width=6.8, depth=7.2, eaves=..., ruin=HOUSE_1_RUIN)
   ```

2. `kit/state.py`: add a `ruin_rng` stream with its own seed to `SEEDS`, so the other streams don't shift.
3. `kit/damage_plan.py`: decides the causes once per building: which roof areas are holed, which windows burned,
   where the shell hit, where the ivy roots and the rubble piles are. The roof, wall, opening, grime, ivy and rubble
   builders all read from it, so the story stays consistent.
4. Refactor (larger, tell the user before starting): move `kit.plaster`'s `FacadePainter` into a shared
   `kit/grime.py`, so brick walls can read a painted grime image too. Today `FACADE_GRIME_SLOTS` is `("Plaster",)`
   only. Plaster keeps its current output.
5. Regression check: House 1 rebuilds to 410,303 detailed and 94,474 slim faces. Every row house and street building
   rebuilds to its committed face counts.

Done when: nothing looks different, and all face counts match.

### Step 3: Roof

1. **Aged tiles**: an aged `TILE_PALETTE` (browner, darker, greyer; sun-bleached on the south faces) and stronger
   cavity dirt. Add lichen as pale grey-yellow spots of 2–6 cm, denser on shaded faces. Add moss in the channel tiles
   and at the eaves (`moss_cover`). Tiles stay above about 0.08 linear albedo.
2. **Missing and slipped tiles**: slipped tiles go from 1.5 % to about 6 %, and drop further. About 5 % of tiles are
   missing, in clusters around the holes and along the ridge and hips, not evenly spread. Tiles at a hole's edge are
   cut short, tilted or cracked. One to three runs of ridge or hip tiles are gone.
3. **Holes**: one or two irregular outlines (noise-wobbled, like `place_spalls`), 1.2–2.6 m across, together at most
   about 12 % of the roof. At least one hole is visible from the reference angle.
   - Inside each hole: the deck is cut away. Rafters about 10×14 cm at 50 cm centres. Battens about 2.5×6 cm at the
     tile exposure (0.36 m). Some battens are broken with splintered ends (detailed build only), one or two hang into
     the hole. Rafter ends are charred where the cause is fire.
   - Under each hole: an attic floor (boards on joists) at eaves height, with fallen tiles, battens and rubble on it.
     The inner faces of the walls up to the roof and the underside of the deck are in a dark, rough material. **Both
     builds need these parts**, because the slim build has no core. The baked AO makes the cavity dark without using
     black.
4. **Water**: damp and moss on the tiles below each hole. A rain streak in the grime image on the wall under the
   nearest eave.
5. **Roof plants**: grass tufts in the channels and gutters (10–30 cm). One sapling, 0.8–2 m tall (a birch or
   buddleia shape built with `build_trees.py`), at the chimney base or a hole's rim. These are alpha-clipped cards in
   a `Weeds` slot.
6. **Chimney**: 3–6 courses lost in a stepped, broken top, no pot. Leave it out of `chimney_tops`, so it gets no
   smoke. A few loose bricks on the roof below it, and a soot ring at the top.
7. **Gutters and downpipes**: one gutter run sags (one end 20–40 cm lower) or has fallen and lies at the foot. One
   downpipe loses its lower section. Brackets are bent. A black-green streak in the grime image where the water now
   runs down the wall.

Done when: from 26 m and from the impression's angle, the roof reads as holed and abandoned.

### Step 4: Walls

1. **Grime image on brick** (after the Step 2 refactor):
   - Soot plumes above 1–2 burned windows: starting at the window head, fanning out to about 1.5× its width,
     0.8–2 m tall.
   - Rain runs below the failed gutter and the roof holes.
   - Efflorescence (white salt) patches.
   - Damp at the foot reaching 0.6–0.9 m (today 0.35).
   - Rust streaks below iron: the balcony, the lantern bracket, shutter hinges.
   - Green algae under drips and under the ivy.
2. **Shell crater**: one, on the front, like the impression's between the ground and first floor of the left bay.
   - An outline of 0.5–0.9 m that steps along the brick courses (the same idea as `build_crack`), one or two bricks
     deep.
   - Broken brick ends a little lighter than the weathered face, greyed by the years.
   - 3–6 radial cracks up to 1.5 m long, a scorch ring in the grime image, and loose bricks missing around it.
   - Its bricks lie in the rubble below it (Step 7).
3. **Bullet pockmarks**: 3–5 clusters of 10–40 marks (3–10 cm across, 1–3 cm deep) around the windows and door on
   the front and right. Detailed build only, baked into colour, normal and AO.
4. **Cracks**: 3–5 stair-step cracks, wider than today (2–5 cm). At least one runs from the crater to a window
   corner. Add one long settlement crack down the right side from the eaves.
5. **Missing masonry**: 2–4 quoin blocks gone (the fallen ones go to the rubble) and heavier chips on the rest.
   Missing bricks near the eaves and corners, about 0.2–0.5 per m², in clusters.
6. **Brick colour**: 10–15 % darker and a little less saturated overall, still within PBR range.

Done when: each wall tells a readable story (a fire at one window, a shell hit, water from the broken gutter), not
uniform noise.

### Step 5: Windows, shutters, door, balcony

1. **Window fates**: extend `WindowFates` / `assign_window_looks`:
   - `shattered`: glass gone, 0–2 triangular shards per pane at the corners. This is the majority.
   - `burned`: charred frame, no curtain, soot above. One or two windows.
   - `boarded`: 2–4 rough planks with gaps. One, on the ground floor.
   - `gutted`: casement and frame broken out.
   - Keep the one bricked-up window.
2. **Shutters**: new states.
   - `hanging`: one hinge gone, so the leaf is rotated 15–40° about the hinge that is left and dropped.
   - `missing`: only the hinge pins are left.
   - `broken`: 30–60 % of the louvres gone, a stile split.

   Shift the paint weights towards faded, bleached and bare. Closed shutters with gaps show the dark room behind.
3. **Rags instead of curtains**: shorter, with a torn, jagged bottom edge modelled as geometry (no alpha). Dirty and
   desaturated. One to three hang out over the sill. Burned windows get none.
4. **Dark rooms**: without glass the shallow room box shows, so make it 0.6–1.0 m deep for ruined windows. Add a dark
   floor edge and the end of a fallen beam. It stays a fake box: walkable interiors are phase 3's job.
5. **Door**: one leaf ajar or hanging with 2–4 planks broken out and darkness behind. Rubble on the threshold, a rusty
   knocker.
6. **Balcony**: a rust material with variation per bar, one railing section bent outward, a slab corner broken off.
   The planter holds dead brown stems or self-seeded weeds, no flowers.
7. **Lantern and plaque**: the lantern is rusty with broken glass and no `LampGlow` slot. "24" stays, dirty.

Done when: no window looks lived in, and at least three different window states can be told apart at 26 m.

### Step 6: Ivy and weeds

1. **Ivy atlas**: `Tools/Art/make_ivy_cards.py`, built on `card_atlas.py` like `make_leaf_cards.py`.
   - Ivy leaves 5–10 cm with 3–5 lobes, mostly dark glossy green, some yellow, red-brown or dead.
   - Leaves laid along sprigs, so each card carries 8–15 leaves.
   - A 2048 atlas with albedo, normal and mask.
   - For the leaf, either model it in Blender (no licence risk) or use a CC0 scan if Poly Haven or ambientCG has one.
2. **`kit/ivy.py`**: a seeded grower, with no add-on.
   - Roots come from the damage plan: the front-right corner, a downpipe, the damp side.
   - Stems climb with an upward bias, 2–4 cm off the wall. They branch, prefer brick over openings, wrap over sills
     and the cornice, spill over the eaves onto the roof edge and hang down 0.5–1.5 m in curtains.
   - Two or three old trunks, 3–6 cm thick, are geometry.
   - Sprig cards (25–40 cm) face out from the wall with jitter. They are denser low down and on the shaded side.
     About 10 % are dead or brown.
3. **The wall under the ivy** is darker and greener in the grime image, so gaps between leaves don't show clean
   brick.
4. **Roof ivy is its own part**, so a phase 3 style cutaway can hide it together with the roof.
5. **Weeds**: clumps 20–60 cm tall (grass, plus broad leaves like dock or nettle) along the plinth and in the rubble.
   Use a weed atlas from the same card pipeline. Add a few purple flowers, like the impression's.
6. **Unity**: `Ivy` and `Weeds` looks in `BakedBuildingLooks` through `HouseMaterialLook.LeafCards`: alpha-clipped,
   double-sided, slight transmission.
   - LOD rule: thin the ivy, don't drop it. LOD1 keeps 50 %, LOD2 keeps 25 % on bigger cards, and the ivy is culled
     only at the last LOD.
   - This is unlike `HousePlants`, which drops flowers below full detail. A large mass of ivy disappearing would pop.
   - EditMode tests for the new rule.

Done when: from 26 m the ivy reads as one living mass grown from its roots, not stickers, and LOD switches don't pop.

### Step 7: Wall foot and rubble

1. **`kit/rubble.py`**: piles under the crater, under the eaves next to the roof holes, and at the corner where the
   quoins fell. Each pile is a soil and mortar mound with single bricks (bevelled, some halves), tile shards (cut
   from `tile_profile`), the fallen quoin blocks and maybe a broken shutter or gutter. Piles are 0.3–0.6 m high and
   1–2.5 m long (P5).
2. **Denser debris band**: small glass bits that catch the light, dead leaves, weed tufts.

Done when: everything that fell off the house lies below where it fell from.

### Step 8: Bake, export, Unity

1. Bake sizes: the house sheet stays at 4096. Try the roof sheet at 4096 if the rafters and hole edges blur at the
   closest zoom; measure it first (about +48 MB).
2. Update the Blender preview materials to include the damage layers. They are the source of the baked look: a
   missing layer bakes too pale.
3. Add `Ivy` and `Weeds` to `kit.build.UNBAKED_SLOTS`. Glass stays its own slot for the shards. House 1 no longer
   has `LampGlow`, and `BlenderHouseAssets` drops remaps for missing slots.
4. In Unity, run `Stilargo → Rebuild House 1`. Check that the prefab GUID is unchanged, so `World.prefab` needs no
   regeneration.
5. Check that `BuildingWear.json` roof moss decals don't land over a hole, where they would float. If they do,
   exclude holes or turn them off for House 1.
6. The wall-foot decal on the measured footprint stays.

### Step 9: Around House 1 (showcase site only)

1. **Ground**: cracked, broken paving with grass in the cracks; puddle, mud and moss decals (`StreetDecals`
   kinds); a scorch mark under the crater.
2. **Props**: 4–6 from the impression: a rusted barrel, an ammo crate, a helmet, shell casings, a steel anti-tank
   obstacle, sandbags. Later a burnt-out car. Use CC0 scans where they fit. Otherwise build them with the kit and bake
   them into a shared prop atlas (roll-out Phase F).
3. A tilted, rusted street lamp.
4. Wire it as a new `IPlotDressing` for the showcase site, with its numbers in config. This is new code: decide
   whether it is done here or in R5.

Done when: the exe at the impression's angle reads like the impression.

### Step 10: Review and measure

1. Run both tours (`AssetsTestHouse`, `House1Ruin`). Run `compare_closeups.py` for before vs after and vs the
   impression.
2. Give a verdict per element: roof, chimney, gutters, walls, crater, windows, shutters, rags, door, balcony, ivy,
   weeds, rubble, ground. List what is still wrong first.
3. Check the budget (below).
4. Check readability: owner ring, selection, health bar, garrison slot markers, fog edge, the entrance, click
   picking.
5. FL approves.
6. Add a "Damage" section to `house-rollout-checklist.md`, so the roll-out copies the steps. Add a
   `CollaborationNotes.md` entry.

## Budget (House 1)

| | Now | Limit |
|---|---|---|
| Triangles, LOD0 | 94k | ≤ 140k (house ~100k with rafters and rubble, ivy ≤ 30k, weeds ≤ 10k) |
| LOD1 | | ≤ 50 % of LOD0 |
| Material slots | 6 | ≤ 9 (adds Ivy, Weeds) |
| Texture memory | 937 MB town | + ≤ 40 MB (shared ivy and weed atlases; roof sheet at 4096 only if needed) |
| GPU, closest zoom | baseline | + ≤ 0.5 ms |
| Town tour frame times | 11.8–21.6 ms | unchanged |

## After House 1: rolling the look out

| Phase | What | Notes |
|---|---|---|
| R1 | **Town-wide cheap pass** (no new models): `ashenOvercast` as default; grade (saturation from +5 to about −10, warm-grey highlights and cool-olive shadows, slightly lower contrast); no chimney smoke or lamp glow on damaged buildings; window-box plants become dead or weeds; denser street decals (cracks, puddles, moss, rubble); post-apocalyptic `clutterKinds`. | Shared settings and the volume profile: log it. |
| R2 | **Damage profiles for the kit buildings**, tier by tier (P2). Plaster buildings: bigger fallen patches (`PlasterDamage`), soot, ivy. | Memory: 17 types × extra tiers at about 27 MB each is too much. Bake tier variants only for the most common types (corner house: 56 plots). The Weathered tier gets per-copy tints and decals. |
| R3 | **Ground and roads**: cracked surfaces, potholes, broken setts, grass in cracks, mud, overgrown kerbs. | Absorbs roll-out Phase G. |
| R4 | **Vegetation**: overgrown meadows reaching into the streets, bushes and saplings in gardens and squares, dead and unpruned trees, ivy on garden walls. | Trees already have their own plan (aaa-graphics-plan). |
| R5 | **Props**: burnt cars (built in Blender, no brands), barricades, sandbags, anti-tank obstacles, barbed wire, fallen lamps, debris piles; on the canal, sunken boats, algae and debris. | Shared prop atlases (Phase F). |
| R6 | **Atmosphere**: smoke columns on the horizon (darker, taller versions of `ChimneySmoke` with the atmosphere textures), drifting dust and ash, darker water. | |
| R7 | **Whole town**: full PhotoTour set, profiling, Graphics-menu fallbacks. | |

## Tools and free assets

| Need | Use | Avoid |
|---|---|---|
| Modelling, bake | Blender, headless kit scripts, Cycles bake (as now) | Manual one-off edits that the scripts can't rebuild |
| Look-dev experiments | Ivy Gen and Cell Fracture extensions, Geometry Nodes (interactive only) | Using them in the build scripts (`--factory-startup`) |
| Rubble chunk library | Optional: fracture once in Blender and commit to `Tools/Art/Sources/rubble_chunks.blend`; the kit instances the chunks | Fracturing at build time |
| Textures | Poly Haven, ambientCG (CC0): rust, charred and rotten wood, cracked asphalt, broken concrete, mossy brick, decals (leaks, cracks, stains); via `fetch_cc0_textures.py` | Stock textures with unclear licences |
| Models | Poly Haven CC0 scans (barrels, crates, rocks, plants) via `fetch_cc0_models.py` | Stylised packs; NC or "engine-only" licences |
| Leaf and weed atlases | Own Blender-modelled leaves via `card_atlas.py`, or CC0 scans | Single-leaf cards (too many triangles) |
| Masks and decals by hand | Krita or GIMP (free); Material Maker (free) for procedural masks | |
| Unity | HDRP Lit (alpha clip, transmission), HDRP decals, Mesh LODs, existing particles | New packages without asking |

## Risks

| Risk | Mitigation |
|---|---|
| Alpha-card overdraw and DLSS shimmer on ivy and weeds | Sprig cards, alpha clip, LOD thinning; check the closest zoom with DLSS on |
| Random draws shift and change other buildings | Separate `ruin_rng`; Step 2 face-count regression check |
| Texture memory grows with tier variants | Bake variants only for the common types; tints and decals for the light tier |
| Longer bakes (rafters, rubble, more detail) | Measure in Step 8; keep chunks simple in the slim build |
| A ruin judged in sunshine looks like a dirty holiday house | Judge in `ashenOvercast` and `clearAfternoon` both |
| Phase 3 cutaway: roof holes and roof ivy must hide with the roof | Roof damage and roof ivy are separate parts |
| A brown, monochrome result | Colour accents in the Do list; FL reviews in the exe |

## Touches other work

- **Phase 3 (Ci)**: the start house is a separate grey box for now. Later (phase 3 step 10) the kit needs cutaway
  shells, so keep roof damage, roof ivy and the attic parts separate from the walls.
- **Shared configs**: `Lighting.json` (Step 1), and in R1 `StreetDetail.json` (`chimneySmokeShare`,
  `clutterKinds`), `BuildingWear.json`, `BuildingVariation.json` and the volume profile through
  `PhotorealRenderingSetup`. Log each in `CollaborationNotes.md`.
- **Kit buildings** (row houses, street buildings): unchanged until they opt in; the Step 2 regression check
  protects them.

## Out of scope for now

- **Reactive damage**: looks that change with the game, such as a heavier look when a house hits the gameplay Ruin
  state (`ClaimedHouse`, `HouseRepair`), a patched look after claiming or repair, or chimney smoke as a sign that a
  house is occupied. Later, once the static look is approved. It needs code, so it needs Ci.
