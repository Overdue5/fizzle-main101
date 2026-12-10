# Wind Souls

#system #monsters

## Overview
Ten tough human "wind soul" monsters, one per trade, with their own trade drops. All are pale white (hue 961), wear themed gear in their trade colour (worn gear does not drop) and hit hard. Fame 22,000 / Karma −22,000, `FightMode.Closest`, loot `UltraRich` + `Rich`. The fame title is hidden.

**Wind Gust:** every 15–25 s, if the combatant is within 8 tiles, it hits every player and tamed pet within 6 tiles for 25–40 energy damage and drains 15–25 stamina.

**Spawning:** no spawner or `WorldSpawns.xml` entry uses them yet. Add by hand, e.g. `[add tinkerwindsoul`.

## The souls
| Class | AI | Theme hue | Differences from the base | Trade drops |
|---|---|---|---|---|
| `TinkerWindSoul` | Melee | 1266 | Tinkering 120 | apron, gloves (+5 Tinkering), book |
| `BlacksmithWindSoul` | Melee | 1109 | Str 1000–1150, dmg 28–36 | apron, gloves (+5 Blacksmith), book |
| `MinerWindSoul` | Melee | 2213 | Hits 2800–3200 | +5 pickaxe, gloves, apron (+5 Mining), book |
| `CarpenterWindSoul` | Melee | 2418 | Carpentry, Lumberjacking 120 | apron (+5 Carpentry), book |
| `MapMakerWindSoul` | Melee | 1172 | Cartography 120 | apron (+5 Cartography), book |
| `FishermanWindSoul` | Melee | 1365 | 40 phys / 60 cold damage | +5 fishing pole, apron (+5 Fishing), book |
| `MageWindSoul` | Mage | 1266 | Str 600–700, Int 900–1000, mana 1500–1800, dmg 15–22, Magery/EvalInt/Med 120 | reg bag (50 each), apron (+5 Magery), book |
| `AlchemistWindSoul` | Melee | 1272 | Deadly hit poison, immune to Lethal | 5 total mana potions, apron (+5 Alchemy), book |
| `FarmerWindSoul` | Melee | 1435 | Taming/Lore/Vet 120 | shrunk horse, +10 taming crook, apron (+5 Taming), book |
| `JesterWindSoul` | Melee | random "nice" hue | Dex 250–300, hits 2000–2400 | rare-hued clothing, bard book |

Base stats: Str 850–1000, Dex 150–200, Int 250–350, Hits 2200–2800, damage 22–30 (60 phys / 40 energy), weapon skills, Tactics and Resist 115–120.

## Settings & numbers
All in `WindSoulConfig` at the top of `WindSoulSystem.cs`. Each drop is rolled separately.
| Setting | Value | Where |
|---|---|---|
| SkillBookChance | 10% | `WindSoulConfig` |
| ApronChance / GlovesChance | 4% / 4% | `WindSoulConfig` |
| ToolChance (+5 pickaxe, +5 pole) | 3% | `WindSoulConfig` |
| CrookChance (+10 taming crook) | 2% | `WindSoulConfig` |
| HorseChance (shrunk horse) | 3% | `WindSoulConfig` |
| RegBagChance (50 of each reg) | 10% | `WindSoulConfig` |
| TManaChance (5 total manas) | 8% | `WindSoulConfig` |
| JesterClothChance | 5% | `WindSoulConfig` |
| SkillBookMinGain – MaxGain | 1.0 – 5.0 skill | `WindSoulConfig` |
| TManaCooldownSeconds | 10 s | `WindSoulConfig` |
| GearDecayDays (aprons, gloves, tools, crook) | 7 days | `WindSoulConfig` |
| DecayMinutes (reg bag, shrunk horse) | 120 min | `WindSoulConfig` |
| BodyHue | 961 | `WindSoulConfig` |
| Gust interval / range / damage / stam drain | 15–25 s / 6 tiles / 25–40 / 15–25 | `BaseWindSoul.DoWindGust` |

## Drops
- **Skill books:** double-click in your pack for +1.0–5.0 to one skill of that trade (respects the skill cap and total cap), then the book is used up.
- **Gear:** a `SkillMod` (obeys the cap), so it works pre-AOS. Shows `(decay: 10079 minutes)` above the name and crumbles when the time runs out. The decay label is always in minutes only (no days or hours).
- **Total mana potion:** fills mana to full, 10 s cooldown, leaves an empty bottle. **Doesn't decay** (old potions lose their timer on load).
- **Luck:** every drop roll is raised by the killer's [[Luck Clothing|luck]] (chance × (1 + luck%)).
- **Shrunk horse:** double-click to get a tame (unbonded) horse that follows you. Decays after 120 min.
- Decay is checked once a minute (`WindDecay`); tracked items re-register when the world loads.

## Files
- `Scripts/Custom/Monsters/WindMonsters/WindSoulSystem.cs` (config, decay, skill-bonus data)
- `Scripts/Custom/Monsters/WindMonsters/WindSouls.cs` (the monsters)
- `Scripts/Custom/Monsters/WindMonsters/WindSoulDrops.cs` (the drops)

## Known issues
- [ ] Not spawned anywhere yet.
- [ ] Total mana potions (full mana, 10 s cooldown) are far stronger than normal mana potions. See [[Potions]] and [[Sphere Style]].
- [ ] Tinker and Mage souls share theme hue 1266.
