# Graphics menu, DLSS and plant LODs

Goal: players and devs tune the look against the frame rate in game, DLSS (or FSR 2) is on by default, and the
plants on houses stop costing triangles once a house is past its full-detail level. Asked by FL on 2026-12-09, after
the 4K frame time rose from 6–10 ms (2026-12-04) to ~33 ms.

## Decisions (FL, 2026-12-09)

- Choices are saved **per user** in `GraphicsChoices.json` under the player's AppData folder
  (`Application.persistentDataPath`). `Config/Graphics.json` holds the shipped presets and the default preset; it is
  never written by the game.
- The menu offers: upscaler and render scale, quality presets, effect toggles, shadow quality and display settings.
- Plants on houses show only at the full-detail LOD (they drop out at the first LOD step).

## Steps

1. **DLSS by default.** Add the built-in `com.unity.modules.nvidia` module (DLSS for HDRP). `PhotorealRenderingSetup`
   enables DLSS in the pipeline asset and turns off DLSS's own "optimal settings" so our render scale drives it. On
   GPUs without DLSS the game falls back to FSR 2. Default preset `High`: DLSS at 67 % (DLSS "Quality").
2. **Plant LODs.** `MeshLodImportRule` gives the plant slots (`PlantPink`, `PlantRed`, `Flower*`, `Leaf`) an empty range
   at every level below full detail, so the flower boxes and the balcony planter vanish at the first LOD step.
3. **Graphics model (Core).** `GraphicsQuality` (upscaling, effects, shadow quality), `DisplayChoice` (resolution,
   window mode, frame-rate limit), `GraphicsPresets` (from `Graphics.json`), and `GraphicsOptions`, the live choices:
   cycles each setting, marks the preset `Custom` once something is changed, saves through `IGraphicsChoicesStore`
   and raises `Changed`. `GraphicsMenu` (Core/Hud) turns it into labelled sections for the view.
4. **Applying it (Gameplay).** `GraphicsQualityView` sets the camera's upscaler and render scale, the sun's shadow
   resolution level and a priority-1100 volume that only switches effects *off* (when on, the lighting preset and
   profile still decide). `DisplayApplier` sets resolution, window mode, vsync and the frame cap.
5. **Menu (UI).** A `Graphics` page in the Esc menu, next to `Settings`, one cycling button per setting.
6. **Tests and build.** EditMode tests for the Core model, the menu and the config; Windows build; FL checks the menu
   and the frame rate in the exe.

## Out of scope here

The profiling pass (which effect costs what) and the baked-house roll-out; the menu makes both easier to measure.
