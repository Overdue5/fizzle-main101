# Sphere Style

#design #sphere

**Fizzle PvP is a RunUO shard tuned to feel like a Sphere shard**: fast, skill-based T2A PvP in the style of the old Sphere 0.51a / 0.55 servers, but running on RunUO 3.0 (.NET 8) so the code is C# you can change.

## What Sphere is
SphereServer is a separate Ultima Online server emulator, not RunUO. It is scripted in its own language and configured through `sphere.ini`. Its current release line is **0.56d** (64-bit builds were added in January 2020), and a newer development branch called **SphereX** exists. Many classic PvP shards ran on it, and "Sphere-style PvP" became its own feel that players still look for.

- Site: https://www.sphereserver.com/
- Community / forum: https://www.spherecommunity.net · https://forum.spherecommunity.net
- Wiki (scripting reference, useful for reading how Sphere did things): https://wiki.spherecommunity.net
- Source: https://github.com/SphereServer/
- Discord: https://discord.gg/ZrMTXrs

We don't run Sphere. We **copy its rules** on top of RunUO.

## The Sphere feel, and where it lives in our code
| Sphere behaviour | What it means in play | Our setting | Where |
|---|---|---|---|
| **Target-first casting** ("Sphere 51a ordering") | Double-click a spell and the cursor appears *immediately*. Pick a target, *then* the cast delay runs. Stock UO is the reverse | `Spell.SphereStyleCasting = true` | `Scripts/Spells/Base/Spell.cs` |
| **Walk while casting** | You aren't rooted during the cursor or the cast delay. Weapons can keep swinging mid-cast | `BlocksMovement => !SphereStyleCasting` | `Scripts/Spells/Base/MagerySpell.cs` |
| **No fizzle roll** | If you have the magery for the circle, the spell goes off. It only fails if you lose the target, lose sight of it, or get interrupted | `NoSkillFizzle = true`, `EnforceSkillReq = true` | [[Spell Config]] |
| **Damage interrupts casting** | Getting hit mid-cast fizzles the spell, so it's about timing and positioning | `DisturbOnDamage = true` | [[Combat Config]] → Skills/Spells |
| **Flat swing speeds** | Weapons swing at a fixed speed instead of the stamina formula. Dex nudges it a little | `UseSphereSwingSpeed = true` | [[Combat Config]] |
| **Sphere hit chance** (optional) | Roll on your attack skill + tactics only, ignoring the defender's skill | `UseSphereHitChance` (off; the *Imagine Nation* preset turns it on) | [[Combat Config]] |
| **Armor softens spells** | Armor takes a little off spell damage (about 4 at 81 AR), so plate helps a bit against mages without replacing magic resist | `SpellArmorEnabled = true` | [[Combat Config#Spell armor]] |
| **Dumb monster movement** | Monsters chasing you walk straight at you and don't path around walls, so cover breaks a chase | `MonsterPathfinding = false` | [[Combat Config]] → Monsters |
| **Repetition skill gain** | Using a skill on the same target keeps giving gains (easy training) | `RepetitionSkillGain = true`, `RetameGivesGain = true` | [[Combat Config]] → Skills |
| **Instant poison** | Poison lands straight away | `DelayedPoisonEnabled = false` | [[Delayed Poison]] |
| **Long spell range** | Cast at anything you can see on screen | `CombatRange.SpellRange = 17` | [[Spell Range]] |
| **Macro-friendly** | Assistant macros can cast and target with no delay step | `TargetAssist` | [[Target Assist]] |
| **Smooth turning** | ClassicUO/Orion fast rotation doesn't stutter | `FastTurn.Enabled = true` | [[FastTurn]] |
| **Old-style menus** | Pre-AoS grey item-list menus for crafting, polymorph, summon and release | `CraftMenuHelper.Enabled = true` | [[Old-Style Menus]] |
| **Hidden casting** | Start a cast while hidden and stay hidden; you are revealed only when the spell goes off | reveal moved to `CheckSequence` | `Scripts/Spells/Base/Spell.cs`, [[Spell Config]] |
| **Walk over the hidden** | Anyone can walk over a hidden player or creature: no shove, no stamina cost, no message, no reveal | `OnMoveOver` returns true when hidden | `PlayerMobile.cs`, `BaseCreature.cs`, [[Potions#Invisibility potions]] |
| **Cast while paralyzed** | Paralyzed players can still cast but stay stuck; only another player's hit/damage spell, an NPC or monster's damage spell, or setting off your own explosion potion (thrown, in pack, or Magic Arrowed), frees them | `DamageBreaksParalysis` | [[Paralysis]] |
| **Field spells** | Fixed 30 s fields / 45 s Wall of Stone; your own harmful fields don't hit you; the newest field on a tile replaces the old one; always 4 tiles long, all at once | `FieldRules` | [[Field Spells]] |
| **Potion timer** | One shared cooldown across all drink potions | 12 s | [[Potions]] |
| **Convenience stones** | Bank / res / travel stones, PvP kit stone | | [[Stones]], [[Admin Tools#PvP Stone]] |

## Presets in `[combat`
The [[Combat Config]] gump has a **Presets** tab that sets a whole group of values at once:
| Preset | What it does |
|---|---|
| **Stock Values** | The values written in the code, before INX 2 is laid over them as the default (was *Shipped Defaults*) |
| **Overdue5 Casting** | Overdue5's cast times, mana, fizzle window and resist formula (the shipped spell tables *are* theirs) |
| **Stock Casting** | Hands casting back to stock RunUO, for comparison |
| **Imagine Nation** | Imagine Nation's swing speed (scalar 1.75, dex band +25/−50, animation discount, no minimum swing) and Sphere hit chance (`0.69 × (skill + tactics×2) / 300`). Damage is left at RunUO defaults. Their dex sign bug is corrected |
| **INX 2** | **The default**: its values are every setting's default, so Reset All returns here. Imagine Nation in full: everything in Imagine Nation plus their weapon table ([[INX Weapon Table]]), flat damage with 2.2 × level − 1 damage levels, total-AR armor absorb, 5% armor-ignoring crits and their spell damage (eval vs resist in every damage spell, see [[Spell Config#INX spells]]). Slayers, silver and parry stay at Fizzle's rules. No PvP damage scalar. Dex sign still corrected. See [[Combat Config#Sphere damage (INX)]] |

## Design pillars (edit these as you decide)
- **Skill and timing over gear.** Fast, readable fights, and losing a cast to a hit should be your own fault.
- **Low grind.** Repetition gain, PvP stone and travel stones get people into fights fast.
- **T2A era.** Felucca only, no AoS item properties.
- **Classic client feel.** Old menus, no tooltips, single-click labels ([[Display Tweaks]]).

## Open questions
- [ ] Turn on Sphere hit chance by default, or keep RunUO's?
- [ ] Should the potion cooldown match Sphere's drink delay feel? (currently 12 s shared)
- [ ] PvP cast times (slow-cast regions) vs. normal cast times. See [[Spell Config]].
- [ ] Meditation / regen rates to match Sphere. See [[Regen System]].
- [ ] Wind soul total mana potions refill all mana on a 10 s cooldown, and +5 Magery aprons drop. Too strong for Sphere-style PvP? See [[Wind Souls]].
- [ ] A level 5 [[Lord Shield]] (AR 44) stays on while casting; Sphere mages cast with empty hands. Keep it?
- [ ] Name colours now use the Sphere palette and doors can be shut on people in the doorway (both toward Sphere). Monsters entering houses: does it match the Sphere feel? See [[House Access]].

## Related
[[Combat Config]] · [[Spell Config]] · [[Bandage Config]] · [[Regen System]] · [[How RunUO Works]]

- Field spells (Wall of Stone, Fire, Poison, Paralyze, Energy Field) can be cast in guarded towns, as on most Sphere shards, so town fights use fields too. See [[Field Spells]].
- Blade Spirits, daemons, elementals and Energy Vortex can be summoned in town too, but the caster goes criminal and anyone can call guards on the summons. See [[Town Guards]].
- Guards run in from a few tiles away instead of appearing on top of you, teleport onto you every 3–5 s in town, chase you anywhere for up to 3 minutes (unless dispelled), and catch every grey and red in range; idle guards and vendors spot criminals by themselves. See [[Town Guards]].
