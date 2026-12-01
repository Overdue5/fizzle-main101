# Commands

#guide #commands

Commands are typed in game with the prefix **`.`** (for example `.add`, `.props`, `.combat`). Set in `Scripts/Commands/Handlers.cs` (`CommandSystem.Prefix`); stock RunUO uses `[`. Staff (Counselor and up) can still type `[` too (`PlayerMobile.StaffAltPrefix`, checked in `PlayerMobile.DoSpeech`); players only have `.`. Older notes in this vault still write commands with `[`. Read them as `.`.

## Making a command
```csharp
using Server.Commands;

public static void Initialize()
{
    CommandSystem.Register( "Heal", AccessLevel.GameMaster, new CommandEventHandler( Heal_OnCommand ) );
}

[Usage( "Heal [amount]" )]
[Description( "Heals you, fully or by an amount." )]
private static void Heal_OnCommand( CommandEventArgs e )
{
    Mobile from = e.Mobile;

    if ( e.Length > 0 )
        from.Heal( e.GetInt32( 0 ) );   // [heal 25
    else
        from.Hits = from.HitsMax;       // [heal
}
```
- `e.Mobile` is who typed it.
- `e.Length` is how many words came after the command; `e.GetString(i)`, `e.GetInt32(i)`, `e.GetDouble(i)`, `e.GetBoolean(i)` read them.
- `e.ArgString` is everything after the command as one string.
- Want them to click on something? Send a target: `from.Target = new MyTarget();` (see [[Targets]]).

## Access levels
From lowest to highest: **Player → Counselor → GameMaster → Seer → Administrator → Developer → Owner**. A command registered at `GameMaster` works for GM and everyone above it. See [[Access Levels]].

## `[CommandProperty]`: editing things with `[props`
Put `[CommandProperty( AccessLevel.GameMaster )]` on a property and it shows up in the `[props` gump, where staff can edit it live:

```csharp
[CommandProperty( AccessLevel.GameMaster )]
public int DungeonCost { get { return m_DungeonCost; } set { m_DungeonCost = value; } }
```
The travel stone does this, so every stone's prices, delay and range can be changed with `[props` and a click on the stone. **Remember to save the value in `Serialize`**, or it resets after a restart ([[Serialization & Saves]]).

`[Constructable]` on a constructor is what lets `[add` create the item.

See [[Staff Commands]] for the full cheat sheet of commands on this shard.
