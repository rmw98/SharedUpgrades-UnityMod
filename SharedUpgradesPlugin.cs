using System;
using BepInEx;
using Extensions;
using HarmonyLib;
using Mirror;
using UnityEngine;

namespace SharedUpgrades
{
    [BepInPlugin("com.rober.SharedUpgrades", "Shared Upgrades Mod", "1.0.0")]
    public class SharedUpgradesPlugin : BaseUnityPlugin
    {
        private void Awake()
        {
            Harmony harmony = new Harmony("com.rober.SharedUpgrades");
            harmony.PatchAll();
            Logger.LogInfo("Shared Upgrades Mod has loaded successfully!");
        }
    }

    // --- 1. GLOBAL BOOKS PATCH ---
    [HarmonyPatch(typeof(UpgradeManager), "ChangeUpgradeData")]
    public class GlobalBooksPatch
    {
        static bool isApplyingGlobally = false;

        static void Prefix(UpgradeManager __instance, ulong steamId, PlayerUpgradeType type, float amount)
        {
            if (!NetworkServer.active) return; // Only Host runs this
            if (isApplyingGlobally) return;    // Stop infinite loop crash

            isApplyingGlobally = true;

            // Safe check to ensure players actually exist in the scene
            if (MonoSingleton<LocalManager>.Instance != null && MonoSingleton<LocalManager>.Instance.players != null)
            {
                foreach (var player in MonoSingleton<LocalManager>.Instance.players)
                {
                    if (player.profile != null)
                    {
                        ulong loopPlayerSteamId = player.profile.steamId;

                        // Give the book effect to everyone else in the lobby
                        if (loopPlayerSteamId != steamId)
                        {
                            __instance.ChangeUpgradeData(loopPlayerSteamId, type, amount);
                        }
                    }
                }
            }

            isApplyingGlobally = false;
        }
    }

    // --- 2. QUOTA MULTIPLIER PATCH ---[HarmonyPatch(typeof(GameSettings), "GetQuota")]
    public class QuotaMultiplierPatch
    {
        static void Postfix(ref long __result, int index)
        {
            if (!NetworkServer.active) return;

            int playerCount = 1;

            if (NetworkManager.singleton != null)
            {
                playerCount = NetworkManager.singleton.numPlayers; // Gets the REAL player count
            }

            if (playerCount > 1)
            {
                // Day 1 to 3 (Quota #1) uses a Grace Period multiplier
                if (index == 0)
                {
                    float earlyGameMultiplier = 1f + ((playerCount - 1) * 0.25f);
                    __result = (long)(__result * earlyGameMultiplier);
                }
                // Day 4+ uses the full, punishing multiplier
                else
                {
                    __result = __result * playerCount;
                }
            }
        }
    }
}
