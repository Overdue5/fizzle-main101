# NewGate

#system

## Overview
An animated gate item. It cycles through 14 art frames (0x4BCB–0x4BD8, in order) on a server timer, then loops. It is a `Moongate` underneath: set `Target` and `TargetMap` and it teleports like a normal gate; leave them unset and it is decoration ("This moongate does not seem to go anywhere."). Not dispellable by default. Add with `[add NewGate`.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Frames | 0x4BCB, 0x4BCC, 0x4BCD, 0x4BCE, 0x4BCF, 0x4BD0, 0x4BD1, 0x4BD2, 0x4BD3, 0x4BD4, 0x4BD5, 0x4BD6, 0x4BD7, 0x4BD8 | `NewGate.Frames` |
| FrameDelay | 150 ms per frame (min 50), per item via `[props` | `NewGate.FrameDelay` |
| Target / TargetMap | unset = decorative | inherited from `Moongate` |
| Dispellable | false | constructor |
| Light | Circle300 | inherited from `Moongate` |
| Save version | 0 (writes FrameDelay) | `NewGate.Serialize` |

## Files
- `Scripts/Custom/NewGate/NewGate.cs`

## Known issues
- [ ] Each gate runs its own timer and sends an art update every frame, even with nobody nearby. Fine for a few gates; for many, pause when no players are in range.
