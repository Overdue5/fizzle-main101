# Open Door

#system

## Overview
`.opendoor` (players and staff) opens or closes a door next to you. It tries the tile you are facing first, the same check as the client's Open Door macro, then falls back to the nearest door within 3 tiles that you can see and reach (one more than double-clicking allows). It calls the door's `Use`, so locked doors, keys and house access all behave as usual. With no door nearby it says "There is no door nearby." It shows up in the [[Help Gump]] as `.OpenDoor`.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Reach | 3 tiles (double-click is 2) | `OpenDoorCommand.Range` |
| Access | Player | `OpenDoorCommand.Initialize` |

## Files
- `Scripts/Custom/OpenDoor/OpenDoorCommand.cs`

## Known issues
- [ ] 
