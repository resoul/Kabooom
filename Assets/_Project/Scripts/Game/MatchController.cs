using UnityEngine;

public class MatchController : MonoBehaviour
{
    public enum State
    {
        Countdown,
        Playing,
        Overtime,
        Finished
    }

    public const int Draw = -1;
    const float FightDuration = 0.8f;
    const float MaxCountdownStep = 0.1f;

    public State Current { get; private set; }
    public MatchEndReason Reason { get; private set; }
    public int WinnerTeam { get; private set; }
    public float TimeLeft { get; private set; }
    public int KillGoal { get; private set; }
    public int CountdownNumber => Mathf.CeilToInt(countdownLeft);
    public bool FightBannerActive => fightTimer > 0f && Current == State.Playing;

    GameModeConfig config;
    MapManager map;
    MatchStats stats;
    int humanTeam;
    float countdownLeft;
    float fightTimer;
    float overtimeSeconds;
    double phaseEndsAt;

    GUIStyle scoreStyle;
    GUIStyle timerStyle;
    GUIStyle titleStyle;
    GUIStyle subtitleStyle;
    GUIStyle buttonStyle;
    GUIStyle countdownStyle;
    int styleHeight;

    public int Kills(int team)
    {
        return stats != null ? stats.TeamScore(team) : 0;
    }

    public void Begin(GameModeConfig modeConfig, MapManager mapManager, MatchStats matchStats)
    {
        config = modeConfig;
        map = mapManager;
        stats = matchStats;
        TimeLeft = config.TeamRegulationSeconds;
        KillGoal = config.TeamKillGoal;
        overtimeSeconds = config.TeamOvertimeSeconds;
        WinnerTeam = Draw;
        Reason = MatchEndReason.None;
        humanTeam = -1;
        fightTimer = 0f;
        countdownLeft = config.countdownSeconds;

        if (countdownLeft > 0f)
        {
            Current = State.Countdown;
            Time.timeScale = 0f;
        }
        else
        {
            StartPlaying();
        }

        enabled = true;
    }

    public void Stop()
    {
        stats = null;
        Time.timeScale = 1f;
        enabled = false;
    }

    void OnDestroy()
    {
        if (stats != null) Time.timeScale = 1f;
    }

    void Update()
    {
        if (fightTimer > 0f) fightTimer -= Mathf.Min(Time.unscaledDeltaTime, MaxCountdownStep);

        if (Current == State.Countdown) TickCountdown();
    }

    void LateUpdate()
    {
        if (stats == null || (Current != State.Playing && Current != State.Overtime)) return;

        // Resolve the score after this frame's physics and combat updates have run.
        TimeLeft = (float)System.Math.Max(0d, phaseEndsAt - Time.timeAsDouble);
        int leader = LeaderByKills();
        if (Current == State.Overtime)
        {
            if (leader != Draw) Finish(leader, MatchEndReason.OvertimeLead);
            else if (TimeLeft <= 0f) Finish(Draw, MatchEndReason.OvertimeExpired);
            return;
        }

        if (leader != Draw && Kills(leader) >= KillGoal)
        {
            Finish(leader, MatchEndReason.KillLimit);
        }
        else if (TimeLeft <= 0f)
        {
            if (leader == Draw && overtimeSeconds > 0f)
            {
                Current = State.Overtime;
                TimeLeft = overtimeSeconds;
                phaseEndsAt = Time.timeAsDouble + overtimeSeconds;
            }
            else
            {
                Finish(leader, MatchEndReason.TimeUp);
            }
        }
    }

    void TickCountdown()
    {
        if (MapManager.Loading || LoadingScreen.Blocking) return;

        countdownLeft -= Mathf.Min(Time.unscaledDeltaTime, MaxCountdownStep);
        if (countdownLeft > 0f) return;

        countdownLeft = 0f;
        fightTimer = FightDuration;
        StartPlaying();
    }

    void StartPlaying()
    {
        Current = State.Playing;
        phaseEndsAt = Time.timeAsDouble + TimeLeft;
        stats.Start();
        Time.timeScale = 1f;
    }

    int LeaderByKills()
    {
        int best = Draw;
        int bestKills = -1;
        bool tie = false;

        for (int team = 0; team < Mathf.Max(2, config.teamCount); team++)
        {
            int score = Kills(team);
            if (score > bestKills)
            {
                best = team;
                bestKills = score;
                tie = false;
            }
            else if (score == bestKills)
            {
                tie = true;
            }
        }
        return tie ? Draw : best;
    }

    void Finish(int winner, MatchEndReason reason)
    {
        if (Current != State.Playing && Current != State.Overtime) return;

        Current = State.Finished;
        WinnerTeam = winner;
        Reason = reason;
        stats.FinishTeamMatch(reason, winner == Draw ? (int?)null : winner);

        var spawner = FindAnyObjectByType<PlayerSpawner>();
        PlayerIdentity human = null;
        if (spawner != null && spawner.Human != null) spawner.Human.TryGetComponent(out human);
        humanTeam = human != null ? human.teamId : -1;

        Time.timeScale = 0f;
    }

    void Restart()
    {
        if (map != null) map.NewMatch(map.seed);
    }

    void OnGUI()
    {
        if (BattleUI.IsActive) return;
        if (config == null || stats == null) return;

        EnsureStyles();
        DrawHud();
        if (Current == State.Countdown) DrawCountdown();
        if (fightTimer > 0f && Current == State.Playing) DrawFight();
        if (Current == State.Finished) DrawResult();
    }

    void DrawHud()
    {
        float s = Screen.height / 720f;
        float boxW = 120f * s;
        float timerW = 130f * s;
        float h = 52f * s;
        float top = 12f * s;
        float left = (Screen.width - (boxW * 2f + timerW)) * 0.5f;

        var leftRect = new Rect(left, top, boxW, h);
        var timerRect = new Rect(left + boxW, top, timerW, h);
        var rightRect = new Rect(left + boxW + timerW, top, boxW, h);

        FillRect(leftRect, config.GetColor(0, config.teamCount));
        FillRect(timerRect, new Color(0f, 0f, 0f, 0.65f));
        FillRect(rightRect, config.GetColor(1, config.teamCount));

        string goal = Current == State.Overtime ? "" : "/" + KillGoal;
        GUI.Label(leftRect, Kills(0) + goal, scoreStyle);
        GUI.Label(rightRect, Kills(1) + goal, scoreStyle);

        int total = Mathf.CeilToInt(TimeLeft);
        string text = (total / 60).ToString("0") + ":" + (total % 60).ToString("00");
        Color previous = timerStyle.normal.textColor;
        timerStyle.normal.textColor = TimeLeft <= 30f ? new Color(1f, 0.35f, 0.3f) : Color.white;
        GUI.Label(timerRect, Current == State.Overtime ? "OT " + text : text, timerStyle);
        timerStyle.normal.textColor = previous;
    }

    void DrawCountdown()
    {
        float s = Screen.height / 720f;
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        int number = Mathf.CeilToInt(countdownLeft);
        float phase = number - countdownLeft;
        float scale = Mathf.Lerp(1.6f, 1f, Mathf.Clamp01(phase * 3f));
        float alpha = 1f - Mathf.InverseLerp(0.7f, 1f, phase);

        DrawBig(number.ToString(), 150f * s * scale, new Color(1f, 1f, 1f, alpha), cx, cy - 20f * s, s);

        GUI.Label(new Rect(cx - 400f * s, cy + 90f * s, 800f * s, 40f * s),
            "First to " + KillGoal + " kills", subtitleStyle);
    }

    void DrawFight()
    {
        float s = Screen.height / 720f;
        float elapsed = FightDuration - fightTimer;
        float scale = Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(elapsed * 4f));
        float alpha = 1f - Mathf.InverseLerp(0.5f, FightDuration, elapsed);

        DrawBig("FIGHT!", 110f * s * scale, new Color(1f, 0.75f, 0.2f, alpha),
            Screen.width * 0.5f, Screen.height * 0.5f - 20f * s, s);
    }

    void DrawBig(string text, float size, Color color, float cx, float cy, float s)
    {
        countdownStyle.fontSize = Mathf.RoundToInt(size);
        countdownStyle.normal.textColor = color;
        GUI.Label(new Rect(cx - 600f * s, cy - size * 0.75f, 1200f * s, size * 1.5f), text, countdownStyle);
    }

    void DrawResult()
    {
        float s = Screen.height / 720f;
        FillRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.65f));

        string title;
        if (WinnerTeam == Draw) title = "DRAW";
        else if (humanTeam >= 0) title = WinnerTeam == humanTeam ? "VICTORY" : "DEFEAT";
        else title = "TEAM " + (WinnerTeam + 1) + " WINS";

        string reason = UiModels.TeamEndDescription(Reason);
        string score = Kills(0) + "  :  " + Kills(1);

        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        GUI.Label(new Rect(cx - 400f * s, cy - 150f * s, 800f * s, 90f * s), title, titleStyle);
        GUI.Label(new Rect(cx - 400f * s, cy - 60f * s, 800f * s, 60f * s), score, titleStyle);
        GUI.Label(new Rect(cx - 400f * s, cy + 5f * s, 800f * s, 40f * s), reason, subtitleStyle);

        if (GUI.Button(new Rect(cx - 110f * s, cy + 70f * s, 220f * s, 56f * s), "Play again", buttonStyle))
            Restart();
    }

    static void FillRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    void EnsureStyles()
    {
        if (scoreStyle != null && styleHeight == Screen.height) return;

        styleHeight = Screen.height;
        float s = Screen.height / 720f;

        scoreStyle = Style(26f * s, FontStyle.Bold);
        timerStyle = Style(28f * s, FontStyle.Bold);
        titleStyle = Style(60f * s, FontStyle.Bold);
        subtitleStyle = Style(24f * s, FontStyle.Normal);
        countdownStyle = Style(100f * s, FontStyle.Bold);
        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.RoundToInt(24f * s),
            fontStyle = FontStyle.Bold
        };
    }

    static GUIStyle Style(float size, FontStyle fontStyle)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(size),
            fontStyle = fontStyle
        };
        style.normal.textColor = Color.white;
        return style;
    }
}
