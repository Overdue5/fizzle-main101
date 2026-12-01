# Hues, Sounds & Animations

#guide #reference

## Hues
Hue numbers are used for item colours, label text and message colours. Browse them in game with **`[rarehues`** ([[Admin Tools#Rare Hues browser]]), which paints every hue onto a robe.

| Hue | Colour | Seen in this shard |
|---|---|---|
| `0` | none / default | |
| `0x3B2` (946) | light grey / white text | Veteran "Newbie", gump text |
| `0x481` (1153) | pale blue-white | Gump headings |
| `0x22` (34) | red | Travel fizzle notice, heal potion "must wait" |
| `0x21` (33) | red | "Legendary Player" |
| `0x35` (53) | yellow | "Veteran" rank |
| `0x3F` (63) | green | "Seasoned" rank |
| `0x59` (89) | light blue | "Novice" rank |
| `0x2B` (43) | orange | "Superior Player" |
| `0x501` (1281) | gold | "Elite Player" |
| `100` | blue | Mana potions |
| `0x3E9` | dark grey | Locked rows in the veteran gump |

`SendMessage( text )` with no hue = the normal grey system colour (the potion cooldown message uses this).

## Sounds
`mobile.PlaySound( id )`. Look sounds up in UOFiddler → Sounds.

| ID | Sound | Used by |
|---|---|---|
| `0x2D6` | Drinking | [[Potions]] |
| `0x201` | Magic poof | Shrink / release |
| `0x207` | Glass breaking | Shrink potion landing |
| `0x5C` | Fizzle | Failed spell / interrupted travel |
| `1850` | Click | Travel stone |
| `0x1F2` | Heal | Heal spell |

## Animations (`mobile.Animate( action, 5, 1, true, false, 0 )`)
Human, on foot:
| Action | Animation |
|---|---|
| 9 / 10 / 11 | 1-handed swing / stab / overhead |
| 12 / 13 / 14 | 2-handed swings |
| 16 | Cast (directed) |
| 17 | Cast (area, both arms up) |
| 18 / 19 | Shoot bow / crossbow |
| 20 | Get hit |
| 21 / 22 | Die (back / forward) |
| 31 | Block / punch |
| 32 | Bow (greet) |
| 33 | Salute |
| **34** | **Eat / drink** (potions on foot) |

Human, mounted:
| Action | Animation |
|---|---|
| 23 / 24 | Ride slow / fast |
| 25 | Stand mounted |
| 26 | Mounted attack (1-handed) |
| 27 | Mounted bow |
| **28** | **Mounted crossbow, arms raised** (potions when mounted) |
| 29 | Slap horse |

## Effects
```csharp
m.FixedParticles( 0x376A, 9, 32, 5030, EffectLayer.Waist ); // sparkle (heal)
m.FixedParticles( 0x3709, 10, 30, 5052, EffectLayer.LeftFoot ); // flamestrike column
Effects.SendLocationEffect( loc, map, 0x3728, 13 );            // smoke puff (shrink)
Effects.SendMovingEffect( from, to, 0xF0E, 7, 0, false, false ); // thrown bottle
```
