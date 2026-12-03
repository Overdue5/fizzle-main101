# Fame & Karma

#system

## Overview
Fame and karma rules ported from ImagineNation (github.com/jyourstone/imaginenation). Three parts, each switchable on the **Karma** tab of `[combatconfig`:

1. **Name colour by karma.** Wild (not tamed, not summoned) NPCs and monsters: karma at or below *Red at karma* is red; at or below *Grey at karma* is grey and freely attackable; above that they keep their usual colour. A criminal creature shows grey (criminal). Vendors, escorts, healers, blessed and `InitialInnocent` NPCs are never turned grey. With *Karma name colours* off, the old Fizzle rule applies: any negative karma is red. **Fame never affects colour.**
2. **Random creature karma.** A newly spawned creature whose script leaves karma at 0 rolls one a tick after it is made: fighting AIs (melee, archer, mage, berserk, predator, not FightMode.None) −1000..−3000 under 150 total stats, else −1000..−5000 (always red); animal AI −0..−400; vendor AI +500..+5000. Creatures already in the save keep their karma. **Exception:** Order guards (`OrderGuard`) are set to +5000 karma, so they show blue. Any already in the save with karma at or below 0 are reset to +5000 when the world loads.
3. **PvP awards.** Every player death costs Fame ÷ *PvP divisor*. The killer (a pet's master if a pet did it; monsters get nothing), within 15 tiles and in the fight, gains the victim's remaining Fame ÷ divisor and −Karma ÷ divisor karma: forced negative if the victim was innocent (blue), positive if red, criminal or grey; no karma in guild wars (orange/green). Replaces the stock awards in `ReportMurderer.cs` (Fame ÷ 200, −850 karma for an innocent). Murder counts still come from the report gump.

4. **Player colours by karma.** A player at or below *Player red at karma* (−9000) is red and counts as a murderer for guards (in towns that don't allow reds); at or below *Player grey at karma* (−2500) is grey and can be attacked freely without flagging (not guardable). Their corpses follow the same colours. Murder counts and criminal flags work as before on top; guild allies/enemies still show green/orange over karma-grey.

5. **Criminal name tag.** While a player's criminal flag is on (2 minutes after a crime), their name shows **(criminal)** after it on single click and mouse-over. Shown whatever the player's karma; a player grey only because of karma (no criminal flag) shows no tag.

Monster kills (PvM) are unchanged: still the stock Fame ÷ 300 / −Karma ÷ 300 split.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Karma name colours | on | `FameKarmaConfig.KarmaNameColours` |
| Red at karma | −800 | `FameKarmaConfig.NpcKarmaRed` |
| Grey at karma | 100 | `FameKarmaConfig.NpcKarmaGrey` |
| Random creature karma | on | `FameKarmaConfig.RandomCreatureKarma` |
| Player karma colours | on | `FameKarmaConfig.PlayerKarmaColours` |
| Player red at karma | −9000 | `FameKarmaConfig.PlayerKarmaRed` |
| Player grey at karma | −2500 | `FameKarmaConfig.PlayerKarmaGrey` |
| Criminal name tag | on | `FameKarmaConfig.CriminalNameTag` |
| PvP fame & karma | on | `FameKarmaConfig.PvpAwards` |
| PvP divisor | 10 | `FameKarmaConfig.PvpDivisor` |

Example colours with stock karma: mongbat (−150) and giant rat grey; ettin (−3000), dragon (−11000) red; brigands depend on their karma.

Fizzle overrides: zombies and skeletons are −3000 karma (stock −600 / −450), so they show red.

## Files
- `Scripts/Custom/FameKarma/FameKarmaConfig.cs`: settings, colour rule, karma roll, PvP awards
- `Scripts/Misc/Notoriety.cs`: `MobileNotoriety` calls `FameKarmaConfig.ComputeCreature`
- `Scripts/Mobiles/BaseCreature.cs`: constructor calls `QueueKarmaRoll`
- `Scripts/Misc/Notoriety.cs` also: player red/grey by karma (`IsPlayerKarmaRed/Grey`), live and corpse
- `Scripts/Regions/GuardedRegion.cs`: karma-red players are guard candidates
- `Scripts/Mobiles/PlayerMobile.cs`: `ApplyNameSuffix` adds "(criminal)"
- `Scripts/Gumps/ReportMurderer.cs`: stock awards skipped when PvP awards are on
- `Scripts/Misc/CombatConfig.cs`: scans `FameKarmaConfig`

## Known issues
- [ ] Not yet tested in game.
- [x] Player names do not use karma (ImagineNation: −9000 red, −2500 grey). Ported.
