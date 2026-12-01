# Target Assist

#system #pvp

Makes assistant macros (Razor, ClassicUO) work **without a delay step** between casting and targeting. Code: `Scripts/Custom/TargetAssist/TargetAssist.cs`.

Two problems it fixes:
1. **Wrong cursor ID.** ClassicUO replies with the ID of the last cursor it saw, so stock RunUO dropped the reply as forged. → `IgnoreTargetID = true`. Safe, because every target still checks range, line of sight and target type.
2. **Reply arrives before the cursor.** The macro's target step beats the server's cursor. → `QueueEarlyReplies = true`: the reply is held for up to `QueueWindow = 1.0 s` and used on the next cursor.

Commands (Administrator): `[TargetAssist` (toggle), `[TargetDebug` (watch your own target traffic).
