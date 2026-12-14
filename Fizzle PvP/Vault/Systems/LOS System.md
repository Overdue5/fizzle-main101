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
| `[LOSShow` / `[LOSBlocker show` | Flash every listed blocker within 18 tiles, one flash per tile on top of the highest listed piece (white: map statics, yellow: placed items), at most 600; also shows tile markers. `[LOSShow cliff` runs `[LOSCliff show` (Administrator) |
| `[LOSToggle` | Master on/off (Administrator) |
| `[LOSCliff` | Cliff blocking: `on`, `off`, `mode sphere` / `mode fizzle`, `walls`, `doors` (Sphere mode toggles), `step <z>`, `diff <z>`, `window <tiles>`, `stairs`, `floors`, `show`, `info` (target a tile: land ID, corner heights, statics and their flags) (Administrator). Changes are live at once and saved to `Data/LOSCliffConfig.xml`, which overrides the code defaults |

Add graphics by **target**, by **ID** (`0x0B4A`, `2890`, ranges `0x0B4A-0x0B4F`, comma lists) or by **name** (`counter` adds every tiledata graphic named "counter"). Each entry has its own sight height and statics / items / active toggles.

**Default list (Sphere 0.55i):** the `[LOS` list is what decides which objects block sight. Its default is the Sphere 0.55i set, built from tiledata: every door, and every graphic marked impassable that is taller than 0 and isn't water (walls, trees, rocks, tables, counters, chests, statues...), with chairs and benches left out, about 9,700 graphics (each noted "Sphere 0.55i default"). The **Default** button on the gump (bottom row, asks to confirm) empties the list and puts this set back, removing anything you added or changed. The first time the server loaded this change, the old hand-made list was replaced by the default (`LOSPersistence` version 2 remembers that it was done). In Sphere mode a listed graphic blocks when the sight walk crosses it at about foot level, and the per-graphic sight height isn't used (in Fizzle mode list entries block the straight sight line up to their sight height, as before). Taking a graphic off the list, or switching it off, stops it blocking; adding any graphic makes it block. Rock and mountain land still blocks automatically, it isn't on the list.

## In play
- Casting at someone behind a blocker: *"Target can not be seen."* No mana, no delay, the spell never starts.
- Casting, then the target ducks behind cover: sight is checked **when the cast finishes**. Still hidden means *"Target can not be seen."* and the spell fizzles. (`FizzleDuringCast` restores instant fizzle.)
- Melee and archery swings are refused while blocked.
- The tiles at both ends never block, and staff are exempt.

## Cliffs and ledges
**Sphere mode (default, `CliffSphereMode` true)**: works like Sphere 0.55i's line of sight (classic `CChar::CanSeeLOS`), ported from the Sphere source the 0.56 branch was started from (built on 0.55) in `Scripts/Custom/LOSSystem/SphereLOS.cs`. Instead of a straight 3D line, sight **walks** from your feet towards the target one tile at a time, the way a person would. On each tile it finds the height you would end up standing at (Sphere's gravity check: the highest floor, land, stair or surface you can step onto from where you are). Sight is blocked when:
- one step changes height by **more than 16** (Sphere's `PLAYER_HEIGHT`), up or down. That's a cliff or ledge. Hills, slopes and stairs go up in small steps, so they never block;
- the next tile has a graphic **on the `[LOS` list** at about foot level: by default walls, trees, rocks, tables, counters, chests, statues, forges and everything else tiledata marks impassable. Chairs and benches never block (Sphere's chair list). Full list: [[Sphere LOS Blockers]] (`SphereWallsBlock`, `[LOSCliff walls`);
- **Fizzle addition, steep land:** the next tile is bare land (no floor, road, stairs or water on it) whose corners are 10 or more apart. That is the steep part of a cliff face that isn't rock land, where Sphere 0.55i would let sight through because each step is 16 or less. Ordinary hills are 8 or less. `[LOSCliff steep <n>` changes the threshold, `[LOSCliff steep off` turns it off for pure Sphere (`SphereSteepLand`, saved as `SphereSteep`). `[LOSCliff show` marks these tiles blue like rock.
- the next tile has a **door**, open or shut (`SphereDoorsBlock`, `[LOSCliff doors`);
- a diagonal step has **both** side tiles blocked (a wall corner);
- the walk stops on the tile next to the target; if your height there and the target's differ by **more than 16**, it's blocked. So even standing right next to a ledge, someone more than 16 above or below can't be hit.

Direction of each step uses Sphere's old rule: straight when one axis is more than twice the other, otherwise diagonal. Hidden items are skipped (`IgnoreHiddenItems`). Applies to spells, targeting, melee and archery, for players and creatures; staff are exempt. `[LOSCliff show` (Sphere mode) flashes, within 18 tiles: **red** on walkable ground with a step of more than 16 up or down to any of its 8 neighbours (both the top and the foot of a cliff), and **blue** on impassable rock or mountain land where it meets walkable ground (Sphere blocks those because they are impassable, whatever their height; not shown when `[LOSCliff walls` is off). Markers sit at the standing height. `[LOSCliff info` says for each static on a tile whether Sphere mode treats it as blocking.

**Fizzle mode** (`[LOSCliff mode fizzle`): the older Fizzle rules, kept so you can switch back:
- A cliff edge is a land tile whose corners differ by `CliffStepHeight` or more, or a drop of that much within `CliffWindow` (3) tiles along the line, so two-tile slopes count too.
- Only blocks when the two ground heights differ by `CliffMinHeightDifference` or more, so people on the same level aren't blocked by a ledge beside them.
- Heights are **standing heights**: a floor, road or bridge static on a tile counts instead of the land under it. **Stairs never count** (`CliffIgnoreStairs`).
- **Natural ground only** (`CliffOnlyOnLand`, `[LOSCliff floors`): if either person stands on a built floor the cliff check is off.
- Touching tiles are never blocked. Cave void tiles are skipped.

## Tuning (`LOSConfig` in `LOSCore.cs`)
`Enabled` true · `DefaultBlockHeight` 20 · `IgnoreWhenInside` true · `IgnoreHiddenItems` true · `CliffBlocking` true · `CliffStepHeight` 8 · `CliffMinHeightDifference` 10 · `CliffIgnoreStairs` true · `CliffOnlyOnLand` true · `CliffWindow` 3 · `CliffSphereMode` true · `SphereWallsBlock` true · `SphereDoorsBlock` true (Sphere step limit 16 and end check "more than 16" are constants in `SphereLOS`)

## Core edits (needs a full rebuild)
`Server/Map.cs` (LOS hook), `Scripts/Spells/Base/Spell.cs`, `Scripts/Items/Weapons/BaseWeapon.cs`, `Scripts/Items/Weapons/Ranged/BaseRanged.cs`. The list is saved with the world on an invisible carrier item.
