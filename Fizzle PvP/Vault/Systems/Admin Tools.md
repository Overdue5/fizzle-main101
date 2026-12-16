# Admin Tools

#system #admin

## Stone
`[stone` (GameMaster) on a player, NPC or monster turns their body, hair, beard and everything they wear to hue 1154 and freezes them; target again or `[unstone` to restore. Survives restarts (`Saves/World/Stone/Stoned.bin`). Dying breaks the stone: their real colours come back **before** the corpse is made, so the corpse and gear are never left grey. The **stuck menu** uses the same stoning during its countdown (see [[Display Tweaks#Overhead countdowns]]); those are marked temporary, and if a restart cuts the countdown short they're restored on load instead of staying stone. Save file version 1 adds that flag. Code: `Scripts/Custom/AdminCommands/StoneCommand.cs` (`StoneSystem.Stone( m, temporary, effects )`, `Unstone( m, effects )`).

## PvP Stone
`[add pvpstone`. One click kits a character out for duelling: all stats and skills set to **100**, blackrock bardiche, full blackrock plate, a full spellbook, **100 of every reagent**, and a horse. It fills empty slots only and never touches what you're already wearing. Meant for testing and tournaments. Settings: `StatValue 100`, `SkillValue 100.0`, `ReagentAmount 100`.

## Full Spellbook
`[add fullspellbook`. A magery book with all 64 spells.

## World Spawn Orb
`[add worldspawnorb` (Administrator to use). Loads `WorldSpawns.xml` (~10 MB, thousands of spawners) and repopulates the world. **The server freezes while it runs.** Matches spawners by UniqueId, so using it again refreshes rather than duplicates. It respects XmlSpawner's `DiskAccessLevel` and re-checks your access on confirm.

## Armor Show
`[ArmorShow` (Administrator) lines up frozen, invulnerable **male** mannequins, each wearing a **full suit**: one column each for Ringmail (chest, legs, arms, gloves), Chainmail (chest, legs, coif) and Platemail (chest, legs, arms, gloves, gorget, helm), one row per mineable metal (all 27, see [[Metals & Ores]]), weakest first. Each is named with the metal, the set and the suit's total AR, e.g. *Valorite Platemail [AR 56]*. Only pieces on the blacksmith menu are used. `[ArmorClear` removes them; running `[ArmorShow` again clears the old set first.

## Add Fence
`[AddFence` (GameMaster) works exactly like `[AddDoor`, but for fence gates: pick Iron Gate, Short Iron Gate, Light Wood Gate or Dark Wood Gate, then a facing button to place it (via `[Add`, with the usual target cursor). The middle button runs `[Link` to join two gates into a double gate. File: `Scripts/Custom/AdminCommands/AddFence.cs`.

## Add Sign
`[AddSign` (GameMaster) shows every sign style (all 62: shop, guild, post, bank, theatre...) with its picture and name, 12 to a page with arrows to turn pages. Pick one, then **North** or **West** to place it (via `[Add Sign <type> <facing>`, with the usual target cursor). Back returns to the list. File: `Scripts/Custom/AdminCommands/AddSign.cs`.

## Move Up / Move Down
`.MoveUp [n]` / `.MoveDown [n]` (GameMaster). Target an item in the world to nudge it up or down by *n* Z (default 1). `.MoveLeft [n]` / `.MoveRight [n]` nudge it west / east by *n* tiles (X - n / X + n). Moves that would go off the map edge are refused. A non-number, 0 or a negative shows the usage line. Items in a container, backpack or worn are refused. Z is kept within -128 to 127, and each move is written to the command log. File: `Scripts/Custom/AdminCommands/MoveZ.cs`.

## Multi Teleport
`[MTele` / `[MultiTele` (Counselor). Like `[tele`, but the cursor comes back after every jump. Target yourself to stop (Escape doesn't).

## Test Dummy
`[add testdummy`. Takes real damage, calls out every hit overhead, and refills itself so it never dies. Rooted, unlootable, and attacking it is never criminal.

## Rare Hues browser
`[RareHues` / `[HueChart` (GameMaster). Every hue 1–3000, 100 per page, painted on robes. Click one to print its number in that hue.

## Earth & Frost Steeds
`Scripts/Custom/Mounts/Steeds/`. Fire steeds in a different colour; the hue carries over to the ridden mount.

## Essence Dust
Reagent for [[Potions#Mana potions (custom)|mana potions]], sold by mages.

## GM toggle
`[gm` (also `[gmcommand`) drops staff to Player and back again; the level to restore is kept in an account tag (`GMCommand.StoredAccessLevel`). It is registered at Player level so it still works after demoting you; ordinary players get no response, and both names are hidden from players in `[help` (`Handlers.m_HiddenFromPlayers`). Files: `Scripts/Commands/GMCommand.cs`, `Scripts/Commands/Handlers.cs`.
