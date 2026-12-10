# Drugs and Alcohol (Meitou code mod)

Right-click Grog, Sake, Cactus Rum or Hashish in a character's own inventory to consume it.
Optional alcohol addiction under Settings > Mods.

## Build

    dotnet build -c Release

Needs the .NET 11 SDK. References come from the `Meitou.References` NuGet package. Set its version to your Meitou release.

## Install

    Kenshi/mods/DrugsAndAlcohol/
      DrugsAndAlcohol.mod    <- an empty mod saved from FCS (no records needed)
      meitou.json
      DrugsAndAlcohol.dll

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
