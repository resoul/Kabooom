using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class MatchStats : IDisposable
{
    sealed class Entry
    {
        public MatchParticipant Participant { get; }
        public int Kills;
        public int Deaths;
        public int Damage;
        public int Coins;
        public MatchParticipantStats Elimination;

        public Entry(MatchParticipant participant)
        {
            Participant = participant;
        }

        public MatchParticipantStats Snapshot(double elapsed, int? place = null)
        {
            return new MatchParticipantStats(Participant, Kills, Deaths, Damage, Coins,
                Elimination?.TimeInMatch ?? elapsed, Elimination?.Place ?? place);
        }
    }

    readonly Dictionary<Guid, Entry> entries = new Dictionary<Guid, Entry>();
    readonly int[] teamScores;
    double? startedAt;

    public Guid MatchId { get; } = Guid.NewGuid();
    public GameModeType Mode { get; }
    public string MapName { get; }
    public int Seed { get; }
    public IReadOnlyList<MatchParticipant> Participants { get; }
    public MatchResult Result { get; private set; }

    internal event Action<PlayerIdentity, PlayerIdentity> FighterKilled;

    internal MatchStats(GameModeConfig config, int seed, PlayerIdentity[] fighters)
    {
        Mode = config.modeType;
        MapName = config.map != null ? config.map.name : null;
        Seed = seed;
        teamScores = Mode == GameModeType.TeamMatch ? new int[Mathf.Max(2, config.teamCount)] : Array.Empty<int>();

        var participants = new MatchParticipant[fighters.Length];
        for (int i = 0; i < fighters.Length; i++)
        {
            var participant = new MatchParticipant(fighters[i]);
            participants[i] = participant;
            entries.Add(participant.Id, new Entry(participant));
        }
        Participants = Array.AsReadOnly(participants);
    }

    internal void Start()
    {
        if (startedAt.HasValue || Result != null) return;

        startedAt = Time.timeAsDouble;
        Health.DamageApplied += OnDamage;
        Health.Killed += OnKilled;
        CoinPickup.Collected += OnCoinCollected;
    }

    public int TeamScore(int team)
    {
        return team >= 0 && team < teamScores.Length ? teamScores[team] : 0;
    }

    public MatchParticipantStats GetElimination(Guid participantId)
    {
        return entries.TryGetValue(participantId, out Entry entry) ? entry.Elimination : null;
    }

    internal void FinishTeamMatch(MatchEndReason reason, int? winnerTeam)
    {
        Finish(reason, winnerTeam, null);
    }

    internal void RecordElimination(Guid participantId, int place)
    {
        Entry entry = entries[participantId];
        entry.Elimination ??= entry.Snapshot(Elapsed, place);
    }

    internal void FinishFreeForAll(Guid? winnerId)
    {
        Finish(winnerId.HasValue ? MatchEndReason.LastFighterStanding : MatchEndReason.NoSurvivors,
            null, winnerId);
    }

    void Finish(MatchEndReason reason, int? winnerTeam, Guid? winnerId)
    {
        if (Result != null || !startedAt.HasValue) return;

        double elapsed = Elapsed;
        var snapshots = new MatchParticipantStats[Participants.Count];
        for (int i = 0; i < Participants.Count; i++)
        {
            Guid id = Participants[i].Id;
            snapshots[i] = entries[id].Snapshot(elapsed, id == winnerId ? 1 : (int?)null);
        }

        Result = new MatchResult(this, reason, winnerTeam, winnerId, elapsed, (int[])teamScores.Clone(), snapshots);
        Dispose();
    }

    double Elapsed => Time.timeAsDouble - startedAt.GetValueOrDefault();

    bool TryGetEntry(PlayerIdentity fighter, out Entry entry)
    {
        entry = null;
        // Projectiles retain this managed identity even after Unity destroys the fighter.
        return !ReferenceEquals(fighter, null) && entries.TryGetValue(fighter.FighterId, out entry);
    }

    void OnDamage(PlayerIdentity victim, PlayerIdentity attacker, int hpLost)
    {
        if (TryGetEntry(victim, out Entry target) && TryGetEntry(attacker, out Entry source)
            && source.Participant.Team != target.Participant.Team)
            source.Damage += hpLost;
    }

    void OnKilled(PlayerIdentity victim, PlayerIdentity killer)
    {
        if (!TryGetEntry(victim, out Entry target) || target.Elimination != null) return;

        target.Deaths++;
        if (TryGetEntry(killer, out Entry source) && source.Participant.Team != target.Participant.Team)
        {
            source.Kills++;
            int team = source.Participant.Team;
            if (team >= 0 && team < teamScores.Length)
                teamScores[team]++;
        }

        FighterKilled?.Invoke(victim, killer);
    }

    void OnCoinCollected(PlayerIdentity fighter, int healAmount, float superBonus)
    {
        if (TryGetEntry(fighter, out Entry entry) && entry.Elimination == null)
            entry.Coins++;
    }

    public void Dispose()
    {
        Health.DamageApplied -= OnDamage;
        Health.Killed -= OnKilled;
        CoinPickup.Collected -= OnCoinCollected;
        FighterKilled = null;
    }
}
