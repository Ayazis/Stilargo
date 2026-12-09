# Post-Apocalyptic RTS --- GDD Addendum (v0.3)

**Document type:** Incremental design update\
**Language:** English\
**Baseline:** GDD v0.2\
**Coverage:** New decisions and refinements from questions 91--109\
**Status convention:**\
- **Confirmed:** Explicitly selected or approved by the designer. -
**Provisional:** A direction or proposal that is promising but still
needs validation. - **Open:** Not yet decided.

This document records only information added or clarified after GDD
v0.2. It is intended to accompany the original GDD, not replace it.

------------------------------------------------------------------------

## 19. Command, Leadership, and Unit Behaviour

### 19.1 Squad leaders

**Status: Confirmed direction**

Squad leaders combine several leadership benefits: - Improve
communication and the speed or reliability of order execution. - Improve
squad cohesion and overall effectiveness. - Help soldiers react more
effectively under fire and in unexpected situations. - Allow the squad
to make better autonomous decisions within the player's orders.

Leadership should improve coordination and decision-making rather than
simply making a squad overwhelmingly powerful.

If a squad leader is killed or incapacitated: - The squad continues
following its last order. - Another soldier automatically assumes
temporary leadership. - The replacement's leadership skill affects the
squad's effectiveness. - The player can later appoint a new leader or
reorganise the squad.

### 19.2 Individual and squad-level behaviour

**Status: Confirmed**

Behaviour settings and stances must be available both to whole squads
and to individual soldiers. The player should be able to issue broad
squad orders while retaining the ability to override the behaviour of a
particular soldier.

Stances define how a unit interprets situations rather than dictating
every movement.

Initial stance concepts: - **Defend / Hold:** Hold the assigned
position, seek cover, and respond to threats without willingly
abandoning the position. - **Aggressive / Engage:** Actively engage,
pursue, or flank nearby enemies. - **Stealth / Avoid:** Avoid detection
and unnecessary combat. - **Follow orders:** Prioritise the explicit
order as closely as possible.

A unit using an aggressive stance may pursue a retreating enemy even if
this leaves its original post undefended. The player can set a pursuit
limit, such as a distance or designated boundary. Once that limit is
reached, the unit stops pursuing and seeks a suitable new position or
cover.

### 19.3 Communication and command networks

**Status: Confirmed direction; implementation details open**

Losing communication should not make a squad uncontrollable or cause it
to behave randomly. Units continue executing their last order.

Poor communication can instead: - Delay reports reaching headquarters. -
Reduce the detail or reliability of information received. - Restrict the
complexity or precision of new orders. - Make it harder for the player
to understand the squad's current situation.

Claimed intermediate buildings, communication facilities, and relay
towers can improve the network and extend effective communication.

Enemy communication sabotage should be possible as a specialised
strategic option. It may require researched technology, specialist
equipment, and a substantial investment.

### 19.4 Work assignments and reserve forces

**Status: Confirmed direction**

Soldiers who are not fighting can perform useful work, including: -
Guarding buildings and remaining alert. - Building and reinforcing
defences. - Repairing structures and equipment. - Training. - Logistics
and supply work. - Communications. - Medical care. - Cooking, cleaning,
and hygiene-related work.

The player can configure assignments through a combination of: -
**Permanent roles:** A soldier keeps a defined function until
reassigned. - **Priorities:** A soldier performs tasks in a chosen
priority order. - **Temporary orders:** A soldier completes a task and
then returns to their previous role.

The player should also configure how personnel react when a base or
building is attacked. Some soldiers can be designated as immediately
deployable defenders, while others remain at essential jobs if
sufficient reserve personnel are available.

------------------------------------------------------------------------

## 20. Alarm and Alert System

**Status: Confirmed direction; detailed implementation open**

The alarm system should be largely automatic by default. Units respond
to local or area alarms unless the player has explicitly configured an
exception, such as a critical permanent assignment.

### 20.1 Alarm propagation levels

The system may support several overlapping levels: - **Building alarm:**
Alerts personnel within an individual building. - **Building-block
alarm:** Alerts personnel across a complete block (the current block
concept consists of six buildings). - **Area alarm:** Alerts units
across a larger area, subject to communication coverage. - **Central
alarm:** Reports the incident to headquarters.

Building and building-block alarms may coexist. The final relationship
between these levels remains open.

### 20.2 Alarm triggers

An alarm can be triggered when an enemy is actually detected, or when
surveillance identifies suspicious activity.

Potential detection sources include: - Soldiers who visually spot an
enemy. - Microphones or soldiers detecting suspicious sounds. - Cameras
detecting suspicious movement. - Other researched surveillance or
detection systems.

An alarm does not have to be audible. Silent notifications through an
internal system or communications network can alert defenders without
necessarily warning an infiltrator that they have been detected.

### 20.3 Alarm levels

Initial proposed levels: 1. **Suspicious activity:** Personnel become
more alert, but do not necessarily abandon their positions. 2. **Enemy
detected:** Local defenders respond and nearby units may be alerted. 3.
**Under attack:** Defenders and designated reserves are activated, and
the warning can be propagated more widely.

### 20.4 Sabotage and network intrusion

Disabling or sabotaging enemy alarm systems is a possible advanced
capability. It should be powerful and expensive, likely requiring
later-game research and specialist equipment.

Potential advanced actions include: - Disabling alarm systems. -
Intercepting or disrupting alarm messages. - Accessing enemy cameras or
networks. - Potentially feeding false information or triggering false
alarms.

The exact scope and counterplay for these actions remain open.

------------------------------------------------------------------------

## 21. Infiltration, Espionage, and Stealth

**Status: Confirmed direction**

Stealth is a full strategic playstyle, not a separate mission mode. Any
soldier can potentially be used as an infiltrator. The player equips and
controls soldiers normally, then uses stealth behaviour and suitable
routes to infiltrate buildings or move through enemy territory.

### 21.1 Espionage actions

An infiltrator can be assigned actions inspired by agent mechanics in
*Rome: Total War II*. Actions have a probability of success based on: -
The soldier's skills and experience. - The difficulty of the action. -
The target building's security. - The opponent's detection skills. -
Cameras, microphones, and other detection equipment. - Relevant
equipment, upgrades, and technology.

Possible actions include: - Gathering information over a period of
time. - Performing an information-gathering action with a defined
outcome. - Discovering enemy troop numbers and composition. - Learning
about enemy defences, upgrades, and facilities. - Observing enemy
communications. - Sabotaging cameras or alarm systems. - Preparing a
building or area for a later assault by opening access routes or
creating other tactical advantages.

Infiltration should not include making buildings temporarily unusable as
a general action.

### 21.2 Detection and uncertainty

Detection should depend on multiple interacting factors: - Distance to
hostile soldiers. - Direction of view and line of sight. - Light and
darkness. - Noise produced by the infiltrator. - Infiltrator skill. -
Defender skill and experience. - Detection equipment and surveillance
coverage. - Building condition and environmental details.

Detection need not be binary. A defender may notice something suspicious
without immediately knowing the infiltrator's exact identity or
location.

Environmental examples: - A creaking floorboard in a poorly maintained
building may reveal movement. - Broken windows may make it easier to
observe the interior. - Interior lighting can make occupants more
visible from outside. - Street lighting can expose movement at night. -
Darkness can provide concealment, depending on clothing and equipment.

These environmental details should create tactical opportunities without
requiring every small environmental object to be simulated individually.

### 21.3 Behaviour after discovery

The infiltrator's current stance determines their response: - Continue
attempting the assigned task. - Take cover and defend themselves. -
Attempt to flee. - Fight back aggressively.

The player should be able to choose this behaviour through the same
stance and order system used for other soldiers.

### 21.4 Infiltration team size

Small teams of approximately 2--5 soldiers are likely to be most
practical for stealth operations. Larger groups can attempt stealth, but
should be easier to detect because they: - Make more noise. - Are harder
to conceal. - Are more difficult to move through restricted routes. -
Create more opportunities for detection.

These numbers are a design direction, not a final hard limit.

### 21.5 Outcomes of failed espionage

A failed action does not always have to expose the infiltrator
immediately. Possible outcomes include: - Success without detection. -
Partial success, such as incomplete information or temporary sabotage. -
Failure without useful results. - Suspicion without precise
identification. - Full detection, potentially leading to pursuit or the
infiltrator's death.

An infiltrator cannot be captured alive. The possible outcomes after an
encounter are: - The infiltrator completes the task and escapes. - The
infiltrator escapes without completing the task. - The infiltrator is
killed.

There is no prisoner, interrogation, or prisoner-exchange system for
infiltrators.

### 21.6 Clothing, camouflage, and equipment

**Confirmed direction**

Enemy-uniform impersonation or disguising an infiltrator as an enemy
soldier is not part of the design.

Clothing and camouflage can instead affect visibility: - Dark clothing
and gloves may reduce visibility at night. - Camouflage suited to parks,
trees, and vegetation can make soldiers harder to detect in those
environments. - Camouflage may also apply to objects or equipment. -
Camouflage effectiveness depends on the environment; woodland camouflage
should not work equally well in an urban street.

There is no separate infiltration-mission preparation screen. The player
equips each soldier with the desired weapons, clothing, camouflage, and
specialist equipment, then moves them through the world. Stealth mode
can be used when appropriate.

------------------------------------------------------------------------

## 22. Individual Equipment, Carry Capacity, and Ammunition

### 22.1 Carry capacity

**Status: Confirmed**

Every soldier has a maximum carrying capacity. Capacity and practical
load can be affected by: - Backpack size and type. - Physical training
and strength. - Experience or relevant specialisation. - Equipment
upgrades.

Carrying more weight can: - Reduce movement speed. - Increase fatigue. -
Make stealth movement less effective. - Potentially reduce reaction
speed or agility.

A larger backpack can increase capacity, but heavier equipment should
involve meaningful trade-offs.

### 22.2 Personal equipment profiles

**Status: Confirmed direction**

Soldiers have individual equipment, which the player can customise.
Equipment can include: - Primary and secondary weapons. - Ammunition. -
Protective clothing. - Camouflage. - Technical and surveillance
equipment. - Communications equipment. - Medical and other specialist
tools.

The player can create standard equipment profiles and assign them to
multiple soldiers, then customise individual loadouts when needed.

Possible profiles include standard infantry, heavy infantry,
reconnaissance, infiltrators, medics, engineers, and snipers. These are
equipment profiles, not necessarily rigid soldier classes.

### 22.3 Ammunition and consumables

**Status: Partially confirmed; exact simulation level open**

Ammunition should be tracked per soldier, while standard loadouts
minimise repetitive manual management.

The player should be able to: - Set standard ammunition quantities
through equipment profiles. - Override quantities for individual
soldiers. - Allow squad members to share ammunition. - Receive warnings
when ammunition is running low.

Other consumables may include grenades, smoke grenades, medical
supplies, and batteries.

### 22.4 Behaviour when ammunition runs out

Possible responses: - Share ammunition with squad members. - Switch to a
secondary weapon, if available. - Return to a supply point. - Report
that ammunition is depleted. - Withdraw if ordered or if their
configured behaviour requires it.

The player should be able to configure responses to low or depleted
ammunition.

**Open design question:** The designer is unsure how strict ammunition
depletion should be. The provisional recommendation is to make
ammunition finite and strategically meaningful, but avoid tracking
individual bullets manually. Ammunition is consumed automatically
through combat, with quantities tracked at soldier level and
replenishment handled through logistics.

------------------------------------------------------------------------

## 23. Fatigue, Sleep, Wellbeing, and Morale

### 23.1 Fatigue and sleep

**Status: Confirmed**

Soldiers accumulate fatigue. Fatigue is affected by: - Time spent
moving. - Running and strenuous activity. - Combat. - Heavy equipment. -
Insufficient rest.

Fatigued soldiers can: - Shoot less accurately. - React more slowly. -
Become less alert. - Perform less effectively while using stealth. -
Potentially recover from injuries more slowly.

Sleep is a required part of maintaining soldier effectiveness.

### 23.2 Day-night cycle

**Status: Confirmed direction**

The game has a day-night cycle. It affects visibility, detection,
stealth, and the timing of operations. Long journeys can cause soldiers
to arrive tired, making travel distance and timing strategically
relevant.

Night operations may offer concealment advantages, but only when
soldiers are sufficiently rested and appropriately equipped.

### 23.3 Wellbeing

**Status: Confirmed direction**

Do not require the player to manage individual food and water
inventories.

Instead, use an overall wellbeing factor influenced by: - Access to free
time. - Quality of meals and general care. - Social interaction with
other soldiers. - Adequate rest. - Potentially the quality of living
conditions.

Low wellbeing may gradually affect performance, morale, or teamwork.
Good base facilities can therefore improve military effectiveness
indirectly.

Food and care should be abstracted rather than tracked as individual
consumable inventories at this stage.

### 23.4 Morale

**Status: Confirmed for initial design**

Morale remains a system, with possible influences including: - Heavy
casualties. - Victories. - Prolonged combat. - Experienced leadership. -
Good care and living conditions. - Cohesion within a squad.

The exact consequences of low morale---such as reduced effectiveness,
disobedience, retreat, or desertion---remain open and should be
developed later.

------------------------------------------------------------------------

## 24. Time Scale and Duty Rotations

### 24.1 Game time

**Status: Confirmed**

The target time scale is approximately:

**1 in-game hour = 1 real-world minute.**

A full 24-hour in-game day therefore takes approximately 24 real-world
minutes.

This makes the day-night cycle meaningful within a multi-hour match
while allowing travel, fatigue, sleep, construction, and intelligence
operations to progress at a manageable pace.

Single-player time controls may be considered separately. Multiplayer
should use a consistent shared time scale so one player cannot
independently accelerate time.

### 24.2 Duty rotations

**Status: Confirmed direction**

Players can configure duty rotations: - Individually. - Per squad. -
With squads automatically relieving one another.

This allows buildings and important positions to remain staffed around
the clock without requiring the same soldiers to remain on duty
continuously.

### 24.3 Recovery time

**Status: Confirmed direction**

Rest should use predictable, fixed in-game recovery durations wherever
practical. This allows players to plan when soldiers will be available
again.

Injuries, wellbeing, facilities, and other factors may later modify
recovery speed or quality, but the basic system should remain
understandable and predictable.

------------------------------------------------------------------------

## 25. Construction, Building Functions, and Structural Damage

### 25.1 Construction and upgrades

**Status: Confirmed**

Construction combines resource investment and assigned labour: - The
player selects a construction project or upgrade. - The player pays the
required costs. - Soldiers are assigned to perform the work. -
Construction takes in-game time. - More or better-trained builders may
speed up the process.

This gives engineers and support personnel meaningful roles outside
direct combat.

### 25.2 Building suitability and conversion

**Status: Confirmed**

A building's original purpose influences which upgrades are most
suitable and efficient.

Examples: - Hospitals are naturally suited to medical facilities. -
Police stations are suited to weapons storage and security. - Factories
are suited to production and repair. - Schools are suited to training
and accommodation. - Churches may offer gathering, morale, or shelter
functions.

Other building types may be converted to these roles, but conversion can
cost more or be less efficient because of an unsuitable layout.

Some upgrades should be universal and available in almost any building,
such as basic barricades, reinforced doors, and cameras.

### 25.3 Structural damage and repair

**Status: Confirmed**

Specific building components can be damaged and repaired separately: -
Walls and façades. - Windows and doors. - Floors and stairs. - Roofs. -
Interior rooms.

A building also has an overall condition value. The overall condition
can influence: - Defensive strength. - Income. - Habitability and
wellbeing. - Upgrade availability. - Structural safety.

A damaged building may remain usable, but its reduced condition can
create economic and tactical disadvantages.

### 25.4 Modifying buildings during combat

**Status: Confirmed**

Buildings can be modified during an ongoing battle, subject to
construction time and required resources.

Possible actions: - Break through walls. - Barricade windows. - Seal
passages. - Reinforce floors. - Create emergency exits.

The time required depends on the structure, materials, tools, and
workers' skills. These changes can alter the tactical layout of a
building during a prolonged engagement.

------------------------------------------------------------------------

## 26. Outstanding Questions Introduced or Clarified in This Addendum

The following points remain open and should be resolved in later design
sessions:

1.  Exact benefits and numerical effects of squad leadership.
2.  Exact command-network range, latency, and order restrictions.
3.  How alarm levels propagate between buildings, blocks, areas, and
    headquarters.
4.  The cost, counterplay, and precise capabilities of advanced alarm
    sabotage and network intrusion.
5.  The detailed success-probability model for espionage actions.
6.  Whether espionage actions progress continuously, resolve instantly,
    or support both approaches.
7.  How suspicion and partial detection are represented to the player.
8.  The final equipment and skill requirements for different
    infiltration tasks.
9.  Exact carrying-capacity and encumbrance calculations.
10. How much ammunition detail is necessary to make logistics meaningful
    without excessive micromanagement.
11. Whether and how low morale can cause disobedience, retreat, or
    desertion.
12. The exact multiplayer time-control rules.
13. How injuries and wellbeing modify otherwise predictable rest and
    recovery times.
14. The detailed list of universal building upgrades and
    building-specific conversion costs.
15. The granularity of structural damage, repair, and construction
    during combat.

------------------------------------------------------------------------

## 27. Design Principles Reinforced by This Update

The new decisions reinforce several overall principles:

-   **Player control with useful autonomy:** Soldiers should make
    sensible local decisions, but the player retains control through
    orders, stances, limits, and individual overrides.
-   **Information is a strategic resource:** Reconnaissance, alarms,
    communication, surveillance, and espionage should shape tactical
    decisions.
-   **Stealth is a genuine alternative:** Infiltration should support
    information gathering, sabotage, and attack preparation---not merely
    serve as a weaker form of combat.
-   **Logistics should matter without becoming tedious:** Carry
    capacity, ammunition, construction materials, and supply networks
    should create strategic choices without requiring constant manual
    inventory management.
-   **People matter:** Fatigue, sleep, wellbeing, morale, leadership,
    and experience give soldiers continuity and value beyond their
    equipment.
-   **Buildings are evolving tactical spaces:** Their original purpose,
    condition, layout, upgrades, and player-made modifications should
    all matter.
-   **Time creates strategic pressure:** The day-night cycle, travel,
    rest, construction, and operations should interact through a
    consistent and understandable time scale.
