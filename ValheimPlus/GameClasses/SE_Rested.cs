using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;
using ValheimPlus.Configurations;
using ValheimPlus.Utility;

namespace ValheimPlus.GameClasses
{
    [HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.UpdateTTL))]
    public static class Se_Rested_UpdateTtl_Patch
    {
        /// <summary>
        /// Updates the time per rested comfort level, and scales the whole duration.
        /// </summary>
        [UsedImplicitly]
        public static bool Prefix(SE_Rested __instance)
        {
            var config = Configuration.Current.Player;
            if (!config.IsEnabled) return true;
            __instance.m_TTLPerComfortLevel = config.restSecondsPerComfortLevel;

            // ReSharper disable once CompareOfFloatsByEqualityOperator exact default
            if (config.restDurationMultiplier == 0f) return true;

            // Vanilla's UpdateTTL with the result scaled. m_baseTTL comes from the prefab and can't
            // be scaled in place: UpdateTTL runs repeatedly on the same instance, so it would compound.
            var player = __instance.m_character as Player;
            if (player == null) return true;
            float ttl = __instance.m_baseTTL + (player.GetComfortLevel() - 1) * __instance.m_TTLPerComfortLevel;
            ttl = Helper.applyModifierValue(ttl, config.restDurationMultiplier);
            if (ttl > __instance.m_ttl - __instance.m_time)
            {
                __instance.m_ttl = ttl;
                __instance.m_time = 0f;
            }

            return false;
        }
    }

    /// <summary>
    /// Changes the radius in which pieces contribute to the rested bonus.
    /// </summary>
    [HarmonyPatch(typeof(SE_Rested), nameof(SE_Rested.GetNearbyComfortPieces))]
    public static class Se_Rested_GetNearbyComfortPieces_Transpiler
    {
        [UsedImplicitly]
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var config = Configuration.Current.Building;
            // ReSharper disable once CompareOfFloatsByEqualityOperator expecting exact constant
            if (!config.IsEnabled || config.pieceComfortRadius == 10f) return instructions;

            var il = instructions.ToList();
            for (int i = 0; i < il.Count; ++i)
            {
                if (il[i].opcode != OpCodes.Ldc_R4) continue;
                il[i].operand = Mathf.Clamp(config.pieceComfortRadius, 1f, 300f);
                return il;
            }

            PatchLog.Failed(
                nameof(Se_Rested_GetNearbyComfortPieces_Transpiler),
                "`Building.pieceComfortRadius` will not work.");
            return il;
        }
    }
}