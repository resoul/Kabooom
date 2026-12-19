using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class FreeForAllController : IDisposable
{
    readonly MatchStats stats;
    readonly Dictionary<Guid, PlayerIdentity> alive = new Dictionary<Guid, PlayerIdentity>();
    readonly List<Guid> rosterOrder = new List<Guid>();
    readonly List<Guid> gasDeaths = new List<Guid>();

    public Guid? HumanId { get; }
    public ZoneController Zone { get; }
    public int ParticipantCount => stats.Participants.Count;
    public int AliveCount => alive.Count;
    public double? FinalDuelStartedAt { get; private set; }
    public MatchResult Result => stats.Result;
    public MatchParticipantStats HumanElimination =>
        HumanId.HasValue ? stats.GetElimination(HumanId.Value) : null;
    public PlayerIdentity SpectateTarget { get; private set; }

    internal FreeForAllController(MatchStats stats, PlayerIdentity[] fighters, ZoneController zone)
    {
        this.stats = stats;
        Zone = zone;

        foreach (PlayerIdentity fighter in fighters)
        {
            alive.Add(fighter.FighterId, fighter);
            rosterOrder.Add(fighter.FighterId);
            if (!fighter.isBot) HumanId = fighter.FighterId;
        }

        stats.FighterKilled += OnKilled;
        if (zone != null) zone.DamageTickFinished += ResolveGasDeaths;
    }

    void OnKilled(PlayerIdentity victim, PlayerIdentity killer)
    {
        if (victim == null || !alive.Remove(victim.FighterId)) return;

        if (Zone != null && Zone.ApplyingDamageTick)
        {
            gasDeaths.Add(victim.FighterId);
            return;
        }

        stats.RecordElimination(victim.FighterId, AliveCount + 1);
        UpdateAfterElimination(killer, AliveCount + 1);
    }

    void ResolveGasDeaths()
    {
        if (gasDeaths.Count == 0) return;

        int place = AliveCount + 1;
        int previousAlive = AliveCount + gasDeaths.Count;
        foreach (Guid id in gasDeaths)
            stats.RecordElimination(id, place);

        gasDeaths.Clear();
        UpdateAfterElimination(null, previousAlive);
    }

    void UpdateAfterElimination(PlayerIdentity preferred, int previousAlive)
    {
        if (previousAlive >= 3 && AliveCount == 2)
            FinalDuelStartedAt ??= Time.timeAsDouble;

        if (AliveCount <= 1)
        {
            PlayerIdentity winner = FirstSurvivor();
            stats.FinishFreeForAll(winner != null ? winner.FighterId : (Guid?)null);
            SpectateTarget = null;
            StopListening();
            Time.timeScale = 0f;
            return;
        }

        if (HumanElimination == null) return;
        if (SpectateTarget != null && alive.ContainsKey(SpectateTarget.FighterId)) return;

        SpectateTarget = preferred != null && alive.ContainsKey(preferred.FighterId)
            ? preferred
            : FirstSurvivor();
    }

    PlayerIdentity FirstSurvivor()
    {
        foreach (Guid id in rosterOrder)
            if (alive.TryGetValue(id, out PlayerIdentity fighter) && fighter != null) return fighter;

        return null;
    }

    public void CycleSpectateTarget(bool forward)
    {
        if (Result != null || HumanElimination == null || AliveCount < 2) return;

        int index = SpectateTarget != null ? rosterOrder.IndexOf(SpectateTarget.FighterId) : -1;
        if (index < 0)
        {
            SpectateTarget = FirstSurvivor();
            return;
        }

        int step = forward ? 1 : -1;
        for (int i = 0; i < rosterOrder.Count; i++)
        {
            index = (index + step + rosterOrder.Count) % rosterOrder.Count;
            if (!alive.TryGetValue(rosterOrder[index], out PlayerIdentity fighter) || fighter == null) continue;

            SpectateTarget = fighter;
            return;
        }
    }

    void StopListening()
    {
        stats.FighterKilled -= OnKilled;
        if (Zone != null) Zone.DamageTickFinished -= ResolveGasDeaths;
    }

    public void Dispose()
    {
        StopListening();
        alive.Clear();
        rosterOrder.Clear();
        gasDeaths.Clear();
        FinalDuelStartedAt = null;
        SpectateTarget = null;
    }
}
