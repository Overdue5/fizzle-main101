# LOS System

#system #pvp

Makes chosen graphics (counters, tables, pillars) **block line of sight only**. You can still walk and place items as normal. Great for PvP arenas and town fights. Full README: `Scripts/Custom/LOSSystem/README.md`.

## Commands (GameMaster)
| Command | Does |
|---|---|
| `[LOS` | Manager gump: list of blocked graphics + editor |
| `[LOSAdd` | Add a graphic by targeting it |
| `[LOSMarkers` | List invisible single-spot markers |
| `[LOSHere` | Drop a marker at your feet |
| `[LOSRemove` | Remove |
| `[LOSShow` | Flash every match within 24 tiles |
| `[LOSToggle` | Master on/off (Administrator) |
| `[LOSCliff` | Cliff blocking: `on`, `off`, `step <z>`, `diff <z>`, `window <tiles>`, `stairs`, `floors`, `show`, `info` (target a tile: land ID, corner heights, statics and their flags) (Administrator). Changes are live at once and saved to `Data/LOSCliffConfig.xml`, which overrides the code defaults |

Add graphics by **target**, by **ID** (`0x0B4A`, `2890`, ranges `0x0B4A-0x0B4F`, comma lists) or by **name** (`counter` adds every tiledata graphic named "counter"). Each entry has its own sight height and statics / items / active toggles.

## In play
- Casting at someone behind a blocker: *"Target can not be seen."* No mana, no delay, the spell never starts.
- Casting, then the target ducks behind cover: sight is checked **when the cast finishes**. Still hidden means *"Target can not be seen."* and the spell fizzles. (`FizzleDuringCast` restores instant fizzle.)
- Melee and archery swings are refused while blocked.
- The tiles at both ends never block, and staff are exempt.

## Cliffs and ledges
Stock UO sight only stops a line that runs *into* the ground, so from the top of a cliff you could target and hit someone at the foot of it. Now, when two people stand at different ground heights and the line between them crosses a **cliff edge**, it's blocked both ways (spells, targeting, melee, archery).
- A cliff edge is a land tile whose corners differ by `CliffStepHeight` or more, or a drop of that much within `CliffWindow` (3) tiles along the line, so two-tile slopes count too.
- Only blocks when the two ground heights differ by `CliffMinHeightDifference` or more, so people on the same level aren't blocked by a ledge beside them.
- Heights are **standing heights**: a floor, road or bridge static on a tile counts instead of the land under it (town paving often sits on much lower land). **Stairs never count** (`CliffIgnoreStairs`): stair tiles are skipped, and if either person is on stairs the check is off.
- **Natural ground only** (`CliffOnlyOnLand`, `[LOSCliff floors`): if either person stands on a built floor (inside a building, a platform, a paved square) the cliff check is off and normal sight rules apply.
- Touching tiles are never blocked. Eye height doesn't matter. Cave void tiles are skipped.
- `[LOSCliff show` flashes every tile that counts as a cliff edge within 18 tiles, for tuning.

## Tuning (`LOSConfig` in `LOSCore.cs`)
`Enabled` true · `DefaultBlockHeight` 20 · `IgnoreWhenInside` true · `IgnoreHiddenItems` true · `CliffBlocking` true · `CliffStepHeight` 8 · `CliffMinHeightDifference` 10 · `CliffIgnoreStairs` true · `CliffOnlyOnLand` true · `CliffWindow` 3

## Core edits (needs a full rebuild)
`Server/Map.cs` (LOS hook), `Scripts/Spells/Base/Spell.cs`, `Scripts/Items/Weapons/BaseWeapon.cs`, `Scripts/Items/Weapons/Ranged/BaseRanged.cs`. The list is saved with the world on an invisible carrier item.
