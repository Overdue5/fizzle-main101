# Hunger System

#system

## Overview
Players must eat once every **24 hours of online time** (offline time doesn't count, AFK time does). It uses the 0–20 hunger value every character already saves; eating any food fills it the normal way.

| Hunger | State | What happens |
|---|---|---|
| 20–6 | Fed | Nothing |
| 5–1 | Hungry | `*You are feeling hungry*` over your head (only you see it) each time it drops |
| 0 | Starving | Every minute: `*You are starving*` (you) / `*You see Name starving*` (everyone else), hurt sound, hurt animation (on foot only; riders have no hit animation), lose 2% of max health. Never goes below **half** of max health, and health won't regenerate above half. **Skill gain is half as likely.** |

The emotes are the same dark red, shard-font overhead text as bandage emotes ([[Skill Emotes]]). On login you're told if you're hungry or starving. Staff are left out unless `[HungerStaff` is on.

This replaces the stock hunger drop (1 point every 5 minutes, so 100 minutes from full to empty) in `Misc/FoodDecay.cs`. Thirst is untouched.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Full to starving | 24 h online (1 point per 72 min) | `HungerSystem.FullDuration` |
| Hungry at | 5 or less | `HungerSystem.HungryAt` |
| Starve tick | every 1 min | `HungerSystem.StarveInterval` |
| Health lost per tick | 2% of max (at least 1) | `HungerSystem.StarveLossPercent` |
| Lowest health | 50% of max | `HungerSystem.StarveFloor` |
| Skill gain while starving | ×0.5 | `HungerSystem.StarvingGainFactor` |

## Player command
`[Hunger` shows your own hunger in grey system text:
```
Hunger: 17/20 (fed)
You will be hungry in 14h 24m.
```
When hungry it says how long until you starve; when starving it says to eat. Staff who aren't affected get "You don't get hungry."

## Commands (Administrator)
| Command | Does |
|---|---|
| `[HungerTarget` | Target a player: hunger value, state, time to next drop and to starving (or next starve tick) |
| `[SetHunger <0-20>` | Target a player and set their hunger (20 full, 5 hungry, 0 starving) |
| `[HungerTick` | Target a player and run one step now: hunger −1, or one starve tick if already starving |
| `[HungerSpeed <x>` | Make hunger run faster for everyone, e.g. `720` = full to starving in 2 minutes and a starve tick every 5 s. `1` is normal. Resets on restart |
| `[HungerStaff` | Toggle hunger for staff characters, so you can test on yourself. Resets on restart |

Quick test on yourself: `[HungerStaff`, `[SetHunger 1`, `[HungerSpeed 60`. Hunger drops to 0 within about 72 s, then you starve every 5 s (the system checks every 5 s, so that's the fastest a tick can come). `[HungerSpeed 1` and `[SetHunger 20` to finish.

## Files
- `Scripts/Custom/FoodSystem/HungerSystem.cs`: the whole system and the commands.
- `Scripts/Misc/FoodDecay.cs`: stock hunger drop removed (thirst kept).
- `Scripts/Misc/SkillCheck.cs`: gain chance goes through `HungerSystem.ScaleGain`.
- `Scripts/Mobiles/PlayerMobile.cs`: `CanRegenHits` stops regen above half while starving.

## Known issues
- [ ] Progress toward the next hunger point (up to 72 min) isn't saved, so it restarts after a server restart. The hunger value itself is saved.
- [ ] Riders get the sound and emote but no hurt animation.
