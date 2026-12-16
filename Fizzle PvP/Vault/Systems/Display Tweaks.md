# Display Tweaks

#system #ui

Small changes to how things look and read.

## Notoriety colours
`Misc/Notoriety.cs`. Name colours use the Sphere palette.
| Notoriety | Hue | Stock |
|---|---|---|
| Innocent (blue) | 0x63 | 0x59 |
| Ally (green) | 0x44 | 0x3F |
| Enemy (orange) | 0x2B | 0x90 |
| Murderer (red) | 0x26 | 0x22 |
| Criminal / attackable (grey) | 0x3B2 | same |
| Invulnerable (yellow) | 0x35 | same |

**Evil NPCs are red:** wild (not tamed, not summoned) creatures and NPCs are coloured by karma: red at −800 or below, grey at 100 or below (ImagineNation rules, tunable; with the switch off, any negative karma is red). See [[Fame & Karma]]. Code: `MobileNotoriety` in `Misc/Notoriety.cs`.

**No yellow NPC names:** town criers, healers and invulnerable NPCs (quest givers) no longer get `NameHue = 0x35`; they show blue like every other NPC. Quest NPCs are still unkillable. Old saves are cleared on load (`BaseCreature`, `TownCrier`, `Healer` deserialize). Files: `Mobiles/BaseCreature.cs`, `Mobiles/Townfolk/TownCrier.cs`, `Mobiles/Healers/Healer.cs`, `Mobiles/Healers/PricedHealer.cs`.

## Corpse labels
`Items/Misc/Corpses/Corpse.cs`. A creature's corpse is labelled in the colour its name had in life: red for murderous monsters (`AlwaysMurderer`, animated dead, summoned monsters), blue for innocents (`InitialInnocent`, e.g. wisps and healers), grey for everything else. Player corpses keep the notoriety colour. Only the label changes; looting still uses `CorpseNotoriety`.

## Hidden self-click
`Misc/CurrentExpansion.cs` sets `Mobile.DisableHiddenSelfClick = false`, so clicking yourself while hidden shows your full name along with the veteran tag. Stock RunUO hid the name, which left only the vet tag showing.

## NPC speech font
`Mobile.SayTo( Mobile, int )` (Server) now resolves the cliloc number and sends it as ASCII through `PrivateOverheadMessage`, the same font as every other label. Stock sent it as a localized message the client draws in its own unicode font, e.g. a player vendor's "Ah! it feels good to be working again." Player vendors speak in grey (`SpeechHue = 0x3B2`). If a cliloc can't be found it falls back to the old packet.

## Party messages
Party system messages ("Name : joined the party.", "Name has rejoined the party.", invites, party-wide notices) are sent through `Mobile.SendLocalizedMessage`, so they show as plain grey `System` text in the shard font like every other message. They used to go out as raw cliloc packets, which the client drew in its own font and colour. Code: `Party.SendSystemToAll` in `Scripts/Engines/Party/Party.cs`. Party *chat* (what players type) is unchanged.

## Noble ranks
`Misc/Titles.cs`, `PlayerMobile.GetFamePrefix`. Players get a rank before their name by fame (single click and mouse-over), and the paperdoll title reads e.g. "The Dread Baron Gavin" from 10,000 fame. `Titles.MaxFame` is raised to **25,000**. The name refreshes when the rank changes (`Mobile.GetFamePrefix`, Server).
| Fame | Male | Female |
|---|---|---|
| 8,000 | Sir | Dame |
| 10,000 | Lord | Lady |
| 12,500 | Baron | Baroness |
| 15,000 | Viscount | Viscountess |
| 17,500 | Earl | Countess |
| 20,000 | Duke | Duchess |
| 22,500 | Prince | Princess |
| 25,000 | King | Queen |

Reaching Lord/Lady offers the [[Lord Shield]].

## Staff tags
`Custom/StaffTag/StaffTag.cs`, called from `PlayerMobile.OnSingleClick`. Single-clicking a staff member shows their level directly above the name. Both the tag and the staff name are pure white, hue 1153 (`StaffTag.Hue`, and `Mobile.StaffNameHue` in Server; stock staff name hue was 11). Staff show this **instead of** the [[Veteran System]] playtime rank. Players are unchanged.
| Access level | Tag |
|---|---|
| Counselor | [Counselor] |
| GameMaster | [Game Master] |
| Seer | [Seer] |
| Administrator | [Admin] |
| Developer | [Developer] |
| Owner | [Owner] |

## Item labels (`ItemName.cs`)
Equippable items used to answer a single-click with the client-drawn equipment info packet (0xBF.0x10), which can't be styled. Now they send normal labels, with tags stacked above the name:
```
(blessed)
(exceptional)
(poison charges: 4)
a bronze platemail tunic crafted by Gavin
```
`BracketAttributes = true` wraps the attribute line in brackets.

## Creature names (`CreatureNames.cs`)
"a dire wolf" displays as **"Dire Wolf"**, "an orc lord" as **"Orc Lord"**. Small words stay lowercase ("Lord of the Dead"), and names that already have capitals are left alone. Only the display changes; saves and spawners are untouched. `Enabled = true`.

## Plurals (`Plural.cs`)
Stack labels read naturally: "empty bottle", "2 empty bottles", "500 nightshade" (reagents don't take an s), "suits of plate". It handles tiledata's inconsistent names (ingots are stored plural, bottles singular).

## Commas in numbers
Amounts of 1,000 or more get commas: "1,000 gold coins", "25,000 cloth", "Price: 1,000" on player vendors, "A bank check: 25,000", bolts of cloth and commodity deeds. Everything goes through `Plural.Number` (`Scripts/Custom/Plural.cs`), which `Plural.Format` uses for every stack label. Player vendor prices (`VendorItem.FormattedPrice`) used to get commas only from ML on.

## One label font
Every item label should be grey ASCII text in the shard font. A few items sent their own raw cliloc or unicode packet instead, which the client draws in its own whitish font. These now go through `LabelTo` / `LabelToAffix`: bank check, cloth, uncut cloth, bolt of cloth, completed treasure map, key description. Quest-only corpses from later eras (Uzeraan, militia fighter) still use the old packet.

## Player vendors
- **Name colour:** player vendors no longer have the yellow (0x35) name; `NameHue = -1` lets notoriety colour them blue like regular vendors. Vendors from older saves are fixed on load. Code: `Scripts/Mobiles/Vendors/PlayerVendor.cs`.
- **Charge:** a flat **500 gold per UO day** (`PlayerVendor.FlatChargePerDay`), taken from the vendor's account then held gold. A UO day is 2 real hours, so that is 6,000 gold per real day. Stock was 20 + 1 per 500 gold of listed items over 500.
- **Set Name:** the owner gump (double-click your vendor) has a **Set Name** button under See Goods. It asks for the new name in a text prompt (20 characters max, checked by `NameVerification`) and reopens the gump. Code: `PlayerVendorOwnerGump` in `Scripts/Gumps/PlayerVendorGumps.cs`; rename and shop-name prompts now reopen the T2A gump instead of the AoS one.

## Vendor greetings (`VendorGreetings.cs`)
Each trade has five of its own lines when hailed (smiths sound like smiths). It walks up the class tree, so subclasses inherit lines. Adding a trade is one `Add()` call.

## Save Banner (`SaveBanner/SaveBannerGump.cs`)
A small banner in the top-left after every world save, showing how long it took. It stays **6 s**, at offset (10, 10). It can't be clicked, dragged or closed, and is sent *after* the save finishes so it doesn't sit in the send queue behind the freeze.

## Overhead countdowns
Countdowns over a player's head are plain grey (0x3B2) ASCII in the normal shard font, seen only by that player:
- **Stuck menu** (Help → my character is stuck): while you're frozen waiting to be moved (always **60 s**, `StuckMenu.StuckDelaySeconds`; stock was a random 10 s to 2 min), the seconds left count down over your head, and you're **turned to stone** like the `[stone` command (body, hair and everything worn in hue 1154, quietly, with no stone message or sound). When the countdown ends your normal colours come back, then you're moved with the **travel stone smoke**: a named smoke cloud and sound 0x1FE where you left and again where you arrive, lingering 15 s (`StuckSmokeSeconds`). Stock showed nothing. Code: `TeleportTimer` in `Scripts/Engines/Help/StuckMenu.cs`.
- **Travel stones**: the trip countdown. It used to be light blue (0x482) in the client's unicode font. Code: `Scripts/Custom/Stones/Travel/TravelTimer.cs`. See [[Stones]].

## Face on double-click
Double-clicking another player turns you to face them, then opens their paperdoll as usual. Skipped while you're frozen, paralyzed or turned to stone. Code: `PlayerMobile.OnDoubleClick`.

## Pet control tags
The stock (summoned) / (tame) / (bonded) tags over controlled creatures are off (`BaseCreature.ShowControlTags = false`). Only **(bonded)** is shown: single-clicking a bonded, commandable pet shows grey (0x3B2) "(bonded)" over it, and it's added to the name tooltip too. Summoned, tame-but-unbonded and wild creatures show no tag. Toggle with `BaseCreature.ShowBondedTag` (default `true`). Code: `OnSingleClick` and `AddNameProperties` in `Scripts/Mobiles/BaseCreature.cs`.

## Shard name
The shard is **The Final Era**. The name is set in these places; change all of them together:

| Where players / staff see it | File |
|---|---|
| Shard list on the login screen | `Scripts/Misc/ServerList.cs` (`ServerName`) |
| Startup console: title logo (Old English lettering in Braille between the two crosses), "Shard" line, window title | `Server/ConsoleUI.cs` (`ShardName`, `BuildLogo`) |
| Server window title | `run.bat` |
| Online list header ("The Final Era Online List") | `Scripts/Custom/OnlineList/OnlineList.cs` (`ShardName`) |
| Lord's Shield window title | `Scripts/Custom/Rewards/LordSheild/LordShieldGump.cs` |
| Welcome message for new characters | `Scripts/Misc/WelcomeTimer.cs` |
| Web status page title | `Scripts/Misc/WebStatus.cs` |

Not renamed: the folder names, `// Fizzle:` code comments, and the region controller's `FizzlePvP` property (renaming it would change the `[props` name staff use).

## Startup console banner (`Server/ConsoleUI.cs`, `Server/BannerEyes.cs`)
Printed when the server starts: the title logo (*The Final Era*), then an ASCII-art portrait (red eyes under black bangs) beside the shard info panel. The portrait is 58 x 14 characters, drawn from an ink map built into `BannerEyes.cs` (each character is picked to match the shape of the ink under it).

| Animation | Detail |
|---|---|
| Blink | every 2.8-6.3 s, 0.4 s long; 1 in 4 is a double blink |
| Hair | sways sideways, more toward the tips; the eyes and lashes stay still |
| Irises | red glow pulses slowly |
| Title crosses | light sweep and sparkle every 4 s |

The animation only runs in a true-colour console that is wide enough (no line wrap). It checks the console before each frame and stops for good if the banner is no longer where it expects, so it never draws over log lines.