# Help Gump

#system

## Overview
When a player types `.help` they get a parchment scroll gump (the same art as the paperdoll profile window) titled **Commands**, listing every command they can use, one per line with the `.` prefix and a capital first letter, in black. The "Commands" header lines up with the list. The scroll grows with the list up to 5 segments, and always has a scrollbar so more commands fit later. Staff still get the old chat-line list. Staff-only commands registered at Player level (`GM`, `GMCommand`) are hidden from players (see [[Admin Tools#GM toggle]]).

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Scroll art | 0x820 top, 0x821 / 0x822 middle (70 px each), 0x823 bottom | `CommandListGump` |
| Max segments before scrollbar | 5 | `CommandListGump.MaxSegments` |
| Text colour | black (#000000) | `CommandListGump` |
| Hidden from players | GM, GMCommand | `Handlers.m_HiddenFromPlayers` |

## Files
- `Scripts/Custom/HelpGump/CommandListGump.cs`
- `Scripts/Commands/Handlers.cs` (`Help_OnCommand`)

## Known issues
- [ ] 
