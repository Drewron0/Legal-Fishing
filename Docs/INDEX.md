# Docs index - read only what your task needs

| I need to... | Read | Owner |
|---|---|---|
| **Start a new session: current state, backlog, team rules, proven recipes** | [NEXT.md](NEXT.md) | Claude |
| **Understand the whole project fast** (design, numbers, law, story, endings, architecture, how to run) | [00_PROJECT_BRIEF.md](00_PROJECT_BRIEF.md) | Claude |
| Know what's done / what's next / open issues | [05_STATUS.md](05_STATUS.md) | Claude |
| What is left, full checklist, QA test plan, ending playthrough routes | [06_CHECKLIST_DAN_QA.md](06_CHECKLIST_DAN_QA.md) | Claude <-> Antigravity <-> User |
| Connect Blender or Unity MCP, fix a dead connection, MCP testing gotchas | [01_SETUP_MCP.md](01_SETUP_MCP.md) | Claude |
| Rebuild, edit or add a 3D asset / texture / material | [02_ASSET_PIPELINE.md](02_ASSET_PIPELINE.md) | Claude |
| Use an asset or world hook from C# (names, pivots, animated parts, scale, scene markers, hook API) | [03_ASSET_CONTRACT.md](03_ASSET_CONTRACT.md) | Claude <-> Antigravity |
| Build/modify Unity scenes, lighting, water, perf budget, rebuild menus | [04_UNITY_SCENES.md](04_UNITY_SCENES.md) | Claude |
| Style UI (palette, panels, buttons, HUD pills, legality tags, minigame, fonts) - "Maritime Modern Glass" | [07_UI_STYLE_GUIDE.md](07_UI_STYLE_GUIDE.md) | User -> Antigravity |
| Honest review of the game from many points of view (player, angler, fisher, PSDKP, KKP, lecturer) + top 10 actions | [07_REVIEW_MULTI_PERSPEKTIF.md](07_REVIEW_MULTI_PERSPEKTIF.md) | Team |
| Deeper fishing mechanics per gear / fish / condition, scenarios, build checklist | [08_DESAIN_MEKANIK_MEMANCING.md](08_DESAIN_MEKANIK_MEMANCING.md) | Orang 2 (code), Orang 1 (3D) |
| Real Indonesian species and fishing gear (Lm, legal status, which models to build) | [09_KATALOG_SPESIES_DAN_ALAT_NYATA.md](09_KATALOG_SPESIES_DAN_ALAT_NYATA.md) | Orang 3 (verify), Orang 1 (models) |
| UI look and feel (playful, vibrant), tokens, screens | [10_PANDUAN_GAYA_UI.md](10_PANDUAN_GAYA_UI.md) | Orang 2 |
| Full test walkthrough: every route, ending, system, species (expected results) | [11_ALUR_UJI_LENGKAP.md](11_ALUR_UJI_LENGKAP.md) | Semua |
| Playable fishing prototype (open in a browser) | [Prototype/memancing_prototype.html](Prototype/memancing_prototype.html) | Team feedback |
| Process evidence images for the presentation | [Bukti_Proses/README.md](Bukti_Proses/README.md) | Orang 3 (demo) |
| Share the project / Git LFS / anti-conflict rules | [../COLLABORATION_GUIDE.md](../COLLABORATION_GUIDE.md) | Team |
| **Study all Unity code and Blender assets before the lecturer Q&A** (Indonesian, newer than the run-sheet below) | [15_PANDUAN_BELAJAR_TANYA_JAWAB.md](15_PANDUAN_BELAJAR_TANYA_JAWAB.md) | Semua |
| Demo run-sheet & lecturer Q&A | [../DOCS_PANDUAN_PRESENTASI_DAN_TANYA_JAWAB.md](../DOCS_PANDUAN_PRESENTASI_DAN_TANYA_JAWAB.md) | User/Antigravity |
| Official numbers, scope tiers, core loop, rubric strategy | [../MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md](../MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md) | User/Antigravity |
| Story, NPCs, 7-day branches, endings, dialogue JSON, demo script | [../DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md](../DOCS_CERITA_DAN_SKENARIO_DERMAGA_LESTARI.md) | User/Antigravity |
| Item / species / gear numbers (73 objects) | [../DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md](../DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md) | User/Antigravity |
| Indonesian fishery law per object, validator logic | [../DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md](../DOCS_HUKUM_LEGALITAS_PERIKANAN_INDONESIA.md) | User/Antigravity |
| Gameplay code (truth for numbers/logic) | `My project (1)/Assets/Scripts/Core/GameConfig.cs`, `GameDatabase.cs`, `Narrative/EndingEvaluator.cs`, `Resources/Story/StoryData.json` | Antigravity |
| Original prototype numbers / behaviour | `Referensi/dermaga_lestari_revised.html` (logic: lines 541-1720) | reference |
| Design audit that motivated the docs | [Referensi/analisis_roadmap_desain_game_dermaga_lestari_3d.md](Referensi/analisis_roadmap_desain_game_dermaga_lestari_3d.md) | reference |

Tip: the big design docs are 15-40 KB. Grep for the ID you need (e.g. `fish_kerapu_macan`, `DAY3_`) instead of reading them whole.
When docs and code disagree on a number, the code (`GameConfig.cs`) is what the game does - flag the mismatch in `05_STATUS.md`.

Untuk uji build dengan preset status, buka [Alur uji manual](07_ALUR_UJI_MANUAL.md).
