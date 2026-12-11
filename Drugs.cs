using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation.Bodies;

namespace DrugsAndAlcohol;

/// <summary>One consumable: which vanilla item it is, how long it lasts, and the status effect it applies.</summary>
public sealed record Drug(
    string ItemName,          // vanilla ITEM record name (untranslated), resolved to a string id at startup
    double Hours,             // game hours the effect lasts
    bool IsAlcohol,
    float Dependence,         // addiction points added per use (alcohol only)
    float CombatSpeed,        // attack/block speed multiplier (1 = unchanged)
    string SkeletonMessage,
    StatusEffect Effect);

/// <summary>All status effects and drug definitions. Registered once in Initialize; shared by every world.</summary>
public static class Drugs
{
    // KO point in Meitou = -(10 + 89 x toughness / 100). There is no direct KO-point modifier, so
    // "-10 KO point" is done as +11.24 flat toughness (10 / 0.89), which moves the KO point exactly 10 lower.
    // Side effect: that toughness also counts for damage resistance.
    //const float ToughnessForTenKo = 10f / 0.89f;

    static StatusEffectTerm Add(StatsEnumerated s, float amount) => new(ModifierTarget.Of(s), ModifierOp.Add, amount);
    static StatusEffectTerm Mul(StatsEnumerated s, float factor) => new(ModifierTarget.Of(s), ModifierOp.Multiply, factor);
    static StatusEffectTerm Mul(BodyNumber n, float factor) => new(ModifierTarget.Of(n), ModifierOp.Multiply, factor);

    public static readonly Drug Grog = new(
        "Grog",
        4,
        true,
        10,
        0.95f,
        "Skeletons can't drink",
        new StatusEffect("DrugsAndAlcohol.grog", "Tipsy (Grog)")
        {
            Description = "+2 attack, +4 martial arts, -2 defence, -4 dodge, harder to knock out. Slower and clumsier.",
            Tone = StatusEffectTone.Neutral,
            Stacking = StatusEffectStacking.Refresh,
            Terms =
            [
                Add(StatsEnumerated.MeleeAttack, 2), Add(StatsEnumerated.MeleeDefence, -2),
                Add(StatsEnumerated.MartialArts, 4), Add(StatsEnumerated.Dodge, -4),
                Mul(StatsEnumerated.Strength, 1.05f), Mul(StatsEnumerated.Toughness, 1.05f),
                Mul(StatsEnumerated.Dexterity, 0.95f), Mul(StatsEnumerated.Perception, 0.95f),
                //Add(StatsEnumerated.Toughness, ToughnessForTenKo),
            ],
        });

    public static readonly Drug Sake = new(
        "Sake",
        6,
        true,
        15,
        0.9f,
        "Skeletons can't drink",
        new StatusEffect("DrugsAndAlcohol.sake", "Drunk (Sake)")
        {
            Description = "+3 attack, +7 martial arts, -3 defence, -7 dodge. Slower and clumsier.",
            Tone = StatusEffectTone.Neutral,
            Stacking = StatusEffectStacking.Refresh,
            Terms =
            [
                Add(StatsEnumerated.MeleeAttack, 3), Add(StatsEnumerated.MeleeDefence, -3),
                Add(StatsEnumerated.MartialArts, 7), Add(StatsEnumerated.Dodge, -7),
                Mul(StatsEnumerated.Strength, 1.05f), Mul(StatsEnumerated.Toughness, 1.1f),
                Mul(StatsEnumerated.Dexterity, 0.9f), Mul(StatsEnumerated.Perception, 0.9f),
            ],
        });

    public static readonly Drug CactusRum = new(
        "Cactus Rum",
        8,
        true,
        25,
        0.8f,
        "Skeletons can't drink",
        new StatusEffect("DrugsAndAlcohol.rum", "Hammered (Rum)")
        {
            Description = "+7 attack, +10 martial arts, -7 defence, -10 dodge. Much slower and clumsier.",
            Tone = StatusEffectTone.Neutral,
            Stacking = StatusEffectStacking.Refresh,
            Terms =
            [
                Add(StatsEnumerated.MeleeAttack, 7), Add(StatsEnumerated.MeleeDefence, -7),
                Add(StatsEnumerated.MartialArts, 10), Add(StatsEnumerated.Dodge, -10),
                Mul(StatsEnumerated.Strength, 1.2f), Mul(StatsEnumerated.Toughness, 1.2f),
                Mul(StatsEnumerated.Dexterity, 0.8f), Mul(StatsEnumerated.Perception, 0.8f),
            ],
        });

    public static readonly Drug Bloodrum = new(
        "Bloodrum",
        10,
        true,
        25,
        0.8f,
        "Skeletons can't drink",
        new StatusEffect("DrugsAndAlcohol.bloodrum", "Hammered (Rum)")
        {
            Description = "+10 attack, +15 martial arts, -20 defence, -15 dodge. x2 hunger.",
            Tone = StatusEffectTone.Neutral,
            Stacking = StatusEffectStacking.Refresh,
            Terms =
            [
                Add(StatsEnumerated.MeleeAttack, 10), Add(StatsEnumerated.MeleeDefence, -7),
                Add(StatsEnumerated.MartialArts, 10), Add(StatsEnumerated.Dodge, -10),
                Mul(StatsEnumerated.Strength, 1.2f), Mul(StatsEnumerated.Toughness, 1.2f),
                Mul(StatsEnumerated.Dexterity, 0.8f), Mul(StatsEnumerated.Perception, 0.8f),
            ],
        });

    // Hashish has no duration in the spec; 6 hours is a placeholder.
    public static readonly Drug Hashish = new(
        "Hashish",
        6,
        false,
        0,
        1f,
        "Skeletons can't smoke hash",
        new StatusEffect("DrugsAndAlcohol.hash", "High (Hashish)")
        {
            Description = "x1.5 science, x1.3 dodge, x0.7 martial arts. Hungrier.",
            Tone = StatusEffectTone.Neutral,
            Stacking = StatusEffectStacking.Refresh,
            Terms =
            [
                Mul(BodyNumber.HungerRate, 2f),
                Mul(StatsEnumerated.Science, 1.3f),
                Mul(StatsEnumerated.Dodge, 1.3f),
                Mul(StatsEnumerated.MartialArts, 0.7f),
                // Science XP x1.3 is applied in DrugsSystem.Gain (IExperienceFilter).
            ],
        });

    public static readonly Drug[] All = [Grog, Sake, CactusRum, Hashish];
    public static readonly Drug[] Alcohol = [Grog, Sake, CactusRum, Bloodrum];

    public const float HashScienceXp = 1.7f;

    // ---- Addiction (optional setting) ----

    /// <summary>While drunk and addicted: per stack, offsets the drink's penalties and adds to its bonuses.</summary>
    public static readonly StatusEffect Tolerance = new("DrugsAndAlcohol.tolerance", "Seasoned drinker")
    {
        Description = "Used to the drink: fewer penalties, bigger bonuses. Stronger the deeper the addiction.",
        Tone = StatusEffectTone.Good,
        Stacking = StatusEffectStacking.Stack,
        MaxStacks = 3,
        Terms =
        [
            Add(StatsEnumerated.MeleeAttack, 1), Add(StatsEnumerated.MartialArts, 2),
            Add(StatsEnumerated.MeleeDefence, 1), Add(StatsEnumerated.Dodge, 2),
            Mul(StatsEnumerated.Strength, 1.02f), Mul(StatsEnumerated.Dexterity, 1.03f),
            Mul(StatsEnumerated.Perception, 1.03f),
        ],
    };

    /// <summary>While sober and addicted: per stack, a hard penalty. Multiplies compound per stack.</summary>
    public static readonly StatusEffect Withdrawal = new("DrugsAndAlcohol.withdrawal", "Alcohol withdrawal")
    {
        Description = "Shaking and sick for want of a drink. Wears off with time, or drink to ease it.",
        Tone = StatusEffectTone.Bad,
        Stacking = StatusEffectStacking.Stack,
        MaxStacks = 3,
        Terms =
        [
            Add(StatsEnumerated.MeleeAttack, -4), Add(StatsEnumerated.MeleeDefence, -4),
            Add(StatsEnumerated.MartialArts, -4), Add(StatsEnumerated.Dodge, -4),
            Mul(StatsEnumerated.Strength, 0.92f), Mul(StatsEnumerated.Toughness, 0.92f),
            Mul(StatsEnumerated.Dexterity, 0.92f), Mul(StatsEnumerated.Perception, 0.92f),
            Mul(StatsEnumerated.Science, 0.9f),
        ],
    };

    /// <summary>Addiction tier 0-3 from dependence 0-100.</summary>
    public static int Tier(float dependence) => dependence >= 75 ? 3 : dependence >= 50 ? 2 : dependence >= 25 ? 1 : 0;
}
