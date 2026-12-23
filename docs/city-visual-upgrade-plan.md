# City visual upgrade plan

Planned 2026-12-23. Status: **proposed, waiting for FL's approval.** Nothing below has been started.

FL's verdict on the game that day: the first house is quite alright, the house blocks are okay-ish, everything else is
weak. This plan covers "everything else" first and the house blocks second. The start house isn't replanned.

Written from code, configs and existing images only: no build, Blender run or photo tour. "Est." marks an estimate.
The repo has no town screenshots from after 7 December.

Decisions that already stand and apply here:

- **The whole town gets the 100-years look** (`post-apocalyptic-look-plan.md`, City scale, 2026-12-11).
- **Lived-in props leave the abandoned streets** and return at claimed buildings and farms (`asset-list.md`, section 7).
- **Quality first:** 60 fps at 4K stays the goal, but assets aren't cut to reach it. Measure, report, optimize later
  (`start-house-visual-plan.md`, 2026-12-22). The numbers in section 4 are estimates, not limits.
- Company of Heroes 3 sets the quality bar, not the content or style.

## 1. Why the town looks weak

**Three causes affect the whole screen:**

1. **Two different worlds.** The start house is a century-old ruin. The town around it is still the intact, lived-in
   Mediterranean town: awnings, flower boxes, wheat, sheep, washing lines, smoking chimneys.
2. **The light flattens the town.** Overcast light should come from above. In `ashenOvercast` the 9,000 lux fill light
   shines *upward* from the side opposite the sun, without shadows. Direct light, calculated from `Lighting.json` and
   `MatchLighting.cs` (sky light not included):

   | Surface | Direct light |
   |---|---|
   | Shaded walls | about 8,700 lux |
   | Ground | about 8,200 lux |
   | Sunlit walls | about 5,700 lux |

   Shaded walls get more direct light than sunlit ones, so shapes lose their form. The fill came in with the start
   house work and may be what keeps those rooms readable. Step 0 tests that before anything changes.
3. **The colour grade is still for golden hour:** warm highlights, blue shadows, +5 saturation
   (`PhotorealRenderingSetup.cs:52-60`). Every match is now grey overcast.

**Per category, worst first:**

| Category | Today | Why it reads weak | Evidence | Gap |
|---|---|---|---|---|
| Streets and ground | Flat slabs with one 1K cobble scan repeating every 3 m; the quays use the same scan at 2 m | No wear, kerbs, tracks or blending; grass is a slab with a hard edge | `CityLookAssets.cs:19-45`, `CanalTownModelAssets.cs` (`CobbleMetresPerTile`), `CitySpawner.cs`, `GroundCover.cs` | Very large |
| Squares, yards, park kerbs | Paved with a **wall plaster** scan, 1K | Wrong material | `CityLookAssets.cs:18,60`, `MarketDressing.cs:37`, `PlazaDressing.cs:39`, `YardDressing.cs`, `ParkDressing.cs` | Very large |
| Light, sky, grade | See causes 2 and 3 | Flat, wrong mood | `Lighting.json`, `MatchLighting.cs`, `PhotorealRenderingSetup.cs` | Large, cheap to fix |
| Countryside | Wheat, vegetable rows and sheep | Farmed and tidy; big yellow areas | `FieldDressing.cs`, `MeadowDressing.cs` | Large |
| Church, school, workshop, farmhouse, market hall | Older `canal_kit.py` models without baked maps | Roof tiles are flat colours without a scan | `build_church.py`, `CanalTownModelAssets.cs` (`KitBakedModels`, `RoofTileA`) | Large |
| Canal and quays | Water between straight, repeated 8 m quay pieces | One ruler line; no silt, algae or collapse. No bridge is placed | `build_quay.py`, `CanalBuilder.cs`, `Town.json` (`bridgeCount: 0`) | Large |
| Props | Mostly older scripts; cloth, reeds and flowers are plain colours | Toy shapes; wood and cloth that can't last a century | `CanalTownModelAssets.cs`, `StreetDetail.json` | Medium-large |
| Trees | Leaf cards; only the plane tree has the new separate leaves | Mixed quality; no saplings, dead trees or street growth | `build_trees.py` | Medium |
| Street decals | Code-made puddles, stains, moss | Blurry; real leak and moss scans already sit in `Tools/Art/Sources` | `make_atmosphere_textures.py` | Medium |
| Row houses, corner house, street buildings | Shared kit with baked sheets | Good base, wrong century: glass, curtains, awnings, clean roofs | `build_row_houses.py`, `build_street_buildings.py` | Medium |

**Not worth work now:** the distant hills. The fog of war blacks out everything past the map edge.

## 2. Target look

> A grey, hazy day over a town left alone for a century: pale sky on wet roofs, dark window holes, streets half
> swallowed by soil and grass, green against faded brick and render.

| What | Judge by |
|---|---|
| Light, haze, colour | `ConceptArt/PostApocalyptic/House_1_ruined_100_years.webp` |
| Streets, squares, light-dark structure | `ConceptArt/QualityReference/coh3-church-square-hud.webp`, `coh3-town-overhead.webp` |
| Damage and rubble | `ConceptArt/QualityReference/coh3-ruined-house-sherman.webp` |
| Building shapes | `ConceptArt/CanalTown/stilargo-church-square.png`, `market-and-chapel.png` |
| Canal layout (not its golden light) | `ConceptArt/CanalTown/canal-boatyard.png` |
| A street after 100 years | **Missing** (question 3) |

**What AAA can mean here.** With CC0 scans and scripted Blender we can get close on light, ground, materials, damage
and mood from about 12 m up. We can't match Company of Heroes 3 on:

- **Sculpted hero pieces** (church portal, statue, fountain): these need a scan or an artist.
- **Vehicles:** scripted car bodies look fake; only scans will do, and no CC0 car wreck has been found yet.
- **Very close views:** the camera goes down to 2 m, and baked house sheets look soft from there.

## 3. Steps

Each step is one run: scout, build, exe, tour, show FL. FL approves before the next one starts. Levels: L1 is shape,
value and light; L2 is materials; L3 is detail. No L2 work while L1 fails.

### Step 0. Baseline and light trial (L1)

Needs no new assets or C#.

- Add `Tools/PhotoTours/TownOvercast.json`: `ashenOvercast`, High, HUD hidden; the poses of `PhotoTour.json` plus
  market square, church and quay at 12, 26 and 45 m. Add a second tour with a few of these poses and the fog of war on,
  because that is how the town is seen in play (main session)
- Build the exe and the Performance Player (unity-build)
- Shoot today's light and three variants by editing only the exe's `Lighting.json`; restore it afterwards (photo-tour)

  | Variant | Sun | Fill | Fog |
  |---|---|---|---|
  | A | 10,000 lux | 2,000 lux | 600 m |
  | B | 10,000 lux | 0 | 400 m |
  | C | 5,000 lux | 0 | 300 m |

- Shoot `StartHouseRooms` with the same variants (photo-tour)

*Check:* today beside A, B and C. B and C may come out dark: this trial tests shape, not final brightness.

### Step 1. Real overcast light (L1)

- Fetch one overcast sky; Poly Haven `kloofendal_overcast_puresky` or `overcast_soil_puresky` (asset-scout)
- Optional sky image and optional colour grade per lighting preset, in `LightingPreset`, `SkyAtmosphere`,
  `MatchLighting` and `Lighting.json`; the shared volume profile stays as it is (main session)
- Starting values: sky 12,000 lux, sun 4,000 lux, no fill, clouds off, saturation -8, neutral highlights, fog 300-400 m
- Tests (unity-tests), exe (unity-build), `TownOvercast`, `StartHouseRooms`, `StartHouseClosed` (photo-tour)

*Done when:* roofs and ground are clearly lighter than walls, alleys are dark but readable, and the start house looks
no worse.

### Step 2. Stop the town looking lived-in (L1)

- No chimney smoke; no carts, crates, barrels, wood piles, washing lines, vegetable beds, haystacks, sheep or stall
  cloth in abandoned places; fields become overgrown meadow. Keep the models for claimed buildings (main session)
- Move the hard-coded prop lists in `YardDressing`, `GardenDressing`, `MeadowDressing` and `PlazaDressing` to JSON
  (main session)
- Tests (unity-tests), exe (unity-build), `TownOvercast` (photo-tour)

The town looks emptier until Step 3, so FL judges Steps 2 and 3a together.

### Step 3. New ground (the biggest visible gain)

**3a. Shape and value (L1)**
- New Core class `GroundWearPlan`: one mask for the whole map that decides where cobbles, tracks, grass and mud lie,
  from the streets, walls, squares and canal (main session)
- New visual ground mesh with up to 5 cm of relief. The flat walking surface, clicks and NavMesh stay as they are
  (main session)
- Half-buried kerbs and gutters, 4 variants: new `build_street_ground.py` on `kit/soil_bank.py` (blender-builder)

**3b. Materials (L2; needs questions 2 and 3)**
- Fetch at 2K: Poly Haven `grassy_cobblestone`, `mossy_cobblestone`, `cobblestone_05`, `brown_mud_leaves_01`,
  `forrest_ground_01`, `grass_concrete_pavement`; search "worn stone paving", "wet mud", "gravel path" (asset-scout)
- One layered ground material: broken cobbles, packed dirt, grass and moss, wet mud with leaves. Replaces the plaster on
  squares and yards too (main session, through `HdrpMaterials`)
- Rebuild the street decals from the leak and moss scans, as `make_stain_decals.py` does for rooms (blender-builder)

**3c. Grass and weeds (L1 mass, L2 look)**
- Fetch Poly Haven `grass_medium_01`, `nettle_plant`, `weed_plant_02`, `shrub_02`, `shrub_04` (asset-scout)
- Grass, nettle and bramble patches placed by the mask, thinning with distance through `WildPlants`: new
  `build_ground_plants.py` on `kit/weeds.py` (blender-builder)

After each part: unity-tests, unity-build, then the new tour `StreetGround.json` with a street, junction, square and
wall foot at 8, 12, 26 and 45 m (photo-tour).

*Done when:* no repeating pattern shows at 45-60 m, no straight grass edges remain, and walkable routes read clearly.

### Step 4. House blocks decay (L1, then L2; needs question 1)

"Holding" decay: roof and floors stay, so garrison and claim rules don't change.

- **Pilot:** `CornerHouse`, the most common building (56 plots). New `HOLDING` profile in `kit/ruin.py`, used through
  `kit/house.py` and `build_street_buildings.py` (blender-builder)
  - L1: sagging roof, missing tile clusters, dark open windows; no glass, awnings, flower boxes or gutters
  - L2: render fallen to brick, run-off, moss, faded colour. New sheets replace the old ones
- `StreetBuildings` (switched to overcast) and `RuinDistrictIntact` (photo-tour). FL approves before the rest.
- **Then in batches:** row houses starting with `RowHouseMidA`; then townhouse, tavern, detached home (blender-builder)

### Step 5. Trees and overgrowth (L1, then L2)

- Fewer full-size trees along streets, saplings in cracks and yards, clear sight lines at junctions (main session)
- Fetch Poly Haven `dead_tree_trunk`, `dead_tree_trunk_02`, `tree_stump_01` (asset-scout)
- Three saplings, two dead or fallen trees, and the plane tree's leaves on the other trees: `build_trees.py`
  (blender-builder)
- `Trees` tour, switched to overcast (photo-tour)

### Step 6. Canal (L1, then L2)

- L1: four quay variants (worn, slumped, collapsed, silted steps), mud banks, reed beds, and a collapsed bridge as
  scenery only. L2: water line and algae. `build_quay.py`, `build_bridge.py`, `build_pond.py` (blender-builder)
- Variant choice in `CanalBuilder`; darker, still water in `Water.json` (main session)
- New tour `Canal.json`: along the water at 8 m, both banks at 26 m, overview at 60 m (photo-tour)

### Step 7. Special buildings (L1, then L2)

- Look first for a CC0 scan of a statue and a carved portal (asset-scout)
- Church, market hall, school, workshop, farmhouse: one per run, rebuilt on the shared kit with baked sheets and
  "Holding" decay (blender-builder)
- New tour `Landmarks.json`: each building at 12, 26 and 45 m (photo-tour)

### Step 8. Remains (L1, then L2)

- Car wrecks from scans only: "rusted car photogrammetry CC0", "abandoned van scan" (asset-scout). Without a clean
  licence, cars stay out
- Three collapsed houses and four overgrown rubble mounds with `kit/rubble.py`, on garden and yard plots; rusted
  lamps, iron benches, a dry fountain, bare stall frames (blender-builder)

### Step 9. Detail (L3)

Not before Steps 1-8 hold on L1 and L2: ivy on chosen houses, edge chips, small litter, faded signs, drifting seeds,
birds.

### Order

- **One after another:** 0, 1, 2, 3a, 3b, 3c.
- **During 1 and 2:** scouting for Step 3 and the Blender side of the Step 4 pilot.
- **After 3a:** Steps 4, 5 and 6 can be modelled in parallel, but only one job at a time edits shared kit files.
- **After the Step 4 pilot:** Step 7, which reuses its decay profile. Step 8 follows 3b.
- `World.prefab` is regenerated once per step, by one person, with a note to Ci in `CollaborationNotes.md`.

## 4. Expected cost (all est., to be measured)

**The baseline needs redoing.** `PerformanceHigh.json` runs in `mistyMorning`, with clouds off. Matches use
`ashenOvercast`, with clouds on. The known 12-15 ms and 19 ms therefore don't describe today's matches.

| Part | Triangles | Texture memory | GPU at 4K, High |
|---|---|---|---|
| Sky and grade | 0 | +10-35 MB | Likely a saving: clouds off |
| Ground | 150k for the whole map | +70-90 MB | +0.8-1.5 ms |
| Grass and weeds | 1.5M in view | +30 MB | +1-2 ms, the main risk |
| House blocks | About today's | About 0, sheets replaced | About 0 |
| Special buildings | 60-150k each | +175 MB | +0-0.3 ms |
| Canal | 10-20k per 8 m piece | +40 MB | +0.2-0.4 ms |
| Remains and props | 5-30k each | +80-110 MB | +0.3-0.6 ms |
| **Total** | | **about +450 MB** (1,009 MB measured in the start house shots) | **about +2-5 ms before savings** |

Run the Performance Player after Steps 0, 1, 3b, 3c, the Step 4 pilot, 6 and 8. Compare GPU time per render pass and
repeat each run, because identical runs have drifted by several milliseconds before.

## 5. What this replaces, once approved

| Older plan | Now |
|---|---|
| `asset-rollout-plan.md` | A-C done, D built. Phases E-H are replaced by Steps 3, 6, 7 and 8 |
| `post-apocalyptic-look-plan.md` | R1-R7 are replaced. Look statement, Do and Don't still apply. House 1 stays parked |
| `aaa-assets-plan.md` | Phases 4-7 are replaced |
| `aaa-graphics-plan.md` | Phases 2-6 are replaced; its golden-hour mood is obsolete |
| `CityVarietyContinuation.md` | Closed: it describes the older grid city |
| `asset-list.md` | Stays the inventory. The town (item 5 in its order of work) moves to the front |

## 6. Risks

- **The start house shares the town's light**, and FL likes how it looks. Every light change is shot there too.
- **Grass can shimmer:** High renders at 58 % scale, so thin cards may flicker.
- **Grey can turn dull.** Keep greens, brick reds and rust, and judge beside the concept image.
- **The same damage on 56 corner houses will show.** If the pilot looks copied, add one more variant of that type.
- **Readability:** units and routes must stay clear on busier ground.

## 7. Questions for FL

1. **Should every usable house keep its roof and floors, with fully collapsed houses only on garden and yard plots?**
   *Recommended: yes. Garrisons, claims and territory counts then stay unchanged.*
2. **May the ground use HDRP's built-in `LayeredLit` shader?** It needs no package, but `CLAUDE.md` allows only
   `HDRP/Lit` and `HDRP/Unlit`. *Recommended: yes, for the ground only, created through `HdrpMaterials`.*
3. **Can you make one concept image of a street after 100 years, seen from the game camera, before Step 3b?**
   *Recommended: yes. The ground is the largest surface on screen and has no reference.*
