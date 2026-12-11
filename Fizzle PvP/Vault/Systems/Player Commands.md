# Player Commands

#system

## Overview
Small `.` commands for players. All of them show in the [[Help Gump]]. Others with their own notes: [[Open Door]] (`.opendoor`), [[Potions#.drink command]] (`.drink`), [[Online List]], [[Hunger System]], [[Luck Clothing]], [[Veteran System]].

### .usewand
`.usewand <type>` uses a wand of that kind. If the wand in your hand matches and has charges it is used; otherwise the first matching wand with charges in your backpack is equipped (a held one-handed item or two-handed weapon goes into the pack; a shield stays) and used. It goes through the wand's normal double-click, so the 4 s wand recharge, the shared 12 s potion/wand cooldown and charges all still apply.

| Type | Also |
|---|---|
| heal | healing |
| greaterheal | gheal, gh |
| magicarrow | ma, arrow |
| harm | harming |
| fireball | fb |
| lightning | lb, bolt |
| manadrain | md, drain |
| clumsy | clumsiness |
| feeble | feeblemind, feeblemindedness |
| weaken | weakness, weak |
| identify | id, ident |

### .usescroll
`.usescroll <spell>` casts a spell scroll from your backpack (subfolders count). Any of the 64 magery spells by full name, case and spaces ignored (`greater heal`, `GreaterHeal`), or a shortcut. It goes through the scroll's normal double-click, so mana, cast time, interruption and the scroll being used up all still apply. If you have no scroll of that spell it says so.

| Shortcut | Spell |
|---|---|
| gh, gheal | Greater Heal |
| ma, arrow | Magic Arrow |
| fb | Fireball |
| lb, bolt | Lightning |
| eb, ebolt | Energy Bolt |
| fs, flame | Flamestrike |
| explo, ex | Explosion |
| para / pf / parafield | Paralyze / Poison Field / Paralyze Field |
| ef, ev, vortex, bs | Energy Field, Energy Vortex, Blade Spirits |
| mb, md, mv | Mind Blast, Mana Drain, Mana Vampire |
| cl, chain | Chain Lightning |
| ac, ap | Arch Cure, Arch Protection |
| wos, wall | Wall of Stone |
| reflect, ref | Magic Reflection |
| invis, rez, res, gate, tele, ns | Invisibility, Resurrection, Gate Travel, Teleport, Night Sight |
| feeble, untrap, removetrap | Feeblemind, Magic Untrap |
| str, agi, dex, int | Strength, Agility, Cunning |
| daemon, summon, meteor, quake, poly | Summon Daemon, Summon Creature, Meteor Swarm, Earthquake, Polymorph |

### .where
`.where` was staff-only (Counselor); players can use it now. Players see one line: `You are at X, Y, Z in <place> (<facet>).` The place is the nearest named region you're in (town, dungeon...), "a house" inside a house, or "the wilderness". Staff still get the stock output with the full region chain.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| .where access | Player (stock Counselor) | `Handlers.Initialize` |
| .where place name | `Handlers.PlaceName` | `Scripts/Commands/Handlers.cs` |

## Files
- `Scripts/Custom/Wands/UseWandCommand.cs`
- `Scripts/Custom/Scrolls/UseScrollCommand.cs`
- `Scripts/Commands/Handlers.cs` (`Where_OnCommand`, `PlaceName`)

## Known issues
- [ ] 
