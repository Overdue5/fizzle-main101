# Stamina & Movement

#system

## Overview
Walking through another mobile ("shoving") is allowed only at **full stamina** and costs 10 stamina. Otherwise the server refuses the step.

## Files
- `Server/Mobile.cs`: `CheckShove()` and `OnMoveOver()`
- `Scripts/Mobiles/PlayerMobile.cs`: `CheckShove()` override (IgnoreMobiles, Wraith Form)
- `Server/Network/PacketHandlers.cs`: `MovementReq` sends `MovementRej` when a step is refused

## Known issues
- [ ] **Running in place against an NPC when out of stamina.** The client starts the run animation before the server answers. The server refuses the step and snaps you back, and holding run repeats this. A resync fix was tried on 2026-11-04 and **undone** at your request. Other idea: let tired players pass through NPCs but not other players.
