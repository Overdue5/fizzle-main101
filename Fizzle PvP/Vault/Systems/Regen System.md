# Regen System

#system

**`[regen`** (or `[regenrates`), Administrator. Live tuning of hits, stamina and mana regeneration. Buttons apply instantly; **Save** writes to disk (it also saves on every world save). Also shows in `[combat`.

Code: `Scripts/Custom/RegenGump/` (`RegenSettings.cs`, `RegenGump.cs`)

Each value **multiplies the delay between ticks**: **below 1.0 is faster**, above is slower. One click = ±0.05.

| Setting | Default | Base delay |
|---|---|---|
| Hits rate | 1.00 | 11 s per tick |
| Stam rate | 1.00 | 7 s per tick |
| Mana rate | **0.80** (20% faster than stock) | formula (int + meditation) |
| Meditation rate | 0.50 | Actively meditating = × 0.5 on top (twice as fast) |

The gump shows a worked example for a 100 int / GM meditation mage so you can see real numbers.

On a pre-AoS shard hits and stamina use the flat `Mobile.Default*Rate`, which is what this rewrites. Mana reads the scalar every tick.
