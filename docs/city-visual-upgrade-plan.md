# City visual upgrade plan

Planned 2026-12-23, revised the same day after FL's answers. Status: **approved by FL on 2026-12-23**; steps 0 to 3a are
being built on `feature/lighting-panel`. The light trial of step 0 was replaced by the in-game Lighting page.

FL's verdict on the game that day: the first house is quite alright, the house blocks are okay-ish, everything else is
weak. This plan covers "everything else" and the house blocks. The start house isn't replanned.

Written from code, configs and images only: no build, Blender run or photo tour. "Est." marks an estimate.

**Decided by FL, 2026-12-23:**

- **Every building is ruined.** Houses stay standing and usable, so garrison, claim and territory rules don't change.
- **The ground may use HDRP's built-in `LayeredLit` shader**, created through `HdrpMaterials`. This is an exception to
  `CLAUDE.md`, for the ground only.
- **Some typical Dutch canal houses** join the existing houses.
- **Unexplored stays black.** No step changes how the fog of war hides unexplored areas, the sky or anything past the
  map edge.
- **The two new concept images are only an impression of the mood**, not targets: `Canal_church_square_100_years.webp`
  and `Street_corner_100_years.webp` in `ConceptArt/PostApocalyptic/`. Nothing has to match them.

**Decided earlier and still valid:**

- The whole town gets the 100-years look (`post-apocalyptic-look-plan.md`, City scale).
- Lived-in props leave the abandoned streets and return at claimed buildings and farms (`asset-list.md`, section 7).
- Quality first: 60 fps at 4K stays the goal, but assets aren't cut to reach it. Measure, report, optimize later
  (`start-house-visual-plan.md`). The numbers in section 4 are estimates, not limits.
- Company of Heroes 3 sets the quality bar, not the content or style.

## 1. Why the town looks weak

Today's look: `docs/screenshots/2026-12-23-town-before/`.

**Three causes affect the whole screen:**

1. **Two different worlds.** The start house is a century-old ruin. The town around it is still an intact, lived-in
   Mediterranean town: awnings, flower boxes, wheat, washing lines, smoking chimneys.
2. **The light flattens the town.** Overcast light should come from above. In `ashenOvercast` the 9,000 lux fill light
   shines *upward* from the side opposite the sun, without shadows. Direct light, calculated from `Lighting.json` and
   `MatchLighting.cs` (sky light not included): shaded walls about 8,700 lux, ground about 8,200, sunlit walls about
   5,700. Shaded walls get more than sunlit ones, so shapes lose their form. The sky above it is saturated blue with
   white clouds, not overcast. The fill came in with the start house work and may be what keeps those rooms readable.
3. **The colour grade is still for golden hour:** warm highlights, blue shadows, +5 saturation
   (`PhotorealRenderingSetup.cs:52-60`).

**Per category, worst first:**

| Category | Today | Why it reads weak | Evidence | Gap |
|---|---|---|---|---|
| Streets and ground | Flat slabs with one 1K cobble scan repeating every 3 m; the quays use the same scan at 2 m | No wear, kerbs, tracks or blending; grass is a slab with a hard edge | `CityLookAssets.cs:19-45`, `CitySpawner.cs`, `GroundCover.cs` | Very large |
| Squares, yards, park kerbs | Paved with a **wall plaster** scan, 1K | Wrong material | `CityLookAssets.cs:18,60`, `MarketDressing.cs:37`, `PlazaDressing.cs:39`, `ParkDressing.cs` | Very large |
| Stone blocks around squares and along the water | **Placeholder cover:** the same 1.2 x 0.5 x 0.35 m cube at every cover point, about 1,556 in the open (est.) | Reads as toy bricks and battlements | `CoverPointView.cs` | Very large |
| Light, sky, grade | See causes 2 and 3 | Flat, wrong mood | `Lighting.json`, `MatchLighting.cs` | Large, cheap to fix |
| Church | Older model without baked maps, on the canal between two squares | Flat walls, stray dark blocks | `build_church.py` | Large |
| Canal and quays | Straight, repeated 8 m pieces with posts, chains and a pale kerb line | One ruler line; no silt, algae or collapse | `build_quay.py`, `CanalBuilder.cs` | Large |
| Countryside | Wheat, vegetable rows and sheep | Farmed and tidy; big yellow areas | `FieldDressing.cs`, `MeadowDressing.cs` | Large |
| School, workshop, farmhouse, market hall | Older `canal_kit.py` models without baked maps | Roof tiles are flat colours without a scan | `CanalTownModelAssets.cs` | Large |
| Trees | Leaf cards; only the plane tree has the new separate leaves | Lime crowns are the brightest thing on screen and hide the fronts; no saplings or dead trees | `build_trees.py`, `CanalTownModelAssets.cs:217` | Medium-large |
| Props | Mostly older scripts; cloth, reeds and flowers are plain colours | Toy shapes; wood and cloth that can't last a century | `StreetDetail.json` | Medium-large |
| Street decals | Code-made puddles, stains, moss | Blurry; real leak and moss scans already sit in `Tools/Art/Sources` | `make_atmosphere_textures.py` | Medium |
| Row houses, corner house, street buildings | Shared kit with baked sheets | Good base, wrong century: glass, curtains, clean roofs | `build_row_houses.py`, `build_street_buildings.py` | Medium |

**No work on the horizon or past the map edge.** The fog of war keeps the sky and everything beyond the map black in
normal play. They show only when the fog of war is lifted, as in the two game shots: by the menu setting "Fog of war:
off" or by a photo tour.

## 2. Target look

> A grey, hazy day over a town left alone for a century: pale sky on wet broken roofs, dark window holes, soil and
> grass creeping in from the edges, green against faded brick and render.

| What | Judge by |
|---|---|
| Light, haze, colour | `ConceptArt/PostApocalyptic/House_1_ruined_100_years.webp` |
| Streets, squares, light-dark structure | `ConceptArt/QualityReference/coh3-church-square-hud.webp`, `coh3-town-overhead.webp` |
| Damage and rubble | `ConceptArt/QualityReference/coh3-ruined-house-sherman.webp` |
| Building shapes | `ConceptArt/CanalTown/stilargo-church-square.png`, `market-and-chapel.png` |
| Dutch houses | Freely licensed photos, to be collected (step 7) |

**What AAA can mean here.** With CC0 scans and scripted Blender we can get close on light, ground, materials, damage
and mood from about 12 m up. We can't fully reach:

- **Carved stone** (church portal, statues, Dutch scrolls and ornaments): these become simple shapes without a scan or
  an artist.
- **Vehicles:** only scans will do, and no CC0 car wreck has been found yet.
- **Old, twisted trees:** ours will look more regular.
- **One-of-a-kind damage per house:** copies of a model share their ruin pattern.
- **Very close views:** the camera goes down to 2 m, and baked house sheets look soft from there.

## 3. Steps

Each step is one run: scout, build, exe, tour, show FL. FL approves before the next one starts. Levels: L1 is shape,
value and light; L2 is materials; L3 is detail. No L2 work while L1 fails.

**Pilot area first.** Light and ground cover the whole map. The rest is first finished in one area, east 118-198 and
north 84-160: church square, main square, both quays and a Dutch row. Ground, quay, cover and ruined walls only look
right together, so FL judges that area as a whole before the rest of the town follows.

**Fog check, for every step from 1 on.** Unexplored areas must stay as black as in the Step 0 baseline.

- Run `TownFog`, `TownFogEdge` and `StartHouseFogLow` at the end of the step (photo-tour)
- Fully unexplored views: no pixel brighter than about 8 of 255 in any channel. The fog's own black is 5, 5, 6
- Views on the border of explored ground: as soft as in the baseline, with nothing lit beyond it
- No step edits `FogOverlay.cs`, `FogOfWar.shader` or `VisibilityGrid.cs`, and the `Tests/EditMode/Fog` tests pass
  unchanged

### Step 0. Baseline and light trial (L1)

Needs no new assets, and one small C# setting for the fog check.

- Add `Tools/PhotoTours/TownOvercast.json`: `ashenOvercast`, High, HUD hidden; the poses of `PhotoTour.json`, market
  square, church and quay at 12, 26 and 45 m, and the two poses below (main session)
- Add two tours with the fog of war on, in the same light: `TownFog.json`, where everything is unexplored, and
  `TownFogEdge.json`, on the border of explored ground. No tour does this in town yet (main session)
- `TownFogEdge` needs explored ground in town, where no soldier stands at the start. Add an optional `visionPoints` list
  to the tour file that registers a `StaticVisionSource` per point, as turrets do: `PhotoTourSettings`,
  `PhotoTourConfig`, `CombatInstaller` (main session)
- Tests for that setting (unity-tests)
- Build the exe and the Performance Player (unity-build)
- Shoot today's light and three variants by editing only the exe's `Lighting.json`; restore it afterwards (photo-tour)

  | Variant | Sun | Fill | Fog |
  |---|---|---|---|
  | A | 10,000 lux | 2,000 lux | 600 m |
  | B | 10,000 lux | 0 | 400 m |
  | C | 15,000 lux | 0 | 400 m |

- Shoot `StartHouseRooms` with the same variants (photo-tour)
- Shoot the fog check's three tours in today's light, as the baseline (photo-tour)

*Check:* today beside A, B and C. They may come out dark: this trial tests shape, not final brightness.

Poses that repeat FL's two game shots, for before and after only. Solved from landmarks in the shots, **untested**; the
second may need a small nudge:

```json
{ "name": "before_church_square", "focusEastMetres": 166.4, "focusNorthMetres": 143.5, "heightMetres": 7.7, "pitchDegrees": 10, "yawDegrees": -34.5 },
{ "name": "before_street_corner", "focusEastMetres": 93.5, "focusNorthMetres": 204.2, "heightMetres": 7, "pitchDegrees": 10, "yawDegrees": 147.3 }
```

Poses for the fog check, also **untested**:

| Tour | Pose | Focus east, north | Height | Pitch | Yaw | Expected |
|---|---|---|---|---|---|---|
| `TownFog` | `black_church` | 166.4, 143.5 | 7.7 | 10 | -34.5 | All black |
| `TownFog` | `black_pilot` | 158, 130 | 26 | 60 | 0 | All black |
| `TownFog` | `black_wide` | 158, 130 | 60 | 60 | 0 | All black |
| `TownFogEdge` | `edge_church` | 164, 137 | 12 | 20 | -35 | Lit square, black beyond |
| `TownFogEdge` | `edge_canal` | 150, 116 | 8 | 15 | 90 | Lit water, black beyond |

### Step 1. Real overcast light (L1)

- Fetch one overcast sky; Poly Haven `kloofendal_overcast_puresky` or `overcast_soil_puresky` (asset-scout)
- Optional sky image and optional colour grade per lighting preset, in `LightingPreset`, `SkyAtmosphere`,
  `MatchLighting` and `Lighting.json`; the shared volume profile stays as it is (main session)
- Starting values: sky 12,000 lux, sun 8,000 lux, softness 6, no fill, clouds off, saturation -8, neutral highlights,
  fog 300-400 m. Sunlit walls then get about 1.8 times the light of shaded ones (est.)
- The sky image is there for its light, colour and reflections, not as a view, so a smaller one will do. Leave HDRP's
  sky backplate off. Haze only has to work inside explored ground
- Automatic exposure also measures the bright scene hidden under the black. If explored ground gets darker in
  `StartHouseFogLow`, correct the preset's exposure, never the fog (main session)
- Tests (unity-tests), exe (unity-build), `TownOvercast`, `StartHouseRooms`, `StartHouseClosed` (photo-tour)

*Done when:* roofs and ground are clearly lighter than shaded walls, alleys are dark but readable, and the start house
looks no worse.

### Step 2. Stop the town looking lived-in and toy-like (L1)

- No chimney smoke; no carts, crates, barrels, wood piles, washing lines, vegetable beds, haystacks, sheep, stall cloth
  or café terraces in abandoned places; fields become overgrown meadow. Keep the models for claimed buildings
  (main session)
- Move the hard-coded prop lists in `YardDressing`, `GardenDressing`, `MeadowDressing` and `PlazaDressing` to JSON
  (main session)
- Six ruined cover pieces of about the cube's size: fallen kerb stone, broken wall stub, rubble heap, sunken block, soil
  bank, toppled post. New `build_cover_pieces.py` (blender-builder)
- `CoverPointView` picks a piece, turn and tilt by seed. **Every cover point keeps a visible object**, because players
  read cover from it (main session)
- Darker, greyer leaves on all trees (main session)
- Tests (unity-tests), exe (unity-build), `TownOvercast` (photo-tour)

The town looks emptier until Step 3, so FL judges Steps 2 and 3a together.

### Step 3. New ground (the biggest visible gain)

**3a. Shape and value (L1)**
- New Core class `GroundWearPlan`: one mask for the whole map that decides where cobbles, tracks, grass and mud lie,
  from the streets, walls, squares and canal. Streets and squares stay mostly paved, so routes read; soil and grass
  gather at edges and in corners (main session)
- New visual ground mesh with up to 5 cm of relief. The flat walking surface, clicks and NavMesh stay as they are
  (main session)
- Half-buried kerbs and gutters, 4 variants: new `build_street_ground.py` on `kit/soil_bank.py` (blender-builder)

**3b. Materials (L2)**
- Fetch at 2K: Poly Haven `grassy_cobblestone`, `mossy_cobblestone`, `cobblestone_05`, `brown_mud_leaves_01`,
  `forrest_ground_01`, `grass_concrete_pavement`; search "worn stone paving", "wet mud", "gravel path" (asset-scout)
- One `LayeredLit` ground material: broken cobbles, packed dirt, grass and moss, wet mud with leaves. Replaces the
  plaster on squares and yards too (main session, through `HdrpMaterials`). The mesh stays inside the map
- Rebuild the street decals from the leak and moss scans, as `make_stain_decals.py` does for rooms (blender-builder)

**3c. Grass and weeds (L1 mass, L2 look)**
- Fetch Poly Haven `grass_medium_01`, `nettle_plant`, `weed_plant_02`, `shrub_02`, `shrub_04` (asset-scout)
- Grass, nettle and bramble patches placed by the mask: in cracks, along walls and near water, thinning with distance
  through `WildPlants`. New `build_ground_plants.py` on `kit/weeds.py` (blender-builder)

After each part: unity-tests, unity-build, then the new tour `StreetGround.json` with a street, junction, square and
wall foot at 8, 12, 26 and 45 m (photo-tour).

*Done when:* no repeating pattern shows at 45-60 m, no straight grass edges remain, and walkable routes read clearly.

### Step 4. Ruined corner house, the pilot for all houses (L1, then L2)

The corner house is the most common building: about 45 stand in today's town (est.; older docs say 56).

**How the damage is made.** The ruin scripts from House 1 already work this way; they are extended, not replaced.

- **Blender makes the shapes.** A profile (`kit/ruin.py`) says how bad the damage is: roof, walls, windows, floors,
  overgrowth. A seeded plan (`kit/damage_plan.py`) decides where it goes. It can only collapse the front-left corner
  today, so other sides are new work.
- **Each result is baked into a finished version of the house.** Unity picks a version per plot and adds rubble, plants
  and stains by rule, with the values in JSON.
- **Unity doesn't cut holes in houses.** They are single baked models: a cut would show no brick thickness, rafters or
  floors, and a unique model and texture per building costs too much memory.

**Work:**
- New `PARTLY_FALLEN` profile, reusing `ruined_roof`, `broken_wall`, `ruined_masonry` and `shell` (blender-builder)
  - L1: a third to half of the roof fallen in with bare rafters, one cracked upper corner, empty windows, and a real top
    floor under the hole. Town houses are closed shells with fake rooms today, and holes would expose that
  - L2: render down to brick, run-off, moss, faded colour
- A second version with the damage on another side, because copies would show (blender-builder)
- Three things in the game read the model's roof (main session, with the model built to fit):

  | What | Problem with a fallen roof | Fix |
  |---|---|---|
  | Turret deck (`TurretBattery`, `RoofHeights.HighestUnder`) | The turret sinks into the hole | Keep solid roof or floor under deck positions |
  | Roof moss (`BuildingWearDecals`) | Moss lands on the rooms below | Off for ruined models; bake the moss |
  | Soldiers on the roof | May float | Put the top floor near their height |

- Tests (unity-tests), exe (unity-build), `StreetBuildings` switched to overcast (photo-tour)

FL approves this house before any other is ruined.

### Step 5. Canal in the pilot area (L1, then L2)

- Remove the chain railing and the pale kerb line; uneven coping with missing stones; keep iron bollards and rings.
  Cover along the water becomes a low broken parapet that lines up with the cover points (blender-builder)
- Four quay variants (worn, slumped, collapsed, silted steps), mud banks and reed beds; water line and algae.
  `build_quay.py`, `build_pond.py` (blender-builder)
- Variant choice in `CanalBuilder`; darker, still water in `Water.json` (main session)
- New tour `Canal.json`: along the water at 8 m, both banks at 26 m, overview at 60 m (photo-tour)

### Step 6. Church (L1, then L2)

- Look first for a CC0 scan of a carved portal and a statue (asset-scout)
- Rebuild on the shared kit with baked sheets and the `PARTLY_FALLEN` profile. The tower stays standing: it is the
  landmark and holds the roof positions (blender-builder)
- New tour `Landmarks.json`: 12, 26 and 45 m (photo-tour)

### Step 7. Dutch canal houses (L1, then L2)

Seven of the 122 buildings, in two rows facing the water, ruined from the start.

| Model | Width | Plots |
|---|---|---|
| Neck gable, dark brown brick | 6 m and 8 m | 43; 44 and 23 |
| Straight cornice front, dark red brick | 8 m | 42 and 24 |
| Warehouse with pointed gable, loading doors and hoist beam, red-brown brick | 8 m | 41 and 25 |

- North quay, east 48-78: buildings 41-44. South quay, east 118-142, opposite the main square: buildings 23-25.
- **Height:** three full storeys plus a gable attic, so they look like four. The plots keep their storey count, because
  it drives soldier positions, sight lines and claimed floor area.
- **The Dutch outline survives.** The front gable stands to full height with at most one shoulder broken, and the roof
  has fallen in behind it. The cornice front keeps most of its cornice. The warehouse keeps its column of tall doors.
- **Less crisp than a photo of Amsterdam.** Paint and glass are gone after a century, so the light accents come from
  stone coping, lintels and sills, not from white window frames.

**Work:**
- Brick at 2K: Poly Haven `dark_brick_wall`, `brick_wall_11`, `brick_wall_02`; search "small dark clinker brick", "old
  Dutch brick". Freely licensed photos of neck gables, cornice fronts and warehouses, for example from Wikimedia
  Commons, with the licence checked per photo (asset-scout)
- New `kit/dutch_gable.py` and `build_canal_houses.py`: shaped front gables, cornice with attic row, roof ridge running
  back from the street, loading doors, hoist beam, a lean of about 2 %, baked side walls. Neck gable first
  (blender-builder)
- New house style `CanalHouse` for chosen blocks facing the quay, set in `Town.json`. It uses no random draws, so the
  rest of the town stays the same (main session)
- Tests (unity-tests), exe (unity-build), new tour `CanalHouses.json`: both rows from across the water at 8, 26 and
  45 m (photo-tour)

### FL judges the pilot area as a whole

Nothing below starts before that.

### Step 8. Roll-out: houses and the rest of the canal (L1, then L2)

- Row houses starting with `RowHouseMidA`, then townhouse, tavern and detached home (blender-builder)
- The canal's full length, with a collapsed bridge as scenery only: `build_bridge.py` (blender-builder)

### Step 9. Trees and overgrowth (L1, then L2)

- Fewer full-size trees along streets, saplings in cracks and yards, clear sight lines at junctions (main session)
- Fetch Poly Haven `dead_tree_trunk`, `dead_tree_trunk_02`, `tree_stump_01` (asset-scout)
- Three saplings, two dead or fallen trees, and the plane tree's leaves on the other trees: `build_trees.py`
  (blender-builder)
- `Trees` tour, switched to overcast (photo-tour)

### Step 10. Other special buildings (L1, then L2)

- Market hall, school, workshop, farmhouse: one per run, like the church (blender-builder)

### Step 11. Remains (L1, then L2)

- Car wrecks from scans only: "rusted car photogrammetry CC0", "abandoned van scan" (asset-scout). Without a clean
  licence, cars stay out
- Three fully collapsed houses and four overgrown rubble mounds with `kit/rubble.py`, on garden and yard plots; rusted
  lamps, iron bench frames, a dry fountain, bare stall frames (blender-builder)

### Step 12. Detail (L3)

Not before the steps above hold on L1 and L2: ivy on chosen houses, edge chips, small litter, faded signs, drifting
seeds, birds.

### What can run in parallel

- **Now:** scouting ground and brick. **During Step 1:** the cover pieces. **During Step 3:** the corner house model.
- Only one job at a time edits shared kit files.
- `World.prefab` is regenerated once per step, by one person, with a note to Ci in `CollaborationNotes.md`.

### Out of scope

- **Demolition during play:** breaching walls and collapse (`GameConcept.md` 5.2, left out of phase 2). It needs its own
  plan, because town houses are single models.
- **Walkable, furnished town houses** (`phase-3-plan.md`, step 10).

## 4. Expected cost (all est., to be measured)

**The baseline needs redoing.** `PerformanceHigh.json` runs in `mistyMorning`, with clouds off. Matches use
`ashenOvercast`, with clouds on. The known 12-15 ms and 19 ms therefore don't describe today's matches.

| Part | Triangles | Texture memory | GPU at 4K, High |
|---|---|---|---|
| Sky and grade | 0 | +10-35 MB | Likely a saving: clouds off |
| Cover pieces | 200-600 each | +14 MB | +0.1-0.3 ms |
| Ground | 150k for the whole map | +70-90 MB | +0.8-1.5 ms |
| Grass and weeds | 1.5M in view | +30 MB | +1-2 ms, the main risk |
| Ruined houses | About today's | +255 MB: inside sheets and a second corner house | +0.5-1.5 ms |
| Dutch houses, 4 models | 80-110k each | +110-160 MB | under +0.3 ms |
| Church and other special buildings | 60-150k each | +175 MB | +0-0.3 ms |
| Canal | 10-20k per 8 m piece | +40 MB | +0.2-0.4 ms |
| Remains and props | 5-30k each | +80-110 MB | +0.3-0.6 ms |
| **Total** | | **about +780-910 MB** (1,009 MB measured in the start house shots) | **about +3-7 ms before savings** |

Run the Performance Player after Steps 0, 1, 3b, 3c, 4, 5, 7 and 11. Compare GPU time per render pass and repeat each
run, because identical runs have drifted by several milliseconds before.

## 5. What this replaces, once approved

| Older plan | Now |
|---|---|
| `asset-rollout-plan.md` | A-C done, D built. Phases E-H are replaced by Steps 3, 5, 6, 8, 10 and 11 |
| `post-apocalyptic-look-plan.md` | R1-R7 are replaced. Look statement, Do and Don't still apply. House 1 stays parked |
| `aaa-assets-plan.md` | Phases 4-7 are replaced |
| `aaa-graphics-plan.md` | Phases 2-6 are replaced; its golden-hour mood is obsolete |
| `CityVarietyContinuation.md` | Closed: it describes the older grid city |
| `asset-list.md` | Stays the inventory. The town (item 5 in its order of work) moves to the front |

## 6. Risks

- **The start house shares the town's light**, and FL likes how it looks. Every light change is shot there too.
- **Things that could show in unexplored areas.** The fog finds each pixel's place from the depth of solid surfaces, so:
  - Ground, grass, ivy and leaves stay solid or alpha-clipped, never blended. Particles hide outside visible ground.
  - Water and puddles in view can mirror buildings in unexplored ground, because reflections are drawn before the fog.
    The canal may do this today; `edge_canal` shows it. If so, use duller puddles.
  - Whether the canal's surface writes the depth the fog reads is unknown. `edge_canal` shows that too.
  - Towers and gables are safe: each point is hidden by the ground it stands above.
- **Texture memory grows by about 80-90 %.** Measure after Step 4, before more ruined versions are baked.
- **Grass can shimmer:** High renders at 58 % scale, so thin cards may flicker.
- **Grey can turn dull.** Keep greens, brick reds and rust.
- **Repeated damage will show** on 45 corner houses, even with two versions. Add a third only if the pilot looks copied.
- **Readability:** units, cover and routes must stay clear on busier ground.

## 7. Questions for FL

None open. The last one, whether the sky and horizon should show in normal play, is answered: unexplored stays black.

## 8. Revision 2026-12-28: the pilot area in six runs

Approved by FL on 2026-12-28; branch `feature/city-redo`. It replaces the order and the pilot bounds of steps 4 to 7
above; what those steps say about technique still holds. Steps 3b and 3c are done in another way (`WornGround`,
`Meadow.json`, `Remains.json`).

**Decided by FL:** the map stays (streets, canal, plots). FL likes the House 1 ruin as it is in
`Tools/Art/build_house_1_ruin.py`: that is the style. The start house is similar, with less ruined floors; it isn't
changed. Ruined houses are dark at dusk (no lit windows or lanterns; street lamps stay lit). Ruined houses are made to
fit their plots, so they are smaller than the intact models. The pilot area is east 112-198, north 84-178.

**The light isn't settled:** every run is judged at `blueHour` and at `ashenOvercast`.

| Run | What | Level |
|---|---|---|
| 1 | Ruined corner house for 8 x 8 m plots, with a mirrored twin; stands at buildings 23, 25, 71 and 80 | L1 |
| 2 | Its materials, plus a 10 m wide version with other damage for 73 and 81 | L2 |
| 3 | Townhouses 59-61, tavern 58, row house 72, detached home 35 | L1, L2 |
| 4 | Quays: worn, slumped and collapsed pieces without chain and pale line (step 5) | L1, L2 |
| 5 | Church, tower standing (step 6) | L1, L2 |
| 6 | Dutch canal houses at 23-25 (step 7) | L1, L2 |

Buildings are numbered as in the photo tours. FL approves each run before the next starts.

### Run 1: the ruined corner house

**Size.** The plot is 8 x 8 m; the walls measure about 8.4 x 8.4 m at most, three storeys (the game counts 3 m each).
The intact corner house is 12.4 x 10 m and stands into its neighbour, which open walls would show.

**Shape.** Follow the House 1 ruin: stepped collapse, broken wall tops, clear wall damage, deep empty openings, thick
walls, floors on joists, rooms that show. A third of the roof has fallen in at the free street corner, with bare rafters
and broken tile edges. Wall tops differ by at least 1.5 m. No shutters, awnings, lamps, glass or house number. A fan of
fallen brick, stone and tiles lies at the broken corner, at most 0.35 m high outside the walls and within 1.5 m of them.

**Not copied from House 1:** its exact outline and chimney, the crater, plaque and balcony, its own ivy (climbers come
from `Climbers.json`, grass from `Meadow.json`) and its clean foot.

**Walls.** Rendered brick: large torn sheets of grey and faded render over about 35-55 % of the walls, with a real broken
edge. Average wall albedo about 0.18-0.30 linear, so walls don't turn into black blocks at dusk. Moss in irregular
patches, never in level bands.

**Two models from one bake.** `CornerHouseRuinA` has its fallen corner on the left as seen from the street,
`CornerHouseRuinB` is its mirror image and uses the same sheets.

**What the game reads from a model:** the roof (turret decks, rooftop props, moss), the walls (climbers) and the chimney
tops. At least two of the four rooftop turret spots keep solid roof under them.

**Done when** the fallen corner and stepped tops read from 45 and 60 m in both lights, walls stay apart from roof and
ground at dusk, no neighbour's wall shows inside a room, no faces go missing at 26, 45 or 60 m, and the fog tours are as
black as before.

**Outcome of run 1 (2026-12-28), not judged by FL yet.** Built as planned: `CornerHouseRuinA` and its mirror image, 74,000
triangles each, at buildings 23, 25, 71 and 80. Pictures: `Builds/Review/pilot1`. All tests pass. Frame times at 4K High
stayed within 0.5 ms of the baseline or below it; textures went from 2,997 to 3,077 MB. Unexplored views are as black as
before.

Weak spots, for run 2:

- From high up, render and brick blend into one grey-beige: cooler, flatter render and warmer, darker brick.
- The floors are tidier and emptier than in the House 1 ruin: fallen beams, tiles and rubble, more rot.
- The rubble at the broken corner hardly shows.

Not checked in play yet: soldiers and turrets on a ruin's roof.

### The full block (2026-12-28)

FL liked run 1 and asked for a full block next, with everything it needs. It takes in run 2 and the row houses of run 3.
The block is the closed one on the south quay: east 118-142, north 48-92, 13 houses round a garden. Every house in it
becomes a ruin; the plots stay.

| Model (and mirror image) | Plot, front x depth | Storeys | Stands at | Its own damage |
|---|---|---|---|---|
| `CornerHouseRuinA` (`B`) | 8 x 8 m corner | 3 | A: 20, 71. B: 23 | Run 1's shape: the free corner fell, a third of the roof with it |
| `CornerHouseRuinC` (`D`) | 8 x 8 m corner | 3 | C: 25, 80. D: 22 | Roofless shell: ragged tops all round, the attic floor open to the sky and overgrown |
| `RowRuinMidA` (`B`) | 8 x 8 m row | 3 | A: 21. B: 28 | Front stands, ridge sags, a big hole in the roof; the back wall fell into the garden |
| `RowRuinLowA` (`B`) | 8 x 8 m row | 2 | A: 24, 32. B: 29 | Upper front broken open in the middle, half the roof gone |
| `RowRuinWideA` (`B`) | 10 x 8 m row | 3 | A: 27 | A wide V broken into the front from the eaves to the first floor, the roof fallen in between its gables |
| `RowRuinWideLowA` (`B`) | 10 x 8 m row | 2 | A: 26 | The least damaged: roof standing with holes and slipped tiles, windows empty |
| `RowRuinNarrowA` (`B`) | 6 x 8 m row | 3 | A: 30. B: 31 | Broken down at the right end; beside its mirror image that is one collapse across two houses |

**Different, but one street.** Each design has its own outline, roof damage, render colour (cold grey, faded ochre, faded
rose, chalky white, all weathered) and share of render. They share the stone, the clay tiles and the way things broke.

**Better than run 1, for all of them:** brick warmer and darker against flatter, paler render, so both show from 45 m at
the same average value; floors littered with fallen beams, tiles, plaster and rubble, with more rot; rubble at a collapse
that shows from play height.

**Outcome of the full block (2026-12-28), not judged by FL yet.** All 13 houses are ruins, as in the table. Pictures:
`Builds/Review/block1`; tour: `RuinedBlock.json`. All 2,914 tests pass. With the whole block in view a frame takes at most
0.5 ms longer at 4K High; textures went from 2,997 to 3,544 MB in all. Unexplored views are as black as before.

Weak spots:

- The render breaks up into many small patches with rounded edges, which looks like camouflage from the street; it was
  meant to hang in a few large torn sheets.
- Party walls that show above a lower neighbour are large plain brick faces.
- From straight above, the attic floors of `CornerHouseRuinC` and `RowRuinWideA` look alike.
- Rubble shows at the corners, but hardly along the row fronts.
- Inside the block only climbers and weeds grow: no saplings in the rooms yet.

Not checked in play yet: soldiers and turrets on a ruin's roof.
