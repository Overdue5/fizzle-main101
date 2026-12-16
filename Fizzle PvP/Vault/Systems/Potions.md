# Potions

#system

## Overview
Every potion inherits `BasePotion`. Double-click calls `Drink()`; any potion that is actually drunk calls `BasePotion.PlayDrinkEffect()`, which plays the sound, gives back an empty bottle, plays the animation and starts the global cooldown.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Global drink cooldown | **12 s**, shared by all drinkable potions **and wands** | `DrinkCooldown` |
| Wand blocked message | "You must wait before using another wand or potion." | `BaseWand.OnDoubleClick` |
| Cooldown message | "You can't drink another potion yet!" (normal grey) | `OnDoubleClick` |
| On-foot animation | 34 (eat) | `DrinkAnimation` |
| Mounted animation | 28 | `MountedDrinkAnimation` |
| Potions stack | yes | `StackablePotions` |
| Free hand required | no | `EnforceFreeHand` |

- Thrown potions (explosion, conflagration, confusion blast) **ignore** the cooldown.
- **Wands** share it: spending a wand charge starts the 12 s cooldown, and a wand can't be used while it runs (`BaseWand.ConsumeCharge` / `OnDoubleClick`). A wand still has its own 4 s recharge on top.
- The cooldown only starts if the potion is really drunk (e.g. a heal at full HP doesn't trigger it).
- The cooldown resets on server restart. Staff are not exempt.
- Heal potions also keep their own stock 10 s heal lock (shorter than the global one, so it never matters).

## Heal potions (T2A values)
| Potion | Heals |
|---|---|
| Lesser Heal | 3–10 |
| Heal | 6–20 |
| Greater Heal | 9–30 |

## Mana potions (custom)
Hue 100, item 0xF09. Restore a fraction of max mana; refused at full mana.
| Potion | Restores |
|---|---|
| Lesser Mana | 25% |
| Mana | 50% |
| Total Mana | 100% |

## Invisibility potions
The custom **Invisibility potion** (`InvisPotion`, hue 2266, item 3854 / 0xF0E, brewed at 73.5+ Alchemy from 2 Wyrm's Hearts) and the **Invisibility spell** work the same way. It is the **only** invisibility potion: the stock `InvisibilityPotion` is retired (can't be `[add`ed) and any saved in the world turn into `InvisPotion` stacks of the same size, in the same place, when the world loads. The only difference is that the potion hides you the instant you drink it, while the spell has its cast time.
| Rule | Value |
|---|---|
| Time limit | none; you stay hidden until you reveal yourself |
| On hide | sparkles and hide sound, no chat message; combat and war mode cleared |
| Who sees it | everyone nearby (`InvisEffects.Play`). Anyone who can still see the target gets the sparkles on its body; everyone else gets them on the spot it stands. The sound plays for everyone in range. Works on someone already hidden, e.g. re-casting the spell on yourself |
| Talking | an invisible player can talk without being revealed. Players who can't see you get the line in their chat under your name (whisper 1 tile, normal 15, yell 18). Hiding-skill hiding still reveals on speech |
| Spell words | an invisible caster's spell words reach everyone nearby |
| Fizzle | a fizzled spell reveals you, including a fizzled self-cast Invisibility |
| Auto-retaliate | while hidden and out of war mode, getting hurt doesn't set your combatant, so your character won't swing on its own and reveal you (`PlayerMobile.Combatant`) |
| Using skills | clicking any skill while hidden reveals you at once, however you hid (Hiding, Stealth, spell or potion), even if the skill is on cooldown (`PlayerMobile.AllowSkillUse`). Clicking Hiding while hidden only reveals you; click again to hide. |
| Hidden steps | only **Stealth** gives steps (8–15 random). After Hiding or Invisibility your first step reveals you. Walking and running each use one step; the step after the last reveals you. Works mounted too, so you can stealth on a mount (`PlayerMobile.OnMove`) |
| In combat | Hiding and Stealth can't be used in combat: you have a living combat target within 18 tiles, or someone within 18 tiles is targeting you. Checked on the click and again when the 2 s ends. Grey overhead message: "You are preoccupied with thoughts of battle." (`Hiding.InCombat`) |
| Hiding skill | 2 s delay: the hide attempt happens 2 s after you click (`Hiding.HideDelay`); the 10 s skill timer starts on the click |
| Stealth skill | 2 s delay (`Stealth.StealthDelay`), no need to hide first: a successful roll hides you and gives **8–15 random quiet steps** (`MinSteps`/`MaxSteps`). Still needs 80 Hiding. Armour has no effect: no AR limit, no penalty to the roll |
| Still reveals | moving without enough Stealth, attacking in war mode, poison ticks (stock 40% chance per tick), monsters with Detect Hidden, the Reveal spell, pet commands spoken aloud, using bandages, looting corpses |
| Explosion potions | **5 s throw delay:** after throwing one you can't arm or throw another for 5 s (`BaseExplosionPotion.ThrowDelay`; staff too). Magic Arrow on one (ground or own pack) detonates it. Any explosion potion you set off frees you from paralysis when it blows ([[Paralysis]]). The blast (2 tiles) reveals every hidden player and NPC in it, however they hid, friend or foe, before damage. Players get "You have been revealed!" (`BaseExplosionPotion.RevealHidden`) |
| Debug | `[set RevealDebug true` on a player: each reveal tells them what caused it (not saved) |
| Tracking | `PlayerMobile.Invisible` (not saved) marks spell/potion invisibility; it clears when you are revealed |
| Self-cast | casting Invisibility on yourself never reveals you (no flicker when re-casting while hidden) |
| Buff icon | Hidden (same for both) |
| Casting while hidden | starting a cast keeps you hidden; you are revealed when the spell goes off ([[Spell Config]]) |
| Walked over | players and NPCs walk over you freely: no stamina cost, no shove message, no reveal |

## Shrink potions (custom)
Shrink potion, Greater Shrink Potion, Advanced Shrink potion, all hue 2262 (`ShrinkPotionHue`). Used on pets, not drunk. See [[Shrink System]].

## Files
- `Scripts/Items/Skill Items/Magical/Potions/BasePotion.cs` (cooldown + animation)
- `Scripts/Items/Skill Items/Magical/Potions/*` (stock potions)
- `Scripts/Custom/Potions/` (mana potions, EssenceDust)
- `Scripts/Custom/Potions/InvisPotionCore/InvisPotion.cs`
- `Scripts/Custom/Potions/InvisPotionCore/InvisEffects.cs` (shared hide effect)
- `Scripts/Custom/Potions/ShrinkPotionCore/ShrinkPotions.cs`

## Related
[[Sphere Style]] · [[Timers#Cooldowns without a timer]] · [[Hues, Sounds & Animations]]

## Known issues
- None yet.

## .drink command
`.drink <potion>` drinks the strongest potion of that kind from your backpack (bags inside it count). It goes through the potion's normal double-click, so the 12 s cooldown and every other rule still apply; explosion potions start their throw target as usual. Poison potions are left out. With no name, or a wrong one, it lists the names. File: `Scripts/Custom/Potions/DrinkCommand.cs`.

| Name | Also | Order tried |
|---|---|---|
| heal | yellow, gh | greater, normal, lesser |
| cure | orange, gc | greater, normal, lesser |
| refresh | red, stam, stamina | total, normal |
| mana | blue | wind soul total mana, total, normal, lesser |
| strength | str, white | greater, normal |
| agility | agi, dex | greater, normal |
| nightsight | ns, night | — |
| explosion | explo, purple, ex | greater, normal, lesser |
| invis | invisibility | — |
| shrink | | advanced, greater, normal |
