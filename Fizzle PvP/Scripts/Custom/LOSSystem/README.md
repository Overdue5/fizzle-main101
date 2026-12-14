# LOS System

Makes chosen graphics block **line of sight only**. Add a counter once and every
counter in the world — statics baked into the map and items placed on top of it, on
every facet — blocks sight. Real tile heights, walkability and item placement are
never touched.

## Files (all in this folder)

| File | What it does |
| --- | --- |
| `LOSTiles.cs` | The list of blocked graphics (`LOSTileEntry` + `LOSTiles`) and its world-save carrier |
| `LOSCore.cs` | `LOSConfig` tunables, the sight maths, and the `Map.LineOfSight` hook |
| `LOSGump.cs` | Main gump: the blocked graphics list, plus the per-graphic editor |
| `SightBlocker.cs` | Optional one-spot marker, for a single tile that has no useful graphic |
| `LOSMarkerGump.cs` | The marker list gump |
| `LOSCommands.cs` | `[LOS`, `[LOSAdd`, `[LOSMarkers`, `[LOSHere`, `[LOSRemove`, `[LOSShow`, `[LOSToggle` |
| `LOSCastWatcher.cs` | Fizzles a cast in progress the moment sight to its target is lost |
| `SphereLOS.cs` | Sphere 0.55i style cliff sight: walks tile by tile, a step of more than 16 Z, any impassable tile (walls, trees, tables...) or a door blocks; chairs never do (default cliff mode; `[LOSCliff mode fizzle` for the old rules) |

## Edits made to existing files

Four, all small and commented in place:

1. **`Server/Map.cs`** — added `Map.CustomLOSHandler` / `Map.CustomLOSBlocker` and a
   two-line check at the top of `LineOfSight( Point3D, Point3D )`. Every sight test in
   the server funnels through there.
2. **`Scripts/Spells/Base/Spell.cs`** — one line in `StartTargetFirstCast` starting
   `LOSCastWatcher.Watch`.
3. **`Scripts/Items/Weapons/BaseWeapon.cs`** — one `canSwing` check in `OnSwing`.
4. **`Scripts/Items/Weapons/Ranged/BaseRanged.cs`** — the same check for archery.

The core edit means a full solution rebuild, not just a script recompile.

## Using it

`[LOS` opens the manager. Four ways to list a graphic:

- **Add by target** — click a counter; that ItemID is listed and every counter with
  that graphic in the world blocks sight immediately.
- **Add by ID** — `0x0B4A`, `2890`, a range `0x0B4A-0x0B4F`, or a comma separated mix.
- **Add by name** — type `counter` and every graphic named "counter" in tiledata is
  listed at once. Furniture is usually several graphics (one per facing/piece), so
  this is normally what you want after adding one by target.
- The editor also offers **"Add all N graphics named X"** when the graphic you just
  added has siblings.

Each row shows the art, the ItemID, the tiledata name, the **real** tile height (for
reference — never changed), the **sight** height, and three toggles: statics, items,
active. **Show** flashes every match within 24 tiles so you can confirm the coverage.

Single spots with no useful graphic — a gap between two walls, an open archway — can
still be handled with a marker: `[LOSMarkers`, or `[LOSHere` to drop one at your feet.
Markers are invisible to players, sized in tiles, and listed the same way.

The list is saved with the world, on an invisible carrier item that is created
automatically.

## Behaviour in play

- **Trying to cast at someone behind a blocker** — the cursor refuses on click with
  *"Target can not be seen."*. No mantra, no cast delay, no mana: the spell never starts.
- **Casting, then ducking behind a blocker** — the cast runs normally and sight is
  judged **when the cast timer ends**. Still hidden at that moment: *"Target can not
  be seen."* then *"The spell fizzles."* Back in the open in time: the spell lands.
  (`FizzleDuringCast` turns on the old instant-fizzle behaviour if you ever want it.)
- **Melee and archery** — swings are refused while sight is blocked.
- **The two end tiles never block**, so you can still target the counter you are
  standing at, and standing on a blocked graphic does not blind you.
- **Staff** are exempt, as they already are in `Map.LineOfSight`.

## Tuning

Everything lives in `LOSConfig` at the top of `LOSCore.cs`:

| Setting | Default | Meaning |
| --- | --- | --- |
| `Enabled` | `true` | Master switch (also `[LOSToggle`) |
| `DefaultBlockHeight` | `20` | Sight height given to newly listed graphics |
| `IgnoreWhenInside` | `true` | Standing on a blocked graphic does not blind you |
| `IgnoreHiddenItems` | `true` | Items players cannot see never block |
| `BlockAttacks` | `true` | Melee/archery refused when sight is blocked |
| `FizzleDuringCast` | `false` | Off: sight is judged when the cast ends. On: cast dies the instant sight breaks |
| `FizzleOnlyOnCustomBlockers` | `true` | Only matters with `FizzleDuringCast` on |
| `FizzleConsumesMana` | `false` | LOS fizzle is free |
| `FizzleAppliesRecovery` | `false` | No recovery delay after an LOS fizzle |
| `AffectsCreatures` | `true` | NPCs and pets obey blockers |

Sight height is per graphic, so a hedge can be 12 while a wall run is 20.

## Cost

With an empty list the hook returns on the first line. With entries, a sight test
walks the same tile path `Map.LineOfSight` already walks and checks each static
against a dictionary — one extra pass, no allocation.

## Note on the older `LOSBlocker`

`Scripts/Items/Misc/LOSBlocker.cs` (graphic `0x21A2`) is the stock item and is left
alone. This system's marker item is called **`SightBlocker`** to keep the two apart.
