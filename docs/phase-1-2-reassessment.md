# Stilargo — Reassessment of phases 1 and 2 (2026-12-09)

Written against `main` at `436b97f` (PR #47). Sources: `docs/phase-1-plan.md`, `docs/phase-2-plan.md`, `GameConcept.md`, `docs/gdd-addendum-v0.3.md`, `CollaborationNotes.md` and the code. 1317 EditMode tests passed at the last run (PR #40).

## Phase 1: vertical slice — done, partly superseded
All 11 steps are merged (PRs 4–18). The loop it proved still works, but several parts have been replaced on purpose:

| Phase 1 decision | Now |
|---|---|
| URP, greybox | HDRP with a photoreal target (`CLAUDE.md`, PRs #41–46) |
| Win by holding the hill | Win on territory (phase 2 step 13); the hill is only a bonus spot |
| One house, one guy | Many houses, recruiting tiers, a roster of named soldiers |
| Rival state machine | Scored `RivalBrain` with intel, territory and training |

Nothing in phase 1 is left open. The plan doc is history now; its status table can stay as it is.

## Phase 2: from one house to an organization — 14 of 15 steps done
| Step | Status | Notes |
|---|---|---|
| 1–4 Soldiers (identity, XP, injuries, suppression) | Done | |
| 5 Building interiors | **Not built** (FL) | `PlaceholderInteriors` derives rooms from plot size; rooms are spread evenly over storeys in the HUD. Garrison slots don't belong to rooms yet. |
| 6 Capture process | Done (#35) | Search tuned in #40: 5 s per room, 4 floor cells per room |
| 7 Ownership as information | Done (#36) | |
| 8 Blocks and connectivity | Done | |
| 9–10 Mutants, sound | Done (#33) | |
| 11 Territory economy | Done | |
| 12 Recruitment tiers, training | Done (#34) | |
| 13 Territory victory | Done | |
| 14 Rival on the new rules | Done (#37), tuned (#40) | See open issues |
| 15 HUD | Done (#39) | **The plan's status table still shows this as open.** The layout has not been checked in the exe yet. |

### Phase 2 open questions, as things stand
1. **Visual priority:** decided in practice for photoreal (HDRP, graphics menu, house rollout, PRs #41–46). Not written down in the plan.
2. **The hill:** kept as a bonus spot (step 13).
3. **Interiors:** abstract rooms for now; depends on step 5.
4. **Squad size:** no hard squad cap; the barracks caps living units and the AI aims for 8 soldiers.
5. **Downed rescue:** both. First aid in the field slows bleeding; carrying home saves the soldier.

### Open issues
- **Step 5 is the last real gap.** Until it lands, floors and rooms are guesses, and the per-room HUD lines are placeholders.
- **The AI hoards money late.** In AI vs AI both sides end with about $30k: once every slot is fortified and every house repaired, nothing is left to buy.
- **The AI never raids.** In AI vs AI it only claims and defends; raid and confiscate never win the score.
- **No recorded end-to-end play test.** The phase 2 verification asks for a full match in the exe (recruit, survive mutants, search and claim, complete a block, rescue a downed soldier, see the rival expand, win or lose on territory). Nothing records that this was done.
- **Graphics work has outpaced gameplay since step 15.** PRs #41–46 are all visual. That fits the photoreal target, but it pulls effort from step 5 and the AI.

## How the GDD addendum v0.3 relates
The addendum (sections 19–27) is mostly **beyond phase 2**: leadership, communication networks, alarms, infiltration and espionage, equipment and ammunition, fatigue and sleep, wellbeing and morale, the day-night cycle, duty rotations, construction with labour, and per-component structural damage. The phase 2 plan already lists most of these as phase 3+ (breaching, infiltration, sabotage, cameras, full skill list, equipment).

Points where it touches or conflicts with what exists:
- **Stances:** the addendum wants Defend, Aggressive, Stealth and Follow orders, per squad *and* per soldier, plus a pursuit limit. The game has Aggressive, Defensive and Hold for the selection.
- **Block size:** "a complete block (the current block concept consists of six buildings)". The canal town's blocks vary in size.
- **Time scale:** 1 in-game hour = 1 real minute with a day-night cycle. Matches are currently 25 minutes (`Match.json`) with no clock.
- **Work assignments:** garrisoned soldiers can only fight, train or heal today; the addendum gives them jobs (repair, build, guard, medical, cooking).
- **Building suitability:** the landmark perks (church, school, tavern) are a first form of this.

## Recommendation
1. **Close phase 2:**
   - FL builds step 5.
   - Update the phase 2 status table (step 15 done).
   - Give late-game money a use. This is a design choice: more upgrades, a recruit cap tied to territory, or research.
   - Do the full-match verification in the exe and write the result down.
2. **Plan phase 3 from GDD v0.3.** A natural first cut, building on what exists:
   - day-night cycle and the time scale
   - fatigue and rest
   - per-soldier stances with a pursuit limit
   - work assignments for garrisoned soldiers
   - the first alarm levels (building and block)

   Infiltration, espionage, equipment profiles and ammunition fit later, once fatigue, light and alarms exist to detect against.
3. **Write down the visual-priority decision** in the plan, so the time split between graphics and gameplay is a deliberate choice.

## Update 2026-12-09
Phase 3 is the stealth opening (`docs/phase-3-plan.md`): the match starts with one character in one room of a walkable start house. The phase 3 cut above (day-night, fatigue, stances, work assignments, alarms) moves after it.
