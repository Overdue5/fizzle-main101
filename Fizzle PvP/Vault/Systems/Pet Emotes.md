# Pet Emotes

#system

## Overview
Tamed animals and mounts emote now and then, in dark red `0x26` like the [[Skill Emotes]]. Everyone nearby sees them. A **mount being ridden never emotes** (no hungry lines, no grunt, no dung); it only emotes once you get off. Only pets of online players are checked, once a minute. Code: `Scripts/Custom/PetEmotes/PetEmotes.cs`.

| When | Emote | Who |
|---|---|---|
| Hungry (loyalty ≤ 50) | *You see the horse looking hungry* / *You see the horse looking around in confusion* (plus the animal's idle sound) | any tamed pet |
| Now and then | *You see the horse grunt and take a poop* (emote only) | horses only (riding horses and pack horses) |
| Very rare | *You see the horse poop* and **horse dung** (0x0F3B / 0x0F3C, `DecoHorseDung`) appears at its feet. It can be picked up and decays off the ground like any item | horses only (riding horses and pack horses) |

A renamed pet uses its own name ("You see Bessie poop").

Loyalty drops 10 an hour unless fed (100 is full), so an unfed pet turns hungry after about 5 hours. Ridden mounts don't lose loyalty.

## Settings & numbers
`[combat` → **Pets** tab.
| Setting | Default | Meaning |
|---|---|---|
| Pet emotes | true | On / off |
| Hungry at loyalty | 50 | Loyalty at or below this is hungry |
| Hungry emote chance | 0.10 / min | About every 10 minutes while hungry |
| Grunt chance | 0.01 / min | About every 100 minutes |
| Poop chance | 0.002 / min | About every 8 hours, drops horse dung |
| Monsters dispel summons (Monsters tab) | false | On = monsters banish summons in melee and cast Dispel on them (stock). Off = never |

## Files
- `Scripts/Custom/PetEmotes/PetEmotes.cs` (new)
- `Scripts/Misc/CombatConfig.cs` (Pet* settings)

## Known issues
- [ ] Test in game: hungry emotes (set a pet's Loyalty low with `[props`), grunt and poop (raise the chances on the Pets tab to test).
