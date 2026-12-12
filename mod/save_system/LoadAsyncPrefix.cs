// Roleplay Save System Overhaul (Extended)
// Forked from Roleplay Save System Overhaul by zbrek (Steam: lulpes)
// Upstream GitHub: https://github.com/zbrek0000/zbrek_cavesofqud_mods
// Base commit SHA: 7161516377761e11151cc0f0e4f45a920506fb14
// Original Steam Workshop ID: 3785776106
// Modified by this fork (RoleplaySaveSystemOverhaulExtended).

using HarmonyLib;
using Qud.API;
using System.IO;
using System.Threading.Tasks;
using XRL;


namespace nullstr_RoleplaySaveSystemOverhaul.HarmonyPatches
{
    [HarmonyPatch(typeof(SaveGameInfo), "TryRestoreModsAndLoadAsync")]
    internal class SaveGameInfoPrefix
    {

        private static bool Prefix(SaveGameInfo __instance, ref Task<bool> __result)
        {
            if (__instance == null || __instance.json == null || string.IsNullOrEmpty(__instance.Directory))
            {
                return true;
            }
            string path = CheckpointStore.ConsumePendingLoadBasePath(__instance)
                ?? CheckpointStore.ResolveExistingCheckpointBasePath(__instance.Directory, __instance.json.Turn);
            if (string.IsNullOrEmpty(path) || (!File.Exists(path + ".sav.gz") && !File.Exists(path + ".sav")))
            {
                UnityEngine.Debug.Log("[nullstr_RoleplaySaveSystemOverhaul] LoadAsyncPrefix passthrough: " + (path ?? "<null>") + " " + __instance.json.Turn.ToString() + " " + __instance.Directory);
                return true;
            }
            __result = Run(__instance, path);
            return false;
        }

        private static async Task<bool> Run(SaveGameInfo saveGameInfo, string path)
        {
            await The.UiContext;

            if (await The.Core.RestoreModsLoadedAsync(saveGameInfo.ModsEnabled))
            {
                await XRLGame.LoadGame(path, Session: true, ShowPopup: true);
                return true;
            }

            return false;
        }
    }
}
