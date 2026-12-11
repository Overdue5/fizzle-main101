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

### .where
`.where` was staff-only (Counselor); players can use it now. Players see one line: `You are at X, Y, Z in <place> (<facet>).` The place is the nearest named region you're in (town, dungeon...), "a house" inside a house, or "the wilderness". Staff still get the stock output with the full region chain.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| .where access | Player (stock Counselor) | `Handlers.Initialize` |
| .where place name | `Handlers.PlaceName` | `Scripts/Commands/Handlers.cs` |

## Files
- `Scripts/Custom/Wands/UseWandCommand.cs`
- `Scripts/Commands/Handlers.cs` (`Where_OnCommand`, `PlaceName`)

## Known issues
- [ ] 
