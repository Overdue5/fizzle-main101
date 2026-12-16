# Combat Config

#system #combat

**`[combat`** (or `[combatconfig`), Administrator. A live editor for every melee number. Changes apply on the **next swing** and save to `Data/CombatConfig.xml` straight away.

- Code: `Scripts/Misc/CombatConfig.cs` (settings), `Scripts/Gumps/CombatConfigGump.cs` (gump), `Scripts/Misc/CombatPresets.cs` (presets)
- Any static field tagged `[CombatSetting( category, label, help, step )]` shows up in the gump automatically. That's how [[Spell Config]], [[Bandage Config]] and [[Regen System]] appear in it too.
- **The XML overrides the code defaults.** See [[Serialization & Saves#Saved config beats code defaults]].
- **INX 2 is the default.** At startup the INX 2 preset's values become the defaults of their settings (`CombatPresets.BasePreset`, `CombatPresets.MakeBase`), before `Data/CombatConfig.xml` is read. So a server with no saved file runs INX 2, green ("default") values in the gump are INX 2, and **Reset** / **Reset All** go back to INX 2. Saved tweaks still load on top and survive restarts. A server that saved other values before this change keeps them until you press Reset All or the INX 2 preset once.
- Presets still start from the values written in the code (not from INX 2), so each preset means what it always did.
- **Presets** tab: Stock Values (the values in the code, before INX 2; was *Shipped Defaults*), Overdue5 Casting, Stock Casting, Imagine Nation, INX 2. See [[Sphere Style#Presets in `[combat`]].

## Swing speed
| Setting | Default | Meaning |
|---|---|---|
| Use sphere speed | **true** | Flat swing times instead of the stamina formula |
| Speed scalar | 1.0 | Multiplies every swing. Above 1 = slower |
| Reference Dex | 100 | Dex at which a weapon swings at its listed speed |
| Minimum swing | 0.25 s | Nothing swings faster |
| Dex affects players | true | Dex still shifts the flat time |
| Max Dex bonus / penalty | +25 / −50 | Dex band around the reference |
| Dex bonus / penalty rate | 0.008 / 0.004 | Fraction of swing time per dex point |
| Discount animation | true | Subtract the client swing animation from the wait |
| Anim long cutoff / long / short | 4.3 s / 1.4 s / 1.0 s | How much animation to discount |
| Stock divisors (pre-AoS 15000, AoS 40000, SE 80000) | | Only used when sphere speed is off |

## Hit chance
| Setting | Default | Meaning |
|---|---|---|
| Sphere hit enabled | false | Roll on attack skill + tactics, ignoring the defender |
| Sphere hit scalar / tactics weight / divisor | 0.69 / 2 / 300 | `scalar × (skill + tactics×weight) / divisor` |
| Hit pre-AoS offset | 50 | Added to attack and defence before comparing |
| Hit chance divisor | 2.0 | Higher = more misses |
| Hit floor / ceiling | 0.0 / 1.0 | |

## Damage (pre-AoS, which is what T2A uses)
| Setting | Default | Meaning |
|---|---|---|
| Tactics pivot / divisor | 50 / 100 | Tactics above 50 adds damage, below takes it away |
| Str divisor | 5 | Str per 1% bonus |
| Anatomy divisor / GM bonus | 5 / +10% | |
| Lumberjack divisor / GM bonus | 5 / +10% | Axes only |
| Quality bonus | 0.2 per level | Exceptional weapons |
| GM threshold | 100 | |
| **Scale PvP damage** | **true** | |
| **PvP scalar** | **0.5** | Damage × 0.5 when the defender is a player |
| **Creature scalar** | **0.5** | Damage × 0.5 when the attacker is a monster |

## Spell armor
Tab **Spell Armor**. Armor takes a little off **every damage spell** against players. Code: `Scripts/Misc/SpellArmor.cs`, hooked into both `SpellHelper.Damage` funnels. Creatures are not affected.

| Setting | Default | Meaning |
|---|---|---|
| Armor cuts spells | **true** | On / off |
| Cut per AR point | 0.05 | Damage removed per point of armor rating (81 AR = 4, 58 AR = 3) |
| Minimum AR | 0 | Armor rating needed before it cuts anything |
| Max cut percent | 25 | Most of one spell armor can remove |
| Naked spell bonus | 10% | Extra spell damage to a player with 0 armor rating. 0 turns it off. Works even with *Armor cuts spells* off |

This applies to Energy Bolt and Explosion too, including with INX spells on (their INX armor formulas are left out).

## Sphere damage (INX)
Tab **Sphere**. All off / stock by default; the **INX 2** preset turns them on. Formulas from `jyourstone/imaginenation`.

| Setting | Default | INX 2 | Meaning |
|---|---|---|---|
| INX weapon table | false | true | Weapons use INX damage, swing time and str. See [[INX Weapon Table]] |
| Flat weapon damage | false | true | Damage = weapon roll + damage level. No str, tactics, anatomy, lumberjacking, quality or durability modifiers |
| Damage level step / offset | 2.0 / 1.0 | 2.2 / 1.0 | Level bonus = step × level − offset, truncated. Stock Ruin +1 … Vanq +9; INX Vanq +10. Legendary Vanq always +14 |
| Slayer bonus | 100% | 100% (INX is 25%) | Extra damage for a slayer vs its creature type. **Unused: slayers are disabled** (`BaseWeapon.SlayersEnabled = false`) |
| Silver vs players | 0% | 0% (INX is −25%) | Silver weapons against players |
| Sphere armor absorb | false | true | A player's **total** armor rating soaks AR/4.3 to AR/2.4 per hit; the struck piece still takes wear. Creatures keep stock absorption |
| Low absorb chance / divisor | 0.2 / 1.5 | same | 20% of hits only absorb two thirds of the roll |
| Naked damage scalar | 1.1 | same | A player with 0 AR takes 10% more (only with sphere absorb on) |
| Critical hit chance | 0.0 | 0.05 | Hit ignores armor and does the weapon's max damage + half its level bonus. Applies to every defender |
| INX spells | false | true | Spell damage, paralyze and mana drain from INX. See [[Spell Config#INX spells]] |
| Sphere parry | false | false (INX is on) | Shield parry chance = parry² / 150000 (6.7% at GM, min 0.5%), blocks the whole hit (it still lands for 1, as on INX) |
| Chaos/Order parry % | 67 | 67 | Chaos, Order and Lord shields' parry chance is this percent of normal (both parry formulas). See [[Lord Shield]] |
| Chaos/Order absorb % | 67 | 67 | Melee damage those shields absorb on a parry, percent of normal. Arrows unchanged |

Slayers, silver and parry are deliberately left at Fizzle's rules in INX 2. INX 2 also turns **Scale PvP damage** off, so there's no 0.5 PvP or creature scalar.

## Skills, spells, poison (also in this file)
| Setting | Default |
|---|---|
| Repetition gain (Sphere style) | true |
| Retame gives gain | true |
| Damage interrupts casting | true |
| Delayed poison | false (retired, see [[Delayed Poison]]) |
| Unresistable poison at Poisoning | 100 |
| Poison blocks healing (heal spells refuse a poisoned target) | false |
