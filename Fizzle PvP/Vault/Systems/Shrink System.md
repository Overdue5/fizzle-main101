# Shrink System

#system

Turns pets into statues you can carry. Code: `Scripts/Custom/Potions/ShrinkPotionCore/`.

## Potions (thrown, not drunk)
Double-click and pick **your own** pet. The bottle is thrown (0.7 s flight), breaks, and the pet becomes a statue.
| Potion | Takes | Karma |
|---|---|---|
| Shrink potion | Plain animals (no hue) | none |
| Greater Shrink Potion | Any animal, any colour | −1000 |
| Advanced Shrink potion | Animals + monsters (needs 100 Animal Lore for monsters) | −1000 |

- You can't shrink a pet out of a fight it's losing.
- The potion is only used up if the shrink actually happens.
- Drinking one just says to use it on a pet. Shrink potions **don't** use the [[Potions|drink cooldown]].

## The statue (`ShrunkPet`)
- Double-click to release. The pet calls out in its own voice.
- It's **ordinary loot**: it drops on death and whoever holds it can release the pet as their own.
- The pet is held on the internal map like a stabled pet. **Deleting the statue deletes the pet.**
- **Statue art = the `[add` menu graphic.** `ShrinkTable.LookupByType` reads `Data/objects.xml` (the file the `[add` gump uses) once and matches the pet's type, e.g. Nightmare → 9628 (0x259C), Horse → 9624, Polar Bear → 8417. Only creatures missing from that file fall back to the old tables (mount figurine art, then body), and then to a deed. The statue takes the pet's hue.
- **Colour variants by body** (`m_BodyOverrides` in `ShrinkTable.cs`) win over everything:

| Body | Creature | Statue |
|---|---|---|
| 0xE2 | gray horse (mount 0x3EA0) | 0x211F |
| 0xC8 | light brown horse (mount 0x3E9F) | 0x2124 |
| 0xE4 | brown horse (mount 0x3EA1) | 0x2121 |
| 0xCC | dark brown horse (mount 0x3EA2) | 0x2121 (8481, owner) |
| 0xD2 | desert ostard | 0x2135 |
| 0xDA | frenzied ostard | 0x2136 |
| 0xDB | forest ostard | 0x2137 |
| 0xD9 | dog | 0x2122 (8482) |

- The body overrides are also used by the "all release" menu and the Polymorph menu (`ShrinkTable.TryGetBodyOverride`). The Summon Creature menu's **Horse** icon uses the same statue a shrunken horse gets (`ShrinkTable.LookupStatue`, light brown horse 0x2124); the other creatures there still use the stock `Data/shrink.cfg` icons.
- **Type overrides** (`m_Overrides`) come next, then the `[add` graphic.
- [ ] Confirm in game. Bodies confirmed by the owner: 0xE2 gray, 0xC8 light brown, 0xCC dark brown (0xE4 brown by elimination). Light brown / brown statues swapped on the owner's report. Dark brown set to 0x2121 by the owner (0x2120 is light tan), so brown and dark brown currently share 0x2121.
- Statues made before this are switched to the `[add` graphic on load (`ShrunkPet.Deserialize`).

## Staff
`[shrink` (GameMaster): target any creature, no restrictions.

## Settings (`ShrinkConfig` in `ShrinkCore.cs`)
Sounds 0x201 / glass 0x207, smoke 0x3728, ThrowSpeed 7, ThrowDelay 0.7 s, KarmaLoss 1000, AdvancedLoreRequired 100, AdvancedRequiresLoreAlways false, PetSoundOnRelease true.
