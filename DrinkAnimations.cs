using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Combat;
using Meitou.Modding;

namespace DrugsAndAlcohol;

/// <summary>
/// The mod's own animation clips (items/animations, copied from the Kenshi Animations library with tools/copy-clips.py, so there is no
/// dependency on it): an ANIMATION_FILE naming the clip files, linked to every race on the game's human skeletons, and one disabled
/// COMBAT_TECHNIQUE per clip, played as a mod combat move (disabled, so no fight ever picks it).
/// </summary>
public static class DrinkAnimations
{
    /// <summary>A character drinks standing up: raises a bottle, drinks, lowers it (8.87 s, played once).</summary>
    public const string DrinkClip = "drugs_stand_and_drink";
    public const float DrinkSeconds = 8.8667f;

    /// <summary>
    /// A drunk stagger in place (the library's Drunken Stagger, 4.97 s): a one-shot, not a seamless loop. Not played by the mod itself yet:
    /// see README "Animations" and <see cref="StaggerProgress"/>.
    /// </summary>
    public const string StaggerClip = "drugs_drunken_stagger";
    public const float StaggerSeconds = 4.9667f;

    // Record ids, as if from the mod's own .mod file (which stays empty: these are added in the data phase).
    const string FileName = "DrugsAndAlcohol.mod";
    public const string DrinkMove = "1-" + FileName, StaggerMove = "2-" + FileName, Animations = "3-" + FileName;

    // The clip files for male and female bodies; the game finds them by file name.
    const string MaleFile = @".\mods\DrugsAndAlcohol\items\animations\drugs_anims_male.skeleton",
        FemaleFile = @".\mods\DrugsAndAlcohol\items\animations\drugs_anims_female.skeleton";

    // Every mesh here (humans, shek, hivers, skeletons, fishmen) uses male_skeleton or female_skeleton, except the Hive Queen's.
    const string HumanoidMeshes = "data/character/meshes/", QueenMesh = "hive_queen.mesh";

    // Where any mod keeps bodies fitted onto the game's human skeletons (Kenshi Races' convention, read from the data only).
    const string FittedBodies = "/items/races/";

    /// <summary>The techniques and the animation file, added in the data phase.</summary>
    public static IEnumerable<FcsRecord> Build()
    {
        yield return Technique(DrinkMove, "Drugs and Alcohol drink", DrinkClip);
        yield return Technique(StaggerMove, "Drugs and Alcohol drunken stagger", StaggerClip);

        var file = New(Animations, FcsRecordType.AnimationFile, "Drugs and Alcohol animations");
        file.Filenames["male animation"] = MaleFile;
        file.Filenames["female animation"] = FemaleFile;
        yield return file;
    }

    static FcsRecord Technique(string id, string name, string clip)
    {
        var technique = New(id, FcsRecordType.CombatTechnique, name);
        technique.Strings["anim name"] = clip;
        technique.Bools["disabled"] = true;
        return technique;
    }

    static FcsRecord New(string id, FcsRecordType type, string name) => new() { StringId = id, Flags = 0x10, Name = name, RecordType = type };

    /// <summary>
    /// Adds the animation file to the <c>animation files</c> of every race on the human skeletons that lacks it; returns how many. Run in the
    /// late data pass, so races that mods below this one add get it too.
    /// </summary>
    public static int LinkRaces(ModDataContext context)
    {
        var races = context.Data.OfType(FcsRecordType.Race)
            .Where(r => OnHumanSkeleton(r.GetPath("male mesh")))
            .Where(r => !r.GetReferences("animation files").Any(a => a.TargetStringId == Animations))
            .ToList();
        foreach (var race in races) context.Edit(race.StringId).References["animation files"] = [new FcsReference(Animations, 0, 0, 0)];
        return races.Count;
    }

    /// <summary>
    /// Whether a race whose <c>male mesh</c> is <paramref name="maleMesh"/> is on the game's human skeletons, so the clips' bones fit it: one of the
    /// game's human meshes (not the Hive Queen's), or a fitted body in some mod's items/races.
    /// </summary>
    public static bool OnHumanSkeleton(string maleMesh)
    {
        string mesh = maleMesh.Replace('\\', '/').TrimStart('.', '/').ToLowerInvariant();
        bool human = mesh.StartsWith(HumanoidMeshes, StringComparison.Ordinal) && !mesh.EndsWith(QueenMesh, StringComparison.Ordinal);
        return human || mesh.Contains(FittedBodies, StringComparison.Ordinal);
    }

    /// <summary>The technique <paramref name="id"/> from the merged data; null when the data phase did not add it.</summary>
    public static CombatTechnique? Find(ModContext context, string id) =>
        context.Data.Find(id) is { } record ? CombatTechnique.From(record) : null;

    /// <summary>
    /// How far through the drink clip (0 to 1) a character is <paramref name="ticks"/> ticks after drinking; null once it has played through.
    /// </summary>
    public static float? DrinkProgress(long ticks, float tickSeconds)
    {
        float seconds = ticks * tickSeconds;
        return seconds is >= 0 and < DrinkSeconds ? seconds / DrinkSeconds : null;
    }

    /// <summary>
    /// How far through the stagger (0 to 1) a character is at <paramref name="seconds"/> of world time when it staggers once every
    /// <paramref name="periodSeconds"/>; null between staggers. <paramref name="key"/> (e.g. <c>Rng.Key(id)</c>) shifts each character's
    /// staggers by its own share of the period, so a drunk squad does not stagger in step.
    /// </summary>
    public static float? StaggerProgress(float seconds, float periodSeconds, ulong key)
    {
        float period = Math.Max(periodSeconds, StaggerSeconds);
        float shift = (key % 1024) / 1024f * period;
        float into = (Math.Max(0, seconds) + shift) % period;
        return into < StaggerSeconds ? into / StaggerSeconds : null;
    }

    /// <summary>
    /// How far through a looping clip of <paramref name="clipSeconds"/> (0 to 1) a character is <paramref name="seconds"/> after it started.
    /// </summary>
    public static float Loop(float seconds, float clipSeconds) => Math.Max(0, seconds) % clipSeconds / clipSeconds;
}
