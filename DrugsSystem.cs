using Meitou.Data.Gameplay.Bodies;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;

namespace DrugsAndAlcohol;

/// <summary>
/// One per world. Applies drugs on use, scales attack speed and science XP, and runs the optional addiction system.
/// </summary>
public sealed class DrugsSystem : ITickSystem, IStateHashed, IModSaveData, ICombatSpeedFilter, IExperienceFilter
{
    const byte SaveVersion = 1;
    const double WithdrawalRefreshHours = 2; // re-applied every hour, so it expires on its own if addiction is turned off

    readonly DrugsSettings _settings;

    // Addiction state: dependence 0-100 per character, keyed by lasting id (CharacterId changes every load).
    readonly Dictionary<LastingId, float> _dependence = [];
    double _hourClock; // fraction of a game hour since the last addiction update

    public DrugsSystem(DrugsSettings settings) => _settings = settings;

    // ---------------- Item use (serial; called from the AddItemUse handler) ----------------

    public bool Use(ItemUse use, Drug drug)
    {
        var world = use.World;
        if (!world.Characters.TryResolveNext(use.User, out int slot) || world.Characters.Cold(slot) is not { } cold)
            return false;

        if (IsSkeleton(cold))
        {
            world.Post(drug.SkeletonMessage);
            return true; // click handled; item stays in the inventory
        }

        if (!use.Inventory.RemoveOne(use.Item)) return true;

        if (drug.IsAlcohol)
        {
            // One drink state at a time: a new drink replaces the previous one.
            foreach (var other in Drugs.Alcohol)
                if (other != drug) other.Effect.Remove(world, use.User);
        }

        drug.Effect.Apply(world, use.User, drug.Hours);

        if (drug.IsAlcohol && _settings.Addiction)
            Drank(world, use.User, drug);

        return true;
    }

    static bool IsSkeleton(CharacterCold cold) =>
        cold.Race is { } race && (race.IsRobot || race.Name.Contains("Skeleton", StringComparison.OrdinalIgnoreCase));

    // ---------------- Addiction ----------------

    void Drank(World world, CharacterId who, Drug drug)
    {
        var id = world.LastingIds.GetOrGive(who);
        float d = Math.Min(100f, _dependence.GetValueOrDefault(id) + drug.Dependence);
        _dependence[id] = d;

        Drugs.Withdrawal.Remove(world, who);
        Drugs.Tolerance.Remove(world, who);
        int tier = Drugs.Tier(d);
        if (tier > 0) Drugs.Tolerance.Apply(world, who, drug.Hours, tier); // ends with the drink
    }

    public void SlowWorld(World world)
    {
        _hourClock += world.TickSeconds / World.SecondsPerGameHour;
        if (_hourClock < 1) return;
        _hourClock -= 1;
        HourlyAddiction(world);
    }

    void HourlyAddiction(World world)
    {
        if (_dependence.Count == 0) return;

        if (!_settings.Addiction)
        {
            // Setting turned off: forget everything; withdrawal (2 h) and tolerance expire on their own.
            _dependence.Clear();
            return;
        }

        float recovery = _settings.SoberRecovery;

        foreach (var id in _dependence.Keys.OrderBy(k => k.Value).ToArray()) // sorted: deterministic
        {
            var who = world.LastingIds.Find(id);
            if (who.IsNone) continue; // not in the world right now: timer paused

            bool drunk = Drugs.Alcohol.Any(a => a.Effect.On(world, who) is not null);
            float d = _dependence[id];
            if (!drunk) d = Math.Max(0f, d - recovery);

            if (d <= 0) _dependence.Remove(id);
            else _dependence[id] = d;

            int tier = Drugs.Tier(d);
            Drugs.Withdrawal.Remove(world, who);
            if (!drunk && tier > 0) Drugs.Withdrawal.Apply(world, who, WithdrawalRefreshHours, tier);
        }
    }

    // ---------------- Filters (run concurrently on any thread: read-only) ----------------

    public float Rate(World world, in CombatSpeedAsk ask)
    {
        if (ask.Kind is not (CombatSpeedKind.Attack or CombatSpeedKind.Block)) return ask.Rate;
        foreach (var a in Drugs.Alcohol)
            if (a.Effect.On(world, ask.Character) is not null) return ask.Rate * a.CombatSpeed;
        return ask.Rate;
    }

    public float Gain(World world, in ExperienceGain gain)
    {
        if (gain.Skill == StatsEnumerated.Science && Drugs.Hashish.Effect.On(world, gain.Character) is not null)
            return gain.Amount * Drugs.HashScienceXp;
        return gain.Amount;
    }

    // ---------------- Save / hash ----------------

    // write to save
    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        w.Write(SaveVersion);
        w.Write(_hourClock);
        w.Write(_dependence.Count);
        foreach (var (id, d) in _dependence.OrderBy(p => p.Key.Value))
        {
            w.Write(id.Value);
            w.Write(d);
        }
    }

    public void Read(Stream stream)
    {
        using var r = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        if (r.ReadByte() != SaveVersion) return;
        _hourClock = r.ReadDouble();
        int n = r.ReadInt32();
        _dependence.Clear();
        for (int i = 0; i < n; i++) _dependence[new LastingId(r.ReadUInt64())] = r.ReadSingle();
    }

    public void Hash(ref StateHasher h)
    {
        h.Add(_hourClock);
        h.Add(_dependence.Count);
        foreach (var (id, d) in _dependence.OrderBy(p => p.Key.Value))
        {
            h.Add(id.Value);
            h.Add(d);
        }
    }
}
