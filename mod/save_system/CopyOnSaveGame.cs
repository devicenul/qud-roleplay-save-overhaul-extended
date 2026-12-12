// Roleplay Save System Overhaul (Extended)
// Forked from Roleplay Save System Overhaul by zbrek (Steam: lulpes)
// Upstream GitHub: https://github.com/zbrek0000/zbrek_cavesofqud_mods
// Base commit SHA: 7161516377761e11151cc0f0e4f45a920506fb14
// Original Steam Workshop ID: 3785776106
// Modified by this fork (RoleplaySaveSystemOverhaulExtended).

using System;
using System.Globalization;
using System.Threading.Tasks;
using HarmonyLib;
using XRL;

namespace nullstr_RoleplaySaveSystemOverhaul.HarmonyPatches
{
    [HarmonyPatch(typeof(XRLGame), "SaveGame")]
    internal class SaveCopyOnSaveGame
    {
        private static void Postfix(XRLGame __instance, string GameName)
        {
            try
            {
                if (__instance == null || !CheckpointingSystem.IsCheckpointingEnabled())
                {
                    return;
                }
                // Only save copies on Checkpoint to avoid spam every 100 turns
                if (GameName != "Checkpoint" /*&& GameName != "Primary"*/)
                {
                    return;
                }

                long turn = __instance.Turns;
                string dir = __instance.GetCacheDirectory();
                string pendingName = CheckpointStore.ConsumePendingName(dir);

                Task copyTask = __instance.SaveGame(
                    CheckpointStore.SavePrefix + turn.ToString(CultureInfo.InvariantCulture));

                if (copyTask == null || copyTask.IsCompleted)
                {
                    if (copyTask != null && copyTask.IsFaulted)
                    {
                        CheckpointStore.LogError("Checkpoint copy task faulted", copyTask.Exception);
                        return;
                    }
                    FinalizeCheckpoint(dir, turn, pendingName);
                }
                else
                {
                    copyTask.ContinueWith(t =>
                    {
                        try
                        {
                            if (t.IsFaulted)
                            {
                                CheckpointStore.LogError("Checkpoint copy task faulted", t.Exception);
                                return;
                            }
                            FinalizeCheckpoint(dir, turn, pendingName);
                        }
                        catch (Exception ex)
                        {
                            CheckpointStore.LogError("Error finalizing async checkpoint", ex);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in SaveGame Postfix", ex);
            }
        }

        private static void FinalizeCheckpoint(string dir, long turn, string pendingName)
        {
            if (string.IsNullOrEmpty(dir))
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(pendingName))
            {
                CheckpointStore.SetName(dir, turn, pendingName);
            }
            int limit = CheckpointStore.GetMaxUnstarredCheckpoints();
            CheckpointStore.Prune(dir, limit, limit > 0 ? (long?)turn : null);
        }
    }
}
