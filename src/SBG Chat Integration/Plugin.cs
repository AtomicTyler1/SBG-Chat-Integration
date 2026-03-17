using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Lexone.UnityTwitchChat;
using SBG_Chat_Integration.Actions;
using SBG_Chat_Integration.UI;
using UnityEngine;

namespace SBG_Chat_Integration
{
    [BepInAutoPlugin]
    public partial class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log { get; private set; } = null!;

        private TwitchConnection connection;

        public static Harmony harmony = null!;

        public static ConfigEntry<int> showTimeBeforeVoting;
        public static ConfigEntry<int> votingTime;
        public static ConfigEntry<int> optionsToShow;
        public static ConfigEntry<int> minWaitTime;
        public static ConfigEntry<int> maxWaitTime;

        public static ConfigEntry<bool> peopleVoteMultipleTimes;
        public static ConfigEntry<string> guiPosition;

        public static ConfigEntry<string> twitchUsername;

        public static bool gotUIRefs = false;

        private void Awake()
        {
            Log = Logger;

            twitchUsername = Config.Bind("Setup", "Twitch Username", "your_twitch_handle", "The username that the mod will read chat from.");

            showTimeBeforeVoting = Config.Bind(
                "General", 
                "Show Time Before Voting", 
                5, 
                new ConfigDescription(
                    "(In Seconds): How long the options will wait on screen before stating to vote. Consider stream delay.",
                    new AcceptableValueRange<int>(5, 20)
                )
            );
            
            votingTime = Config.Bind(
                "General",
                "Voting Time",
                10,
                new ConfigDescription(
                    "(In Seconds): How long the mod will be tracking votes for.",
                    new AcceptableValueRange<int>(5, 30)
                )
            );

            optionsToShow = Config.Bind(
                "General",
                "Options to show",
                3,
                new ConfigDescription(
                    "How many options can be picked at once",
                    new AcceptableValueRange<int>(2, 5)
                )
            );

            minWaitTime = Config.Bind(
                "General",
                "Minimum Intermission",
                30,
                new ConfigDescription(
                    "The minimum time to wait after an event",
                    new AcceptableValueRange<int>(1, 300)
                )
            );

            maxWaitTime = Config.Bind(
                "General",
                "Maximum Intermission",
                60,
                new ConfigDescription(
                    "The maximum time to wait after an event",
                    new AcceptableValueRange<int>(1, 300)
                )
            );

            peopleVoteMultipleTimes = Config.Bind("General", "Can Vote Multiple Times", false, "If True people can vote for the same poll as many times as they want");

            guiPosition = Config.Bind(
                "General",
                "GUI Position",
                "Top-Right",
                new ConfigDescription(
                    "The position the voting UI will be in.",
                    new AcceptableValueList<string>("Top-Right", "Top-Middle", "Top-Left", "Middle-Left", "Middle-Right", "Bottom-Left", "Bottom-Middle", "Bottom-Right")
                )
            );

            if (maxWaitTime.Value < minWaitTime.Value)
            {
                Log.LogWarning("Max Wait Time was lower than Min. Adjusting Max to match Min.");
                maxWaitTime.Value = minWaitTime.Value;
            }

            harmony = new Harmony(Id);
            harmony.PatchAll();

            GameObject chatManager = new GameObject("ChatManager");
            chatManager.hideFlags = HideFlags.HideAndDontSave;
            ChatAPI chatApi = chatManager.AddComponent<ChatAPI>();
            GUIManager guiManager = chatManager.AddComponent<GUIManager>();

            if (twitchUsername.Value != "your_twitch_handle")
            {
                IRC ircComponent = chatManager.AddComponent<IRC>();
                ircComponent.showIRCDebug = false;

                ircComponent.username = "justinfan12345";
                ircComponent.oauth = "pass";
                ircComponent.channel = twitchUsername.Value;

                IRC.Instance.OnChatMessage += OnTwitchChatMessage;
                IRC.Instance.Connect();

                Log.LogInfo($"Attempting anonymous connect to {ircComponent.channel}...");
            }

            DontDestroyOnLoad(chatManager);

            DefaultActions.RegisterActions();
        }

        private void OnTwitchChatMessage(Chatter chatter)
        {
            Log.LogInfo($"{chatter.login}: {chatter.message}");
            if (!ChatAPI.countingVotes) return;
            if (ChatAPI.instance.chattersThatHaveVoted.Contains(chatter.login) && !peopleVoteMultipleTimes.Value) return;

            if (int.TryParse(chatter.message, out int voteValue))
            {
                ChatAPI.instance.AddVote(voteValue);
                if (!peopleVoteMultipleTimes.Value) ChatAPI.instance.chattersThatHaveVoted.Add(chatter.login);
            }
        }

        private void OnDisable()
        {
            IRC.Instance.Disconnect();
        }
    }

    [HarmonyPatch]
    public static class SBG_ChatIntegration_Patches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameManager), nameof(GameManager.RegisterPlayer))]
        public static void StartVoting(GameManager __instance, PlayerInfo playerInfo)
        {
            if (!playerInfo.isLocalPlayer) return;
            Plugin.Log.LogInfo("Passed checks...");
            ChatAPI.instance.StartRandomSelection();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MainMenu), nameof(MainMenu.Awake))]
        public static void StopVotes(MainMenu __instance)
        {
            ChatAPI.instance.ForceCancelSelection();
        }
    }
}
