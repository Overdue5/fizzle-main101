# Skill Scroll

#system

## Overview
The item is named **a skill deed** (it was "a skill scroll"; old ones rename themselves when the server loads). The class is still `SkillScroll`. A blessed, soulbound deed (blank deed graphic), gump title "Skill Deed". Every new character spawns with one in their pack, bound to that character. Double-click it (in your backpack, alive) to open a gump listing every pre-AOS skill (Alchemy to Remove Trap, A–Z, three columns, with your current value). Click skills to tick or untick them; a ticked skill's number shows 50 in yellow as a preview. Trying to tick a fifth says, in red, "You can only choose 4 skills." Press Apply with exactly 4 ticked: each is raised to 50 (a line at the top says you can't choose skills already at 50+; their box can't be ticked and clicking it gives a red message). No chat message on success, just a sound and a sparkle. Over the total skill cap it's refused and the deed is kept.

**Once per character:** players can use one per character, tracked by an account tag `SkillScrollUsed_<serial>`, so a second deed won't work on the same character. Staff (GameMaster+) can use any deed any number of times, and the deed isn't used up for them.

**Soulbound:** only the owner can lift or use it. Players can't drop it on the ground, give it to anyone, trade it, or put it anywhere outside their own backpack (bags inside the pack are fine). Other players and the owner's alts can't use it. Single-click shows `(soulbound)` instead of `(blessed)` (it is still blessed). A deed staff make with `[add SkillScroll` has no owner and binds to the first player who double-clicks it.

## Settings & numbers
| Setting | Value | Where |
|---|---|---|
| Skills per deed | 4 | `SkillScroll.SkillCount` |
| Value set | 50 | `SkillScroll.SkillValue` |
| Skill list | IDs 0–48 (pre-AOS) | `SkillScrollGump.LastSkill` |
| Gump colours | all skill names light blue 0x59; selected yellow 0x35; values light grey 0x47E; title, subtitle, 50+ note, Apply / Cancel black (0) | `SkillScrollGump` hue constants |
| Open sound | 0x55 (book) | `SkillScroll.OpenSound` |
| Graphic / hue | 0x14F0 (blank deed) / 0x48D, blessed | `SkillScroll.DeedID`, constructor |
| Staff bypass | GameMaster+ | `SkillScroll.IsStaff` |
| Used flag | account tag `SkillScrollUsed_<serial>` | `SkillScroll.MarkUsed` |

## Files
- `Scripts/Custom/StartingItems/SkillScroll.cs`
- `Scripts/Misc/CharacterCreation.cs` (gives one in `AddBackpack`)

## Known issues
- [ ] Characters made before this change don't have one; staff have to `[add SkillScroll` for them
