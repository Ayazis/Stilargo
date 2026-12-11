# AI–Blender–Unity workflow research

Date: 2026-12-11. Consolidated from the preceding research response. External links are research leads, not independently reverified in this packaging step. No tools were benchmarked.

## Architecture
Reference images and camera metadata → AI orchestration → procedural generators, generative 3D or asset libraries → Blender processing → visual and technical QA → Unity import and runtime validation. Prefer reusable tested operations over disposable scripts. Use interactive MCP for exploration and headless Blender for bulk production.

## Tools to evaluate
- [MCP for Blender](https://github.com/ahujasid/mcp-for-blender): general control, Python, screenshots, imports.
- [Blender Asset MCP](https://github.com/yi00it/blender-asset-mcp): candidate for game asset QA, checkpoints, LODs and export.
- [DCC MCP Blender](https://github.com/dcc-mcp/dcc-mcp-blender): structured modelling operations; expose only relevant tools to control context costs.
- [Blender Production MCP](https://github.com/DiegoArias32/blender-production-mcp): production, UV and baking workflows to investigate.
- [Blender AI Plugin](https://github.com/proyecto26/blender-ai-plugin): reusable skills.
- [Blender Assets MCP](https://github.com/TimotheFCN/blender-assets-mcp): asset discovery.
- [Meshy](https://www.meshy.ai/), [retexture API](https://docs.meshy.ai/en/api/retexture), [Tripo](https://www.tripo3d.ai/): commercial candidates for irregular props, remeshing and textures.
- [TRELLIS.2](https://github.com/microsoft/TRELLIS.2): local image-to-3D candidate; official 24 GB VRAM requirement is above a standard RTX 4070's capacity. Investigate alternatives/offloading.
- [Hunyuan3D](https://github.com/Tencent-Hunyuan): investigate compute requirements and territorial/commercial licensing.
- [Poly Haven](https://polyhaven.com/), [ambientCG](https://ambientcg.com/), [BlenderKit](https://www.blenderkit.com/): material and asset libraries; verify individual licenses.
- [Unity MCP](https://unity.com/blog/unity-ai-mcp-how-to-get-started), [Coplay](https://github.com/CoplayDev/unity-mcp): interactive scene and editor tooling.

## Efficiency
Implement reusable create_building, create_window, create_roof, damage_wall, collapse_roof, scatter_debris, apply_weathering, generate_lods, validate_asset, render_asset and export_to_unity operations. Use versioned, seeded asset specifications. Separate art direction, modelling, visual review and technical validation into narrowly scoped tasks, not necessarily persistent agents. Deterministic validation should use no LLM. Cache by specification, generator version and dependencies. Limit correction loops to three iterations initially; stop on regression or budget exhaustion.

```powershell
blender.exe --background --python pipeline.py -- asset.json
```

```json
{"type":"residential_house","seed":4821,"dimensions":{"width":8,"depth":10,"height":7},"construction":"brick","roof":{"type":"gable","tileMaterial":"clay"},"abandonment":{"years":100,"roofCollapse":0.45,"wallDamage":0.25,"brokenWindows":0.95,"vegetation":0.8,"mossCoverage":0.6},"quality":"hero","generateLods":true,"generateColliders":true}
```

## Select technique by asset
Procedural: architecture, roofs, windows, doors, roads, pavement, structural damage. Existing assets plus procedural modification: vehicles, vegetation, trees. Image-to-3D: irregular furniture, rubble, small props. Scans or procedural meshes: rocks. Shared PBR: brick, concrete, plaster, wood, roof tiles, rust and moss. Avoid full building regeneration when dimensions, interiors and modularity matter.

## Reference-driven quality
Record camera pose, focal length, projection, resolution and object transforms. Render matching original and revised views; optionally export depth, normals and object masks. Generate front, side, rear, clay, wireframe and textured views of each asset. Use actionable reviewer output with object identifier, severity, issue and correction, e.g. irregular roof fracture edge and exposed rafters instead of a rectangular cut. Preserve building footprint, windows and door locations when required.

## Deterministic validation
Check triangles, degenerates, normals, unexpected boundaries, UV overlap (allow deliberate tiling), texture dimensions, missing materials, scale, LOD and collider budgets. Unity checks include missing shaders, prefab references, draw calls and runtime profiling. Example provisional LOD0/1/2 triangle budgets: small prop 2000/800/200; large prop 10000/4000/1000; background building 15000/5000/1000; explorable building 60000/20000/5000; hero building 120000/40000/10000. Tune by profiling, not as universal limits.

## Abandonment framework
Apply independently configurable but spatially correlated damage modules: structural boolean/fracture patterns, roof tile removal and rafter damage, brick erosion, glass shards, wood decay, Geometry Nodes debris, curve-based ivy, moss masks, water streaks and ground reclamation. Use shared damage fields: roof breach implies water damage below, interior debris and possible vegetation. Distinguish war damage from subsequent century of decay. Use tiled materials, vertex colors, decals, detail maps and shared presets rather than unique 4K textures for every building.

## Unity
Use C# AssetPostprocessor for model and texture import settings; scope to generated assets. Disable unused cameras, lights and animations for static assets. Separate prefab assembly from model import; generate LOD groups, material mappings, collider configuration, static flags and project components from manifest. Expose one high-level import_and_validate_asset operation. Validate import scale and axes with test assets.

## Proposed architecture
.NET orchestration: jobs, providers, cache, validation and MCP server. Blender: Python generators, materials, optimization, renders, exports. Unity: C# editor import, prefab generation and validation. Shared specifications, references, asset library, generated output and AGENTS.md. This is a candidate design, not an instruction to replace existing tools.

## Implementation order
1. Standard rendering and validation.
2. Reusable modelling operations.
3. Material and modular asset library.
4. Unity automated import.
5. Procedural abandonment framework.
6. Benchmark Meshy/Tripo for props.
7. Bounded automatic visual correction.

## Further research leads (not reverified)
- https://www.youtube.com/watch?v=YwoPuZa8N_g
- https://www.youtube.com/watch?v=3hagi51IxeY
- https://tarikyazici.dev/articles/ai-agents-unity-blender-mcp
- https://unityworkflowlibrary.dev/workflows/blender/
- https://github.com/jzubielik/blender-asset-pipeline
- https://github.com/OpenX-Inc/clay

## Benchmark
Use ten representative assets and measure total tokens (including vision/retries), tool calls, elapsed time, human correction time, visual quality, reference fidelity, validation pass rate, reuse, runtime costs and cost per accepted asset. Record failed attempts and compare equivalent quality targets. Published features are not proof of gains in this project.
