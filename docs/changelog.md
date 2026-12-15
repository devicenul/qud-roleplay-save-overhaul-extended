# Changelog

## v2.1.1 — Scoped Saves List Hotkey & Controller Support
- Fixed `nullstr_RoleplaySaveSystemOverhaul_SavesList` (`l` / "Display saves list") reserving `l` across all screens using the `Menus` layer (Options, Inventory, Trade `CmdVendorLook`, Keybinds, Popups, `hjkl` UI navigation, and hotkey spread allocation).
- Moved the command to a dedicated `nullstr_RoleplaySaveSystemOverhaul_SaveManagement` layer enabled only while `SaveManagement` (Continue / Load Game) is active and focused, automatically disabling on `DisableNavContext`, `Hide`, popup suspension, and any `GameManager.SetActiveLayersForNavCategory` transition.
- Added `hjkl` keybind-set support (`;` when `KeybindSet` is `hjkl`, keeping `l` free for `UI:Navigate/right`) and a default gamepad binding (`buttonNorth`, e.g. Y / Triangle).

## v2.1.0 — Rebrand to nullstr & Legacy Checkpoint Compatibility
- Rebranded fork identity to **nullstr**: manifest ID `nullstr_RoleplaySaveSystemOverhaulExtended`, title `Roleplay Save System Overhaul (Extended, forked from zbrek)`, author `nullstr`, namespaces `nullstr_RoleplaySaveSystemOverhaul` (+ `.HarmonyPatches`), log tag `[nullstr_RoleplaySaveSystemOverhaul]`, command ID `nullstr_RoleplaySaveSystemOverhaul_SavesList`, and option IDs `Option_nullstr_RoleplaySaveSystemOverhaul_*`.
- New checkpoints use the `nullstr_RoleplaySaveSystemOverhaul_<Turn>` file prefix and `nullstr_RoleplaySaveSystemOverhaul_meta.json` metadata sidecar.
- Preserved full legacy compatibility: existing `zbrek_RoleplaySaveSystemOverhaul_<Turn>` checkpoints remain listed, loadable, star/rename/deletable, and counted in pruning; `zbrek_RoleplaySaveSystemOverhaul_meta.json` is automatically merged into `nullstr_RoleplaySaveSystemOverhaul_meta.json` on first load (new entries win on conflict) and removed.
- **Note on upgrading:** Option IDs changed (`Option_nullstr_RoleplaySaveSystemOverhaul_*`), so custom mod settings reset to defaults (`Max unstarred checkpoints = 5`, `Checkpoint when using campfires = Yes`). Local deploy now targets `Mods\nullstr_RoleplaySaveSystemOverhaulExtended` and warns if the old `Mods\RoleplaySaveSystemOverhaulExtended` folder is still present.
- New original icon (replaces upstream preview art).

## v2.0.1 — Saves List Hotkey, Button, & In-Game `checkpoints` Wish
- Fixed `XML/Commands.xml` so `zbrek_RoleplaySaveSystemOverhaul_SavesList` (`l` / "Display saves list") uses `Category="Menus"` and `Layer="Menus"`, keeping it active on the Load Game (`SaveManagement`) screen.
- Registered the saves-list command handler directly on `SaveManagement.navigationContext` (resolving the selected save directory from `savesScroller`), fixed deferred `RowInfo` cleanup (`DestroyImmediate`), and fixed the cloned `save list` button click/re-entrancy handling.
- Switched the saves list and action menu popups to `Popup.NewPopupMessageAsync` so they open reliably from the Load Game screen.
- Added the in-game `checkpoints` wish command to inspect, star/unstar, rename, delete, and bulk-prune checkpoints for the active run without quitting to the main menu (`Load save` is hidden when invoked in-game).

## v2.0.0 — Initial Extended Fork Release
- Forked from zbrek's Roleplay Save System Overhaul v1.0.0 with full attribution and save compatibility.
- Added "Max unstarred checkpoints to keep (0 = unlimited)" setting (0–50, default 5) with automatic pruning on save.
- Added ability to Star/Unstar checkpoints to protect them indefinitely outside the retention limit.
- Added custom checkpoint naming in the saves list (and optional name argument on the `checkpoint` wish).
- Added per-save action menu (Load, Star/Unstar, Rename, Delete) and bulk prune option in the saves list.
- Fixed inverted check in `SaveManagementCommandHandlers` so the saves list hotkey (`l`) works when backups exist.
