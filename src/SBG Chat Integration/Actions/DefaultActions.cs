using Mirror;
using Mono.Cecil.Cil;
using SBG_Chat_Integration.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace SBG_Chat_Integration.Actions;

public class DefaultActions
{
    public static void RegisterActions()
    {
        var forceball = new ChatAction
        {
            name = "Fling ball",
            onChoose = () =>
            {
                float explosionForce = 100f;
                float explosionRadius = 10f;

                float upwardsModifier = 1.0f;
                Vector3 randomDirection = UnityEngine.Random.onUnitSphere;
                Vector3 explosionPos = GameManager.LocalPlayerAsGolfer.ownBall.rigidbody.transform.position + (Vector3.down * 0.5f);

                GameManager.LocalPlayerAsGolfer.ownBall.rigidbody.AddExplosionForce(explosionForce, explosionPos, explosionRadius, upwardsModifier, ForceMode.Impulse);
                Plugin.Log.LogInfo("Chat triggered ball fling!");
            }
        };

        var nothing = new ChatAction
        {
            name = "Do nothing",
            onChoose = () =>
            {
                Plugin.Log.LogInfo("You got lucky...");
            }
        };

        var flingPlayer = new ChatAction
        {
            name = "Fling Player",
            onChoose = () =>
            {
                var rb = GameManager.LocalPlayerMovement.rigidbody;
                if (rb == null) return;

                float explosionForce = 9000f;
                float explosionRadius = 100f;
                float upwardsModifier = 1.0f;

                Vector3 explosionPos = rb.transform.position + (Vector3.down * 0.5f);

                rb.AddExplosionForce(explosionForce, explosionPos, explosionRadius, upwardsModifier, ForceMode.Impulse);

                Plugin.Log.LogInfo("BOOM! Player flung by chat.");
            }
        };

        var respawn = new ChatAction
        {
            name = "Respawn Player",
            onChoose = () =>
            {
                GameManager.LocalPlayerMovement.TryBeginRespawn(false);
            }
        };

        var golfCarts = new ChatAction
        {
            name = "Spawn 10 stacked golf carts",
            onChoose = () =>
            {
                if (!NetworkServer.active) return;

                var player = GameManager.LocalPlayerAsGolfer.PlayerInfo;
                var prefab = GameManager.GolfCartSettings.Prefab;

                for (int i = 0; i < 10; i++)
                {
                    float yOffset = i * 2.5f;
                    Vector3 spawnPos = player.transform.position + new Vector3(0, yOffset, 0);

                    var cart = UnityEngine.Object.Instantiate(
                        prefab,
                        spawnPos,
                        Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f));

                    if (i == 0)
                    {
                        cart.ServerReserveDriverSeatPreNetworkSpawn(player);
                        NetworkServer.Spawn(cart.gameObject);
                        cart.ServerReserveDriverSeatPostNetworkSpawn();
                        cart.ServerEnter(player);
                        Plugin.Log.LogInfo("Spawned base cart and seated player.");
                    }
                    else
                    {
                        NetworkServer.Spawn(cart.gameObject);
                        Plugin.Log.LogInfo($"Stacked cart {i + 1}/10 at height {spawnPos.y}");
                    }
                }
            }
        };

        var restartBall = new ChatAction
        {
            name = "Reset Ball",
            onChoose = () =>
            {
                GameManager.LocalPlayerAsGolfer.CmdRestartBall();
            }
        };

        var givestrokes = new ChatAction
        {
            name = "Give 5 Strokes",
            onChoose = () =>
            {
                for (int i = 0; i < 5; i++)
                {
                    CourseManager.AddPenaltyStroke(GameManager.LocalPlayerAsGolfer, false);
                }
            }
        };

        var forceDance = new ChatAction
        {
            name = "Dance for 5 seconds",
            onChoose = () =>
            {
                ChatAPI.instance.StartCoroutine(DanceSequence(5f));
            }
        };

        var invertedControls = new ChatAction
        {
            name = "10s of inverted movements",
            onChoose = () =>
            {
                ChatAPI.instance.StartCoroutine(InvertedControls(10f));
            }
        };

        var superSlow = new ChatAction
        {
            name = "2x Slower for 10 seconds",
            onChoose = () =>
            {
                ChatAPI.instance.StartCoroutine(SuperSlow(10f));
            }
        };

        ChatAPI.instance.RegisterNewAction(forceball);
        ChatAPI.instance.RegisterNewAction(nothing);
        ChatAPI.instance.RegisterNewAction(flingPlayer);
        ChatAPI.instance.RegisterNewAction(respawn);
        ChatAPI.instance.RegisterNewAction(golfCarts);
        ChatAPI.instance.RegisterNewAction(restartBall);
        ChatAPI.instance.RegisterNewAction(givestrokes);
        ChatAPI.instance.RegisterNewAction(forceDance);
        ChatAPI.instance.RegisterNewAction(invertedControls);
        ChatAPI.instance.RegisterNewAction(superSlow);
    }

    private static IEnumerator DanceSequence(float duration)
    {
        ActionPatches.canMove = false;
        var player = GameManager.LocalPlayerInfo;
        player.ExitGolfCart(GolfCartExitType.Default);

        player.SetEmoteBeingPlayed(Emote.VictoryDance);
        GameManager.LocalPlayerInventory.InformIsPlayingEmoteChanged();

        yield return new WaitForSeconds(duration);

        ActionPatches.canMove = true;

        player.SetEmoteBeingPlayed(Emote.None);
        GameManager.LocalPlayerInventory.InformIsPlayingEmoteChanged();
    }

    private static IEnumerator InvertedControls(float duration)
    {
        ActionPatches.invertedControls = true;
        Plugin.Log.LogInfo("Movement Inverted!");

        yield return new WaitForSeconds(duration);

        ActionPatches.invertedControls = false;
        Plugin.Log.LogInfo("Movement Restored.");
    }

    private static IEnumerator SuperSlow(float duration)
    {
        ActionPatches.superSlow = true;
        yield return new WaitForSeconds(duration);
        ActionPatches.superSlow = false;
    }
}