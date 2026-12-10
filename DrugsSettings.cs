using Meitou.Modding;

namespace DrugsAndAlcohol;

/// <summary>Settings > Mods > Drugs and Alcohol.</summary>
public sealed class DrugsSettings
{
    [Setting("Alcohol addiction")]
    public bool Addiction { get; set; }

    [Setting("Dependence lost per sober hour", Min = 0.5, Max = 10, Step = 0.5)]
    public float SoberRecovery { get; set; } = 2f;
}
