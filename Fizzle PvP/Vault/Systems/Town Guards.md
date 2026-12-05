# Town Guards

#system #pvp

## Overview
Stock RunUO guarded towns (`Scripts/Regions/GuardedRegion.cs`), with one Fizzle change: **saying "guards" calls guards on monsters in town**, not only on reds and criminals.
- A monster here is any wild creature in the town region that is **not** tamed, summoned, a guard, a vendor or otherwise invulnerable, and shows **red**: always red (`AlwaysMurderer`) or karma at or below *Red at karma* (−800, see [[Fame & Karma]]). Grey animals (small negative karma), pets and town folk are never guarded.
- **Summons in town:** Blade Spirits, Summon Daemon, Air / Earth / Fire / Water Elemental and Energy Vortex can be cast inside guarded towns (Summon Creature stays blocked). Summoning one in town makes the **caster criminal**. All these summons get karma −2000..−3000 (red). Saying "guards" sends guards after the summons like monsters. Code: `Scripts/Custom/Guards/TownSummons.cs`, hooked from `BaseCreature.Summon`.
- **Criminals and murderers:** saying "guards" now catches **every** criminal (grey) and murderer (red) in town within 14 tiles. Stock took only the first one, and a criminal only if the crime was in this town in the last 15 s.
- **One guard per target:** a target already being chased gets no second guard, however often guards are called (avenging guards included).
- **Guards run in:** a called guard appears `Guard spawn distance` (6) tiles away and runs at the target at normal running speed (`Guard run delay` 200 ms per tile, pathing around walls), then strikes. Code: `Scripts/Custom/Guards/GuardRun.cs`.
- **Town teleports:** while the target is inside a guarded town, the chasing guard teleports straight onto them every 3–5 s (random), so there is no outrunning guards in town.
- **Long chase:** a guard follows its target out of town and anywhere on the facet for up to **3 minutes**, then gives up. It also stops if the target dies or someone casts **Dispel** on the guard (banishes it). If the target leaves the facet or logs out, the guard waits (the 3 minutes keep counting). A hidden target is revealed when the guard reaches it. With `Guards chase forever` off, the old fallback applies (teleport if blocked, over 18 tiles or after 3 s).
- **Guards spot criminals:** an idle guard in town runs after the nearest criminal or murderer it can see within 14 tiles (checked every second; idle guards still leave after 40 s).
- **NPCs call guards:** townsfolk (vendors, healers, escorts and other peaceful wild humans with karma ≥ 0) that see a criminal, murderer, red monster or big summon within 8 tiles in town shout and call a guard on it (once per 10 s per NPC). Hooked from `BaseCreature.OnMovement`.
- **Speech:** guards speak in normal grey (0x3B2, the NPC speech hue from `BaseCreature.NormalSpeechHue`) instead of a random dyed hue; normal font.
- One call sends guards after every such monster or summon within 14 tiles, up to `MaxMonstersPerCall`. The stock red/criminal call still happens as well.
- Guards still insta-kill (teleport to the target, lightning bolt, death), but now **strike visibly first**: the guard faces the target and plays its weapon's swing animation and hit sound (archers shoot), and the kill lands `StrikeDelay` (0.5 s) later. Applies to every guard call, players and monsters alike.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| `GuardsOnMonsters` | true | `GuardedRegion` |
| `MaxMonstersPerCall` | 5 | `GuardedRegion` |
| Summons in town | on | `TownSummons.AllowInTown`, [[Combat Config]] → Sphere |
| Guards on summons | on | `TownSummons.GuardsOnSummons`, [[Combat Config]] → Sphere |
| Town summon is criminal | on | `TownSummons.CriminalInTown` |
| Summon karma | −3000..−2000 | `TownSummons.SummonKarmaMin/Max` |
| Guard all criminals | on | `GuardedRegion.GuardAllCriminals` |
| One guard per target | on | `GuardedRegion.OneGuardPerTarget` |
| Guards run in | on | `GuardRun.Enabled` |
| Guard spawn distance | 6 tiles | `GuardRun.SpawnDistance` |
| Guard run delay | 200 ms per tile | `GuardRun.RunDelayMs` |
| Guards chase forever | on | `GuardRun.ChaseForever` |
| Guard chase time | 180 s (0 = never give up) | `GuardRun.ChaseSeconds` |
| Town teleport every | 3–5 s (max 0 = off) | `GuardRun.TownTeleportMin/Max` |
| Guards spot criminals / sight range | on / 14 tiles | `GuardRun.GuardsSpotCriminals`, `ScanRange` |
| NPCs call guards / on monsters / sight range | on / on / 8 tiles | `GuardRun.VendorsCallGuards`, `NpcsCallOnMonsters`, `VendorRange` |
| Vendor call delay | 10 s | `GuardRun.VendorCallDelay` (code only) |
| Dispel banishes guards | on | `GuardRun.DispelGuards` |
| Fallback timeout / range (chase-forever off) | 3 s / 18 tiles | `GuardRun.MaxRunTicks`, `MaxRunRange` (code only) |
| Call range | 14 tiles (stock) | `GuardedRegion.CallGuards` |
| `StrikeDelay` (swing to kill) | 0.5 s | `GuardStrike` |

## Files
- `Scripts/Regions/GuardedRegion.cs` (`IsTownMonster`, `CallGuards`, `OnBeginSpellCast`)
- `Scripts/Custom/Guards/TownSummons.cs`
- `Scripts/Custom/Guards/GuardRun.cs`
- `Scripts/Mobiles/Guards/BaseGuard.cs`, `WarriorGuard.cs`, `ArcherGuard.cs` (spawn point, run, speech hue, `FindChasing`)
- `Scripts/Spells/Fifth/BladeSpirits.cs` (town check at the target)
- `Scripts/Spells/Sixth/Dispel.cs` (banishes guards)
- `Scripts/Mobiles/BaseCreature.cs` (`OnMovement` → `GuardRun.NpcSees`)
- `Scripts/Mobiles/BaseCreature.cs` (`Summon` calls `TownSummons.OnSummoned`)
- `Scripts/Spells/Eighth/EnergyVortex.cs` (town check at the target)
- `Scripts/Custom/Guards/GuardStrike.cs` (swing, sound, delayed kill)
- `Scripts/Mobiles/Guards/WarriorGuard.cs`, `ArcherGuard.cs` (call `GuardStrike.Strike` instead of killing on the spot)

## Known issues
- [ ] Untested in game: check guards actually chase and kill a monster (e.g. an orc led into Britain) and don't touch pets or animals.
- [ ] Untested in game: cast a daemon / elemental / energy vortex in town, say "guards", check the guard kills it.
- [ ] Untested in game: guards running in (blocked paths, doors, multi-level buildings), one guard per target, criminal on town summon.
- [x] Calling guards crashed the server with a stack overflow (`Mobile.set_Combatant` <-> `BaseCreature.DoHarmful` looping forever). Fixed 2026-12-05 in `Server/Mobile.cs`: a combatant change made while that mobile is already mid-change no longer calls `DoHarmful` again. Watch for it in game; a stack overflow leaves no crash report.
- [x] Chasing guards persist (and are saved) while their target is offline or on another facet; watch for a build-up of waiting guards. Fixed: guards give up after 3 minutes.
