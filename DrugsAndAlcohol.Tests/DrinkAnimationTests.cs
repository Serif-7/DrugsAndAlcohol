using System.Text;

namespace DrugsAndAlcohol.Tests;

/// <summary>
/// The drink clip's timing, which races get the clips, and the shipped clip files (items/animations).
/// </summary>
public sealed class DrinkAnimationTests
{
    const float TickSeconds = 1f / 30;

    [Fact]
    public void The_drink_clip_plays_once_from_the_drink_then_stops()
    {
        Assert.Equal(0f, DrinkAnimations.DrinkProgress(0, TickSeconds));
        Assert.Equal(0.5f, DrinkAnimations.DrinkProgress(133, TickSeconds)!.Value, 0.01f);

        long lastTick = (long)(DrinkAnimations.DrinkSeconds / TickSeconds);
        Assert.NotNull(DrinkAnimations.DrinkProgress(lastTick - 1, TickSeconds));
        Assert.Null(DrinkAnimations.DrinkProgress(lastTick + 1, TickSeconds));
        Assert.Null(DrinkAnimations.DrinkProgress(-1, TickSeconds));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1f, 0.25f)]
    [InlineData(5f, 0.25f)]
    [InlineData(-3f, 0f)]
    public void A_looping_clip_wraps_round(float seconds, float progress) =>
        Assert.Equal(progress, DrinkAnimations.Loop(seconds, 4f), 0.001f);

    [Fact]
    public void A_drunk_staggers_once_a_period_then_walks_normally()
    {
        Assert.Equal(0f, DrinkAnimations.StaggerProgress(0, 20, 0));
        Assert.Equal(0.5f, DrinkAnimations.StaggerProgress(DrinkAnimations.StaggerSeconds / 2, 20, 0)!.Value, 0.001f);
        Assert.Null(DrinkAnimations.StaggerProgress(DrinkAnimations.StaggerSeconds + 0.1f, 20, 0));
        Assert.Equal(0f, DrinkAnimations.StaggerProgress(20, 20, 0)!.Value, 0.001f);
    }

    [Fact]
    public void Each_drunk_staggers_at_its_own_time()
    {
        float shifted = DrinkAnimations.StaggerProgress(0, 20, 512) is null ? 1 : 0;
        Assert.Equal(1, shifted); // halfway through its period: between staggers
        Assert.NotNull(DrinkAnimations.StaggerProgress(10, 20, 512));
    }

    [Fact]
    public void A_period_shorter_than_the_stagger_plays_it_back_to_back() =>
        Assert.NotNull(DrinkAnimations.StaggerProgress(DrinkAnimations.StaggerSeconds - 0.1f, 1, 0));

    [Theory]
    [InlineData(@"data\character\meshes\male_greenlander.mesh", true)]
    [InlineData("./data/character/meshes/shek_male.mesh", true)]
    [InlineData(@"data\character\meshes\hive_queen.mesh", false)]
    [InlineData(@".\mods\KenshiRacesCrevan\items\races\crevan_male.mesh", true)]
    [InlineData(@"data\creatures\beakthing\beakthing.mesh", false)]
    [InlineData("", false)]
    public void Clips_link_to_races_on_the_human_skeletons(string maleMesh, bool linked) =>
        Assert.Equal(linked, DrinkAnimations.OnHumanSkeleton(maleMesh));

    [Theory]
    [InlineData("male")]
    [InlineData("female")]
    public void Each_clip_file_holds_the_drink_clip_at_its_length(string gender)
    {
        var clips = Clips(File.ReadAllBytes(ClipFile(gender)));

        Assert.True(clips.TryGetValue(DrinkAnimations.DrinkClip, out float seconds), $"no {DrinkAnimations.DrinkClip} in the {gender} file");
        Assert.Equal(DrinkAnimations.DrinkSeconds, seconds, 0.001f);
    }

    [Theory]
    [InlineData("male")]
    [InlineData("female")]
    public void Each_clip_file_holds_the_drunken_stagger_at_its_length(string gender)
    {
        var clips = Clips(File.ReadAllBytes(ClipFile(gender)));

        Assert.True(clips.TryGetValue(DrinkAnimations.StaggerClip, out float seconds), $"no {DrinkAnimations.StaggerClip} in the {gender} file");
        Assert.Equal(DrinkAnimations.StaggerSeconds, seconds, 0.001f);
    }

    [Fact]
    public void Both_clip_files_hold_the_same_clips() =>
        Assert.Equal(Clips(File.ReadAllBytes(ClipFile("male"))), Clips(File.ReadAllBytes(ClipFile("female"))));

    static string ClipFile(string gender)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "meitou.json"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "items", "animations", $"drugs_anims_{gender}.skeleton");
    }

    /// <summary>
    /// The clips of an Ogre .skeleton by name, with their lengths in seconds. Kenshi's BONE chunks store a length that leaves out the bone's
    /// name (tools/copy-clips.py).
    /// </summary>
    static Dictionary<string, float> Clips(byte[] data)
    {
        var clips = new Dictionary<string, float>();
        int pos = Array.IndexOf(data, (byte)'\n') + 1;
        while (pos < data.Length)
        {
            ushort id = BitConverter.ToUInt16(data, pos);
            int length = BitConverter.ToInt32(data, pos + 2);
            int nameEnd = Array.IndexOf(data, (byte)'\n', pos + 6);
            string name = Encoding.UTF8.GetString(data, pos + 6, nameEnd - pos - 6);
            Assert.True(length >= 6, $"chunk 0x{id:x} at {pos} has length {length}");

            if (id == 0x4000) clips[name] = BitConverter.ToSingle(data, nameEnd + 1);
            pos += length + (id == 0x2000 ? Encoding.UTF8.GetByteCount(name) + 1 : 0);
        }

        Assert.Equal(data.Length, pos);
        return clips;
    }
}
