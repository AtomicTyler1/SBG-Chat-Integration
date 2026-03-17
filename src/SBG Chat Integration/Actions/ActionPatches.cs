using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;

namespace SBG_Chat_Integration.Actions;

[HarmonyPatch]
public static class ActionPatches
{
    public static bool canMove = true;
    public static bool invertedControls = false;
    public static bool superSlow = false;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerGolfer), nameof(PlayerGolfer.CanMove))]
    public static bool OverrideMove(PlayerGolfer __instance, ref bool __result)
    {
        if (__instance.isLocalPlayer)
        {
            if (canMove)
            {
                return true;
            }
            __result = false;
            return false;
        }
        return true;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.ApplyMovement))]
    public static void InvertMovementPrefix(PlayerMovement __instance)
    {
        if (__instance.isLocalPlayer && invertedControls)
        {
            __instance.worldMoveVector3d *= -1f;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(GolfCartInfo), nameof(GolfCartInfo.ServerEnter))]
    public static bool RestrictAccess(GolfCartInfo __instance, PlayerInfo newPassenger)
    {
        if (newPassenger.isLocalPlayer)
        {
            return canMove;
        }
        return true;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PlayerMovement), nameof(PlayerMovement.UpdateMovementSpeed))]
    public static void ApplySuperSlow(PlayerMovement __instance)
    {
        if (__instance.isLocalPlayer && superSlow)
        {
            __instance.speed *= 0.5f;
        }
    }
}