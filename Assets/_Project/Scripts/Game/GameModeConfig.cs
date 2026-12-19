using UnityEngine;

public enum GameModeType
{
    TeamMatch,
    FreeForAll
}

[CreateAssetMenu(fileName = "GameModeConfig", menuName = "Boomer/Game Mode Config")]
public class GameModeConfig : ScriptableObject
{
    [Header("Mode")]
    public GameModeType modeType = GameModeType.TeamMatch;

    [Header("Map")]
    public MapDefinition map;

    [Header("Team Match")]
    public int teamCount = 2;
    public int playersPerTeam = 3;

    [Header("Match Rules (Team Match)")]
    public float matchDuration = 180f;
    public int killsToWin = 20;
    public int countdownSeconds = 3;
    [Tooltip("Use the 120-second, 12-kill playtest preset.")]
    public bool useFastTeamRules;
    [Range(0f, 30f)]
    [Tooltip("Overtime after a tied regulation clock. Zero disables overtime.")]
    public float overtimeSeconds;

    public float TeamRegulationSeconds => useFastTeamRules ? 120f : matchDuration;
    public int TeamKillGoal => useFastTeamRules ? 12 : killsToWin;
    public float TeamOvertimeSeconds => Mathf.Clamp(overtimeSeconds, 0f, 30f);

    [Header("Free For All")]
    public int freeForAllPlayers = 10;

    [Header("Human Player")]
    [Tooltip("Index of the human-controlled fighter in spawn order. -1 = everyone is a bot.")]
    public int humanIndex = 0;

    [Header("Heroes")]
    [Tooltip("Optional hero assigned to the human player. Defaults to the first hero in Heroes.")]
    public HeroDefinition humanHero;
    [Tooltip("Pool of heroes used for bots (and fallback for human).")]
    public HeroDefinition[] heroes;

    [Header("Player")]
    public GameObject playerPrefab;
    public float playerHeight = 0.85f;
    public float playerRadius = 0.3f;

    [Header("Colors")]
    public Color[] teamColors =
    {
        new Color(0.90f, 0.15f, 0.20f),
        new Color(0.15f, 0.55f, 0.95f)
    };

    public Color GetColor(int teamId, int totalTeams)
    {
        if (modeType == GameModeType.TeamMatch && teamColors != null && teamColors.Length > 0)
            return teamColors[Mathf.Abs(teamId) % teamColors.Length];

        float hue = teamId / (float)Mathf.Max(1, totalTeams);
        return Color.HSVToRGB(hue, 0.7f, 0.95f);
    }
}
