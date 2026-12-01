# Spell Range

#system #spells

Stock RunUO limits spell cursors to 12 tiles ("That is too far away."). Here it is **17**. Code: `Scripts/Custom/CombatRange/CombatRange.cs`.

- `CombatRange.SpellRange = 17`. Every spell cursor reads this.
- 18 is the practical maximum: past that, the client hasn't been sent the target.
- Melee and archery were never limited this way (attacks allow anything in update range, 18).
- `[SpellRange <n>` (Administrator) changes it live; cursors already open keep their old range.
