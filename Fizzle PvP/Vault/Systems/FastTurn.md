# FastTurn

#system

Stops the server charging movement time for **turning on the spot**, so ClassicUO/Orion smooth rotation doesn't stutter and the step after a turn isn't throttled. Code: `Scripts/Custom/FastTurn/FastTurn.cs`.

| Setting | Default | Meaning |
|---|---|---|
| Enabled | true | False = stock (each turn costs a run step) |
| TurnDelay | 0.02 s | Up to 50 turns a second |

Real steps still cost their real delay, so speedhack protection is unchanged. `[FastTurn` (Administrator) toggles it. Background: [[Packets & Networking#Throttles]].
