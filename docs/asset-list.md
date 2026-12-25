# Stilargo asset list

Everything the game needs to look and sound finished, from the first house to the late game. Written 2026-12-22 from
the design docs, the config files, the project folders and FL's concept images. Style decisions and image briefs are in
[concept-art-briefs.md](concept-art-briefs.md); decay rules are in
[post-apocalyptic-look-plan.md](post-apocalyptic-look-plan.md).

The props of 24 December 2026 are in `Art/Models/Remains`; `Remains.json` and `RoomDressing.json` place them.

## How to read it

**Status** says what is in the project today. It is not a verdict on how good it looks.

| Status | Meaning |
|---|---|
| Have | A real asset is in the project and fits the style decisions |
| Restyle | An asset exists, but needs a new look (100 years of decay, other clothes, more detail) |
| Stand-in | The game shows a plain box, a code-made shape or another item's model |
| Missing | Nothing yet |

**Source** says how to get it.

| Source | Meaning |
|---|---|
| Build | Model it with our Blender scripts |
| Scan | Look for a free scanned model or texture first (Poly Haven, ambientCG and similar), then Build |
| Adapt | Take a free character or clip and change it |
| Record | Free sound recording |
| Draw | 2D picture made for the HUD |

**Priority**

| Priority | Meaning |
|---|---|
| P1 | The first house: what the player sees in the opening |
| P2 | Used by the game today, but still a stand-in or in the wrong style |
| P3 | The town after 100 years |
| P4 | In the design, but the feature isn't in the game yet. Don't make these before the feature is planned. |

**Totals: 197 items.** One item can be several models, for example "3 kinds".

| | Have | Restyle | Stand-in | Missing | Total |
|---|---|---|---|---|---|
| P1 | 28 | 7 | 7 | 21 | 63 |
| P2 | 3 | 11 | 6 | 23 | 43 |
| P3 | 25 | 18 | 0 | 7 | 50 |
| P4 | 0 | 0 | 0 | 41 | 41 |

## 1. First house: rooms

Targets: `House_1_living_room_100_years_closeup.png` for light and colour, and `House_1_living_room_100_years.png` for
the layout of a room. In the game, wall tops are cut cleanly by the cutaway view, and inside doors have four panels.

### Shell

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| H01 | Brick walls, lintels, sills, plinth, roof, balcony | Have | Build | P1 | `Art/Models/StartHouse` |
| H02 | Inside walls: faded green-grey paint, plaster fallen off to brick | Restyle | Scan | P1 | Large, irregular patches as in the image; one paint colour per room kind |
| H03 | Floorboards: grey, warped, a few gaps | Restyle | Scan | P1 | `Floorboards` and `WornBoards` exist; match the image's grey |
| H04 | Stairs | Have | Build | P1 | |
| H05 | Window openings without glass, rotten frame remains | Have | Build | P1 | |
| H06 | Inside double door, four panels, with damaged and broken states | Have | Build | P1 | |
| H07 | Front double door, old planks, with damaged and broken states | Have | Build | P1 | Now original to the house, not survivor-made |
| H08 | Door hardware: handles, hinges, latch, scuffs under the swing | Missing | Build | P1 | The detail step of the door plan |
| H09 | Ceiling remains: hanging laths and plaster edge at the walls | Missing | Build | P3 | Only seen when peeking or at low camera angles |

### Furniture and loot (the player uses these)

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| H10 | Low chest with drawers, three widths, opens | Have | Build | P1 | Compare with the image; surface detail may need a pass |
| H11 | Tall cupboard with padlock, three widths, opens | Have | Build | P1 | As above |
| H12 | Brass key, cash tray | Have | Build | P1 | |
| H13 | **Plank pile**: 3 loose grey boards | Stand-in | Build | P1 | Shown with the canvas pack model today |
| H14 | **Rusted metal box or toolbox** | Stand-in | Scan | P1 | Replaces the canvas pack in rooms without furniture |
| H15 | Knife, as an object in the drawer and in the hand | Have | Build | P1 | In the drawer and in the hand: `HeldKnife`. Leather grip, as in the HUD picture |
| H16 | Pistol (old revolver) | Have | Build | P1 | In the drawer and in the hand: `HeldPistol`; the HUD picture shows a revolver |
| H17 | Bottle and pebble to throw | Stand-in | Scan | P1 | Model ready, not connected: `BottleThrowing`. Made in code today (`LureMesh`); the bottle can share H25 |
| H18 | Bandage roll | Have | Build | P1 | In the drawer, the first-aid case and the hand while treating: `HeldBandage`, `BandageRoll` |
| H19 | Barricade boards on the front door | Have | Build | P1 | |

### Room dressing (only to look at)

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| H20 | Tube television, empty plastic shell | Missing | Scan | P1 | Living room |
| H21 | Small portable radio | Have | Scan | P1 | `RadioValve`, `RadioOld`. Living room, on the chest |
| H22 | Armchair frame, rusted, no fabric | Missing | Build | P1 | Living room |
| H23 | Iron stove with pipe | Missing | Scan | P1 | Living room |
| H24 | Enamel pots and bucket, 3 kinds | Have | Scan | P1 | `PotsEnamel`, `JugsOld`, `BucketsOld`. Living room and kitchen |
| H25 | Glass bottles, 3 kinds, whole and broken | Have | Scan | P1 | `BottlesStanding`, `BottlesFallen`. All rooms |
| H26 | Kitchen sink on a tiled counter | Missing | Build | P1 | Kitchen; ceramic and tile survive |
| H27 | Cooker, enamelled, rusted | Missing | Scan | P1 | Kitchen |
| H28 | Fridge, rusted, door hanging open | Missing | Scan | P1 | Kitchen; gives the war's period at a glance |
| H29 | Table and 2 chairs, one collapsed | Missing | Scan | P1 | Kitchen |
| H30 | Broken crockery, cups, plates | Have | Scan | P1 | `CrockeryBroken`, `CrockeryDusty`. Kitchen |
| H31 | Bed frames, rusted, single and double | Missing | Build | P1 | Bedrooms; springs, no mattress |
| H32 | Bedside table, collapsed | Missing | Build | P1 | Bedrooms |
| H33 | Mirror frame with a few shards | Have | Build | P1 | `MirrorBroken`. Bedroom or hall |
| H34 | Coat hooks and umbrella stand | Have | Build | P1 | `CoatHooks`, `UmbrellaStand`. Hall |
| H35 | Rotary or push-button telephone | Have | Scan | P1 | `TelephoneRotary`. Hall |
| H36 | Washbasin and toilet, cracked | Have | Scan | P3 | `WashbasinCracked` in kitchens; `ToiletCracked` and `BathtubRusted` have no bathroom yet. There is no bathroom in the layout yet |
| H37 | Ceiling lamp, fallen, with cable | Have | Build | P1 | `LampHangingFallen`, `ChandelierFallen`. Any room |
| H38 | Radiator, cast iron, rusted | Missing | Scan | P1 | Under windows |

### Dirt and growth

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| H40 | Fallen plaster and brick bits along walls, 4 clusters | Missing | Build | P1 | Reuse the ruin kit's rubble; keep the middle of the floor clear |
| H41 | Dead leaves along walls and in corners | Restyle | Build | P1 | Leaf litter exists in the ruin kit |
| H42 | Ferns under windows, 2 sizes | Have | Scan | P1 | `FernLarge`, `FernSmall`; outdoors, not yet under windows. `fern_02` texture is in the project |
| H43 | Moss patches on floor, sills and damp walls | Restyle | Scan | P1 | As decals |
| H44 | Ivy over the window sill, 2 pieces | Have | Build | P1 | `StartHouse/Ivy` |
| H45 | Damp stains, rust streaks, dust outlines where furniture stood | Missing | Scan | P1 | As decals |
| H46 | Cobwebs | Missing | Build | P3 | Easily overdone |
| H47 | Dust floating in window light | Missing | Build | P1 | Subtle |

## 2. People

We don't make people from scratch. Take civilians or workers from Microsoft Rocketbox (MIT licence, already our
source), repaint the clothes and add our own gear. **Test one survivor (C01) before starting the others.** Target:
`Survivor_lineup.png`. Expect outfits and silhouettes to match, not faces.

### Survivors

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| C01 | Starting survivor: patched wool jumper, jeans, canvas pack | Restyle | Adapt | P1 | The test character. Military model today. |
| C02 | Early recruit: work shirt, chest rig, wool cap | Restyle | Adapt | P2 | |
| C03 | Organised soldier: matching jacket, webbing | Restyle | Adapt | P2 | |
| C04 | Medic: C03 with a medic bag | Restyle | Adapt | P2 | |
| C05 | Engineer: C03 with a tool belt | Restyle | Adapt | P2 | |
| C06 | 3-4 more bodies and heads | Missing | Adapt | P2 | So a squad isn't made of twins; mix age, build and skin |
| C07 | 3 clothing colour sets per outfit | Missing | Adapt | P2 | Texture changes only |
| C08 | Side marking: armband and shoulder patch, blue and red | Missing | Build | P2 | Must read from above. Whether the rival also dresses differently is open. |
| C09 | Rival soldiers | Restyle | Adapt | P2 | Same outfits with red markings unless decided otherwise |
| C10 | Dark night clothing and camouflage set | Missing | Adapt | P4 | |
| C11 | Heavy protective vest | Missing | Build | P4 | |
| C12 | General | Missing | Adapt | P4 | The role is still open in the design |

### Worn gear

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| C20 | Canvas backpack, small and large | Restyle | Build | P2 | `SearchPack` can be a base |
| C21 | Pouches, webbing, belt, knife sheath | Missing | Build | P2 | |
| C22 | Medic bag | Missing | Build | P2 | |
| C23 | Tool belt with hammer and pliers | Missing | Build | P2 | |
| C24 | Wool cap, field cap, old steel helmet | Missing | Build | P2 | Seen most from above, so these matter |

### Mutants

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| C30 | Mutant, basic | Have | Adapt | P1 | Mixamo Warzombie |
| C31 | 2-3 texture variants of the same mutant | Missing | Adapt | P2 | Cheapest way to avoid identical mutants |
| C32 | Second mutant body | Missing | Adapt | P4 | Only if the design gets more than one type |

## 3. Animation

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| A01 | Soldier idle, walk, run, aim, crouch, reload, takedown | Have | Adapt | P1 | |
| A02 | Prone idle, crawl, crouch to prone and back | Stand-in | Adapt | P1 | Prone uses crouch poses today |
| A03 | Knife thrust, bandaging, searching low, throwing | Stand-in | Adapt | P1 | Borrowed or code-made gestures today |
| A04 | Opening, closing and slamming a door | Missing | Adapt | P1 | |
| A05 | Forcing a cupboard, turning a key | Stand-in | Adapt | P1 | |
| A06 | Hammering boards | Stand-in | Adapt | P2 | Check what the repair clip looks like first |
| A07 | Down and bleeding, crawling, being carried, carrying | Missing | Adapt | P2 | The Mixamo library has an injured pack |
| A08 | Limping and injured walk | Missing | Adapt | P2 | Clips are in `MixamoLibrary`, not in the game |
| A09 | Taking cover, sneaking along cover | Missing | Adapt | P2 | Clips are in `MixamoLibrary`, not in the game |
| A10 | Mutant idle, walk, run, attack, hit, death, turn | Have | Adapt | P1 | |
| A11 | Mutant bashing a door | Missing | Adapt | P1 | |
| A12 | Climbing through a window | Missing | Adapt | P4 | |
| A13 | Dragging or carrying a body | Missing | Adapt | P4 | |
| A14 | Sleeping, sitting, eating, guard duty | Missing | Adapt | P4 | |
| A15 | Using a radio, training, cooking | Missing | Adapt | P4 | |

## 4. Weapons and tools

Late 20th century and older, scratched and repaired. Old rifles are fine: scavengers use what they find.

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| W01 | Rifle | Have | Build | P2 | In the hand and in the cupboard: `HeldRifle`; compare with the wooden rifle in the line-up |
| W02 | Second rifle, 1970s-80s assault type | Missing | Build | P2 | Model ready, not connected: `RifleAssaultOld` (plain wood and steel, needs wear up close). Later, better weapon |
| W03 | Magazines and loose rounds | Missing | Build | P2 | Model ready, not connected: `CartridgesLoose`, `PistolMagazine`, `RifleMagazines`. For reloads and as loot |
| W04 | Hammer, crowbar, saw | Missing | Scan | P2 | Model ready, not connected: `HammerPein`, `HammerWooden`, `CrowbarOld`, `SawOld`. Building, repair, forcing locks |
| W05 | Muzzle flash, tracer, shell case | Stand-in | Build | P2 | Model ready, not connected: `ShellCases`. Muzzle flash is a plain sphere |
| W06 | Hunting or sniper rifle with scope | Missing | Build | P4 | |
| W07 | Machine gun | Missing | Build | P4 | |
| W08 | Rocket launcher and rocket | Missing | Build | P4 | |
| W09 | Hand grenade, smoke grenade, flashbang | Missing | Build | P4 | One body, three looks |
| W10 | Mine | Missing | Build | P4 | |
| W11 | Suppressor, home-made | Missing | Build | P4 | |
| W12 | Binoculars, night-vision set | Missing | Build | P4 | |
| W13 | Field radio with aerial | Missing | Build | P4 | |
| W14 | Pepper spray | Missing | Build | P4 | "Possibly" in the design |

## 5. Bases and fortifications

There is no concept image for a claimed building yet. Make that before the P2 items marked *image first*.

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| B01 | Building barricade at an entrance | Stand-in | Build | P2 | Model ready, not connected: `BarricadeScrap`, `BarricadeBoards`. Plain box today. Reuse H19's boards, plus sandbags and scrap. *Image first.* |
| B02 | Reinforced window: boards, sheet metal, firing slit | Stand-in | Build | P2 | Model ready, not connected: `WindowPlateScrap`, `WindowPlateBoards`. Plain box today. *Image first.* |
| B03 | Roof turret | Restyle | Build | P2 | Should look home-made. Its roof deck is a plain box. *Image first.* |
| B04 | Ownership signs: painted mark, cloth, small flag, blue and red | Missing | Build | P2 | Model ready, not connected: `MarkerClothBlue`, `MarkerClothRed`. Seen close by, as the design asks. *Image first.* |
| B05 | Signs of life: repaired roof patch, curtain, lamp light, chimney smoke | Missing | Build | P2 | Smoke effect exists. *Image first.* |
| B06 | Loot cache | Stand-in | Build | P2 | Model ready, not connected: `SupplyCache`, `CratePile`. Plain box today; can share H14 |
| B07 | Cover: sandbags, rubble wall, overturned table | Stand-in | Build | P2 | Model ready, not connected: `SandbagWall`, `SandbagCorner`, `SandbagLow`. Grey-box material today |
| B08 | Damaged and repaired looks for walls, doors and roofs | Missing | Build | P4 | |
| B09 | Wall breach, with rubble | Missing | Build | P4 | `StartHouse/Breach` can be a base |
| B10 | Camera, alarm bell, microphone | Missing | Build | P4 | 1970s-90s types |
| B11 | Radio room: set, desk, roof aerial, relay mast | Missing | Build | P4 | |
| B12 | Infirmary: beds, drip stand, cabinet | Missing | Scan | P4 | |
| B13 | Armoury: gun rack, ammunition crates | Missing | Build | P4 | |
| B14 | Workshop: bench, tools, generator | Missing | Scan | P4 | |
| B15 | Living quarters: bunks, stove, table, washing place | Missing | Build | P4 | |
| B16 | Kitchen and food store | Missing | Scan | P4 | |
| B17 | Training place: targets, dummies | Missing | Build | P4 | |
| B18 | Drone | Missing | Build | P4 | Hard to fit with a late 20th century war; needs a decision |
| B19 | Anti-aircraft position | Missing | Build | P4 | Only useful if drones stay |

## 6. Town buildings

The intact models exist. The look plan has four levels of decay: Holding, Partly fallen, Roofless and Collapsed. Don't
make every level for every building, because texture memory won't allow it. The work on the House 1 ruin itself is
parked.

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| T01 | House 1 ruin | Have | Build | P3 | Parked by FL; the style example |
| T02 | Corner house | Restyle | Build | P3 | The most common building (56 plots), so do this first |
| T03 | Row houses, 9 types | Restyle | Build | P3 | Start with the most used, `RowHouseMidA` |
| T04 | Townhouse | Restyle | Build | P3 | |
| T05 | Detached home | Restyle | Build | P3 | |
| T06 | Tavern | Restyle | Build | P3 | |
| T07 | Workshop | Restyle | Build | P3 | Still the older, simpler model |
| T08 | School | Restyle | Build | P3 | Still the older, simpler model |
| T09 | Farmhouse | Restyle | Build | P3 | Still the older, simpler model |
| T10 | Church | Restyle | Build | P3 | Still the older, simpler model; the town's landmark |
| T11 | Market hall | Restyle | Build | P3 | Still the older, simpler model |
| T12 | Collapsed house: stumps and overgrown mound, 3 sizes | Missing | Build | P3 | Cheap way to break up rows |
| T13 | Interiors for town houses, in the first house's style | Missing | Build | P4 | Reuses section 1 |
| T14 | Hospital | Missing | Build | P4 | In the design, not in the town plan |
| T15 | Police station | Missing | Build | P4 | As above |
| T16 | Factory | Missing | Build | P4 | As above |
| T17 | Apartment building | Missing | Build | P4 | As above |

## 7. Streets, squares and canal

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| S01 | Street ground: broken cobbles, soil, grass, tracks | Restyle | Scan | P3 | The largest surface in view. Needs the street concept image. |
| S02 | Kerbs and drains, half buried | Restyle | Build | P3 | `StreetDrainSunk` lies along the streets; kerbs are open |
| S03 | Rubble mounds, overgrown, 4 sizes | Have | Build | P3 | `RubbleMoundA` to `D`. |
| S04 | Rusted car shells, 3 types from the 1970s-90s | Have | Scan | P3 | `CarWreckSaloon`, `CarWreckHatchback`, `CarWreckBurnt`, `CarWreckRolled`; also `TractorOld` and loose parts. Strongest sign of the period outdoors |
| S05 | Rusted van or lorry, bus | Have | Scan | P3 | `VanWreck`, `AmbulanceWreck`, `LorryWreck`, `LorryCabDropped`, `BusWreck`. Also good cover |
| S06 | Street lamp, standing and fallen | Have | Build | P3 | `StreetLampLeaning`, `StreetLampFallen`, `StreetLampShort`; the lit lamps are still the old model. |
| S07 | Power poles and loose cables | Have | Build | P3 | `PowerPoleFallen`, `PowerPoleStump`, `ConcretePoleLeaning`. |
| S08 | Road signs, shop signs, faded | Have | Build | P3 | `RoadSignBent`, `RoadSignRound`, `RoadSignFallen`, `ShopSignFallen`, `ShopSignHanging`. No real brands |
| S09 | Telephone box, post box | Have | Build | P3 | `PhoneKioskFrame`, `PostBoxRusted`. |
| S10 | Benches, stone and iron | Have | Build | P3 | `StoneBench` worn in place; `BenchIronOnly`, `BenchTipped`. Wooden slats are gone |
| S11 | Fountain, well, monument | Have | Build | P3 | Worn in place. Dry or full of plants |
| S12 | Gazebo | Have | Build | P3 | Worn in place, bare iron. Iron or stone only |
| S13 | Market stalls, café terrace | Restyle | Build | P3 | `MarketStallFrame`, `TerraceChairsRusted`, `TerraceSetRusted`, `ParasolFrameBent` stand in the town; the café terrace itself is unchanged. Metal frames only; no cloth |
| S14 | Garden walls and fences | Have | Build | P3 | `GardenWall` worn in place; `GardenWallGap`, `GardenWallFallen`, `GateHanging`, `GateFallen`, `ChainLinkSagging`, `ChainLinkFlattened`. Fallen parts; wooden fences are gone |
| S15 | Stone planters, pots | Have | Scan | P3 | `PlanterBroken`, `PotsBroken`. Weeds instead of flowers |
| S16 | Milestone, wayside shrine, town sign | Have | Build | P3 | Worn in place; the milestone is still plain. |
| S17 | Quay walls and steps | Restyle | Build | P3 | Water line, algae, missing stones |
| S18 | Bridge | Restyle | Build | P3 | Not placed in the current town |
| S19 | Rowing boat, usable | Restyle | Build | P3 | Decoration today; the ferry is switched off |
| S20 | Sunken boat | Have | Build | P3 | `BoatSunken`, `BoatBowRibs`, `BargeBowSunken`. |
| S21 | Wall and street decals: leaks, cracks, moss, puddles, stains | Restyle | Scan | P3 | Some are code-made placeholders |
| S22 | Barbed wire, tank traps, old craters | Missing | Build | P3 | Model ready, not connected: `BarbedWireCoil`, `TankTrap`, `SpikeBarrier`; not in the town, pending open question 3. Open: the look plan has no war debris around House 1 |

**Only where people live again.** Crates, barrels, woodpile, handcart, farm cart, washing line, haystack, vegetable
beds, wheat and sheep already exist. They can't have lasted 100 years, so take them off the abandoned streets and use
them at claimed buildings and farms.

## 8. Nature

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| N01 | Large trees: plane, pine, willow | Have | Build | P3 | |
| N02 | Fruit trees, 3 kinds, overgrown | Have | Build | P3 | |
| N03 | Young trees growing through streets and roofs, 3 kinds | Have | Build | P3 | `YoungBirch`, `YoungAsh`, `YoungWillowBush`; in streets and fields, not in roofs. |
| N04 | Dead and fallen trees | Have | Scan | P3 | `TrunkFallen`, `TrunkFallenThin`, `StumpMossy`, `StumpRotten`, `RootsTorn`, `BranchHeap`. |
| N05 | Tall grass, for streets and squares | Restyle | Scan | P3 | `grass_medium_02` is in the project |
| N06 | Shrubs, brambles, nettles | Have | Scan | P3 | `NettlesA`, `NettlesB`, `ShrubDryA` to `C`. Shrub model and bramble leaves exist |
| N07 | Wildflowers, white and small | Have | Build | P3 | `FlowersWhite`, `FlowersPale`. As around the room in the image |
| N08 | Ivy for walls | Have | Build | P3 | Parked by FL with the House 1 ruin |
| N09 | Reeds, lily pads, algae | Have | Build | P3 | `ReedBedA`, `ReedBedB`, `AlgaeMat` in the canal; the pond is unchanged. Algae is missing |
| N10 | Rocks | Have | Scan | P3 | |
| N11 | Birds: crows and pigeons, sitting and flying | Restyle | Adapt | P3 | Sitting ones are on roofs and chimneys (`CrowSitting`, `PigeonSitting` and others); flying ones are missing. Crow sounds exist |
| N12 | Rats | Missing | Adapt | P4 | |

## 9. Light, weather and effects

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| E01 | Grey overcast daylight as the game's default | Have | Build | P1 | `ashenOvercast` exists; the game picks a random preset today |
| E02 | Dust from bullet hits, by surface | Restyle | Build | P2 | One general dust effect today |
| E03 | Wood splinters when a door is hit or breaks | Missing | Build | P1 | |
| E04 | Dust and drops of plaster when a door slams | Missing | Build | P1 | |
| E05 | Blood: small hit effect and floor stain | Missing | Build | P2 | How much is a taste decision |
| E06 | Haze, floating seeds, falling leaves | Missing | Build | P3 | |
| E07 | Rain, wet ground | Missing | Build | P4 | |
| E08 | Night light, lanterns, torches | Missing | Build | P4 | Comes with the day-night cycle |
| E09 | Explosion, smoke cloud, flash | Missing | Build | P4 | Comes with the grenades |
| E10 | Fire and burn marks | Missing | Build | P4 | |

## 10. Sound

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| V01 | Doors, drawers, cupboards, locks, boards | Have | Record | P1 | |
| V02 | Footsteps indoors, outdoors, mutant | Have | Record | P1 | |
| V03 | Footsteps on rubble and leaves, creaking boards | Missing | Record | P1 | Useful for stealth |
| V04 | Mutant growl, alert, attack, hurt, death | Have | Record | P1 | |
| V05 | Guns, reloads, bullet hits, melee | Have | Record | P2 | |
| V06 | Survivor hurt and death | Have | Record | P2 | |
| V07 | Survivor voice lines: orders, spotted, injured | Missing | Record | P2 | Language and style to decide |
| V08 | Indoor background: drips, wood settling, muffled wind | Missing | Record | P1 | FL removed the old wind loop, so keep it subtle |
| V09 | Outdoor background: birds, leaves, water | Restyle | Record | P3 | Only crows and distant noises today |
| V10 | Barricade, turret and repair | Restyle | Record | P2 | Hammer and turret sounds exist |
| V11 | Interface clicks, claim, victory, defeat | Have | Record | P2 | |
| V12 | Music: opening, exploring, fighting, victory, defeat | Missing | Record | P2 | Whether the game has music is undecided |
| V13 | Radio, alarm, generator, explosions | Missing | Record | P4 | |

## 11. HUD pictures

| ID | Asset | Status | Source | Priority | Notes |
|---|---|---|---|---|---|
| U01 | Command, stance and stealth icons | Have | Draw | P1 | `StreamingAssets/Hud/Icons` |
| U02 | Knife, revolver and rifle pictures | Have | Draw | P1 | The new models should match them |
| U03 | Pictures for found items: key, cash, bandage, bottle, planks | Restyle | Draw | P1 | Icons exist for bandage, bottle and planks |
| U04 | Survivor portraits, one per head | Restyle | Draw | P2 | One scout picture today; render from C01-C06 |
| U05 | Skill icons: assault, marksmanship, medical, recon, engineering | Missing | Draw | P2 | |
| U06 | Building and fortification icons | Missing | Draw | P2 | |
| U07 | Compass map frame and symbols, score strip | Missing | Draw | P2 | Designed in `design/hud`, not built |
| U08 | Main menu background, logo, loading picture | Missing | Draw | P2 | |
| U09 | Icons for grenades, radio, cameras, rooms and upgrades | Missing | Draw | P4 | |

## Order of work

1. **Living room, complete.** H02, H03, H13, H14, H20-H25, H40-H45. Then compare the game with the close-up image.
2. **One test survivor.** C01 with C20. This decides whether the plan for people works.
3. **Rest of the first house.** Kitchen, bedroom, hall, then hand items, animations, effects and sounds marked P1.
4. **Stand-ins in the current game.** Concept image of a claimed building, then B01-B07, C02-C09 and W01-W05.
5. **The town.** Concept image of a street, then ground, corner house, cars, nature, and the other buildings.
6. **P4**, each together with its feature.

## Open questions

1. Does the rival only get red markings, or other clothes too?
2. Do drones stay in the design, given a late 20th century war?
3. Is there war debris in the streets? The look plan says none around House 1.
4. Does the game get music and spoken lines, and in which language?
5. Is there more than one kind of mutant?
