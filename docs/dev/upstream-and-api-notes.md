# Upstream Research & Qud API Verification Notes

## 1. Upstream Repository & Installed Workshop Copy

### Upstream Clone Status
- Target repository: `https://github.com/zbrek0000/zbrek_cavesofqud_mods`
- **Status:** `git clone` timed out after 60s waiting for user approval on the unsandboxed network command, so the GitHub `HEAD` commit SHA, latest commit touching the mod subfolder, GitHub root `LICENSE`, and a repo-vs-Workshop diff could **not** be retrieved automatically.
- **Fallback used:** Scaffolded directly from the locally installed Steam Workshop copy at `D:\SteamLibrary\steamapps\workshop\content\333640\3785776106` (read-only).

### Installed Workshop Copy (`3785776106`)
- **Author:** `zbrek` (Steam: `lulpes`)
- **Manifest (`manifest.json`):**
  - `id`: `zbrek_RoleplaySaveSystemOverhaul`
  - `title`: `Roleplay Save System Overhaul`
  - `version`: `1.0.0`
  - `author`: `zbrek`
  - `tags`: `Script,Harmony`
  - `PreviewImage`: `preview.png`
  - `Directories`: `XML`, `wish`, `save_system`, `campfire` (with `"Options": "Option_zbrek_RoleplaySaveSystemOverhaul_CampfireCheckpoint==Yes"`)
- **Files present in Workshop copy:**
  - `manifest.json`, `README.md`, `preview.png`, `preview.aseprite` (excluded), `workshop.json` (excluded)
  - `XML/Commands.xml`, `XML/Options.xml`
  - `wish/CheckpointWish.cs`
  - `save_system/CopyOnSaveGame.cs`, `save_system/LoadAsyncPrefix.cs`, `save_system/SavesLegend.cs`, `save_system/SavesUI.cs`
  - `campfire/CampfireCheckpoint.cs`
- **License / Permission Note (from Workshop `README.md`):**
  > `This is a simple mod for the roguelike game Caves of Qud. You also can download it through Steam Workshop. Feel free to copy it, modify it or just learn from it!`
- **Observed bug in upstream `save_system/SavesUI.cs` (line 143):**
  - `SaveManagementCommandHandlers.Postfix` checks `!Directory.EnumerateFiles(dir, "zbrek_RoleplaySaveSystemOverhaul_*.json").Any()` (inverted check — binds the `l` hotkey only when NO backups exist).

---

## 2. Workspace Scaffold Status

- Initialized git repository in `e:\Workspaces\Projects\qud_roleplay_overhaul` (`git init`, no remote, no commit/push).
- Created `.gitignore` containing: `workshop.json`, `bin/`, `obj/`, `*.user`.
- Created `mod/` and copied `manifest.json`, `README.md`, `preview.png`, `XML/`, `wish/`, `save_system/`, `campfire/` from the Workshop copy (excluding `workshop.json` and `preview.aseprite`).
- Created `LICENSE` (repo root) and `mod/LICENSE` with the upstream permission note from `README.md`.

---

## 3. Verified Caves of Qud API Signatures

Inspected directly from `D:\SteamLibrary\steamapps\common\Caves of Qud\CoQ_Data\Managed\Assembly-CSharp.dll` (and companion DLLs in `CoQ_Data\Managed\`).

### `XRL.UI.Options` & `XRL.UI.GameOption`
> **Important:** There is **no** `GetOptionInt` method on `XRL.UI.Options`. Read Slider values via `Options.GetOption(id, "5")` and parse with `int.TryParse`.

```csharp
namespace XRL.UI
{
    public class Options
    {
        public static void SetOption(string ID, bool Value);
        public static void SetOption(string ID, string Value);
        public static bool HasOption(string ID);
        public static bool HasOptionValue(string ID);
        public static string GetOption(string ID, string Default = "");
        public static bool GetOptionBool(string ID);
    }

    public class GameOption
    {
        public string ID;
        public string DisplayText;
        public string ConsoleDisplayText;
        public string SwitchDisplayText;
        public string Category;
        public string Type;
        public string Default;
        public string SearchKeywords;
        public RequiresSpec Requires;
        public string[] DisplayValues;
        public string[] Values;
        public int Min;
        public int Max;
        public int Increment;
        public bool Restart;
    }
}
```

### `XRL.UI.Popup` & `XRL.UI.DialogResult`
```csharp
namespace XRL.UI
{
    public enum DialogResult
    {
        Yes = 0,
        No = 1,
        OK = 2,
        Cancel = 3
    }

    public class Popup
    {
        public static string DEFAULT_SOUND;
        public static string PROMPT_SOUND;
        public static string WARN_SOUND;

        public static Task ShowAsync(
            string Message,
            bool CopyScrap = true,
            bool Capitalize = true,
            bool DimBackground = true,
            bool LogMessage = true,
            bool PushView = false);

        public static void Show(
            string Message,
            string Title = null,
            string Sound = "Sounds/UI/ui_notification",
            bool CopyScrap = true,
            bool Capitalize = true,
            bool DimBackground = true,
            bool LogMessage = true,
            Genkit.Location2D PopupLocation = null);

        public static Task<string> AskStringAsync(
            string Message,
            string Default = "",
            int MaxLength = 80,
            int MinLength = 0,
            string RestrictChars = null,
            bool ReturnNullForEscape = false,
            bool EscapeNonMarkupFormatting = true,
            Nullable<bool> AllowColorize = null,
            bool pushView = false,
            string WantsSpecificPrompt = null);

        public static string AskString(
            string Message,
            string Default = "",
            string Sound = "Sounds/UI/ui_notification",
            string RestrictChars = null,
            string WantsSpecificPrompt = null,
            int MaxLength = 80,
            int MinLength = 0,
            bool ReturnNullForEscape = false,
            bool EscapeNonMarkupFormatting = true,
            Nullable<bool> AllowColorize = null);

        public static Task<int> PickOptionAsync(
            string Title = "",
            string Intro = null,
            string SpacingText = "",
            IReadOnlyList<string> Options = null,
            IReadOnlyList<char> Hotkeys = null,
            IReadOnlyList<ConsoleLib.Console.IRenderable> Icons = null,
            XRL.World.GameObject Context = null,
            ConsoleLib.Console.IRenderable IntroIcon = null,
            int Spacing = 0,
            int MaxWidth = 60,
            int DefaultSelected = 0,
            int IconPosition = -1,
            bool RespectOptionNewlines = false,
            bool AllowEscape = false,
            bool CenterIntro = false,
            bool CenterIntroIcon = true);

        public static int PickOption(
            string Title = "",
            string Intro = null,
            string SpacingText = "",
            string Sound = "Sounds/UI/ui_notification",
            IReadOnlyList<string> Options = null,
            IReadOnlyList<char> Hotkeys = null,
            IReadOnlyList<ConsoleLib.Console.IRenderable> Icons = null,
            IReadOnlyList<Qud.UI.QudMenuItem> Buttons = null,
            XRL.World.GameObject Context = null,
            ConsoleLib.Console.IRenderable IntroIcon = null,
            Action<int> OnResult = null,
            int Spacing = 0,
            int MaxWidth = 60,
            int DefaultSelected = 0,
            int IconPosition = -1,
            bool AllowEscape = false,
            bool RespectOptionNewlines = false,
            bool CenterIntro = false,
            bool CenterIntroIcon = true,
            bool ForceNewPopup = false,
            Genkit.Location2D PopupLocation = null,
            string PopupID = null);

        public static Task<DialogResult> ShowYesNoAsync(string Message);

        public static DialogResult ShowYesNo(
            string Message,
            string Sound = "Sounds/UI/ui_notification",
            bool AllowEscape = true,
            DialogResult defaultResult = DialogResult.Yes,
            Action<DialogResult> callback = null);

        public static Task<DialogResult> ShowYesNoCancelAsync(string Message);
        public static DialogResult ShowYesNoCancel(
            string Message,
            string Sound = "Sounds/UI/ui_notification",
            bool AllowEscape = true,
            DialogResult defaultResult = DialogResult.Cancel);
    }
}
```
> Note on `PickOptionAsync`: it returns `Task<int>` (`-1` when escaped with `AllowEscape = true`) and has no `OnResult` or `Sound` parameter, whereas sync `PickOption` has `OnResult` and `Sound`.

### `XRL.XRLGame`, `XRL.The`, & `XRL.CheckpointingSystem`
```csharp
namespace XRL
{
    public class The
    {
        public static XRL.Core.XRLCore Core { get; }
        public static XRLGame Game { get; }
        public static long CurrentTurn { get; }
        public static XRL.World.GameObject Player { get; }
        public static SynchronizationContext UiContext { get; }
        public static SynchronizationContext GameContext { get; }
    }

    public class XRLGame
    {
        public long Turns;
        public string _CacheDirectory;

        public string GetCacheDirectory(string FileName = null);
        public Task SaveGame(
            string GameName,
            string Message = "Saving game",
            bool CopyCache = false,
            bool CopyPrimary = false);
        public static Task<XRLGame> LoadGame(
            string Path,
            bool Session = false,
            bool ShowPopup = false,
            Dictionary<string, object> GameState = null);
        public SaveGameJSON SaveGameInfo();
    }

    public class CheckpointingSystem
    {
        public static bool IsCheckpointingEnabled();
        public static void ManualCheckpoint();
        public static void ManualCheckpoint(XRL.World.Zone Z, string Key);
    }
}
```

### `Qud.API.SavesAPI`, `Qud.API.SaveGameInfo`, & `Qud.API.SaveGameJSON`
```csharp
namespace Qud.API
{
    public class SavesAPI
    {
        public static List<string> SavedGamePaths { get; }
        public static Task<SaveGameInfo> ReadSaveJson(string dirPath, string filePath);
        public static bool HasSavedGameInfo();
        public static Task<List<SaveGameInfo>> GetSavedGameInfo();
    }

    public class SaveGameInfo
    {
        public string ID;
        public string Name;
        public string Description;
        public string SaveTime;
        public string Info;
        public string Version;
        public SaveGameJSON json;
        public string Directory;
        public string Size;
        public List<string> ModsEnabled;

        public bool DifferentMods();
        public void Delete();
        public Task<bool> TryRestoreModsAndLoadAsync();
    }

    public class SaveGameJSON
    {
        public int InfoVersion;
        public int SaveVersion;
        public string GameVersion;
        public string ID;
        public string Name;
        public int Level;
        public string GenoSubType;
        public string GameMode;
        public string CharIcon;
        public char FColor;
        public char DColor;
        public string Location;
        public string InGameTime;
        public long Turn;
        public string SaveTime;
        public List<string> ModsEnabled;
    }
}
```

### `Qud.UI.SaveManagement`, `SaveManagementRow`, `SaveInfoData`, & `FrameworkScroller`
> **Note:** `SaveManagementRow` is in the **global namespace** (no namespace), while `SaveManagement` is in `Qud.UI` and `SaveInfoData` / `FrameworkScroller` are in `XRL.UI.Framework`.

```csharp
namespace Qud.UI
{
    public class SingletonWindowBase<WindowType> // : ...
    {
        public static WindowType instance;
    }

    public class SaveManagement : SingletonWindowBase<SaveManagement>
    {
        protected List<SaveInfoData> saves;
        public UnityEngine.UI.Image background;
        public XRL.UI.Framework.FrameworkScroller hotkeyBar;
        public XRL.UI.Framework.FrameworkScroller savesScroller;
        public XRL.CharacterBuilds.UI.EmbarkBuilderModuleBackButton backButton;
        public TaskCompletionSource<Qud.API.SaveGameInfo> completionSource;
        public XRL.UI.Framework.NavigationContext navigationContext;
        public ScrollContext<XRL.UI.Framework.NavigationContext> midHorizNav;
        public bool wasInScroller;

        public void Show();
        public void Hide();
        public void SetupContext();
        public void EnableNavContext();
        public void DisableNavContext(bool deactivate = true);
        public void SelectedInfo(XRL.UI.Framework.FrameworkDataElement data);
        public Task<XRL.XRLGame> ContinueMenu();
        public void Exit();
        public void HandleDelete();
        public void UpdateMenuBars();
        public void Update();
        public void ControllerChanged();
        public static List<SaveInfoData> SaveGameInfosToUIElements(List<Qud.API.SaveGameInfo> saveGameInfos);
    }
}

// Global namespace!
public class SaveManagementRow : UnityEngine.MonoBehaviour
{
    public Qud.UI.ImageTinyFrame imageTinyFrame;
    public List<XRL.UI.UITextSkin> TextSkins;
    public UnityEngine.UI.Image background;
    public UnityEngine.GameObject modsDiffer;
    public XRL.UI.Framework.FrameworkContext deleteButton;
    public XRL.UI.Framework.FrameworkContext context { get; }

    public void setData(XRL.UI.Framework.FrameworkDataElement data);
    public void Update();
    public void handleDelete();
    public XRL.UI.Framework.NavigationContext GetNavigationContext();
}

namespace XRL.UI.Framework
{
    public class SaveInfoData : FrameworkDataElement
    {
        public Qud.API.SaveGameInfo SaveGame;
    }

    public class FrameworkScroller : UnityEngine.MonoBehaviour
    {
        public List<FrameworkUnityScrollChild> selectionClones;
        public void UpdateSelections(IEnumerable<FrameworkDataElement> selections);
        public void BeforeShow(IEnumerable<FrameworkDataElement> selections);
        public void RefreshDatas();
    }
}
```
> Note: `SaveManagement` has `public void Show()` (which reloads saves / updates `savesScroller`) and `savesScroller.RefreshDatas()` / `UpdateMenuBars()`.

### `XRL.Wish.WishCommand` & `XRL.Wish.HasWishCommand`
```csharp
namespace XRL.Wish
{
    public class HasWishCommand : Attribute
    {
        public HasWishCommand();
    }

    public class WishCommand : Attribute
    {
        public string Command;
        public string Regex;
        public WishCommand(string Command = null, string Regex = null);
    }
}
```
Verified usage pattern in `Assembly-CSharp.dll` (e.g. `ChavvahSystem.ChavvahPossibleBare()` / `ChavvahPossible(string Parameter)` and `SoundManager.ShowSoundLog()` / `ShowSoundLog(string rest)`):
- Two static methods can share `[WishCommand("checkpoint")]`:
  1. `public static void RunCheckpointWish()` — handles bare `checkpoint`
  2. `public static void RunCheckpointWish(string Label)` — handles `checkpoint:My Label`

### JSON & Logging Helpers
- **`Newtonsoft.Json`:** Available in `CoQ_Data\Managed\Newtonsoft.Json.dll` (`Newtonsoft.Json, Version=13.0.0.0, Culture=neutral, PublicKeyToken=30ad4fe6b2a6aeed`). Use `Newtonsoft.Json.JsonConvert.SerializeObject` / `DeserializeObject<T>` for dictionaries/sidecars.
- **`UnityEngine.JsonUtility`:** Also available in `UnityEngine.JSONSerializeModule.dll` (cannot directly serialize `Dictionary<,>`).
- **Logging:**
  - `MetricsManager.LogError(string Message)`
  - `MetricsManager.LogError(string Context, System.Exception x)`
  - `MetricsManager.LogException(string Context, System.Exception x, string category = "game_exception")`
  - `UnityEngine.Debug.LogError(object message)`
  - `UnityEngine.Debug.LogException(Exception exception)`

---

## 4. `StreamingAssets\Base\Options.xml` Format

Verified from `D:\SteamLibrary\steamapps\common\Caves of Qud\CoQ_Data\StreamingAssets\Base\Options.xml`:

- **Checkbox example (line 4 & line 159):**
  ```xml
  <option ID="OptionSound" DisplayText="Sound effects" Category="Sound" Type="Checkbox" Default="Yes"></option>
  <option ID="OptionEnableMods" RequiresCapability="Mods" DisplayText="Enable mods" Category="Mods" Type="Checkbox" Default="Yes" Restart="true"></option>
  ```
- **Slider example (line 3 & line 73):**
  ```xml
  <option ID="OptionMasterVolume" DisplayText="Main volume" Category="Sound" Type="Slider" Min="0" Max="100" Increment="5" Default="100"></option>
  <option ID="OptionMessageLineLogScale" Requires="OptionModernUI==Yes" DisplayText="Message log font size (pt)" Category="UI" Type="Slider" Min="-12" Max="24" Increment="1" Default="0"></option>
  ```
- Exact Slider attributes: `ID`, `DisplayText`, `Category`, `Type="Slider"`, `Min`, `Max`, `Increment`, `Default` (all integers as XML string attributes, matching `GameOption.Min`, `GameOption.Max`, `GameOption.Increment`, `GameOption.Default`).


## Upstream verification (coordinator, 2026-12-11)
- Cloned https://github.com/zbrek0000/zbrek_cavesofqud_mods
- Repo HEAD: `76bd0b40c7887337b77d4f282fa182a36f5796aa` (2026-09-19, "choose your pod 1.0.0")
- **Base commit for this fork** (only commit touching `Roleplay Save System Overhaul/`): `7161516377761e11151cc0f0e4f45a920506fb14` (2026-08-24, "roleplay save system overhaul 1.0.0"). No newer upstream commits to the mod.
- Upstream subfolder vs Workshop 3785776106: all files identical ignoring whitespace/line endings (workshop.json differs, expected; not copied).
- **No LICENSE file** in upstream repo. Root README permission note (verbatim):
  > "Feel free to modify, learn from and use my mods in any way you like."
  Mod README additionally says: "Feel free to copy it, modify it or just learn from it!"
