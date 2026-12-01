# INX Weapon Table

#system #combat

Imagine Nation Xtreme weapon stats, read from `jyourstone/imaginenation` (`Scripts/Items/Weapons`, the `Old*` overrides). Used when **INX weapon table** (`UseInxWeaponTable`) is on, which the **INX 2** preset does. With it off, every weapon keeps its own stats.

- Code: `Scripts/Misc/InxWeaponTable.cs`, read by `BaseWeapon.MinDamage`, `MaxDamage`, `StrRequirement` and `SwingSeconds`.
- A GM `[props` override of MinDamage / MaxDamage / Speed / StrRequirement on one weapon still wins over the table.
- INX speed is the swing time in hundredths of a second, fed straight into the sphere swing timer (then the dex band and animation discount from [[Combat Config]]).
- Their ML weapons (Elven blades, Ornate Axe, Wild Staff, Assassin Spike and the rest) were never converted and still carry RunUO speeds like 41, so they're left out and keep stock stats.
- A weapon class not listed (a custom weapon) uses its nearest listed base class, else its own stats.

## Fizzle stock vs INX
Fizzle swing is the base time at 100 dex with scalar 1.0, before the animation discount; INX is their listed time.

| Weapon | Fizzle dmg | INX dmg | Fizzle swing | INX swing | Fizzle str | INX str |
|---|---|---|---|---|---|---|
| Axe | 6–33 | 18–33 | 2.03s | 3.83s | 35 | 35 |
| Bardiche | 5–43 | 19–48 | 2.88s | 5.16s | 40 | 40 |
| BattleAxe | 6–38 | 18–36 | 2.50s | 4.29s | 40 | 40 |
| BlackStaff | 8–33 | 15–33 | 2.14s | 3.91s | 35 | 35 |
| BladedStaff | 14–16 | 14–16 | 2.03s | 3.83s | 40 | 40 |
| Bokuto | 9–11 | 9–11 | 1.42s | 2.98s | 20 | 20 |
| BoneHarvester | 13–15 | 13–15 | 2.08s | 3.91s | 25 | 25 |
| Bow | 9–41 | 13–20 | 3.75s | 3.38s | 20 | 20 |
| Broadsword | 5–29 | 10–25 | 1.67s | 3.34s | 25 | 25 |
| ButcherKnife | 2–14 | 2–5 | 1.88s | 2.00s | 5 | 5 |
| Cleaver | 2–13 | 2–5 | 1.88s | 2.00s | 10 | 10 |
| Club | 8–24 | 12–19 | 1.88s | 3.02s | 10 | 10 |
| CompositeBow | 15–17 | 15–17 | 3.00s | 5.20s | 45 | 45 |
| CrescentBlade | 11–14 | 11–14 | 1.60s | 3.23s | 55 | 55 |
| Crossbow | 8–43 | 14–30 | 4.17s | 4.18s | 30 | 30 |
| Cutlass | 6–28 | 12–24 | 1.67s | 3.32s | 10 | 10 |
| Dagger | 3–15 | 1–4 | 1.36s | 2.00s | 1 | 1 |
| Daisho | 13–15 | 13–15 | 1.88s | 3.62s | 40 | 40 |
| DoubleAxe | 5–35 | 19–36 | 2.03s | 4.01s | 45 | 45 |
| DoubleBladedStaff | 12–13 | 12–13 | 1.53s | 3.14s | 50 | 50 |
| ExecutionersAxe | 6–33 | 24–33 | 2.03s | 4.08s | 35 | 35 |
| Fists | 1–8 | 1–8 | 2.50s | 2.20s | 0 | 0 |
| GnarledStaff | 10–30 | 14–33 | 2.27s | 3.92s | 20 | 20 |
| Halberd | 5–49 | 20–57 | 3.00s | 6.16s | 45 | 45 |
| HammerPick | 6–33 | 20–45 | 2.50s | 6.04s | 35 | 35 |
| Hatchet | 2–17 | 15–28 | 1.88s | 3.42s | 15 | 15 |
| HeavyCrossbow | 11–56 | 27–39 | 7.50s | 6.83s | 40 | 40 |
| JukaBow | 9–41 | 13–20 | 3.75s | 3.38s | 80 | 80 |
| Kama | 9–11 | 9–11 | 1.36s | 2.90s | 15 | 15 |
| Katana | 5–26 | 13–24 | 1.29s | 3.31s | 10 | 10 |
| Kryss | 3–28 | 11–18 | 1.42s | 2.48s | 10 | 10 |
| Lajatang | 16–18 | 16–18 | 1.36s | 2.90s | 65 | 65 |
| Lance | 17–18 | 17–18 | 3.12s | 5.37s | 95 | 95 |
| LargeBattleAxe | 6–38 | 22–40 | 2.50s | 4.55s | 40 | 40 |
| Longsword | 5–33 | 13–30 | 2.14s | 4.01s | 25 | 25 |
| Mace | 8–32 | 12–33 | 2.50s | 4.41s | 20 | 20 |
| MagicWand | 2–6 | 2–6 | 2.14s | 4.00s | 0 | 0 |
| Maul | 10–30 | 16–29 | 2.50s | 4.31s | 20 | 20 |
| NoDachi | 16–18 | 16–18 | 2.14s | 4.00s | 40 | 40 |
| Nunchaku | 11–13 | 11–13 | 1.60s | 3.23s | 15 | 15 |
| Pickaxe | 1–15 | 1–15 | 2.14s | 4.00s | 25 | 25 |
| Pike | 14–16 | 14–16 | 2.03s | 3.83s | 50 | 50 |
| Pitchfork | 4–16 | 4–16 | 1.67s | 3.33s | 15 | 15 |
| QuarterStaff | 8–28 | 9–35 | 1.56s | 3.55s | 30 | 30 |
| RepeatingCrossbow | 10–12 | 10–12 | 1.83s | 3.56s | 30 | 30 |
| Sai | 9–11 | 9–11 | 1.36s | 2.90s | 15 | 15 |
| Scepter | 14–17 | 14–17 | 2.50s | 4.50s | 40 | 40 |
| Scimitar | 4–30 | 12–25 | 1.74s | 3.42s | 10 | 10 |
| Scythe | 15–18 | 25–39 | 2.34s | 4.75s | 45 | 45 |
| ShepherdsCrook | 3–12 | 3–12 | 2.50s | 4.50s | 10 | 10 |
| ShortSpear | 4–32 | 15–29 | 1.50s | 3.06s | 15 | 15 |
| SkinningKnife | 1–10 | 1–10 | 1.88s | 3.62s | 5 | 5 |
| Spear | 2–36 | 15–34 | 1.63s | 3.51s | 30 | 30 |
| Tekagi | 10–12 | 10–12 | 1.42s | 2.98s | 10 | 10 |
| Tessen | 10–12 | 10–12 | 1.50s | 3.10s | 10 | 10 |
| Tetsubo | 12–14 | 12–14 | 1.67s | 3.33s | 35 | 35 |
| ThinLongsword | 5–33 | 8–34 | 2.14s | 3.96s | 25 | 25 |
| TribalSpear | 2–36 | 13–30 | 1.63s | 3.62s | 30 | 30 |
| TwoHandedAxe | 5–39 | 19–41 | 2.50s | 4.30s | 35 | 35 |
| VikingSword | 6–34 | 12–35 | 2.50s | 4.42s | 40 | 40 |
| Wakizashi | 11–13 | 11–13 | 1.70s | 3.38s | 20 | 20 |
| WarAxe | 9–27 | 13–26 | 1.88s | 3.50s | 35 | 35 |
| WarFork | 4–32 | 16–27 | 1.67s | 3.90s | 35 | 35 |
| WarHammer | 8–36 | 29–47 | 2.42s | 6.18s | 40 | 40 |
| WarMace | 10–30 | 14–30 | 2.34s | 4.20s | 30 | 30 |
| Yumi | 18–20 | 18–20 | 3.00s | 5.20s | 35 | 35 |

## Known issues
- [ ] Test in game with the INX 2 preset: swing times, damage ranges and strength requirements on a spear, katana, halberd and bow.
