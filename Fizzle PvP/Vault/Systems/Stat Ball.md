# Stat Ball

#system

## Overview
A blessed, soulbound starter ball, the stat partner of the [[Skill Scroll]]. Every new character spawns with one in their pack, bound to that character. Double-click it (in your backpack, alive) to open a gump with Strength, Dexterity and Intelligence, each with a **Raise** button. The first stat you raise goes to 50, the second to 45 and the last to 35 (130 in all). Pressing Raise again on a picked stat takes it back out. Picked stats show in yellow with their new value. Apply needs all three. A stat that is already higher than its target stays as it is. Refused if the new total is over the stat cap. No chat text on success, just a sound and a sparkle.

Same rules as the skill scroll:
- **Once per character:** account tag `StatBallUsed_<serial>`. Staff (GameMaster+) can use any ball any number of times and keep it.
- **Soulbound:** only the owner can lift or use it. Players can't drop, give, trade or bank it (bags inside their own pack are fine). Single-click shows `(soulbound)` instead of `(blessed)`; it is still blessed. A ball staff make with `[add StatBall` binds to the first player who double-clicks it.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Values in pick order | 50 / 45 / 35 | `StatBall.Targets` |
| Graphic / hue | 0xE73 / 0x48D, blessed | `StatBall.BallID`, constructor |
| Gump colours | stat names light blue 0x59; values light grey 0x47E; picked yellow 0x35; title, text, buttons black (0) | `StatBallGump` hue constants |
| Staff bypass | GameMaster+ | `StatBall.IsStaff` |
| Used flag | account tag `StatBallUsed_<serial>` | `StatBall.MarkUsed` |

## Files
- `Scripts/Custom/StartingItems/StatBall.cs`
- `Scripts/Misc/CharacterCreation.cs` (gives one in `AddBackpack`)

## Known issues
- [ ] Characters made before this change don't have one; staff have to `[add StatBall` for them
