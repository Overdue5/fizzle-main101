# Online List

#system

## Overview
`[on` or `[online` opens a list of every player, styled like the classic shard online lists (light grey ornate page, gem buttons, two columns), with an emblem (5504) in its own small framed square on the top edge, like the travel stone's globe. The names and the footer (page, arrows, record) each sit in their own framed box in the same art, like the travel stone's separators.
- **Online players first, A–Z**, each name in its **notoriety colour** as seen overhead (blue innocent, grey criminal, dark red murderer, etc., from `Notoriety.Hues`). Then **offline players, A–Z, in black**, always after every online player.
- **15 players per page**, one column, with a thin line (2624) between each player.
- Each name is followed by the player's guild in grey: *Guild: [ABC]*, or *Guild: [none]*.
- Staff only appear to staff of the same or higher level.
- Header shows the number online; footer shows *Page X of Y* with arrows and the **record online players** in hue 56.

**Messaging:** click a name's gem to write a message: a **Subject** line (up to 40 letters; Reply fills in *Re: …*) and the message, up to **1,000 letters**. The typing area has four pages of 250 letters, flipped with the up/down arrows of the slider on the right (UO typing boxes can't scroll, so the slider turns pages; what's typed on each page is kept). *Send* or *Back*.
- **Online** receiver: a sound, "Thou hast new mail from …", and a small **New Mail popup** in the upper right (travel stone style: framed box with *From: Name* and the subject (or first words), **Read** and **Ignore** buttons, *New Mail (n)* when several are waiting). Read opens it; Ignore or closing it says *"You ignore Name's mail."* in chat and leaves it unread.
- **At login**, if anything is unread: "Thou hast n unread messages" and the popup appears after 4 s.
- **Reading**: scroll bar for long messages; *Reply*, *All Mail*, *Delete*. While anything is still unread the popup comes back.
- Can't message yourself; players must wait `MessageDelay` between messages.

**`[mail`**: every message you've received, newest first, 10 per page: sender (hue 56 while unread, white once read), the subject (or the start of the message if none), and how long ago. The read window shows the subject under the sender. Click a gem to open it. Mail is kept after reading, up to `MaxStored`; when full the oldest read one is dropped, and if all are unread new mail is refused.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| `ShardName` (list title) | Fizzle PvP | `OnlineListSystem` |
| `MessageDelay` | 3 s (staff exempt) | `OnlineListSystem` |
| `MaxSubject` | 40 letters | `OnlineListSystem` |
| `MaxLength` | 1,000 letters (4 typing pages of 250) | `OnlineListSystem` / `WriteMessageGump` |
| `MaxStored` (messages kept per player) | 50 | `OnlineListSystem` |
| `NotifyX`, `NotifyY` (new-mail popup position) | 520, 30 | `OnlineListSystem` |
| New-mail popup | 270 × 150 | `MailNotifyGump` |
| `[mail` header icon | 4036, nudged 4 px left and 3 px up (measured) | `MailNotifyGump.IconArt`, `MailListGump.IconNudgeX/Y` |
| `ShowOffline` | true | `OnlineListSystem` |
| `ArriveSound` | 0x55 | `OnlineListSystem` |
| Names per page | 15 (one column, lines between) | `OnlineListGump` |
| Art | page 3500, top emblem 5504 (`IconArt`) in a 3500 square, gems 1209/1210, arrows 4014/4005, close 4017 | `OnlineListArt` |
| Hues (as shown) | online names by notoriety, offline names black (1), guild tags grey, record 56 | `OnlineListArt` (set one lower in code) |

Mail (subject and read flag, save version 2; older saves load with no subject) and the record count are saved in `Saves/World/OnlineList/Mail.bin` on every world save (outside the world save). Mail for deleted characters is dropped on load.

## Commands
| Command | Who | What |
|---|---|---|
| `[on`, `[online` | Player | Open the online list |
| `[mail` | Player | All your received mail |

## Files
- `Scripts/Custom/OnlineList/OnlineList.cs` (system, online list, write, new-mail popup, `[mail` list, read)

## Known issues
- [ ] No way to block or ignore a player's messages yet.
- [ ] Offline list grows with every character ever made; may want a "seen in the last N days" cut-off.
