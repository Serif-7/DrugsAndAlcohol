# Drugs and Alcohol (Meitou code mod)

Right-click Grog, Sake, Cactus Rum or Hashish in a character's own inventory to consume it. A drink plays a standing drinking animation.
Optional alcohol addiction under Settings > Mods.

## Build

    dotnet build -c Release

Needs the .NET 11 SDK. References come from the `Meitou.References` NuGet package. Set its version to your Meitou release.

## Install

    Kenshi/mods/DrugsAndAlcohol/
      DrugsAndAlcohol.mod    <- an empty mod saved from FCS (no records needed)
      meitou.json
      DrugsAndAlcohol.dll
      items/animations/drugs_anims_male.skeleton
      items/animations/drugs_anims_female.skeleton

Enable it in the Meitou launcher. On startup, `log.txt` lists which item record ids were matched, for example `'Grog' -> ...`.

## Check determinism

    meitou-tools mod-check "<save folder>" --mod "<Kenshi/mods/DrugsAndAlcohol>"

## Effects

| Item | Hours | Attack/Def | MA/Dodge | Str | Tough | Dex | Per | Attack speed | Other |
|---|---|---|---|---|---|---|---|---|---|
| Grog | 4 | +2/-2 | +4/-4 | x1.05 | x1.05 | x0.95 | x0.95 | x0.95 | KO point -10 (as +11.2 toughness) |
| Sake | 6 | +3/-3 | +7/-7 | x1.05 | x1.1 | x0.9 | x0.9 | x0.9 | |
| Cactus Rum | 8 | +7/-7 | +10/-10 | x1.2 | x1.2 | x0.8 | x0.8 | x0.8 | |
| Hashish | 6* | | MA x0.7 / Dodge x1.3 | | | | | | Hunger x1.5, Science x1.3, Science XP x1.3 |

*No duration was specified for Hashish; 6 hours is a placeholder in `Drugs.cs`.

A new drink replaces any alcohol effect already active. Drinking the same one again resets its timer.

## Addiction (optional)

- Each drink adds dependence: Grog +10, Sake +15, Rum +25, up to 100.
- Tiers: 25 / 50 / 75.
- **Drunk and addicted:** "Seasoned drinker" adds one stack per tier, cancelling some of the drink's penalties and adding to its bonuses.
- **Sober and addicted:** "Alcohol withdrawal" adds one stack per tier. Each stack gives -4 attack, defence, MA and dodge, x0.92 Str/Tough/Dex/Per and x0.9 science. The multipliers compound per stack.
- While sober, dependence falls by the "Dependence lost per sober hour" setting (default 2). Withdrawal ends when dependence drops below 25.
- Turning the setting off clears all dependence. Any withdrawal wears off within 2 hours.

## Animations

The clips are in `items/animations/drugs_anims_{male,female}.skeleton`, copied from the Kenshi Animations library
(Meitou-Modding-Ecosystem/KenshiRaces, `KenshiAnimations/items/animations`), so the mod does not depend on it. The data phase adds an
ANIMATION_FILE (`3-DrugsAndAlcohol.mod`) and one disabled COMBAT_TECHNIQUE per clip, and its late pass links the file to every race on the
game's human skeletons (humans, shek, hivers, skeletons and fitted bodies in any mod's `items/races/`, not the Hive Queen).

| Clip | Technique | Seconds | Played |
|---|---|---|---|
| `drugs_stand_and_drink` | `1-DrugsAndAlcohol.mod` | 8.87 | once when a character drinks Grog, Sake or Cactus Rum, until it walks off or a fight move takes over |
| `drugs_drunken_stagger` | `2-DrugsAndAlcohol.mod` | 4.97 | not yet: see below |

Clips play as mod combat moves (`ModContext.AddCombatMove`): the game asks only when it plays no combat move of its own, and the first mod
move asked for wins. The stagger plays in place and is a one-shot, not a seamless loop, so play it now and then rather than nonstop. To
play it, register a source in `Initialize` after the drink's, for example once every 20 seconds for characters on Cactus Rum:

    var stagger = DrinkAnimations.Find(context, DrinkAnimations.StaggerMove);
    context.AddCombatMove((world, id, tick) =>
        stagger is not null
        && Drugs.CactusRum.Effect.On(world, id) is not null
        && DrinkAnimations.StaggerProgress(tick * world.TickSeconds, 20f, Rng.Key(id)) is { } progress
            ? new CombatMove(stagger, progress)
            : null);

`StaggerProgress` shifts each character's staggers by its own key, so a drunk squad does not stagger in step.

A source runs for every character every tick on worker threads: read only (status effects, `world.Characters.Previous`), never change the
world or the system there. A move replaces idle and walk alike; gate it on `world.Characters.Previous[id.Slot].Velocity` to stagger only while
walking, or only while standing.

To copy another clip from the library: `python tools/copy-clips.py <library>.skeleton items/animations/drugs_anims_<gender>.skeleton
<library clip>=<new name> ...` per gender, listing every clip the file keeps (it rewrites the file), then add its technique in
`DrinkAnimations.Build`.
