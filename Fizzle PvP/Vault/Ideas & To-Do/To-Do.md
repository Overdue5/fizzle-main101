# To-Do

#todo

## Bugs
- [ ] Spell table names Flame Strike "Flamestrike" but the spell is called "Flame Strike", so its timing, mana and 35–50 roll from [[Spell Config]] never apply. One-word fix in `SpellConfig.cs`.
- [ ] Running in place against NPCs at low stamina. See [[Stamina & Movement]].
- [ ] PvX leaderboard: block PvP kill farming between accounts on the same IP. See [[PvX Leaderboard]].
- [ ] Lord shield `[Absorb` drops the corpse's loot on the ground, bypassing loot rights. See [[Lord Shield]].
- [ ] Reward vendor restock times aren't saved: `LastRestock` resets on every restart. See [[Reward Vendors]].
- [ ] Lord shield claims live in `Saves/World/LordShield/Claimed.bin`, outside the world save; a restored backup can get out of step. See [[Lord Shield]].

## Ideas
- [ ] Test Energy Vortex and Blade Spirits going for their caster (alone, and with another player nearby).
- [ ] Test Dispel on yourself, a player and an NPC with bless, curse, protection, reflect, night sight, paralyze and polymorph up; check poison stays. See [[Spell Config#Dispel]].
- [ ] Test INX spells in game: damage at 0 / 50 / 100 resist, paralyze length, mana drain returning after 12 s. See [[Spell Config#INX spells]].
- [ ] Apply the INX 2 preset on a test server and check swing times, damage, armor absorb, crits and parry. See [[Combat Config#Sphere damage (INX)]].
- [ ] Decide on the INX dex sign: their code makes high dex swing *slower*; our presets flip it so high dex is faster. See [[Sphere Style]].
- [ ] Test Legendary Vanquishing in game: `[add` a weapon, `[props` DamageLevel = LegendaryVanq, check the label reads "legendary vanquishing" and damage is +14. See [[Loot Levels]].
- [ ] Decide what "fields stack" should mean: both fields stay with only the top one working, both work at once, or keep top-replaces ([[Field Spells]])
- [ ] Test [[Field Spells]]: durations, own field doesn't hit you, enemy Paralyze Field on top of yours does
- [ ] Test [[Paralysis]] in game: cast while para, self-damage keeps you stuck, another player's hit frees you, Magic Arrow on an explosion potion frees you
- [ ] Decide whether damage from another player's pet should free a paralyzed player ([[Paralysis]])
- [ ] Test the house front yard in game (small house, keep, castle, custom house). See [[House Front Yard]].
- [ ] Exempt staff from the potion cooldown?
- [ ] Show the remaining cooldown time in the message?
- [ ] Spawn the wind souls somewhere (no spawner uses them yet). See [[Wind Souls]].
- [ ] Test monsters and NPCs walking into houses and the door-close change. See [[House Access]].
- [ ] Chaos shields need good creatures, and wisps (karma 8,000) are now innocent, so Chaos players must go criminal to level. Intended? See [[Lord Shield]].
- [ ] `BaseCreature.cs` was touched but has no change from its backup; check nothing was lost.

## Admin
- [ ] Veteran clothing: check the Cloak of Humility art (0x2B04 is a guess) and decide how players get veteran clothing and dye tubs. See [[Veteran System#Veteran clothing]].
- [ ] Backup routine for `Saves\`. See [[Running the Server]].
- [ ] Fill in the empty rows in [[Custom Systems]].
- [ ] Invisibility: confirm no more unexplained reveals; use `[set RevealDebug true` on a test player to name the cause. Decide if poison ticks should still reveal invisible players. See [[Potions#Invisibility potions]].
- [x] Skill clicks now reveal every hidden player, so the Stealth skill can never be used. Fixed: Stealth now hides you itself. See [[Potions#Invisibility potions]].
- [ ] Test cliff LOS in game (`[LOSCliff show`) and tune `CliffStepHeight` if hills block or cliffs slip through. Save `[LOSCliff` changes with the world. See [[LOS System#Cliffs and ledges]].
- [ ] Cliff LOS false positive on Britain-style town streets (whole street shows as cliff, can't hit a dog). Needs `[LOSCliff info` output from a street tile. See [[LOS System#Cliffs and ledges]].
- [ ] Online list: add an ignore/block option for messages, and maybe a "seen in the last N days" cut-off for offline players. See [[Online List]].
- [x] Ethereal Zostrich uses the red frenzied ostard (0x2136/0x3EA4). See [[Ethereal Mounts]].
- [ ] [[NewGate]]: pause the frame timer when no players are in range (each gate ticks forever).
- [ ] Test [[Fame & Karma]] in game: monster colours, new spawns' karma, PvP fame/karma awards.
- [x] [[Fame & Karma]]: port player karma colours too (ImagineNation: −9000 red, −2500 grey)? Done.
- [ ] Test summons in town: daemon, elementals, energy vortex cast in town and guarded on "guards". See [[Town Guards]].
- [x] Idea: Wall of Stone placed on a blue player makes the caster criminal (walls currently skip occupied tiles). See [[Field Spells]]. Done: town field crime.
- [ ] Metals: mining carts, supply bags, BOD rewards and coloured anvils only know the stock metals (see [[Metals & Ores]]).
- [ ] Test Silver and Golden weapons in game: `[props` DamageLevel = Silver / Golden, check hue 2337 / 2369, label, extra damage on a skeleton (Silver) and more devastating blows (Golden). Decide if +25% undead and 25% devastating blows feel right. See [[Loot Levels]].
- [ ] Test Blackthorn's Army in game: gear locked, 25% armor-piece drop, rusty/old copper names and hue 1455. See [[Blackthorn's Army]].
- [ ] Test the resurrection stone flash in game: looks right, and 1.8 s is long enough to click. See [[Stones#Resurrection Stone]].
- [ ] Test [[Reward Vendors]] in game: `[add StoneRewardVendor`, add a reward, set each payment type (gold, token item, player property, XML attachment), buy as a player, check restock.
- [ ] Test `.c` chat in game with a blue, a criminal and a red character; check the three hues look right. See [[Player Commands#.c and .chat]].
- [ ] Test `.arm` / `.disarm` in game with a real client: target cursor, messages, paperdoll. See [[Player Commands#.arm and .disarm]].
