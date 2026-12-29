# Collaboration Notes

Scratchpad for Ci and FL: heads-ups, shared-file changes, questions and handovers.

- Newest entries go at the top. Start each with the date and author: `### 2026-11-26 · FL (two-layer fog of war)

**@Ci: `World.prefab` regenerated (rerun `Build World Prefab`, don't merge YAML).**
- The fog decal is gone (auto exposure brightened it and it skipped water). `FogOverlay` now adds a full-screen custom pass after post processing (`Art/Shaders/FogOfWar.shader`, `World/FogOfWar.mat` via `HdrpMaterials.CreateFogOfWarScreen`). `HdrpMaterials.CreateAlbedoDecal` and `FogDecal*.asset` are removed.
- Unseen cells are black (nothing shows). Explored cells out of view are in shadow: the map shows dimmed and `FogHideable` hides enemies and loot there.

### 2026-11-19 · FL`.
- Tag who must act: **@Ci**, **@FL** or **@both**.
- When something is handled, mark it ~~struck through~~ or delete it. Lasting decisions belong in `docs/` or `CLAUDE.md`, not here.

---

### 2026-12-29 · FL via Claude (mutants stay out of windows, branch `feature/city-redo`)

- **Mutants no longer climb through windows** or bash them (FL): `climberShare` in `Pharmacy.json` is 0, was 0.34. They come through the doors only. Soldiers still climb. The tutorial and the window hint say so.

### 2026-12-28 · FL via Claude (city redo: one full block of ruins, branch `feature/city-redo`)

**@Ci: `World.prefab` lists 14 ruined houses now (`Stilargo → Rebuild Street Ruins`; rebuild, don't merge YAML). FL approved the plan: `docs/city-visual-upgrade-plan.md`, section 8. Please leave the buildings, quays and church between east 112-198 and north 48-178 to this branch.**
- All 13 houses of the block on the south quay (east 118-142, north 48-92) are ruins, and so are the corner houses 71 and 80. Seven designs with a mirror image each: `Tools/Art/build_ruined_street_houses.py`, layouts in `ruined_street_designs.py`. It builds into `Builds/`; `--publish` copies into the project.
- New `RuinedHouses.json`: the areas where houses stand as ruins. A house there becomes one when a ruin fits its plot, style and storeys; houses of one size get the fitting designs in turn (`RuinDealer`). The map, storeys, claims and garrisons stay as they were.
- New Core: `RuinKind`, `RuinDealer`, `StreetCorner`, `FreeCorner`, `RuinedHousesSettings`. `CityPlan` and `GameConfig` have `WithRuinedHouses`.
- **Roofs:** `CitySpawner.WholeRoofs` leaves the ruins out. Use it for anything that belongs on tiles (moss, nests, climbers over the eaves). `Roofs` still has every roof, for turrets.
- **Soldiers on a ruin's roof:** only the visible body moves to the tiles or floor there (`RooftopBody`); the unit keeps its slot's height for sight and shooting.
- `HouseMeshLods` looks into houses with open rooms from more sides, on all cores, and weeds no longer hide what is behind them.
- Texture memory went from 2,997 to 3,544 MB; frame times stayed within 0.5 ms.
- **The land outside the map is always black** (FL), also with the fog of war off: the fog is only about ground that can be explored. The sky shows while the fog is off. The distant hills are switched off (`Skyline.json`): painted black they floated above the horizon. `FogOverlay.ShowOutside` lifts it for the `RemainsYard` tour, which lays its props out there.
- **Seen once, not caused by this:** at `blueHour` one street lamp lit only wedges of the street for a whole run (`block_after1_dusk`), and was fine in the next.

### 2026-12-28 · FL via Claude (pharmacy across the canal, branch `feature/squad-controls`)

- **The pharmacy now stands on the south bank** and the rowing boat is the only way there. Left-click the boat: everyone selected walks to it, it leaves when they are all there, and it stays on the other side for the way back. Mutants can't use it. Right-clicking the other bank does not cross.
- Only in the scenario: `Town.json` still has no ferry landings. `Pharmacy.json` has a new `crossing` part; `way.patrolCount` now counts per bank (2, was 3 in all) and `companionSecondsPerStage` went from 240 to 290 for the longer trip.
- **Contracts:** `FerrySettings.IsOnRequest` opens a ferry only for who asked (`Core/Boats/BoatCrossing`, `IBoat`). `Canal.AreOnSameBank` became `LiesBetween`, `PharmacyReport.WithWays` became `WithWay`, `CitySpawner` has `Ferry` and `Ways`, and `PharmacyMilestone` gained `CanalCrossed` and `CanalCrossedBack`.
- Remains and wild trees stay clear of the boat's landings, so a few near them moved.
- **Taking the boat is animated** (`Core/Boats/BoatTrip`, `Gameplay/City/BoatCrew`): down the quay steps, over the bow, sit, and the one in the middle rows. The street and the NavMesh are left open over those steps. `IOffMeshCrossing` gained `RideOf`. `BoatGangway` holds the measures of the boat and the steps: change it together with `build_rowing_boat.py` or `build_quay.py`.
- **Several soldiers in one boat:** each has their own place at the landing (`IBoat.WaitingPlace`) and their own NavMesh link, because two sent to one spot kept each other from arriving. The boat waits up to 4 s for everyone who was sent.
- **Start anywhere in the scenario:** `Tools/PlayTest.cmd` is a menu, `-start <place> -soldiers <1-3>` does the same (`StartPlace`), and `start` in `Pharmacy.json` is what a plain start of the exe does. That is the house with one soldier.
- **No cover at the steps:** `CoverPointGenerator.Generate` takes the places where the street is cut away (`CitySpawner.QuaySteps`), so no cover stones hang over them and nobody takes cover there.
- **Changed assets:** the `RowingBoat` model and prefab (a floor, higher seats, loose oars, wood that no longer slides over a moving boat; `Stilargo → Rebuild Rowing Boat`), and a `Sit` state in `UnitAnimator.controller` (`Stilargo → Rebuild Soldier Animations`). Blender models can have loose parts now (`canal_kit.Parts`).
- **The medicine lies in plain sight** under a light in the storeroom, whose door says what it is, and finding it opens a popup. `KnifeFoundNotice` and `KnifeFoundPopup` became `ImportantFindNotice` and `ImportantFindPopup` for that (`HudContent.WithImportantFinds`).
- The tours `PharmacyWay`, `PharmacyBuilding` and `PharmacyDoorstep` look at the new places. No scene or settings change.

### 2026-12-26 · FL via Claude (squad controls and compass, branch `feature/squad-controls`)

- **A squad takes the same clicks as one soldier.** Doors, planks, searching, peeking, carrying and takedowns: the nearest selected soldier who can does it (`SquadChoice`). Everyone selected climbs a clicked window, runs through a slammed door, takes the stairs and follows weapon, reload, bandage and strike buttons.
- **Windows on the way:** a soldier sent into or out of a house climbs through a window when that is shorter than the door, or the doors are locked or barricaded. `soldierDetourMetres` in `Pharmacy.json` `windows` is how much further they would rather walk to a door.
- **Contracts:** `DoorSlamming.RunThrough` takes several soldiers, `ITutorialFacts` lost its two directions, and `DoorRoute` now searches through `CrossingRoute`.
- **Guns before fists:** a soldier with rounds left draws a gun when a mutant gets within reach. Fists and knife only without rounds, or on the strike button.
- **Compass** in the upper right corner; the pharmacy goal gives a fixed direction ("65 m north").
- No scene, prefab or settings change.

### 2026-12-25 · FL via Claude (Story difficulty, branch `feature/story-difficulty`)

- **Story** (god mode) comes before Easy in the Esc settings. New `Difficulty.json` switches: `isPlayerInvulnerable` (nothing hurts the player's soldiers, in every match) and `isCompanionStable` (scenario: the companion doesn't get worse). Houses can still be damaged, and a territory match can still be lost.
- God mode counts as soon as Story is picked (2026-12-26); its other numbers, and switching god mode off again after starting on Story, wait for a restart.
- No scene, prefab or settings change.

### 2026-12-25 · FL via Claude (parallel import, branch `feature/parallel-import`)

- **@Ci: ProjectSettings changed.** Parallel import is on (`EditorSettings.asset`, `m_RefreshImportMode: 1`): Unity imports models and textures in several processes at once instead of one by one. Pull this before opening Unity on the new `main`, which imports all town models again.

### 2026-12-25 · FL via Claude (frame rate on Low, branch `feature/low-preset-speed`)

- **Fog of war:** a refresh is now spread over several frames (`fogMillisecondsPerFrame` in `Vision.json`) and shows all at once when it ends. Done in one go it held up every fifth frame. `VisibilityGrid.Refresh()` still does a whole one; `BeginRefresh`/`ContinueRefresh` do it in parts.
- **Contract:** `IFogView` has a new `Version` that goes up when the picture changes; the overlay only repaints then.
- **`Graphics.json`:** `meshDetailErrorPixels` moved from the top of the file into each preset's `quality`, next to the new `plantDistancePercent`; Low ends grass and ivy sooner. Keep mesh detail at 4: at 10, houses lost their walls from 45 m.
- **Houses:** their lighter levels leave out what doesn't show from outside (`HouseMeshLods`, `OutsideFaces`) instead of Unity's simplifier, which dropped walls from 120 m and window backs much sooner. **@both After pulling this, Unity imports all town models again: about 10 minutes, once.**
- **Fog hides more than the picture:** nothing beyond the farthest explored ground is drawn (`FogHorizonView`, `isViewEndedAtFog` in `Vision.json`), and water nobody has explored counts as out of view (`ShownWater`). Something new that is drawn on top of the fog must keep itself in view there, as the sound waves do. With automatic exposure (the daylight presets) the view stays whole, because the hidden town counts for the brightness.
- **`Shadows.json`:** `lowQualityCascades` and `lowQualityDistanceMetres` limit the sun's shadows on low shadow quality.
- **`Wind.json`:** plants further from the camera than `swayReachMetres` stand still. The canal no longer mirrors grass.
- **Sound:** the ways to the player's ears are traced in the background (`PlayerEars.KeepUp`, `tracingMillisecondsPerFrame` in `SoundWaves.json`). One trace took over 30 ms and ran in the frame of a footstep. A sound too far off for its own `audibleMetres` is not traced.

### 2026-12-25 · FL via Claude (testing in proportion)

- **@Ci: `CLAUDE.md` has a new section, "Test what the change can break".** Checks now follow the change: a feature's own tests while coding, all tests and one build at the end of a step, and a photo tour only when the change is visible or costs frame time. The `photo-tour` and `unity-tests` agents can run a selection.
### 2026-12-25 · FL via Claude (prone animations, branch `feature/prone-animations`)

- **@both `UnitAnimator.controller` has new states** (`ProneGetDown`, `ProneGetUp`, `ProneIdle`, `ProneCrawl`, `ProneIdleUnarmed`, `ProneCrawlUnarmed`, parameter `ProneProgress`). Rebuild it with **Stilargo → Rebuild Soldier Animations**, don't merge the YAML. `feature/starting-survivor` changes the same controller. No scene, prefab or settings change.
- Lying soldiers play no upper-body gestures (reload, bandage, hit): those were made for someone upright.
### 2026-12-25 · FL via Claude (photo mode, branch `feature/photo-mode`)

- **P** or Esc → Photo mode: the HUD and the map markers go, the game stands still and only a foldable lighting menu stays. Fog of war follows its switch on the settings page.
- **New markers drawn in the world** (rings, paths, plates) go on `WorldMarkers.Layer` (layer 8, unnamed, so no TagManager change); markers drawn by a custom pass implement `IMarkerDisplay` and are listed in `HudInstaller`.
- **Contracts:** `IPlayerInput` adds `WasPhotoModePressedThisFrame`; `GameContext.PlayerInput` is now a `PhotoModeInput` that holds back orders in photo mode, and `GameContext.PhotoMode` is new. `Hud.json` adds `photoModeTabSeconds`. No scene, prefab, volume profile or ProjectSettings change.

### 2026-12-25 · FL via Claude (overgrowth, water, mist and dawn; plan in `docs/atmosphere-plan.md`)

- **@both Nature has taken over the town.** New Core planners in `Core/City/Growth`, each with its own config: `Woodland.json` (self-sown ash and birch on open plots, a birch along some streets), `Climbers.json` (Boston ivy on ordinary houses), `Meadow.json` (tall grass wherever the ground is green). `isEnabled: false` turns one off. Grass is only for the eye: it hides nobody and blocks no path.
- **Leaves dissolve round units the player can see** (`SeeThroughCrowns`, `Art/Shaders/SeeThroughCrowns.hlsl`; `seeThroughRadiusMetres` in `Woodland.json`). A unit hidden by the fog of war never makes a hole.
- **Grass and climbers are no game objects.** `PlantBatches` draws them per 16 m square (`Graphics.RenderMeshInstanced`), with a coarser mesh further away. Their meshes and materials are in `World/Growth`, listed in `GrowthCatalogue`.
- **After changing a plant model or colour:** `Stilargo → Rebuild All Growth` (batch: `Stilargo.Editor.World.GrowthAssets.RebuildAll`, about 12 minutes). Models come from `build_trees.py`, `build_climber_patches.py` and `build_meadow.py`.
- **Building prefabs carry a `WallProfile`** (where the bare wall is), baked together with the roof profile by `CanalTownModelAssets.BakeBuilding`. Rebuild buildings only through it: a prefab without its roof profile stops the game from loading (`BuildingPrefabTests`).
- **`World.prefab` changed:** five new `PropKind`s at the end of the list (ash and birch trees, `PlaneFallen`). Umbrella pines are no longer planted.
- **Shaders:** `LeafFlutter` also moves plants without wind colours (reeds, weeds); `WeatheredSurface` gives the canal shallows, wind patches and duckweed (`canalDuckweedShare`, `canalShallowsMetres` in `Water.json`).
- **Light:** `Mist.json` (mist over the canal, dust in walkable houses), `CloudShadows.json`, `litAirMetres` and `litAirForwardScatter` per evening preset in `Lighting.json`, and a new preset `dawn` with low sun. Matches still start at `blueHour`. The evening's volumetric fog runs at 128 slices with reprojection, or thin mist shows rings.
- **Air:** `AirLife.json` (falling leaves, moths round lamps, a flock of birds).
- **Every match:** lawn, leaf, moss and kerb colours are lighter. They reflected 3 to 8 % of the light and turned black in the evening; keep new plants at a mean linear luminance of 0.12 to 0.20.
- `CanalBuilder.LengthMetres` is now the whole canal from map edge to map edge, so reeds and boats in `Remains.json` also lie on its outer stretches.
- Photo tours `Nature` and `NatureDawn` hold the fixed cameras.

### 2026-12-24 · FL via Claude (HUD font)

- `HudFont` now puts every HUD character (`Core/Hud/HudCharacters`) in the font atlas at startup; letters added during play sometimes came out garbled. A HUD text with a character outside that list: add it there.
- `Stilargo.Tests.EditMode.asmdef` now references `Stilargo.UI`, which shows its internals to the tests (`Scripts/UI/AssemblyInfo.cs`).

### 2026-12-24 · FL via Claude (post-apocalyptic props, branch `feature/post-apocalyptic-assets`)

- **@both A large set of worn props ("remains")** lies about the town: rubble, wrecks, scrap, plants, camps. `Remains.json` says what lies where and how often; `isEnabled: false` turns it off. Core `RemainsPlanner` picks the spots from the town's seed.
- **Adding a prop:** put its FBX in `Art/Models/Remains/<Package>/` (from a `Tools/Art/build_remains_*.py` script), run `Stilargo → Rebuild Remains` (batch: `Stilargo.Editor.World.Remains.RemainsAssets.Rebuild`) and name it in `Remains.json`, or in `RoomDressing.json` for indoors. Prefabs are listed in `World/Remains/Resources/RemainsCatalogue.asset`, so `World.prefab` doesn't change.
- In `Remains.json`, `spacingMetres` keeps a group's own pieces apart and `radiusMetres` is the room one takes up towards other groups. Groups are placed in order: large ones first.
- **Every match:** rooms have more props, also out on the floor (`"place": "Floor"` in `RoomDressing.json`, `PropPlace.Floor`). Solid ones still leave every room reachable; floor holes need free floor, so keep upstairs rooms light.
- Large remains (`isBlocking`) cut their footprint out of the finished NavMesh with a `NavMeshObstacle`. They are no cover yet, and don't block sight.
- **Every match:** garden wall, fountain, well, monument, stone bench, milestone, wayside shrine, town sign and gazebo are worn down in place (same names and prefabs). After a rebuild of their models run `Stilargo → Rebuild Worn Props`. They use `World/RemainsMaterials`, not the town's materials.
- Shared Blender kit for this: `kit/remains.py` (run), `kit/aged_scan.py` (ageing recipes for scans), `kit/bent_sheet.py`, `kit/swept_tube.py`, `kit/foot_bank.py`, `kit/stone_ruin.py`, `kit/slot_merge.py` (fewer material slots). The ageing steps moved there from `room_prop_sheets.py`.
- Raw downloads (Poly Haven, CC0; list in `Tools/Art/remains_sources.csv`) go to `Tools/Art/Sources/`, which git now ignores: fetch them again with `fetch_cc0_models.py` before rebuilding a scanned prop.
- Photo tour `RemainsYard` (`isRemainsYardShown`) lays every prop out in rows south of the map; `RemainsTown` shows house fronts, a meadow and the canal bank.
- War debris (barbed wire, tank traps) and sandbags are built but not placed in the town.
- `Remains.json` places: `HouseFront`, `StreetSide`, `OpenGround`, `CanalBank` (in the water), `Quayside`, `Roof` (along the ridges) and `Chimney`. Optional keys: `lengthMetres` (only where the street edge runs straight that far, for the bus) and `uses` (only on those plots, e.g. `["Field", "Meadow"]`).
- The quay's large pieces block walking. If bridges or ferries come back in `Town.json`, keep `Quayside` off their landings.
- After rebuilding a few models use `Stilargo → Rebuild Changed Remains` (batch: `RemainsAssets.RebuildChanged`); after a pull or a change of looks use the full rebuild.
- **@Ci Weapons in the hand:** soldiers now hold models instead of code-made shapes: rifle, pistol, knife, and a bandage while treating a wound (`Units/Resources/Held`, from `Tools/Art/build_held_items.py`; rebuild with `Stilargo.Editor.Units.HeldItemAssets.Build`). `SidearmMesh.cs` is gone. This touched `Rifle.prefab`, `Military_*.prefab`, `WeaponHold.cs` and `CombatInstaller.cs`; `feature/starting-survivor` also changes `CombatInstaller.cs`, so expect a merge there.
- Searched drawers show what was found (bandage, knife, pistol), and the first-aid case is the worn one.
- Photo tours `GearRifle`, `GearPistol`, `GearKnife` and `GearBandage` show a soldier holding each. With `isRemainsYardShown` the player log lists where every piece lies ("Remains spot …").

### 2026-12-24 · FL via Claude (Pharmacy scenario, branch `feature/pharmacy-scenario`)

- **@both The game now starts in the Pharmacy scenario** (`docs/pharmacy-scenario-plan.md`). `Pharmacy.json` `isEnabled: false` brings the normal match back. AI vs AI and photo tours (unless a tour sets `isPharmacyScenario`) always play the normal match.
- In the scenario there is no rival, hill, match clock or territory: `HillRivalInstaller` starts `PharmacyScenario` instead of `MatchLoop`, and `RetireRivals` takes the rival soldiers out. Win and lose go through the new `IMatchDecision` (`MatchReferee` or `PharmacyRun`).
- **Every match:** a bandage now also treats the wounded arm or leg (`SoldierVitals.Treat`). A soldier below the injured threshold is only wounded by damage, no longer while healing.
- Doors can be locked (`Door.Lock`, key or force; `Doors.json` `forceLockSeconds`, `forceLockNoiseMetres`). Containers can hold a key to another room's cupboard or to a door.
- **Second walkable house:** `WorldInstaller.Houses` lists them (start house first); `Doors` spans both. `FogOfWar.shader` now has two house slots, so a third house throws. `VisibilityGrid.Interior` still means the start house.
- **Flashlight:** new `flashlight…`, `soldierGlow…` and `darkHouse…` keys in `Lighting.json` (only used in the scenario). While the view is inside, a runtime volume (priority 960) dims the sky light. New prefab `Units/Resources/Flashlight.prefab` from `Stilargo → Build Flashlight Prefab`.
- Bodies of silently killed or knocked-out mutants stay, can be carried and hidden (`Mutants.json` `bodies`), in the scenario only.
- **Every match:** a soldier with a leg wound limps (Mixamo clips `InjuredWalk`, `InjuredRun`, `InjuredIdle`). `UnitAnimator.controller` is regenerated with the states `Limp`, `LimpIdle` and `Climb` (**Stilargo → Rebuild Soldier Animations**; don't merge the YAML). `SoldierClimb.anim` is made by `ClimbClipAsset`.
- **Every match:** lines of sight that pass a walkable house by are no longer checked against its walls (`InteriorSight`), which made the fog slow outdoors. The sight cone of a mutant that is already chasing is hidden.
- **Every match:** `StartHouse.json` `openSeconds` is now `drawerOpenSeconds` (0.7) and `cupboardOpenSeconds` (1.1). The four recordings in `Audio/Furniture` for drawers and cupboards are trimmed to those times.
- **Every match:** peeking also works round open doorways and the outside corners of a walkable house. `DoorPeeking` is now `Peeking`, on any `IPeekPlace`; its key and texts moved from `DoorMenu` to `PeekMenu`.
- Windows, scenario only: mutants can break in, soldiers can board them up, climb through and peek past. NavMesh areas 3 (mutants) and 4 (soldiers) are taken by window links; area 2 is the ferry.
- Tutorial hints under the goal line, scenario only (`Core/Scenarios/Tutorial`, `Pharmacy.json` `tutorial`). If a key, a click or a button's name changes, change its hint in `PharmacyTutorial` too.
- **Every match:** a mutant that investigates a noise turns and looks round away from the nearest soldier (`AvertedLook`, `MutantWanderer`).
- **Difficulty** Easy/Normal/Hard in the Esc settings (`Difficulty.json`, `Core/Difficulties`): multiplies mutant and scenario numbers in every match. Normal changes nothing. Separate from the red and blue AI difficulty.
- **Every match:** mutants stay distracted for 20 s instead of 10 (`Mutants.json` `searchSeconds`), and sounds out of earshot are no longer traced (`PlayerEars`).
- New key **L** switches the flashlight (`IPlayerInput.WasLightTogglePressedThisFrame`). In the scenario mutants notice it.
- Scenario only: thickets between the houses block sight (`ThicketSightBlocker`) and the NavMesh; patrols, notes and extra finds in `Pharmacy.json`.
- `Stilargo.exe -playtest <folder>` plays the scenario by itself, for finding faults (`ScenarioPlaytest`; see the plan).
- `Lighting.json` has new `findGlow…` keys: the light over the bandages in the scenario.
- No scene or `World.prefab` changes.
- New shader `Art/Shaders/Resources/SightCone.shader`: faint cones on the floor showing what nearby mutants see, scenario only. Settings in `SightCones.json`.

### 2026-12-23 · FL via Claude (start house walls after a hundred years, branch `feature/improve_iter_2`)

- **@Ci: `World.prefab` regenerated** (`Stilargo → Rebuild Start House Shell`; don't merge the YAML). All wall models of the start house are replaced; replaces the calm/broken/corner walls of 22 December below.
- Outside is bare old brick, no plaster. Inside, sheets of grey plaster run on over several wall models; the rules are in `docs/start-house-model-contract.md`. Walls under the fallen roof have crumbled tops (`StartHouseShell.OpenRoof` must match `StartHouseRoof.fbx`).
- New `StartHouseWear.json`: how much plaster is left, how long the sheets are, how many water stains hang on the facade. The room paints in `RoomDressing.json` are now greys.
- Holes through walls and upper floors count (`HouseHoles`): sight, shots and sound go through, and units walk round holes upstairs. Nobody can pass a wall hole. Where a wall model is open is listed in `WallHoleShape`, which must match the Blender models. `wallHoleShare` and `floorHoleShare` set how many there are.

### 2026-12-22 · FL via Claude (start house wall damage, branch `feature/improve_iter_1`)

- **@Ci: `World.prefab` regenerated again** (`Stilargo → Rebuild Start House Shell`; don't merge the YAML).
- Walls are now calm or broken instead of patched everywhere. `WallWearPlan` (Core) picks the spots: two house corners, at most one loss per 7 m of outer or 5 m of inner wall. 33 wall models rebuilt, 20 new; the rules are in `docs/start-house-model-contract.md`.
- `StartHouseShell` holds its walls in `WornWalls` (calm, broken, corner); `_upperBreach` and the `_innerHeaders` array are gone.

### 2026-12-22 · FL via Claude (fog of war with DLSS on, branch `feature/improve_iter_1`)

- Fixed black shapes in the wrong place whenever an upscaler was on. `FogOfWar.shader` now finds depth with HDRP's `CustomPassLoadCameraDepth`; `_DepthScale` is gone from the fog. Don't read `DynamicResolutionHandler.instance.GetCurrentScale()` in `Update`: outside rendering it always returns 1.
- New photo tour `StartHouseFogLow` keeps the fog on. The other house tours lift it, so they can't show fog faults.

### 2026-12-22 · FL via Claude (first house dressed and rebuilt, branch `feature/improve_iter_1`)

**@Ci: `World.prefab` regenerated (`Stilargo → Rebuild First House` does only the house; don't merge the YAML).**
- Walls of the start house are built from true-length models (`ModuleSet`, `WallModules`) instead of one stretched panel; `WallPanelSet` is gone. Layout, NavMesh boxes, doors, furniture and search spots are unchanged.
- **Large props block walking.** New `RoomDressing.json` sets each room kind's paint, props, litter and window light. Props never stand in doorways, by stairs or where people search.
- **Every match is now overcast:** `Lighting.json` `presetName` is `ashenOvercast` (was `random`), with new values. Set it back to `random` for the old behaviour.
- The paving round the house is now meadow. Street trees within `StartHouse.json` `treeClearanceMetres` (9) of the house are left out.
- Photo tours: new `startHouseView` (`asPlayed`, `closed`, `ground`, `upper`) and tours `StartHouseClosed`, `StartHouseRooms`, `StartHouseUpper`.
- `SurfaceTextures` imports every set at up to 4096 px (was 2048 except for baked sheets). Only the new 4K wood and plaster sets are larger than 2048.
- The EditMode test assembly references the HDRP and render-pipeline core runtimes.
- Town materials are unchanged: the house has its own set in `World/StartHouseMaterials` (`StartHouseLooks`).

### 2026-12-22 · FL via Claude (GPU optimization for 60 fps at 4K, branch `feature/improve_iter_1`)

**@Ci: `PhotorealVolumeProfile.asset` changed (rerun `Stilargo → Apply Photoreal Rendering Settings`, don't merge the YAML). No scene or prefab changes.**
- Measured per render pass at 4K on an RTX 4070. Screen-space GI at full resolution took 20-36 ms a frame at 100 % render scale. It now traces at half resolution with the same 128 steps and both denoiser passes.
- Volume profile: SSGI half resolution, SSAO quality Medium (half resolution), HDRP's default motion blur off.
- `Graphics.json`: new `meshDetailErrorPixels` (4; `Core/Rendering/MeshDetail`, drives `QualitySettings.meshLodThreshold`, relative to the render scale). The High preset now renders at 58 % (was 67 %) with 2048 px sun shadow maps (was 4096); Ultra keeps 100 % and 4096.
- Result with the High preset at 4K: 12-15 ms (65-85 fps) in the usual views, 19 ms (52 fps) at a low tilt over the town. Ultra: 27-38 ms.
- `Vegetation.json`: new `doFieldsCastShadows` (false). The wheat's shadows cost up to 2.7 ms a frame. `FieldDressing` takes the `VegetationSettings`.
- **Measuring:** `Stilargo → Build Performance Player` builds a development player to `Builds/Performance`; its photo tours log GPU milliseconds per render pass. Tour files have a new `graphicsPresetName`, so times don't depend on the player's own graphics choices. Tours: `Tools/PhotoTours/PerformanceHigh.json` and `PerformanceUltra.json`.

### 2026-12-22 · FL via Claude (plane tree with separate leaves that flutter, branch `feature/improve_iter_1`)

- **@both** New shader `Art/Shaders/LeafFlutter.shader`: a trimmed copy of HDRP 17.7.0's Lit with the leaf movement in `LeafFlutter.hlsl`. After an HDRP upgrade, take the same passes from the new `Lit.shader` again. Materials only through `HdrpMaterials.MakeFluttering`. `Wind.json` has new `leafFlutterCentimetres` and `leafFlutterPeriodSeconds`.
- Pilot: only `PlaneTree` has the new leaves (slot `PlaneLeafCard`, atlas `plane_leaf_cards`). Its mesh holds twig cards for close by and bough cards for a distance; `TreeCards` shows one set per Mesh LOD. `MeshLodImportRule` is version 15, so Unity re-imports the models once.
- Street, park, market and plaza trees get their own heading and size from `TreePlanter`/`TreeVariation` (`Vegetation.json` `treeSizeVariation`). New tour `Tools/PhotoTours/Trees.json`.

### 2026-12-21 · FL via Claude (zombies walk, faster crouch, branch `feature/improve_iter_1`)

- **@both** Mutants no longer run: `MutantPose.Run` is removed and `Mutants.json` `moveSpeedMetresPerSecond` is 1.2 (was 3.2). `Combat.json` `crouchSpeedMultiplier` is 0.75 (was 0.65). The unused `Run` state left in `MutantAnimator.controller` is harmless. No scene, prefab or settings changes.

### 2026-12-21 · FL via Claude (takedown button, pack size, branch `feature/improve_iter_1`)

- **@both** **Contracts:** `IUnitOrders` has a new `OrdersGiven` (counts moves and stops) so a standing task can tell it was overridden. New `Core/Combat/TakedownPursuit`; pointing at a calm mutant with the knife equipped shows a Takedown button.
- `Combat.json`: `packSlots` is 6 (was 3); new `takedownStandOffMetres` and `takedownGiveUpSeconds`. No scene, prefab or settings changes.

### 2026-12-21 · FL via Claude (peek camera, find popups, branch `feature/improve_iter_1`)

- **@both** Peek WASD now follows the held camera (`PeekView.GroundDirectionOf`); S straightens the view. The camera flies into and out of the peek over `Doors.json` `peekCameraMoveSeconds` (0.7); `RtsCameraRig.HoldMoveSeconds`, and `Release` now eases back instead of snapping.
- Searches announce what they find: `HouseSearch.ItemsFound` (new `FoundKind`/`FoundItem`) feeds small icon popups in `RoomSearchPanel` (`FindNotices`, `Hud.json` `maxFindNotices`). The knife keeps its big popup. The old findings text line (`RoomSearchMenu.FindingsText`) is gone. No scene, prefab or settings changes.

### 2026-12-21 · FL via Claude (start-house facade: ground vs upper storey, branch `feature/improve_iter_1`)

**@Ci: `World.prefab` regenerated with `Stilargo → Rebuild Start House Shell` (regenerate, don't merge YAML).**
- `StartHouse.json`: `windowTopMetres` is replaced by `groundFloorWindowTopMetres` (2.8) and `upperFloorWindowTopMetres` (2.3). `StartHouseLook.WithOpenings` lost its middle parameter; new `WithWindowTops` and `WindowTopMetres(floor)`.
- `StartHouseShell` now holds a `WallPanelSet` per storey, `_groundWindow`/`_upperWindow`, `_stringCourse` and `_plinth`; `FitWindow` takes `(Facing, floor)`. New models in `Art/Models/StartHouse/` (`Ground*`, `StringCourse`, `Plinth`, `UpperWindow`); `StartHouseWindow.fbx` is obsolete. Storey heights, stairs and doors are unchanged.
- New kit module `Tools/Art/kit/storey_trim.py`; existing kit files untouched. Four new poses in `Tools/PhotoTours/StartHouseShell.json`.

### 2026-12-21 · FL via Claude (peek pose, fight back, mutant door giving up, branch `feature/improve_iter_1`)

- **@both** Peeking now walks the soldier to a spot `peekStandOffMetres` in front of the door, kneels him and hangs the camera over the door (`RtsCameraRig.Hold`/`Release`, `Doors.json` keys `peekStandOffMetres`, `peekCameraHeightMetres`, `peekCameraPitchDegrees`). Standing up or lying down ends the peek.
- Mutants bash a shut door only while they saw prey in the last `loseTrackSeconds` (new `Mutants.json` key, 6). `damagePerHit` is now 85: three hits down a 250 HP soldier.
- An idle soldier who is hit stands up from a low posture and fights back (`UnitCombat.RespondToAttack`); one following a move order keeps going. A double right click makes the selection stand up and jog.
- Move orders are refused on floors above the viewed one (`MoveOrderController.UseDestinationFilter`). No scene, prefab or settings changes.

### 2026-12-21 · FL via Claude (peeking past shut doors, branch `feature/improve_iter_1`)

- **@both** V makes the selected soldier peek past a shut door in the start house (`Core/Interiors/Doors/DoorPeeking`, `PeekView`, `Gameplay/Interiors/PeekController`). WASD turns the view while the camera's keyboard pan is off (`RtsCameraRig.IsKeyboardPanOn`). New `Doors.json` keys: `peekRangeMetres`, `peekViewAngleDegrees`, `peekMaxTurnDegrees`, `peekTurnDegreesPerSecond`.
- **Contracts:** `IPlayerInput` has a new `WasPeekPressedThisFrame`. `IVisionSource` has a new `Covers(point)` that defaults to all round, so existing sources need no change. No scene, prefab or settings changes.
- Every door action now works from both sides, barricading and tearing down included (was inside only). `DoorSpot.IsSeen` checks both faces of a door, so a shut door can be used from either side. `StartHouseCutaway.WatchPeeking` opens the house up while someone peeks in from the street.

### 2026-12-19 · FL via Claude (start-house doors and barricades, branch `feature/doors`)

- **@both** Every doorway in the start house now has a door (new `Core/Interiors/Doors`, `Doors.json`). Soldiers open and close doors from buttons over the door (`DoorMenu`/`DoorPanel`). A shut door blocks sight and fog through `InteriorSight.WithDoors`, so it also muffles noise for mutants. On the NavMesh a shut door is a carving `NavMeshObstacle` (`DoorView`), so nobody paths through it. Outside doors start shut. Inside doors start open.
- Mutants can't open doors. A hunting mutant stuck at a shut door with its goal on the other side bashes it (`DoorBasher`, `DoorBreaker` added to every mutant at spawn). The noise draws other mutants. Outside doors can be barricaded from inside with planks, a new `PackItem.Plank` found in chests (`HouseSearch.WithPlanks`). The barricade takes the blows first.
- **`World.prefab` changes** (the door models are assigned in it). No scene, package, asmdef or project settings changes. Until the models are assigned, doors are grey boxes from `DoorLeafBuilder` with the house's furniture materials.
- AI vs AI has no doors: `WorldInstaller.Doors` is null and every doorway stays open.
- Player soldiers open a shut door in their way (`DoorsOnTheWay`). When a path ends short of its destination, `NavMeshOrderDriver` asks its `IWayOpener` to clear the way and repaths two frames later. Rival and mutant drivers have no opener.
- Door art (`docs/door-art-plan.md`): Blender models from `Tools/Art/build_doors.py`, prefabs with a `DoorRig` from `Editor/World/DoorAssets.cs`. `World.prefab`'s `CitySpawner` gets a new `_doorModels` list (`Stilargo → Build World Prefab`, or just `Stilargo → Rebuild Start House Doors`). A doorway without a model keeps the grey box. Outside doors are now cut down with the cutaway (`ICutawayPart`, `CutawayDoor`). New `Doors.json` key `damagedLookBelowHealthShare`, and photo-tour flag `isDoorShowcase` (`Tools/PhotoTours/StartHouseDoors.json`).

### 2026-12-18 · Codex (soldier actions, branch `feature/furniture-search`)

- **@both** Regenerate the soldier controller and humanoid clips with `Stilargo → Rebuild Soldier Animations`. The masked upper body uses `ActionProgress` for gestures and reloads. The base layer includes crouched movement. No scene, prefab or project settings changes are required.
- `UnitCombat.HandsUsed` identifies the acting soldier and target for searches, throws and knockouts. Melee and treatment share the existing `Struck` and `Bandaged` events with audio. The pistol and knife use temporary meshes in `SidearmMesh` with the rifle's HDRP material. Replace those with authored models at the palm pivot, pointing along local +Z.

### 2026-12-18 · Codex (player equipment and melee, branch `feature/furniture-search`)

- **@both** Player soldiers now carry individual gear. `Combat.json` sets magazine and reserve capacities, reload duration, pack capacity, resupply price, melee reach and damage, bandage healing and bottle noise. AI versus AI, rivals, mutants and turrets keep their existing weapon rules.
- Search results now include supplies. `SearchContainer.IsOpen` still means the opening has played. `IsEmpty` means there is nothing left to take. Picking up overflow skips the opening event, noise and previous rewards. Furniture art and sound hooks are shared with the work in this checkout.
- The new upper-right panel supports weapon selection, reloading, strikes, consumables, handoffs and buying ammunition at a claimed house. See [HUD controls](docs/hud-controls.md). The pistol currently uses the existing long-gun visual and firing sounds. The knife uses the unarmed rig with a procedural strike. Dedicated models and clips can follow separately.

### 2026-12-18 · Codex (start-house furniture search, branch `feature/furniture-search`)

- The opening uses individual containers in place of the room timer. Town building searches are unchanged. `HouseSearch` stocks each room once, and the same room key and opened state apply to the squad. Walking to a piece never opens it automatically.
- `StartHouse.json` gains `drawerNoiseMetres`, `cupboardNoiseMetres` and `forcedLockNoiseMetres` for mutant hearing. The first room favours a cupboard and drawer so the player can choose between a key and forcing the lock. The opening rifle and cash are still guaranteed.
- **@FL** See [the search asset plan](docs/start-house-search-assets.md) for movable parts, clips, sound and the existing grid constraints. Keep the low and tall footprints and the approach side clear. The editor's start-house NavMesh check now includes container approaches. No scene or prefab edits.

### 2026-12-17 · Codex (start-house playtest follow-up)

- Automatic ferry crossings are disabled. The shipped `Town.json` has no ferry landings and the scene retains decorative rowing boats.
- The starting room contains a guaranteed rifle for an unarmed searcher and cash based on `Capture.json`'s minimum loot amount. Other rooms keep their normal loot rolls.
- The Stealth panel shows footstep range and visible mutant patrol or alert status. Guards patrol other rooms on the ground floor as well as upstairs and by the front door.

### 2026-12-17 · Codex (fog of war, branch `feature/smooth-fog`)

- `Vision.json` sets `fogRefreshIntervalSeconds` to 0.05 and `fogEdgeSoftnessMetres` to 1.5. The ticker reads the interval from config so existing prefabs pick up the change.
- Outdoor fog and the viewed floor fade over the same interval. Floor changes show the new floor immediately.
- Indoor sight samples three points per layout cell axis, so doorways and furniture cast finer fog edges. Room layout, the outdoor grid and sight blockers keep their existing sizes.
- The indoor overlay filters nine samples along each axis before uploading the mask. This smooths diagonal doorway contours across several sight samples while keeping visibility checks on the original sight data.

### 2026-12-16 · Codex (phase 3 gameplay, branch `feature/stealth-opening`)

**@both** The opening, fog, combat and canal changes are wired at runtime. No scene, prefab, package or asmdef changes.

- `WorldInstaller`, `CombatInstaller`, `HudInstaller` and `FogOfWar.shader` now support the start house. `WorldPoint` carries height. Each floor has its own visibility and exploration map. Moving out of the starting spot opens sight through doors and windows. AI vs AI skips the opening.
- The starter is selected. The right panel searches rooms, shows floor and house progress, and routes to rooms and stairs. Movement pauses a search. `StartHouse.json` sets the rifle chance per room, with a guaranteed find for an unarmed final searcher.
- `Combat.json` sets posture speed, visibility, footsteps, distraction and knockout reach. Both low postures hold fire. Prone currently shares the crouch idle pose. `Mutants.json` controls patrols, suspicion, investigation, hearing and knockout duration. Hover a visible mutant for sight range.
- `Town.json` now sets ferry landing shares, capacity, crossing time and boarding time. The existing boats use runtime NavMesh links on the Jump area. Both sides can board. Mutants exclude this area. Right-click across the canal for automatic routing.
- Still open in the phase 3 plan are doors that open and close, peeking, climbing through windows, hiding bodies and extending walkable interiors to the town. The first EditMode run passed before the final stealth controls and knockout changes. Further testing was stopped at the user's request.

### 2026-12-12 · FL via Claude (soldier walk and aim, branch `feature/soldier-animation`)

**@Ci: `Main.unity` changed (only the soldiers' walk and run clip values, set by editor code); `Combat.json` has two new keys.**
- The rifle now points at the target: `AimFacing` twists the hands' line (not the body's facing) onto it, and `WeaponHold` swings the rifle the rest of the way (`IAim`).
- Legs: soldiers now walk and jog on Quaternius' CC0 clips (`Art/Animations/Quaternius/`, blend weight from `StrideBlend`), with the Mixamo rifle pose on a new upper-body layer (`Units/UpperBody.mask`). `AimFacing` turns the torso so the rifle points forward-left while moving. `RifleRun.fbx` is no longer used.
- **Gameplay: soldiers of both sides now walk, 1.4 m/s instead of 3.8** (`Combat.json` `playerMoveSpeedMetresPerSecond`, `Hill.json` rival `moveSpeedMetresPerSecond`). Mutants are unchanged at 3.2, so soldiers can no longer outrun them. A double right-click makes the player's soldiers jog at 3.8 (`playerJogSpeedMetresPerSecond`); `IUnitOrders` gained `IsJogging` and `Jog()`.
- Unarmed soldiers have their own standing and crouch states (`IdleUnarmed`, `CrouchUnarmed`) and swing their arms when moving.
- `UnitAnimator.controller` changed: rebuild it with code (`UnitAnimatorAsset.LoadOrCreate`), don't merge its YAML.
- New in `Combat.json`: `soldierTurnSpeedDegreesPerSecond` (720, was Unity's 120) and `soldierAccelerationMetresPerSecondSquared` (8, was 16).

### 2026-12-12 · FL via Claude (House 1 ruin: ivy split off the house, `docs/ivy-plan.md` steps 1-3, branch `feature/house1-ruin`)

**@Ci: `MeshLodImportRule` version 14 (every model re-imports once); `GameConfig`, `GameConfigLoader`, `CityPlan`, `WorldInstaller` and `CitySpawner` got small additions; `House1Ruin.prefab` regenerated. `World.prefab` unchanged.**
- `House1Ruin.fbx` has child objects `IvyBody` and `IvyLeavesA`; `Gameplay/City/HouseIvy` picks the variant and shares bounds with the house. New `Editor/Rendering/IvyMeshLods`.
- New config `Ivy.json`: `isShown`, `variantsInUse` (only 1 until variants B and C are built), `leavesCastShadows`.
- Shared kit: `kit/build.py` `export` takes optional child objects; `build_ivy` is split into `build_ivy_body` and `build_ivy_leaves`; leaves carry a second UV channel (looseness).

### 2026-12-11 · FL via Claude (House 1 ruin: ivy rework for city scale, branch `feature/house1-ruin`)

**@Ci: one Player setting changed, and every model re-imports once (`MeshLodImportRule` version 13).**
- Player settings: **Frame Timing Stats on** (`Editor/Rendering/FrameTimingSetting`, menu Stilargo → Enable Frame Timing
  Stats). Photo tours now log each shot's CPU main and render thread times and the wait on the GPU; when the wait is
  most of the frame, the frame is GPU-bound. Unity's own GPU time is useless here (DX12 split graphics jobs), so it
  isn't logged. The `photo-tour` subagent reads the new line.
- Photo tours can stand the showcase house on the N buildings nearest one building (`showcaseCopies`,
  `showcaseCopiesAroundBuilding`; `ShowcaseCopies`, `CitySpawner.UseShowcaseCopies`, called by `WorldInstaller`) to
  measure a district of ruins: `Tools/PhotoTours/RuinDistrict.json` (16 copies) and `RuinDistrictIntact.json`.
- `WildPlants.KeepFullDetail` is now `ThinWithDistance`: every ruin plant slot keeps a smaller share of its cards per
  coarser Mesh LOD, ranked by a `Keep` vertex colour from Blender (cleared after import); ivy trunks go past level 1.
- Shared kit: `kit.weeds.WeedSpot` gained `keep` (default 0.5) and the weeds write the `Keep` colour; `Weathering`
  gained `ivied` (default empty: no other building changes); `kit.ivy` rewritten (mat cards, bent normals, keep);
  new `kit/ivy_paint.py`; `ruin_grime` reads `ivy.shoots`. The ivy atlas was re-rendered (same 1024 size).

### 2026-12-10 · FL via Claude (House 1 ruin: grime, litter, soil and meadow, plan steps 5–7 and 9, branch `feature/house1-ruin`)

**@Ci: the showcase house no longer gets a cobble pad; `World.prefab` regenerated again (rerun `Build World Prefab`, don't merge YAML).**
- `CitySpawner.SpawnShowcaseHouse` no longer lays a cobble pad: the ruin stands straight on its site's ground (FL removed a grass square tried in its place). The pad's serialized `_showcasePadMarginMetres` is gone. The lawn height is now one constant, `GroundCover.GrassHeightMetres`, used by the meadow and orchard dressings (same 4 cm).
- The ruin's footprint isn't measured: its rubble and soil bank crowd the ground so the walls measured 0.3–1.5 m too far out. `BlenderHouseAssets.WithWallFootOutline(outline)` sets it instead; the ruin's is its plinth. `StreetDetail.json` `wallFootReachMetres` 0.7 → 1.9, so the wall-foot decal (only the showcase house has one) fades past the ruin's soil bank into the street. Every other model is measured as before.
- `kit.materials.make_materials(layout, colours, weathering)`: `weathering` is now a `Weathering` (moss, faded, lichen, grimed) instead of the `(moss, faded)` pair. `grimed` slots read the facade grime image like `Plaster` does; the grime multiply now comes after the block palettes and fading (no change for plaster, which has neither). Only the ruin passes it.
- Optionals (same day): a third weed slot `WeedBramble` (atlas `Art/Textures/bramble_cards`, `make_bramble_cards.py`; in `UNBAKED_SLOTS`, `WildPlants`, `BakedBuildingLooks.ForRuin`); `WildPlants.KeepFullDetail` now thins the `IvyLeaf` cards at coarser Mesh LODs (70/45/30 % of cards) by reordering LOD 0 card by card; eroded mortar via `brick_4_mortar.png` (`make_mortar_mask.py`, `Weathering.eroded`); ivy and bramble atlases render at 1024. `make_ivy_cards.py` only runs `main()` as a script now.
- Shared kit: `Mesh.poly` and `Side.quad` return the face they make; `kit.grime.store_grime` writes a painted grime image (split out of `paint_facade_grime`). New: `kit/ruin_grime.py` (the ruin's brick grime), `kit/ruin_litter.py` (fallen shutters, bracket stub), `kit.wall_foot.SoilBank` and `build_bank_corner`. Other buildings build as before.

### 2026-12-10 · FL via Claude (House 1 ruin: ivy, plan step 8, branch `feature/house1-ruin`)

**@Ci: two more unbaked ruin slots; `make_materials` changed its third argument.**
- Ivy: `kit/ivy.py` grows it from the damage plan's roots (now at every corner and along each wall); sprig cards from a new atlas, `Art/Textures/ivy_cards` (`Tools/Art/make_ivy_cards.py`, modelled ivy, no scan). Slots `IvyLeaf` (alpha-cut cards) and `IvyStem` (bark-mapped), both kept at full detail at every Mesh LOD (`WildPlants`), like the weeds. About 27k triangles.
- No tree after all (FL): the `RuinAsh` model, its prefab and `CanalTownModelAssets.LoadOrCreatePrefab` were added and removed again the same day; `build_trees.py` and `CanalTownModelAssets` are as on `main`.
- ~~`make_materials`' third argument `(moss, faded)`~~: now a `Weathering`, see the entry above.
- Deviation from the plan: ivy is not thinned at coarser LODs yet, it stays whole.

### 2026-12-10 · FL via Claude (House 1 ruin in the game, plan step 10, branch `feature/house1-ruin`)

**@Ci: `World.prefab` regenerated with `Build World Prefab` (regenerate, don't merge YAML). The showcase house is now `House1Ruin` (`House1RuinAssets`, `BakedBuildingLooks.ForRuin`).**
- Fix: `Build World Prefab` had been failing since 12-09 on props without walls (PlaneTree): `BlenderHouseAssets` measured every model's footprint. Now `GroundFootprint.TryFind` gives only walled models a `BuildingFootprint`.
- New `Editor/Rendering/WildPlants`: the ruin's `WeedGrass`/`WeedFern` sub-meshes keep full detail at every Mesh LOD level; the footprint ignores them.
- The grass and fern atlases moved to `Art/Textures/grass_medium_02` and `fern_02` (their scan meshes were dropped).
- Done since: 1649 EditMode tests green, exe built, House1Ruin tour run (textures 909 MB, was 864). Frame times against the intact house under the same light are still to be measured.
- New shared Claude Code subagents in `.claude/agents/`: `unity-tests` (EditMode tests in batch mode) and `photo-tour` (runs a tour in the exe, reports frame times), both Sonnet at low effort. FL wants tests and tours delegated to them.

### 2026-12-10 · FL via Claude (House 1 ruin steps 4–6: broken walls, fallen roof, worn openings, branch `feature/house1-ruin`)

**@Ci: shared kit modules changed; every existing building still builds identically (House 1, RowHouseMidA and Townhouse checked: same faces, vertices and positions).**
- `masonry.py`: the stone layouts are generators (`quoin_stones`, `jamb_stones`, `voussoirs`, laid by `lay_stone`); `build_reveal` is split into `build_reveal_sides` and `build_reveal_head`. `openings.py`: the balcony is `build_balcony_slab` + `build_balcony_railing` (+ `build_balcony_return`). `roof.py`: `build_tiled_surface`, `build_sheet`, `build_tiles` and `build_ridge_tiles` take optional keep filters and a sag range (defaults unchanged). New `Mesh.beam`.
- `materials.py`: `make_materials` takes an optional per-slot moss cover; new baked slot `BrickBroken`. Appending slots moves the plant scans' slot indices (faces keep their material by name, so the FBX is unaffected).
- New modules: `kit/broken_wall.py` (walls as brick-cell grids: broken tops, the collapsed corner, crater, stair cracks, missing bricks), `kit/ruined_masonry.py`, `kit/ruined_roof.py`, `kit/rubble.py`. `damage_plan.py` now also plans the crater and the crack paths; `failed_lintels` entries carry the opening's bottom.
- `House1Ruin` is 34.9k faces (slim) plus its weeds. Still not used by the game (plan step 10).
- Weeds (`kit/weeds.py`): grass and fern clumps of bent cards cut from the `grass_medium_02` and `fern_02` atlases, ~29k triangles. `kit.build.UNBAKED_SLOTS` gained `WeedGrass` and `WeedFern` (not `Grass`: the wildflower clump has a `Grass` slot of its own). They join the model after the bake, so their shadows aren't baked.
- The intact walls now also get small holes, frost-eaten patches and war scars (`damage_plan.Scars`); `ruin.WallDecay` gained `small_holes`, `face_losses` and `scar_sprays`.

### 2026-12-10 · FL via Claude (House 1 ruin step 3: shell with storeys, branch `feature/house1-ruin`)

**@Ci: kit changes in `build.py`, `materials.py` and `openings.py`; every existing building still builds identically.**
- New `kit/shell.py`: thick walls with open holes, painted rooms, floors on joists with rot holes, partition, chimney breast. `House1Ruin` is 86k triangles.
- `House1Ruin` has a third sheet, `House1RuinInsideBaked` (2048). Its Unity look still has to be added when the model is wired in (plan step 10).
- Parts are built per storey but exported as one mesh; a cutaway will need them split.

### 2026-12-10 · FL via Claude (House 1 ruin step 2: kit scaffolding, branch `feature/house1-ruin`)

**@Ci: the Blender kit changed; every existing building builds identically (14 buildings, detailed and slim). No prefab or scene change.**
- The facade grime painter moved from `kit/plaster.py` to `kit/grime.py`, so brick walls can use it later.
- New: `kit/ruin.py` (decay profile, `Ruin.NONE` by default), `kit/damage_plan.py`, a `ruin_rng` stream in `kit/state.py`, and `Tools/Art/build_house_1_ruin.py`, which builds the new `House1Ruin` model. It still looks like House 1 and isn't used by the game yet.
- Downloaded CC0 candidates from Poly Haven for the ruin (not used yet): textures `brick_moss_001`, `broken_brick_wall`, `plastered_wall`, `painted_plaster_wall`, `rubble`, `forest_leaves_02`; models `Scanned/fern_02`, `grass_medium_02`, `dry_branches_medium_01`. `fetch_cc0_models.py` now keeps a cutout model's alpha.

### 2026-12-10 · FL via Claude (`ashenOvercast` light, House 1 ruin step 1, branch `feature/house1-ruin`)

**@Ci: `Lighting.json` has a new preset, `ashenOvercast`, and a new optional preset key, `isLeftOutOfRandom`. No scene or prefab change.**
- The new preset is only for the House 1 ruin tour (`Tools/PhotoTours/House1Ruin.json`). `isLeftOutOfRandom: true` keeps it out of matches with `presetName: "random"` (`LightingPreset.IsPickedAtRandom`).

### 2026-12-10 · via Claude (hover outline, selection flash, mutant sight, branch `feature/hover-highlight-mutant-sight`)

**@both: `UnitCombat` gained `UseTargetFilter(ITargetFilter)`; new `Highlight.json`; `Mutants.json` has new keys. No scene, prefab or ProjectSettings change.**
- Hover: `PointerHighlighter` (added by `FortificationInstaller`) outlines the unit, enemy or building under the pointer in white and swaps the cursor (brackets = select, crosshair = enemy). Newly selected units/buildings flash white. Drawn by `SelectionHighlightPass` (HDRP custom pass, before post) with `Art/Shaders/Resources/SelectionHighlight.shader`, loaded via `Resources` because nothing in the scene references it. `CitySpawner.BuildingModelsByPlot` maps plots to building models.
- Windows (same branch): `GarrisonSlotGenerator` now puts windows on every wall that looks over open ground, not only road walls (walls against another building get none), so buildings have more slots. A window only shoots through its arc (`Garrison.json` `windowFireArcDegrees`, roofs all round) via `WindowFireFilter` on the soldier's `UnitCombat`; `WindowGunner` moves a garrisoned soldier to a free slot facing the nearest visible enemy (`GarrisonBuilding.TryMove`, `GarrisonOccupant.MoveToSlot`, cooldown `windowSwitchCooldownSeconds`). Enabled through `GarrisonOccupantSetup.WithWindows` for both sides.
- Search order (same branch): Blue now searches only after the "Search this building" button (`BuildingCapture.RequireSearchOrders`/`OrderSearch`, `FortifyMenu.WithSearchOrders`). Red, and Blue while AI-vs-AI is on, still search on their own.
- Mutants: `MutantSenses` (an `ITargetFilter`) gives them a view cone (`viewAngleDegrees`), line of sight over the fog's building heights (`VisibilityGrid.HasLineOfSight`), an alert memory after seeing prey (all-round view) and a provoked memory after being shot at or hurt. Calm mutants ignore garrisoned soldiers. `PreySense` now only finds the nearest prey for home drift.

### 2026-12-09 · FL via Claude (hill off, more monsters, one unarmed soldier, branch `feature/river-divides-sides`)

**@Ci: `Main.unity` was regenerated with `Recreate Main Scene` (one starting soldier, was six); don't merge its YAML, regenerate instead. `Hill.json`, `Mutants.json`, `Combat.json` changed.**
- Hill: `Hill.json` `hill.isEnabled` (false now) switches the hill off: no marker, reward, sight bonus or HUD line, the match doesn't tick it, `HoldHillStrategy` scores 0 and scouts go to the player's entry only. Hill code and tests stay.
- Monsters: `Mutants.json` 10 start groups, `endGroupCount` 10 (no thinning).
- Start: `MainSceneCreator` makes 1 player soldier (`UnitColumns`/`UnitRows` = 1). `Combat.json` `startingSoldiersAreArmed: false` → `UnitCombat.Disarm()` (sees, never fires or chases) and `WeaponHold.Stow()` (rifle hidden). Recruits are still armed.
- 1617 EditMode tests green.

### 2026-12-09 · FL via Claude (river divides the sides, branch `feature/river-divides-sides`)

**@Ci: the rival now enters on the south bank and the canal has no bridges; `Town.json`, `Hill.json` and the hill default changed. No scene or prefab change.**
- `CanalTownGenerator`: the rival's high road and entry are south of the canal, the player's stay north. `canalWidthCells` 5 → 12, `bridgeCount` 3 → 0 (0 is allowed now). With no bridges the rival can't walk to the player or the hill; the rival AI and AI-vs-AI will stall until the river can be crossed.
- Hill moved from z 137 to z 128 m (on the north quay), since the wider canal shifted the old spot off the road. `Hill.json` and `HillSettings` default both changed.
- 1611 EditMode tests green.
### 2026-12-09 · Ci (taking phase 2 step 5, building interiors, branch `feature/building-interiors`)

**@FL: Ci is building step 5 (rooms and floors), though the plan lists it for you. Please don't start on interiors.**
- Scope: Core `BuildingInterior` (floors and rooms from the plot), garrison slots per room and floor, building panel lists floors and rooms. Replaces `PlaceholderInteriors` once playable.
- May extend the step 6 contract `IBuildingInteriors` beyond `RoomCountOf`; will note it here once decided.

**Step 5 done (same branch). @both: contract change, new config, `floorCellsPerRoom` moved.**
- **Contract:** `IBuildingInteriors` now has `InteriorOf(building)` → `Core/Interiors/BuildingInterior` (floors from the ground up, rooms in search order, `TryGetFloorOf`/`TryGetRoomOf(slot)`). `RoomCountOf` stays. `PlaceholderInteriors` is removed; `PlannedInteriors` (plans once per building via `InteriorPlanner`) is wired in `FortificationInstaller.CreateCapture`. `BuildingCapture.InteriorOf(building)` is new.
- **Rooms:** derived from the plot only (no model data). Rooms per floor = floor cells / `floorCellsPerRoom`, clamped to min/max. Kinds come from a template per house style, or per landmark (Church, School, Tavern), else `Default`. Optional attic room; church tower storeys above the roof become one-room floors (capped by `maxTowerFloors`). A `Roof` floor holds the roof slots and has no rooms.
- **Garrison:** window slots go to the rooms of their storey, shared out in slot order (no interior geometry yet).
- **Search:** still a fixed order, ground floor first. Each room kind scales search time and loot (multipliers on `Capture.json`). `BuildingSearch` takes per-room efforts; `Fraction` is effort-weighted. Enemies inside still block the whole building; the claim rule is unchanged.
- **Config:** new `Config/Interiors.json` (room kinds, templates, rooms per floor, tower/attic, floor names, panel wording). `floorCellsPerRoom` moved there from `Capture.json`.
- **Panel:** room lines read `Ground: Hall done · Kitchen 40% · Living room -`; the status line counts floors with rooms.

### 2026-12-09 · FL via Claude (corner house, townhouse, tavern, detached home on the kit, asset roll-out Phase D, branch `feature/phase-d-street-buildings`)

**@Ci: four models, textures and prefabs are new (same prefab GUIDs, `World.prefab` not regenerated); `CornerHouseAssets` is gone; `BlenderHouseAssets` now drops material remaps for slots a model no longer has.**
- `Tools/Art/build_street_buildings.py` builds all four; removed: `build_corner_house.py`, `build_townhouse.py`, `build_tavern.py`, `build_detached_home.py`. They are `KitBakedModels` in `CanalTownModelAssets` (the corner house too, via `Prefab("CornerHouse")`); the old corner-house materials in `World/CornerHouse/` are deleted.
- `BuildingVariation.json`: tint slots `CornerHouse`, `Townhouse`, `DetachedHome`, `Tavern` (per-copy tone and dirt on the baked sheets).
- New tour `Tools/PhotoTours/StreetBuildings.json`. 1594 EditMode tests green; texture memory 937 MB in the town.
### 2026-12-09 · FL via Claude (all row houses on the kit, asset roll-out Phase C, branch `feature/row-houses`)

**@Ci: all nine row-house models, textures and prefabs are new (same prefab GUIDs, `World.prefab` not regenerated); `BuildingVariation.json` changed.**
- One script builds them all: `Tools/Art/build_row_houses.py` (`--piece <name>`). Removed: `build_row_house.py`, `build_row_house_variants.py`, `build_row_house_mid_a.py`. `CanalTownModelAssets.KitBakedModels` lists all nine; `Stilargo → Rebuild Kit Buildings` rebuilds them. Their materials now live beside each prefab (`World/RowHouse*/`), not in `CanalTownMaterials`.
- `BuildingVariation.json`: new slot `RowHouse` (whole baked sheets, subtle tone and dirt per copy), since the baked plaster no longer matches `Plaster`.
- New CC0 texture `hessian_230` (Poly Haven) for awnings. New tour `Tools/PhotoTours/RowHouses.json`.
- 1594 EditMode tests green; texture memory 777 MB in the town (was 564).
### 2026-12-09 · FL via Claude (RowHouseMidA on the kit, asset roll-out Phase B, branch `feature/row-house-mid-a`)

**@Ci: `RowHouseMidA`'s model, textures, prefab and chimneys file are new; the town's `World.prefab` was not regenerated (same prefab GUID).**
- Built by `Tools/Art/build_row_house_mid_a.py` now, not `build_row_house_variants.py` (MidA removed there). Baked: its materials live in `World/RowHouseMidA/` (`BakedBuildingLooks`), not `CanalTownMaterials`. It no longer gets the per-house `Plaster` tint from `BuildingVariation.json` (its plaster is baked); per-copy variation for baked houses is Phase C.
- `CanalTownModelAssets`: `KitBakedModels` and a new menu/batch entry `Stilargo → Rebuild Kit Buildings` (`RebuildKitBuildings`) that rebuilds those prefabs with roof profile and chimney tops.
- `PhotoTour` now uncaps the frame rate and logs per shot: mean and 95th-percentile frame ms and texture memory (`Core/Rendering/FrameTimeStats`, tested). New tour `Tools/PhotoTours/RowHouseMidA.json` (building 50).
- 1594 EditMode tests green.
### 2026-12-09 · FL via Claude (shared building kit, asset roll-out Phase A, branch `feature/house-kit-phase-a`)

**@Ci: new Blender kit and one new Editor class; no prefab, scene, model or texture change.**
- `Tools/Art/kit/`: House 1's techniques as modules (mesh, masonry, openings, plants, roof, wall_foot, materials, build, plus state/fidelity/layout). `build_house_1.py` is now a layout on it and rebuilds House 1 face for face. New: gable roofs (`HouseLayout(roof="gable")`) and a hip ridge that follows the longer side.
- `Editor/World/BakedBuildingLooks.For(model)`: the looks every kit-baked building uses (`<model>Baked`, `<model>RoofBaked`, glass, plants, lamp glow, roof deck); `House1Assets` uses it. Its Python counterpart is `kit.build.bake_specs`, so slot and sheet names must stay in step. 1584 EditMode tests green.
- Next (Phase B): `RowHouseMidA` rebuilt on the kit with plaster walls; that will touch its model, textures and prefab.
### 2026-12-03 · FL via Claude (sound pulses, mutants, rifles; phase 2 steps 10 and 9, branch `feature/sound-mutants-guns`)

**@Ci: I took step 9 (mutants) from your column, plus rifles on the avatars; `CombatInstaller` and avatar prefabs changed**
- Sound (step 10): new `Config/Sound.json`, `Core/Sound` (`NoiseHearing`, `NoiseMap`), `Gameplay/Sound` (`GunfireHearing`, `NoisePulseView`). Rival shots the player can't see show as a fading ring near the shooter, less precise the farther from the nearest player soldier. Player side only; the rival doesn't hear Blue yet (step 14 can feed `NoiseMap` into `RivalIntel`).
- Mutants (step 9): new `Config/Mutants.json`, `Core/Mutants` (`MutantPopulation`, `MutantWander`, `PreySense`), `Gameplay/Mutants` (`MutantDirector` and helpers). Bodies are tinted clones of the rival soldier (`CombatInstaller.CreateMutantBody`), melee via `UnitCombat` with `AggressiveStance`. They're added to both teams' target lists, so both AIs shoot them, but `RivalBrain` doesn't plan around them yet.
- Rifles: `Tools/Art/build_rifle.py` → `Art/Models/Rifle`, `Units/Rifle.prefab`; `Stilargo → Arm Unit Avatars` (`Editor/Units/RifleAssets`) added a `Rifle` child and `WeaponHold` to the four avatar prefabs (nested, so no scene regen). `AimFacing` (added at runtime) turns the unit to its target and twists the upper body; `WeaponHold` adds recoil and a muzzle flash; `HitEffectView.UseMuzzle` starts tracers at the rifle.
- Mutant model: Quaternius "Zombie" (CC0, Generic rig) as `Units/Mutant_01.prefab` with its own `Units/MutantAnimator.controller` (same state names). `CombatInstaller._mutantAvatar` is new, so `Main.unity` was regenerated with `Recreate Main Scene`; regenerate instead of merging.
- All other wiring is runtime `AddComponent` in `CombatInstaller`. 1120 EditMode tests green.
- Recorded sounds: CC0 recordings in `StreamingAssets/Audio/<Category>/` (licences next to them), listed per cue in `Audio.json` (`recordings`). `Gameplay/Audio/RecordingLoader` loads them at startup and swaps them in; the synthesised recipes stay as the fallback. Several takes per cue, random pick plus slight pitch change; rifle cues have distant takes that cross-fade in with distance (`Core/Audio/DistanceRolloff`). New cues `Ricochet` (played on misses), `MutantGrowl`, `MutantAttack` (not wired to mutants yet). `Audio.json` distances changed (falloff is now inverse-distance up to 400 m).

### 2026-12-02 · Ci via Claude (suppression and automatic cover, phase 2 step 4, branch `feature/suppression-cover`, stacked on `feature/soldier-injuries`)

**@FL: `CombatUnit`/`CombatUnitSetup`, `GameConfig` and `CoverGarrisonInstaller` changed. No scene or prefab change.**
- **Core:** `Combat/Suppression` (an `IImpairment`: every shot at a soldier raises it, hits more than misses, and it fades; it lowers hit chance and move speed and remembers where the fire came from) and `SuppressionSettings`. `Cover/CoverChoice` (search radius and time by Assault level; flanked = shooter more than `flankAngleDegrees` off the cover's facing; picks the best-protected free point facing the threat, nearest first) and `Cover/CoverClaims` (one unit per point).
- **Gameplay:** `CombatUnitSetup.WithSoldier` / `WithSuppression`; `CombatUnit` gained `Soldier`, `Suppression`, `Orders`, `CanWalk`. `CoverGarrisonInstaller` adds a `CoverSeeker` to every unit, both sides, recruits included. It acts only while the unit is idle (no move order, not garrisoned, not downed): suppressed → after the search time it walks to cover; flanked in cover → it moves on. Retreat stays manual.
- **Config:** new `Suppression.json` → `GameConfig.Suppression` (`WithSuppression`).

### 2026-12-02 · Ci via Claude (injuries and downed state, phase 2 step 3, branch `feature/soldier-injuries`, stacked on `feature/soldier-experience`)

**@FL: units no longer die at 0 HP; `CombatUnit`, `CombatUnitSetup`, `CombatInstaller`, `SoldierCard` and the HUD changed. No scene or prefab change.**
- **Core/Injuries:** `InjuryState`, `InjurySite` (arm/leg), `SoldierVitals` (replaces `Health` for units: lightly injured / injured / down / dead, bleed-out, light healing, `Rescue`), `FirstAidRule`, `TeamShelters`, `ICasualtyCarrier`. `Core/Combat/IImpairment` multiplies hit chance and move speed (injury, carrying; suppression next). `Weapon.SetHitChanceMultiplier`, `UnitCombat.SetHitChanceMultiplier`.
- **Downed units:** `CombatUnit.IsAlive` now means "can fight". At 0 HP a unit raises `Downed`, leaves the target, live-unit and selection lists, drops out of its garrison and lies down (`DownedPose`). `Died` comes only after bleed-out; `FallenBody` now only sinks the already-lying body. `CombatUnit.Rescued` puts a saved unit back in the lists. Kills (Assault XP) count at downing.
- **First aid and rescue:** the nearest standing teammate within reach slows bleeding (better with Medical, and gives Medical XP once per patient), both teams. Player soldiers get a `CasualtyCarrier`: the HUD "Carry wounded" button picks up a nearby downed teammate, and walking to the door of one of your claimed houses saves them. The rival doesn't carry yet (step 14).
- **CombatInstaller:** `AwardHouseWork` is renamed `ConnectHouses` (also sets the player's shelters). New `VitalsByUnit` and `CarrierByUnit`.
- **Config:** new `Injuries.json` → `GameConfig.Injuries` (`WithInjuries`). **HUD:** the soldier panel shows the condition; `HudContent.WithCarryMenu` / `CarryPanel`. `SoldierCard` takes a third argument (vitals by unit).
- `Core/Combat/Health` is now used only by test fakes.

### 2026-12-02 · Ci via Claude (experience from actions, phase 2 step 2, branch `feature/soldier-experience`)

**@FL: soldiers now level up during a match; combat, house, config and HUD contracts gained members. No scene or prefab change.**
- **Core/Soldiers:** `ExperienceSettings`, `SkillProgression` (thresholds, max-level cap, `LeveledUp(Soldier, Skill, level)` event), `ExperienceAwards` (hit → Marksmanship, kill → Assault, sighting → Recon, repair/fortification → Engineering, heal → Medical, not wired yet), `SoldierCombatSync`. `SkillSet` gained `SpendExperience`, `IsMaxed`, `LevelRevision`. `SoldierCombatModifiers.Apply` became `BonusFor` (returns a `SkillCombatBonus`); `SoldierEnlistment.CombatSettingsFor` is gone.
- **Combat:** units are now built from the side's base numbers, and skills go on top as a live bonus: `Weapon.SetHitChanceBonus` / `EffectiveHitChance`, `CombatAwareness.SetSkillSightBonus`, `UnitCombat.SetSkillBonus`. New `UnitCombat.EnemySighted` (an enemy came into view that wasn't seen on the previous tick).
- **Houses:** new `ClaimedHouse.Restored` event (raised by `HouseRepair`). Soldiers of the owner's team garrisoned in a house get Engineering XP when it is repaired or fortified, both teams. `FortificationInstaller` calls the new `CombatInstaller.AwardHouseWork(Ledger)`; `CombatInstaller.SkillProgression` exposes level-ups.
- **Config:** new `Experience.json` (XP per event, `totalExperiencePerLevel` list, level-up notice time and count) → `GameConfig.Experience` (`WithExperience`).
- **HUD:** `HudContent.WithLevelUpNotices` / `Core/Hud/LevelUpNotices` and `UI/Hud/LevelUpPanel` show "Abel: Marksmanship 4" for player soldiers, selected or not. `SoldierPanel` now redraws when levels change.

### 2026-12-02 · Ci via Claude (soldier identity, phase 2 step 1, branch `feature/soldier-identity`)

**@FL: every unit is now a named soldier with skills; `GameConfig`, `CombatInstaller` and the HUD gained members. No scene or prefab change.**
- **Core/Soldiers:** `Skill`, `SkillSet` (level + XP), `Soldier`, `Roster` (per team, `Added` event), `SoldierSettings`, `SoldierFactory`, `SoldierCombatModifiers`, `SoldierEnlistment`. Marksmanship adds hit chance per level (capped), Recon adds sight metres per level; Assault, Medical and Engineering are data only for now.
- **Config:** new `Soldiers.json` (max skill level, per-level bonuses, starting level range, name pool), loaded by `SoldiersConfig` into `GameConfig.Soldiers` (`WithSoldiers`).
- **CombatInstaller:** each unit, scene or recruit, both sides, is enlisted when it joins `CombatRoster`; its weapon hit chance and combat sight come from the soldier. New `SoldierByUnit`, `PlayerSoldiers`, `EnemySoldiers`. Fog-of-war vision (`Vision.json`) is not changed by Recon yet.
- **HUD:** `HudContent.WithSoldierCard` / `Core/Hud/SoldierCard`; `HudView` shows the name and skill levels when exactly one unit is selected (`UI/Hud/SoldierPanel`).

### 2026-12-02 · FL via Claude (autonomous enemy AI and recruiting, branch `feature/enemy-ai`)

**@Ci: the AI rival now plays by the player's rules; combat, turret and installer contracts changed. No scene or prefab change.**
- **Fog for the rival:** `WorldInstaller.RivalVisibilityGrid` is a second fog grid (never drawn) filled by the rival's soldiers, its garrisoned roof slots and its turrets. `FogTicker.Construct` takes several grids. `CombatRoster` now takes both visibilities, so enemies only target what the rival can see. Enemies use `WeakestTargetPriority` (focus fire).
- **Brain:** `IRivalStrategy` is now `Score / Enter / Tick` instead of timer transitions. `RivalBrain` re-weighs every strategy each `reconsiderSeconds` and switches only when the current one has nothing to do, or when another is better by `switchMargin` after `minCommitSeconds`. Strategies: defend house, regroup, contest hill, claim house, confiscate, raid, scavenge, scout. `RivalIntel` remembers player units and houses the rival has actually seen.
- **Economy:** the rival gets the player's starting money and house income (`HouseIncome` on its Red claim). `RivalQuartermaster` repairs, then recruits up to its target squad size, then fortifies its base, cheapest first, through the same `FortificationShop` / `HouseRepair`. Its drop-off follows its base (`BaseDropOff`).
- **Tactics:** badly hurt units are withdrawn and fall back into the base house. Attackers take free cover near the objective (`ICoverFinder`, implemented by `CoverMap.PointsNear`). Rival units can garrison: `HillRivalInstaller` adds a `GarrisonOccupant` at runtime, and `GarrisonLeavingOrders` leaves the building on a new move.
- **Recruiting, both sides:** `Core/Recruitment/Barracks` (cost, cooldown, cap from the new `Recruit.json`). `CombatInstaller.RecruitPlayerUnit/RecruitEnemyUnit` clone the first scene unit of each side (copied before construction) and announce it on `GameContext.Recruits`. `CoverGarrisonInstaller`, `UnitWorldInstaller`, `AudioInstaller` and `HillRivalInstaller` finish recruits there. The HUD has a Recruit button (`RecruitMenu` / `RecruitPanel`). Player recruits appear at the player's base, or at the map entry while there is none.
- **Turrets:** `TurretBattery` serves both teams: the crew is the house owner when it was built, and each team fires at the other's live units with its own fog (`TurretSides`). `FortificationInstaller._enemies` and `HillRivalInstaller._playerUnits` are gone (the editor setup scripts were updated). `MatchLoop` gets the live unit lists, so recruits count for the hill and the referee.
- **Config:** new `RivalAi.json` (decisions, scores, economy, tactics) and `Recruit.json`. In `Hill.json` the rival's `scavengeSeconds` / `contestSeconds` / `raidSeconds` / `confiscateSeconds` keys are removed, since the timers are replaced by scores.

### 2026-11-27 · Ci (real turret model, branch `feature/turret-model`)

**@FL: `Main` scene regenerated (regenerate, don't merge YAML); turret contracts changed.**
- Roof turrets are now a real model: Sketchfab "large-caliber turret" (CC-BY, credit in `Art/Models/Turret/LICENSE-LargeCaliberTurret.md`), prepared by `Tools/Art/prepare_turret.py`. Prefab `World/Turret.prefab` is built by `Editor/Fortification/TurretAssets`.
- `TurretBattery` spawns the model per turret (`_modelPrefab`) and its `TurretRigView` swings the Yaw/Pitch bones toward `Turret.AimTarget` (new: the chosen enemy, also during cooldown) via `Core/Fortification/TurretAim`.
- `TurretBattery.Fired` now passes the **muzzle position** instead of the slot position. `FortificationView` skips turrets and no longer needs a Roof look; `Greybox_Turret.mat` is unused.
- `Fortification.json` turret entry has new keys: `turretYawDegreesPerSecond`, `turretPitchDegreesPerSecond`, `turretMinPitchDegrees`, `turretMaxPitchDegrees`.
- Turrets stand on a level deck on top of the roof tiles instead of inside the hip roof: `RoofMaker` records each roof as a `Core/City/HipRoofSurface` in `RoofHeights` (exposed as `WorldInstaller.Roofs`). `TurretBattery.Construct` now takes the `WorldInstaller` instead of the grid.
- Each shot plays a muzzle flash (unlit burst + point light) and a recoil kick (`TurretShotEffects`).
- Regenerating also refreshed `Settings/CameraSettings.asset` (bounds 144 m and camera fields from the earlier camera work).

### 2026-11-26 · FL (town plan: market square, house blocks, park blocks, branch `feature/game-feel-city`)

**@Ci: the city is now 5×5 blocks (144 m) with a town plan.** Roads stay on the same 14-cell grid, so home (58, 58), the hill (86, 72) and the rival start are still on roads.
- `Core/City/TownPlan`: the middle block is an open **market square** (new `PlotUse.Market`, no building; `MarketDressing` paves it and adds a fountain, trees, benches and stalls). The ring around it holds **house blocks** (`HouseBlockLayout`: 3–4 storey town houses along the streets, courtyard inside). Further out are the **outskirts** (the old recursive split, now 1–2 storeys) and **park blocks** (a whole block each).
- **New config `Config/Town.json`** (`parkBlocks`, `houseBlock`: row depth, frontage, storeys). `GameConfig.WithTown`, `CityGenerator(seed, config, town)`; the 2-arg constructor uses defaults.
- **`Buildings.json` lost its `park` entry** (parks come from `Town.json`). The church and taverns use the new `PlotPlacement.FacingSquare`, so they line the market square. `PlotUsePlanner` only hands out house plots.
- `World/CityConfig.asset`: `blocksX/Y` 4 → 5, `maxStoreys` 4 → 2 (outskirts). No scene or prefab change.

### 2026-11-26 · FL (camera presets, double-click garrison, no haze, fog toggle, branch `feature/game-feel-city`)

**@Ci: contracts and shared settings changed.**
- `IPlayerInput` has a new `IsEdgeScrollEnabled`; add it to any fake. `InputSystemPlayerInput(CameraControlChoice)` and `GameContext(input, config, cameraControls)` take the chosen camera preset (`Core/Input/CameraControlPreset`: middle or right mouse orbit, with or without edge scroll). With right-mouse orbit an order fires on release when the press did not drag (`Core/Input/DragOrClick`).
- Garrisoning needs a double right-click on the building (`Core/Input/DoubleClick`, 0.4 s); a single right-click is a plain move.
- **Volume profile changed:** atmospheric fog is off (`PhotorealRenderingSetup`, rerun `Apply Photoreal Rendering Settings`). It washed the city white when zoomed out.
- Settings page: a camera preset button and a fog-of-war on/off button (`Core/Hud/GameOptions`, `VisibilityGrid.DisableFog/EnableFog`).
- The ambience loop is gone (it sounded like surf and gulls); `ambienceVolume` left `Audio.json`.
- No scene or prefab change.

### 2026-11-26 · FL (health bars, sound, landmarks, line of sight, house selection, branch `feature/game-feel-city`)

**@Ci: `Main` scene and `World.prefab` regenerated (regenerate, don't merge YAML); several contracts changed.** Built on top of `feature/unit-avatars` plus the uncommitted house-teams work.
- **Combat values moved to `Config/Combat.json`** (health, weapon damage/range/cooldown/hit chance, sight per side, player move speed, corpse time). `CombatSide`, `WeaponDefinition` and `Settings/Weapons/*.asset` are deleted. Fights last about 3× longer (enemy 160 HP, soldier 250 HP).
- **Fog has line of sight.** `IVisionSource` has a new `EyeHeightMetres`; `VisibilityGrid.UseSightBlocker(ISightBlocker)`; `Core/City/CitySkyline` blocks sight with building heights. New `Config/Vision.json`: base radius 24 m, plus 1.5 m per metre of height (rooftops, church tower). `VisionSourceComponent.Construct` now takes `VisionSettings`; `RooftopVision` wraps the unit's own sight.
- **Landmarks:** `Plot` has `Use` (`PlotUse`: House, Church, School, Tavern, Park, Water), `TowerStoreys`, `IncomeMultiplier`, `HasBuilding`. `PlotUsePlanner` assigns them after generation from `Config/Buildings.json`; `CityLayout.WithPlots(...)` is new. Parks and water have no garrison building. Church roof slots are on the bell tower top. `HouseIncomeRate` multiplies by the plot's multiplier. `CitySpawner` dresses each use (`IPlotDressing`) and has new `_landmarkMaterials` (made by `Build World Prefab`).
- **Houses are selectable:** `SelectionController.WorldClicked`, Core `BuildingSelection`, `ClaimTarget(claim, picker, selection)` with `FocusedBuilding`. `FortificationInstaller` has new `_combat` and `_selectionOutlineMaterial` fields; `FortificationSceneSetup.Create(world, combat, garrisons)` reads the enemies from the combat installer.
- **Health bars** for every unit (UI Toolkit overlay, `HudView.ShowHealthBars`); enemy bars only while visible.
- **Sound:** new `Gameplay/Audio/AudioInstaller` (between `HillRivalInstaller` and `HillHudLink`) and `Config/Audio.json`. Every sound is synthesised in `Core/Audio`; there are no audio files. `HudInstaller` has a new `_audio` field.
- **Animation:** Mixamo clips no longer bake XZ root motion into the pose (it made the run drift ~2 m ahead and snap back). The run plays at agent speed / measured clip speed (`Editor/Units/RunClipSpeed`, ~3.5–3.8 m/s). Player and rival speed are 3.8 m/s (rival `moveSpeedMetresPerSecond` in `Hill.json` was 6). Dead soldiers fall and stay for `corpseSeconds`.
- New material: `Greybox_BuildingOutline`, plus `World/Landmark*.mat` and `KitWater.mat`, all made through `HdrpMaterials`.

### 2026-11-25 · Ci (hill + rival AI, step 10, branch `ci/hill-rival`)

**@FL: what your step 11 UI can read.** It's all on `HillRivalInstaller` (`Gameplay/Hill`, on the "Hill And Rival" object), filled in by `Install`:
- `Hill` (Core `HillControl`): `State` (`HillState`: `Empty`, `HeldByPlayer`, `HeldByRival`, `Contested`), the `StateChanged` event, `HeldSeconds`, `RemainingHoldSeconds`, `Settings.HoldDurationSeconds` and the `HoldCompleted` event. Income goes straight into your `Wallet`, so the money label updates by itself.
- `Referee` (Core `MatchReferee`): `Outcome` (`MatchOutcome`: `Undecided`, `Won`, `Lost`), `IsDecided` and the `Decided` event.
- `Rival` (Core `RivalBrain`): `Current.Name`, `IsDefeated` (whole squad dead) and the `StrategyChanged` event. `RivalWallet` holds the rival's scavenged money.
- **Your HUD's hill timer is now live.** `Gameplay/Hill/HillStatus` implements your `IHillStatus` (it goes inactive once the match is decided). `Gameplay` can't reference `UI`, so I couldn't call `HudInstaller.UseHillStatus` from my installer. I added a small installer of my own, `UI/Hud/HillHudLink`, that runs between `HillRivalInstaller` and `HudInstaller` and makes that call. I didn't change any of your step 11 files.
- My placeholder `HillHudView` still draws two lines in the **top-right** corner (who holds the hill, what the rival is doing), plus the centred win/lose box, which your HUD doesn't have yet. The timer is only in your HUD now. Replace or delete my view when your UI covers the rest. `MatchEndPause` sets `Time.timeScale = 0` once the match is decided.

**@FL: I changed two of your files, adding members only.** `GameConfig` has two new properties, `Hill` and `Rival` (constructor now takes a `HillRivalSettings`), and `GameConfigLoader` loads `Hill.json` through the new `Infrastructure/Config/HillConfig` (`HillEntry`, `RivalEntry`), following `FortificationConfig`.

**@both: new config file `Assets/StreamingAssets/Config/Hill.json`.** The `hill` section has the centre (X/Z in metres, it must be on a road: startup fails otherwise), radius, income per second and hold duration (180 s). The `rival` section has squad size, move speed, how long each strategy runs, scavenge reach, a scavenge radius (30 m: the rival only loots caches this close to its base, so it doesn't walk into our home), how far the squad spreads on the hill and an arrival tolerance.

**@both: how it plays.**
- The hill is a flat disc on the road east of home, about 31 m from both home and the rival's start. Its colour shows the state: grey free, blue yours, red the rival's, amber contested. You hold it when only your living units stand in it. Hold time adds up across separate holds; hold it for 3 minutes in total to win.
- The four red enemies are now the rival's squad. A Core state machine (`Core/Rival`) runs one strategy at a time, each its own `IRivalStrategy` type: **Scavenging** takes your loot caches to the rival's base. **Contesting the hill** spreads the squad on it. **Raiding your house** marches them to the claimed house's entrance. Scavenging switches to the hill after its time is up or as soon as you hold the hill. After contesting, the rival raids if you have a house, and otherwise scavenges again. A raid turns back to the hill when you take it.
- Once you claim a house, it joins the enemies' targets (`CombatInstaller.AddPlayerTarget`). Its `Died` event is the lose condition.
- Enemies now have an `AutonomousUnit` that holds their move orders. `SelectableUnit` and `AutonomousUnit` share the new `NavMeshOrderDriver`, which I pulled out of `SelectableUnit` without changing its behaviour.

**@FL: `Main` scene changed (regenerate, don't merge YAML).** After merging your PR #17, the installer list is now `[WorldInstaller, CombatInstaller, CoverGarrisonInstaller, UnitWorldInstaller, FortificationInstaller, HillRivalInstaller, HillHudLink, HudInstaller]`. `MainSceneCreator` calls `HillSceneSetup.Create(...)` and `HillSceneSetup.LinkToHud(...)` (`Editor/Hill`) next to your `HudSceneSetup.Create(...)`. I resolved the `MainSceneCreator` conflict by keeping both sides. New materials, all made through `HdrpMaterials`: `Greybox_HillEmpty`, `Greybox_HillHeldByPlayer`, `Greybox_HillHeldByRival` and `Greybox_HillContested`.

**Verified in the exe:** loot pickup and delivery, garrison, claim, barricade, the rival raiding the house as soon as it was claimed (house 550 → 490 HP before our squad wiped the raiders out), holding the hill (marker turns blue, income flows) and the win screen. The lose path is covered by EditMode tests only.

**@both: right-clicks behind tall buildings miss.** With the low camera, buildings often cover the road you aim at, so move orders get lost. Short hops work. This isn't from step 10, but it makes playtesting slow.

**Open:** the default turret range (16 m) versus the enemy spawn distance is unchanged. Raiders now walk right up to the house entrance, so turrets reach them there.

### 2026-11-25 · Ci (step 9 verified, branch `ci/verify-claim-fortify`)

**@FL: step 9 is verified in Unity and marked Done.**
- Your code compiled as-is, so I changed nothing in your files. Unity created the missing `.meta` files.
- I regenerated `Main` with `MainSceneCreator.Recreate`. Its installer list is `[WorldInstaller, CombatInstaller, CoverGarrisonInstaller, UnitWorldInstaller, FortificationInstaller]`, and the four `Greybox_*` fortification materials were created. All 431 EditMode tests pass.
- In the exe, `Fortification.json` loads. Garrisoning shows Claim, claiming shows the house HP, and buying all three fortifications charges the wallet and adds the right HP. The turret revealed fog and shot all four enemies.
- **Heads-up:** with the default 16 m turret range, the turret can't reach the starting enemies, which are about 30 m north of the house. I tested with a temporary range in the exe's copy of the config. Step 10's attackers will come closer, but tell me if you want a different default.

### 2026-11-25 · FL (PR #15, step 9 claim & fortify)

**@Ci: please check PR #15 in Unity before it's merged.** It's a draft because it was written without Unity: the Core rules and tests compile and pass, but the Gameplay, Infrastructure and Editor code has never been compiled. On branch `ccr-5b226a2b-iaq9mi`:
1. Open the project (this creates the `.meta` files) and fix any compile errors.
2. Run `Stilargo → Recreate Main Scene`.
3. Run the EditMode tests.
4. Build the exe and test: garrison units → **Claim** on the panel → buy each fortification → turrets fire.
5. Commit the `.meta` files and `Main.unity` to the branch and mark the PR ready.

Tell me about anything you'd rather I fix myself. Your files I touched are listed in the entry below.

### 2026-11-25 · FL (claim & fortify, step 9 part 2: wiring, branch `ccr-5b226a2b-iaq9mi`)

**@Ci: I changed four of your files (all small changes). Please regenerate `Main`; don't merge YAML.**
- `GameContext` has a new member, `Config` (`GameConfig`), with one property per JSON config file. `GameBootstrapper` loads it through `Infrastructure/Config/GameConfigLoader` before running the installers. Add your own config files to `GameConfig`/`GameConfigLoader` too.
- `CoverGarrisonInstaller` now exposes `Garrisons` (the `GarrisonDirectory`), so claiming can find the occupied building.
- `MainSceneCreator` calls `FortificationSceneSetup.Create(...)` (`Editor/Fortification`). The installer list is now `[WorldInstaller, CombatInstaller, CoverGarrisonInstaller, UnitWorldInstaller, FortificationInstaller]`. Run `Stilargo → Recreate Main Scene`.

**@both: how it plays.**
- Garrison units in a building. The panel below the money label then shows a claim button. Clicking it claims the building that holds the most garrisoned units (Core `ClaimCandidatePicker`).
- After claiming, the panel shows the house's HP and a buy button for each fortification.
- Built fortifications appear as greybox blocks. Turrets shoot with a tracer and reveal fog within their range (Core `StaticVisionSource`).
- New materials, all made through `HdrpMaterials`: `Greybox_Barricade`, `Greybox_ReinforcedWindow`, `Greybox_Turret` and `Greybox_TurretTracer`.

**@Ci, for step 10:**
- `FortificationInstaller.Claim.House` is an `ICombatTarget`. Add it to the enemies' targets once it's claimed, and use its `Died` event as the lose condition.
- Clicks on the placeholder panel also reach your `SelectionController`. A click on a button deselects the selected units. That's harmless for now; step 11's UI should block pointer input over panels.

### 2026-11-25 · FL (claim & fortify, step 9 part 1: Core, branch `ccr-5b226a2b-iaq9mi`)

**@both: new Core module `Core/Fortification`, with EditMode tests.** It's plain C# only; nothing is in the scene yet.
- `HouseClaim.TryClaim(GarrisonBuilding)` claims one building per game, for free. The claimed building becomes a `ClaimedHouse`, and the drop-off moves to its entrance.
- `ClaimedHouse` implements `ICombatTarget`. Its `Position` is the entrance and its `Protection` is `None`. It has its own HP, starting at 400. **@Ci:** enemies can target it in step 10, and its `Died` event is the lose condition.
- Fortification slots come from the garrison layout: one at the entrance, one per garrison window and one per roof spot. `FortificationShop.TryBuy(definition)` fills the first free slot of the right kind and charges the `Wallet`. It returns a `PurchaseResult` (`Built`, `NoClaimedHouse`, `HouseDestroyed`, `NoFreeSlot`, `CannotAfford`).
- Barricades (entrance) and reinforced windows add HP. A `Turret` (roof) shoots the nearest visible enemy in range using Core's `Weapon`.

**@both: first JSON config file, following the new rule.** `Assets/StreamingAssets/Config/Fortification.json` holds the house HP, costs, HP bonuses and turret stats. `Infrastructure/Config/ConfigFile` reads any file from `StreamingAssets/Config`, and `FortificationConfig` maps this one to `FortificationSettings`, which validates every value. Keys missing from the file keep their default values. A missing file or an invalid value fails at startup and the error names the file. We can reuse `ConfigFile` for later config files.

**@Ci: one small change in my scavenging code.** `DropOff.Position` can now move, via `Relocate`. `ScavengingArea` already reads it live.

### 2026-11-23 · Ci (CLAUDE.md rules, branch `docs/config-files-rule`)

**@both: two new rules in `CLAUDE.md`.**
- **Tunable values go in JSON config files**, one per feature, under `Assets/StreamingAssets/Config/` (e.g. `Combat.json`). They ship next to the exe, so values can be changed without touching code or rebuilding. An `Infrastructure` loader maps them to plain C# settings classes that get injected; `Core` never reads files. Each value has a default and is validated on load. Asset references can stay in ScriptableObjects.
- **Refactor when necessary** as part of the work, keeping behavior the same and tests passing. Mention larger refactors before starting them.

Existing hard-coded values (e.g. `WeaponDefinition`, `CameraSettings`) aren't moved yet; we'll do that when we next touch them.

### 2026-11-22 · Ci (step status)

**@FL: `docs/phase-1-plan.md` now has status columns** in the Ci/FL order table. Please set your step to Done in the PR that finishes it, like I'll do for mine.

### 2026-11-22 · Ci (cover & garrison, branch `ci/cover-garrison`)

**@FL: `ICombatTarget` has a new member, `CombatProtection Protection`** (hit-chance and damage multipliers, `CombatProtection.None` = unprotected). `IDamageable` is unchanged. If your step-9 fortifications implement `ICombatTarget`, return `CombatProtection.None` or your own armour values.

**@FL: combat now needs visibility.** Player units only target enemies that are currently visible in your `VisibilityGrid` (Core `IVisibilityQuery`, adapted by `Gameplay/Combat/VisibilityGridQuery`). The AI side still sees everything. `CombatInstaller` now has a `_world` reference to read `WorldInstaller.VisibilityGrid`; I didn't change any of your files.

**@FL: `Main` scene changed (regenerate, don't merge YAML)**
- The installer list is now `[WorldInstaller, CombatInstaller, CoverGarrisonInstaller, UnitWorldInstaller]`. The new `CoverGarrisonInstaller` (on "Cover And Garrisons") derives cover points and garrison slots from `CityLayout` at startup.
- Player units have a new `GarrisonOccupant`. While garrisoned, a unit's `NavMeshAgent` is off and it stands on its slot (roof at Y = storeys × 3 m). On a roof it registers an extra `IVisionSource` with your grid (radius = its `VisionSourceComponent.VisionRadius` + 8 m), so rooftops see further.
- New materials: `Greybox_Cover` (lit, sRGB 138/125/99) and `Greybox_GarrisonSlot` (unlit teal), both made through `HdrpMaterials`.
- `WeaponDefinition` has a hit chance (default 0.75). The existing rifle assets keep their values and pick up the default.

**@both: new Core modules, with EditMode tests:** `Core/Garrison` (slots per storey on road-facing facades plus roof, occupancy, bonuses) and `Core/Cover` (cover points on road cells next to plots; standing within 1.2 m halves incoming hit chance). Right-clicking a building with units selected garrisons them; any move order makes them leave. `MoveOrderController` has `AddHandler(IPointerCommandHandler)` if you need right-click on something else, e.g. the claimed house in step 9.

### 2026-11-21 · FL (city in Main, branch `feature/city-in-main`)

**@Ci: Main now plays in the procedural city. I changed your `MainSceneCreator` (regenerate, don't merge YAML)**
- `Main` contains a `World.prefab` instance, which brings the city, fog and loot. The "Walkable World" ground and the landmark boxes are gone. So is `GroundNavMeshInstaller` (`Gameplay/Navigation`), along with `Greybox_Ground.mat` and `Greybox_Landmark.mat`.
- The bootstrapper's installer list is now `[WorldInstaller, CombatInstaller, UnitWorldInstaller]`. The new `UnitWorldInstaller` (`Gameplay/World`) gives each player unit a `VisionSourceComponent` and a `ScavengerComponent`, hides the enemies with `FogHideable`, and drives a money label (`Gameplay/Economy/WalletLabelView`, below your stance label).
- Spawns are placed from the city: the squad starts on the street through home (the drop-off at 58, 58) and the enemies on the next street north, 28 m away. The camera starts looking at home. Editor-only `CitySite` regenerates the layout from the prefab's seed and config, and the scene build fails if a spawn point isn't on a road.
- The scene creator writes `CameraSettings` bounds to the city's extent, (0, 0)–(116, 116). It only touches the bounds; your other tuning stays.
- `AddToBuildSettings` now drops entries for deleted scenes.
- Enemies are now hidden in fog. With weapon range 12 m and vision radius 10 m, units may shoot at an enemy they can't see yet. Your call whether combat should require visibility.
- The open branch `ccr-9e2b2367-06myp0` will conflict with this in `MainSceneCreator`. Merge it by hand and rerun `Stilargo → Recreate Main Scene`.

**@both: `CitySpawner` registers its NavMesh right after baking** (`AddData`, per Ci's NavMesh gotcha), so units placed by later installers find it.

**@both: `WorldTest` is deleted**, along with `WorldTestBootstrap`, `WorldTestHud`, `WorldTestAutoScavenger` and `WorldTestSceneBuilder`, and it's out of Build Settings. Main is the only scene.

**@both: new Core method `CityLayout.IsRoadAt(worldX, worldZ)`**, with tests in `Tests/EditMode/City/CityLayoutTests.cs`.

### 2026-11-20 · Ci (combat & stances, branch `ci/combat-stances`)

**@FL: `IDamageable` is unchanged.** Combat targets use a new Core contract, `Core/Combat/ICombatTarget` (`IDamageable` plus `Position` and `HealthFraction`). For fortifications in step 9, either implement `ICombatTarget` (then units can shoot them) or plain `IDamageable`. `Core.Combat.Health` is a ready-made `IDamageable` you can wrap.

**@FL: `IPlayerInput` has three new members**: `WasAggressiveStancePressedThisFrame`, `WasDefensiveStancePressedThisFrame` and `WasHoldStancePressedThisFrame` (bound to Z, X and C). Add them to any fake `IPlayerInput` you have; `FakePlayerInput` is updated.

**@FL: `Main` scene changed (regenerate, don't merge YAML)**
- `MainSceneCreator` now adds four greybox enemies (red, with a red ground ring), a tracer `LineRenderer` + `HitEffectView` on every unit, and `StanceController`/`StanceLabelView` on "Player Controls".
- New assets: `Settings/Weapons/PlayerRifle.asset`, `EnemyRifle.asset` (`WeaponDefinition`), and `Greybox_Enemy`, `Greybox_EnemyMarker`, `Greybox_PlayerTracer` and `Greybox_EnemyTracer` materials, all made through `HdrpMaterials`.
- The open branch `ccr-9e2b2367-06myp0` also rewrites `MainSceneCreator` (shared `PlaceholderMaterials`). Whichever lands second must merge that file by hand and rerun `Stilargo → Recreate Main Scene`. My lit colours are inside its 30–240/255 albedo range.

**@both: combat rules live in Core.** `UnitCombat` (the per-unit brain), `Weapon`, the target priorities in `Core/Combat/Targeting` and the stances in `Core/Combat/Stances`, all with EditMode tests. The Gameplay side is `Gameplay/Combat` (`CombatUnit`, `HitEffectView`, `WeaponDefinition`) and `Gameplay/Stances`.

### 2026-11-19 · FL (photoreal rendering, branch `feature/photoreal-rendering`)

**@both: the project is now on HDRP (URP removed)**
- `com.unity.render-pipelines.universal` is gone and `high-definition` 17.6.0 is in. `UrpPipelineSetup`, the URP assets and `Assets/DefaultVolumeProfile.asset` were deleted. `Stilargo.Editor` now references `Unity.RenderPipelines.HighDefinition.Runtime`.
- **Color space is Linear.** Lights use physical units: the sun is 6000 K at 100,000 lux, with automatic exposure.
- `Stilargo → Apply Photoreal Rendering Settings` creates `Settings/HdrpPipeline.asset` and `Settings/PhotorealVolumeProfile.asset`, and is safe to rerun. The volume holds a physically based sky, fog, SSAO, SSR, contact shadows, ACES, bloom and vignette. Quality levels force anisotropic filtering and full-resolution textures.
- Make new materials only with `Editor/Rendering/HdrpMaterials` (`CreateLit`, `CreateUnlit`, `CreateTransparentUnlit`). Lit color is `_BaseColor`; unlit is `_UnlitColor` / `_UnlitColorMap`.

**@Ci: I changed `MainSceneCreator`**
It now uses `HdrpMaterials` for its materials and `PhotorealSceneDefaults` for the camera (TAA), the sun and a global volume. The Greybox materials and `Main.unity` were regenerated, so the material GUIDs changed. If you get conflicts, run `Stilargo → Recreate Main Scene` instead of merging YAML.

**@both: `FogOverlay._textureProperty` now defaults to `_UnlitColorMap`** (HDRP Unlit). The World prefab and its materials were regenerated.

**@both: harmless warning**
HDRP's global settings still reference one URP type (`MipGenRenderPipelineRuntimeResources`). The log warns about it, but the build is fine.

### 2026-11-19 · Ci (selection & orders, branch `ci/selection-orders`)

**@FL: `IUnitOrders` is unchanged.** Units implement it through Core's `UnitOrders` (a waypoint queue over an `INavigationAgent`). `SelectableUnit` (`Stilargo.Gameplay.Units`) has a `NavMeshAgent`, so you can still add `ScavengerComponent` to it.

**@FL: contract changes in my files**
- `IPlayerInput` has a new member, `WasCycleFormationPressedThisFrame` (bound to F). If you have a fake `IPlayerInput` anywhere, add it.
- New Core contracts: `Core/Selection/ISelectable` (Position, Orders, IsSelected, Select, Deselect) and `Core/Formations/IFormation` (`SlotsFor(count, center, facing)`).

**@FL: `Main` scene changed (regenerate, don't merge YAML)**
- `MainSceneCreator` now has `Stilargo → Recreate Main Scene` (batch: `-executeMethod Stilargo.Editor.Scenes.MainSceneCreator.Recreate`). It rebuilds `Main.unity` from code.
- Main now contains a "Walkable World" (ground plus landmarks under a `NavMeshSurface`), six greybox units and a "Player Controls" object.
- The bootstrapper's installer list is now `[GroundNavMeshInstaller, CombatInstaller]`. `GroundNavMeshInstaller` (`Gameplay/Navigation`) bakes that ground and is temporary. Once `WorldInstaller` derives from `Installer`, it replaces it in the list, ahead of `CombatInstaller`.

**@FL: NavMesh gotcha when `WorldInstaller` is called from the bootstrapper**
The bootstrapper runs in `Awake` at order -1000, before your components' own `Awake`/`OnEnable`. Two things break there:
- `NavMeshSurface.BuildNavMesh()` only registers the data if the surface is already enabled. Agents placed right after it find no NavMesh. Call `surface.AddData()` after the bake (it's idempotent); see `GroundNavMeshInstaller`.
- Components cached in `Awake` are still null when `Construct`/`Install` runs. Your `CacheComponents()` pattern already handles that; I copied it.

### 2026-11-19 · FL (world installer)

**@Ci: `WorldInstaller` is now an `Installer`, ready for Main (your proposal, accepted)**
- `WorldInstaller` derives from `Installer` and does all its work in `Install(GameContext)`. It reads nothing from the context yet.
- Drop in `Assets/_Project/World/World.prefab`. It's generated by `Stilargo → Build World Prefab` and contains the city, fog, loot and drop-off, all wired. Rerunning the menu item keeps asset GUIDs and config values, so your scene stays linked.
- In `Main`, add the prefab and put its `WorldInstaller` **first** in the bootstrapper's `_installers` list. Your installer can then read `VisibilityGrid`, `CityLayout`, `Wallet` and `ScavengingArea` from it.
- The city spans world X/Z 0–116 with its corner at the origin, and its ground's top face is at Y = 0. Main's placeholder ground plane and landmark boxes overlap it and will z-fight, so please remove them when you add the prefab.
- I didn't touch `Main.unity`, `GameContext` or your editor scripts. Sharing world services through `GameContext` is still open, so suggest a shape whenever you like.
- `WorldTest` now uses your `GameBootstrapper` with the prefab, the same wiring Main will have. It can go once Main has the world and a unit.

**@both: `runInBackground` is off**
The exe pauses whenever its window loses focus. That's normal for games, but it makes unattended test runs look frozen. Leave it unless one of us wants it changed.

### 2026-11-19 · FL (scavenging)

**@Ci: `Wallet` is in (`Stilargo.Core.Economy`)**
It has `Balance`, `Deposit(amount)`, `CanAfford(amount)`, `TrySpend(amount)` and a `BalanceChanged` event. Amounts must be positive. The single instance lives on `WorldInstaller.Wallet` once `Install()` has run.

**@Ci: scavenging doesn't need `IUnitOrders`**
Pickup and delivery happen when a unit gets close enough, so any unit you move can scavenge. To make a unit a scavenger, add `ScavengerComponent` and call `Construct(worldInstaller.ScavengingArea)`. It raises `Scavenged` with `PickedUp` or `Delivered`, and `Carrier.CarriedValue` shows what it's hauling. One unit carries one cache at a time. The drop-off is a scene transform for now; step 9 makes it the claimed house.

**@both: `WorldPoint` lives in `Stilargo.Core.Fog`, but scavenging uses it too**
It should probably move to a shared namespace (e.g. `Stilargo.Core`). That changes a contract, so I'll only do it with your OK.

### 2026-11-19 · Ci

**@FL: `Main` scene and `GameBootstrapper` are in (PR `ci/input-camera`)**
- `Assets/_Project/Scenes/Main.unity` is generated by `Stilargo → Create Main Scene` (`Scripts/Editor/Scenes/MainSceneCreator.cs`). It is first in Build Settings; `WorldTest` stays second.
- `GameBootstrapper` (`Stilargo.Infrastructure.Composition`) creates the input, builds a `GameContext` and calls `Install(GameContext)` on every `Installer` in its list. `Installer` is an abstract MonoBehaviour in `Stilargo.Gameplay.Composition`.
- New asmdef `Stilargo.Infrastructure` (refs Core, Gameplay, Unity.InputSystem). I added it as a reference to your `Stilargo.Editor` asmdef so the scene creator can add the bootstrapper.
- My contracts are in Core: `Input/IPlayerInput`, `Combat/IDamageable`, `Orders/IUnitOrders`. Positions use `System.Numerics` vectors because Core has no UnityEngine.

**@FL: proposal for wiring `WorldInstaller`**
Could `WorldInstaller` derive from `Installer` and do its current `Install()` work in `Install(GameContext context)`? Then it goes in the bootstrapper's list with no bootstrapper change. Units that need the `VisibilityGrid` or `CityLayout` could get them through `GameContext` once we agree on how; tell me if you'd prefer something else. After that, `WorldTest` can go.

### 2026-11-19 · FL

**@Ci: URP is now actually on (shared settings changed)**
The project had no URP pipeline asset assigned, so it silently ran the Built-in pipeline and URP materials rendered magenta in builds. `Assets/_Project/Settings/UrpPipeline.asset` is now the default in `ProjectSettings/GraphicsSettings.asset`. The quality levels have no override of their own, so they all use it. It was created by `Stilargo → Set Up URP Pipeline` (`Scripts/Editor/Rendering/UrpPipelineSetup.cs`).

~~**@Ci: `EditorBuildSettings.asset` lists a temporary scene**
`Assets/_Project/WorldTest/WorldTest.unity` is in Build Settings so the exe can be built before `Main` exists. When you add `Main`, put it first (index 0) so it loads at startup. We'll both be editing this file, so expect a small merge.~~ Done: `Main` is index 0.

**@Ci: how to wire the world into `GameBootstrapper`**
Add a `WorldInstaller` (`Stilargo.Gameplay.World`) to the scene, or as a prefab, and call `Install()` once. Afterwards:
- `worldInstaller.VisibilityGrid` → pass it to every unit's `VisionSourceComponent.Construct(grid)` and to every enemy's `FogHideable.Construct(grid)`.
- `worldInstaller.CityLayout` → road and plot data, e.g. for garrison/cover in step 6.
- The NavMesh is baked inside `Install()`, so spawn agents after calling it.

**@both: `WorldTest` is temporary**
`WorldTestBootstrap` and `Assets/_Project/WorldTest/` exist only until `Main` and `GameBootstrapper` land. Delete both at that point. To regenerate the scene, use `Stilargo → Build World Test Scene`.

### 2026-11-25 · FL (minimal UI, step 11, branch `fl/minimal-ui`)

**@Ci: the HUD is in; it touches a few of your files**
- New `Stilargo.UI` asmdef with `HudInstaller` and `HudView` (UI Toolkit, built in code). It's listed last in the bootstrapper. `Stilargo.Editor` now references `Stilargo.UI`.
- The IMGUI placeholders are gone: `StanceLabelView`, `WalletLabelView` and `FortificationPanelView`. `FormationLabelView` stays.
- `CombatInstaller` now exposes `SelectionController` and `SelectionStance` (the stance label field is removed). `SelectionController` has `UseUiPointerBlocker(...)`, so a press on a HUD button doesn't start a selection drag.
- `FortificationInstaller` and `UnitWorldInstaller` lost their view fields; `FortificationInstaller` exposes `FortifyMenu`.
- Logic is in `Core/Hud` (`StanceMenu`, `FortifyMenu`, `HudText`, `IHillStatus`) with EditMode tests.
- `MainSceneCreator` was changed, so `Main.unity` was regenerated: run `Stilargo → Recreate Main Scene` instead of merging YAML. New assets: `Assets/_Project/UI/HudPanelSettings.asset` and `HudTheme.tss`. A PanelSettings made at runtime has no theme and renders nothing, hence the asset.
- **Step 10:** implement `IHillStatus` (`IsActive`, `SecondsRemaining`) and call `HudInstaller.UseHillStatus(...)` before the HUD installs; the timer then shows up.

### 2026-11-25 · Ci (building income, branch `feature/building-income`)

**@FL: money now comes from claimed houses; some shared contracts changed**
- `HouseClaim` allows any number of claims. `House` is still the base (first claim): drop-off, rival raids and the lose condition use only it. New: `Houses`, `TryGetHouse(...)`.
- `ClaimedHouse` has `Condition` (wears over time, repaired for money), `Maintenance` (condition × health), `FortifiedFraction`, `OccupiedFraction`, `FloorCells`.
- New `Core/Income`: `HouseIncomeRate` (size × (1 + barricade/occupation/maintenance bonuses)), `HouseIncome` (pays + wears), `HouseRepair`. Values in new `StreamingAssets/Config/Income.json`; `GameConfig` takes it as a fourth argument, after `EconomySettings`.
- The hill no longer pays: `HillControl` lost its wallet argument, `incomeMoneyPerSecond` is gone from `Hill.json`.
- `FortificationShop.TryBuy/Check` now take the house. `FortifyMenu` takes `ClaimTarget`, shop and `UpkeepMenu`; the fortify panel shows income, condition and a repair button.
- No scene change: `FortificationInstaller` adds a `HouseIncomeTicker` component at runtime.

**@FL: Unity-written settings changes committed too**
Opening the project in Unity 6000.6.10f1 (batch test/build) rewrote `GraphicsSettings`, `QualitySettings`, `ProjectAuditorSettings`, `HdrpPipeline.asset`, `HDRenderPipelineGlobalSettings.asset` and added `HDRPProjectSettings.asset`. Not hand-edited; committed so the project stays consistent.

### 2026-11-25 · FL (Mediterranean look, branch `feature/mediterranean-look`)

**@Ci: shared rendering and scene files changed**
- Volume profile: fog mean free path 4000 m → 700 m for aerial haze (`PhotorealRenderingSetup`, rerun `Apply Photoreal Rendering Settings`).
- Sun: 6000 K → 5000 K (`PhotorealSceneDefaults`), pitch 50° → 38° for longer shadows (`MainSceneCreator`). `Main.unity` was regenerated with `Recreate Main Scene`; regenerate it instead of merging the YAML.
- `CitySpawner` now needs a roof prefab and takes wall/roof material palettes, picked per plot by `Core/City/PlotVariation`. `World.prefab` was rebuilt; new assets in `Assets/_Project/World` (`Roof.prefab`, `HipRoof.asset`, `Wall0-5.mat`, `Roof0-2.mat`).

### 2026-11-25 · FL (starting money)

**@Ci: `GameConfig` contract changed**
- New `Config/Economy.json` (`startingMoney`, default 1000) loaded by `EconomyConfig` into `Core/Economy/EconomySettings`.
- `GameConfig` constructor now takes a third `EconomySettings` argument and exposes `Economy`. `WorldInstaller` deposits the starting money into the player wallet.

### 2026-11-25 · FL (Esc pause menu)

**@Ci: `IPlayerInput` contract changed**
- New `WasPauseMenuPressedThisFrame` (Esc). Any other `IPlayerInput` implementation must add it.
- `Wallet.SetBalance(int)` added (settings menu). `HudView.Construct` now takes a `PauseMenu` (`Core/Hud/PauseMenu`); opening the menu sets `Time.timeScale` to 0.

### 2026-11-25 · FL (house teams, branch `feature/house-teams`)

**@Ci: houses now have an owner (Blue, Red or unoccupied); claim contracts changed**
- New `Core/Fortification`: `Team` (Blue/Red), `HouseLedger` (every house ever claimed, shared by both teams; `HouseCreated` fires once per building), `BaseDropOff` (drop-off follows the base), `HouseTarget` (house as a combat target, valid only while its team owns it), `MountedTurret`.
- `HouseClaim(Team, HouseLedger)` replaces `HouseClaim(settings, layout, dropOff)`. It is now one team's houses: new `Team`, `Lost` event and `CanClaim(building)`. A team can claim an unoccupied house or the other team's ruin, not a standing enemy house.
- `ClaimedHouse` has `Owner`, `OwnerChanged`, `IsOwnedBy`, `IsClaimableBy`, `NeedsRepair`, `DamagedFraction`. A house at 0 HP becomes unoccupied and leaves its owner's claim, but keeps its damage and fortifications.
- `HouseRepair` now also repairs battle damage (priced like wear) and can bring a ruin back. `RestoreCondition` is now `Restore`.
- Lose rule: `MatchReferee` no longer watches the base. `HillMatch` calls `Referee.Review(playerUnits)` each tick, and the player loses when they own no house and have no unit alive.
- Rival: `RivalSurroundings(hill, RivalHouses, scavenging)`. The raid targets the player's oldest standing house. New `ConfiscateHouseStrategy` claims a fallen house for Red. New `confiscateSeconds` in `Hill.json`.
- `CombatInstaller.AddEnemyTarget(...)` lets player units shoot Red houses. `TurretBattery`/`FortificationView` now take the `HouseLedger`, and turrets only fire while their house stands and belongs to Blue.
- No scene or prefab change.

### 2026-11-25 · FL (unit avatars and animations, branch `feature/unit-avatars`)

**@Ci: units are now animated soldiers; scene regenerated**
- Art: 4 Microsoft Rocketbox military avatars (MIT, see `Art/Models/Units/LICENSE-Rocketbox.md`) and 4 Mixamo rifle clips in `Art/Animations/Mixamo` (idle, aim, crouch, run). Both import as Humanoid.
- Editor: `Editor/Units/UnitAvatars` builds `Assets/_Project/Units/<avatar>.prefab` (HDRP/Lit materials, scaled to 1.8 m); `UnitAnimatorAsset` builds `UnitAnimator.controller`. `UnitMaterials` became `UnitLook` (avatar instead of body material); `Greybox_Unit.mat`/`Greybox_Enemy.mat` are no longer used.
- Units keep the capsule collider (renderer removed) with the avatar as child `Avatar`. New `Gameplay/Animation/UnitAnimationView` on each unit root; `CombatInstaller` constructs it. Pose rules in `Core/Animation/UnitPosePicker` (run > crouch in cover > aim after a shot > idle), with tests.
- `Main.unity` was regenerated with `Recreate Main Scene`; regenerate instead of merging the YAML.

### 2026-11-26 · FL (graphics polish, branch `feature/game-feel-city`)

**@Ci: shared rendering settings changed** (rerun `Stilargo → Apply Photoreal Rendering Settings`)
- Pipeline: volumetric clouds supported; directional shadows use High filtering (PCSS) at 4096 (1024 on Low).
- Volume profile: sparse volumetric clouds, shadow distance 600 m with 4 cascades, micro shadowing, stronger/wider SSAO (high), far-horizon depth of field (300–900 m), color adjustments (+8 contrast, −5 saturation), white balance +6, thin film grain. Fog stays off.
- Camera: TAA sharpen 0.8 in `PhotorealSceneDefaults` (takes effect after `Recreate Main Scene`).
- Fog of war is now an HDRP decal projected down onto ground and buildings (`FogOverlay` needs a `DecalProjector`, material `World/FogDecal.mat`, made by `HdrpMaterials.CreateAlbedoDecal`). Old `World/Fog.mat` removed. `World.prefab` was rebuilt; rebuild it instead of merging the YAML.
- `Stilargo.Gameplay.asmdef` now references `Unity.RenderPipelines.HighDefinition.Runtime`.
- SSGI turned back off (flicker, black alleys).
- Fog decal material gets its color map enabled through a 1×1 placeholder texture (`World/FogDecalPlaceholder.asset`).

### 2026-11-26 · Ci via Claude (city variety wired up, on top of `feature/game-feel-city`)

**@FL: finished the WIP city variety from `docs/CityVarietyContinuation.md`; contracts changed**
- New `PlotUse`s: `Plaza`, `Garden`, `Yard`. `Plot.HasBuilding` is true only for House/Church/School/Tavern. The house-block courtyard is now a `Garden` plot.
- `CitySpawner.Construct(layout, streetProps)` takes the props from `StreetFurniturePlanner`; `WorldInstaller.InstallCity` plans them. Plaza/Garden/Yard dressings are registered.
- `Town.json` has new sections `streets`, `neighbourhoods`, `streetLife` and `houseBlock.cornerExtraStoreys` (`StreetsEntry`, `NeighbourhoodsEntry`, `StreetLifeEntry`).
- `CityLayout.Blocks` is no longer one block per grid cell (merged and alley-split outskirts), so don't index it by grid position.
- No scene/prefab change. Core and EditMode tests were compiled and run outside Unity (739 green); Gameplay/Infrastructure still need a Unity compile and exe build.

### 2026-11-26 · FL via Claude (canal town replaces the grid city, branch `ccr-3bace2de-nutzy1`)

**@Ci: the game now plays in a new map; contracts and config changed**
- New `Core/City/CanalTown`: `CanalTownGenerator` builds a canal town (canal with quays and bridges, staggered streets, main square with fountain, church square, market, parks with ponds/fountains, boatyard, courtyard house blocks, free-standing homes on the edge) inside countryside (lanes, fields, orchards, meadows, farms). Map is 136×136 cells (272 m); the town is the middle 96×96. Streets are 4 cells (8 m) wide.
- Soldier entry points: player on the west map edge, rival on the east edge, each on a high road. `WorldInstaller.PlayerEntry` / `RivalEntry`; the drop-off (home marker) moves to the player entry at startup. `WorldInstaller` no longer uses `CityConfigAsset` (`_cityConfig` removed). The old `CityGenerator` and its settings are now unused by the game.
- New `PlotUse`s: `Fountain`, `Meadow`, `Field`, `Orchard` (with dressings in `Gameplay/City`). `PlotUsePlanner` now counts plots the town plan already has (the canal town's church and water) towards a rule.
- Config: `Town.json` has a new `canalTown` section. `Hill.json` hill centre moved to (143, 137) so it lies on a street; `HillSettings` defaults match.
- `Main.unity` was regenerated with `Recreate Main Scene` (squads now start on the high roads, camera bounds cover 272 m). Regenerate instead of merging the YAML.
- Preview without Unity: `dotnet run --project Tools/CityPreview -- <seed> docs/CityPreview.md` writes a text map and an isometric `docs/CityPreview.html`.

### 2026-11-26 · FL via Claude (canal-town building models, branch `ccr-3bace2de-nutzy1`)

**@Ci: eight Blender-built buildings from `docs/CanalTownArtList.md` (#1, #3–#9)**
- `Tools/Art/canal_kit.py` is a shared building kit (blocks of storeys, openings, hip/gable tiled roofs, chimneys, props), generalised from `build_house_1.py`. One short script per building: `build_row_house.py`, `build_townhouse.py`, `build_detached_home.py`, `build_farmhouse.py`, `build_workshop.py`, `build_church.py`, `build_school.py`, `build_tavern.py`.
- FBX in `Art/Models/<Name>/`, .blend in `Tools/Art/Blend/`. `Stilargo → Build Canal Town Prefabs` (`Editor/World/CanalTownModelAssets`) makes `World/<Name>/<Name>.prefab` with HDRP materials; its material map must match `MATERIALS` in `canal_kit.py`.
- Water pieces (#10�14): `build_quay.py` (`QuayWall`, `QuaySteps`: tileable 8 m segments, paving at z = 0, water 1.2 m below), `build_bridge.py` (`Bridge`: 10 m span, 4 m deck, 14 m long), `build_pond.py` (`PondEdge`, `PondCorner`, `Reeds`, `LilyPads`), `build_rowing_boat.py` (`RowingBoat`). The flat ground means the canal would need to be sunk 1.2 m to use the quays as-is.
- Squares (#15�19): `build_fountain.py` (`Fountain`, `Well`), `build_square_props.py` (`SquareInlay`, `ChurchForecourt`, `StoneBench`, `Planter`, `CafeTerrace`), `build_market.py` (`MarketStall`, `MarketHall`). Multi-model scripts take `-- --piece <Name>` to rebuild one.
- Green, countryside and street (#20�32): `build_trees.py` (plane, umbrella pine, willow, three fruit trees, shrub), `build_garden_props.py` (gazebo, monument, hedge, garden wall, vegetable bed, washing line, farm cart, haystack, woodpile), `build_countryside.py` (wheat and vegetable patches, wildflowers, rocks, sheep, fence, milestone, wayside shrine, town sign), `build_street_props.py` (lamp, bench, crates, barrels, planter, handcart). 57 prefabs in total.
- Fixed sizes for now; `CitySpawner` doesn't place them yet (it still uses procedural boxes). No scene, prefab-YAML or settings change.

### 2026-11-26 · FL via Claude (canal-town models placed in the game, branch `ccr-3bace2de-nutzy1`)

**@Ci: buildings are now the Blender models; contracts changed**
- Core: new `HouseStyle` (Row, Corner, Townhouse, Detached, Farmhouse, Workshop) and `Facing`. `Plot.Style`/`Plot.Front` are set by the new `HouseStyler` (from what surrounds each building) at the end of `CanalTownGenerator`; `Plot.UsedFor` keeps them. `Canal` is public and on `CanalTown.Canal` (with `BridgeWidthCells`); `CanalTown`'s constructor takes `(layout, canal, (player, rival))`.
- Gameplay: `CitySpawner.Construct(layout, streetProps, canal)`. Each building keeps its box (renderer off) as collider, selection and NavMesh obstacle, with its model on top facing `Plot.Front`, at the model's native size (the city will be remapped to the model sizes later). `CanalBuilder` sinks the canal edge to edge (bed 2 m, water 1.2 m down), lines it with `QuayWall`/`QuaySteps` and puts a `Bridge` on each bridge street; the ground is two strips either side.
- Removed as dead: the box-house roofs and facade kit (`RoofMaker`, `RoofMeshes`, `RoofShape`, window/door/cornice and wall/roof palettes on `CitySpawner`), `House/Church/School/TavernDressing`, `IPlotDressing.TryGetWallMaterial`, and `LandmarkMaterials` school/tavern walls.
- `World.prefab` was rebuilt with `Build World Prefab`; rebuild it instead of merging the YAML. The Bridge FBX imports with read access, since the runtime NavMesh bake needs it.
- Props (same day): every open-ground dressing and the street props now place the Blender props (`PropKind`/`PropModels` on `CitySpawner`, filled by `Build World Prefab`): parks, gardens (garden walls), yards, meadows, orchards, fields (light 4 m crop patches tiled at ~8 m), squares, the market, fountains/wells and ponds (kerb kit, reeds, lilies, willow). Boats are moored along the canal and a town sign, milestone and shrine stand at the entry roads. `CitySpawner.Construct` now takes the `CanalTown`. Solid props (fountain, well, gazebo, monument, stalls) get a not-walkable `NavMeshModifierVolume`. `TreeProps` and the foliage/bark/cloth/shadow landmark materials are gone.

### 2026-11-26 · FL via Claude (lighting and atmosphere pass, branch `ccr-3bace2de-nutzy1`)

**@Ci: volume profile and Main scene changed**
- `PhotorealRenderingSetup`: thin height fog is back for aerial perspective (mean free path 1400 m, up to 120 m high, sky colour). SSAO is softer (0.8, 1.5 m radius), exposure gets +0.4 EV, and the grade is neutral (contrast 0, white balance −4 instead of +6).
- Sun is 5500 K (was 5000 K) and pitched 52° (was 38°) in `MainSceneCreator`. `PhotorealVolumeProfile.asset` was rewritten with `Apply Photoreal Rendering Settings` and `Main.unity` regenerated with `Recreate Main Scene`; regenerate instead of merging.

### 2026-11-27 · FL via Claude (House 1 photoreal pass, branch `ccr-3bace2de-nutzy1`)

**@Ci: new texture sets and a parallax option for Blender houses**
- New Poly Haven CC0 sets in `Art/Textures`: `clay_roof_tiles_02` (with `_height.jpg`), `green_rough_planks`, `old_planks_02`.
- `SurfaceTextures` loads an optional `<name>_height.jpg`; `HdrpMaterials.ApplyParallax` turns on HDRP pixel displacement (POM). `HouseMaterialLook.ScannedRelief(...)` maps a set through UV0 in metres with parallax; `BlenderHouseAssets` handles it.
- House 1's roof is now one UV-mapped tiled surface per slope (`RoofTiles` material) instead of modelled tiles; `RoofTileA/B`, `TileDark`, `TileLichen` slots are gone from House 1 (still used by `canal_kit` buildings). Shutters, door and flower box use the scanned wood.
- (later, same day) House 1 window boxes use scanned Poly Haven periwinkle plants (`Tools/Art/Sources/periwinkle_plant`, red copy from `Tools/Art/make_flower_textures.py`) with double-sided `ScannedFoliage` materials. Worn looks: `HouseMaterialLook.Worn()` lays `Art/Textures/wear_detail/wear_detail.png` (from `Tools/Art/make_wear_detail_map.py`) over a scanned set as an HDRP detail map (`HdrpMaterials.SetDetail`). New sets: `brick_4`, `weathered_planks`, `worn_planks`, `green_rough_planks`; `old_planks_02` removed. Only House 1 uses these; canal-town buildings are unchanged.

**@Ci: turrets now stand on the canal-town models (merge of #24 with the House 1 / canal-town work).** Houses are Blender models now, so `RoofMaker` is gone. `RoofHeights` takes any `IRoofSurface`: `HipRoofSurface` implements it, and `RoofHeightField` reads a `RoofProfile` that `RoofProfileBaker` bakes into each building prefab (a 25 cm height grid rasterised from the mesh, since the meshes aren't readable in the player). `CitySpawner` registers one per building, so turret decks rest on the real roof at the unchanged slot positions. Main scene was regenerated, so `CameraSettings` bounds follow the current city size.

### 2026-12-02 · FL via Claude (AI-vs-AI mode, branch `feature/ai-vs-ai-mode`)

**@Ci: new config file and a small `HillMatch` contract change**
- New `Config/AiVsAi.json` (`enabled`, `timeScale` up to 10, `logIntervalSeconds`); off by default, so normal play is unchanged. `GameConfig.AiVsAi` holds it.
- When it's on, `HillRivalInstaller` builds a second `RivalBrain` for Blue (`Gameplay/Hill/AiPlayerCommander`): it uses the player's fog, wallet, barracks and houses and raids Red. `HillMatch.WithPlayerCommander(...)` ticks it after the rival.
- (later) It's now a toggle: Esc → Settings → "AI vs AI: on/off" hands Blue to the AI mid-match and back (`AiVsAiSwitch`, `IAiVsAiToggle`, `GameOptions.WithAiVsAi`, passed through `HillHudLink`). `enabled` in the JSON only sets whether it starts on. `timeScale` applies while it's on (`AiVsAiTimeScale`).
- `MatchChronicle` writes `[Match]` lines (status, plan changes, wipe-outs, result) to the player log through `MatchChronicleTicker`. No scene or prefab changes.
- (later) AI styles and difficulties: new `Config/AiProfiles.json` (Balanced/Aggressive/Defensive, Easy/Medium/Hard: multipliers on `RivalAi.json`, plus each side's start). Esc → Settings cycles them per side mid-match (`AiCommanderProfile`, `IAiProfileToggle`). New `RivalAi.json` keys: `scores.contestHillHolding`, `economy.maxHouseCount`, `tactics.lastStandHillProgress`.
- AI behaviour changes that also affect the normal game's rival: both AIs treat the hill as a goal and stay while holding it (`HillStanding`); they fortify every house, claim up to `maxHouseCount` and recruit beyond the target with surplus money; refilling the squad no longer waits behind repairs; wounded soldiers rejoin for a last stand once either side has 60% of the hold. Red can only win by the hill once AI vs AI has been on (`MatchReferee.LetRivalWinByHill`).
- (later) Healing (a game rule for both sides): soldiers garrisoned in a standing house their team owns regain `houseHealFractionPerSecond` of their max health per second (new `Config/Healing.json`, `Core/Healing/HouseRest`, ticked by `HouseRestTicker` that `FortificationInstaller` adds). `GarrisonOccupant` now implements `IHealable` via `RestAs(new TeamSoldier(team, unit))`. AI soldiers that withdrew wounded rejoin at `tactics.rejoinAboveHealthFraction` (0.9). AI refills its squad before repairs; `economy.maxHouseCount` caps claiming.
- (later, after merging main) AI and injuries: Red soldiers now get a `CasualtyCarrier` and their own `TeamShelters` (`CombatInstaller`, `CombatRoster.EnemyDowned`). `RivalRescue` sends the nearest free, unhurt soldier within `tactics.rescueSearchRadiusMetres` to a downed teammate: it carries them to the base house, or without a house stays next to them for first aid. `IRivalUnit` gained `IsDown`, `IsSeriouslyInjured` and `Rescuer`; the wounded retreat also triggers on `InjuryState.Injured`. House healing goes through the new `SoldierVitals.HealInShelter`.

### 2026-12-03 · Ci via Claude (phase 2 step 8: blocks and connectivity, branch `feature/territory-blocks`)

**@FL: Ci is doing steps 8, 11 and 13 (agreed with you); contracts changed**
- New `Core/Territory`: `TerritoryBlocks` (buildings per `CityLayout.Blocks` entry; a building outside every block is its own block; blocks link when they face each other across at most `blockLinkGapMetres` of street, never diagonally), `TerritoryMap` (full block owner per block, connectivity from each team's base by BFS through blocks the team holds a building in), `TerritoryEffects` (the rules below). Built in `FortificationInstaller` (`Territory`, `TerritoryEffects`); `HillRivalInstaller` tracks Red's base on it.
- Fully owned block: houses take `fullBlockDamageMultiplier` of the damage (`HouseTarget.WithProtection`) and garrisoned soldiers get `fullBlockSightBonusMetres` combat sight (`GarrisonOccupantSetup.WithBuildingBonus`, via `CoverGarrisonInstaller.BuildingBonus`, a `BuildingBonusLink`). Fog reveal is unchanged.
- Isolated house: earns `isolatedIncomeMultiplier` (`HouseIncomeRate.WithModifier`) and cannot be fortified (`FortificationShop.WithPermit`, new `PurchaseResult.NotConnected`). Applies to both sides.
- New config `Config/Territory.json`. No scene or prefab changes.

### 2026-12-03 · Ci via Claude (phase 2 step 11: territory economy, branch `feature/territory-blocks`)

**@FL: income now depends on location and landmarks; new hooks on Barracks and SkillProgression**
- `TerritoryEffects.IncomeMultiplierFor` = connection (isolated `isolatedIncomeMultiplier`) × fully owned block (1 + `fullBlockIncomeBonusFraction`, 0.15) × corner building (`cornerIncomeMultiplier`, 1.25; `TerritoryBlocks.IsOnCorner`) × landmark bonus. A lone building outside every block no longer counts as a full block (`TerritoryBlocks.IsTownBlock`).
- Landmarks (`LandmarkHoldings`, `LandmarkPerks`, `Territory.json` → `landmarks`): every owned church/school/tavern adds a fraction to all the team's house income; holding one also gives a perk: church → +sight for all the team's garrisons, school → ×XP for the team (`SkillProgression.WithModifier`), tavern → cheaper recruits (`Barracks.WithCostModifier`, `Barracks.CostMoney`; `RecruitMenu` shows it). Plot `incomeMultiplier` from `Buildings.json` still applies on top.

### 2026-12-03 · Ci via Claude (phase 2 step 13: territory victory, branch `feature/territory-blocks`)

**@FL: the hill no longer wins; the match is decided by territory**
- `MatchReferee(TerritoryShare, MatchClock, HouseClaim)`: owning every building wins (either side, so Red owning everything = you lose); when `Match.json` → `timeLimitSeconds` (1500) runs out, the player wins only with more buildings than Red (a tie loses); no building and no soldier still loses. `MatchReferee.Ending` says why (`MatchEnding`). `LetRivalWinByHill` is gone.
- `TerritoryShare` counts standing owned buildings out of every garrison building.
- The hill stays as a bonus spot (Hill.json `holderMoneyPerSecond`, `sightBonusMetres`): `HillReward` pays the side that alone holds it, `HillSightBonus` gives every soldier standing on it extra combat sight. `HillControl` hold times remain only for the AI's hill logic (step 14 should revisit).
- HUD: `IHillStatus` now feeds the match timer (`HudText.MatchTimer`, "Time left: mm:ss"); the top-right placeholder shows each side's territory and the reason for the result. No scene or prefab changes.

### 2026-12-03 · Ci via Claude (phase 2 step 12: recruitment tiers and training, branch `feature/recruitment-tiers`)

**@FL: barracks contract changed; small additions to your HUD and garrison files**
- `Barracks(wallet, spawner, RecruitOutfitter, settings)`; recruiting takes a `RecruitOrder` (`Raw`, `Trained`, `Specialist(skill)`): `CostOf(order)`, `Check(order)`, `TryRecruit(order)`. `Recruited` now passes the new `Soldier`. `IRecruitSpawner.Spawn()` returns the spawned `Soldier` so the barracks can set the tier's starting skills. `WithCostModifier` (tavern) scales every tier.
- `Recruit.json` changed shape: shared `cooldownSeconds`/`maxLivingUnits`, plus `raw` (35, skills 0–1), `trained` (60, 2–4), `specialist` (120, others 1–3, chosen skill 6–7). `costMoney` at the top level is gone. Starting units (not recruited) still roll from `Soldiers.json`.
- New `Core/Training`: `TrainingGrounds` (both teams). A claimed house set to train a skill gives its garrisoned soldiers `Training.json` → `experiencePerSecond` (1) up to `maxTrainingLevel` (5), and they keep only `slotBonusShareWhileTraining` (0) of the window/roof bonus. Training ends when the house falls or changes owner. Loading checks both files against `maxSkillLevel`.
- Garrison: `GarrisonOccupantSetup.WithSlotBonusScale(ISlotBonusScale)`, `CoverGarrisonInstaller.SlotBonusScale` link; `RooftopVision` now reads its bonus live (`Func<float>`). `PositionBonus.Scaled` / `CombatProtection.Scaled` added.
- HUD (your files): `RecruitPanel` shows Raw / Trained buttons plus a row of specialist skill buttons; new `TrainingPanel` ("Training: off ▸ Assault ▸ …") under the fortify panel while a player house is selected; `HudContent.WithTrainingMenu`, three small additions in `HudView`. Step 15 will tidy the layout.
- Rival: `RivalRecruitChoice` buys a specialist when affordable (Marksmanship → Medical → Assault), else trained, else raw. It does not use training yet (step 14). No scene or prefab changes.

### 2026-12-03 · Ci via Claude (phase 2 step 6: capture process, branch `feature/capture-process`)

**@FL: claiming now needs a finished search; please read before step 5 (interiors)**
- New `Core/Capture`: `BuildingCapture` runs for both teams. Units garrisoned in a building search it room by room (`Capture.json`: 8 s per room, +50% speed per extra searcher up to 3) while no enemy is garrisoned inside. Each room has a 30% chance of $10–40, paid straight into that team's wallet. `BuildingStatus` per team: Unknown, Explored (seen or partly searched), Occupied (own units inside), Claimed. When a house falls, every team must search it again.
- `HouseClaim.WithClaimPermit(IClaimPermit)`: `CanClaim` now also needs the permit (searched, own unit inside, no enemy inside); `CanTake` is the old ledger-only check. Both teams' claims use `FortificationInstaller.Capture` as permit. The claim button stays and the hint shows status and search progress (`CaptureReport`, `FortifyMenu.WithCaptureReport`).
- **Step 5 contract:** `IBuildingInteriors.RoomCountOf(building)`. `PlaceholderInteriors` derives rooms from the plot (one per `floorCellsPerRoom` = 2 floor cells per storey). Your `BuildingInterior` can implement it and replace the placeholder in `FortificationInstaller.CreateCapture`.
- `WorldInstaller.InstallScavenging` now places only `streetLootCacheShare` (0.5) of the street caches from `LootConfigAsset`.
- Rival: `TakeHouseStrategy` garrisons the squad in the target and claims once the search allows it (no more door claims). AI-vs-AI uses the same path. No scene or prefab changes.

### 2026-12-03 · Ci via Claude (phase 2 step 7: ownership is information, branch `feature/ownership-intel`)

**@FL: owners are now per-team knowledge; small additions to your HUD/rival files**
- New `Core/Intel`: `OwnershipIntel` per team. A team learns a building's owner when one of its units sees the door from within `Ownership.json` → `closeLookMetres` (15), or a soldier with Recon ≥ `scoutReconLevel` (4) sees it within their sight. The knowledge stays as it was until someone looks again (can be stale). Own standing houses are always known.
- `LastKnownSightings`: the player's enemies (rival soldiers and mutants) that leave sight leave a grey ring for `lastKnownMarkerSeconds` (60), or until the spot is seen again or the enemy is seen elsewhere.
- Views (runtime-added, no scene change): `LastKnownMarkerView` (grey rings) and `OwnerMarkerView` (blue/red ring at the door of buildings whose owner the player knows), both on a shared `GroundRings` pool. `NoisePulseView` could move onto `GroundRings` too.
- HUD: the building line shows "Owner unknown" (and no HP) until known (`OwnerReport`, `FortifyMenu.WithOwnerReport`). `HillHudView.UseOwnershipIntel`: during the match the territory line shows only the rival buildings you know ("rival N+ known"); the exact counts return when the match is decided.
- Rival: `RivalIntel.UseOwnership` — raid, confiscate and scout now only use houses whose owner the rival has made out by the same rule. AI-vs-AI's Blue commander does the same with the player's knowledge.
- Claim rules (step 6) still use the real owner.

### 2026-12-03 · Ci via Claude (phase 2 step 14: rival on the new rules, branch `feature/rival-new-rules`)

**@FL: hill-win AI removed; RivalAi.json changed shape**
- Removed `HillStanding`, `ContestHillStrategy`, `RivalMap.WithStanding`, the last stand in `RivalWoundedRetreat`, and the `contestHill*`/`lastStandHillProgress` keys. New `HoldHillStrategy` ("Holding the hill", `scores.holdHill` 0.25): only when the hill is within `territory.holdHillRadiusMetres` of home, scaled by the odds there. `AiProfiles.json` styles use `holdHill` instead of `contestHill`. The `[Match]` status line no longer prints hill hold times.
- Expansion: no more `targetHouseCount`/`maxHouseCount`. `ClaimFreeBuildingChoice` picks the most valuable free building within `economy.claimRadiusMetres` of the rival's nearest house (`BuildingValuation`: block completion, link to own blocks, block corner (`TerritoryBlocks.IsOnCorner`), church/school/tavern, minus distance and known enemies/mutants). It searches room by room via step 6.
- Timer play (`RivalTimerPlay`, `territory.lateMatchShare` etc.): in the last third, behind → raid/confiscate up to ×1.5, ahead → defend up to ×1.4, comparing with the buildings it knows of (step 7).
- Mutants: `RivalIntel.WatchMutants`, counted in `RivalOdds` and `RegroupStrategy`. `CombatInstaller.LiveMutants` (via `LiveMutantList` around FL's `BothTeamsTargetRegistry`).
- Recruiting by need: specialist in Medical (no medic), then Recon (no scout), then the weaker of Marksmanship/Assault (`economy.specialistSkillLevel` 4); trained if it can't afford one; raw only below the target squad size. `IRivalUnit.Skills` added. With ≥ `territory.trainingMinHouses` (3) houses it trains its safest rear house (`RivalTrainingPlan`).
- Both AI sides (rival and AI-vs-AI Blue) get `RivalTerritory` (map, share, clock, own knowledge). Rescue of downed soldiers is unchanged (`RivalRescue`).

### 2026-12-04 · Ci via Claude (phase 2 step 15: HUD for the organization, branch `feature/hud-organization`)

**@FL: this touches your HUD files (HudView, HudStyle, HudInstaller, HudContent and every panel); please read before editing them**
- New layout (`HudView`): a top bar (`MatchBar`: time left · territory · hill · money, plus both AI plans on a second line in AI-vs-AI only), a left column (soldier, level-ups, carry, stance; marker legend at the bottom), a right column (new `BuildingPanel`, then `FortifyPanel`, `TrainingPanel`; `RecruitPanel` at the bottom) and a centred `ResultOverlay`. Selection panels hide when nothing is selected; `FortifyPanel` hides when there is nothing to claim or manage, and no longer shows the building line (`BuildingPanel` does).
- `HudStyle` is now an instance made from `HudSettings` and passed into every panel's constructor (`new XPanel(style, ...)`), so all sizes and colours come from the new **`Config/Hud.json`** (refresh interval, edge margin, column and Esc-menu widths, padding/gaps/corners, font sizes, all colours as `#RRGGBB(AA)`). Panels now refresh at `refreshIntervalSeconds` (0.1 s) instead of every frame; the pause menu and health bars still run every frame.
- `HillHudView` (IMGUI) is **deleted**. Its lines moved into Core: `IMatchReport` / `MatchReport` / `NoMatchReport`, built by `HillRivalInstaller.MatchReport` and passed via `HillHudLink` → `HudInstaller.UseMatchReport`. `RivalBrain` implements the new `IRivalPlan` (`PlanName`, `IsDefeated`).
- Building panel content (`Core/Hud/BuildingReport`, `TerritoryReport`, `RoomSearchLines`): status · floors · rooms, one line per floor with each room's search state, and territory lines (own house: block, corner, connection, income ×; known-free: block, corner, landmark; rival/unknown: block and landmark only). Built in `FortificationInstaller.BuildingReport`. `BuildingSearch.CurrentRoomFraction` added.
- **Step 5:** rooms are still spread evenly over `Plot.Storeys`; once `IBuildingInteriors` knows real floors, `RoomSearchLines` should take rooms per floor from it.
- The legend's colours live in `Hud.json`; the world markers (`OwnerMarkerView`, `LastKnownMarkerView`, your `NoisePulseView`) keep their own colours, so change both together.
- Scene: the `HillHudView` component on the hill holder in `Main.unity` is now a missing script; Ci removes it in the editor. `HillSceneSetup` no longer adds it.

### 2026-12-04 · Ci via Claude (rival pacing after step 14, branch `feature/rival-pacing`)

**@FL: faster searching for everyone; small rival AI changes**
- `Capture.json` (both sides, player too): `searchSecondsPerRoom` 8 → 5, `floorCellsPerRoom` 2 → 4 (about half as many rooms). `CaptureSettings` defaults follow.
- `RivalAi.json`: `scores.claimHouse` 0.7 → 0.55; new `economy.searchPartySize` (2). `TakeHouseStrategy` sends only that many soldiers (nearest first) into the building; the rest stay free.
- `RivalQuartermaster`: surplus money (above `comfortMoney`, everything fortified) now repairs any worn house instead of buying soldiers beyond `targetSquadSize`.
- AI-vs-AI headless run (Balanced/Medium both, 1500 s): before, 6 vs 6 houses at the end, 16 soldiers each, only ever "Claiming a house". After: 11 vs 9 houses, 8 soldiers each, plans switch between claiming and defending. Money still piles up late (~$30k): once every slot is fortified there is nothing left to buy.
### 2026-12-04 · FL via Claude (FPS counter, branch `feature/fps-counter`)

- New `Performance.json` (`isFrameRateShown`, `refreshIntervalSeconds`), `GameConfig.Performance`, and a `FrameRateOverlay` (bottom right) added at runtime by `HudInstaller`. No scene or settings changes.

### 2026-12-04 · FL via Claude (fog of war speed-up, branch `feature/fps-counter`)

**@Ci: the fog refresh was the frame stall (~250 ms every 0.2 s); same results, much less work**
- `VisibilityGrid` now traces sight through `SightLines` (obstacle heights read once per cell index, integer ray steps that round exactly like before) and keeps a `SightMemo` per source, so a source that stays in its fog cell at the same eye level doesn't trace again. Cells already revealed in a refresh are skipped.
- Contract: `UseSightBlocker` now reads the blocker once; the blocker must not change afterwards (`CitySkyline` never does). New `VisibilityGrid.CopyStatesTo` (used by `FogOverlay`).
- `FogEquivalenceTests` compare the grid cell by cell with the old algorithm (`ReferenceFog`) on random towns. No scene, prefab or settings changes.

### 2026-12-04 · FL via Claude (per-frame allocations, branch `feature/fps-counter`)

**@Ci: small changes in your Capture/Intel/Rival/Match/Hud code to stop ~200 KB of garbage per frame; behaviour unchanged**
- `HouseLedger.TryGetHouse` now looks houses up in a dictionary by building (it was a LINQ scan, called for every building every frame by capture, intel, territory and the HUD).
- Per-frame LINQ with lambdas replaced by plain loops in `BuildingCapture`, `OwnershipIntel`, `LastKnownSightings`, `RivalIntel`, `MatchReferee`, `TerritoryShare`, `HouseClaim`, `HouseIncome`, `GarrisonBuilding`. New `GarrisonBuilding.OccupiedCount`.
- Sightings/markers are reused instead of re-created each frame (`LastKnownMarker.Position` is now `internal set`).
- New `Core/Hud/TextMemo<TKey>`: a HUD line is formatted again only when its values change. Used by `RecruitMenu` and `TrainingMenu` (`HillHudView` was deleted on main in step 15).
- Follow-up after profiling (same branch): plain loops also in `TrainingGrounds.SlotBonusShareFor` (asked per garrisoned soldier per frame), `LandmarkHoldings.Count`, `RivalSquad.LivingCount`, `HillControl`, target priorities, `UnitCombat`, `PreySense`, `ScavengingArea`. AI-vs-AI profile after all changes: steady 16.7 ms frames (vsync), no frame over 17.4 ms, garbage ~19 KB/frame (was ~208 KB).

### 2026-12-04 · FL via Claude (smooth fog, branch `feature/fps-counter`)

- Fog of war is smoothed in `FogOfWar.shader`: each pixel averages a small disc of the fog map (`Vision.json` → `fogEdgeSoftnessMetres`, 1) and fades from the previous fog state to the newest one between refreshes (`FogFade`, `FogOverlay` keeps two textures). Gameplay visibility (who is hidden) is unchanged. `FogOverlay.Construct(grid, edgeSoftnessMetres)`.

### 2026-12-04 · FL via Claude (GPU: house LODs and view-fitted shadows, branch `feature/fps-counter`)

**@Ci: import rule, asmdef reference and a runtime shadow override; no scene/prefab/volume-profile changes**
- The GPU spent ~10.7 ms/frame at 4K on shadow maps: houses have 85k–440k triangles and 20–30 sub-meshes each, and 4 cascades out to 600 m drew the whole town every frame.
- New `Editor/Rendering/MeshLodImportRule` turns on Unity's Mesh LOD for models under `Art/Models` (not `Units`). House1, RowHouse, CornerHouse, MarketHall, Bridge and props got LODs; Townhouse, Church, Tavern, School, DetachedHome, Workshop and Farmhouse stay at one level (too many separate small parts for the simplifier).
- New `ViewFittedShadows` (added at runtime to the rig camera by `CombatInstaller`) keeps the profile's cascade bounds (30/90/180/600 m) but ends the shadows at the farthest ground the camera can see (`Core/Rendering`: `ShadowFit`, `ShadowCascades`, `VisibleGround`), via its own global volume (priority 1000). Looking at the horizon keeps 600 m. `Shadows.json` → `isViewFitted` turns it off.
- `Stilargo.Gameplay.asmdef` now references `Unity.RenderPipelines.Core.Runtime` (for `Volume`).
- Result (AI-vs-AI, camera following the fights, 4K): GPU busy 13 → 6 ms/frame median, draw calls ~32k → ~5k, triangles ~75M → ~10M.

### 2026-12-04 · FL via Claude (LODs for all houses; AI-vs-AI shows both sides' fog, branch `feature/fps-counter`)

**@Ci: AI-vs-AI fog is now a spectator view; small hook in `HillRivalInstaller`**
- `MeshLodImportRule` (version 2) also gives LODs to models Unity's generator stops on (faces all at hard edges): `GeometryOnlyMeshLods` generates the levels on a positions-only copy and hands them to the real mesh. Townhouse, Church, Tavern, School, DetachedHome, Workshop and Farmhouse now have 12–14 levels; full detail unchanged.
- New `Core/Fog/IFogView` and `ShownFog`: the overlay and every `FogHideable` (units, mutants, loot) now follow `WorldInstaller.ShownFog`. It shows the player's fog, or both sides' fog combined while `AiVsAiSwitch` is on (`HillRivalInstaller` subscribes to `Changed`). Only visuals change: sight, targeting and intel still use each side's own `VisibilityGrid`.
- `FogOverlay.Construct(IFogView, …)`, `FogHideable.Construct(IFogView)`, `LootCacheSpawner.Construct(caches, IFogView)`.
- GPU at 4K following the fights: busy ~7.5 ms/frame median at the normal tilt, ~9.5 ms (p95 13 ms) at the lowest tilt with the town to the horizon.

### 2026-12-04 · FL via Claude (z-fighting fix on import, branch `feature/fps-counter`)

**@Ci: model import now also removes z-fighting; the 64 model `.meta` changes from earlier are gone**
- Bricks flickered (z-fighting): faces of different materials lay in one plane and overlapped, and many faces existed twice. `MeshLodImportRule` (version 5) now runs `CoplanarFaceFix` first: exact duplicate faces (within 0.1 mm) are dropped, and where faces of different materials overlap in one plane, the material covering more of that plane (mortar, plaster, wall) moves 5 mm back behind the details (bricks, plaques, iron). Each model logs what it changed on import.
- The rule now builds the Mesh LODs itself after the fix (it sets the importer's own `generateMeshLods` off), so no `.fbx.meta` changes are needed.
- `Stilargo.Tests.EditMode.asmdef` references `Stilargo.Editor` (tests for `CoplanarFaceFix`, `PlanarTriangle`).
- Follow-up (rule version 9): faces are grouped into planes by tolerance (facings within 0.5°, measured along a shared normal; `PlaneIndex`), and moved faces that land on another layer are moved again (up to 4 passes, 3 mm each). If Unity's LOD generator and the positions-only copy both give up on a fixed mesh (Church), the coarse levels come from the geometry as imported (`GeometryOnlyMeshLods.TryGenerateCoarseFrom`). Remaining near-overlaps in the data are roof tiles that overlap like shingles (slightly tilted), not handled yet.
- A full re-import of the town models now takes ~8 min on FL's PC (LODs ~290 s, face fix ~160 s), once per rule change or Library rebuild.

### 2026-12-05 · FL via Claude (AAA graphics pass, branch `feature/aaa-graphics`)

**@Ci: shared files changed: volume profile + pipeline asset (rerun `Stilargo → Apply Photoreal Rendering Settings`), `Main.unity` regenerated with `Recreate Main Scene` (regenerate it, don't merge the YAML), test asmdef, `CitySpawner.Construct` signature, model import rule version 10 (all town models re-import, ~10 min)**
- **Look review tool:** start the exe with `-photoTour <folder>` and it takes the screenshots listed in `Config/PhotoTour.json` (map positions, height, pitch, yaw), lifts the player's fog for the tour (`isFogLifted`) and quits. Off unless the flag is given. `Core/Rendering/PhotoTourSettings`, `PhotoPose`; `Gameplay/Rendering/PhotoTour` (added by `CombatInstaller`); `Stilargo.Tests.EditMode.asmdef` now references `Stilargo.Infrastructure` (to test `PhotoTourConfig`).
- **Corner house fix:** `build_corner_house.py` built every box inside-out and the roof tiles facing down; Unity culls back faces, so in game the roofs showed the dark roof deck and the walls showed back faces (Blender's previews render both sides, so it never showed there). Boxes are now wound outward and quads face a given direction, like `canal_kit`.
- **Trees:** `build_trees.py` rewritten: branching skeletons with alpha-cut leaf cards (`LeafCard`, `LeafCardLight`, `PineCard` slots; `canal_kit` gained `poly_uv` and these slots). The card atlas is rendered from CC0 Poly Haven leaf scans by `Tools/Art/make_leaf_cards.py` → `Art/Textures/leaf_cards`. Card material: alpha cut 0.45, double-sided using the mesh normals (bent out of the crown), translucent with HDRP's Foliage diffusion profile (`HdrpMaterials.MakeFoliageCards`, `SurfaceTextures.LoadCutout` keeps mip coverage). `MeshLodImportRule` (version 10) gives meshes with leaf cards no LODs: the simplifier stripped the cards and left bare branches at a distance.
- **Textures (CC0, `Tools/Art/fetch_cc0_textures.py`):** plaster walls → Poly Haven `rough_plaster_broken` (ochre), `damaged_plaster` (cream/rose/terracotta), `yellow_plaster` (sand, corner house), all with the wear detail; bark → `bark_platanus`, `pine_bark`; lawns → ambientCG `Grass004`; field earth/soil → `farm_soil`. Roof tile colours narrowed (they were a noisy patchwork).
- **Golden-hour lighting:** sun 25° / yaw 60°, 4500 K, softer shadows; new shadowless "Sun Bounce Fill" light (3400 K, 2000 lux) for bounce on walls facing away from the sun. Volume: Neutral tonemapping (was ACES, which crushed shadows), contrast +12, saturation +5, white balance 0, split toning, exposure +0.2 EV within 10–15 EV100, indirect diffuse ×1.25, SSAO 0.6 / 2.5 m / no direct-light AO, fog mean free path 1000 m. SSGI stays off (`IsScreenSpaceGlobalIlluminationEnabled`).
- **Water:** canal and pond are HDRP `WaterSurface`s made at runtime (`Gameplay/City/WaterBodies`; canal = River, pond = Pool, quads sized to the basin; caustics/foam/underwater off). Look in new `Config/Water.json` → `Core/Rendering/WaterSettings` (`GameConfig.WithWater`), `Core/Rendering/LinearColor`. Pipeline: `supportWater`, transparent SSR (switch off with `IsWaterScreenSpaceReflectionEnabled` if the GPU is tight); volume: `WaterRendering` on. `CitySpawner.Construct(CityPlan, WaterSettings)` replaces `Construct(layout, streetProps, town)`; `CanalBuilder`/`WaterDressing` take `WaterBodies`.
- **Wheat:** `WheatPatch` (`build_countryside.py`) is now crossed alpha-cut stalk cards (`WheatCard` slot, atlas `Art/Textures/wheat_cards` from `Tools/Art/make_wheat_cards.py`; shared atlas rendering in `Tools/Art/card_atlas.py`) over a soil quad. `FoliageCards` (Editor/Rendering) lists the card slots; card meshes get no LODs.
- `HDRenderPipelineGlobalSettings.asset` gained one resource entry: Unity added it when water support was switched on (no hand edit).

### 2026-12-06 · FL via Claude (AAA plan phase 1 + per-house colours, branch `feature/aaa-graphics`)

**@Ci: `Main.unity` regenerated (`Recreate Main Scene`). New `AtmosphereInstaller` runs right after the world installer (lighting, probes, decals, clutter, smoke, wind, hills, render scale); `CombatInstaller` gained `_atmosphere` (impact dust for `HitEffectView.UseImpactDust`). `CitySpawner.Construct(plan, water, variation)`; `WorldInstaller.Seed`/`City`; `CitySpawner.Props`/`SwayingPlants()`. Pipeline asset changed by `Apply Photoreal Rendering Settings`: decals on (4096 atlas), dynamic resolution on (software; DLSS → FSR2 → STP, 50–100 %). New asset `Settings/AtmosphereAssets.asset` (`Stilargo → Build Atmosphere Assets`). Six new config files.**
- **Lighting presets:** new `Config/Lighting.json` (`presetName`: a preset's name or `random`; presets `goldenHour`, `morning`, `overcast` with sun pitch/yaw/Kelvin/lux/shadow softness, fill lux/Kelvin, exposure compensation). `Core/Rendering`: `MatchLightingSettings`, `LightingPreset`, `SunLight`, `FillLight`; `GameConfig.WithLighting`. `Gameplay/Rendering/MatchLighting` (added at runtime by `CombatInstaller`) sets the scene's lights and a priority-900 global volume overriding SSGI on/off and exposure compensation. The chosen preset is logged (`Match lighting: …`).
- **Bounce light (plan decision 1):** SSGI is on by default through that runtime volume (`isScreenSpaceGlobalIlluminationEnabled`), and `BlockReflectionProbes` puts a realtime on-demand box probe over every city block, rendered once after the first frame (`areBlockReflectionProbesEnabled`, `probeHeightMetres`, `probeBlendDistanceMetres`). The fill light stays in the scene but is off unless a preset gives it lux (overcast does).
- **Per-house colours:** new `Config/BuildingVariation.json`: tint slots by material-name prefix (`Plaster`, `Shutter`, `Door`, `Roof`), each a list of linear RGB multipliers. `Core/City`: `BuildingVariationSettings`, `TintSlot`; `Gameplay/City/BuildingTinter` sets `_BaseColor` per material through a `MaterialPropertyBlock` (shared materials untouched), seeded by the plot's corner. Property blocks take those renderers off the SRP batcher: if the CPU cost shows in the profiler, set `isEnabled` false.
- **Probes are off by default** (`areBlockReflectionProbesEnabled: false`): with them on, town views ran at 5–9 fps against 60 without. Cause not found yet.
- **Weather presets:** presets also set `fogMeanFreePathMetres`, `isVolumetricFogEnabled` (light shafts) and `areCloudsEnabled`; new `mistyMorning`. All through `MatchLighting`'s runtime volume.
- **Street detail** (`StreetDetail.json`, `Core/City/StreetDetailPlanner`): wall grime decals, puddle/stain/moss decals on road cells, clutter props (`clutterKinds` are `PropKind` names, checked at startup) and chimney smoke. Decal and particle textures are procedural (`Tools/Art/make_atmosphere_textures.py` → `Art/Textures/atmosphere`).
- **Wind** (`Wind.json`): `WindSwayView` leans trees, shrubs, reeds and wildflowers about their foot.
- **Skyline** (`Skyline.json`): `DistantHills` builds a seeded ring of hills past the map edge (Grass004).
- **Render scale** (`Graphics.json` → `renderScalePercent`, 50–100).
- Measured at 1080p with the PhotoTour (all on, probes off): 60 fps in town views, 41–43 fps at the lowest tilt (52 with every new feature off).


## 2026-12-06 (FL/Claude) — row-house variants (aaa-graphics phase 2.2)

- Row houses now come in 8 Blender-built variants (`Tools/Art/build_row_house_variants.py`, models under
  `Art/Models/RowHouse*`). `BuildingModels` has a new `_rowHouseVariants` list; `HouseVariantPicker` (Core) picks
  one per plot by frontage, storeys and the plot seed. The old `RowHouse` stays as the fallback.
- `CanalTownModelAssets` registers and assigns the variants; `Main.unity` was regenerated with
  `MainSceneCreator.Recreate`. Ci: no need to sign off first, per FL, but shout if this clashes with your work.

## 2026-12-06 (FL/Claude) — phase 5 start: scanned wood and iron

- `CanalTownModelAssets` looks for Frame, Shutter*, Wood, Timber and Iron now use CC0 scans (new texture folders
  under `Art/Textures`). Rebuilt all canal-town prefabs, the World prefab and `Main.unity`.
- Gotcha: `Build Canal Town Prefabs` re-saves the prefabs and drops their baked `RoofProfile`; run
  `Build World Prefab` afterwards or the game throws on start.
- Scanned street props: `CrateStack`, `BarrelGroup` and `StreetPlanter` are now built by `ScannedPropAssets` from
  Poly Haven CC0 scans under `Art/Models/Scanned` (download with `Tools/Art/fetch_cc0_models.py`), prefabs in
  `World/Scanned`. Rebuilt the World prefab and `Main.unity`.
- More scanned props: `ParkBench`, `Planter` (three clay pots), `RockA`, `RockB`. Scans are now scaled to a fixed
  height per prop in `ScannedPropAssets`, whatever units their FBX uses.
- Chimney smoke now rises from the chimney pots: `canal_kit.py` writes `<model>.chimneys.json` beside each FBX,
  `Build World Prefab` bakes it into a new `ChimneyTops` component (`ChimneyTopsBaker`), and `ChimneyIndex` (Core)
  looks the pots up per plot. All Blender building scripts were re-run.

## 2026-12-06 (FL/Claude) — AAA phase 1: building wear decals

- New `BuildingWear.json` / `BuildingWearPlanner` (Core) / `BuildingWearDecals` (Gameplay): moss patches on roofs,
  as HDRP decals at real roof heights (`RoofHeights`). Eave run-off decals were tried and dropped: on these models
  the decal box misses the walls or leaves a dark block; facade wear belongs in the materials instead.
  `DecalPlacer` now creates all decal projectors (`StreetDecals` uses it too).
- **Pipeline asset changed:** `maxDecalsOnScreen` 512 → 2048 via `PhotorealRenderingSetup` (the town already
  plans ~1650 street decals; above the limit HDRP silently drops decals).
- Gotcha: HDRP decal materials default to Global Opacity (`_DecalBlend`) 0.5. The wear decals use 1
  (`HdrpMaterials.SetDecalOpacity`); the older street decals are still at 0.5.
- `AtmosphereAssets` has a new material (`RoofMoss`); run `Stilargo → Build Atmosphere Assets`
  after pulling or the game throws on start.
- `PhotoTour.json` has `lightingPresetName` (now `goldenHour`), so look reviews no longer draw a random preset.
- PhotoTour can now frame buildings: pose entries with `buildingIndex` + `subject` ("front"/"roof"), `yawDegrees`
  swings the camera round it; the tour logs every building's index. `isHudHidden` renders without HUD.
  `-photoTourFile <path>` runs a one-off tour file instead of the shipped one.

## 2026-12-06 (FL/Claude) — AAA phase 3: fewer trees

- New `Vegetation.json` (`VegetationSettings`): park tree spacing (7 → 14 m) and garden area per tree (40 → 120 m²),
  passed to `ParkDressing` / `GardenDressing` via `CityPlan.WithVegetation`. `Town.json` → `treeSpacingCells` 3 → 8.
  `CitySpawner` and `WorldInstaller` changed (only the dressing wiring).

## 2026-12-07 (FL/Claude) — new AAA assets plan, decisions for Ci

- New `docs/aaa-assets-plan.md`: raise asset quality with code-built assets and free CC0 sources only (no paid
  assets, no artist for now): detailed bevelled geometry, a second UV set with baked masks (AO, curvature, drip,
  wall foot), layered HDRP materials. It replaces Phase 1 and "asset quality" in `aaa-graphics-plan.md`.
- **@Ci: two shared decisions before Phase 1:** D1, use HDRP `LayeredLit` next to `HDRP/Lit`/`HDRP/Unlit` (built in,
  no new package; needs a `CLAUDE.md` rule change); D2, every building model gets a UV1 set and a baked mask
  texture, assigned on import. Details and alternatives are in the plan.

## 2026-12-08 (FL/Claude) — House 1 test house: stone scans, rebuild menu

- New Poly Haven CC0 sets in `Art/Textures`: `worn_rock_natural_01` (House 1 stone: `Stone`, `StoneDark`, `StoneGrime`;
  replaces the smooth `beige_wall_001` plaster scan there) and `rock_pitted_mossy` (House 1 `Moss` stones, was flat
  colour). Only House 1's materials changed; other buildings still use `beige_wall_001`.
- New `Stilargo → Rebuild House 1` (`House1Assets.Rebuild`, batch `-executeMethod`) refreshes House 1's materials
  and prefab without regenerating `World.prefab`.
- House 1 (the showcase/test house for `docs/aaa-assets-plan.md`) now has a balcony and French window over the door,
  smaller top-floor windows and per-window shutter states. Model only; no prefab or scene change.
- **@Ci: see-through glass.** `HdrpMaterials.MakeTransparent(material, opacity)` (HDRP/Lit, alpha blend, specular kept)
  and `HouseMaterialLook.Glazed(tint, smoothness, opacity)`; `BlenderHouseAssets` applies it to see-through looks.
  Only House 1's `Glass` uses it (45%), so its curtains and a dark room show. Other houses keep opaque glass.
- House 1 slots added: `Interior`, `CurtainRed`, `BrickInfill`, `Crack`, `ShutterBleached` (`distressed_painted_planks`),
  `ShutterBare` (`weathered_planks`). One window is bricked up, two are broken (missing panes and a shutter, a
  stair-step crack); the balcony is wide enough for its opened shutters. House 1's `Frame` is now scanned painted wood
  (`distressed_painted_planks`) with new `FrameGreen` and `FrameBrown`; other houses' `Frame` is unchanged.

## 2026-12-09 (FL/Claude) — House 1 baked (assets plan option A), new lighting preset

- **@Ci: House 1 is now one baked texture sheet on plain `HDRP/Lit`** (details: `docs/aaa-assets-plan.md`, "Decision
  2026-12-09"). New `Tools/Art/house_bake.py`; `build_house_1.py` builds the house twice and bakes. Editor additions:
  `HouseMaterialLook.Baked`, `SurfaceMapping.UniqueUv`, `SurfaceTextures.LoadBaked`, a `UniqueUv` case in
  `BlenderHouseAssets`. New texture set `Art/Textures/House1Baked`. House 1's old per-part materials
  (`World/House1/*.mat`) are no longer used by the model. Other buildings unchanged.
- **New lighting preset `clearAfternoon`** in `Lighting.json` (sun 45°, from the south-south-west, 5600 K, no haze),
  used by the test-house PhotoTour. Matches with `presetName: random` can now draw it too.
- Measured at 4K: the whole game is GPU-bound at ~30 fps (33 ms GPU in the town overview), far above the 6–10 ms
  recorded on 2026-12-04. Not caused by House 1; worth a profiling pass.
- **Contact shadows actually on now** (volume profile change). They were enabled in the volume, but the sun's
  per-light contact-shadow flag was off, so they never rendered. `MatchLighting` and `PhotorealSceneDefaults.CreateSun`
  now switch it on, and `PhotorealRenderingSetup` tunes them for the RTS camera: 0.6 m rays, out to 200 m, High
  quality. Costs a little GPU; check it in the profiling pass.
- **Wall foot (dirt where a wall meets the ground):** `StreetDetail.json` → new `wallFootReachMetres` (0.7; 0 turns it
  off). `StreetDetailPlanner.AddWallFoot(plan, Footprint)` adds one strip per wall; `StreetDecals` projects it down
  as an HDRP decal (new `WallFoot.png` from `make_atmosphere_textures.py`, made from the farm_soil and
  rock_pitted_mossy scans). `AtmosphereAssets` gained `WallFoot` (`AssignBuildingWear(roofMoss, wallFoot)`), so
  `Settings/AtmosphereAssets.asset` was rebuilt (`Build Atmosphere Assets`; only the new material added). So far only
  the showcase house gets it (`AtmosphereInstaller`, `CitySpawner.ShowcaseBuilding`).
- **New `BuildingFootprint` component:** `BlenderHouseAssets` now measures each house's footprint from its mesh when
  it builds the prefab (`Core/City/GroundFootprint`: the outermost wall line at ground level, ignoring doorsteps and
  pipes) and stores it on the prefab. Other Blender houses get it the next time their prefab is rebuilt.
- **Heads-up (profile):** `Settings/PhotorealVolumeProfile.asset` in git is older than `PhotorealRenderingSetup.cs`
  (since 2026-12-06 the code sets contact shadows to 0.6 m, opacity 0.9, quality High; the committed profile has
  0.15 m / 1 / default). FL's other session ("Graphics quality improvements", same checkout) re-applied it along with
  sun contact shadows in `MatchLighting.cs`; this session reverted the profile by mistake and then re-applied it with
  `Apply Photoreal Rendering Settings`. Both files are left for that session to commit.

## 2026-12-09 (FL/Claude) — graphics menu, DLSS, plant LODs (branch `feature/graphics-menu`)

Plan: `docs/graphics-menu-plan.md`.

- **@Ci: new package module** `com.unity.modules.nvidia` (built-in, DLSS for HDRP) in `Packages/manifest.json`.
- **@Ci: pipeline asset changed** by `Apply Photoreal Rendering Settings`: upscalers are now `DLSS`, `FSR2` (STP never
  ran with software dynamic resolution), DLSS/FSR 2 "optimal settings" off so our render scale drives them; sun shadow
  levels 1024 / 2048 / 4096 / 4096 (Medium was 4096).
- **`Graphics.json` changed shape:** `renderScalePercent` is gone; it now lists quality presets (Low, Medium, High,
  Ultra) and `defaultPresetName` (High: DLSS at 67 %, all effects on). `RenderScaleSettings` and `RenderScale` were
  replaced by `Core/Rendering` `GraphicsPresets`, `GraphicsOptions` etc. and `Gameplay/Rendering/GraphicsView`.
- **Each player's choices** are saved to `GraphicsChoices.json` in their AppData folder (`Application.persistentDataPath`),
  never to `StreamingAssets`. Delete it to get the defaults back.
- **New Esc menu page "Graphics":** preset, upscaler, render scale, shadow quality, five effect switches (SSGI,
  volumetric fog, contact shadows, SSAO, SSR) and resolution, window mode and frame-rate limit. Effects are switched
  off by a priority-1100 runtime volume; when on, the lighting preset and profile still decide.
  `GameContext.WithGraphics`, `GameOptions.WithGraphics`, `PauseMenuPage.Graphics`. No scene or prefab changes.
- **Model import rule version 11** (all town models re-import, ~10 min): plant slots on buildings (`PlantPink`,
  `PlantRed`, `Flower*`, `Leaf`) are drawn at full detail only (`Editor/Rendering/HousePlants`).
- PhotoTours now render with the default preset too (DLSS at 67 %), so compare new tours with each other, not with
  older baselines.
- Follow-up (same branch, FL): the **right-mouse camera preset is now the default** (`CameraControlPreset.All` starts
  with `RightMouse`; the menu cycles right mouse → middle mouse → right, no edge scroll → middle, no edge scroll).
  On the Graphics page the backdrop is clear and the panel sits at the right edge, so changes show live.

## 2026-12-09 (FL/Claude) — House 1 materials and modelled roof, roll-out plan (branch `feature/house-rollout`)

- **House 1 only** (`Tools/Art/build_house_1.py`): per-block stone colour, moss patches and cushions, and the roof
  tiles are now modelled in the game model too (94k faces, was 82k). The roof has its own baked sheet
  (`Art/Textures/House1RoofBaked`, 2048) and material; the `RoofTiles` relief material is no longer used, the deck
  between tiles is `RoofUnder`. No scene or prefab changes besides `World/House1/House1.prefab`.
- `Tools/Art/house_bake.py`: `BakeSpec` takes `only_materials`, so one building can be baked into several sheets;
  `bake_onto` bakes from a copy and leaves the detailed model whole. Existing callers are unchanged.
- Found while checking: the model import rule's geometry-only LODs give House 1's **LOD2 and coarser** some triangles
  that span UV islands (wrong texture far away); LOD0 and LOD1 are clean. Worth a look before more baked buildings.
- **Plan for everything else:** `docs/asset-rollout-plan.md` (shared kit, a row-house pilot with fps measurement, then
  all buildings, props, canal and ground), steps per model in `docs/house-rollout-checklist.md`. @Ci: decisions
  R1, R3, R4, R5, R7 there are proposals; say if you see it differently.

### 2026-12-09 · Ci via Claude (phase 3 plan: the stealth opening, branch `feature/interior-start`)

**@FL: phase 3 changes how a match starts and will touch your areas. Plan and decisions: `docs/phase-3-plan.md`.**
- The match starts with one character in one room of a big, walkable **start house** (grey-box generated in code from
  a new Core `InteriorLayout`, cutaway camera: roof and upper floors hidden, near walls cut to stubs). Only the start
  house is walkable at first; the town's baked houses stay as they are until step 10 (scale up), when the building kit
  would need cutaway-capable shells. Your kit pieces can replace the grey-box later.
- **River:** Ci chose **boats** to cross the canal (step 5); this ends the rival / AI-vs-AI stall from PR #51 and
  touches `CanalTownGenerator`, `Town.json` and the NavMesh bake.
- Later steps touch `MainSceneCreator` / `Main.unity` (start soldier inside the house), `World.prefab` (NavMesh) and
  `Core/Fog` (floor-aware interior sight). We regenerate, never merge scene/prefab YAML.
- `GameConcept.md` 5.1 updated: furniture now blocks movement and sight. Docs only so far; no code, scene or prefab
  changes.

## 2026-12-10 (FL/Claude) — gunfire only heard near the view (uncommitted, in the `feature/house1-ruin` checkout)

- **Sound is now heard from the ground point the camera looks at**, not from the camera: `AudioInstaller` disables the
  scene camera's `AudioListener` at runtime and adds a `Gameplay/Audio/FocusListener` that follows
  `RtsCameraRig.FocusPoint` (new, with `FlatFacing`; `CombatInstaller.CameraRig` exposes the rig). No scene or prefab
  changes. @Ci: if the phase 3 cutaway camera replaces `RtsCameraRig`, the listener needs the new camera's focus.
- **`Audio.json`:** world sounds now go silent at 120 m from that point (was 400 m from the camera), the distant
  gunfire recordings take over from 40 to 100 m (was 70 to 160 m), and `DistanceRolloff` fades over the outer half
  of the range (was the last 10 %). Shots in view are louder than before, since they used to play as if 40-70 m away.

## 2026-12-11 (FL/Claude) — art stages run in project agents (uncommitted, in the `feature/house1-ruin` checkout)

- New agents in `.claude/agents/`: `art-planner` (Opus, high), `asset-scout` (Sonnet, medium), `blender-builder`
  (Sonnet, high; was Opus, medium until the usage check of 2026-12-11), `art-reviewer` (Opus, medium, capped at ~25 tool calls), `unity-build` (Sonnet, low), next to `unity-tests` and `photo-tour`.
- `CLAUDE.md` has a new section "Art work: route stages to agents" with the table and the loop. @Ci: it only applies
  to art work; say if you want your own stages routed the same way.

### 2026-12-11 · Ci via Claude (Unity 6000.7.0f1, branch `feature/unity-6000.7`)

**@FL: the project moves from Unity 6000.6.10f1 to 6000.7.0f1. Install it (with Windows Build Support) before
pulling; opening with 6000.6 would downgrade.** Done by opening the project once in batch mode; nothing hand-edited.
- Packages: HDRP 17.6.0 → 17.7.0, Input System 1.20.1 → 6.7.0, AI Navigation 2.0.16 → 2.0.17, Test Framework
  1.8.0 → 1.9.0, Visual Studio 2.0.26 → 2.0.29; new built-in modules `localizationruntime`, `smartstrings`,
  `spritemask`. New `ProjectSettings/PackageManager.policy` (written by Unity).
- Rewritten by Unity: `ProjectVersion.txt`, `ShaderGraphSettings.asset`, `ProjectAuditorSettings.asset`,
  `GraphicsSettings.asset` and `MultiplayerManager.asset` (new default fields only), new
  `ProjectSettings/Packages/com.unity.dedicated-server/ContentSelectionSettings.asset`,
  `HDRenderPipelineGlobalSettings.asset`, `Settings/HdrpPipeline.asset`. If your graphics branches change the last
  two, re-run `Apply Photoreal Rendering Settings` after merging instead of merging their YAML.
- `MutantSensesTests` shared its fakes across tests (NUnit reuses the fixture); Test Framework 1.9 runs them in
  another order, so two tests failed. The fakes are now created per test (`[SetUp]`). 1665 EditMode tests green.
- Please check the visuals in the exe (fog pass, selection outline, DLSS, lighting): HDRP 17.7 may change them.

### 2026-12-11 · Ci via Claude (phase 3 steps 1+2: isolated walkable start house, branch `feature/start-house`)

**@FL: a new grey-box start house is built at runtime on a field near the player's entry; the match starts with the
soldier inside it. No scene, prefab or ProjectSettings change.** Plan: `docs/phase-3-plan.md`.
- Core `Core/Interiors/Layout`: `InteriorLayout` (floors on a 0.5 m grid: rooms, walls with doors and windows, stairs,
  furniture), `InteriorLayoutPlanner` (seeded: rooms split around one flight of stairs, one door per interior wall,
  front door south, windows, furniture that keeps every cell reachable), `CutawayView`, `SlabParts`.
  `Core/City/StartHousePlacement` picks the field or meadow nearest the player's entry (never the showcase house's).
- New config `StartHouse.json` (size 18 x 14 m, two 3.5 m storeys, room/door/window/stair/furniture sizes, heights,
  cutaway wall height, placeholder colours). `InteriorSettings.TemplateNamed` names the rooms from `Interiors.json`.
- Gameplay `Gameplay/Interiors`: `StartHouseBuilder` makes plain HDRP/Lit boxes (`StartHouseMaterials`, one place to
  swap in authored materials) under `City/StartHouse`, so the city's runtime NavMesh bake walks through its doors and
  up its stepped stairs. `StartHouseCutaway` hides the roof and higher floors and cuts the camera-facing outer walls
  to 0.6 m while the soldier is inside. `CitySpawner` gained `StartHouse` (built like the showcase house);
  `WorldInstaller.StartHouse`; `CityPlan.WithStartHouse`; `RtsCameraRig.FocusOn`.
- `CombatInstaller` moves the starting soldier into the start room and focuses the camera there. AI vs AI and the
  headless check skip this and start at the entry as before.
- Not yet: interior fog/vision (step 3), so the fog still sees through the house; searching it, garrisoning or
  claiming it. Mutants may wander in.
- Fix after Ci's play test: some upstairs rooms were cut off on the NavMesh (gaps fine for the cell grid but too
  narrow for the 0.5 m agent), so a click upstairs sent the soldier to the room below. New `passageCells` (1.5 m) in
  `StartHouse.json` sets stair landings, furniture gaps and door clearance. New editor check
  `Stilargo → Check Start House NavMesh` (batch: `-executeMethod Stilargo.Editor.Interiors.StartHouseNavMeshCheck.RunAndExit`)
  bakes the house for ten seeds and fails when a room can't be reached.
- **@FL: camera.** Ci asked for the middle mouse to orbit by default, so `CameraControlPreset.All` starts with
  `Classic` again (undoes your right-mouse default). The camera's height and tilt range moved from
  `Settings/CameraSettings.asset` to a new `Camera.json` (`CameraLimits`): min height 10 → 2 m, min tilt 25 → 10
  degrees, so it can come down almost to eye level. The asset's old `_minHeight`/`_maxHeight`/`_minTiltDegrees`/
  `_maxTiltDegrees` fields are gone (Unity drops them next time the asset is saved). Tilting now keeps the camera's
  distance to its focus (`Core/Camera/TiltDistance`), so tilting flat brings it down instead of zooming out.
  The start-house cutaway watches every living player soldier (the roster), recruits included. 1702 EditMode tests green.

### 2026-12-12 · FL via Claude (Mixamo zombie mutant, branch `claude/zombie-model-014662`)

The mutant is now the Mixamo "Warzombie" (Humanoid, 14,934 triangles) with zombie walk, run, idle, attack, hit
reaction, death and turn clips; the Quaternius `Mutant_01` art is removed. The prefab keeps its name, so the scene
is unchanged. Mutants animate through their own `MutantAnimationView` (the soldiers' `UnitAnimationView` is removed
from the mutant body), so soldier animation work does not touch them.
- `Mutants.json`: new `wanderSpeedMetresPerSecond` 0.6 (they chased and wandered at 3.2 before),
  `turnDegreesPerSecond`, `hitReactionCooldownSeconds`, `corpseSeconds`.
- A downed mutant now falls (death clip) and lies until it has bled out, instead of standing still.
- Rebuild the prefab after changing the model or clips: `Stilargo → Rebuild Mutant`.
- Outdoor fog shader (`FogOfWar.shader`) now blurs with a 5x5 tent-weighted kernel over `fogEdgeSoftnessMetres` instead of 9 ring taps, to remove blocky 0.5 m cell steps.

### 2026-12-18 · FL via Claude (start house search furniture, branch `feature/furniture-search`)

Searchable chest and cupboard models, loot and four sounds in the start house. **Shared files changed:** the World
prefab gets `_furnitureModels` (run `Stilargo -> Build World Prefab`); `StartHouse.json` gains furniture depth and
opening timings (furniture is now 0.5 m deep); four new `SoundCue`s; `PhotoTour` gains `isStartHouseOpened`. No scene
or ProjectSettings change from this work. Plan: `docs/start-house-search-assets.md`.

### 2026-12-18 · FL via Claude (sound pass, branch `feature/furniture-search`)

New recordings under `StreamingAssets/Audio`, and sounds for what was silent (mutants, footsteps, knife/punch,
reload, pain, lures, ambience). **Shared files changed:** `Audio.json` (new `soundscape` block, `audibleMetres` per
recording, `Ricochet` cue renamed `BulletMiss`, 18 new cues). Code: `AudioInstaller` wires new sound emitters;
`SurvivorGear`, `StealthOrders`, `MutantDirector` gained events, `CombatUnit.IsOnFoot`,
`CombatInstaller.IsIndoors`. No scene, prefab or ProjectSettings change. After FL listened: the wind loop is removed,
sound ranges are much shorter (`silentDistanceMetres` 45) and the far-off noises are muted (`DistantNoise` volume 0).

### 2026-12-19 · Codex (starter-house shell, branch `feature/start-house-visuals`)

The starter house reuses House 1's modeled tile roof and window kit, with weathered brick, stone plinths, damaged
interior plaster and wood stairs. The models follow the seeded layout and cutaway. They are excluded from the
NavMesh bake, which still uses the original shell. `World.prefab` adds `_startHouseShell` through **Stilargo → Rebuild
Start House Shell**. The EditMode asmdef references Gameplay for the shell and cutaway checks. No scene or
ProjectSettings changes. This branch is based on `feature/doors`.

### 2026-12-19 · Codex (soldier footsteps, branch `feature/start-house-visuals`)

`UnitAnimationView.FootPlanted` times standing footsteps to both contacts in the walk and jog loops.
`Audio.json` lowers indoor and outdoor soldier step volume from 0.35 to 0.18.
`Combat.json` gives crouched movement zero footstep range for mutant hearing and the HUD.

### 2026-12-19 · Codex (starter ruin, branch `feature/start-house-visuals`)

`World.prefab` now references the modular starter ruin. Run Blender on `Tools/Art/build_start_house_shell.py`
then **Stilargo → Rebuild Start House Shell** to regenerate it. The roof, balcony, frame remnants and foliage use
the House 1 ruin kit. Unity updated the painted plaster texture import settings. The original boxes still handle
navigation and clicks. No scene, Build Settings or ProjectSettings changes.

### 2026-12-20 · Claude for FL (polish pass, branch `feature/improve_iter_1`)

`PhotorealVolumeProfile.asset`: depth of field is now off (focus mode Off, set in `PhotorealRenderingSetup`) because zooming blurred the view.
The coloured ground rings under characters are gone. The selection ring was removed from `SelectableUnit` and `MainSceneCreator`. Enemy and mutant rings are hidden at runtime and their transform still marks the mutant's feet.
`Hud.json` has a new `worldLabels` section that scales door and search labels with camera distance. `Camera.json` has a new `startHeightMetres` key, 12 by default.
The start-house fog shows the streets through the windows from the first frame. No scene, Build Settings or ProjectSettings changes.

### 2026-12-21 · Claude for FL (first-house gameplay, branch `feature/improve_iter_1`)

Noise: footsteps, searching and doors now reach mutants only along open ways (walls and shut doors stop them, and sound also passes between storeys through open doors). Gunshots keep the muffled bleed through walls. `ISightLine` gained `IsAudible`. Soldiers (and rival soldiers) only shoot targets with a clear line (`LineOfFireFilter`): not through walls, shut doors or floors.
Start house: no rifle (`StartHouse.json` `rifleChancePerRoom` 0; the forced start-room rifle and the last-room rifle are gone), the knife stays. The room of the first ground-floor guard holds a wood pile (`Doors.json` `woodPilePlanks` 3). The front door's barricade button now hints at fortifying and the planks needed. Barricades are impenetrable for now (`Doors.json` `barricadesCanBreak` false; set true to bring the old hit points back).
The hidden red ground ring under mutants and rival soldiers was being re-enabled by the fog (`FogHideable`); it now skips the ring. No scene, prefab or ProjectSettings change.

### 2026-12-21 · Claude for FL (first-house HUD and hover actions, branch `feature/improve_iter_1`)

Until a soldier steps outside or a building is claimed (`FirstHousePhase`), the HUD hides everything about the town: top bar, legend, building, training and recruit panels, skills. Gear and stealth lines show only what the soldier has or can do now.
The floating door and search buttons are gone. Usable doors and containers get the white hover outline and a hint by the pointer (`HouseInteractions`, `InteractionHint`): left click uses them, right click on an outside door works on its barricade. `Hud.json`: `worldLabels` removed, `findingsSeconds` added. `Highlight.json`: `pointerPaddingMetres` added. No scene, prefab or ProjectSettings change.

### 2026-12-21 · Claude for FL (Frontline HUD, branch `feature/improve_iter_1`)

The HUD now uses the Frontline style from `design/hud`: steel plates, metal rims, dark readouts and the Bahnschrift font. The portrait and supplies sit in the lower left, an icon command tray in the lower right (`CommandTray` with one `CommandRow` class per row). `StanceBar`, `StealthBar`, `GearPanel`, `PortraitTexture` and `FrameRateOverlay` are replaced; the frame rate moved to the upper left. The panels after the first house share the plates and font but keep their layout; the compass map and score strip are not built.
`Hud.json`: new colours `attackButton`, `friendly`, `hostile`, `rim`, `well`, `value`, plus `commandSlotHeightPixels` and `fontFamily`; `panel`, `button`, `activeButton`, `text` and `mutedText` have new values. Pictures are in `StreamingAssets/Hud`, made by `Tools/Art/hud/build_hud_art.py`. No scene, prefab or ProjectSettings change.

### 2026-12-21 · Claude for FL (weapon pictures and knife popup, branch `feature/improve_iter_1`)

The weapon slots show the full-colour pictures from `StreamingAssets/Hud/Weapons` (`WeaponPicture`); the line icons `knife`, `pistol` and `rifle` in `Hud/Icons` are no longer used. Taking the knife (`HouseSearch.KnifeFound`) opens `KnifeFoundPopup`, which stops game time until it is closed. `Hud.json`: `weaponPopupWidthPixels` and `weaponPopupPicturePixels` added. No scene, prefab or ProjectSettings change.

### 2026-12-21 · Claude for FL (takedown animation, branch `feature/improve_iter_1`)

Knife takedowns play a full-body Mixamo stab and a fall from behind. `Combat.json` `takedownStandOffMetres` is 1.0 (was 1.2).
`UnitAnimator.controller` and `MutantAnimator.controller` gain a `Takedown` state (**Stilargo → Add Takedown Animations**). No scene, prefab or ProjectSettings change.

### 2026-12-21 · Claude for FL (action button look, branch `feature/improve_iter_1`)

The stair buttons use a warmer brass look with a deep bottom edge. The floating Takedown button is gone: left-click the mutant, like a door; the pointer hint is plain text. `SelectionController.UseClickHandler` is now `AddClickHandler`. `Hud.json` `colors` has a new `actionButton`. No scene, prefab or ProjectSettings change.

### 2026-12-22 · Claude for FL (escaping through doors, branch `feature/improve_iter_1`)

A running or hunted soldier right-clicks an open door to run through and slam it (`DoorSlamming`). Mutants wait at a shut door before the first blow. `Doors.json` adds `slamSwingSeconds`, `slamNoiseMetres` and `mutantBashDelaySeconds`; `DoorHappening` gains `Slammed`. No scene, prefab or ProjectSettings change.

### 2026-12-22 · Claude for FL (sound waves, branch `feature/improve_iter_1`)

Every noise now spreads as a wave (`Core/Sound/SoundPropagation`): full range in the open, less round corners, less again through shut doors and windows; walls stop it and stairs carry it between storeys. Mutants hear exactly what the wave reaches, so **a shut door now muffles noise instead of blocking it**, and footsteps count per step. Report a new noise with `SoundField.Make(point, metres)`; gunshots use `MakeLoud`, which keeps the old bleed through walls.
Each sound the player notices shows as a ring on the floor, also over the fog of war (`SoundWaveView`, `Art/Shaders/Resources/SoundWave.shader`, `FogOverlay.DrawOver`). The blue footstep circle under selected soldiers is gone. New `SoundWaves.json`; `PhotoTour.json` has `isSoundShowcase` (`Tools/PhotoTours/SoundWaves.json`).
**Contracts:** `ISightLine.IsAudible` and `IStealthTarget.NoiseRadiusMetres` are removed; `MutantDirector.MakeNoise`/`HearGunshot` became `Hear(SoundWave)`. No scene, prefab or ProjectSettings change.
Later the same week: the waves are now faint arcs that last as long as the recording does (`SoundPlayer.Played` -> `SoundWaveView.Follow`, paired by place and frame), with echoes off the nearest walls (`SoundEchoes`, drawing only). The player hears a sound from the doorway it comes through, softer and duller when blocked (`PlayerEars`, low-pass on the voices), and the listener sits on the storey in view. **Mutants go to the corner or door a noise came past, not straight to its source** (`SoundWave.SeemsToComeFrom`). New keys in `SoundWaves.json`. No scene, prefab or ProjectSettings change.

### 2026-12-22 · Claude for FL (peek camera, branch `feature/improve_iter_1`)

While peeking, A/D turns the view and slides the camera that way, W/S tilts it, and Q/E and the camera drag swivel it round the door (`PeekSteering`). `Doors.json` adds `peekCameraSlideMetres`, `peekCameraMinPitchDegrees`, `peekCameraMaxPitchDegrees` and `peekCameraTiltDegreesPerSecond`. W/S no longer straighten the view. **Contract:** `DoorMenu.TickPeek` now takes look degrees; `PeekView.Steer`/`GroundDirectionOf` became `Look(PeekLook)`. No scene, prefab or ProjectSettings change.

### 2026-12-22 · Claude for FL (door orders and walking through doors, branch `feature/improve_iter_1`)

A soldier told to open or close a door out of reach now walks there and does it; any other order cancels (barricading still needs the second click). Move orders now lead through shut, unbarricaded doors: `DoorRoute` finds the first one on the shortest way, and the soldier stops there, opens it and walks on. Mutants are unchanged.
**Contract:** `IWayOpener.TryOpenWay` became `FirstShutOnTheWay` returning the new `IShutWay`; `DoorsOnTheWay` also takes a walk-distance function (`NavMeshWalkDistance`). No scene, prefab or ProjectSettings change.

### 2026-12-22 · Claude for FL (hovering mutants and sliding bark, branch `feature/improve_iter_1`)

Mutants and rival soldiers on a start-house floor that the cutaway hides are now hidden too, with their alert icons: units use `WorldInstaller.UnitFog` (`CutawayFog`) instead of `ShownFog`.
Tree bark is projected in the tree's own space (`SurfaceMapping.ProjectedOnModel`), so it no longer slides when a tree sways; `Bark.mat` and `BarkDark.mat` regenerated with **Stilargo → Rebuild Trees**. No scene, Build Settings or ProjectSettings change.
The start house's door materials (`DoorPaint`, `DoorLeaf`, `DoorRaw`, `DoorBoard`, `DoorIron`) are fixed to the model the same way, so the grain no longer slides when a door swings; regenerated with **Stilargo → Rebuild Trees**, which rewrites the whole shared material set.

### 2026-12-23 · Claude for FL (inside doors start shut, branch `feature/improve_iter_2`)

Most inside doors of the start house now start shut. `Doors.json` adds `insideDoorsStartClosedShare` (0.8; 0 is the old behaviour). `HouseDoors.ShutInsideDoors` picks them by the world seed, so the same ones are shut every match. No scene, prefab or ProjectSettings change.

### 2026-12-23 · Claude for FL (walking between floor holes, branch `feature/improve_iter_2`)

Upstairs in the start house people now walk closer along the holes in the floor, so a strip of boards about a metre wide between two holes is passable. `StartHouseWear.json` adds `floorHoleOverhangMetres` (0.25; 0 is the old behaviour). No scene, prefab or ProjectSettings change.

### 2026-12-23 · Claude for FL (lighting menu, branch `feature/lighting-menu`)

Esc → Lighting opens a page at the right with the presets, a time-of-day slider and a slider per lighting value; the game stands still but the camera moves. "Save and use from now on" writes `LightingLook.json` in the player's AppData folder, which then overrides `presetName`; photo tours ignore it. The shipped presets look as before.
`Lighting.json`: new `timeOfDay` section, and presets may set `overcastSkyLux` (a scanned grey sky instead of the blue one), `saturationPercent`, `contrastPercent`, `warmthPercent` and `goldenTintPercent`; left out, they keep the current look. `AtmosphereAssets.asset` holds the sky (**Stilargo → Rebuild Overcast Sky**). **Contract:** `MatchLighting.Construct` takes `LightingOptions` (on `GameContext.Lighting`) instead of a preset. No scene, prefab, volume profile or ProjectSettings change.

### 2026-12-23 · Claude for FL (town quick wins, branch `feature/lighting-panel`)

First pieces of `docs/city-visual-upgrade-plan.md`. `StreetDetail.json`: `chimneySmokeShare` and `clutterChancePerHouse` are 0 (were 0.25 and 0.45). Squares, yards and park kerbs use the new scan `cobblestone_floor_08` (Poly Haven, CC0) instead of wall plaster; **Stilargo → Rebuild Paving** rewrites `LandmarkStone.mat`. Tree leaves are darker and greyer (**Stilargo → Rebuild Trees**, which rewrites the shared material set).
`Lighting.json` presets may set `goldenTintPercent` (default 100, the old split toning); `ashenOvercast` uses 0 and `saturationPercent` -8. New tour `Tools/PhotoTours/TownOvercast.json`. No scene, `World.prefab`, volume profile or ProjectSettings change.

### 2026-12-23 · Claude for FL (city plan steps 0-3a, branch `feature/lighting-panel`)

**`World.prefab` is regenerated** (new cover and kerb props, worn ground material), so please don't touch it on another branch until this is merged. `AtmosphereAssets.asset` holds the overcast sky (**Stilargo → Rebuild Overcast Sky**). No scene, volume profile or ProjectSettings change.
Light: `ashenOvercast` uses a scanned grey sky (`overcastSkyLux`), no fill and no clouds. Open ground: new `OpenGround.json` lists what stands in gardens, yards, meadows and squares and switches farming, market stalls and café terraces (all off); `Town.json` `clutterChance` is 0. Ground: one worn mesh (`WornGround`, `HDRP/LayeredLit`, only for the ground as FL decided) over the flat one, which stays for walking and clicking; new `GroundWear.json`. Cover: `CoverPointView` places six ruin pieces instead of cubes and no longer needs its scene material.
Photo tours: `visionPoints` keeps spots explored; new `TownFog.json` and `TownFogEdge.json`.

### 2026-12-24 · Claude for FL (look contest and looser look rules, branch `feature/look-contest`)

**`CLAUDE.md` changes for look work, on this branch only until merged:** look rounds (one agent changes, takes shots, looks and adjusts, up to ten rounds), custom HDRP shaders allowed for surfaces and finishing effects, and real-world light values are a starting point instead of a rule. Everything else still runs once and is routed as before. @Ci: say so if you disagree.
The branch rebuilds two Three.js views in Unity, the start bedroom and the canal at blue hour, to see whether Unity can match them. `Tools/LookContest` exports the web scene and takes the shots; `Editor/LookContest` builds it in an unsaved scene with its own material copies, so no game scene, prefab, material, volume profile or ProjectSettings changes.
New shaders: `Stilargo/HDRP/Weathered` (HDRP/Lit with wear by world position; `HdrpMaterials.MakeWeathered`) and `Stilargo/ContestFinish`. New sky `canal_bluehour`, painted over `overcast_soil_puresky` by `make_skies.py`.

### 2026-12-24 · Claude for FL (blue hour in the town, branch `feature/look-contest`)

The look of the contest is in the game. **`Lighting.json` now starts with the new preset `blueHour`**; set `presetName` back to `ashenOvercast` for the grey day. A preset may have an `evening` part: dusk sky, fixed exposure, haze, street and bridge lamps, a lantern over the soldier in the start house, lit windows. Without it a preset is daylight as before. The Lighting menu keeps the evening while its sliders change.
`Water.json`: `isCanalMirrored` and `canalMirror...` keys. The canal is now a drawn mirror (`CanalMirror`, a second camera that only runs while water is in view) instead of an HDRP water surface; `false` brings that back. Ponds are still HDRP water. New `SurfaceWear.json`: damp, puddles and paving brightness.
**Shared materials changed:** quay, bridge and dressed stone (`Stone`, `StoneDark`, `StoneGrime`, `Ashlar`) use the scans `rock_pitted_mossy` and `brick_moss_001`; these, the baked house sheets, `Glass`, `LampGlow` and `Cobble` use `Stilargo/HDRP/Weathered`, and `WornGround.mat` uses the new `Stilargo/HDRP/WeatheredGround`. This shows by day too. **Stilargo → Rebuild Surface Wear** and **Rebuild Evening Assets** make them again; no models or prefabs change.
**Contracts:** `SceneLights` takes `AtmosphereAssets`; `CitySpawner` has `StreetLamps()`, `Bridges()` and `CanalWater`. `AtmosphereAssets.asset` holds the dusk sky and the canal material. New tour `Tools/PhotoTours/BlueHour.json`. No scene, prefab, volume profile or ProjectSettings change.

### 2026-12-24 · Claude for FL (web preview on GitHub Pages)

`.github/workflows/web-preview-pages.yml` publishes the Three.js preview to https://ayazis.github.io/Stilargo/ whenever `main` changes it, its art or `StreamingAssets`. Config and art changes therefore go public on merge.

### 2026-12-25 · Claude for FL (simulated water, branch `feature/interactive-water`, from `feature/overgrowth`)

New graphics setting **Water** (Basic, High, Ultra; `waterQuality` in `Graphics.json`, saved choices without it get High). From High on the canal and the ponds are simulated on the graphics card, with wind waves that never stop (`Gameplay/Water`, `Art/Shaders/Resources/WaterWaves.compute`): things thrown in make rings, boats rock and leave wakes, waves come back from the quays, break on wrecks and die in the reeds, and tear holes in the duckweed. Basic is the water as it was. Tuning is in the new `WaterWaves.json`; `Water.json` gains `canalSkyContrast`, which makes ripples show from above.
Lures can now be thrown into water: it splashes, draws mutants to the nearest bank, and a bottle floats for a while. Shots that miss can land in it. New sounds `WaterPlop` and `WaterSplash`.
`CanalMirror` became `Gameplay/Water/WaterMirror` and also draws the ponds from High on (Basic keeps HDRP water there). `Stilargo/HDRP/Weathered` moves the water sheet's corners.
**Contracts:** `AtmosphereInstaller.Water` / `CombatInstaller.Water` (`OpenWater`, `Core/Water/IOpenWater`) is where to report anything else that hits water: `Splash(point, kind)`. `CitySpawner` has `Boats()` and `Ponds`. `StealthOrders.Thrown` also fires for lures that land in water. `PhotoTour.json` has `waterShowcase` (`Tools/PhotoTours/Water.json`, `WaterThrow.json`). No scene, prefab, volume profile or ProjectSettings change.

### 2026-12-25 · Claude for FL (web preview removed, branch `feature/remove-web-preview`)

FL no longer wants the Three.js version. `Tools/ThreePreview`, its GitHub Pages workflow and the look contest scripts that needed it (`export_layout.mjs`, `capture_web.mjs`, `compare.py`) are gone; git history has them. `make_skies.py` stays, because it paints the blue hour sky. `Editor/LookContest` still works with an existing `Builds/LookContest/layout.json`, but that file can no longer be made again. No game code, scene, prefab or ProjectSettings change.
