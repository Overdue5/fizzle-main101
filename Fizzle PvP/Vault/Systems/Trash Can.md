# Trash Can

#system

## Overview
`[add trashcan` places **a trashcan**: a barrel (hue 1154) with **a trashcan lid** sitting on top of it.

- **Open it** by double-clicking the barrel *or* the lid. Both open the same barrel container (one shared gump), so you can look inside and take things back out before it eats them.
- **Throw things away** by dropping them on the barrel, the lid, or into the open gump.
- **Eating:** the first item thrown in starts a countdown of a random 30–60 seconds. When it ends, everything inside is deleted, the lid shows one of three emotes overhead and a burp sound plays. Everyone nearby sees the emote and hears the burp. Items dropped in during the countdown are eaten with the rest; the countdown doesn't restart.
- Both parts are immovable. The lid is made automatically and always sits on top of the barrel: moving the barrel (`[move`, `.moveup`...) brings the lid with it. Deleting either part deletes both.
- Anything inside over a restart gets a fresh 30–60 second countdown after the world loads.
- The usual drop rules still apply: within 2 tiles, in sight, and blessed/non-transferable items can't be thrown away. No weight limit; the normal container item limit applies.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Hue | 1154 | `TrashCanConfig.Hue` |
| Barrel art | 0xE77 (barrel container gump) | `TrashCanConfig.BarrelID` |
| Lid art | 0x1DB8 | `TrashCanConfig.LidID` |
| Eat delay | random 30–60 s from the first item | `TrashCanConfig.MinDelay` / `MaxDelay` |
| Emotes | `*Burp!*`, `*BUUUUURP!*`, `*Hic... Burp!*` (random), over the lid, in a random hue of 57, 68 or 76 | `TrashCanConfig.Emotes`, `EmoteHues` |
| Burp sound | 0x41D, heard by everyone nearby | `TrashCanConfig.BurpSound` |
| Lid height | barrel Z + the barrel art's height (from tiledata) | `TrashCan.LidLocation` |

## Files
- `Scripts/Custom/TrashCan/TrashCan.cs` (`TrashCan` container, `TrashCanLid`, `TrashCanConfig`)

## Known issues
- [ ] Not tested in game yet: lid height on the barrel, burp sound, emote.
- [ ] The first version (instant delete, plain item) was saved differently. Delete any trashcan placed with it before restarting on the new build, or the world load will flag it as a bad item.
