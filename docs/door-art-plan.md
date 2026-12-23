# Start-house doors and barricades: art plan

Approved by FL on 2026-12-19, with every recommendation below. Branch `feature/doors`. The code side is in `Core/Interiors/Doors`, `Gameplay/Interiors/DoorLeafBuilder.cs` and `DoorView.cs`, and `Doors.json`.

## Findings

- The search furniture's moving parts already exist (`Tools/Art/build_search_furniture.py`, `FurnitureRig`, `SearchFurnitureAssets`, sounds in `StreamingAssets/Audio/Furniture`). Priority 1 of `docs/start-house-search-assets.md` only needs its look check (`Tools/PhotoTours/StartHouseSearchOpen.json`).
- Doorways are 1.5 m wide (`doorWidthCells` 3 × 0.5 m) and 2.3 m high. A single 1.44 m leaf looks like a barn door and sticks far into the room. That is an L1 failure.
- The cutaway didn't cut doors: an outside door in a lowered wall stayed 2.3 m tall. Fixed in code with this step.
- A 1.8 m board doesn't fit in a chest. Planks stay an abstract pack item for now.
- The start house shell is still flat-colour boxes. Doors go to L1 and L2 now, at the furniture's level of detail. L3 waits until the shell is dressed.

## Decisions

1. Each 1.5 m doorway gets a double door: two leaves of about 0.72 m, matching the facade kit's double door.
2. Inside doors are the original four-panel doors, grey with most of the paint gone. The front door is an old plank door, original to the house: ledged and braced (changed by FL on 2026-12-22; it was survivor-made).
3. A broken door hangs from its top hinge, swung fully open and twisted, with 1–2 loose boards on the floor along the wall, clear of the 1.5 m passage.
4. A damaged leaf shows below 50 % door health (`Doors.json` `damagedLookBelowHealthShare`). Barricade boards come off one by one as the barricade wears down.
5. An outside door in a wall the cutaway lowers is scaled down to the stub height with the wall, so the barricade stays visible.
6. Planks stay an abstract pack item. A visible plank pile beside the chest is L3.
7. Only L1 and L2 now. L3 comes after the walls and floors are dressed.
8. CC0 assets only.
9. Only the 1.5 m width (W3) for now. W2 and W4 come with the town interiors.

## Elements

All Blender kit geometry: a new reusable `Tools/Art/kit/doors.py`, driven by `Tools/Art/build_doors.py`, reusing `kit/furniture.py` (`planks`, `chamfer_box`, `strap_hinge`, `add_part`, `add_socket`, `export_model`, `report`) and its material slots (`Frame`, `Wood`, `Timber`, `Iron`).

| Element | Inside door | Outside door |
|---|---|---|
| Leaf | A pair of four-panel leaves, 4 cm thick. Panels are modelled on both faces, since relief is geometry. | A pair of ledged-and-braced plank leaves: planks, 2–3 ledges and a brace. |
| Frame | Jamb and head linings across the 0.2 m wall, door stops, and an architrave on both faces. | The same, heavier. |
| Damaged | A leaf variant with one panel or plank split and pushed in 3–6 cm, and a splintered edge. | The same. |
| Broken | One leaf hangs from its top hinge, swung open and twisted. 1–2 loose boards lie on the floor along the wall. | The same. |
| Barricade | None: only outside doors can be barricaded. | 4 salvaged boards (2 per plank item) across the inside face, of uneven length and angle, overlapping the architrave by 10–15 cm each side. Each board is its own child, in the order they come off. |

## Rig contract

Blender units are metres, Z up, with the same conventions as `build_search_furniture.py`. Directions come from where the empties sit, so import axes don't matter.

- The root is at the doorway centre, at floor level. The doorway runs from −w/2 to +w/2 along the model's local X.
- `Frame` is static.
- `Hinge_A` and `Hinge_B` are empties on the hinge axes at floor level, 3 cm in from the inside face, at the two ends of the doorway. Under each: `Leaf_A` and `Leaf_A_Damaged` (the damaged one hidden), and the same for B. The leaves are modelled closed. The runtime swings each free edge towards `Socket_Inside`.
- `Broken` holds the hanging leaf and the floor boards, hidden by default.
- `Barricade` holds `Board_1` to `Board_4`, on the inside face.
- `Socket_Inside` is an empty 0.5 m inside the doorway centre. The builder turns the prefab so it points into the house, or north/east for an inside door.
- No colliders. Hardware and nails cast no shadows. The NavMesh obstacle stays in code.
- Built for `doorTopMetres` 2.3 and `wallThicknessMetres` 0.2. With other config values the game keeps the grey box.
- Files: `Assets/_Project/Art/Models/Doors/DoorInside_W3.fbx` and `DoorOutside_W3.fbx`.

## Steps, coarse to fine

Each step is one run: Blender, exe, tour, then FL looks.

- **L1, massing and states:** frame and leaves in plain kit slots, clearly darker than the wall (`#B9B2A4`) and the floor. Also the barricade boards, the damaged leaf and the broken door. Check with `Tools/PhotoTours/StartHouseDoors.json` and its showcase run. Do the proportions work next to a soldier? Do open leaves stay clear of furniture? Can open, shut, barricaded, damaged and broken each be named at 26 and 45 m with the HUD hidden?
- **L2, materials:** inside leaves get `distressed_painted_planks`, faded with most of the paint gone. The outside door gets grey `weathered_planks`. Barricade boards get `weathered_brown_planks` or `green_rough_planks`, kept distinct from the leaf. Iron gets `rusty_painted_metal`. Match the texture's plank scale to the modelled planks. Albedo no darker than about 0.03 linear.
- **L3 (later):** hinges, latch, nails, split ends, worn chamfers, drop-bar brackets, scuff decals under the swing, splinters, the plank pile, and furniture clues.

## Budget

Per doorway: at most 2.2k triangles at LOD0 and at most 5 draws, with no new textures. The start house has about 15 doorways, so at most 33k triangles and at most 0.1 ms GPU at the 26 m pose. For the town later, the coarsest automatic mesh LOD should be at most 300 triangles per doorway.

## Asset scout

- **Sounds** (Freesound, CC0, 2–3 dry takes each): door creak open, door close thud, heavy door bash, door splinter break, board pried off, board dropped on a wooden floor. Nailing reuses `Audio/Building/hammer_*`.
- **Reference photos** (for viewing only): a boarded-up doorway from inside, a ledged-and-braced door with strap hinges, an abandoned house's panelled door with peeling paint, a kicked-in splintered door.
