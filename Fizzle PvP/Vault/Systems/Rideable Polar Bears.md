# Rideable Polar Bears

#system

## Overview
The normal **polar bear** (`PolarBear`) is a mount on Fizzle. Tame it, then double-click it to ride, like a horse. Stats, taming skill (35.1), food and sounds are unchanged from stock, and the mounted graphic is the same one the [[Ethereal Mounts|Ethereal Polarbear]] uses. It's still tamable, bondable and spawns wild as before.

Polar bears that were in the world save before this change load fine: `BaseMount` sees the old save (no mount data) and gives them a mount item right after the world loads. They save in the new format from then on.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Body | 213 | `PolarBear` |
| Mounted graphic | 0x3EC5 | `PolarBear` constructor, `LegacyMountItemID` |
| Tame skill | 35.1 | `PolarBear` |
| Save version | 1 (0 = pre-mount save) | `PolarBear.Serialize` |

## Files
- `Scripts/Mobiles/Animals/Bears/PolarBear.cs`: now `PolarBear : BaseMount`.
- `Scripts/Mobiles/Animals/Mounts/BaseMount.cs`: new `LegacyMountItemID` / `LoadedAsLegacy` so a creature saved before it became a mount still loads. Any other creature can use it the same way.

## Known issues
- [ ] Not tested in-game yet (riding, and loading a save that has old polar bears).
