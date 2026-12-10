using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation;

namespace DrugsAndAlcohol;

public sealed class DrugsAndAlcoholMod : IMod
{
    public void Initialize(ModContext c)
    {
        var settings = new DrugsSettings();
        c.AddSettings(settings); // saved values are loaded before this returns

        foreach (var drug in Drugs.All) c.AddStatusEffect(drug.Effect);
        c.AddStatusEffect(Drugs.Tolerance);
        c.AddStatusEffect(Drugs.Withdrawal);

        c.AddSystem("drugs", _ => new DrugsSystem(settings), SystemAnchor.End);

        // Right-click in the player's own inventory only; storage containers never reach this handler,
        // which matches how vanilla consumables behave.
        foreach (var drug in Drugs.All)
        {
            var ids = FindItemIds(c, drug.ItemName);
            if (ids.Count == 0)
            {
                c.Log($"no item record named '{drug.ItemName}'; it will not be usable");
                continue;
            }

            foreach (var id in ids)
            {
                var d = drug; // capture
                c.AddItemUse(id, use => use.World.Systems.OfType<DrugsSystem>().FirstOrDefault()?.Use(use, d) ?? false);
                c.Log($"'{drug.ItemName}' -> {id}");
            }
        }
    }

    /// <summary>String ids of ITEM records with this (untranslated) name. Other mods' copies with the same name count too.</summary>
    static List<string> FindItemIds(ModContext c, string name) =>
        c.Records((int)FcsRecordType.Item)
            .Where(r => string.Equals(r.BaseName, name, StringComparison.OrdinalIgnoreCase))
            .Select(r => r.StringId)
            .ToList();
}
