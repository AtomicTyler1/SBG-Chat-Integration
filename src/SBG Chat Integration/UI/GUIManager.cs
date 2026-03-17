using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SBG_Chat_Integration.UI;

public class GUIManager : MonoBehaviour
{
    private static GUIManager instance;
    private static List<ChatAction> currentActions = new List<ChatAction>();
    private static Dictionary<int, int> currentVotes = new Dictionary<int, int>();
    private static float timerValue;
    private static bool isVotingOpen = false;
    private static bool isPreVoting = false;
    private static bool isShowingWinner = false;
    private static float totalVotes = 0;
    private static int winningOption = -1;

    private GUIStyle boxStyle;
    private GUIStyle titleStyle;
    private GUIStyle optionStyle;
    private GUIStyle timerStyle;
    private GUIStyle voteBarStyle;
    private GUIStyle percentageStyle;
    private GUIStyle winnerStyle;

    private Dictionary<int, float> targetPercentages = new Dictionary<int, float>();
    private Dictionary<int, float> currentPercentages = new Dictionary<int, float>();
    private Dictionary<int, Color> targetBarColors = new Dictionary<int, Color>();
    private Dictionary<int, Color> currentBarColors = new Dictionary<int, Color>();
    private float animationSpeed = 5f;

    private float fadeAlpha = 1f;
    private float fadeSpeed = 2f;
    private bool isFadingOut = false;

    private const float windowWidth = 320f;
    private float windowHeight = 0;
    private Rect windowRect;

    private static string currentPosition = "Top-Right";
    private Texture2D backgroundTexture;
    private Texture2D barBackgroundTexture;
    private Dictionary<Color, Texture2D> colorTextures = new Dictionary<Color, Texture2D>();

    private void Awake()
    {
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        UpdateWindowPosition(Plugin.guiPosition.Value);
        Plugin.guiPosition.SettingChanged += (sender, args) => UpdateWindowPosition(Plugin.guiPosition.Value);
    }

    private void Update()
    {
        if (isVotingOpen || isShowingWinner)
        {
            for (int i = 1; i <= currentActions.Count; i++)
            {
                if (!currentPercentages.ContainsKey(i)) currentPercentages[i] = 0;
                float targetPct = targetPercentages.ContainsKey(i) ? targetPercentages[i] : 0;
                currentPercentages[i] = Mathf.Lerp(currentPercentages[i], targetPct, Time.deltaTime * animationSpeed);

                if (!currentBarColors.ContainsKey(i)) currentBarColors[i] = Color.red;
                Color targetCol = targetBarColors.ContainsKey(i) ? targetBarColors[i] : Color.red;
                currentBarColors[i] = Color.Lerp(currentBarColors[i], targetCol, Time.deltaTime * animationSpeed);
            }
        }

        if (isFadingOut)
        {
            fadeAlpha = Mathf.MoveTowards(fadeAlpha, 0f, Time.deltaTime * fadeSpeed);
            if (fadeAlpha <= 0.001f)
            {
                fadeAlpha = 0f;
                isFadingOut = false;
                currentActions.Clear();
                currentVotes.Clear();
            }
        }
    }

    private void UpdateWindowPosition(string position)
    {
        currentPosition = position;
        windowHeight = CalculateWindowHeight();
        float x = 20f; float y = 20f;

        switch (position)
        {
            case "Top-Middle": x = (Screen.width - windowWidth) / 2f; break;
            case "Top-Right": x = Screen.width - windowWidth - 20f; break;
            case "Middle-Left": y = (Screen.height - windowHeight) / 2f; break;
            case "Middle-Right": x = Screen.width - windowWidth - 20f; y = (Screen.height - windowHeight) / 2f; break;
            case "Bottom-Left": y = Screen.height - windowHeight - 20f; break;
            case "Bottom-Middle": x = (Screen.width - windowWidth) / 2f; y = Screen.height - windowHeight - 20f; break;
            case "Bottom-Right": x = Screen.width - windowWidth - 20f; y = Screen.height - windowHeight - 20f; break;
        }
        windowRect = new Rect(x, y, windowWidth, windowHeight);
    }

    private float CalculateWindowHeight()
    {
        if (currentActions.Count == 0) return 0;
        float headerHeight = 85f;
        float footerHeight = isVotingOpen ? 30f : 0f;
        float optionBlockHeight = 78f;
        return headerHeight + footerHeight + (optionBlockHeight * currentActions.Count) + 20f;
    }

    private Texture2D GetColorTexture(Color color)
    {
        Color key = new Color(Mathf.Round(color.r * 100) / 100, Mathf.Round(color.g * 100) / 100, Mathf.Round(color.b * 100) / 100, color.a);
        if (colorTextures.TryGetValue(key, out Texture2D existing)) return existing;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, key);
        tex.Apply();
        colorTextures[key] = tex;
        return tex;
    }

    private void DrawTextWithOutline(Rect rect, string text, GUIStyle style, Color outColor, Color inColor, float thickness = 1f)
    {
        GUIStyle outlineStyle = new GUIStyle(style);
        outlineStyle.normal.textColor = outColor;
        Color originalColor = GUI.color;

        GUI.color = new Color(outColor.r, outColor.g, outColor.b, outColor.a * originalColor.a);

        Rect r = rect;
        r.x -= thickness; GUI.Label(r, text, outlineStyle);
        r.x += thickness * 2f; GUI.Label(r, text, outlineStyle);
        r.x -= thickness; r.y -= thickness; GUI.Label(r, text, outlineStyle);
        r.y += thickness * 2f; GUI.Label(r, text, outlineStyle);

        r.x -= thickness; r.y -= thickness * 2f; GUI.Label(r, text, outlineStyle);
        r.x += thickness * 2f; GUI.Label(r, text, outlineStyle);
        r.y += thickness * 2f; GUI.Label(r, text, outlineStyle);
        r.x -= thickness * 2f; GUI.Label(r, text, outlineStyle);

        GUI.color = originalColor;
        style.normal.textColor = inColor;
        GUI.Label(rect, text, style);
    }

    private void InitializeStyles()
    {
        if (boxStyle != null) return;
        backgroundTexture = GetColorTexture(new Color(0.05f, 0.05f, 0.05f, 0.9f));
        barBackgroundTexture = GetColorTexture(new Color(0.2f, 0.2f, 0.2f, 0.5f));

        boxStyle = new GUIStyle(GUI.skin.box) { normal = { background = backgroundTexture }, padding = new RectOffset(10, 10, 10, 10) };
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.84f, 0f) } };
        optionStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };
        winnerStyle = new GUIStyle(optionStyle) { fontStyle = FontStyle.Bold, normal = { textColor = Color.green } };
        timerStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        voteBarStyle = new GUIStyle(GUI.skin.box) { normal = { background = barBackgroundTexture } };
        percentageStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
    }

    private void OnGUI()
    {
        InitializeStyles();
        if (currentActions.Count == 0 || fadeAlpha <= 0.01f) return;

        windowHeight = CalculateWindowHeight();
        UpdateWindowPosition(currentPosition);

        GUI.color = new Color(1, 1, 1, fadeAlpha);
        GUI.Box(windowRect, "", boxStyle);

        GUILayout.BeginArea(new Rect(windowRect.x + 10, windowRect.y + 10, windowRect.width - 20, windowRect.height - 20));
        GUILayout.BeginVertical();

        string title = isShowingWinner ? "Winner!" : (isPreVoting ? "Upcoming Vote" : "Vote Now!");
        GUILayout.Label(title, titleStyle);

        if (!isShowingWinner)
        {
            timerStyle.normal.textColor = isPreVoting ? Color.gray : Color.green;
            GUILayout.Label(isPreVoting ? $"Starts in: {Mathf.CeilToInt(timerValue)}s" : $"{Mathf.CeilToInt(timerValue)}s remaining", timerStyle);
        }
        else GUILayout.Space(10);

        for (int i = 0; i < currentActions.Count; i++)
        {
            int num = i + 1;
            bool isWinner = isShowingWinner && num == winningOption;
            int votes = currentVotes.GetValueOrDefault(num, 0);
            float actualPct = totalVotes > 0 ? (votes / totalVotes) * 100f : 0f;

            targetPercentages[num] = actualPct;
            if (isWinner) targetBarColors[num] = Color.green;
            else targetBarColors[num] = Color.Lerp(Color.red, Color.cyan, actualPct / 100f);

            GUILayout.BeginVertical(boxStyle);
            GUILayout.BeginHorizontal();
            GUIStyle currentStyle = isWinner ? winnerStyle : optionStyle;
            if (isPreVoting) currentStyle.normal.textColor = new Color(1, 1, 1, 0.5f);

            GUILayout.Label($"[{num}] {currentActions[i].name}", currentStyle);
            if (!isPreVoting)
            {
                GUILayout.FlexibleSpace();
                GUILayout.Label(votes.ToString(), currentStyle);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);
            Rect barRect = GUILayoutUtility.GetRect(windowRect.width - 40, 20);
            GUI.Box(barRect, "", voteBarStyle);

            float animPct = currentPercentages.GetValueOrDefault(num, 0);
            if (animPct > 0)
            {
                float fillWidth = (animPct / 100f) * barRect.width;
                Color barCol = currentBarColors.GetValueOrDefault(num, Color.red);
                GUI.DrawTexture(new Rect(barRect.x, barRect.y, fillWidth, barRect.height), GetColorTexture(barCol));
            }

            if (!isPreVoting)
            {
                DrawTextWithOutline(barRect, $"{actualPct:F0}%", percentageStyle, Color.black, Color.white);
            }

            GUILayout.EndVertical();
        }

        if (isVotingOpen)
        {
            GUILayout.Space(5);
            GUILayout.Label("Type the number in chat", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 12, normal = { textColor = Color.gray } });
        }

        GUILayout.EndVertical();
        GUILayout.EndArea();
    }

    public static void CreateOptionsGUI(List<ChatAction> actions)
    {
        if (instance == null) instance = new GameObject("VoteGUI").AddComponent<GUIManager>();
        currentActions = actions;
        currentVotes.Clear();
        instance.targetPercentages.Clear();
        instance.currentPercentages.Clear();
        instance.targetBarColors.Clear();
        instance.currentBarColors.Clear();

        for (int i = 1; i <= actions.Count; i++)
        {
            currentVotes[i] = 0;
            instance.currentPercentages[i] = 0;
            instance.targetPercentages[i] = 0;
            instance.currentBarColors[i] = Color.red;
            instance.targetBarColors[i] = Color.red;
        }

        isPreVoting = true; isVotingOpen = false; isShowingWinner = false;
        instance.fadeAlpha = 1f; instance.isFadingOut = false;
        timerValue = Plugin.showTimeBeforeVoting.Value;
        totalVotes = 0; winningOption = -1;
    }

    public static void UpdateGUI(int target, int count)
    {
        if (currentVotes.ContainsKey(target))
        {
            currentVotes[target] = count;
            totalVotes = currentVotes.Values.Sum();
        }
    }

    public static void CancelGUI()
    {
        if (instance == null) return;

        instance.isFadingOut = true; 
    }

    public static void StartVotingPhase() { isPreVoting = false; isVotingOpen = true; timerValue = Plugin.votingTime.Value; }
    public static void ShowWinner(int num) { winningOption = num; isShowingWinner = true; isVotingOpen = false; instance.StartCoroutine(instance.FadeOutSequence(3f)); }
    private System.Collections.IEnumerator FadeOutSequence(float delay) { yield return new WaitForSeconds(delay); isFadingOut = true; }
    public static void UpdateTimer(float time) => timerValue = time;
}