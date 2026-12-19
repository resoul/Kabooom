using System;
using System.Collections.Generic;

public enum MatchEndReason
{
    None,
    KillLimit,
    TimeUp,
    LastFighterStanding,
    NoSurvivors,
    OvertimeLead,
    OvertimeExpired
}

public sealed class MatchParticipant
{
    public Guid Id { get; }
    public int Team { get; }
    public string Hero { get; }
    public bool IsBot { get; }

    internal MatchParticipant(PlayerIdentity fighter)
    {
        Id = fighter.FighterId;
        Team = fighter.teamId;
        Hero = fighter.hero != null ? fighter.hero.heroName : null;
        IsBot = fighter.isBot;
    }
}

public sealed class MatchParticipantStats
{
    public MatchParticipant Participant { get; }
    public int Kills { get; }
    public int Deaths { get; }
    public int Damage { get; }
    public int Coins { get; }
    public double TimeInMatch { get; }
    public int? Place { get; }

    internal MatchParticipantStats(MatchParticipant participant, int kills, int deaths, int damage,
        int coins, double timeInMatch, int? place)
    {
        Participant = participant;
        Kills = kills;
        Deaths = deaths;
        Damage = damage;
        Coins = coins;
        TimeInMatch = timeInMatch;
        Place = place;
    }
}

public sealed class MatchResult
{
    public Guid MatchId { get; }
    public GameModeType Mode { get; }
    public string MapName { get; }
    public int Seed { get; }
    public MatchEndReason Reason { get; }
    public int? WinnerTeam { get; }
    public Guid? WinnerId { get; }
    public double Duration { get; }
    public IReadOnlyList<int> TeamScores { get; }
    public IReadOnlyList<MatchParticipantStats> Participants { get; }
    public IReadOnlyList<Guid> MostValuablePlayers { get; }

    internal MatchResult(MatchStats match, MatchEndReason reason, int? winnerTeam, Guid? winnerId,
        double duration, int[] scores, MatchParticipantStats[] participants)
    {
        MatchId = match.MatchId;
        Mode = match.Mode;
        MapName = match.MapName;
        Seed = match.Seed;
        Reason = reason;
        WinnerTeam = winnerTeam;
        WinnerId = winnerId;
        Duration = duration;
        TeamScores = Array.AsReadOnly(scores);
        Participants = Array.AsReadOnly(participants);
        MostValuablePlayers = Array.AsReadOnly(SelectMostValuablePlayers(participants, winnerTeam));
    }

    static Guid[] SelectMostValuablePlayers(MatchParticipantStats[] participants, int? winnerTeam)
    {
        if (!winnerTeam.HasValue) return Array.Empty<Guid>();

        var selected = new List<Guid>();
        MatchParticipantStats best = null;
        foreach (MatchParticipantStats candidate in participants)
        {
            if (candidate.Participant.Team != winnerTeam.Value) continue;

            int comparison = best == null ? 1 : ComparePerformance(candidate, best);
            if (comparison < 0) continue;
            if (comparison > 0)
            {
                best = candidate;
                selected.Clear();
            }
            selected.Add(candidate.Participant.Id);
        }
        return selected.ToArray();
    }

    static int ComparePerformance(MatchParticipantStats first, MatchParticipantStats second)
    {
        int kills = first.Kills.CompareTo(second.Kills);
        if (kills != 0) return kills;

        int damage = first.Damage.CompareTo(second.Damage);
        return damage != 0 ? damage : second.Deaths.CompareTo(first.Deaths);
    }
}
