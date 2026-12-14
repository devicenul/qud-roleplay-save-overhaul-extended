# Steam Workshop Upload Checklist

Follow these steps to publish or update **Roleplay Save System Overhaul (Extended, forked from zbrek)** (`nullstr_RoleplaySaveSystemOverhaulExtended`) on Steam Workshop.

> **Published item:** https://steamcommunity.com/sharedfiles/filedetails/?id=3856279079 (Workshop ID `3856279079`, Public). For updates, the gitignored `workshop.json` backup at the repo root is restored into the local `Mods\` copy by `scripts\deploy-local.ps1`, so the uploader updates this item instead of creating a new one. Unsubscribe from the Workshop copy while testing the local copy.

## 1. Local Deploy & Smoke Check
1. Mirror `mod/` to your local Caves of Qud `Mods` directory:
   ```powershell
   .\scripts\deploy-local.ps1
   ```
   > Confirm `mod/` contains only shippable files (no `screenshots/`, `workshop.json`, `bin/`, `obj/`, or dev notes).
2. Remove or disable any legacy `Mods\RoleplaySaveSystemOverhaulExtended` folder and disable original Workshop item `3785776106`.
3. Launch Caves of Qud, enable `Roleplay Save System Overhaul (Extended, forked from zbrek)`, and verify `%USERPROFILE%\AppData\LocalLow\Freehold Games\CavesOfQud\Player.log` shows zero compile or runtime errors.

## 2. Upload via Caves of Qud Steam Workshop Uploader
1. Open the in-game **Modding Toolkit / Steam Workshop Uploader** for `nullstr_RoleplaySaveSystemOverhaulExtended`.
2. **Preview image:** Use `mod\preview.png` (referenced by `PreviewImage` in `mod\manifest.json`), or select `docs\icon\icon-512.png` if the uploader allows choosing a separate high-resolution Workshop preview image.
3. For a first upload, click **Create Workshop Id for Mod...** (this creates `workshop.json` inside your local `Mods\nullstr_RoleplaySaveSystemOverhaulExtended` folder; it is gitignored and preserved by `scripts\deploy-local.ps1`).
4. Set visibility to **Hidden** and upload.

## 3. Add Screenshots & Description on the Steam Workshop Page
1. Open the Workshop item in Steam (as Hidden).
2. Use **Add/edit images & videos** on the Workshop page to upload:
   - [`docs/screenshots/saves-list.jpg`](screenshots/saves-list.jpg) — Saves list showing starred, custom-named, and unstarred checkpoints plus the manual prune entry.
   - [`docs/screenshots/options.png`](screenshots/options.png) — Options menu showing the campfire checkpoint toggle and unstarred retention limit slider.
   - Optionally upload [`docs/icon/icon-512.png`](icon/icon-512.png) if you want the 512×512 icon in the Workshop gallery.
3. Paste the contents of [`docs/workshop-description.bbcode`](workshop-description.bbcode) into the Workshop description and [`docs/changelog.md`](changelog.md) into the Change Notes.

## 4. Test Subscribed Copy & Publish
1. Disable the local `Mods\nullstr_RoleplaySaveSystemOverhaulExtended` copy, subscribe to the hidden Workshop item, and verify it loads and works cleanly in-game (never enable both local and Workshop copies simultaneously).
2. Change Workshop visibility from **Hidden** to **Public**.
