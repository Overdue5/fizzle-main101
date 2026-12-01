# Packets & Networking

#guide

You rarely touch packets directly, but knowing the basics explains a lot of "client weirdness".

## The client predicts, the server decides
The UO client doesn't wait for the server before showing your actions. When you press a direction it **moves you and plays the animation straight away**, then the server answers:
- **MovementAck (0x22):** "ok, that step was fine"
- **MovementRej (0x21):** "no, you are actually *here*", and the client snaps you back

That is why you see [[Stamina & Movement|running in place against an NPC]] at low stamina: the client keeps predicting a step the server keeps refusing.

## Packets you'll hear about
| ID | Name | Direction | What |
|---|---|---|---|
| 0x02 | Move request | client → server | A step |
| 0x21 / 0x22 | Move reject / ack | server → client | See above |
| 0x06 | Double-click | client → server | Triggers `OnDoubleClick` |
| 0x6C | Target | both | Targeting cursor ([[Targets]], [[Target Assist]]) |
| 0xB0 / 0xDD | Gump | server → client | Opens a [[Gumps|gump]] |
| 0xB1 | Gump response | client → server | Button click, triggers `OnResponse` |
| 0x6E | Animation | server → client | `Mobile.Animate` |
| 0x54 | Sound | server → client | `PlaySound` |
| 0x20 | Draw player | server → client | Full resync of your own character |
| 0xBF.0x10 | Equipment info | server → client | Single-click info block (your shard replaced this, see [[Display Tweaks]]) |

## Files
- `Server/Network/PacketHandlers.cs`: incoming packets, mapped to handlers
- `Server/Network/Packets.cs`: outgoing packet classes
- `Server/Network/NetState.cs`: one per connection (`mobile.NetState`)

## Throttles
The movement throttle refuses steps sent too fast (anti-speedhack). Turning on the spot used to count as movement, which made smooth rotation stutter. [[FastTurn]] fixes that.
