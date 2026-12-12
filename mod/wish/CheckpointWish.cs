// Roleplay Save System Overhaul (Extended)
// Forked from Roleplay Save System Overhaul by zbrek (Steam: lulpes)
// Upstream GitHub: https://github.com/zbrek0000/zbrek_cavesofqud_mods
// Base commit SHA: 7161516377761e11151cc0f0e4f45a920506fb14
// Original Steam Workshop ID: 3785776106
// Modified by this fork (RoleplaySaveSystemOverhaulExtended).

using System;
using System.Threading;
using System.Threading.Tasks;
using XRL;
using XRL.UI;
using XRL.Wish;

namespace nullstr_RoleplaySaveSystemOverhaul
{
    [HasWishCommand]
    public class CheckpointWishHandler
    {
        [WishCommand("checkpoint")]
        public static void RunCheckpointWish()
        {
            CheckpointStore.ClearPendingName();
            CheckpointingSystem.ManualCheckpoint();
        }

        [WishCommand("checkpoint")]
        public static void RunCheckpointWish(string Label)
        {
            if (CheckpointingSystem.IsCheckpointingEnabled()
                && The.Game != null
                && !string.IsNullOrWhiteSpace(Label))
            {
                CheckpointStore.SetPendingName(The.Game.GetCacheDirectory(), Label.Trim());
            }
            else
            {
                CheckpointStore.ClearPendingName();
            }
            CheckpointingSystem.ManualCheckpoint();
        }

        [WishCommand("checkpoints")]
        public static void RunCheckpointsWish()
        {
            try
            {
                if (The.Game == null)
                {
                    Popup.Show("No active game.");
                    return;
                }

                string dir = The.Game.GetCacheDirectory();
                UnityEngine.Debug.Log(
                    "[nullstr_RoleplaySaveSystemOverhaul] Wish 'checkpoints' invoked. dir="
                    + (dir ?? "<null>"));

                if (string.IsNullOrEmpty(dir) || !CheckpointStore.HasCheckpoints(dir))
                {
                    Popup.Show("No backup checkpoints found.");
                    return;
                }

                if (GameManager.Instance == null || GameManager.Instance.uiQueue == null)
                {
                    CheckpointStore.LogError("Cannot open checkpoints popup: GameManager UI queue is unavailable", null);
                    return;
                }

                if (Thread.CurrentThread == GameManager.Instance.uiQueue.threadContext)
                {
                    _ = HarmonyPatches.SavesListPopup.Show(dir, allowLoad: false);
                }
                else
                {
                    TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();
                    GameManager.Instance.uiQueue.awaitTask(() =>
                    {
                        OpenCheckpointsPopupOnUiThreadAsync(dir, tcs);
                    });
                    tcs.Task.Wait();
                }
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error in 'checkpoints' wish", ex);
            }
        }

        private static async void OpenCheckpointsPopupOnUiThreadAsync(string dir, TaskCompletionSource<bool> tcs)
        {
            try
            {
                await HarmonyPatches.SavesListPopup.Show(dir, allowLoad: false);
            }
            catch (Exception ex)
            {
                CheckpointStore.LogError("Error displaying checkpoints popup from wish", ex);
            }
            finally
            {
                tcs.TrySetResult(true);
            }
        }
    }
}
