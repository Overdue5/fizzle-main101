# PvX Leaderboard

#system

## Overview
`[add pvxboard` places a bulletin board named **PvP & PvM Leaderboard**. Double-click it (within 3 tiles) to open the rankings, styled like the travel stone gump:

- A header picture sits in a small framed square on the top edge, like the travel stone's globe: 0x15BF on the PvP page, 0x15B0 on the PvM page. The page has a 0x15DF border round its edge.
- One page (art 3500) with three framed boxes of the same art: tabs + search, the list, page arrows + your rank. 1 px separator lines (2624) under the tabs, the headings and each row.
- **Tabs:** PvP on the left, PvM mirrored on the right (PvM button 0xFB0).
- **Search:** type part of a name and press *Find*; matching players are listed with their real rank. *Clear* shows everyone again. Kept when you switch tabs or pages.
- **Table:** #, Name, Kills, Deaths, Streak, K/D. Ranked by most kills; ties go to fewer deaths, then name. 15 per page with previous / next arrows and *Page x of y*. The top 3 are yellow, your own row green.
- **Bottom line:** your rank, kills, deaths, streak and K/D.

What counts:
- **PvP kill / death**: a player (or their pet or summon) lands the killing blow on another player. Kills between characters on the **same account** don't count (no alt farming).
- **PvM kill**: a player (or their pet or summon) kills a wild creature. Killing someone's pet or summon doesn't count.
- **PvM death**: a player is killed by a wild creature.
- **Streaks**: kills in a row without dying, separate for PvP and PvM, plus the best streak ever (tracked and saved, not shown on the board). **Any** death (PvP, PvM or anything else) ends both current streaks.
- The killer is whoever landed the killing blow (`LastKiller`), falling back to the most recent damager.
- Staff are never counted or listed. Characters that are deleted drop off at the next world load.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Players per page | 15 | `PvXBoardGump.PerPage` |
| Width | 500 (was 460 before the Streak column) | `PvXBoardGump.Width` |
| Background (page and boxes) | 3500, the travel stone page art | `BackArt` |
| Separator art | 2624, 1 px high | `LineArt`, `LineH` |
| Header picture | PvP 0x15BF, PvM 0x15B0, in an 84 px square, centred assuming ~60 px | `PvPHeaderArt`, `PvMHeaderArt`, `CrestSize`, `HeaderSize` |
| Border | 0x15DF tiled round the page, 6 px thick | `BorderArt`, `BorderSize` |
| Tab buttons | PvP 4005 (4006 when open), PvM 0xFB0 | `TabArt`, `TabArtSel`, `PvMArt` |
| Top 3 / own row hue | 52 (shows yellow) / 67 (green) | `HueYellow`, `HueSelf` |
| Search length | 16 letters, part of a name, any case | `PvXBoardGump.SearchMax` |
| K/D with 0 deaths | shows the kill count | `PvXBoardGump.Ratio` |
| Board item hue | 1458 (boards placed earlier are recoloured when the world loads) | `PvXBoard.BoardHue` |
| Use range | 3 tiles (staff any range) | `PvXBoard.OnDoubleClick` |
| Save file | `Saves/PvXSystem/Stats.bin`, version 1 (adds streaks; version 0 loads with streaks at 0) | `PvXStats` |

## Files
- `Scripts/Custom/PvXSystem/PvXStats.cs` (counting, streaks, save/load)
- `Scripts/Custom/PvXSystem/PvXBoard.cs` (board item, gump)
- `Scripts/Mobiles/BaseCreature.cs` (one line in `OnDeath` calls `PvXStats.OnCreatureDeath`)

## Known issues
- [ ] Not tested in game yet.
- [ ] Header picture centring and border thickness are guesses (art sizes not checked); adjust `HeaderSize` / `BorderSize` from a screenshot.
- [ ] Two different accounts from the same player (same IP) can still farm kills off each other.
- [x] 0xDB80 as the background made the whole gump invisible (not a 9-piece background set in this client).
