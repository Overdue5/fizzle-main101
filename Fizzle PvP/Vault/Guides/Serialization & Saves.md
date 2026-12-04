# Serialization & Saves

#guide

Every [[Items|item]] and [[Mobiles|mobile]] writes itself to the save files on every world save (every **5 minutes** here, from `Scripts/Misc/AutoSave.cs`), and reads itself back when the server starts.

## The golden rule
**`Deserialize` must read exactly what `Serialize` wrote, in the same order, with the same types.** If they disagree, the server crashes on startup with a deserialization error, and every object after that one is unreadable.

## Versioning: how to add a field safely
Say the travel stone gets a new `int Discount`:

```csharp
public override void Serialize( GenericWriter writer )
{
    base.Serialize( writer );

    writer.Write( (int) 1 );        // version 1 (was 0)

    writer.Write( m_Discount );     // NEW in version 1: write new fields FIRST

    writer.Write( m_GuardedTownCost ); // version 0 fields, unchanged
    writer.Write( m_DungeonCost );
}

public override void Deserialize( GenericReader reader )
{
    base.Deserialize( reader );

    int version = reader.ReadInt();

    switch ( version )
    {
        case 1:
            m_Discount = reader.ReadInt();
            goto case 0;            // fall through to read the older fields
        case 0:
            m_GuardedTownCost = reader.ReadInt();
            m_DungeonCost = reader.ReadInt();
            break;
    }
}
```
Old saves have version 0 and skip the new field; new saves have version 1 and read it. **Never remove or reorder an existing read**: add a new version instead.

`BasePotion` already does a small trick here: it re-applies `Stackable` every load so old potions pick up the new stacking rule.

## Things that are NOT saved
- **Static fields** (`public static int X`). These come from the code, so changing the code changes them, and they reset on restart. The potion cooldown table and `FastTurn.Enabled` are like this.
- **Timers.** Rebuild them in `Deserialize` if needed.

Systems that need their settings to survive a restart write their own file. [[Combat Config]] writes `Data/CombatConfig.xml` and [[Regen System]] writes its own settings, both on every world save.

> [!warning] Saved config beats code defaults
> For anything kept in `Data/CombatConfig.xml`, the **value in the XML wins** over the number in the `.cs` file. Changing `SwingSpeedScalar = 1.0` in code does nothing if the XML already has a value. Change it with `[combat` instead, or edit the XML.

## Save files
`Saves\World\` (top-level folder, next to `RunUO.sln`) holds `Accounts`, `Items`, `Mobiles`, `Guilds` and `Regions`. **Back up this folder** before big changes. If a bad script corrupts loading, you can roll back to a copy. Automatic backups are in `Saves\Backups\Automatic\`. In code, build save paths with `Core.SavePath( "Folder", "File.bin" )`, never a relative `"Saves/..."` string.

## Commands
`[save` saves now · `[bgsave` saves in the background. Your [[Display Tweaks#Save Banner|save banner]] shows when a save finishes and how long it took.
