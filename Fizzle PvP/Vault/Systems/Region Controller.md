# Region Controller

#system

## Overview
**Custom Regions in a Box V4.0**, ported from Imagine Nation (`jyourstone/imaginenation`, `Scripts/Custom/Adds/Others/Custom Regions in a Box V4.0`). A GM places a **Region Controller** stone, draws one or more boxes on the map, and sets rules for everything inside: PvP, harmful / beneficial acts, spells and skills allowed, potions, looting, death handling, logout, music, light and more.

Code: `Scripts/Custom/RegionInABox/` (CustomRegion.cs, RegionControl.cs, RegionBounds.cs, RegionControlGump.cs, RemoveAreaGump.cs, RestrictGump.cs).

## How to use
1. `[add RegionControl` and place the stone (GM, item 5609).
2. Double-click it: **Add area** and drag a box on the map (repeat for more boxes), **Remove area**, restrict **spells** / **skills**.
3. `[props` the stone for every rule (names are self-explanatory: AllowPvP, AllowHarmPlayer, CanHeal, CanUsePotHeal, NoPlayerItemDrop, ResPlayerOnDeath, LogoutMove, ShowEnterMessage, LightLevel, Music, ...).
4. `[RegionBounds` (GM) shows the bounds of the region you stand in.

## Fizzle changes to the port
- Shrink checks use our shrink system: **CanUnshrink** blocks `ShrunkPet`, **CanUsePotShrink** blocks `BaseShrinkPotion` (was Xanthos).
- **FizzlePvP** is wired to `MagerySpell.IsInFizzleRegion()`: inside a region with it ticked, spells use the **PvP cast** times from the Spells tab of `[combat` (see [[Spell Config]]).
- INX's `AllowTrade` region hook doesn't exist here, so that override was dropped.
- The logout-move timer is kept in a table in `CustomRegion` instead of an INX `PlayerMobile` field.

## Settings & numbers
| Setting | Where |
|---|---|
| All region rules | `[props` on the Region Controller |
| PvP cast times used with FizzlePvP | `[combat` → Spells → PvP cast 1st..8th |

## Files
- `Scripts/Custom/RegionInABox/*.cs` (new)
- `Scripts/Spells/Base/MagerySpell.cs` (`IsInFizzleRegion`)

## Known issues
- [ ] These controller options are only read by other Imagine Nation code and **do nothing here yet**: AllowSkillGain, AllowSpecialAttacks, CanCutCorpse, CanPlaceVendors, CanRessurect, HasAttackPenalty, LokiPvP, NoFameLoss, NoItemDrop, NoPlayerCorpses.
- [ ] Compile and test in game: place a controller, add an area, toggle AllowPvP and FizzlePvP.
