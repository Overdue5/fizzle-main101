# Player Commands

#system

## Overview
Small `.` commands for players. All of them show in the [[Help Gump]]. Others with their own notes: [[Open Door]] (`.opendoor`), [[Potions#.drink command]] (`.drink`), [[Online List]], [[Hunger System]], [[Luck Clothing]], [[Veteran System]].

### .arm and .disarm
`.arm` equips your saved weapons; `.disarm` puts what you hold in your backpack. With nothing saved, `.arm` takes back out whatever `.disarm` last put away (that memory is lost on a restart; saved choices are not).

| Command | What it does |
|---|---|
| `.arm` | Equips the saved right and left hand choices |
| `.arm right sword` | Always arm any sword in the right hand |
| `.arm left shield` | Always arm any shield in the left hand |
| `.arm right` / `.arm left` | Same, but target the exact item. If it is lost, another of the same type is used |
| `.arm katana` | Equips one now, without changing what is saved |
| `.arm list` | Shows what is saved |
| `.arm clear`, `.arm clear left`, `.arm clear right` | Forgets both hands, or one |
| `.disarm`, `.disarm left`, `.disarm right` | Puts away both hands, or one |

**Words:** weapon, sword, fencing, mace, knife, axe, polearm, spear, staff, archery, bow, crossbow, shield, light, spellbook, wand, or any item's own name (`viking sword`; spaces and capitals ignored). What you already hold wins if it matches, then the first match in the pack (subfolders count, locked boxes don't). General words never pick a wand or pickaxe.

**Hands:** UO ties each item to one hand: one-handed weapons and spellbooks right; shields, torches and two-handed weapons left. A choice for the wrong hand is saved to the hand the item really uses and the player is told. Saving a two-handed weapon clears the right hand choice, and the other way round.

**Rules:** same as dragging by hand: 0.5 s action delay, interrupts casting, alive, not stoned, no trade open, duel rules, and not while blocked by a disarm move. If the new weapon can't be equipped (too weak, say) the old one goes back in hand.

### .bandageself
`.bandageself` uses a bandage from your backpack (subfolders count) on yourself, with no target cursor. It goes through the bandage's normal use, so bandage time, PvP interrupts, one at a time and duel / region rules all still apply. Nothing is used up if you are at full health and not poisoned or bleeding. With none in your pack it says "You have no bandages." See [[Bandage Config]].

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

### .c and .chat
`.c <message>` (or `.chat <message>`) sends a line to everyone online: `[Name]: text`. The whole line uses the sender's name colour, worked out the same way as [[Fame & Karma]] and notoriety: **red** at 5+ kills or karma red, otherwise **grey** if criminal or karma grey, otherwise **blue**. Squelched players can't use it. Players wait 2 s between messages (staff don't), and messages are cut at 200 characters. Chat is not saved or logged.

### .where
`.where` was staff-only (Counselor); players can use it now. Players see one line: `You are at X, Y, Z in <place> (<facet>).` The place is the nearest named region you're in (town, dungeon...), "a house" inside a house, or "the wilderness". Staff still get the stock output with the full region chain.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| .where access | Player (stock Counselor) | `Handlers.Initialize` |
| .where place name | `Handlers.PlaceName` | `Scripts/Commands/Handlers.cs` |
| .c chat hues | Blue `0x59`, grey `0x3B2`, red `0x21` | `GlobalChatCommand.HueBlue` / `HueGrey` / `HueRed` |
| .c cooldown / max length | 2 s / 200 characters | `GlobalChatCommand.Cooldown` / `MaxLength` |

## Files
- `Scripts/Custom/ArmCommand/ArmCommand.cs` (word list: `m_Kinds`). Choices are per character, in `Saves/World/ArmCommand/Setups.bin`
- `Scripts/Custom/Bandages/BandageSelfCommand.cs`, `Bandage.UseOnSelf` in `Scripts/Items/Skill Items/Misc/Bandage.cs`
- `Scripts/Custom/Wands/UseWandCommand.cs`
- `Scripts/Custom/Scrolls/UseScrollCommand.cs`
- `Scripts/Commands/Handlers.cs` (`Where_OnCommand`, `PlaceName`)
- `Scripts/Custom/GlobalChat/GlobalChatCommand.cs` (`.c`, `.chat`)

## Known issues
- [ ] 
