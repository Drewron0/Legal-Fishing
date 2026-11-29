# MCP setup (Blender + Unity)

MCP servers load when a Claude Code session **starts**. After changing config, start a new session.

## Blender (works)
- Blender 5.2.2 LTS, add-on "Interface: Blender MCP" -> *Start MCP Server* (TCP 127.0.0.1:9876).
- Claude config (project `Legal_Fishing`, local scope): `blender` -> `uvx blender-mcp`. Tools: `mcp__blender__*`.
- Each `execute_blender_code` call has a **fresh namespace**: re-import every time:
  ```python
  import sys, importlib; p=r"C:\Users\ASUS\Documents\Coding\Game\Legal_Fishing\Tools\Blender"
  sys.path.insert(0,p) if p not in sys.path else None
  import dl_lib, dl_assets_docs, dl_assets; [importlib.reload(m) for m in (dl_lib, dl_assets_docs, dl_assets)]
  ```
- Online generators/libraries (Poly Haven, Sketchfab, Tripo...) are **off**; everything is procedural.

## Unity (fixed 2026-11-28 - needs a new session to appear)
- Package `com.coplaydev.unity-mcp` (MCP for Unity 3.4.x) in `My project (1)/Packages/manifest.json`.
- **Port 8080 is taken by Apache (XAMPP, PID varies)** -> the Unity HTTP server now runs on **8081**
  (Unity: Window -> MCP for Unity -> HTTP URL). Log line to look for: `Server ready on http://127.0.0.1:8081`.
- Claude config, project `Legal_Fishing` (local): `UnityMCP` -> http `http://127.0.0.1:8081/mcp`.
  The old broken entry `unity` -> `uvx unity-mcp` (wrong package) was removed.
- Check: `claude mcp get UnityMCP` -> `ok Connected`. Probe: POST `initialize` to the URL -> `mcp-for-unity-server`.
- **New laptop / fresh clone:** the Claude config is per machine (`~/.claude.json`) and may still say 8080 -> fix with
  `claude mcp remove UnityMCP -s local` + `claude mcp add --transport http -s local UnityMCP http://127.0.0.1:8081/mcp`, then a new session.
- If it breaks again: is Unity open? Is the server started in the MCP for Unity window? Did XAMPP grab the new port?
  Run `netstat -ano | grep LISTENING | grep 808` to see who owns which port.

## Without Unity MCP (fallback)
- Unity's log is live at `My project (1)/Logs/Editor.log` (compile errors land there).
- Project uses **Input System only** (`activeInputHandler: 1`): use `UnityEngine.InputSystem`, never `Input.GetKey`.
- Editor menus `Dermaga Lestari/...` rebuild materials, prefabs and scenes without MCP (see 04).

## Testing through Unity MCP - gotchas
- The editor is usually unfocused, so play mode renders ~1 frame and stalls. Read `UnityStats` right after entering play mode.
- `EditorApplication.Step()` from `execute_code` logs "PlayerLoop internal function has been called recursively" and can stop
  `Update` - a test artifact, not a scene bug. To test effects, call the component's update via reflection, then capture.
- Screenshots: use `DLCapture.Capture(cam, w, h, name)` / menu `Capture All Scenes` (the Game view may be a tiny portrait).
- Never edit scripts while in play mode: the hot reload resets non-serialized fields and throws NullReferenceExceptions.
- `execute_code` uses CodeDom (C# 6): write `UnityEngine.Object` explicitly (ambiguous `Object`), no `out var`.
