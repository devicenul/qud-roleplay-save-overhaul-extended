// Roleplay Save System Overhaul (Extended)
// Forked from Roleplay Save System Overhaul by zbrek (Steam: lulpes)
// Upstream GitHub: https://github.com/zbrek0000/zbrek_cavesofqud_mods
// Base commit SHA: 7161516377761e11151cc0f0e4f45a920506fb14
// Original Steam Workshop ID: 3785776106
// Modified by this fork (RoleplaySaveSystemOverhaulExtended).

using HarmonyLib;
using Qud.UI;
using System.Collections.Generic;
using XRL.UI.Framework;


namespace nullstr_RoleplaySaveSystemOverhaul.HarmonyPatches
{
    [HarmonyPatch(typeof(SaveManagement), "UpdateMenuBars")]
    internal class SaveManagementAddKeyLegend
    {
        private static void Postfix(SaveManagement __instance)
        {
            try
            {
                if (__instance == null || __instance.hotkeyBar == null)
                {
                    return;
                }

                __instance.hotkeyBar.GetNavigationContext().disabled = true;
                __instance.hotkeyBar.BeforeShow(null, new List<MenuOption>
                {
                    new MenuOption { InputCommand = "NavigationXYAxis", Description = "navigate" },
                    new MenuOption { KeyDescription = ControlManager.getCommandInputDescription("Accept"), Description = "select" },
                    new MenuOption { InputCommand = "CmdDelete", Description = "delete" },
                    new MenuOption { InputCommand = "nullstr_RoleplaySaveSystemOverhaul_SavesList", Description = "saves list" }
                });
            }
            catch (System.Exception ex)
            {
                CheckpointStore.LogError("Error in SaveManagementAddKeyLegend.Postfix", ex);
            }
        }
    }
}
