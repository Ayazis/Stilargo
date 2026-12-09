# Stilargo — Phase 2: From one house to an organization

## Context
Phase 1 proved the loop: scout through fog, scavenge, claim and fortify a house, fight an AI rival and hold the hill. Since then, the canal town, building income, multiple claims, recruiting and an autonomous rival have landed.

`GameConcept.md` (v0.2) describes the full game: a tactical RTS about **territory, information and soldiers as valuable individuals**. Phase 2 moves the playable game toward that concept. It stays **single-player against one AI rival**, which the concept names as the first version.

**Phase 2 goal:** a match where you grow from one house into a territory of several buildings and blocks. You take buildings room by room, your soldiers gain experience and get wounded, mutants roam the streets early on, and you win by controlling the most territory.

## What already exists (keep and build on)
| Concept topic | Already in the game |
|---|---|
| Procedural city, buildings, blocks | Canal town with plots, blocks, landmarks (`CanalTownGenerator`, `PlotUse`) |
| Fog, line of sight, height | Two-layer fog, `CitySkyline`, rooftop vision, rival fog grid |
| Claiming buildings | `HouseClaim`, `HouseLedger`, teams, ruins and confiscation |
| Fortification | Barricades, windows, roof turrets (`FortificationShop`) |
| Economy | `Wallet`, `HouseIncome`, wear and repair |
| Squads and orders | Selection, waypoints, formations, stances, garrison, cover |
| Recruitment | `Barracks` (cost, cooldown, cap) for both sides |
| AI opponent | Scored `RivalBrain` with intel, economy and tactics |

## Steps (in build order)
Each step is one small, playable change with EditMode tests for its Core rules, its tunable values in a JSON config file and a Windows build at the end. A step replaces old behaviour only when its replacement is playable.

### Part A: Soldiers as individuals
1. **Soldier identity**
   - Core: `Soldier` holds name, skills (`SkillSet`: level and XP per skill) and equipment slot. A `Roster` holds every soldier of a team.
   - Start with the combat-relevant skills only: Assault, Marksmanship, Medical, Recon, Engineering.
   - Skill levels feed existing numbers: hit chance, sight radius, repair speed.
   - Config: `Soldiers.json` (skill caps, bonus per level).
2. **Experience from actions**
   - Core: `ExperienceAwards` turns events into XP: hits and kills → Assault/Marksmanship, healing → Medical, repairs and building → Engineering, spotting enemies → Recon.
   - HUD: the selected soldier shows name, skills and a level-up notice.
3. **Injuries and the downed state**
   - Core: `InjuryState` (Healthy, Lightly injured, Injured, Down, Dead). Down soldiers bleed out over time instead of dying at 0 HP.
   - First aid by a nearby teammate slows bleeding; carrying a downed soldier back to a claimed house saves them.
   - Arm injury lowers hit chance, leg injury lowers move speed. Light injuries heal over time.
   - Config: `Injuries.json` (thresholds, bleed-out seconds, penalties).
4. **Suppression and automatic cover**
   - Core: `Suppression` builds up under incoming fire and lowers hit chance and move speed.
   - Under fire, soldiers move to the nearest free cover point on their own (`CoverMap`); higher skill finds better cover faster. Flanked soldiers reposition.
   - Retreat stays a manual order.

### Part B: Buildings and capture
5. **Building interiors (rooms and floors)**
   - Core: `BuildingInterior` derives floors and rooms from a plot (size, storeys, style). Rooms, not objects, are the unit of play.
   - Garrison slots belong to rooms and floors. No visual interior yet; the building panel lists floors and rooms.
6. **Capture process and building status**
   - Core: `BuildingStatus` (Unknown, Explored, Occupied, Claimed). Units inside a building search it room by room over time (`BuildingSearch`); enemies inside must be cleared first.
   - A building can only be claimed once it is fully searched and at least one room is occupied. This replaces the instant claim button.
   - Searching can turn up loot, which replaces some of the street loot caches.
   - Config: `Capture.json` (search seconds per room).
7. **Ownership is information**
   - Other teams' buildings show their owner only when seen up close or scouted. Unscouted buildings show as Unknown.
   - Fog keeps **last known positions**: enemy markers stay, greyed out, where they were last seen.
8. **Blocks and connectivity**
   - Core: `TerritoryMap` tracks owned buildings per block. A fully owned block gives a defence and sight bonus.
   - A building is **connected** when a chain of owned buildings or blocks links it to the base. Isolated buildings earn less income and cannot be upgraded.
   - Config: `Territory.json` (block bonus, isolation penalty).

### Part C: The city fights back
9. **Mutants**
   - Simple mutants roam the streets in small groups and attack any human they see. They never spawn inside buildings.
   - Their number is highest early and thins out over the match, so the rival becomes the main threat.
   - Core: `MutantSpawner` rules and a small `MutantBrain`; they reuse combat and navigation.
   - Config: `Mutants.json` (group size, speed, health, spawn curve).
10. **Sound as information**
   - Gunfire creates a sound event. The other team sees a pulse on the map near the shooter, more accurate the closer it is.
   - Suppressors (later equipment) will shrink this pulse. Mutants mostly ignore sound.

### Part D: Territory match
11. **Territory economy**
   - Income comes from owned territory: per building, scaled by condition, connectivity and block bonus. This builds on `HouseIncomeRate`.
   - Special locations (church, school, tavern, intersections) give their bonus to the owner.
12. **Recruitment tiers and training**
   - The `Barracks` offers three tiers: raw recruits (cheap, low skills), trained soldiers, specialists (expensive, high skills in one area).
   - A claimed house can be set as a training building; soldiers stationed there slowly gain XP in a chosen skill.
13. **Victory: territory instead of the hill**
   - Win by owning every building, or by owning the largest share of territory when the match timer runs out. Lose when you own no building and have no soldier left (unchanged).
   - The hill and its strategies are removed once this is playable.
   - Config: `Match.json` (time limit, win share).
14. **Rival on the new rules**
   - The rival searches and claims buildings room by room, values blocks and connectivity, recruits by tier, rescues downed soldiers and avoids mutants. New strategies plug into the existing scored `RivalBrain`.
15. **HUD for the organization**
   - Soldier panel (skills, injuries), building panel (status, floors, search progress), territory share and match timer, last-known markers and sound pulses.

## Split between Ci and FL
Same split as phase 1: **Ci** takes soldiers, combat and AI; **FL** takes the world, territory and economy. Each works on `feature/<name>` branches and owns their own feature folders.

| Order | Ci: soldiers, combat, AI | Status | FL: world, territory, economy | Status |
|---|---|---|---|---|
| 1 | 1. Soldier identity | Done | 5. Building interiors (by Ci) | Done |
| 2 | 2. Experience from actions | Done | 6. Capture process (by Ci) | Done (PR #35) |
| 3 | 3. Injuries and downed state | Done | 7. Ownership and last known positions (by Ci) | Done (PR #36) |
| 4 | 4. Suppression and automatic cover | Done | 8. Blocks and connectivity (by Ci) | Done |
| 5 | 9. Mutants (by FL) | Done (PR #33) | 10. Sound | Done (PR #33) |
| 6 | 12. Recruitment tiers and training | Done (PR #34) | 11. Territory economy (by Ci) | Done |
| 7 | 14. Rival on the new rules | Done (PR #37), pacing to tune | 13. Victory: territory (by Ci) | Done |
| 8 | — | | 15. HUD | |

**Dependencies**
- Step 12 needs 1 and 2. Step 13 needs 8 and 11. Step 14 needs 6, 8 and 13, so Ci starts it last.
- Step 15 reads from everything, but each step adds its own small HUD piece first; step 15 tidies them into one layout.
- Before a dependency is merged, code against its contract and test with fakes.

## Out of scope (phase 3+)
- Breaching walls and new passages, structural collapse.
- Infiltration, sabotage, cameras, drones, radio interception.
- Floor-specific upgrades (snipers upstairs, anti-air on roofs).
- Research and technology, extra resource types, supply lines.
- The full skill list (base management, leadership), generals and command structure.
- Equipment beyond rifles (grenades, smoke, mines, flashbangs, rocket launchers).
- Multiplayer, several AI rivals, diplomacy.
- Army scale of 50–100 soldiers per player (needs profiling first).

## Open questions (decide before the step that needs them)
1. **Visual priority:** `GameConcept.md` puts visuals last and allows low-poly; `CLAUDE.md` sets a photoreal target. Which wins for phase 2?
2. **The hill:** remove it in step 13, or keep it as a special location that gives a bonus?
3. **Interiors:** are rooms abstract data in phase 2 (as planned), or should units visibly move through modelled interiors?
4. **Squad size:** the concept suggests up to 12. Do we cap squads in phase 2?
5. **Downed rescue:** is first aid in the field enough, or must downed soldiers be carried home?

## Verification
- EditMode tests pass for every new Core rule (skills, XP, injuries, suppression, interiors, search, territory, mutants, income, victory).
- In the exe, play a full match: recruit soldiers, survive the early mutants, search and claim several buildings, complete a block, lose and rescue a downed soldier, see the rival expand, and win or lose on territory.
- No new compiler warnings.
