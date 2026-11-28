# Docs index — read only what your task needs

| I need to… | Read | Owner |
|---|---|---|
| **Understand the whole project fast** (design, numbers, law, story, endings, architecture, how to run) | [00_PROJECT_BRIEF.md](00_PROJECT_BRIEF.md) | Claude |
| Know what's done / what's next / open issues | [05_STATUS.md](05_STATUS.md) | Claude |
| What is left, full checklist, QA test plan, ending playthrough routes | [06_CHECKLIST_DAN_QA.md](06_CHECKLIST_DAN_QA.md) | Claude ↔ Antigravity ↔ User |
| Connect Blender or Unity MCP, fix a dead connection, MCP testing gotchas | [01_SETUP_MCP.md](01_SETUP_MCP.md) | Claude |
| Rebuild, edit or add a 3D asset / texture / material | [02_ASSET_PIPELINE.md](02_ASSET_PIPELINE.md) | Claude |
| Use an asset or world hook from C# (names, pivots, animated parts, scale, scene markers, hook API) | [03_ASSET_CONTRACT.md](03_ASSET_CONTRACT.md) | Claude ↔ Antigravity |
| Build/modify Unity scenes, lighting, water, perf budget, rebuild menus | [04_UNITY_SCENES.md](04_UNITY_SCENES.md) | Claude |
| Style UI (palette, panels, buttons, HUD pills, legality tags, minigame, fonts) — "Maritime Modern Glass" | [07_UI_STYLE_GUIDE.md](07_UI_STYLE_GUIDE.md) | User → Antigravity |
| Share the project / Git LFS / anti-conflict rules | [../COLLABORATION_GUIDE.md](../COLLABORATION_GUIDE.md) | Team |
| Demo run-sheet & lecturer Q&A | [../DOCS_PANDUAN_PRESENTASI_DAN_TANYA_JAWAB.md](../DOCS_PANDUAN_PRESENTASI_DAN_TANYA_JAWAB.md) | User/Antigravity |
| Official numbers, scope tiers, core loop, rubric strategy | [../MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md](../MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md) | User/Antigravity |
| Story, NPCs, 7-day branches, endings, dialogue JSON, demo script | [../DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md](../DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md) | User/Antigravity |
| Item / species / gear numbers (73 objects) | [../DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md](../DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md) | User/Antigravity |
| Indonesian fishery law per object, validator logic | [../DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md](../DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md) | User/Antigravity |
| Gameplay code (truth for numbers/logic) | `My project (1)/Assets/Scripts/Core/GameConfig.cs`, `GameDatabase.cs`, `Narrative/EndingEvaluator.cs`, `Resources/Story/StoryData.json` | Antigravity |
| Original prototype numbers / behaviour | `../dermaga_lestari_revised.html` (logic: lines 541–1720) | reference |
| Design audit that motivated the docs | [../analisis_roadmap_desain_game_dermaga_lestari_3d.md](../analisis_roadmap_desain_game_dermaga_lestari_3d.md) | reference |

Tip: the big design docs are 15–40 KB. Grep for the ID you need (e.g. `fish_kerapu_macan`, `DAY3_`) instead of reading them whole.
When docs and code disagree on a number, the code (`GameConfig.cs`) is what the game does — flag the mismatch in `05_STATUS.md`.
