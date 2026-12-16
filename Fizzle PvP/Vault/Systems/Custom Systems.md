# Custom Systems

#system #index

Everything under `Scripts/Custom/`, plus the custom config files in `Scripts/Misc/`.

| Folder / file | What it does | Note |
|---|---|---|
| AdminCommands | AddFence, AddSign, ArmorShow, MoveUp/Down/Left/Right, MultiTele, TestDummy | [[Admin Tools]] |
| PvXSystem | PvP & PvM leaderboard board: top kills, deaths and K/D; `[add pvxboard` | [[PvX Leaderboard]] |
| TrashCan | `[add trashcan`: hue 1154 barrel with a lid; open from either part (one shared barrel); 30–60 s after something goes in, it eats everything with a burp emote | [[Trash Can]] |
| CombatRange | Spell range 17 | [[Spell Range]] |
| EventSystem | 1v1 event: Event Master NPC (join / spectate, fireworks), stored gear + event kit, arena fights to a champion; `[EventStart` / `[EventStop` | [[Event System]] |
| FoodSystem | Hunger: eat every 24 h online; starving hurts down to half health and halves skill gain; `[HungerTarget`, `[SetHunger`, `[HungerTick`, `[HungerSpeed`, `[HungerStaff` | [[Hunger System]] |
| FameKarma | Karma name colours, random creature karma, PvP fame/karma | [[Fame & Karma]] |
| FastTurn | Smooth turning | [[FastTurn]] |
| FieldRules | Field durations, caster immunity, top field wins | [[Field Spells]] |
| HueBrowser | `[rarehues` | [[Admin Tools#Rare Hues browser]] |
| LOSSystem | Line-of-sight blockers; cliffs and blockers work like Sphere 0.55i | [[LOS System]], [[Sphere LOS Blockers]] |
| Metals | Metal table: skill and AR for all 27 ores | [[Metals & Ores]] |
| BloodyBandage | Bloody bandage left after a successful bandage | [[Bandage Config#Bloody bandages]] |
| LuckClothing | Hue 68 clothing with 1–5% luck per piece (cap 25%): a bit more gold, better weapon levels, higher rare-drop chances; `[luck` | [[Luck Clothing]] |
| Menus | Old-style craft / polymorph / summon / release menus | [[Old-Style Menus]] |
| Monsters/BlackthornsArmy | Dragon-strength Blackthorn warriors, archers and mages; every kill drops one or two pieces of their plate | [[Blackthorn's Army]] |
| Monsters/WindMonsters | Ten trade-themed wind soul monsters and their decaying drops | [[Wind Souls]] |
| Mounts | Earth & Frost steeds | [[Admin Tools#Earth & Frost Steeds]] |
| Mounts/Ethereal | The six ethereal mounts (Horse, Llama, Ostard, Zostrich, Polarbear, Beetle) | [[Ethereal Mounts]] |
| Mounts/HuedMounts | 15 coloured llamas, zos and orns (Snow, Ice, Fire, Desert, Forest), random hue, 15% stronger | [[Hued Mounts]] |
| ArmCommand | `.arm` / `.disarm`: equip saved weapons per hand, put them away | [[Player Commands#.arm and .disarm]] |
| Bandages/BandageSelfCommand.cs, Wands/UseWandCommand.cs, Scrolls/UseScrollCommand.cs, `Commands/Handlers.cs` (Where) | `.bandageself`, `.usewand <type>`, `.usescroll <spell>`, player `.where` | [[Player Commands]] |
| GlobalChat | `.c` / `.chat`: shard-wide chat, `[Name]: text` in the sender's blue / grey / red | [[Player Commands#.c and .chat]] |
| OpenDoor | `.opendoor`: opens the door you face, or the nearest within 3 tiles | [[Open Door]] |
| OnlineList | `[on` / `[online` player list (online A–Z, then offline in grey) and player-to-player messages | [[Online List]] |
| Potions | Mana potions, Essence Dust | [[Potions]] |
| Rewards/LordSheild | Chaos / Order shield at 10,000 fame, grows by absorbing souls | [[Lord Shield]] |
| Rewards/RC2RewardsSystem | Staff-built reward stones and NPCs (`StoneRewardVendor`, `MobileRewardVendor`) with their own currency (gold, item, property or XML attachment), rewards and restock; from Imagine Nation | [[Reward Vendors]] |
| RegenGump | `[regen` | [[Regen System]] |
| SaveBanner | World save banner | [[Display Tweaks#Save Banner]] |
| ConsoleUI / BannerEyes | Startup console banner: animated ASCII eyes (blink, swaying hair) | [[Display Tweaks#Startup console banner]] |
| ShrinkSystem | Pet statues | [[Shrink System]] |
| Stones | Bank, resurrection, travel | [[Stones]] |
| HelpGump | `.help` / `.commands` for players: parchment scroll of their commands; click one for what it does | [[Help Gump]] |
| StaffTag | `[Owner]`, `[Admin]`, `[Game Master]`... above staff names on single click | [[Display Tweaks#Staff tags]] |
| StartingItems | Starter items every new character gets: soulbound, once-per-character skill deed (4 skills to 50) and stat ball (stats to 60 / 45 / 35), plus a blessed command list scroll | [[Skill Scroll]], [[Stat Ball]], [[Help Gump]] |
| NewGate | Animated gate (0x4BCB–0x4BD8) | [[NewGate]] |
| TargetAssist | No-delay macros | [[Target Assist]] |
| VeteranSystem | Playtime ranks, veteran coins | [[Veteran System]] |
| XmlSpawner2 | Spawner engine (docs in its `Docs` folder) | |
| CreatureNames.cs, ItemName.cs, Plural.cs, VendorGreetings.cs | Display | [[Display Tweaks]] |
| DelayedPoison.cs | Retired slow poison | [[Delayed Poison]] |
| FullSpellbook.cs, PvPStone.cs, WorldSpawnOrb.cs | Staff / test items | [[Admin Tools]] |
| `Misc/CombatConfig.cs`, `CombatPresets.cs`, `Gumps/CombatConfigGump.cs` | `[combat` | [[Combat Config]] |
| `Misc/SpellConfig.cs` | Casting rules | [[Spell Config]] |
| `Misc/BandageConfig.cs` | Bandages | [[Bandage Config]] |
| `Misc/LootPack.cs` | Rarer magic weapon / armor levels | [[Loot Levels]] |
| RegionInABox | Custom Regions in a Box (Region Controller stone), from Imagine Nation | [[Region Controller]] |
| PetEmotes | Hungry / grunt / poop emotes for tamed animals and mounts, horse dung | [[Pet Emotes]] |
| `Misc/SkillEmotes.cs` | Red overhead emotes for crafting, taming, poisoning | [[Skill Emotes]] |
| `Misc/InxWeaponTable.cs` | Imagine Nation weapon stats for the INX 2 preset | [[INX Weapon Table]] |
| `Multis/BaseHouse.cs`, `Regions/HouseRegion.cs` | Lock down / secure on the tile row in front of houses | [[House Front Yard]] |
| `Regions/GuardedRegion.cs` | Guards can be called on monsters in town | [[Town Guards]] |
| Guards | Guards swing before their insta-kill | [[Town Guards]] |
| `Regions/HouseRegion.cs`, `Doors/HouseDoors.cs`, `Doors/BaseDoor.cs` | Monsters enter houses; manual door close always works | [[House Access]] |
| `Misc/Titles.cs`, `Misc/Notoriety.cs`, `Corpses/Corpse.cs` | Noble ranks, Sphere name colours, corpse label colours | [[Display Tweaks]] |
| `Spells/Base/Spell.cs`, `MagerySpell.cs` | Target-first casting, walk while casting | [[Sphere Style]] |
| `Mobiles/PlayerMobile.cs`, `Spells/First/MagicArrow.cs`, `BaseExplosionPotion.cs` | Cast while paralyzed; only other players' damage or an arrowed explosion potion frees you | [[Paralysis]] |

Making a new one? Copy the **System** template, and see [[How RunUO Works]].
