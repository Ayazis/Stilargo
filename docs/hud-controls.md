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
| Upper right | **Equipment**, weapon slots, **Reload**, **Punch** or **Stab**, **Bandage**, **Throw bottle** | One living player soldier is selected. The pack holds three bottles, bandages or planks in any combination; the title counts planks. Hovering over the other HUD controls still blocks world orders. |
| Upper right | **Give to** a named soldier, **Buy rounds** | A reachable teammate within 2.5 m can take a pistol, bandage or spare rounds. At the entrance of a claimed house, $12 buys eight rounds when there is room for the full bundle. |
| Upper right | **Search this building**, **Claim this building** | The focused town building offers whichever actions currently apply under the garrison, search and claim rules. If claiming is unavailable, the panel can display the reason or a hint. |
| Upper right | **Repair**, **Barricade**, **Reinforced window**, **Turret**, and the **Training** cycle button | An owned house is in focus. Repair and fortification offers show when applicable and can be disabled by affordability, condition, connection or available slots. Training cycles through off and the available skills at a living owned house. |
| Lower right | **Raw recruit**, **Trained soldier**, and specialists in **Assault**, **Marksmanship**, **Medical**, **Recon** and **Engineering** | The recruit panel stays on screen. Offers can be disabled while training, short of cash or at capacity. |
| Over visible furniture in the selected soldier's room | **Drawer**, **Cupboard**, **Pack**, **Open**, **Force lock** | Select one idle soldier. Hover a marker to preview the maximum noise range. Click a distant piece to walk to it. Click within reach to open it. For a locked cupboard, try a drawer for the room key or force it immediately. |
| Over doors near the selected soldier (start house) | **Open door** / **Close door**, **Barricade** / **Tear down barricade** | Select one soldier within 8 m of a visible door on the floor in view. Click a distant door to walk to it, then click again to open or close it. A door won't shut on someone in the doorway. Soldiers sent anywhere open a shut door in their way themselves and leave it open behind them; a barricaded door still stops them. Outside doors also show the barricade button: from inside, with a shut door and two planks in the pack, the soldier works for 8 s, and any move order cancels. Tearing down takes 4 s and returns the planks that are still whole. |
| Bottom centre inside the start house | Last find, room progress, **Go to next room**, **Go to stairs**, **Take stairs up/down** | The routes appear for a single idle soldier. You can leave a partly searched room and come back later. |
| Over the map | Unit health bars, selection and order markers, ownership markers, sight and sound rings, and optional FPS | These are readouts. They appear according to unit visibility, selection, orders, recent sounds, or performance settings. |
| Centre | Match result | After the match is decided. The result has no buttons. |

## Playing the opening

1. Select the drawer in the first room, then open it within reach. The key unlocks the cupboard. The knife stays in the melee slot and the bottle goes in the pack. Alternatively, force the cupboard to go straight for the rifle.
2. With the knife equipped, crouch and get behind a calm mutant. **Silent takedown** downs the mutant. **Knock out** is temporary. An ordinary strike can draw nearby mutants within 4 m. Standing still with fists, knife or a dry gun defends automatically in reach. Moving and sneaking suppress that automatic strike.
3. Use **Throw bottle** and right-click visible ground. A valid throw spends one bottle and draws attention up to 24 m away. **Distract** still throws a free pebble with a 14 m noise range. The two throws share recovery time.
4. The rifle holds eight rounds and the pistol holds three. Both draw from the same 24-round reserve. Every shot costs a round, including a miss. Select **Reload** to refill over 2.4 seconds. Switching weapons cancels without spending reserves. Crouch or go prone to hold fire once the reload completes.
5. Search the rest of the house for a pistol, medical supplies, bottles and ammunition. Overflow stays in the container. Return with space or send another survivor. A bandage restores up to 60 health to its user. Downed soldiers still require rescue.
6. The front door starts shut. Mutants can't open doors and a shut door blocks sight and muffles noise, but a mutant that hunts you to a shut door bashes it, loudly, and breaks it in about 3 s. Some chests hold planks instead of bottles; the house always holds at least two. With two planks, barricade the front door from inside: it then holds for about 25 s of bashing and can't be opened until you tear the barricade down. All values are in `Doors.json`.

## What can appear together

- At the opening, the top bar, soldier details, stance and stealth controls, legend, recruits and the floating room controls can all appear together. The room controls can also coexist with a carry action and level-up notices if their conditions are met.
- A group selection keeps stance and stealth controls on screen. Soldier details, room actions and carrying require a single soldier. The single-soldier stealth actions are disabled with a group.
- Focusing a town building can show its report, the applicable search or claim actions, and the recruit panel at the same time. An owned house can show its report, fortification, repair and training together. A garrison can give the building panel a focus while soldiers are selected.
- Opened containers stay searched for everyone in the squad. A room counts toward floor and house totals once every container is open. An unfurnished room has a pack. Town buildings retain the building-wide search order.
- The result and pause menu are overlays. Match HUD and map readouts can remain visible underneath. Only one pause page shows at a time, and the pause backdrop intercepts clicks. Graphics uses a clear backdrop so you can see changes to the game.

## Esc menu

| Page | Controls |
|---|---|
| Paused | **Resume**, **Settings**, **Graphics** when available, **Quit game** |
| Settings | **Money** field and **Set money**, fog of war toggle, AI vs AI toggle when available, rival and player AI style and difficulty when available, camera preset selector with the current bindings, **Back** |
| Graphics | **Preset**, **Upscaler**, **Render scale**, **Shadow quality**, **Bounce light (SSGI)**, **Volumetric fog**, **Contact shadows**, **Ambient occlusion**, **Screen-space reflections**, resolution slider and **Apply resolution**, **Window** mode, **Frame rate**, **Back** |
