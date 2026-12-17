# Stilargo HUD playground

Open [index.html](index.html) in a browser. The prototype runs locally from the file and uses the supplied safehouse capture.

## Compare the layouts

| Layout | Interaction |
| --- | --- |
| Field | Orders follow the selection in the scene. Click the unit name to tuck them away, or open the Radio to recruit and manage territory. |
| Command | A fixed command deck separates field orders from rules of engagement. The roster shows each soldier or group's condition. |
| District | Select a property from the atlas map or the property list. Claims and fortifications are tracked per property while field orders stay available. |
| Corners | A minimap and unit status sit in the lower left. Orders keep the same slots in the lower right, and the Safehouse marker opens its property controls. |
| Classic | The original corner minimap and operations panels with a central tray for selection and orders. |
| [Frontline](index.html#frontline) | Use the compass map to target orders, check resources and unit condition by the portrait, and issue commands from fixed slots on the right. The score strip shows sample sector scores. |

Switch layouts to compare them with the same art direction and appearance settings. Use the style picker to choose a different art direction for the current layout.

## Try the controls

- Switch between **Solo**, **Squad**, and **Army**. Each scenario keeps its own state while the page is open.
- Search the solo survivor's room, change posture, or target a move or distraction on the scene or minimap. In Army, select a group and use **Inspect squad lead** to issue an individual order.
- Open **Forces** for recruitment and spending, or **Territory** for claiming and fortifying the safehouse. Orders remain available with either panel open.
- Use the art direction picker next to **Customize** to compare Baseline, Cinematic survival, Military tactical, Cartographic, Analogue survival, and Contemporary premium. Switching applies the direction's appearance in the current scenario and keeps its gameplay state and screenshot.
- Open **Customize** to change dock placement, palette, font, selection color, opacity, spacing, or world markers. You can load another screenshot from disk. **Reset direction settings** restores the active direction's values. Press **?** for the keyboard controls.

The prototype models HUD interactions with sample units, resources, and territory. The supplied screenshot stays static as markers move over it. The minimap uses a schematic town layout, and replacement screenshots use the same normalized positions for markers. Use the world marker toggle to inspect an alternate screenshot on its own.
