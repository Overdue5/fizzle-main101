# Help Gump

#system

## Overview
When a player types `.help`, `.commands` or `.cmd` they get a parchment scroll gump (the same art as the paperdoll profile window) titled **Commands**, listing every command they can use, one per row with the `.` prefix and a capital first letter, in black. Each row has a small gem button; clicking it keeps the list open on the same page and opens a second scroll beside it with that command's name, its usage line and what it does. The "Commands" header lines up with the command names.

The scroll grows with the list up to 5 segments; past that (more than 17 commands) the list is split into pages of 16 with left / right arrows and "Page X / Y" at the bottom. Staff still get the old chat-line list. Staff-only commands registered at Player level (`GM`, `GMCommand`) and the `.commands` / `.cmd` aliases are hidden from players (see [[Admin Tools#GM toggle]]).

**Opening:** `.help`, `.commands`, `.cmd`, or double-clicking **a command list scroll** (blessed, scroll graphic 0xE34, hue 1392, `Scripts/Custom/StartingItems/CommandListScroll.cs`; every new character starts with one). Opening plays sound 0x249; flipping pages plays 0x55. `.helpinfo` was removed (its registration in `Scripts/Commands/HelpInfo.cs` is commented out).

The info text comes from the command handler's `[Usage]` and `[Description]` attributes, so a new command shows up with its info automatically as long as it has those. Commands with no `[Description]` use a fallback table in `CommandInfoGump` (currently only `WhatIsIt`), otherwise "No description yet."

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Scroll art | 0x820 top, 0x821 / 0x822 middle (70 px each), 0x823 bottom | `CommandListGump` |
| Max segments before paging | 5 | `CommandListGump.MaxSegments` |
| Row height / rows per page | 20 px / 16 | `CommandListGump.RowHeight`, `RowsPerPage` |
| Command button | 2117 / 2118 (small gem) | `CommandListGump` |
| Page arrows | 5603 / 5607 left, 5601 / 5605 right | `CommandListGump` |
| Info scroll | 2 segments, opens at 410, 100 | `CommandInfoGump` |
| Text colour | black (#000000) | both gumps |
| Command list scroll hue | 1392 (unhued older ones pick it up on load) | `CommandListScroll.ScrollHue` |
| Sounds | open 0x249, page flip 0x55 | `CommandListGump.OpenSound`, `PageSound` |
| Hidden from players | GM, GMCommand, Commands, Cmd | `Handlers.m_HiddenFromPlayers` |
| Missing descriptions | fallback table | `CommandInfoGump.m_Fallback` |

## Files
- `Scripts/Custom/HelpGump/CommandListGump.cs` (`CommandListGump`, `CommandInfoGump`)
- `Scripts/Commands/Handlers.cs` (`Help_OnCommand`, `.commands` / `.cmd` registration)
- `Scripts/Custom/StartingItems/CommandListScroll.cs`
- `Scripts/Misc/CharacterCreation.cs` (gives the scroll)
- `Scripts/Commands/HelpInfo.cs` (`.helpinfo` unregistered)

## Known issues
- [ ] 
