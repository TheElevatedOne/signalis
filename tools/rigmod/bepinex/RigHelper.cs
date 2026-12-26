using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Steamworks;

namespace RigHelper
{
    // SIGNALIS only starts with the Steam client running (DRM), so the test rig runs under the real account. Nothing
    // a test does may end up there: achievements and statistics are not sent.
    [BepInPlugin("com.elevated.signalis.righelper", "RigHelper", "0.1.0")]
    public sealed class RigHelperPlugin : BasePlugin
    {
        public override void Load() => new Harmony("com.elevated.signalis.righelper").PatchAll(typeof(RigHelperPlugin).Assembly);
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
