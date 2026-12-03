# Hued Mounts

#system

## Overview
15 coloured mounts: five themes, each as a **llama**, a **zos** (frenzied ostard, the red "zostrich") and an **orn** (desert ostard). When one is created (by `[add` or a spawner) it picks a random hue from its theme's list. Each is **15% stronger** than the plain mount it's built on: Str, Dex, hits, damage, Fame, and Magic Resist / Tactics / Wrestling (capped at 100). Taming skill, food, sounds and AI are the same as the plain mount (zos are aggressive like frenzied ostards).

## Settings & numbers
| Theme | Hues | Classes |
|---|---|---|
| Snow | 1153, 2101, 2102, 2265, 2263, 2337, 2340 | `SnowLlama`, `SnowZos`, `SnowOrn` |
| Ice | 1152, 2877, 2878 | `IceLlama`, `IceZos`, `IceOrn` |
| Fire | 1185, 2771, 2433 | `FireLlama`, `FireZos`, `FireOrn` |
| Desert | 1455, 1506, 1508, 1512, 1545, 1548, 1552, 1554, 1557 | `DesertLlama`, `DesertZos`, `DesertOrn` |
| Forest | 1428, 1422, 1436, 1425, 1416, 1410, 1490, 1667 | `ForestLlama`, `ForestZos`, `ForestOrn` |

Strength bonus: `HuedMounts.Bonus = 1.15`.

| Built on | Class | Plain tame skill |
|---|---|---|
| Llama | `RidableLlama` | stock |
| Zos | `FrenziedOstard` | stock |
| Orn | `DesertOstard` | 29.1 |

## Files
- `Scripts/Custom/Mounts/HuedMounts/HuedMounts.cs`: hue lists, `HuedMounts.Setup` (hue + boost), all 15 classes.

## Known issues
- [ ] Not placed on any spawner yet; add them with `[add` or put the class names on spawners.
