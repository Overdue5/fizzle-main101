# House Front Yard

#system

## Overview
The first tile outside the front (south) wall of every house belongs to the house, along the whole front. That is the steps row beside the steps, the tile in front of the steps, and the tiles in front of recessed walls (like the door notch on a keep). Works for all houses: small houses, towers, keeps, castles and custom (foundation) houses.

- Co-owners can **lock down**, and the owner can **secure**, items standing on that row.
- **Player vendors and barkeeps** can be placed on that row too, with the same rules as inside (house must be public, owner/friend rules). They keep their house after a restart (`BaseHouse.FindVendorHouseAt`).
- Locked and secured items there **do not decay** and get the same access rules as items inside (secure containers stay secure).
- Friends can say the house speech commands ("I wish to lock this down", "I wish to secure this" ...) while standing on that row.
- The row is part of the house region, so **no other house can be placed on it**.
- Players are **not** treated as inside the house there: no ejecting or banning someone standing on it, no instant logout, no private-house kick.

How it is found: for each column of the house, the code finds the southern-most built tile (ignoring roofs and signs) and takes the tile just south of it. Working per column handles recessed fronts on keeps, castles and custom houses.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| `FrontYardDepth` | 1 tile | `BaseHouse.cs` |
| `FrontYardZBelow` | 10 below house Z | `BaseHouse.cs` |
| `FrontYardZAbove` | 20 above house Z | `BaseHouse.cs` |

## Files
- `Scripts/Multis/BaseHouse.cs`: `GetFrontYardRows`, `FrontYardAreas`, `IsInFrontYard`, `IsInsideOrFrontYard`; `LockDown`, `AddSecure` and `FindHouseAt(Item)` use them.
- `Scripts/Multis/BaseHouse.cs`: `FindVendorHouseAt` (inside or front yard) used by `PlayerVendorDeed.cs`, `BarkeepContract.cs`, and `PlayerVendor` / `PlayerBarkeeper` on load.
- `Scripts/Regions/HouseRegion.cs`: region area includes the strip; `OnDecay` and speech commands accept it.

## Known issues
- [ ] Side effect: being in the house region, the strip blocks Teleport onto it and untamed creatures can't walk on it (same as the steps already did).
- [ ] Not tested in game yet. Check a small house, a keep and a castle.
