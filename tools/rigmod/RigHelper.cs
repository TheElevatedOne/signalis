using HarmonyLib;
using MelonLoader;
using Steamworks;

[assembly: MelonInfo(typeof(RigHelper.RigHelperMod), "RigHelper", "0.1.0", "TheElevatedOne")]
[assembly: MelonGame("rose-engine", "SIGNALIS")]

namespace RigHelper
{
    // SIGNALIS only starts with the Steam client running (DRM), so the test rig runs under the real account. Nothing
    // a test does may end up there: achievements and statistics are not sent. (MelonLoader applies the patches.)
    public sealed class RigHelperMod : MelonMod
    {
        public override void OnInitializeMelon() => LoggerInstance.Msg("achievements and statistics are blocked");
    }

    [HarmonyPatch]
    internal static class SteamStatsPatches
    {
        [HarmonyPatch(typeof(SteamUserStats), nameof(SteamUserStats.SetAchievement)), HarmonyPrefix]
        private static bool SetAchievement(ref bool __result) { __result = false; return false; }

        [HarmonyPatch(typeof(SteamUserStats), nameof(SteamUserStats.StoreStats)), HarmonyPrefix]
        private static bool StoreStats(ref bool __result) { __result = false; return false; }
    }
}
