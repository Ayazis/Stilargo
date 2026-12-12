# Current workflow comparison — provisional

## Evidence and scope
The game discussions show existing house models, Unity-context screenshots supplied by the user, and AI inpainting to design a 100-year-abandoned post-war appearance. The user provides multiple angles, exact architectural invariants (footprint, proportions, openings, balcony, chimney and number plaque) and localized damage requirements. This establishes a reference-driven art-direction workflow, not the implementation of the actual Blender/Unity pipeline. The user declined Work handoff; the GitHub connector returned no accessible repositories. No local project files were available. Do not infer missing functionality from missing evidence. The separate AgentAvatar project is not used as evidence for the game pipeline.

| Area | Observed current workflow | Research proposal | Assessment |
|---|---|---|---|
| Reference art | Existing model screenshots, inpainting | Preserve and formalize reference-driven generation | Strong existing practice |
| Multi-view fidelity | User manually specifies matching house angles and features | Camera metadata, matched renders and shared object IDs | Opportunity to automate manual specification and checking |
| Art direction | Detailed localized collapse, weathering and vegetation requirements | Machine-readable structural damage constraints | Convert existing prompts into structured specifications |
| Geometry generation | Implementation unknown | Reusable procedural generators | Audit before introducing |
| Blender MCP | Unknown | Structured, selective tools | Audit existing tool set and call traces |
| Materials | Unknown | Shared PBR presets and masks | Audit library and shader pipeline |
| Visual QA | Reference images and explicit user feedback observed; automated QA unknown | Contact sheets and bounded review loop | Check if current automation already does this |
| Technical QA | Unknown | Mesh, UV, budgets and engine validation | Audit before implementing |
| Unity import | Unknown | AssetPostprocessor, prefab manifests | Inspect existing Editor scripts |
| Generative 3D | Unknown | Meshy/Tripo for irregular props | Benchmark only if appropriate |
| Caching and telemetry | Unknown | Hash-based cache and per-asset metrics | Inspect execution traces |

## Best immediate experiment
Use house 24, or equivalent existing building. Capture two original cameras and preserve window and door transforms, dimensions, balcony, chimney and plaque. Define damage in local coordinates; preserve intact portions. Run current workflow unchanged as baseline. Then test matched-view review and structured damage specifications. Compare quality at equal acceptance criteria, including interior continuity and structural plausibility. Do not replace current pipeline until baseline and alternative have been measured.

## Decisions deferred until repository audit
Whether to replace or extend current MCP; whether reusable generators already exist; whether a .NET orchestrator would duplicate infrastructure; whether existing validation is sufficient; whether commercial generation is justified; what Unity version/render pipeline and target budgets apply.

## Required repository inspection
Read AGENTS.md, CLAUDE.md and agent skills; MCP configurations and tool implementations; Blender Python scripts and Geometry Nodes assets; Unity Editor scripts, import settings and prefabs; material libraries and asset manifests; job logs, token usage and failed-generation traces. Record file paths and evidence for each finding. Compare against research and classify as already implemented, partial, missing, or not applicable. No current implementation gaps should be marked confirmed without evidence.
