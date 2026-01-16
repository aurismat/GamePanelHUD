#if !UNITY_EDITOR

using System;
using System.Reflection;
using BepInEx.Bootstrap;
using Comfort.Common;
using EFT;
using GamePanelHUDCore.Models;
using HarmonyLib;
using UnityEngine;

namespace GamePanelHUDHit
{
    public partial class GamePanelHUDHitPlugin
    {
        private static Type _fikaObservedPlayerType;
        private static bool _fikaDetected;

        /// <summary>
        /// Attempts to detect and patch Fika's ObservedPlayer for hitmarkers
        /// </summary>
        internal static void TryPatchFika(Harmony harmony)
        {
            try
            {
                // Check if Fika is loaded
                if (!Chainloader.PluginInfos.ContainsKey("com.fika.core"))
                {
                    return;
                }

                _fikaDetected = true;

                // Find Fika's ObservedPlayer type
                _fikaObservedPlayerType = AccessTools.TypeByName("Fika.Core.Main.Players.ObservedPlayer");

                if (_fikaObservedPlayerType == null)
                {
                    Debug.LogWarning("[GamePanelHUDHit] Fika detected but ObservedPlayer type not found");
                    return;
                }

                // Hook ManageAggressor - this is called after damage is processed and has IsYourPlayer check
                // Signature: public override void ManageAggressor(DamageInfoStruct DamageInfo, EBodyPart bodyPart, EBodyPartColliderType colliderType)
                var manageAggressorMethod = AccessTools.Method(_fikaObservedPlayerType, "ManageAggressor", new Type[]
                {
                    typeof(DamageInfoStruct),
                    typeof(EBodyPart),
                    typeof(EBodyPartColliderType)
                });

                if (manageAggressorMethod != null)
                {
                    var postfixMethod = AccessTools.Method(typeof(GamePanelHUDHitPlugin), nameof(FikaManageAggressorPostfix));
                    harmony.Patch(manageAggressorMethod, postfix: new HarmonyMethod(postfixMethod));
                    Debug.Log("[GamePanelHUDHit] Successfully patched Fika ObservedPlayer.ManageAggressor for hitmarkers");
                    return;
                }

                Debug.LogWarning("[GamePanelHUDHit] Fika ManageAggressor method not found");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GamePanelHUDHit] Failed to patch Fika: {ex.Message}");
            }
        }

        /// <summary>
        /// Postfix patch for Fika's ObservedPlayer.ManageAggressor
        /// This handles hitmarkers for damage dealt to observed (remote) players
        /// </summary>
        private static void FikaManageAggressorPostfix(Player __instance, DamageInfoStruct DamageInfo, EBodyPart bodyPart)
        {
            try
            {
                // Skip if no damage source
                if (DamageInfo.Player == null)
                    return;

                // Get the actual player who dealt damage using Fika's pattern
                var gameWorld = Singleton<GameWorld>.Instance;
                if (gameWorld == null)
                    return;

                var aggressorPlayer = gameWorld.GetAlivePlayerByProfileID(DamageInfo.Player.iPlayer.ProfileId);
                if (aggressorPlayer == null)
                    return;

                // Only show hitmarkers for damage WE dealt
                if (!aggressorPlayer.IsYourPlayer)
                    return;

                // Get the health controller and show hitmarker
                var healthController = __instance.HealthController;

                BaseApplyDamageInfo(DamageInfo, bodyPart, healthController);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GamePanelHUDHit] FikaManageAggressorPostfix error: {ex.Message}");
            }
        }

        /// <summary>
        /// Check if Fika is detected
        /// </summary>
        internal static bool IsFikaDetected => _fikaDetected;
    }
}

#endif
