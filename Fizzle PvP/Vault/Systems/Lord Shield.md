# Lord Shield

#system #rewards

## Overview
A one-time reward for reaching **10,000 fame** (the Lord/Lady rank, see [[Display Tweaks#Noble ranks]]). A gump offers a choice between a **Chaos** or an **Order** shield; the choice can't be undone, and each character can claim once. The gump pops up **the moment fame reaches 10,000** (any source: kills, quests, `[set fame`; hooked in `PlayerMobile.OnFameChange`, so no relog needed), on login (after 3 s), and on later fame gains until claimed. Cancel to decide later and reopen with `[LordShield`.

The gump is styled like the classic UO event gumps: grey stone frame, a crest with both shields at the top, a scrolling stone text box with the rules, and **Shield of Chaos / Shield of Order / Cancel** buttons along the bottom. A confirm gump follows the pick.

The shield is **blessed** and bound to its owner (no one else can equip or use it). It grows by **absorbing souls**: wield it, double-click it (or type `[Absorb`) and target a corpse within 3 tiles.
- **Chaos** feeds only on *good* creatures (karma > 0). **Order** feeds only on *evil* creatures (karma < 0).
- You need kill credit (killer, your pet/summon was the killer, or you're among the aggressors).
- Summoned and tamed creatures don't count, nor anything under 2,500 fame.
- Souls gained = creature fame ÷ 500 (at least 1). Each corpse gives its soul once.
- The corpse is **destroyed** and its movable contents are dropped on the ground.
- At **level 5** the shield stays equipped while casting.
- Shields are **unhued** at every level (the level hues were removed; old shields lose their hue on load).

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| LordFame (claim threshold) | 10,000 | `LordShieldSystem` |
| MinCreatureFame | 2,500 | `LordShieldSystem` |
| FamePerSoul | 500 | `LordShieldSystem` |
| Souls for levels 1–5 | 0 / 1,000 / 2,500 / 5,000 / 10,000 | `LevelSouls` |
| Armor for levels 1–5 | 32 / 35 / 38 / 41 / 44 | `LevelArmor` |
| Parry chance / melee absorb | 67% / 67% of a normal shield (also stock Chaos & Order shields) | `ChaosOrderParryPercent` / `ChaosOrderMeleeAbsorbPercent` in `[combatconfig` Sphere tab |
| CastLevel (keep shield while casting) | 5 | `LordShieldSystem` |
| AbsorbRange | 3 tiles | `LordShieldSystem` |
| Chaos / Order item art | 0x1BC3 / 0x1BC4 | `LordShields.cs` |
| Choice gump size | 430 × 400 | `LordShieldGump.cs` |
| Gump frame / crest art | 9250 / 1417 | `FrameBackground` / `CrestImage` in `LordShieldGump.cs` |

Claims are saved by character serial in `Saves/World/LordShield/Claimed.bin` (outside the world save), written on every world save.

Wisps were made innocent, **good** creatures (fame 8,000, karma 8,000) in the same pass, so a wisp is worth 16 souls to a Chaos shield, but attacking one flags you criminal.

## Commands
| Command | Who | What |
|---|---|---|
| `[LordShield` | Player | Reopen the choice if earned and not yet claimed |
| `[Absorb` | Player | Absorb a corpse's soul with the wielded shield |

## Files
- `Scripts/Custom/Rewards/LordSheild/LordShieldSystem.cs` (rules, claims, commands)
- `Scripts/Custom/Rewards/LordSheild/LordShields.cs` (the two shields)
- `Scripts/Custom/Rewards/LordSheild/LordShieldGump.cs` (choice + confirm gumps)
- `Scripts/Mobiles/PlayerMobile.cs` (`OnFameChange` calls `CheckLord`)
- `Scripts/Mobiles/Monsters/Misc/Magic/Wisp.cs`

## Known issues
- [ ] Absorbing drops the corpse's loot on the ground, where anyone can take it (it skips corpse loot rights).
- [ ] `Claimed.bin` is separate from the world save: restoring an older save can leave claims out of step with shields.
- [ ] A level 5 shield (AR 44) kept while casting is a big PvP edge. See [[Sphere Style]].
