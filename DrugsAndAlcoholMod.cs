using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation;

namespace DrugsAndAlcohol;

public sealed class DrugsAndAlcoholMod : IMod, IModDataPhase
{
    DrugsSystem? _latest; // the system of the latest world, for the combat move source

    /// <summary>Adds the clips' techniques and animation file (DrinkAnimations).</summary>
    public void EditData(ModDataContext context)
    {
        foreach (var record in DrinkAnimations.Build()) context.Apply(record);
    }

    /// <summary>Links the clips to every race on the human skeletons, including races that mods below this one add.</summary>
    public void EditLateData(ModDataContext context)
    {
        int linked = DrinkAnimations.LinkRaces(context);
        context.Log($"drugs: animations linked to {linked} races on the human skeletons");
    }

    public void Initialize(ModContext context)
    {
        var settings = new DrugsSettings();
        context.AddSettings(settings); // saved values are loaded before this returns

        foreach (var drug in Drugs.All) context.AddStatusEffect(drug.Effect);
        context.AddStatusEffect(Drugs.Tolerance);
        context.AddStatusEffect(Drugs.Withdrawal);

        context.AddSystem("drugs", _ => _latest = new DrugsSystem(settings), SystemAnchor.End);

        // Drinking from the inventory plays the standing drink clip (DrinkAnimations).
        var drink = DrinkAnimations.Find(context, DrinkAnimations.DrinkMove);
        context.AddCombatMove((world, id, tick) => _latest?.DrinkMove(world, id, tick, drink));

        // Right-click in the player's own inventory only; storage containers never reach this handler,
        // which matches how vanilla consumables behave.
        foreach (var drug in Drugs.All)
        {
            var ids = FindItemIds(context, drug.ItemName);
            if (ids.Count == 0)
            {
                context.Log($"no item record named '{drug.ItemName}'; it will not be usable");
                continue;
            }

            foreach (var id in ids)
            {
                var d = drug; // capture
                context.AddItemUse(id, use => use.World.Systems.OfType<DrugsSystem>().FirstOrDefault()?.Use(use, d) ?? false);
                context.Log($"'{drug.ItemName}' -> {id}");
            }
        }
    }

    /// <summary>String ids of ITEM records with this (untranslated) name. Other mods' copies with the same name count too.</summary>
    static List<string> FindItemIds(ModContext context, string name) =>
        context.Records((int)FcsRecordType.Item)
            .Where(r => string.Equals(r.BaseName, name, StringComparison.OrdinalIgnoreCase))
            .Select(r => r.StringId)
            .ToList();
}
