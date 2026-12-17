# Stilargo HUD controls

## During a match

| Location | Controls and readouts | When they appear |
|---|---|---|
| Top bar | Cash, territory, and any active hill objective, countdown or plan text | Cash is always shown. Other entries depend on match and hill state. This bar has no buttons. |
| Upper left | Soldier name, condition and skills | Exactly one soldier is selected. |
| Upper left | Level-up notices | A friendly soldier has recently levelled up. Selection is optional. |
| Upper left | **Carry wounded** or **Put down** | One soldier is selected and can reach a downed teammate, or is already carrying one. |
| Upper left | **Aggressive** (Z), **Defensive** (X), **Hold** (C) | The stance row stays on screen. Its buttons require at least one selected soldier. |
| Upper left | **Stand**, **Crouch**, **Prone**, **Distract** or **Cancel**, and **Knock out** | The Stealth panel appears with a soldier selection. Posture applies to the selection. Distract requires one soldier and a ready cooldown. Knock out requires an eligible visible mutant within reach of the selected soldier. The panel also reads out footsteps and visible mutant alert state. |
| Lower left | Legend for friendly and rival building markers, last-known enemy locations and sound | Always shown. The legend has no buttons. |
| Upper right | Building ownership, capture status, room progress and territory information | A town building is selected or focused through garrisoned units. |
| Upper right | **Search this building**, **Claim this building** | The focused town building offers whichever actions currently apply under the garrison, search and claim rules. If claiming is unavailable, the panel can display the reason or a hint. |
| Upper right | **Repair**, **Barricade**, **Reinforced window**, **Turret**, and the **Training** cycle button | An owned house is in focus. Repair and fortification offers show when applicable and can be disabled by affordability, condition, connection or available slots. Training cycles through off and the available skills at a living owned house. |
| Lower right | **Raw recruit**, **Trained soldier**, and specialists in **Assault**, **Marksmanship**, **Medical**, **Recon** and **Engineering** | The recruit panel stays on screen. Offers can be disabled while training, short of cash or at capacity. |
| Inside the selected soldier's start-house room | **Search room** or **Resume search**, **Go to next room**, **Go to stairs**, and **Take stairs up/down** | Exactly one soldier is selected in a start-house room, on the floor currently shown, and its room marker is on screen. Search requires an idle soldier and an unfinished room. Route buttons show only available destinations while the soldier is idle and the room is not being searched. The marker also shows progress or loot. |
| Over the map | Unit health bars, selection and order markers, ownership markers, sight and sound rings, and optional FPS | These are readouts. They appear according to unit visibility, selection, orders, recent sounds, or performance settings. |
| Centre | Match result | After the match is decided. The result has no buttons. |

## What can appear together

- At the opening, the top bar, soldier details, stance and stealth controls, legend, recruits and the floating room controls can all appear together. The room controls can also coexist with a carry action and level-up notices if their conditions are met.
- A group selection keeps stance and stealth controls on screen. Soldier details, room actions and carrying require a single soldier. The single-soldier stealth actions are disabled with a group.
- Focusing a town building can show its report, the applicable search or claim actions, and the recruit panel at the same time. An owned house can show its report, fortification, repair and training together. A garrison can give the building panel a focus while soldiers are selected.
- During a room search, the floating marker shows progress in place of its search and navigation buttons. After the search it shows the reward and available routes. Upstairs and downstairs routes can coexist when both are available.
- The result and pause menu are overlays. Match HUD and map readouts can remain visible underneath. Only one pause page shows at a time, and the pause backdrop intercepts clicks. Graphics uses a clear backdrop so you can see changes to the game.

## Esc menu

| Page | Controls |
|---|---|
| Paused | **Resume**, **Settings**, **Graphics** when available, **Quit game** |
| Settings | **Money** field and **Set money**, fog of war toggle, AI vs AI toggle when available, rival and player AI style and difficulty when available, camera preset selector with the current bindings, **Back** |
| Graphics | **Preset**, **Upscaler**, **Render scale**, **Shadow quality**, **Bounce light (SSGI)**, **Volumetric fog**, **Contact shadows**, **Ambient occlusion**, **Screen-space reflections**, resolution slider and **Apply resolution**, **Window** mode, **Frame rate**, **Back** |
