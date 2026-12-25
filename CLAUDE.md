# Stilargo — Agent Guide

Unity game in C#. Follow SOLID and Clean Code.

## Ground rules

- **Build first, optimize later.** Make it work and clean; optimize only when the Profiler shows a problem.
- Small, focused changes. Ask before adding packages or making architecture decisions.
- **When something is unclear, ask.** If a request, requirement or design choice is ambiguous, ask the user before building on a guess.
- Don't hand-edit Unity-managed files (`Library/`, `*.csproj`, `.meta`) or scene/prefab YAML; list editor steps for the user instead.
- New logic gets EditMode tests; how much to run is in "Test what the change can break". No commits unless asked.
- **Refactor when necessary.** If a change makes code unclear, duplicated or breaks the rules below, clean it up as part of the work (keep behavior the same, tests green). Mention larger refactors to the user before starting them.

## Tunable values in config files

Gameplay parameters that someone may want to tweak (speeds, damage, ranges, timers, costs, spawn counts, etc.) go in data files, not in code, so they can be changed without touching C#.

- Use JSON files under `Assets/StreamingAssets/Config/` (one file per feature, e.g. `Combat.json`). These ship next to the exe and can be edited there without rebuilding.
- Load them through a small loader in `Infrastructure` that maps JSON to plain C# settings classes; inject those settings into `Core`/`Gameplay` code. `Core` never reads files itself.
- Every value has a sensible default and is validated on load; fail fast with a clear message on missing or invalid values.
- Name keys clearly and include units in the name where useful (`moveSpeedMetersPerSecond`, `cooldownSeconds`).
- Values that are tied to authored assets (prefab references, materials) can stay in ScriptableObjects.
- If it's unclear whether a value belongs in config or code, ask the user.

## Collaboration

Multiple people work on this repo.

- Before starting work, `git fetch` and check existing branches (`git branch -a`) so you don't duplicate or clash with someone's work.
- Never work directly on `main`; use a feature branch (`feature/<short-name>`).
- Regularly check for merge conflicts with `main` and with related branches, especially before committing or opening a PR. Report conflicts to the user; don't resolve someone else's changes without asking.
- Never force-push or rewrite shared history.
- Be extra careful with scenes and prefabs: they conflict badly. Tell the user if a scene/prefab is touched on another branch.
- `CollaborationNotes.md` is the shared scratchpad between Ci and FL. Read it before starting work. Add an entry when you change shared files (ProjectSettings, Build Settings, contracts, asmdefs) or need something from the other person.

## Build after each step

The user plays the game as a Windows exe, not in the Unity editor. When a feature step is finished, build a Windows player and tell the user where the exe is.

- Close the Unity editor for this project first; batch mode can't open a project that is already open.
- Use the editor version in `ProjectSettings/ProjectVersion.txt` (installed under `C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe`). If that version isn't installed, tell the user; don't upgrade the project.
- Build from the repo root (output goes to the git-ignored `Builds/` folder):

  ```powershell
  & "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe" -batchmode -quit -projectPath . -buildWindows64Player "Builds/Windows/Stilargo.exe" -logFile "Builds/build.log"
  ```

- The build includes only the scenes enabled in Build Settings. If a step adds a scene, list the editor step to add it there.
- A step is something the user can try in the game, not every edit. Changes that need no build are in the table below.
- A step that needs a build is done only when the build succeeds. On failure, read `Builds/build.log`, fix the errors and rebuild. Report anything you can't fix to the user.

## Test what the change can break

The game keeps growing, so checks follow the change, not the size of the game. Pick the smallest row that covers it,
and take a wider one only when you can name what else might break.

| Change | EditMode tests | Build | Photo tour |
| --- | --- | --- | --- |
| Docs, agents, tour files | none | none | none |
| Config values only | that feature's tests, if they cover the file | none: copy the file next to the exe | only if it changes the look: 1-3 shots |
| Rules, AI, input, sound, scenario logic | that feature's while coding, all once at the end | once at the end | none |
| HUD or menus | same | once at the end | only if a tour can show it: 1-2 shots |
| One model, material or room | only if C# changed | once at the end | 1-3 shots of that thing |
| Light, sky, fog, post-processing or a shared shader or material | only if C# changed | once at the end | one existing overview tour (`BlueHour`; `Nature` for plants) |
| Work that costs frame time: render settings, many more objects, new per-frame work | as for the code | once at the end | `PerformanceTown`, with a baseline |

- **"At the end" is once per step**, not after every edit. Rerun only what failed, or what a later change can have
  broken; don't repeat a green run on unchanged code. All tests and the build must be green before a merge to `main`.
- **Never run every tour.** Name the poses you need, so `photo-tour` runs only those. Run a second tour only when the
  change shows somewhere the first one doesn't look, and say why.
- **New tour files are for places we return to.** For a one-off view, have `photo-tour` write a temporary tour under
  `Builds/`. Extend an existing tour before adding one to `Tools/PhotoTours/`.
- **Test rules and edge cases, not everything:** no tests for trivial getters, exact config values or wiring that the
  compiler or the load-time validation already checks. Keep each test well under a second; generate a whole town or
  house only when the test is about the whole.
- Say in the report which checks you skipped, in one line, so the user knows what to look at in the exe.

## Visual fidelity (photoreal target)

- Pipeline is HDRP (`Assets/_Project/Settings/HdrpPipeline.asset`). Create materials through `HdrpMaterials`; never URP, Built-in or legacy shaders. Custom HDRP shaders in `Art/Shaders` are fine for surfaces (wear, moss, damp, puddles) and finishing effects (haze, bloom, grading) where the standard ones can't give the look. Log new ones in `CollaborationNotes.md`.
- Linear color space, 1 unit = 1 m, PBR-valid albedo (no pure black/white). Real-world light values (lux, lumen, Kelvin, a ~100,000 lux sun, automatic exposure) are the starting point, not the goal: tune sun, sky, fill, exposure and grade by eye from shots.
- Project-wide rendering comes from `Stilargo → Apply Photoreal Rendering Settings` (`Editor/Rendering/PhotorealRenderingSetup.cs`). It writes the pipeline asset and `Settings/PhotorealVolumeProfile.asset` (physically based sky, exposure, fog, SSAO, SSR, contact shadows, ACES). Change settings there, not by hand.
- Scene builders use `PhotorealSceneDefaults` for the camera (TAA), the sun and the global volume.
- Code-generated placeholder materials must be easy to swap for authored PBR assets.
- Don't change Graphics/Quality/Player settings or volume profiles without logging it in `CollaborationNotes.md`.
- Claude can't judge looks from code: after a visual change, take the few shots that show it (see "Test what the change can break" and "Look rounds") and look at them, then ask the user to check it in the exe.

## Look rounds

For look work (light, materials, shaders, finishing effects, composition) one agent does the whole loop itself: change,
take shots, look at them, adjust. That is the main session, or a single agent that gets the whole loop. It may run Unity
and the exe and open the shots.

- Up to ten rounds per job, then show the user the result. Stop earlier when a round brings nothing clearly better.
- Fix the cameras before round one and keep them, so rounds can be compared. Keep each round's shots under `Builds/`.
- No 4K screenshots, in look rounds or any other work: keep and open shots at 1920x1080 at most. The exe captures at the
  player's saved resolution (often 4K) and ignores `-screen-width`, so shrink a run's PNGs in place right after it, with
  the command in step 5 of `.claude/agents/photo-tour.md`. Don't lower the game's own resolution for this: frame times
  are compared at 4K.
- Coarse to fine, as in "Look levels" below: light and value first, then materials, then detail.
- Prefer changes that need no rebuild (`Lighting.json` and other config next to the exe).

The routing table and "One run per job" below hold for all other art work.

## Art work: route stages to agents

The main session orchestrates, talks with the user and makes the calls; each stage runs in a project agent
(`.claude/agents/`) on a model and effort that suits it. Don't do these stages in the main session yourself, except in
look rounds.

| Stage | Agent | Model / effort |
| --- | --- | --- |
| Planning a step, or picking up where a plan left off | `art-planner` | Opus, high |
| One narrow measurement question about a look problem | `art-diagnoser` | Sonnet, low |
| Finding and downloading free assets | `asset-scout` | Sonnet, medium |
| Changing Blender build scripts, running Blender | `blender-builder` | Sonnet, high |
| Building the exe | `unity-build` | Sonnet, low |
| EditMode tests | `unity-tests` | Sonnet, low |
| Photo tour: shots and performance numbers; crops and side-by-side images | `photo-tour` | Sonnet, low |
| Judging one image, or comparing two | `art-reviewer` | Opus, low |

The main session doesn't read plan docs, scripts or screenshots to do a stage's work: it passes the agent the file
paths and section names ("Step 8 Rework and Handover in docs/post-apocalyptic-look-plan.md") and lets the agent read
them. When an agent picks up something that was looked at before, the prompt includes the earlier conclusions and
where their files are, so the agent doesn't redo them. One job per agent run: don't ask the reviewer for performance
numbers. The exception is `art-reviewer`: it is a pure eye. It gets 1 image plus a review instruction, or 2 images
(before/after, game/reference) plus what to compare, and returns a written judgement. It doesn't crop, measure or trace
causes: `photo-tour` makes the small copies and cuts crops and side-by-side images before the call, and
`art-diagnoser` only measures one narrow question with the links the caller names (max 8 calls). The main session
forms the hypothesis and asks the user before any deeper investigation. Never use `general-purpose` (or any agent not in the table) for art stages: it runs on the main model
without the lean rules. Outside look rounds it reads an agent's report, opens a single image only to show the user, and
never runs `Unity.exe`, `blender.exe` or `Stilargo.exe` itself: those runs belong to `unity-build`/`unity-tests`,
`blender-builder` and `photo-tour`.

**Look levels, coarse to fine.** L1 massing, silhouette, colour/value balance and light at game camera distance; L2
materials; L3 detail (props, edges, wear, plants). Work and review in that order: no L2 work while L1 fails, no L3
work while L2 fails. The planner orders steps by level, `art-reviewer` stops at the first failing level and says
"details not judged", and the main session doesn't hand the user or `blender-builder` detail fixes before the level
above holds.

Every task-list item names its agent in brackets, one agent per item, for example:

- Measure wall albedo vs lit wall in the baked texture (art-diagnoser)
- Fix the wall bake (blender-builder)
- Build the exe (unity-build)
- Run the House1Ruin tour (photo-tour)
- Review the shots (art-reviewer)

An item that names no agent is only for talking with the user or deciding; anything else gets routed.

**One run per job, no loops (look rounds excepted).** When the user gives a job, the whole workflow runs once: plan (the user approves) →
scout → build in Blender → build exe → tour (only the poses that show the change) → show the result to the user. No review step and no automatic rework
passes in that run. If the user doesn't like the result, they say so; only then `art-reviewer` judges the shots, and
the main session turns its verdict into suggested improvements. The user approves them before another run starts.
Agents can't ask the user: the main session passes their questions on. Run independent agents in parallel (e.g.
scout while planning the next step).

## Structure

- Own code under `Assets/_Project/Scripts/`, split into `Core` (plain C# game logic), `Gameplay`, `UI`, `Infrastructure`, `Editor`, each with its own `.asmdef`. `Core` depends on nothing of ours.
- Folders by feature; namespaces mirror folders (`Stilargo.Gameplay.Combat`).

## SOLID

- **S:** one reason to change per class. MonoBehaviours are thin; rules live in plain C#.
- **O:** extend with new types or ScriptableObject data, not growing `switch`/`if` chains.
- **L:** subclasses honor the base contract. Prefer composition; keep inheritance shallow.
- **I:** small role interfaces (`IDamageable`, `IInteractable`).
- **D:** depend on interfaces; inject dependencies via constructor or `Initialize(...)` from a bootstrapper. No singletons or `Find...` in gameplay code.

## Clean Code

- Clear names, no `Manager`/`Helper`/`Utils`. `PascalCase` types/members, `camelCase` locals, `_camelCase` private fields, bools as questions (`IsGrounded`).
- Short functions doing one thing, ≤ 3 params, no bool flag params, guard clauses over nesting.
- No magic numbers/strings, no dead or commented-out code. Comments explain *why*.
- Fail fast; never swallow exceptions.

## Unity

- `[SerializeField] private` instead of public fields.
- Cache `GetComponent` in `Awake`; subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- Decouple with C# events, not `SendMessage`. Input via the new Input System behind an interface.
- Unity null checks: `== null`, not `?.`/`??`.
- One type per file, Allman braces, always use braces.
