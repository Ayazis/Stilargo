# Stilargo · First Light

A single-player Three.js mission in the canal district, using the project's house kit, props, character models, animations, sky, textures and configuration. It runs in a desktop browser with WebGL 2 and floating-point colour buffers. Hardware acceleration is recommended.

## Play

- **Online** — https://ayazis.github.io/Stilargo/ (deployed from `main` by `.github/workflows/web-preview-pages.yml`; the first load downloads several hundred MB).

- **From disk** — Open `Builds/Offline/Play.html` in Chrome or Edge. Keep its `assets` folder next to the HTML file. The local version works with networking disabled.
- **Windows launcher** — Open `Builds/Windows/Stilargo-Three.exe` if the launcher is installed. It serves the same game in your default browser.
- **From a web server** — Extract `Builds/Stilargo-Web.zip` into one directory and serve `index.html`. The uncompressed files are also in `Builds/Web/`. Serve JavaScript as `text/javascript` and preserve the original file names and case. All resources are relative to the page. A backend and Node.js are unnecessary on the host.

Paths start at the root of the Three.js worktree. The static site is about 465 MB before transfer compression and includes a 99 MB binary scene. The direct-open version is larger because browser restrictions on local files require a different representation of the data. Keep the included credits with the build and check asset distribution rights before publishing.

## Mission

Start alone and unarmed in the bedroom. Search the chest for a field knife, a bandage and a bottle. Open the study and search the tall cupboard for a rifle. Find the house deed upstairs and clear the mutants on both floors. Your secured home heals friendly units and generates income. Leave through the entrance hall to claim the Grocer, Workshop and South quay before the rival takes them or the clock runs out.

Click either mouse button to move on clear ground. Select a door, container, enemy, staircase or site marker to approach and interact. Selecting a claim button sends the selected soldier to that site. The clock stops when paused or when the tab is hidden.

| Control | Action |
| --- | --- |
| Drag, wheel, WASD, Space | Orbit, zoom, pan, recenter |
| Double-click | Run there |
| Shift, Ctrl | Toggle running, toggle crouching |
| Click an unaware enemy | Silent takedown from behind (needs the knife from the bedroom drawer) |
| C | Cycle walk, run and crouch. Crouching silences footsteps and prevents automatic fire. |
| Peek beside a shut door | Approach and silently look through the door. While peeking, use A/D to look, W/S to tilt, Q/E to swivel and Esc to exit. Click inside the room to open the door and run in. |
| F, R, B | Toggle fire, reload, bandage |
| T then click | Throw a bottle to distract enemies |
| X | Stop movement or cancel an interaction |
| N, M | Recruit at the secured house, buy ammunition when inside |
| 1–4 | Select a squad member |
| Esc | Cancel targeting, pause or resume |

Select **Explore town** in the pause menu for the original camera and lighting presets. Press H in that view to hide the interface. Use **Back to game** to resume. Restarting or refreshing begins a new match.

Noises that reach the selected soldier show as faint arcs on the floor. They bend round corners and come weaker through shut doors and windows, so you can see enemies walking behind walls. Tune them in `SoundWaves.json`.

Visible ground is lit, explored ground falls into shadow and unseen enemies stay hidden. The front door leads directly between the house and the canal district. Gameplay sounds use the Unity recordings, start after the first input and can be muted with **Sound on** in the action bar.

## Build and verify

Use Node.js 24 and PowerShell from `Tools/ThreePreview`. For a sparse checkout include this directory, `Assets/_Project/Art/{Animations/Mixamo,Models,Skies,Textures}` and `Assets/StreamingAssets/{Audio,Config}`.

```powershell
npm ci --ignore-scripts
.\build.ps1
node serve.mjs
```

The optional server listens at http://127.0.0.1:48139/. Stop it with Ctrl+C. To run tests against an existing export use `node --test preview.test.mjs match.test.mjs soundfield.test.mjs`.

The build exports FBX geometry and skeletal clips, copies the static client and texture sheets, runs the test suite, creates the offline version and packages the hosted site. Warnings about unsupported legacy FBX shininess maps are expected. The renderer uses the project's HDRP metallic, occlusion and smoothness masks. Lighting uses the HDR sky, sun shadows, water and pavement reflections, contact shading, bloom and ACES.

## Scope

This is a fixed two-floor house and one playable stretch of canal. The web simulation reads values from the game configuration and uses its own pathfinding, interactions, perception, enemy behaviour and objectives. Combat uses deterministic hits and faster rifle damage and timing for the small encounter. The squad has four slots. Procedural campaigns, the full Unity simulation, persistent saves and multiplayer are outside this build. The town camera can see beyond the playable area.
