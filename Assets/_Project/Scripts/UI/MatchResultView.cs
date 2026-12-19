using System;
using System.Linq;
using UnityEngine.UIElements;

public class MatchResultView
{
    readonly VisualElement root;
    readonly ScrollView content;
    readonly VisualElement teamResult;
    readonly VisualElement teamRows;
    readonly VisualElement survivalResult;
    readonly VisualElement personalResult;
    readonly Label title;
    readonly Label reason;
    readonly Label mapInfo;
    readonly Label scoreBlue;
    readonly Label scoreRed;
    readonly Label mvpInfo;
    readonly Label winnerInfo;
    readonly Label survivalPlace;
    readonly Label heroInfo;
    readonly Label survivalKills;
    readonly Label survivalDamage;
    readonly Label survivalTime;
    readonly Label survivalCoins;
    readonly Button watchButton;

    public event Action LobbyClicked;
    public event Action ReplayClicked;
    public event Action WatchClicked;

    public MatchResultView(VisualElement container)
    {
        root = container.Q<VisualElement>("root");
        content = root.Q<ScrollView>("result-content");
        teamResult = root.Q("team-result");
        teamRows = root.Q("team-player-rows");
        survivalResult = root.Q("survival-result");
        personalResult = root.Q("personal-result");
        title = root.Q<Label>("title");
        reason = root.Q<Label>("reason");
        mapInfo = root.Q<Label>("map-info");
        scoreBlue = root.Q<Label>("score-blue");
        scoreRed = root.Q<Label>("score-red");
        mvpInfo = root.Q<Label>("mvp-info");
        winnerInfo = root.Q<Label>("winner-info");
        survivalPlace = root.Q<Label>("survival-place");
        heroInfo = root.Q<Label>("hero-info");
        survivalKills = root.Q<Label>("survival-kills");
        survivalDamage = root.Q<Label>("survival-damage");
        survivalTime = root.Q<Label>("survival-time");
        survivalCoins = root.Q<Label>("survival-coins");
        watchButton = root.Q<Button>("watch-btn");

        root.Q<Button>("lobby-btn").clicked += () => LobbyClicked?.Invoke();
        root.Q<Button>("replay-btn").clicked += () => ReplayClicked?.Invoke();
        watchButton.clicked += () => WatchClicked?.Invoke();
        SetVisible(false);
    }

    public void SetVisible(bool visible)
    {
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    public void ShowTeamResult(MatchResult match)
    {
        MatchParticipant human = match.Participants.FirstOrDefault(row => !row.Participant.IsBot)?.Participant;
        int leftTeam = human?.Team ?? 0;
        int rightTeam = leftTeam == 0 ? 1 : 0;
        string outcome = !match.WinnerTeam.HasValue ? "DRAW"
            : human == null ? $"TEAM {match.WinnerTeam.Value + 1} WINS"
            : match.WinnerTeam == leftTeam ? "VICTORY" : "DEFEAT";

        SetHeading(outcome, UiModels.TeamEndDescription(match.Reason),
            "3v3", match.MapName, true, false);
        scoreBlue.text = match.TeamScores[leftTeam].ToString();
        scoreRed.text = match.TeamScores[rightTeam].ToString();

        mvpInfo.text = "SHARED MVP";
        mvpInfo.style.display = match.MostValuablePlayers.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
        teamRows.Clear();
        foreach (MatchParticipantStats player in match.Participants.OrderBy(row => row.Participant.Team != leftTeam))
        {
            var row = new VisualElement();
            row.AddToClassList("result__table-row");
            bool isMvp = match.MostValuablePlayers.Contains(player.Participant.Id);
            row.EnableInClassList("result__table-row--mvp", isMvp);
            string name = FighterName(player.Participant);
            AddCell(row, isMvp ? name + " · MVP" : name, "result__fighter");
            AddCell(row, human == null ? (player.Participant.Team + 1).ToString()
                : player.Participant.Team == leftTeam ? "YOUR TEAM" : "ENEMY", "result__team");
            AddCell(row, player.Kills.ToString(), "result__stat");
            AddCell(row, player.Deaths.ToString(), "result__stat");
            AddCell(row, player.Damage.ToString("N0"), "result__stat");
            teamRows.Add(row);
        }
    }

    public void ShowElimination(MatchParticipantStats personal, int participants, string mapName)
    {
        SetHeading("SURVIVAL", "Eliminated", "FFA", mapName, false, true);
        SetSurvivalDetails(personal, participants, null);
    }

    public void ShowSurvivalResult(MatchResult match, MatchParticipantStats elimination)
    {
        MatchParticipantStats human = match.Participants.FirstOrDefault(row => !row.Participant.IsBot);
        MatchParticipant winner = match.Participants.FirstOrDefault(row => row.Participant.Id == match.WinnerId)?.Participant;
        bool draw = match.Reason == MatchEndReason.NoSurvivors;
        string outcome = draw ? "DRAW" : human == null ? "SURVIVAL"
            : winner?.Id == human.Participant.Id ? "VICTORY" : "DEFEAT";
        SetHeading(outcome, draw ? "No survivors" : "Last fighter standing", "FFA", match.MapName, false, false);
        SetSurvivalDetails(elimination ?? human, match.Participants.Count,
            winner != null ? $"WINNER · {FighterName(winner)}" : null);
    }

    void SetHeading(string outcome, string reasonText, string mode, string mapName, bool team, bool canWatch)
    {
        title.text = outcome;
        title.EnableInClassList("result__title--victory", outcome == "VICTORY");
        title.EnableInClassList("result__title--defeat", outcome == "DEFEAT");
        reason.text = reasonText;
        mapInfo.text = string.IsNullOrEmpty(mapName) ? mode : mode + " · " + mapName;
        teamResult.style.display = team ? DisplayStyle.Flex : DisplayStyle.None;
        survivalResult.style.display = team ? DisplayStyle.None : DisplayStyle.Flex;
        watchButton.style.display = canWatch ? DisplayStyle.Flex : DisplayStyle.None;
        SetVisible(true);
        content.scrollOffset = UnityEngine.Vector2.zero;
    }

    void SetSurvivalDetails(MatchParticipantStats personal, int participants, string winner)
    {
        winnerInfo.text = winner;
        winnerInfo.style.display = winner != null ? DisplayStyle.Flex : DisplayStyle.None;
        personalResult.style.display = personal != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (personal == null) return;

        survivalPlace.text = $"#{personal.Place} / {participants}";
        heroInfo.text = HeroName(personal.Participant);
        survivalKills.text = personal.Kills.ToString();
        survivalDamage.text = personal.Damage.ToString("N0");
        int seconds = (int)personal.TimeInMatch;
        survivalTime.text = $"{seconds / 60}:{seconds % 60:00}";
        survivalCoins.text = personal.Coins.ToString();
    }

    static string HeroName(MatchParticipant player) => player.Hero?.ToUpperInvariant() ?? "FIGHTER";

    static string FighterName(MatchParticipant player)
    {
        return player.IsBot ? HeroName(player) : $"YOU ({HeroName(player)})";
    }

    static void AddCell(VisualElement row, string text, string style)
    {
        var label = new Label(text);
        label.AddToClassList(style);
        row.Add(label);
    }
}
