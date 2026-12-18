# Searching the start house

## First playable encounter

A survivor sees a locked cupboard and a low chest. A patrol is nearby. The player can force the lock immediately, try the drawers for a key, or slip past both. The first room still holds a rifle and cash. Opening a drawer carries 2 m, opening a cupboard with a key carries 5 m, and breaking a lock carries 12 m. These are starting values in `Assets/StreamingAssets/Config/StartHouse.json`.

Today the furniture uses placeholder geometry. A marker identifies what can be opened and a second click within reach commits to the noise. The room keeps its own key and opened state. A pack marker stands in for loot when no piece fits. Noise feeds mutant hearing. The dedicated sounds, moving parts, hand animations and environmental clues below are art work to deliver.

## Build in this order

| Priority | Deliverable | What the player should see or hear | Production notes |
|---|---|---|---|
| 1 | One low chest and one tall cupboard | A pull handle on the chest, a visible padlock on the cupboard and an unmistakable open state from above | Separate drawer, hinged doors, latch and broken lock. Give the drawer a short travel limit. Pivot each door at its hinge. Model the dark interior and back of each moving part. |
| 1 | One canvas pack, brass key, folded cash, rifle placement | A pack can sit on bare boards. A found key matches the lock. A rifle has a believable place inside the cupboard. | Reuse `Assets/_Project/Art/Models/Rifle/Rifle.fbx`. Make a small tray for cash and key. Hide loot before discovery and remove it after collection. |
| 1 | Drawer slide, key turn, cupboard creak and forced latch | The player can distinguish all four by ear with the camera pulled back. | Record or source two dry variations per action. Sync the loudest transient to opening. Use the existing focus listener. Keep audio mix distance separate from gameplay hearing distance. |
| 2 | Survivor interactions | A low reach, standing reach, quick unlock and shoulder strike. The survivor can break away. | Check armed and unarmed poses on the existing humanoid rig. Keep feet planted. Mark hand contact and release frames. Use the same approach side as navigation. |
| 2 | Readable clues and small HUD icons | Scuffed floor by a frequently used drawer, a matching painted key tag, a bent hasp. A lock, ear and open container stay legible in silhouette. | Test without relying on colour. Use clues to narrow the search without revealing contents through fog. |
| 3 | Room variants | Bedroom dresser, kitchen unit, tool locker, medicine cupboard and a worn travel bag | Reuse the two interaction heights and shared moving parts. Introduce new loot only once the player has a use for it. |
| 3 | Interior dressing | Warped boards, damp plaster, debris along wall edges, torn fabric and rust | Follow [the ruined-house reference](post-apocalyptic-look-plan.md). Recently handled items can show fresh wear. Leave the walking space clear. |

## Fit and integration

- The generator uses 0.5 m cells. Furniture footprints currently span 1–2 m per axis. The low height is 0.9 m and the tall height is 2 m. Use size variants and filler pieces where needed. Keep handles, hinges and the rifle at real scale.
- Author at 1 unit per metre with a floor-centred root and a clear front. Mark the handle, standing point and loot position in the source model. In a corner, orient the front toward the reachable side chosen by the layout. Reserve the existing 1.5 m passages and stair landings.
- Keep a simple static movement footprint. Test open doors against the survivor and adjacent props. Moving parts must hide with their floor and stay clear of click targets. Tall pieces block sight. Low pieces allow sight over them.
- Use the existing Blender kit and HDRP material pipeline. Share weathered wood, iron and cloth textures. Keep a source and licence record for anything acquired. Review the first pair before producing variants.

## Acceptance checks

1. In a fresh Windows match, identify the safer route before opening anything. Try both routes in separate matches. Check whether a nearby patrol hears the forced entry, and whether the quieter route gives you time to leave.
2. Walk away before opening, switch soldiers, return, and revisit the room from upstairs. Check for duplicate rewards, stale markers and visible contents on hidden floors.
3. Check close, ordinary RTS and rotated cutaway views. A previously opened piece should read from above with the HUD hidden once moving parts ship.
4. Run EditMode tests and the editor's **Stilargo → Check Start House NavMesh** across ten seeds. Compare frame times with the same camera and graphics settings before expanding the kit.
