# Roleplay Save System Overhaul (Extended, forked from zbrek)

By **nullstr**. An extended fork of zbrek's [Roleplay Save System Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3785776106) for Caves of Qud that adds checkpoint auto-pruning, starring, custom naming, an in-game save management menu, the `checkpoints` wish, and hotkey/UI fixes.

## Features

- **Auto-Pruning Limit:** Automatically keeps only the newest **N** unstarred checkpoints per character (range: `0–50`, default: `5`; `0` = unlimited) to prevent Roleplay saves from exceeding Steam Cloud storage limits.
- **Star Checkpoints:** Pin important checkpoints so they are protected indefinitely and excluded from both automatic and manual pruning.
- **Custom Checkpoint Naming:** Label any checkpoint (e.g., `"Before Bethesda Susa"`) from the saves list, or pass a name directly via the `checkpoint:My Label` wish.
- **In-Game Save Management Menu:** Selecting a checkpoint in the saves list opens an action menu with **Load**, **Star / Unstar**, **Rename**, **Delete**, and **Back** (when opened from the Load Game screen), or **Star / Unstar**, **Rename**, **Delete**, and **Back** (when opened in-game via the `checkpoints` wish), plus a bulk **Prune unstarred saves to limit (N)** action. Deletions happen while the game is running so Steam Auto-Cloud propagates removals on exit.
- **Hotkey & Menu Access Fix:** Fixes an inverted check in `SaveManagementCommandHandlers`, places the **`l`** ("Display saves list") command in the active `Menus` layer bound on `SaveManagement`'s screen navigation context, and uses `Popup.NewPopupMessageAsync` so the **`l`** hotkey and **`save list`** button work reliably on the Load Game screen.
- **Backward-Compatible:** New checkpoints are written with the `nullstr_RoleplaySaveSystemOverhaul_<Turn>` prefix and `nullstr_RoleplaySaveSystemOverhaul_meta.json` sidecar. Legacy `zbrek_RoleplaySaveSystemOverhaul_<Turn>` checkpoints remain listed, loadable, star/rename/deletable, and included in pruning, and any legacy `zbrek_RoleplaySaveSystemOverhaul_meta.json` sidecar is automatically merged into `nullstr_RoleplaySaveSystemOverhaul_meta.json` on first load.

## Usage

### Saves List & Action Menu
- **From the Load Game screen:** Highlight a character with backup checkpoints and press **`l`** (or click the **`save list`** button on the selected row) to open the checkpoint list. (If you use `hjkl` movement bindings or rebound keys, check **Options → Keybindings → Menus → Display saves list**.)
- **While in-game:** Run the **`checkpoints`** wish to open the current run's checkpoint list directly (`Star / Unstar`, `Rename`, `Delete`, and `Prune` are available; `Load save` is omitted while in-game).
- Select any checkpoint to open the action menu:
  - **Load save** — loads that checkpoint (Load Game screen only).
  - **Star / Unstar save** — toggles protection from auto-prune and manual prune.
  - **Rename save** — sets or edits a custom label (submitting an empty string clears the label).
  - **Delete save** — deletes the checkpoint's `.sav.gz`, `.sav`, `.sav.gz.bak`, and `.json` files (after confirmation) and cleans up its metadata.
  - **Back** — returns to the saves list.
- Select **Prune unstarred saves to limit (N)** in the saves list to manually delete excess unstarred checkpoints beyond your configured limit.

### Options
Under **Options → Mods: Roleplay Save System Overhaul**:
- **Checkpoint when using campfires** (checkbox) — automatically creates a checkpoint when using campfires.
- **Max unstarred checkpoints to keep (0 = unlimited)** (slider, `0–50`, default `5`) — controls how many unstarred checkpoints are retained per character.

> **Upgrading from v2.0.x or the original mod:** Version `2.1.0` uses `Option_nullstr_RoleplaySaveSystemOverhaul_*` option IDs, so custom option values reset to defaults (`Max unstarred checkpoints = 5`, `Checkpoint when using campfires = Yes`).

### Wish Commands
- `checkpoint` — creates a checkpoint immediately at the current turn.
- `checkpoint:My Label` — creates a checkpoint immediately and assigns it the custom label `My Label`.
- `checkpoints` — opens the backup checkpoint manager for the current run in-game (Star / Unstar, Rename, Delete, and bulk Prune; Load is hidden).

## Installation & Testing Hygiene

- **Disable the original mod** (Steam Workshop ID `3785776106`) and remove or disable any prior `Mods\RoleplaySaveSystemOverhaulExtended` folder before enabling `nullstr_RoleplaySaveSystemOverhaulExtended` so duplicate Harmony patches do not run on the same save.
- **Never enable both copies at once:** If you subscribe to this mod on Steam Workshop after testing locally, disable or remove the local `Mods\nullstr_RoleplaySaveSystemOverhaulExtended` copy (or vice versa) so Caves of Qud does not load duplicate scripts.

## Attribution & License

- **This Mod on Steam Workshop:** https://steamcommunity.com/sharedfiles/filedetails/?id=3856279079
- **Fork Repository (nullstr):** https://github.com/devicenul/qud-roleplay-save-overhaul-extended
- **Original Author:** zbrek (Steam: `lulpes`)
- **Original Steam Workshop Item:** https://steamcommunity.com/sharedfiles/filedetails/?id=3785776106 (v1.0.0)
- **Upstream GitHub Repository:** https://github.com/zbrek0000/zbrek_cavesofqud_mods (base commit SHA: `7161516377761e11151cc0f0e4f45a920506fb14`)
- **License / Permission:** No separate `LICENSE` file exists upstream; the upstream repository root `README.md` grants permission:
  > *"Feel free to modify, learn from and use my mods in any way you like."*
  The Workshop `README.md` also notes: *"Feel free to copy it, modify it or just learn from it!"*
  See [`LICENSE`](LICENSE) for details.
