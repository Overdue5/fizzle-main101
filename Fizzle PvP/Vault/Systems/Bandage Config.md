# Bandage Config

#system

`[combat` → **Bandages** tab. Code: `Scripts/Misc/BandageConfig.cs`.

| Setting | Default | Meaning |
|---|---|---|
| Heal seconds min / max | 5.0 / 6.0 | Bandage time. **Dex is not used** |
| Resurrect extra | +5 s | When the patient is dead |
| Range | 1 tile | How far you may move from the patient |
| Flat heal range | false | On = heal a flat 10–20, ignoring skill |
| Min heal | anatomy/5 + healing/5 + 3 | |
| Max heal | anatomy/5 + healing/2 + 10 | |
| Slip penalty | −4 HP per slip | **Unused now.** Damage from a player (or their pet / summon) stops the bandage completely, and it's already used up. Chat: "You've taken damage and your bandaging was interrupted!" Damage from monsters, the world or yourself does nothing: the bandage heals as normal |
| Success chance | (healing + 10) / 100, −2% per slip | |

GM anatomy and GM healing heal **43–80** per bandage.

## Bloody bandages
Every bandage that works puts one **bloody bandage** (art 0xE20, stackable, weight 0.1) in the healer's pack, stacking onto any already there: a heal that lands, a poison cure, stopping bleeding, or a resurrection. Failed attempts, "barely help" misses and full-health patients give nothing. Players only.

**Washing**: double-click bloody bandages (must be in your pack) and target water within **3 tiles** (in line of sight): a water tile (same water as fishing) or a water trough, static or placed. The whole stack turns back into the same number of clean bandages.

Files: `Scripts/Custom/BloodyBandage/BloodyBandage.cs`, `EndHeal` in `Scripts/Items/Skill Items/Misc/Bandage.cs`.

## One bandage at a time
Using a bandage while one is already being applied does nothing: no target cursor, no bandage used, the running one carries on ("You are already applying bandages."). Spamming the bandage key can't restart the timer. Code: `Bandage.OnDoubleClick`, `BandageContext.BeginHeal`.

## .bandageself
Players can type `.bandageself` to bandage themselves without a target cursor. See [[Player Commands]].

## Emotes
Everyone nearby sees, overhead in dark red `0x26` (the monster / murderer name colour, `BandageContext.BandageEmoteHue`):
- On starting: you see `*You begin applying a bandage*`, others `*You see Storm applying a bandage*`
- On a PvP interrupt: you see `*Your bandage fails*`, others `*You see Storm's bandage fail*`

Code: `BandageContext.BeginHeal` and `BandageContext.Slip`, through `SkillEmotes.BandageStart` / `BandageFail`.
