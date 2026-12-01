# Skill Emotes

#system

## Overview
Overhead emotes in dark red `0x26` (the monster / murderer name colour). **The player sees a first-person line** ("You begin tinkering with some ingots", "You have finished tinkering the mortar and pestle"), **everyone else sees the "You see Storm…" line**. `SkillEmotes.EmoteSplit` sends the two. Sent as **ASCII**, so they use the shard font like every other label (see [[Display Tweaks#NPC speech font]]). Code: `Scripts/Misc/SkillEmotes.cs`. Bandage emotes are in [[Bandage Config#Emotes]].

## Crafting
Start (when the craft timer begins) / success / skill-check fail, as others see them. The crafter sees the same with "You begin…" / "You have finished…" / "You…" (alchemy: "You complete the potion"). `{res}` is the first resource of the item, `{item}` is the item's name.

| Skill | Start | Success | Fail |
|---|---|---|---|
| Alchemy | You see Storm grinding the {res} in her mortar | You see Storm complete the potion | You see Storm toss the failed potion away |
| Blacksmithy | You see Storm hitting some {res} with her hammer | You see Storm finish forging the {item} | You see Storm ruin the metal |
| Tinkering | You see Storm tinkering with some {res} | You see Storm finish tinkering the {item} | You see Storm fumble and ruin the parts |
| Carpentry | You see Storm sawing and shaping some {res} | You see Storm finish building the {item} | You see Storm split the wood |
| Tailoring | You see Storm cutting and stitching some {res} | You see Storm finish sewing the {item} | You see Storm tear the material |
| Bowcraft | You see Storm carving some {res} | You see Storm finish crafting the {item} | You see Storm snap the wood |
| Inscription | You see Storm inscribing a scroll | You see Storm finish inscribing the {item} | You see Storm smudge the ink and ruin the scroll |
| Cooking | You see Storm preparing some {res} | You see Storm finish cooking the {item} | You see Storm burn the food |
| Cartography | You see Storm drawing a map | You see Storm finish drawing the {item} | You see Storm ruin the map |
| Glassblowing | You see Storm blowing some molten glass | You see Storm finish blowing the {item} | You see Storm shatter the glass |
| Masonry | You see Storm chiseling some {res} | You see Storm finish carving the {item} | You see Storm crack the stone |

"her" / "his" follows the player's gender. Hooks: `CraftItem.Craft` (start), `CraftItem.CompleteCraft` (success and fail).

## Animal Taming
- Start: you see "You begin to tame the mustang", others "You see Susruss begin to tame the mustang" (replaces the old green taming messages)
- Success: "You successfully tame the mustang" / "You see Susruss successfully tame the mustang"
- Fail: "You fail to tame the mustang" / "You see Susruss fail to tame the mustang"

## Poisoning
- Success: "You apply the poison to the kryss" / "You see Storm apply the poison to the kryss"
- Fail: "You fail to apply the poison" / "You see Storm fail to apply the poison"

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Hue | 0x26 | `SkillEmotes.Hue` |

## Files
- `Scripts/Misc/SkillEmotes.cs` (new)
- `Scripts/Engines/Craft/Core/CraftItem.cs`, `Scripts/Skills/AnimalTaming.cs`, `Scripts/Skills/Poisoning.cs`

## Known issues
- [ ] Test the lines in game for each craft skill; some first resources may read oddly.

## Eating
- You see "You begin to eat some cake"; others see "You see Storm eat some cake". The food name comes from the item, with "a" / "an" when the tiledata says so ("an apple"), otherwise "some". Hook: `Food.Eat` (every food, bowls and bento boxes included).

## Crafting sounds
| Skill | While crafting | On success | On fail |
|---|---|---|---|
| Alchemy | mortar 0x242 | bottle filling 0x240 | |
| Blacksmithy | anvil 0x2A (1–5 hits) | pack drop 0x48 | |
| Tinkering | tinker 0x241 | pack drop 0x48 | |
| Carpentry | hammer/saw 0x23D (×2) | 0x23D | 0x23D |
| Tailoring | scissors 0x248 | pack drop 0x48 | |
| Bowcraft | carving 0x55 | pack drop 0x48 | |
| Inscription | quill 0x249 | pack drop 0x48 | |
| Cartography | quill 0x249 | pack drop 0x48 | |
| Glassblowing | bellows 0x2B | pack drop 0x48 | glass breaking 0x41 |
| Cooking | sizzle 0x225 | pack drop 0x48 | |
| Masonry | chisel 0x23D | pack drop 0x48 | |

Everyone nearby hears the crafting sounds (`PlaySound`). The **pack drop is heard only by the crafter** (`SendSound`).

Code: each `Engines/Craft/Def*.cs`, `PlayCraftEffect` and `PlayEndingEffect`.

