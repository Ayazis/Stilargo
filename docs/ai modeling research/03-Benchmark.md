# Benchmark plan

Choose ten representative assets: intact-to-ruined house, roof variant, broken window, brick wall, road segment, vehicle, furniture, rubble, vegetation and hero prop. Use the same input references, style constraints and target budgets for each workflow.

Record baseline and candidate: model/version, input/output tokens, vision tokens where reported, tool calls, retries, elapsed seconds, human correction minutes, provider cost, triangle counts per LOD, material count, texture memory, validation failures, Unity performance, reference fidelity and visual quality (blind review, 1–5). Count rejected assets and their full costs. Compute cost per accepted asset = total cost / accepted count; report acceptance rate separately. No speedup claim without comparable quality.

Prioritize experiments: matched-camera QA, reusable tools for repeated operations, structured damage masks, existing asset reuse, automatic import, then generative 3D for irregular props. Use a fixed retry budget and preserve before/after renders. Do not adopt a new MCP merely because it exposes more tools.
