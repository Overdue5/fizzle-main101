# EventSink

#guide

`EventSink` is RunUO's list of global events: things that happen anywhere in the world that a script can listen to. Hook them in `Initialize()`.

```csharp
public static void Initialize()
{
    EventSink.Login     += new LoginEventHandler( OnLogin );
    EventSink.WorldSave += new WorldSaveEventHandler( OnSave );
    EventSink.PlayerDeath += new PlayerDeathEventHandler( OnDeath );
}

private static void OnLogin( LoginEventArgs e )
{
    e.Mobile.SendMessage( 0x35, "Welcome to Fizzle PvP!" );
}
```

## Commonly used events
| Event | Fires when | Used by |
|---|---|---|
| `Login` / `Logout` | A character enters or leaves the world | [[Veteran System]] (rank on login) |
| `WorldSave` | A world save runs | [[Display Tweaks#Save Banner|Save banner]], [[Regen System]], [[Combat Config]] |
| `PlayerDeath` | A player dies | |
| `Speech` | Anyone speaks | |
| `CharacterCreated` | A new character is made | `CharacterCreation.cs` |
| `Disconnected` | A connection drops | |
| `Crashed` / `Shutdown` | The server is going down | |
| `Movement` | Any movement | (expensive, use with care) |

Full list: `Server/EventSink.cs`.
