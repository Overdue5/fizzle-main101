# Stones

#system

Code: `Scripts/Custom/Stones/`

## Travel Stone
`[add travelstone`. Double-click for a gump of destinations in four sections. Pick one and a **countdown** starts (seconds left over your head, plain grey 0x3B2 in the normal ASCII font, only you see it); gold is only taken if the countdown finishes. Taking any damage, straying too far or **toggling war mode** cancels it with a fizzle effect and a red overhead notice, so **it can't be used to escape a fight**.

| Property (`[props`) | Default |
|---|---|
| GuardedTownCost | 350 gp |
| UnguardedTownCost | 750 gp |
| DungeonCost | 550 gp |
| SpecialCost | 750 gp |
| Delay | 10 s |
| MaxRange (allowed wander) | 5 tiles |
| UseRange | 3 tiles |
| SmokeSeconds | 15 |

Destinations are a fixed list in `TravelStone.cs` (coordinates taken from `Data/Locations/felucca.xml`, the list `[go` uses). Wind and Wind Entrance are under Unguarded Towns. The fare is taken from the backpack first, then the bank. Destinations and include specials like Moonglow Zoo, the Jhelom Fighting Pits and the Yew Crypts. A destination can have its own price (−1 = use its section's price). Files: `TravelStone.cs`, `TravelStoneGump.cs` (twenty per page), `TravelTimer.cs`.

**Effects:** not enough gold (when picking, or when the countdown ends) plays the spell fizzle puff (0x3735) and sound (0x5C) on the player, with the "You cannot afford…" message in the dark red monsters' names use (the Murderer notoriety hue, 0x26). The countdown starts with a hum (sound 0x20E) and icy sparkles (`ChannelHue = 1153`), with a soft chime (0x1F2) and the seconds left overhead each second. On departure and arrival a named `TeleportSmoke` cloud (0x3728) is left for `SmokeSeconds`; smoke never survives a restart. Page turns play 0x55.

**Gump look:** styled like the classic shard list gumps: a light grey ornate page (`PageArt = 3500`, 420×560), a globe (5608) in its own small framed square on the top edge, then *The Travel Stone* (large) with *Whither shall thou journey?* centred right under it, both in the same label font and colour as the destinations (centred by an approximate per-letter width, `MeasureLabel`). Below are three framed boxes in the same 3500 art (they are the separators): the four regions as blue gem buttons (1209/1210), the open one marked with a pin (9009), the places in **two columns of ten** (20 per page) with fares, and *Thy purse* with the back/next arrows (4014/4005) at its ends. No page counter. Text is the outlined label font in hue 1153, the open region hue 56. Label hues are set one lower in code (1152, 55) because the client shows labels one hue higher. Art and hues are the constants at the top of `TravelStoneGump.cs`.

## Bank Stone
`[add bankstone`. Opens your bank box, no banker needed. Use range 3.

## Resurrection Stone
`[add resurrectionstone`. Ghosts double-click it to come back to life. Use range 3. It overrides `OnDoubleClickDead`, because ghosts never reach `OnDoubleClick`. Uses the normal `Resurrect()`, so any region that blocks resurrection also blocks it. A living player who double-clicks it is told "You need to be dead to use the resurrection stone!" (`ResurrectionStone.AliveMessage`). On use it plays the resurrection sound and shows the **parry flash** just above the stone for 1.8 seconds, then it's gone (`GlowEffect` 0x37B9, the same graphic as a shield or weapon parry; `GlowHeight` 10, `GlowSeconds` 1.8). The flash is a short-lived item (`ResurrectionSoul`), so clicking it shows **"a soul of <player name>"**; it never survives a restart. On the player it plays **one sparkle** (0x376A, the same as a healer resurrection) and the **rise-up animation** (`Corpse.PlayRiseAnimation`), corpse nearby or not. If you're resurrected near your corpse, the corpse is still gathered, but without the rejoin's flying items and sounds (`Corpse.SuppressRejoinEffect` is set during the stone's resurrect).
