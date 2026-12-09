# Game Design Document -- Post-Apocalyptic RTS

**Version:** 0.2 -- Concept and Gameplay Foundations\
**Status:** In development\
**Last updated:** December 2, 2026

*A tactical real-time strategy game about survival, territory,
information, and building an organization in an abandoned city.*

------------------------------------------------------------------------

## 1. High Concept

The game is a real-time strategy game set in a post-apocalyptic city
where multiple players attempt to conquer and control the entire city.

Each player starts with a small base, such as a single house, and a
limited group of people. From this vulnerable position, the player must
build an organization, explore buildings, recruit soldiers, gather
resources, and expand their territory.

The city is not empty. Mutants or zombies roam the streets, while other
players are also trying to establish and expand their own territory.

The main challenge is not simply to become militarily stronger, but to
develop a well-organized, well-informed, and strategically capable
organization.

**Core gameplay pillars:**

-   Conquer and defend territory.
-   Explore, occupy, and develop buildings.
-   Recruit, train, and specialize soldiers.
-   Gather intelligence about opponents.
-   Fight tactical battles.
-   Build an economy and supply network.
-   Expand strategically without becoming vulnerable.

## 2. Game Identity and Inspirations

The game combines ideas from several existing titles, but should
ultimately develop its own identity.

  -----------------------------------------------------------------------
  Inspiration                         Relevant elements
  ----------------------------------- -----------------------------------
  Company of Heroes                   Tactical combat, squads, cover,
                                      flanking, and terrain

  The Last of Us                      Post-apocalyptic atmosphere and
                                      world

  War Dogs                            Gaining experience through actions
                                      and assigned work

  Tower-defense games                 Base defense, fortifications, and
                                      progression
  -----------------------------------------------------------------------

The central design philosophy is that **smart play should be more
effective than simply having the largest number of soldiers**.

## 3. World and City Structure

The world consists of a procedurally generated city containing different
buildings, streets, and city blocks.

### 3.1 Buildings

Buildings can vary in:

-   Size and number of floors.
-   Internal layout and rooms.
-   Number of entrances.
-   Structural condition.
-   Location and connections to other buildings.
-   Strategic and economic value.

Possible locations include houses, apartment buildings, shops,
industrial buildings, hospitals, police stations, churches, and parks.

Special locations may provide unique benefits.

### 3.2 City Blocks

City blocks consist of multiple buildings. Their size and layout can
vary.

Capturing an entire block of six buildings provides an additional bonus.

Possible benefits include:

-   Increased defense.
-   Improved observation and awareness.
-   Better area control.

A separate bonus may be awarded when the entire block is connected to
the player's main base.

### 3.3 Streets and Intersections

Streets form important boundaries and routes between buildings.

Intersections may provide strategic or economic advantages. Their exact
mechanics still need to be designed.

## 4. Territory and Building Capture

Capturing buildings is one of the game's central mechanics.

A player can explore, occupy, and eventually claim buildings.

### 4.1 Capture Process

The intended process is:

1.  Discover a building.
2.  Explore the building.
3.  Investigate enemy presence.
4.  Secure rooms and floors.
5.  Search the entire building.
6.  Occupy at least one room or floor.
7.  Officially claim the building.

A building cannot be officially claimed until it has been fully searched
and at least one room or floor is occupied.

### 4.2 Building Status

Proposed status model:

  Status     Meaning
  ---------- -----------------------------------------------------
  Unknown    The building's contents and situation are not known
  Explored   The building has been scouted
  Occupied   The player's units are inside the building
  Claimed    The building is officially owned by the player

Structural condition and logistical connectivity may be tracked
separately from this status.

### 4.3 Visibility of Ownership

The current preference is a combination of:

-   Ownership clues that are visible at close range, such as graffiti
    and markings.
-   Information that must be obtained through reconnaissance.

Ownership should therefore not always be immediately obvious to other
players.

### 4.4 Connectivity and Isolated Buildings

Buildings can be claimed even when they are disconnected from the
player's main territory.

However, isolated buildings may have limitations involving:

-   Supply.
-   Communications.
-   Income.
-   Upgrades.
-   Defense.

Being fully connected to the main base should provide benefits.

## 5. Buildings and Structural Systems

### 5.1 Rooms

Buildings are divided into rooms and floors.

The room stays the strategic unit for capture, search and garrison.
Since phase 3 (see `docs/phase-3-plan.md`), interiors are also walkable
spaces: walls, doors, stairs, windows and furniture block movement and
sight, so small teams can sneak and fight inside buildings. Furniture is
simulated only as blocking (movement and sight), not as individual
objects with their own state.

### 5.2 Breaching and Creating Openings

Players can break through walls and doors to create new passages,
including passages between adjacent buildings.

What is possible depends on:

-   Available tools.
-   Research and unlocked technologies.
-   Construction materials.
-   Soldier skills.
-   Time required.
-   The type of wall or door.
-   The building's structural condition.

Not every wall can be breached with every tool.

A building may be at risk of collapse, contain damaged floors, or
require repairs before it can be safely used.

Openings can also be used by opponents if they discover them.

### 5.3 Floors and Verticality

Different floors have different tactical functions.

  Location       Possible functions
  -------------- -------------------------------------------------
  Ground floor   Access and direct defense
  First floor    Observation and infantry positions
  Upper floors   Snipers and communications
  Roof           Drones, observation, and anti-aircraft defenses

Some upgrades are only available on specific floors. Others can be
installed in multiple places but work better at certain heights.

Access to upper floors does not always have to be through the ground
floor. Fire escapes, garages, climbing routes, and other access points
may provide alternative routes.

## 6. Infiltration and Sabotage

Infiltration should be a fully viable strategic playstyle.

Small specialized teams may be able to:

-   Enter buildings without being detected.
-   Disable cameras.
-   Sabotage communication equipment.
-   Gather intelligence.
-   Create alternative entrances.
-   Investigate enemy positions.

Defenders can invest in security, patrols, and detection systems.

The exact infiltration and detection mechanics still need to be
designed.

## 7. Reconnaissance, Vision, and Intelligence

Information is a strategic resource.

What a player knows depends on the positions and capabilities of their
units and equipment.

Possible intelligence-gathering tools include:

-   Reconnaissance soldiers.
-   Snipers.
-   Cameras.
-   Drones.
-   Sound detection.
-   Radio interception.
-   Night vision.
-   Observation from upper floors.

Soldiers have a limited field of view. Facing direction, distance,
skills, surroundings, and upgrades influence what they can detect.

Buildings block line of sight. Height and lighting conditions affect
visibility.

Information does not always have to be current: a player may see an
enemy's last known position without knowing whether the enemy is still
there.

## 8. Sound

Sound is primarily an information source between players.

-   Gunfire can reveal information about enemy positions.
-   The accuracy of that information depends on the player's
    sound-interception capabilities.
-   Better equipment may determine the direction or location of sounds
    more accurately.
-   Suppressors can provide a tactical advantage.
-   The effect of sound on monsters should remain limited.

Sound can therefore reveal a player's position even when the opponent
has not directly seen them.

## 9. Monsters and Mutants

The city contains simple mutants or zombies that roam the streets.

Characteristics:

-   They attack people they encounter.
-   Their numbers, strength, and speed may vary.
-   They are primarily a threat during the early game.
-   As players become stronger, human opponents become more important.
-   They do not spontaneously spawn inside buildings.
-   Large hordes are not a central part of the game.

## 10. Economy and Progression

The economy should play an important role.

A larger and safer territory should generate more income.

Possible sources of income include:

-   Secure territory.
-   Buildings.
-   Buildings that are not damaged.
-   Possibly residents or survivors.
-   Special locations.
-   Strategic intersections.

Money may be spent on:

-   Recruitment.
-   Training.
-   Repairs.
-   Defensive structures.
-   Upgrades.
-   Research.
-   Expansion.

Research points and physical loot or materials have also been discussed
as possible additional resources.

Exact income, resource types, upkeep costs, and supply mechanics remain
open design questions.

## 11. Soldiers and Units

Soldiers are individuals with their own skills, experience, equipment,
and injuries.

There are no mandatory fixed classes. Players can freely assemble
squads.

### 11.1 Squad Control

The intended control scheme is hybrid:

-   Squads can be controlled as groups.
-   Individual soldiers can be selected separately.
-   Players can organize groups as they see fit.

A possible maximum squad size is twelve soldiers. This is not yet a
final decision.

### 11.2 Experience and Specialization

Soldiers gain experience by performing specific actions.

  Activity                                    Skill
  ------------------------------------------- -----------------------
  Hitting and eliminating enemies             Assault
  Healing people                              Medical
  Building and repairing                      Support / Engineering
  Moving without being detected               Stealth
  Gathering intelligence                      Recon
  Using radios and communications equipment   Communications
  Training other soldiers                     Leadership / Training

Players can develop soldiers into roles that reflect the activities in
which they have gained experience.

### 11.3 Skill Categories

Proposed categories:

**Combat** - Assault. - Heavy Weapons. - Marksmanship. - Explosives. -
Medical.

**Reconnaissance and infiltration** - Recon. - Stealth. - Sniper. -
Communications.

**Engineering and support** - Engineering. - Logistics. - Maintenance. -
Electronics.

**Leadership and training** - Leadership. - Training. - Organization.

**Base management** - Cooking. - Hygiene. - Pest Control. - Maintenance.

This is a proposed skill structure, not a finalized list.

### 11.4 Recruitment and Training

Soldiers are valuable and should not become available instantly.

Possible recruitment options:

1.  **New recruits:** cheaper, but inexperienced and requiring
    substantial training.
2.  **Trained soldiers:** more expensive, but already partially
    specialized.
3.  **Experienced specialists:** very expensive, but ready for immediate
    deployment.

Training can take place in suitable buildings.

Soldiers should not be producible without limits or instantly.

### 11.5 Army Size

The desired scale is at least a medium-sized army of approximately
50--100 soldiers per player, with room to grow depending on city size.

A large army creates additional management, training, and supply
challenges.

## 12. Combat System

Combat is tactical and takes inspiration from Company of Heroes.

Important factors include:

-   Distance.
-   Number of soldiers.
-   Cover.
-   Training and experience.
-   Weapons and equipment.
-   Elevation.
-   Flanking.
-   Positioning.
-   An element of luck.

### 12.1 Automatic Behavior

Much of the behavior happens automatically:

-   Soldiers seek cover when under fire.
-   Training affects how effectively they find and use cover.
-   Suppression reduces their effectiveness.
-   When flanked, soldiers may automatically reposition.
-   The player must issue retreat orders manually.

### 12.2 Suppression

When a squad comes under heavy fire, it may become suppressed.

Suppression reduces its ability to return fire effectively and may also
affect its freedom of movement.

### 12.3 Range and Accuracy

Combat at longer ranges generally lasts longer because soldiers are less
accurate.

Better-trained and better-equipped soldiers have advantages in accuracy
and survivability.

### 12.4 Combat as a Game of Chess

Combat should continuously generate information.

During a battle, the player should be able to decide to:

-   Press the attack.
-   Flank the enemy.
-   Reposition.
-   Retreat.
-   Call in reinforcements.
-   Deploy smoke.
-   Use an alternative route.

The goal is to make combat a tactical game of chess in which information
and timing matter.

### 12.5 Weapons and Equipment

Possible equipment includes:

-   Rifles.
-   Machine guns.
-   Rocket launchers.
-   Grenades.
-   Mines.
-   Smoke grenades.
-   Flashbangs.
-   Suppressors.
-   Possibly pepper spray.

## 13. Injuries and Medical Care

Soldiers can suffer different levels and types of injury.

  Status            Effects
  ----------------- -----------------------------------------------------
  Lightly injured   Limited consequences; may recover naturally
  Injured           Reduced effectiveness; may be treated in the field
  Down              Seriously wounded; needs help within a limited time

### 13.1 Downed State

A soldier who has been shot may enter the **Down** state.

-   The soldier slowly bleeds out.
-   A teammate can provide first aid.
-   First aid slows the bleeding.
-   This creates more time for evacuation.
-   Without help, the soldier eventually dies.

The player must decide whether attempting a rescue is worth the risk.

### 13.2 Specific Injuries

-   Arm injuries reduce shooting effectiveness.
-   Leg injuries reduce movement speed.
-   Flashbangs can temporarily impair vision or hearing.
-   Pepper spray may cause temporary effects.

Recovery can take place in the field or in an infirmary, depending on
injury severity, skills, and available medical supplies.

## 14. Multiplayer and Game Modes

Online multiplayer is likely to be the primary game mode.

Single-player against AI is suitable for the first version and for
tutorials.

Possible future additions:

-   Co-op.
-   Diplomacy.
-   Temporary agreements.
-   Non-aggression pacts.
-   Cooperation between players.

The preliminary number of opponents is between zero and six, depending
on city size and match duration.

All players are present from the beginning of the match.

## 15. Victory and Defeat Conditions

The primary victory condition is to conquer the entire city.

Other possible conditions:

-   Having the largest percentage of territory when a time limit
    expires.
-   Eliminating all opponents.

Players can be eliminated while the match continues. Finishing in second
place can still be a meaningful outcome.

Defeat conditions have not yet been finalized. Possible factors include:

-   Losing all territory.
-   Losing a command center.
-   Losing a general.
-   Financial collapse.
-   Supply problems.

The death of a general does not necessarily have to result in immediate
game over.

## 16. Visual Style

Realistic graphics are desirable, but not required for the first
version.

A low-poly or hybrid 3D approach is acceptable if the gameplay works
well.

Priorities:

1.  Functional gameplay.
2.  Strategic depth.
3.  Maintainable technology.
4.  An expandable world.
5.  Visual quality.

## 17. Open Design Questions

The following major topics still need to be developed:

  Topic                                      Status
  ------------------------------------------ --------
  Economy and resources                      Open
  Supply and logistics                       Open
  Squad leaders and leadership               Open
  Autonomous squad behavior                  Open
  Communication range                        Open
  Base management and personnel allocation   Open
  AI opponents                               Open
  Technology and research                    Open
  Diplomacy and multiplayer                  Open
  General and command structure              Open
  Exact combat calculations                  Open
  City size and scale                        Open
  Technical architecture                     Open
  MVP and development plan                   Open

## 18. Core Design Principles

1.  Strategic thinking should be more valuable than overwhelming
    numerical superiority.
2.  Information is an important part of warfare.
3.  Buildings and terrain are strategic assets.
4.  Soldiers are valuable individuals, not disposable units.
5.  Players should have substantial freedom to assemble and develop
    their organization.
6.  Automation should reduce unnecessary micromanagement.
7.  Combat should create opportunities for tactical decisions.
8.  The economy should balance expansion and maintenance.
9.  Procedural generation should make matches varied.
10. The first version must remain manageable, while the architecture
    should allow future expansion.

**Overall goal:** Create a deep RTS in which the player does not merely
command an army, but builds an entire organization attempting to control
a post-apocalyptic city.
