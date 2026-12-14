# Spell Config

#system #spells

Part of the [[Combat Config|`[combat`]] gump, **Spells** tab. Code: `Scripts/Misc/SpellConfig.cs`. Also saves to `Data/SpellConfig.xml`. The shipped tables are **Overdue5's** numbers.

## Cast times (seconds)
| Circle | Book & scroll | PvP (slow-cast region: a [[Region Controller]] with FizzlePvP) | Book mana | Scroll mana |
|---|---|---|---|---|
| 1st | 0.75 | 0.75 | 4 | 2 |
| 2nd | 1.00 | 1.80 | 6 | 3 |
| 3rd | 2.10 | 2.10 | 9 | 5 |
| 4th | 2.10 | 2.10 | 11 | 6 |
| 5th | 3.20 | 3.20 | 14 | 7 |
| 6th | 3.20 | 3.20 | 20 | 10 |
| 7th | 3.20 | 3.20 | 40 | 20 |
| 8th | 4.30 | 4.30 | 50 | 25 |

(Circle defaults; a spell's own entry in the per-spell table wins for both.)

- **Wand** cast time: 1.5 s, any circle
- **Scrolls cast exactly like the book**: same cast time (book or per-spell), same damage, same skill check, same magery requirement. The one difference is mana: book mana ÷ **Scroll mana divisor** (`ScrollManaDivider`, default 2), rounded up. No reagents; the scroll is used up only when the spell goes off. The old per-circle scroll cast times are unused.

## Rules
| Setting | Default | Meaning |
|---|---|---|
| Use Spell Config | true | Off = stock RunUO casting |
| Staff cast free | true | Staff cast instantly with no mana |
| **No skill fizzle** | **true** | Sphere rule: if you have the skill, it never fizzles |
| Enforce skill req | true | Refuse spells you lack the magery for |
| Fizzle step / spread / low scalar / high divisor | 14.3 / 20 / 1.25 / 5.6 | Only matter if No skill fizzle is off |
| Scroll circle bonus | 2 | Unused: scrolls use the book's fizzle check |

- **Hidden casting:** starting a cast does not reveal you. You are revealed when the spell goes off (`Spell.CheckSequence`, only for spells with `RevealOnCast`). A fizzle (including a broken or replaced cast) reveals you (`Spell.DoFizzle`, `RevealOnFizzle`).
- **Fizzles cost no mana:** a spell that fizzles because its target went out of range, out of sight or died during the cast takes no mana (`Spell.LostTargetCostsMana` false; true restores the old mana loss). A failed skill roll never took mana either; mana is only spent when the spell actually goes off (`Spell.CheckSequence`).
- **Invisibility** lasts until you reveal yourself (no timer), the same as the potion. See [[Potions#Invisibility potions]].

- **Explosion** hits instantly when the cast finishes (`ExplosionSpell.ExplosionDelay = 0`; stock waited 2.5 s).

- **8th circle summons** (Air, Earth, Fire, Water Elemental, Summon Daemon) take **4 follower slots** of your 5. Checked when you start the cast and again as it goes off (`SummonSlots` in each `Scripts/Spells/Eighth/*.cs`; the creatures' `ControlSlots` are 4).

## Magic resist
| Setting | Default |
|---|---|
| Resist flat divisor | 5 (resist ÷ 5 is the minimum resist chance) |
| Caster offset / divisor | 20 / 5 |
| Circle penalty | 5 per circle |
| Final divisor | 2 |
| Resist gain cap | 30 |
| Resist flat at skill | 100 (GM resist takes exactly table damage) |
| Resist shortfall bonus | up to +15% damage vs 0 resist |

## Related
- Casting order and walking while casting: [[Sphere Style]]
- Spell range 17: [[Spell Range]]
- Line of sight and fizzling when the target ducks behind cover: [[LOS System]]

## INX spells
Scrolls use the book formulas (INX's scroll variants are off).

`[combat` → Sphere → **INX spells** (`UseInxSpells`), on in the **INX 2** preset. Code: `Scripts/Misc/InxSpellTable.cs`. When it's on, it comes before the flat Sphere rolls in the table above.

Damage spells have no resist roll. Eval Int against Magic Resist is built into each formula, as (eval − resist) cut to a whole number:

| Spell | Formula | GM eval vs 0 / 50 / GM resist |
|---|---|---|
| Magic Arrow | 1 + gap / 15 | 7 / 4 / 1 |
| Harm | 21 + gap / 12, full damage at any range | 29 / 25 / 21 |
| Fireball | 14 + gap / 10; vs players +8 under 30 AR, +4 under 40, +2 under 45 | 24 / 19 / 14 |
| Lightning | 16 + gap / 12 | 24 / 20 / 16 |
| Mind Blast | 30 + gap / 10, + (Dex − Int gap) / 8 vs players; drains 3 mana (4 vs players) | 40 / 35 / 30 |
| Energy Bolt | (44 − resist / 10) × eval / 100. INX's ×2 − AR vs players is left out | 44 / 39 / 34 |
| Explosion | 60 + gap / 12. INX's armor curve vs players is left out | 68 / 64 / 60 |
| Flame Strike | 17 + (eval × 3 − resist) / 8 + 5; vs players +1 under each of 55 / 45 / 35 / 25 AR | 59 / 53 / 47 |
| Chain Lightning | 40 to 74 split between targets, halved on a resist | |
| Meteor Swarm | 27 to 48 split between targets, halved on a resist | |

- **Resist roll** (Poison, Paralyze, Chain, Meteor, Mana Vampire): the shipped resist settings above are already INX's.
- **Paralyze:** 30 s + magery / 4 (55 s at GM), × 0.65 when resisted.
- **Mana Drain:** never resisted. 18 + (eval − resist) / 10 from players, 32 more from anything else, handed back after 12 s, once per target at a time.
- **Mana Vampire:** 98% resisted, otherwise takes all the target's mana (already the case here).
- **Poison:** fully resisted unless the caster has 100 Poisoning (already the case here).
- INX uses a separate spell armour figure; this server uses the normal armour rating.
- Energy Bolt and Explosion get only the slight cut from [[Combat Config#Spell armor]], like every other spell.
- INX Explosion hits an area; here it stays single target.

## Dispel
Code: `Scripts/Spells/Sixth/Dispel.cs` (`StripEffects`).

- **Summoned creatures:** banished as before (magery vs the creature's dispel difficulty).
- **Anyone else** (yourself, another player, an NPC or monster): every lasting spell effect is removed, good or bad, **except poison**:
  - Stat buffs and curses: Bless, Strength, Agility, Cunning, Clumsy, Feeblemind, Weaken, Curse, Mass Curse, and stat potions (they share the same slots)
  - Protection, Arch Protection, Reactive Armor, Magic Reflection
  - Night Sight, Paralyze, Incognito, Polymorph, Invisibility (reveals them)
- On yourself it's not a harmful act; on anyone else it is (same as casting an attack spell on them).
- Protection, Arch Protection and Night Sight now keep their expiry timers so Dispel can stop them; otherwise an old timer could cut a fresh recast short.

