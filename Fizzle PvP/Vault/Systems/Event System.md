# Event System

#system

## Overview
The event game is the **1v1 event**. Staff run it with `[EventStart [name]` (default name *1v1 Event*) and can end it any time with `[EventStop` (GameMaster).

**Event Master** (`[add eventmaster`): stands still, can't be hurt, blue name with a yellow *(Event Master)* title. Double-click within 4 tiles for the event gump: **Join Game**, **Spectate**, **How to Play**. In plain clothes normally; while an event is running it wears gold (hue 0x8A5) and **shoots 2–4 fireworks into the air every 5–10 seconds**: it raises its arm and the rockets go up a moment apart (0.3 s), each to a different spot up to 5 tiles away, and burst in random colours with a bang. The fireworks stop when the event ends.

### How the 1v1 event runs
1. **Start**: broadcast to everyone. For **2 minutes** (GM testing; normally 10, `OneVsOne.JoinTime`) players can Join or Spectate at an Event Master (reminders at 5 and 1 minutes left). After that, only Spectate.
2. **Spectate**: teleports to the spectate room (5190, 2165). Must be alive and not in combat.
3. **Join**: must be alive, not holding anything, not in combat. Mounted is fine: an ethereal goes back to its statue and is stored with their items; a living mount is **shrunk** and the statue put in their **bank**. When their items come back (knocked out, champion, or event over) they're put straight back on it. Spectating mounted needs nothing: the mount goes with them. Everything they wear (except backpack, bank and mount) and everything in the backpack is **stored**, and a hidden **event items deed** goes in their **bank box** (not the backpack, so it takes no space; players can't see it). They get the **event kit** and go to one of the two waiting rooms (5198, 2175 or 5198, 2155) at random. Waiting players can't be hurt (blessed).
4. **Fights**: when joining closes (fewer than 2 joiners cancels the event), two waiting players are picked at random and placed at 5196, 2165, 0 and 5210, 2165, 0, put on an **arena horse** (they can't dismount in the arena: double-clicking yourself just opens your paperdoll), healed and **turned to stone like `.stone`** (body, hair, gear and horse hue 1154, frozen, blessed) for 10 seconds with a red countdown over their heads, then *Fight!*: they turn back and every **arena stone wall** drops. Fighters see each other orange (enemy): no criminal flag, no murder counts. Nobody else can hurt or heal a joiner, and joiners can only hurt their opponent.
5. **After a fight**: the arena stone walls come back up at once. 3 s later both lose their horse. The **winner** is healed, gets a **fresh kit** and goes back to a waiting room for more fights. The **loser** is knocked out: resurrected, healed, gets **all their own items back straight away** and goes to the spectate room (corpse deleted; it's empty since the kit is blessed). Knocked-out players are out of the event rules: they can fight and be helped normally again. A fighter who logs out loses; a waiting player who's offline when picked is out. Next pair is picked 10 s later.
6. **End**: when the final fight ends the winner is announced as **champion** straight away (no trip back to the waiting room); 2 s later (or on `[EventStop`) every joiner still in (and anyone knocked out whose items weren't returned yet) is resurrected if dead, unfrozen, unblessed, moved to the spectate room (logged-out ones appear there when they log in) and gets **all their own items back**.

### Rewards: tourney scrolls
When a champion is decided, everyone gets **tourney scrolls** (blank scroll art 0xEF3, hue 1950, stackable, not blessed: they can be traded, dropped and looted; `[add tourneyscroll [amount]`) in their backpack as the event ends: **1st 15**, **2nd 8**, **3rd 5**, everyone else who joined **1**. Placings: the champion, then whoever was knocked out last, and so on. No champion (`[EventStop` or cancelled) means no rewards.

### Messages (kept short)
- Whole shard: *1v1 Event has started! … Joining closes in N minutes.* · *joining is closed. Let the fights begin!* · *cancelled: not enough players joined.* · *X is the champion!* · *has ended.* (only on `[EventStop` / no fighters left).
- Only players within 40 tiles of the arena: *A vs B* and *A defeats B*.
- To the player: *You joined the 1v1 Event. Fights start in …* · *You're out. Your items have been returned.* · *You placed 1st and earned 15 tourney scrolls.*
- Over the fighters: the red countdown and *Fight!*. Stoning and unstoning play the sound only; a shrunk mount comes back without a message.

### Arena stone wall
`[add arenawall` places one stone wall tile (art 0x82, the Wall of Stone art) named *arena stone wall*; place as many as the arena needs. It stands between the fighters during the countdown, drops (moved off the map, with the Wall of Stone sound) when the countdown hits 0, and comes back exactly where it stood when the fight ends, when the event ends, and after a restart. Can't be moved by players.

### Items: nothing is lost
- Stored items sit in a hidden container on the internal map, linked from the player's hidden **event items deed** in their bank (blessed, can't be moved). A deed from before it moved to the bank is still found in the backpack.
- On return, event gear is deleted (wherever it is), a resurrection death robe is removed, worn items are put back on and pack items go back to the same spots in the pack.
- Survives a restart: if someone still has the deed when they're not in an event, their items come back when they log in.

### The event kit (all blessed)
- Full plate **of Defense** (identified; `EventKit.PlateProtection`), worn: chest (female chest for women), legs, arms, gloves, gorget, helm. Too weak for a piece? It goes in the pack.
- A **surcoat** worn over it, in a hue of the player's own: picked at random from **2–500** when they join, never the same as another joiner's (until all 499 are used), and kept for the whole event (the fresh kit after a win has the same colour). It **can't be taken off**; it's deleted with the rest of the kit.
- *reagents* bag (green, hue 68): 100 of each of the 8 reagents.
- *scrolls* bag: 25 each of Flamestrike, Lightning, Greater Heal and Energy Bolt scrolls (`EventKit.ScrollsEach`).
- *weapons* bag: 13 weapons at **Power** damage (identified, weight 1): katana, longsword, halberd, bardiche (swords); kryss, war fork, short spear (fencing); war mace, war hammer, quarter staff (mace); bow, crossbow, heavy crossbow; plus 200 arrows, 200 bolts and two shields (buckler, heater shield). Damage level is `EventKit.WeaponDamage`.
- *potions* bag: one stack each of 25 total mana, 25 greater heal, 5 deadly poison, 5 invisibility (the alchemy-crafted `InvisPotion`), 25 lesser explosion (throwing one splits it off the stack), 10 refresh.
- A full spellbook and 50 bandages loose in the pack.
- Bags, reagents, ammo, potions and bandages weigh nothing so nobody is overloaded.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Use range | 4 tiles | `EventMaster.UseRange` |
| Map | Felucca | `OneVsOne.EventMap` |
| Spectate room | 5190, 2165, 0 | `OneVsOne.SpectateRoom` |
| Waiting rooms | 5198, 2175, 0 / 5198, 2155, 0 (random) | `OneVsOne.WaitingRooms` |
| Arena spots | 5196, 2165, 0 / 5210, 2165, 0 | `OneVsOne.ArenaA` / `ArenaB` |
| Join window | 2 minutes for GM testing (set back to 10) | `OneVsOne.JoinTime` |
| Arena horse | a plain horse named *an arena horse*, controlled by the fighter, deleted when they leave the arena | `OneVsOne.GiveHorse` / `RemoveHorse` |
| Countdown | 10 s, stoned (hue 1154, frozen) and blessed, red (0x22) overhead | `OneVsOne.CountdownSeconds`, `CountdownHue`, `StoneSystem` |
| After a fight | 3 s before winner/loser move, next fight 10 s after that; after the final fight, 2 s before everyone goes to the spectate room | `AfterFightDelay`, `BetweenFights`, `ChampionDelay` |
| Surcoat hues | 2–500, one per joiner | `OneVsOne.SurcoatHueMin` / `SurcoatHueMax` |
| Kit amounts | 100 regs each, 200 arrows, 200 bolts, 50 bandages, potions 25 total mana / 25 greater heal / 5 deadly poison / 5 invisibility / 25 lesser explosion / 10 refresh | `EventKit` |
| Event outfit hue | 0x8A5 (2213) | `EventMaster.GoldHue` |
| Firework delay | random 5–10 s, while an event is running | `EventMaster.FireworkMinDelay` / `FireworkMaxDelay` |
| Rockets per volley | 2–4, each to a different spot up to 5 tiles away, 0.3 s apart | `FireworksMin` / `FireworksMax`, `FireworkSpread` |
| Firework colours | 1285, 1288, 1290, 1398, 1391, 1382, 1580, 1584, 1690, 1691, 1798, 1800, 1792, 1795, 1950, 1991, 1988, 1970, 2067, 2163, 2192, 2169, 2182, 2136, 2148, 2149, 2145, 2143, 2165, 2164 (random per rocket) | `EventMaster.m_FireworkHues` |
| Firework art / sound | rocket 0x36E4, burst 0x373A–0x376A, bang 0x11B–0x11E | `EventMaster.LaunchRocket` / `Burst` |

## Files
- `Scripts/Custom/EventSystem/EventManager.cs` (start, stop, commands)
- `Scripts/Custom/EventSystem/OneVsOne.cs` (the 1v1 event: join, spectate, fights, notoriety rules)
- `Scripts/Custom/EventSystem/EventItems.cs` (event items deed, item and mount storage, event kit)
- `Scripts/Custom/EventSystem/ArenaWall.cs` (arena stone wall)
- `Scripts/Misc/Notoriety.cs` (three small hooks into `OneVsOne`)
- `Scripts/Mobiles/PlayerMobile.cs` (no dismounting for fighters, in `OnDoubleClick`)
- `Scripts/Custom/EventSystem/EventMaster.cs` (the NPC, outfit, fireworks)
- `Scripts/Custom/EventSystem/EventGumps.cs` (event gump, how to play)

## Known issues
- [ ] 1v1 event not tested in game yet. Z of the spectate and waiting rooms assumed 0.
- [ ] Arena kills count on the [[PvX Leaderboard]] like any PvP kill.
- [ ] Set `OneVsOne.JoinTime` back to 10 minutes after GM testing.
- [ ] Joiners can still recall or walk out of the waiting rooms; they're pulled into the arena when picked anyway.
- [ ] Fireworks not tested in game yet.
