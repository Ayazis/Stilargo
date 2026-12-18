# Soldier actions

The player can keep issuing movement orders during gestures. Reload is the one action here with a gameplay clock. Searches, strikes, first aid and distractions still resolve when accepted. Changing that timing would affect stealth, damage and inventory, so handle it as a gameplay change.

## Playtest route

1. Crouch and approach the first drawer. The soldier should keep low on the way. Only opening it should trigger the reach. Watch the hands from both sides of the chest.
2. Open the cupboard with the key. On a fresh run, force it first. Compare the single reach with the shove. The gun should stay out of the way until the gesture ends.
3. Switch between the knife, pistol and rifle after finding them. Check for a single weapon at the right wrist, including on an empty gun's automatic melee strike. Try a knockout, then a knife takedown behind a calm mutant.
4. Fire, reload while moving, then switch weapons halfway through. The weapon should change immediately and reserve rounds should remain untouched. Repeat with the other firearm and let the reload finish.
5. Throw a pebble and a bottle in opposite directions while stationary. Check the turn and overhand swing. Cancel a throw on blocked ground and check that no gesture starts. Use first aid on an injured soldier and check that only that soldier treats their arm.

## Next assets in order

| Priority | Needed | Integration |
| --- | --- | --- |
| 1 | Human prone idle, crawl forward, crouch to prone and back | Humanoid clips with feet and elbows at floor height. Keep forward travel in root motion so navigation owns displacement. Prone currently shares crouched poses. |
| 2 | Short knife thrust, forearm wrap, low rummage and overhead throw | Include contact or release frames. The current sword, repair and pickup clips and procedural throw can then be replaced individually. |
| 3 | Authored pistol and knife, removable magazine, bottle and bandage roll | Model at one metre per Unity unit. Put handheld pivots in the palm with +Z forward and +Y up. Mark the bore at the muzzle. The temporary pistol bore is 0.156 m forward and 0.052 m up. Use the existing HDRP material workflow. |
| 4 | Drawer grip, door handle and pack pickup anchors | Add transforms on moving parts so hands can align across furniture widths. The soldier currently faces the centre of the container. |

Regenerate with **Stilargo → Rebuild Soldier Animations** after changing the import list. The EditMode tests under `Assets/_Project/Tests/EditMode/Animation` sample all three player rigs. Check contact, clipping and timing in the Windows player.
