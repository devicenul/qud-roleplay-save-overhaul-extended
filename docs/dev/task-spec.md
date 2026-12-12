# Task Spec: Fork & Enhance "Roleplay Save System Overhaul" → "Roleplay Save System Overhaul (Extended)"

(Verbatim requirements from the user; coordinator notes marked **[NOTE]**.)

## Paths
- Upstream repo: https://github.com/zbrek0000/zbrek_cavesofqud_mods (author zbrek, Steam `lulpes`)
- Original Workshop item: https://steamcommunity.com/sharedfiles/filedetails/?id=3785776106
- Local installed original (READ-ONLY, never edit): `D:\SteamLibrary\steamapps\workshop\content\333640\3785776106`
  - **[NOTE]** Sandboxed shell cannot read D:\ — use the `read_file` tool, or `run_command` with BypassSandbox for copying.
- Game install: `D:\SteamLibrary\steamapps\common\Caves of Qud` — inspect `CoQ_Data\Managed\Assembly-CSharp.dll` and `CoQ_Data\StreamingAssets\Base\Options.xml`.
- Local test deploy dir: `%USERPROFILE%\AppData\LocalLow\Freehold Games\CavesOfQud\Mods\RoleplaySaveSystemOverhaulExtended`
- Game log: `%USERPROFILE%\AppData\LocalLow\Freehold Games\CavesOfQud\Player.log`

## Repo layout (workspace = `e:\Workspaces\Projects\qud_roleplay_overhaul`, standalone git repo)
- `mod/` contains ONLY shippable files: `manifest.json`, `README.md`, `preview.png`, `XML/`, `wish/`, `save_system/`, `campfire/` (also a `LICENSE`/permission note file is OK if needed for compliance).
- Outside mod/: `docs/`, `scripts/deploy-local.ps1`, `.gitignore`, any `.csproj` for compile verification, notes.
- `.gitignore` must include `workshop.json` (and build outputs bin/ obj/). NEVER copy upstream `workshop.json`.
- `scripts/deploy-local.ps1`: mirror `mod/` into the local Mods dir, preserving any existing `workshop.json` there.

## Attribution
- Credit zbrek (Steam: lulpes), link GitHub repo incl. base commit SHA and Workshop ID 3785776106 in `manifest.json`, `mod/README.md`, and every source file header.
- Carry over upstream LICENSE if any (or upstream README permission note if unlicensed).

## Functional requirements
1. manifest: id `RoleplaySaveSystemOverhaulExtended`, title `Roleplay Save System Overhaul (Extended)`, version `2.0.0`. KEEP checkpoint filename prefix `zbrek_RoleplaySaveSystemOverhaul_<Turn>` for backward compatibility. (**[NOTE]** Keep option IDs / command IDs from original where sensible so existing settings carry over, e.g. `Option_zbrek_RoleplaySaveSystemOverhaul_CampfireCheckpoint`; the manifest `Directories` Options condition must reference the real option ID.)
2. Saves list UI (`SavesUI.cs`, `SavesLegend.cs`):
   - Fix inverted check in `SaveManagementCommandHandlers` (`!Directory.EnumerateFiles(...).Any()` → bind when backups DO exist).
   - Selecting a checkpoint opens an action menu: Load save / Star|Unstar save / Rename save (text prompt; empty clears) / Delete save (confirm; delete `.sav.gz`, `.sav`, `.sav.gz.bak`, `.json` for that turn; remove metadata; refresh list) / Back.
   - Bulk action in the list: `Prune unstarred saves to limit (N)` — confirm, delete excess unstarred, refresh.
3. Options.xml: keep `Checkpoint when using campfires` checkbox; add slider `Max unstarred checkpoints to keep (0 = unlimited)` range 0–50, default 5 (verify slider attribute names against Base Options.xml). In `CopyOnSaveGame.cs` Postfix on `XRLGame.SaveGame`, after writing the checkpoint: if N>0, enumerate checkpoints in the current save dir, exclude starred, sort newest-first, delete files beyond newest N, prune stale metadata. MUST be wrapped so no exception can escape into `XRLGame.SaveGame`.
4. Star: sidecar `zbrek_RoleplaySaveSystemOverhaul_meta.json` per character save folder, keyed by turn: `{ "starred": bool, "name": string }`. Starred excluded from N in both auto and manual prune. Star badge in list (e.g. `{{Y|*}}`; verify glyph rendering — prefer ASCII-safe if unsure). **[NOTE]** Sidecar must NOT match the glob `zbrek_RoleplaySaveSystemOverhaul_*.json` treatment as a save — the list/prune enumeration must skip it explicitly (it does match that glob!).
5. Name: set/edit/clear name via string input popup; show name prominently in list with Location, Turn, Save Time. Bonus: `checkpoint:My Label` wish while bare `checkpoint` still works.

Deletions happen while game runs (Steam Auto-Cloud propagates on exit).

## Verify APIs before coding (do not guess)
`Options.GetOption`, `Popup.PickOptionAsync`, `Popup.AskStringAsync`, `Popup.ShowYesNoAsync`, `XRLGame.GetCacheDirectory()`, available JSON serializer (Newtonsoft?), `SavesAPI.ReadSaveJson`, `SaveGameInfo`, `SaveManagement`, `SaveManagementRow`, `XRLGame.SaveGame` signature, `[WishCommand]` attribute signature.

## Publishing assets (docs/)
- `docs/workshop-description.bbcode` and `docs/changelog.md` — content below; adjust option labels / wish syntax to match implementation.
  **[NOTE]** The user's pasted bbcode has markdown-mangled links like `[url=[https://x](https://x)]` — fix to `[url=https://x]`.

```bbcode
An extended fork of zbrek's [url=https://steamcommunity.com/sharedfiles/filedetails/?id=3785776106]Roleplay Save System Overhaul[/url] that adds checkpoint pruning, starring, custom naming, and an in-game management menu.

If you've ever had a long Roleplay run quietly blow past Caves of Qud's ~1 GB Steam Cloud limit because checkpoints pile up forever, this fixes that.

[h1]What's New[/h1]
[list]
[*][b]Auto-Pruning Limit:[/b] New option under [i]Options → Mods: Roleplay Save System Overhaul[/i] to keep only the last [b]N[/b] unstarred checkpoints (range: 0–50, default: 5; set to 0 for unlimited).
[*][b]Star Checkpoints:[/b] Pin important save points so they stay protected indefinitely and don't count toward your auto-prune limit.
[*][b]Name Checkpoints:[/b] Give any save point a custom label (e.g., "Before Bethesda Susa") from the saves list—or pass a name directly with the [code]checkpoint:My Label[/code] wish.
[*][b]In-Game Save Management:[/b] Selecting a checkpoint in the saves list now opens a menu to [b]Load[/b], [b]Star/Unstar[/b], [b]Rename[/b], or [b]Delete[/b] it, plus a bulk [b]Prune unstarred saves to limit[/b] action. Deletions happen while the game is running so Steam Auto-Cloud clears the old files on exit.
[*][b]Hotkey Fix:[/b] Fixed a bug where the [b]l[/b] ("Display saves list") hotkey on the Load Game screen had an inverted check and wouldn't bind when backups existed.
[*][b]Existing Features Preserved:[/b] Keeps automatic checkpoint snapshots, the [code]checkpoint[/code] wish command, and the [i]Checkpoint when using campfires[/i] toggle.
[/list]

[h1]Upgrading from the Original Mod[/h1]
[list]
[*][b]Disable the original mod[/b] (Workshop ID 3785776106) before enabling this fork so both Harmony patches don't fire on the same save.
[*][b]Fully backward-compatible:[/b] Uses the same checkpoint file prefix, so all your existing backup saves will show up automatically. Stars and custom names are stored in a lightweight sidecar file ([code]zbrek_RoleplaySaveSystemOverhaul_meta.json[/code]) per character folder and sync cleanly with Steam Cloud.
[/list]

[h1]Attribution & Source[/h1]
Forked from [b]Roleplay Save System Overhaul (v1.0.0)[/b] by [b]zbrek[/b] (Steam: [b]lulpes[/b]), who kindly made the source open to copy and modify.
[list]
[*]Original Steam Workshop Mod: [url=https://steamcommunity.com/sharedfiles/filedetails/?id=3785776106]Roleplay Save System Overhaul[/url]
[*]Upstream GitHub Repository: [url=https://github.com/zbrek0000/zbrek_cavesofqud_mods]zbrek_cavesofqud_mods[/url]
[/list]
```

```text
v2.0.0 — Initial Extended Fork Release
- Forked from zbrek's Roleplay Save System Overhaul v1.0.0 with full attribution and save compatibility.
- Added "Max unstarred checkpoints to keep" setting (0–50, default 5) with automatic pruning on save.
- Added ability to Star/Unstar checkpoints to protect them indefinitely outside the retention limit.
- Added custom checkpoint naming in the saves list (and optional name argument on the `checkpoint` wish).
- Added per-save action menu (Load, Star/Unstar, Rename, Delete) and bulk prune option in the saves list.
- Fixed inverted check in SaveManagementCommandHandlers so the saves list hotkey (`l`) works when backups exist.
```

`mod/README.md` must match features + attribution and document: disable original 3785776106 while using this fork; once published, don't enable both local `Mods\` copy and subscribed Workshop copy.

## Final deliverable (coordinator writes)
Summary of files + test & publishing checklist (Player.log check → hidden upload via Modding Toolkit → Steam Workshop Uploader "Create Workshop Id for Mod..." → verify subscription → set Public).
