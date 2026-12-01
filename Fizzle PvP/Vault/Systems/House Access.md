# House Access

#system #houses

## Overview
Two changes to how houses and doors behave:
- **Monsters and NPCs ignore house restrictions.** Any untamed, unsummoned creature (`HouseRegion.IsWildCreature`) can walk into any house and open its doors, public or private. Tamed pets and summons keep the normal rules.
- **A manual door close always works**, even with people or items in the doorway, so you can shut a door on someone. The 20-second auto-close still waits for a clear doorway.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Wild creature test | `BaseCreature`, not `Controlled`, not `Summoned` | `HouseRegion.IsWildCreature` |
| Creatures can open house doors | yes | `HouseDoors.cs` (`BaseHouseDoor.CheckAccess`) |
| Manual close ignores mobiles | yes | `BaseDoor.Use` |
| Auto-close ignores mobiles | no | `BaseDoor.CanClose()` |

## Files
- `Scripts/Regions/HouseRegion.cs`
- `Scripts/Items/Construction/Doors/HouseDoors.cs`
- `Scripts/Items/Construction/Doors/BaseDoor.cs`

See also [[House Front Yard]].

## Known issues
- [ ] Monsters can now follow players into houses (and vendors/NPCs can wander in). Test that nothing camps inside houses.

## Vendor rental contracts
`Items/Deeds/VendorRentalContract.cs`. Rental contracts work in classic houses (`AllowClassicHouses = true`); stock only allowed them in AOS-rules houses, which this shard never has. The house must still be **public** (toggle it in the house sign menu). If a rented vendor is removed with rent still uncollected, the gold goes to the house owner's bank box (`RentedVendor.Destroy`). Classic houses have no vendor-count limit.

