# Old-Style Menus

#system #ui

Pre-AoS grey **item-list menus** (`ItemListMenu`) instead of modern gumps. Code: `Scripts/Custom/Menus/`.

| Menu | Replaces | Notes |
|---|---|---|
| `CraftMenu` | `CraftGump` for **every** craft skill | Built from `CraftSystem` data, so new crafts work automatically. Results show overhead (menus have no header). `CraftMenuHelper.Enabled = true` |
| `BlacksmithMenu` | Blacksmith gump | Repair / Smelt / Shields / Armor / Weapons + two **Special** entries when carrying coloured ingots (pick the ore in `SmithMaterialMenu`) |
| `CraftRequirementsGump` | "You don't have the resources" | Parchment scroll listing every material: wanted vs carried, shortfalls marked |
| `PolymorphMenu` | `PolymorphGump` | Pick a form |
| `SummonCreatureMenu` | Random summon | Caster picks the creature |
| `ReleasePetMenu` | "all release" releasing everything | Lists **every** pet and summon you own, at any range (from `PlayerMobile.AllFollowers`; stabled, shrunk and ridden ones are left out); pick one. Opened from the player's own speech (`EventSink.Speech` in `ReleasePetMenu.Initialize`), so no pet has to hear it. One menu per second per player. Icons come from the shrink statue table (`Server.Custom.Shrink.ShrinkTable`, see [[Shrink System]]) with the pet's hue, so horses show their colour. Picking a pet releases it at once, at any distance, with no control roll (`DoOrderRelease` called directly; the queued order never ran for far-away pets whose AI was asleep) |

Menus vs gumps: menus are a simple list of `(item art, text)` rows and the reply is just the row index. See [[Gumps#Gumps vs. Menus]].
