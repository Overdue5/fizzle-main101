# Event System

#system

## Overview
Groundwork for shard events. **No games exist yet**: this is the NPC, the gump and an on/off switch, so you can see how it looks before games are added.

**Event Master** NPC (`[add EventMaster`):
- Stands still and never turns: it uses a do-nothing AI (`StandStillAI`) so it keeps facing the way it was placed (set `Direction` with `[props`). Can't be hurt, bardable or provoked.
- Single-click shows **(Event Master)** in yellow above a **blue** name, picked at random from a list of names (Azrael, Kaelith, Thorne, Draven…).
- Double-click (within 4 tiles, in line of sight) opens the event gump: stone frame, crossed swords, the title **The Event Games** in black, scrolling rules text and two buttons: **Join Game** and **How to Play** (labels in black; right-click closes it). The How to Play page uses the same black title and Back / Close labels.
- **How to Play** opens its own page with **Back** and **Close**.
- **Join Game**: with no event running the NPC says there isn't one; while one is running it adds you to the participant list (nothing else happens yet).
- **Clothing**: plain dark clothes normally. While an event is running every Event Master wears a fancy shirt and pants (fancy dress if female), sash, cloak, boots and feathered hat, **all gold** (hue 0x8A5).

**Commands** (GameMaster):
- `[EventStart <name>`: starts a placeholder event, announces it to everyone and dresses the Event Masters in gold.
- `[EventStop`: ends it, clears the participant list, and the Event Masters change back.

Nothing is saved: after a restart no event is running and the Event Masters are back in plain clothes.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Title colour | 0x35 (yellow) | `EventMaster.TitleHue` |
| Event outfit hue | 0x8A5 (gold) | `EventMaster.GoldHue` |
| Use range | 4 tiles | `EventMaster.UseRange` |
| Gump frame | 2600 (stone), 500×470 | `EventGumpLayout` |
| Gump title / button text | black (#000000), main title "The Event Games" | `EventGumpLayout.TitleColor`, `EventMasterGump` |
| Status line colour | light blue #3A7BD5 while an event runs, light red #D04040 when none; on its own line with a blank line after, not bold | `EventGumpLayout.RunningColor`, `NoEventColor` |
| Buttons | Join 4005, How to Play 4011, Back 4014, Close 4017 (How to Play page) | `EventGumps.cs` |

## Files
- `Scripts/Custom/EventSystem/EventManager.cs`: event on/off state, participant list, `[EventStart` / `[EventStop`.
- `Scripts/Custom/EventSystem/EventMaster.cs`: the NPC.
- `Scripts/Custom/EventSystem/EventGumps.cs`: main gump and How to Play gump.

## Known issues
- [ ] No games yet: Join only records the player. Games, teleporting players in, the no-item-loss and no-magic rules all still need building.
- [ ] Gump text describes rules (no leaving, no item loss, magic items off) that aren't enforced yet.
