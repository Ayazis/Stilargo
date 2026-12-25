# Overgrowth and atmosphere plan

Status: **built 2026-12-25 on FL's "continue", waiting for FL's judgement in the game.** Revision 2 made nature the main
thread (FL: "100 years with no people gives nature free reign"); water, grass, sunrays and mist from revision 1 are
merged in. The steps below are the plan as it was made; what differs in the end is under "Outcome".

**How it runs (FL, 2026-12-24):** all steps in one go, without stopping between them. Open questions use the proposed
answer. A step that doesn't come out right is noted, the work goes on, and FL gets an honest list at the end.

## Target look

Nature owns the town. Tall trees stand on every open plot, green runs over walls and roofs, meadows replace lawns, and
reeds close in on the canal. Only trodden paths, lamps and lit windows stay clear. It is blue hour: thin mist on dark,
quiet water, lamps glowing in damp air, beams in dusty rooms. The map stays readable at every zoom.

Judge by `ConceptArt/PostApocalyptic/Street_corner_100_years.webp` and `Canal_church_square_100_years.webp`.

## What a century does, ranked by what the play camera sees

| # | What reads | What we have | Gap |
| --- | --- | --- | --- |
| 1 | Large trees and young woodland on open plots | Plane, umbrella pine, willow, three fruit trees, young birch and ash of about 3 m | More by config; tall ash and birch are new; umbrella pine is the wrong species here |
| 2 | Green roofs | Some moss decals; a few roof saplings | More moss by config; moss cushions, grass and gutter plants are new models |
| 3 | Tall meadow instead of lawn | `GrassTallA-C`, nettles, brambles as loose pieces | Needs batched drawing |
| 4 | Climbers on facades | `ivy_cards`, `ivy_mass` and the Blender ivy kit; none on ordinary houses | New patches and placement code |
| 5 | Soil and grass over cobbles, with trodden paths | The ground mask works; grass covers 8 % (`GroundWear.json`) | Config |
| 6 | Reeds, willows and algae in the canal | `ReedBedA/B`, `AlgaeMat`, `LilyPads`, `Willow` | Config, then the water shader |
| 7 | Fallen trees | `TrunkFallen` | One fallen plane tree as a landmark |
| 8 | Birds | Still crows and pigeons on roofs | A small flying flock |

Not in this plan: trees growing out of houses (the roofs are whole; this waits for ruined house models, and saplings in
gutters stand in), roots lifting paving (not visible from play height), ground animals (no animated models).

## Growth and gameplay

Today only buildings block sight, trees don't affect paths, and nothing fades tree crowns over units. Sight and paths
stay as they are.

**Rule: woods on plots, open streets.**

| Place | Rule |
| --- | --- |
| Parks, meadows, fields, yards, gardens | Large trees and saplings; crowns cover at most half of each plot, with open glades |
| Squares | Large trees along the edges only |
| Streets | One side only, about 24 m apart, never within 6 m of a junction; a 4 m path stays clear |
| Lamps | No crown or climber within 2.5 m of the glass |
| Doors | 4 m clear |
| Entry points, walkable houses | The existing 10 m clearance |
| Height | 14 m at most, so houses still show |

**See-through crowns:** leaves between the camera and a visible unit dissolve in a circle of about 2.5 m; shadows stay.
Enemies hidden by the fog of war never trigger it.

## Climbers on ordinary houses

- 6-8 Boston ivy patches (column, spread, corner, eave drape, roof curl) from the existing ivy kit, in a new
  `build_climber_patches.py`. No house is rebaked.
- An editor baker records each house type's walls and openings once; a seeded planner picks patches per house.
- About half of the houses heavily grown, a third lightly, the rest almost bare. All glass stays clear by 0.4 m.
- From `ivy-plan.md`: overlapping leaf cards are the cost, so far patches use only the solid shell; keep growth lacy, at
  most about 47 % of a wall, or it reads as a hedge.
- The House 1 ruin and its model stay parked.

## Colour at blue hour

Late summer. Each copy varies about 15 % in brightness. Greens sit at 25-60 of 255 on screen: darker than lit walls,
never black.

| Growth | Hue | Role |
| --- | --- | --- |
| Meadow | Olive with straw-coloured heads | Lightest green |
| Birch, ash | Yellow-green | Breaks up the plane trees |
| Climbers | Deep green, about 15 % turning red-bronze | Darkest |
| Reeds, willow | Grey-green | Frames the canal |
| Moss, litter | Yellow-green, russet | Accents near lamps |

## Protecting accepted work

- Lamps and windows: warm bright pixels in `town_default` stay at 85 % or more of the baseline.
- Worn props and remains: growth stays low on them and tall in a ring around them; at least 70 % of each outline stays
  visible, and brambles cover at most a quarter of the wrecks.

## Steps

Every step ends with a look round (up to ten rounds, fixed cameras).

| # | FL sees | How | Type | GPU cost at 4K High (est., `town_default`) |
| --- | --- | --- | --- | --- |
| 0 | Nothing yet | Tour `Nature.json`, baseline times, trial of Unity's GPU Resident Drawer | Measuring | 0 |
| 1 | A greener town at once | More young trees, park trees, grass in paving, roof moss and reeds: `Remains.json`, `Vegetation.json`, `Town.json`, `GroundWear.json`, `BuildingWear.json` | L1, config | +0.3-0.8 ms |
| 2 | Woods on the plots, units visible under crowns | Core `GrowthPlan` with the rules above; batched drawing; see-through crowns in `LeafFlutter`; ash, birch and a fallen plane in `build_trees.py` | L1, code and models | +0.8-1.5 ms |
| 3 | Climbers and green roofs | Climber patches, roof moss, gutter plants | L1, then L2, code and models | +0.5-1 ms (more with half the houses heavy) |
| 4 | Tall meadows with trodden paths | Grass batches from the ground mask; new `Grass.json`; the dot flowers go | L1, then L2, code and models | +1-2 ms |
| 5 | Overgrown canal, water with structure | Reed belts, bank willows, algae; `_WEAR_WATER` shader; darker, less saturated `Water.json`, green edges | L1, then L2, shader and config | +0.2-0.5 ms |
| 6 | Mist, lamp glow, room beams, cloud shadows | Lit-air distance (28 m today, in `EveningVolume.cs`) to `Lighting.json`; `Mist.json`; fog volumes over the canal and in walkable houses; a moving mask on the moon light | L1, code | +0.4-1.2 ms |
| 7 | Varied greens, light balanced over the whole town | Tints, lamp pools, exposure | L2, config | 0 |
| 8 | Dawn with sunrays | New `dawn` preset; matches stay at blue hour | L1, config | about 0 |
| 9 | Life: moving reeds, drifting leaves, moths, a flock of birds | Flutter and built-in particles | L3 | +0.1-0.3 ms |

Agents: code and config in the main session, models `blender-builder`, assets `asset-scout`, then `unity-tests`,
`unity-build` and `photo-tour`; each look round is one agent or the main session.

| # | Passes when | Main risk |
| --- | --- | --- |
| 1 | `town_default` is clearly greener than the baseline | Longer loading |
| 2 | A soldier under a crown shows in `street_tree`; every street reads in `town_max` | Dissolve flickers under DLSS |
| 3 | No clean roof or wall row in `town_default` or `front_83`; no window covered | Looks like a hedge, or repeats |
| 4 | No flat lawn in `meadow`, `start_house` or `town_max` | Shimmer; props get buried |
| 5 | Banks look soft and water isn't one sheet in `canal_play` | Canal looks narrow |
| 6 | Halos and mist show in `canal_play`; beams show in `start_room` | Mist hides units |
| 7 | At least three green families can be told apart in `town_default` | One dark mass |
| 8 | Rays show in `canal_low` | Dusk sky looks wrong at dawn |
| 9 | Movement shows below about 20 m | Particles over unexplored black |

`Nature.json` holds the `BlueHour.json` poses, `meadow`, `meadow_near` and `front_83` from `RemainsTown.json` in blue
hour, plus the new `town_max` (east 110, north 95, height 60 m, pitch 60, yaw 20) and `street_tree`. After every build,
run `TownFog`, `TownFogEdge` and `StartHouseFogLow` to confirm unexplored areas stay black.

### Builds

| Build | Steps |
| --- | --- |
| None (config next to the current exe) | 1 |
| A | 2, plus the code of 6 |
| B | 3, 4 |
| C | 5, 9 |
| None | 7, 8 |

## What it adds up to

Today's times come from `Builds/PhotoTour/remains_blue_6.log`; 60 fps is 16.7 ms.

| View | Today | After (est.) |
| --- | --- | --- |
| `canal_play` | 11.9 ms | 14-16.5 ms |
| `town_default` | 13.6 ms | 17-21 ms |
| `town_low` | 20.3 ms | 25-30 ms (33-40 fps) |

Two views end up under 60 fps. That follows "quality first, optimize later". Built in from the start: batched drawing
with thinning by distance, and no shadows from grass, small plants or distant leaves.

## Assets (CC0)

- Already in `Tools/Art/Sources`: `LeafSet010/021/027/028`, `Moss001-004`, `nettle_plant`, `weed_plant_02`,
  `shrub_02/03/04`, `dead_tree_trunk`, `tree_stump_01/02`.
- Listed at Poly Haven: `grass_medium_01`, `grass_bermuda_01`, `celandine_01`, `tree_small_02`. At ambientCG:
  `LeafSet029`, `LeafSet017`.
- Unconfirmed: duckweed, meadow grass heads. Fall back to `AlgaeMat` and `GrassTallA-C`.

## Before starting

- Another session ("Postapocalypse assets") was still changing props in this folder at 22:17 on 2026-12-24, including
  `Remains.json`, `RoomDressing.json` and `AtmosphereInstaller.cs`. It must be finished first: two sessions would
  overwrite each other's files, and Unity can't build one project twice at the same time.
- Best start: that work committed, then branch `feature/overgrowth`.
- The Unity editor is closed for this project.

## Left out

- Volumetric clouds and a skyline: the sky is black in normal play.
- Thicker haze everywhere: it washed the town white before. Dense mist stays local and low.
- HDRP water for the canal: it would lose the drawn mirror.
- Screen-space sun rays: the play camera looks down 50-60 degrees and never sees the sun.
- Rain: a large job that hurts readability. Embers: they suggest recent life.

## Older plans

This takes over steps 3c (grass) and 9 (trees and overgrowth), the water look of step 5 and the ivy line of step 12 in
`city-visual-upgrade-plan.md`. "Fewer full-size trees along streets" from step 9 lives on in the street rule. The Do,
Don't and City scale sections of `post-apocalyptic-look-plan.md` still apply.

## Questions for FL (work goes on with the proposed answer)

1. May crowns turn see-through around soldiers? Proposed: yes; otherwise the trees must stay sparse.
2. Half of the houses heavily grown, a third lightly, the rest almost bare? Proposed: yes.
3. May ash and birch replace the umbrella pines? Proposed: yes.
4. Grass is visual only, soldiers can't hide in it? Proposed: yes.
5. Sunrays as a separate dawn look, with matches staying at blue hour? Proposed: yes.
6. Water stays blue, darker and less saturated, with green near the banks? Proposed: yes.

## Not verified

- Costs of the new work, and whether the GPU Resident Drawer works with our shaders.
- How stable the dissolve and lamp halos are under DLSS.
- Loading time with many more plants.

## Outcome (2026-12-25)

Built: all steps, 0 to 9. Pictures: `Builds/PhotoTour/nature_base` (before), `nature_5a` (after), `nature_5_dawn`.

| View | Before | After (4K High) |
| --- | --- | --- |
| `canal_play` | 11.8 ms | 14.2 ms |
| `town_default` | 15.6 ms | 16.7 ms |
| `town_max` | 16.9 ms | 20.7 ms |
| `town_low` | 20.8 ms | 25.2 ms |

Different from the plan:

- Our greens were the main fault, more than the number of plants: moss, ivy, lawn and leaves reflected 3 to 8 % of the
  light. They are now at 12 to 20 %.
- The dust in the rooms is thin: denser, it hid the soldier behind their own lantern.
- Climbers keep 0.25 m from shutters and window frames, which is more than 0.4 m from the glass.
- The GPU Resident Drawer was not tried; the plants are drawn in batches of our own.

Weak spots, for a next round:

- The fallen plane tree is the least convincing model: its soil and moss look faceted close by.
- The two ash trees look alike from play height.
- Climbers get visibly plainer past 38 m, and the corner patch (`ClimberCorner`) is built but not placed.
- `town_low` and `town_max` cost the most; the CPU share grows with the number of remains and plants.
