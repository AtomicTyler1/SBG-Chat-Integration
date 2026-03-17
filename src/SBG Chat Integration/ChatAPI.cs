using SBG_Chat_Integration.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace SBG_Chat_Integration;

public class ChatAPI : MonoBehaviour
{
    public static ChatAPI instance;
    private static List<ChatAction> allActions = new List<ChatAction>();

    public static Dictionary<int, int> votes = new Dictionary<int, int>();
    public static Dictionary<int, ChatAction> currentOptions = new Dictionary<int, ChatAction>();

    public List<string> chattersThatHaveVoted = new List<string>();

    public static bool countingVotes = false;
    private Coroutine currentVoteCoroutine;

    private void Awake() => instance = this;

    public void RegisterNewAction(ChatAction chatAction)
    {
        if (string.IsNullOrEmpty(chatAction.name))
        {
            Plugin.Log.LogError("The ChatAction must have a name!");
            return;
        }

        if (chatAction.onChoose == null)
        {
            Plugin.Log.LogError($"ChatAction: {chatAction.name} must have an onChoose event!");
            return;
        }

        if (allActions.Contains(chatAction)) return;

        allActions.Add(chatAction);
    }

    public void ForceCancelSelection()
    {
        StopAllCoroutines();
        votes.Clear();
        currentOptions.Clear();
        countingVotes = false;
        chattersThatHaveVoted.Clear();
        GUIManager.CancelGUI();
    }

    public void StartRandomSelection()
    {
        if (allActions.Count == 0)
        {
            Plugin.Log.LogError("Cannot start voting: No actions registered!");
            return;
        }

        if (currentVoteCoroutine != null) StopCoroutine(currentVoteCoroutine);

        currentVoteCoroutine = StartCoroutine(VotingRoutine());
    }

    private IEnumerator VotingRoutine()
    {
        votes.Clear();
        currentOptions.Clear();
        countingVotes = false;
        chattersThatHaveVoted.Clear();

        int wait = UnityEngine.Random.Range(Plugin.minWaitTime.Value, Plugin.maxWaitTime.Value + 1);
        Plugin.Log.LogInfo($"Next vote in {wait} seconds.");
        yield return new WaitForSeconds(wait);

        int amountToPick = Mathf.Min(Plugin.optionsToShow.Value, allActions.Count);
        var pickedActions = allActions
            .OrderBy(x => UnityEngine.Random.value)
            .Take(amountToPick)
            .ToList();

        Plugin.Log.LogInfo("--- UPCOMING OPTIONS (Get Ready!) ---");
        for (int i = 0; i < pickedActions.Count; i++)
        {
            int optionNumber = i + 1;
            currentOptions.Add(optionNumber, pickedActions[i]);
            votes.Add(optionNumber, 0);
            Plugin.Log.LogInfo($"[{optionNumber}] {pickedActions[i].name}");
        }

        GUIManager.CreateOptionsGUI(pickedActions);

        float showTime = Plugin.showTimeBeforeVoting.Value;
        Plugin.Log.LogInfo($"Voting starts in {showTime} seconds...");

        while (showTime > 0)
        {
            GUIManager.UpdateTimer(showTime);
            showTime -= Time.deltaTime;
            yield return null;
        }

        GUIManager.StartVotingPhase();
        countingVotes = true;
        float timer = Plugin.votingTime.Value;
        Plugin.Log.LogInfo("VOTING OPEN! Type the number in chat!");

        while (timer > 0)
        {
            GUIManager.UpdateTimer(timer);

            timer -= Time.deltaTime;
            yield return null;
        }

        countingVotes = false;
        ProcessWinner();

        StartRandomSelection();
    }

    private void ProcessWinner()
    {
        if (votes.Count == 0) return;

        int winningIndex = votes.Aggregate((l, r) => l.Value > r.Value ? l : r).Key;
        int totalVotes = votes[winningIndex];

        ChatAction winner = currentOptions[winningIndex];

        Plugin.Log.LogInfo($"--- WINNER: {winner.name} with {totalVotes} votes! ---");

        GUIManager.ShowWinner(winningIndex);

        try
        {
            winner.onChoose?.Invoke();
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Error executing ChatAction {winner.name}: {e.Message}");
        }
    }

    public void AddVote(int vote)
    {
        if (!countingVotes) return;
        if (currentOptions.ContainsKey(vote))
        {
            votes[vote] += 1;
            GUIManager.UpdateGUI(vote, votes[vote]);
        }
    }
}