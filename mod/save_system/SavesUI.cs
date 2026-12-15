// Roleplay Save System Overhaul (Extended)
// Forked from Roleplay Save System Overhaul by zbrek (Steam: lulpes)
// Upstream GitHub: https://github.com/zbrek0000/zbrek_cavesofqud_mods
// Base commit SHA: 7161516377761e11151cc0f0e4f45a920506fb14
// Original Steam Workshop ID: 3785776106
// Modified by this fork (RoleplaySaveSystemOverhaulExtended).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using Qud.API;
using Qud.UI;
using UnityEngine;
using UnityEngine.UI;
using XRL.UI;
using XRL.UI.Framework;

namespace nullstr_RoleplaySaveSystemOverhaul.HarmonyPatches
{
    internal sealed class CheckpointListEntry
    {
        public long FileTurn;
        public long DisplayTurn;
        public string Prefix;
        public string BasePath;
        public SaveGameInfo Info;
        public CheckpointMetaEntry Meta;
        public string DisplayTitle;
        public string Location;
        public string SaveTime;

        public bool IsStarred
        {
            get { return Meta != null && Meta.Starred; }
        }

        public string CustomName
        {
            get { return Meta != null ? Meta.Name : null; }
        }
    }

    internal static class SavesListPopup
    {
        private static bool _isPopupOpen;

        public static Task Show(string dir)
        {
            return Show(dir, allowLoad: true);
        }

        public static async Task Show(string dir, bool allowLoad)
        {
            if (_isPopupOpen)
            {
                UnityEngine.Debug.Log("[nullstr_RoleplaySaveSystemOverhaul] SavesListPopup.Show ignored (popup already open).");
                return;
            }

            _isPopupOpen = true;
            try
            {
                UnityEngine.Debug.Log(
                    "[nullstr_RoleplaySaveSystemOverhaul] SavesListPopup.Show entered. dir="
                    + (dir ?? "<null>")
                    + ", allowLoad=" + allowLoad);

                int defaultSelected = 0;
                while (true)
                {
                    List<CheckpointListEntry> entries = await LoadEntries(dir);
                    UnityEngine.Debug.Log(
                        "[nullstr_RoleplaySaveSystemOverhaul] SavesListPopup.Show loaded "
                        + entries.Count.ToString(CultureInfo.InvariantCulture)
                        + " checkpoint entries.");
                    if (entries.Count == 0)
                    {
                        await Popup.NewPopupMessageAsync(
                            message: "No backup checkpoints found.",
                            buttons: PopupMessage.CancelButton,
                            title: "Saves");
                        return;
                    }

                    int limit = CheckpointStore.GetMaxUnstarredCheckpoints();
                    int starredCount = 0;
                    for (int i = 0; i < entries.Count; i++)
                    {
                        if (entries[i].IsStarred)
                        {
                            starredCount++;
                        }
                    }
                    int unstarredCount = entries.Count - starredCount;

                    string[] options = new string[entries.Count + 1];
                    for (int i = 0; i < entries.Count; i++)
                    {
                        options[i] = FormatEntryOption(entries[i]);
                    }
                    options[entries.Count] = limit > 0
                        ? "{{C|Prune unstarred saves to limit (" + limit.ToString(CultureInfo.InvariantCulture) + ")}}"
                        : "{{C|Prune unstarred saves to limit (0 = unlimited)}}";

                    string limitLabel = limit == 0
                        ? "unlimited"
                        : limit.ToString(CultureInfo.InvariantCulture);
                    string intro = "{{k|"
                        + entries.Count.ToString(CultureInfo.InvariantCulture)
                        + " backup save" + (entries.Count == 1 ? "" : "s")
                        + " (" + starredCount.ToString(CultureInfo.InvariantCulture) + " starred, "
                        + unstarredCount.ToString(CultureInfo.InvariantCulture) + " unstarred, "
                        + "limit: " + limitLabel + ")}}";

                    if (defaultSelected < 0)
                    {
                        defaultSelected = 0;
                    }
                    if (defaultSelected >= options.Length)
                    {
                        defaultSelected = options.Length - 1;
                    }

                    int selected = await PickOptionNewPopupAsync(
                        title: "Saves",
                        intro: intro,
                        options: options,
                        defaultSelected: defaultSelected);

                    if (selected < 0 || selected >= options.Length)
                    {
                        return;
                    }

                    defaultSelected = selected;

                    if (selected == entries.Count)
                    {
                        await HandleBulkPrune(dir, limit, unstarredCount);
                        continue;
                    }

                    bool shouldExit = await ShowCheckpointActionMenu(dir, entries[selected], allowLoad);
                    if (shouldExit)
                    {
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in SavesListPopup.Show", ex);
            }
            finally
            {
                _isPopupOpen = false;
            }
        }

        private static async Task<int> PickOptionNewPopupAsync(
            string title,
            string intro,
            IReadOnlyList<string> options,
            int defaultSelected = 0)
        {
            List<QudMenuItem> menuOptions = new List<QudMenuItem>(options.Count);
            for (int i = 0; i < options.Count; i++)
            {
                menuOptions.Add(new QudMenuItem
                {
                    text = options[i] ?? "",
                    command = "option:" + i.ToString(CultureInfo.InvariantCulture)
                });
            }

            QudMenuItem chosen = await Popup.NewPopupMessageAsync(
                message: intro ?? "",
                buttons: PopupMessage.CancelButton,
                options: menuOptions,
                title: title,
                DefaultSelected: defaultSelected,
                EscapeNonMarkupFormatting: true);

            if (chosen.command != null && chosen.command.StartsWith("option:", StringComparison.Ordinal))
            {
                if (int.TryParse(
                    chosen.command.Substring("option:".Length),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int index)
                    && index >= 0
                    && index < options.Count)
                {
                    return index;
                }
            }

            return -1;
        }

        private static async Task<List<CheckpointListEntry>> LoadEntries(string dir)
        {
            List<CheckpointJsonFile> jsonFiles = CheckpointStore.EnumerateCheckpointJsonFiles(dir);
            Dictionary<long, CheckpointMetaEntry> meta = CheckpointStore.LoadMeta(dir);
            List<CheckpointListEntry> entries = new List<CheckpointListEntry>();

            foreach (CheckpointJsonFile file in jsonFiles)
            {
                SaveGameInfo info = await SavesAPI.ReadSaveJson(dir, file.JsonPath);
                if (info == null)
                {
                    continue;
                }

                long fileTurn = file.Turn;
                long displayTurn = (info.json != null && info.json.Turn >= 0) ? info.json.Turn : fileTurn;
                string location = (info.json != null && !string.IsNullOrEmpty(info.json.Location))
                    ? info.json.Location
                    : "Unknown";
                string title = string.IsNullOrEmpty(info.Description)
                    ? (info.Name ?? ("Turn " + displayTurn.ToString(CultureInfo.InvariantCulture)))
                    : ((info.Name ?? "") + " :: " + info.Description);

                meta.TryGetValue(fileTurn, out CheckpointMetaEntry entryMeta);

                entries.Add(new CheckpointListEntry
                {
                    FileTurn = fileTurn,
                    DisplayTurn = displayTurn,
                    Prefix = file.Prefix,
                    BasePath = CheckpointStore.GetCheckpointBasePath(dir, fileTurn, file.Prefix),
                    Info = info,
                    Meta = entryMeta,
                    DisplayTitle = title,
                    Location = location,
                    SaveTime = info.SaveTime ?? ""
                });
            }

            entries.Sort((a, b) =>
            {
                int cmp = b.FileTurn.CompareTo(a.FileTurn);
                if (cmp != 0)
                {
                    return cmp;
                }
                cmp = string.CompareOrdinal(b.SaveTime, a.SaveTime);
                if (cmp != 0)
                {
                    return cmp;
                }
                bool aIsNew = string.Equals(a.Prefix, CheckpointStore.SavePrefix, StringComparison.Ordinal);
                bool bIsNew = string.Equals(b.Prefix, CheckpointStore.SavePrefix, StringComparison.Ordinal);
                return aIsNew == bIsNew ? string.CompareOrdinal(a.Prefix, b.Prefix) : (aIsNew ? -1 : 1);
            });

            return entries;
        }

        private static string FormatEntryOption(CheckpointListEntry entry)
        {
            string starBadge = entry.IsStarred ? "{{Y|*}} " : "";
            string titleLine;
            if (!string.IsNullOrWhiteSpace(entry.CustomName))
            {
                titleLine = starBadge + "{{W|" + entry.CustomName + "}} {{K|(" + entry.DisplayTitle + ")}}";
            }
            else
            {
                titleLine = starBadge + "{{W|" + entry.DisplayTitle + "}}";
            }
            string modsDiffer = entry.Info.DifferentMods() ? "\n{{r|mods differ}}" : "";
            return titleLine
                + "\n{{C|Location:}} " + entry.Location
                + "\n{{C|Turn:}} " + entry.DisplayTurn.ToString(CultureInfo.InvariantCulture)
                + "\n{{C|Saved:}} " + entry.SaveTime
                + modsDiffer;
        }

        private static async Task HandleBulkPrune(string dir, int limit, int unstarredCount)
        {
            if (limit <= 0)
            {
                await Popup.ShowAsync(
                    "Max unstarred checkpoints is currently 0 (unlimited). Set a limit above 0 in Options -> Mods: Roleplay Save System Overhaul to prune.");
                return;
            }

            int excess = Math.Max(0, unstarredCount - limit);
            if (excess == 0)
            {
                await Popup.ShowAsync(
                    "There are " + unstarredCount.ToString(CultureInfo.InvariantCulture)
                    + " unstarred checkpoint(s), which is already within the limit of "
                    + limit.ToString(CultureInfo.InvariantCulture) + ".");
                return;
            }

            DialogResult confirm = await Popup.ShowYesNoAsync(
                "Delete " + excess.ToString(CultureInfo.InvariantCulture)
                + " oldest unstarred checkpoint(s) to keep the newest "
                + limit.ToString(CultureInfo.InvariantCulture)
                + " unstarred? Starred checkpoints will be kept.");
            if (confirm == DialogResult.Yes)
            {
                int deleted = CheckpointStore.Prune(dir, limit);
                RefreshSaveManagement();
                await Popup.ShowAsync(
                    "Pruned " + deleted.ToString(CultureInfo.InvariantCulture) + " unstarred checkpoint(s).");
            }
        }

        private static async Task<bool> ShowCheckpointActionMenu(string dir, CheckpointListEntry entry, bool allowLoad)
        {
            string menuTitle = !string.IsNullOrWhiteSpace(entry.CustomName)
                ? entry.CustomName
                : ("Turn " + entry.DisplayTurn.ToString(CultureInfo.InvariantCulture));
            string starStatus = entry.IsStarred ? "{{Y|Starred}}" : "{{k|Unstarred}}";
            string menuIntro = (entry.IsStarred ? "{{Y|*}} " : "")
                + "{{W|" + entry.DisplayTitle + "}}"
                + "\n{{C|Location:}} " + entry.Location
                + "\n{{C|Turn:}} " + entry.DisplayTurn.ToString(CultureInfo.InvariantCulture)
                + "  [" + starStatus + "]";

            List<string> actionOptionList = new List<string>(5);
            if (allowLoad)
            {
                actionOptionList.Add("Load save");
            }
            actionOptionList.Add(entry.IsStarred ? "Unstar save" : "Star save");
            actionOptionList.Add("Rename save");
            actionOptionList.Add("{{R|Delete save}}");
            actionOptionList.Add("Back");

            int action = await PickOptionNewPopupAsync(
                title: menuTitle,
                intro: menuIntro,
                options: actionOptionList,
                defaultSelected: 0);

            int normalizedAction = action < 0
                ? -1
                : (allowLoad ? action : action + 1);

            switch (normalizedAction)
            {
                case 0:
                    if (entry.Info.json == null || !CheckpointStore.CheckpointSaveFileExists(dir, entry.FileTurn, entry.Prefix))
                    {
                        await Popup.ShowAsync(
                            "Checkpoint save file for turn "
                            + entry.FileTurn.ToString(CultureInfo.InvariantCulture)
                            + " is missing or corrupt and cannot be loaded.");
                        return false;
                    }
                    SaveManagement instance = SingletonWindowBase<SaveManagement>.instance;
                    if (instance != null)
                    {
                        CheckpointStore.SetPendingLoadTarget(entry.Info, entry.BasePath);
                        instance.SelectedInfo(new SaveInfoData { SaveGame = entry.Info });
                        return true;
                    }
                    return false;

                case 1:
                    CheckpointStore.SetStarred(dir, entry.FileTurn, !entry.IsStarred);
                    return false;

                case 2:
                    string currentName = entry.CustomName ?? "";
                    string newName = await Popup.AskStringAsync(
                        "Enter a custom name for this checkpoint (leave empty to clear):",
                        Default: currentName,
                        MaxLength: 80,
                        MinLength: 0,
                        ReturnNullForEscape: true);
                    if (newName != null)
                    {
                        CheckpointStore.SetName(dir, entry.FileTurn, newName);
                    }
                    return false;

                case 3:
                    string labelSuffix = string.IsNullOrWhiteSpace(entry.CustomName)
                        ? ""
                        : (" (\"" + entry.CustomName + "\")");
                    DialogResult confirm = await Popup.ShowYesNoAsync(
                        "Delete checkpoint from turn "
                        + entry.FileTurn.ToString(CultureInfo.InvariantCulture)
                        + labelSuffix
                        + "?\nThis cannot be undone.");
                    if (confirm == DialogResult.Yes)
                    {
                        CheckpointStore.DeleteCheckpoint(dir, entry.FileTurn, entry.Prefix);
                        RefreshSaveManagement();
                    }
                    return false;

                default:
                    return false;
            }
        }

        private static void RefreshSaveManagement()
        {
            try
            {
                SaveManagement instance = SingletonWindowBase<SaveManagement>.instance;
                if (instance != null && instance.gameObject.activeInHierarchy)
                {
                    instance.Show();
                }
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error refreshing SaveManagement screen", ex);
            }
        }
    }

    class RowInfo : MonoBehaviour
    {
        public SaveInfoData info;

        public GameObject button;

        public RowInfo Init(SaveInfoData info, GameObject button)
        {
            this.info = info;
            this.button = button;
            return this;
        }
    }

    [HarmonyPatch(typeof(SaveManagementRow), "setData")]
    internal class AddButton
    {
        private static void Postfix(SaveManagementRow __instance, FrameworkDataElement data)
        {
            try
            {
                if (data is not SaveInfoData saveInfoData)
                {
                    return;
                }
                if (__instance.gameObject.TryGetComponent<RowInfo>(out var component))
                {
                    if (component.button != null)
                    {
                        UnityEngine.Object.DestroyImmediate(component.button);
                    }
                    UnityEngine.Object.DestroyImmediate(component);
                }
                string dir = saveInfoData.SaveGame != null ? saveInfoData.SaveGame.Directory : null;
                if (!CheckpointStore.HasCheckpoints(dir))
                {
                    return;
                }

                GameObject source = __instance.deleteButton.gameObject;
                GameObject clone = UnityEngine.Object.Instantiate(source, source.transform.parent);
                clone.name = "nullstr_RoleplaySaveSystemOverhaul_SavesListButton";
                clone.GetComponentInChildren<UITextSkin>()?.SetText("save list");

                Button button = clone.GetComponent<Button>();
                __instance.gameObject.AddComponent<RowInfo>().Init(saveInfoData, clone);
                if (button != null)
                {
                    button.interactable = true;
                    for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                    {
                        button.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
                    }
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => TriggerSavesList("button.onClick", dir));
                }

                FrameworkClickToAccept clickToAccept = clone.GetComponent<FrameworkClickToAccept>();
                if (clickToAccept != null)
                {
                    clickToAccept.requireActiveContext = false;
                }

                NavigationContext navContext = new NavigationContext
                {
                    parentContext = __instance.context != null ? __instance.context.context : null,
                    buttonHandlers = new Dictionary<InputButtonTypes, System.Action>
                    {
                        {
                            InputButtonTypes.AcceptButton,
                            XRL.UI.Framework.Event.Helpers.Handle(() => TriggerSavesList("AcceptButton", dir))
                        }
                    }
                };

                FrameworkContext fwContext = clone.GetComponent<FrameworkContext>();
                if (fwContext != null)
                {
                    fwContext.context = navContext;
                }
                clone.GetComponent<RectTransform>().anchoredPosition += new Vector2(80f, 0f);
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in AddButton.Postfix", ex);
            }
        }

        internal static void TriggerSavesList(string source, string dir)
        {
            try
            {
                UnityEngine.Debug.Log(
                    "[nullstr_RoleplaySaveSystemOverhaul] Save list triggered via "
                    + source
                    + " for dir="
                    + (dir ?? "<null>"));
                _ = SavesListPopup.Show(dir, allowLoad: true);
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error opening saves list via " + source, ex);
            }
        }
    }

    [HarmonyPatch(typeof(SaveManagementRow), "Update")]
    internal class ButtonSetActive
    {
        private static void Postfix(SaveManagementRow __instance)
        {
            try
            {
                var component = __instance.gameObject.GetComponent<RowInfo>();
                if (component != null && component.button != null)
                {
                    component.button.SetActive(__instance.deleteButton?.gameObject.activeSelf ?? false);
                }
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in ButtonSetActive.Postfix", ex);
            }
        }
    }

    [HarmonyPatch(typeof(SaveManagement), "Show")]
    internal class SaveManagementCommandHandlers
    {
        private const string SavesListCommandId = "nullstr_RoleplaySaveSystemOverhaul_SavesList";

        private static void Postfix(SaveManagement __instance)
        {
            try
            {
                if (__instance == null)
                {
                    return;
                }

                if (__instance.navigationContext != null)
                {
                    __instance.navigationContext.commandHandlers ??= new Dictionary<string, System.Action>();
                    __instance.navigationContext.commandHandlers[SavesListCommandId] =
                        XRL.UI.Framework.Event.Helpers.Handle(() => HandleCommand(__instance));
                    UnityEngine.Debug.Log(
                        "[nullstr_RoleplaySaveSystemOverhaul] Registered "
                        + SavesListCommandId
                        + " handler on SaveManagement.navigationContext.");
                }
                else
                {
                    UnityEngine.Debug.Log(
                        "[nullstr_RoleplaySaveSystemOverhaul] SaveManagement.navigationContext was null in Show Postfix.");
                }
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in SaveManagementCommandHandlers.Postfix", ex);
            }
        }

        private static void HandleCommand(SaveManagement instance)
        {
            try
            {
                if (instance == null
                    || instance.navigationContext == null
                    || instance.navigationContext.disabled
                    || !instance.navigationContext.IsActive())
                {
                    return;
                }

                string dir = ResolveSelectedSaveDirectory(instance);
                UnityEngine.Debug.Log(
                    "[nullstr_RoleplaySaveSystemOverhaul] "
                    + SavesListCommandId
                    + " command fired. resolved dir="
                    + (dir ?? "<null>"));
                if (!string.IsNullOrEmpty(dir))
                {
                    _ = SavesListPopup.Show(dir, allowLoad: true);
                }
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error handling " + SavesListCommandId + " command", ex);
            }
        }

        private static string ResolveSelectedSaveDirectory(SaveManagement instance)
        {
            if (instance == null || instance.savesScroller == null)
            {
                return null;
            }

            List<FrameworkDataElement> data = instance.savesScroller.scrollContext != null
                ? instance.savesScroller.scrollContext.data
                : null;
            if (data != null && data.Count > 0)
            {
                int index = instance.savesScroller.selectedPosition;
                if ((index < 0 || index >= data.Count) && instance.savesScroller.scrollContext != null)
                {
                    index = instance.savesScroller.scrollContext.selectedPosition;
                }
                if (index >= 0 && index < data.Count && data[index] is SaveInfoData selectedInfo && selectedInfo.SaveGame != null)
                {
                    return selectedInfo.SaveGame.Directory;
                }
            }

            if (instance.savesScroller.selectionClones != null)
            {
                foreach (FrameworkUnityScrollChild scrollChild in instance.savesScroller.selectionClones)
                {
                    SaveManagementRow row = scrollChild != null ? scrollChild.GetComponent<SaveManagementRow>() : null;
                    if (row != null && row.context != null && row.context.context != null && row.context.context.IsActive(false))
                    {
                        RowInfo rowInfo = row.gameObject.GetComponent<RowInfo>();
                        if (rowInfo?.info?.SaveGame != null)
                        {
                            return rowInfo.info.SaveGame.Directory;
                        }
                    }
                }
            }

            return null;
        }
    }

    internal static class SaveManagementLayerManager
    {
        public const string SaveManagementLayerId = "nullstr_RoleplaySaveSystemOverhaul_SaveManagement";

        public static bool ShouldEnableLayer()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return false;
            }

            string currentView = gameManager.CurrentGameView;
            if (!string.Equals(currentView, "ModernSaveManagement", StringComparison.Ordinal)
                && !string.Equals(currentView, "SaveManagement", StringComparison.Ordinal))
            {
                return false;
            }

            string navCategory = gameManager.currentNavCategory;
            if (!string.IsNullOrEmpty(navCategory)
                && !string.Equals(navCategory, "Menu", StringComparison.Ordinal))
            {
                return false;
            }

            SaveManagement instance = SingletonWindowBase<SaveManagement>.instance;
            if (instance == null || instance.gameObject == null || !instance.gameObject.activeInHierarchy)
            {
                return false;
            }

            if (instance.navigationContext == null
                || instance.navigationContext.disabled
                || !instance.navigationContext.IsActive())
            {
                return false;
            }

            return true;
        }

        public static void SyncLayer(string reason)
        {
            try
            {
                if (!GameManager.IsOnUIContext())
                {
                    return;
                }

                if (CommandBindingManager.CommandBindingLayers == null
                    || !CommandBindingManager.CommandBindingLayers.TryGetValue(SaveManagementLayerId, out CommandBindingLayer layer)
                    || layer == null)
                {
                    return;
                }

                bool shouldEnable = ShouldEnableLayer();
                if (shouldEnable)
                {
                    if (!layer.enabled)
                    {
                        ControlManager.EnableLayer(layer);
                        UnityEngine.Debug.Log(
                            "[nullstr_RoleplaySaveSystemOverhaul] Enabled layer "
                            + SaveManagementLayerId
                            + " (" + reason + ").");
                    }
                    if (ControlManager.EnabledLayers != null && !ControlManager.EnabledLayers.Contains(SaveManagementLayerId))
                    {
                        ControlManager.EnabledLayers.Add(SaveManagementLayerId);
                    }
                }
                else
                {
                    if (layer.enabled)
                    {
                        ControlManager.DisableLayer(layer);
                        UnityEngine.Debug.Log(
                            "[nullstr_RoleplaySaveSystemOverhaul] Disabled layer "
                            + SaveManagementLayerId
                            + " (" + reason + ").");
                    }
                    if (ControlManager.EnabledLayers != null)
                    {
                        ControlManager.EnabledLayers.Remove(SaveManagementLayerId);
                    }
                }
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in SaveManagementLayerManager.SyncLayer (" + reason + ")", ex);
            }
        }
    }

    [HarmonyPatch(typeof(SaveManagement), "EnableNavContext")]
    internal class SaveManagementEnableLayerPatch
    {
        private static void Postfix()
        {
            try
            {
                SaveManagementLayerManager.SyncLayer("SaveManagement.EnableNavContext");
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in SaveManagementEnableLayerPatch.Postfix", ex);
            }
        }
    }

    [HarmonyPatch(typeof(SaveManagement), "DisableNavContext")]
    internal class SaveManagementDisableLayerPatch
    {
        private static void Postfix()
        {
            try
            {
                SaveManagementLayerManager.SyncLayer("SaveManagement.DisableNavContext");
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in SaveManagementDisableLayerPatch.Postfix", ex);
            }
        }
    }

    [HarmonyPatch(typeof(SaveManagement), "Hide")]
    internal class SaveManagementHideLayerPatch
    {
        private static void Postfix()
        {
            try
            {
                SaveManagementLayerManager.SyncLayer("SaveManagement.Hide");
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in SaveManagementHideLayerPatch.Postfix", ex);
            }
        }
    }

    [HarmonyPatch(typeof(SaveManagement), "Update")]
    internal class SaveManagementUpdateLayerPatch
    {
        private static void Postfix()
        {
            try
            {
                SaveManagementLayerManager.SyncLayer("SaveManagement.Update");
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in SaveManagementUpdateLayerPatch.Postfix", ex);
            }
        }
    }

    [HarmonyPatch(typeof(GameManager), "SetActiveLayersForNavCategory")]
    internal class GameManagerSetActiveLayersLayerPatch
    {
        private static void Postfix(string navCategory)
        {
            try
            {
                SaveManagementLayerManager.SyncLayer("GameManager.SetActiveLayersForNavCategory:" + (navCategory ?? "<null>"));
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in GameManagerSetActiveLayersLayerPatch.Postfix", ex);
            }
        }
    }
}
