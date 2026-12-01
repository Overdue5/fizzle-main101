# How RunUO Works

#guide

The big picture. Start here, then follow the links for each part.

## Two halves: Core and Scripts
| | **Core** (`Server/`) | **Scripts** (`Scripts/`) |
|---|---|---|
| What | The engine: networking, packets, world, saving, timers, the `Mobile` and `Item` base classes | All the game content: spells, skills, monsters, items, gumps, commands, your custom systems |
| Builds into | `RunUO.dll` | `Scripts.dll` |
| Change it when | You need a hook the engine doesn't give you | Almost always: this is where you work |

Both are built by `run.bat` ([[Running the Server]]), so **every change, core or script, needs a restart through `run.bat`**.

Rule of thumb: **put new things in `Scripts/Custom/`** and only touch `Server/` when you have no choice. Core edits are harder to upgrade and easier to break. Your [[LOS System]] is the one custom system that needed a core edit (`Server/Map.cs`).

## The main loop
The server is a single-threaded loop:
1. Read incoming packets from clients and run their handlers (`Server/Network/PacketHandlers.cs`).
2. Run any [[Timers]] that are due.
3. Send outgoing packets.
4. Repeat.

Because it is single-threaded, anything slow (a big loop over `World.Items`, loading a huge file) **freezes the whole shard** while it runs. The [[Admin Tools#World Spawn Orb]] warns about exactly this.

## Startup: Configure and Initialize
When the server starts, RunUO looks through every script class for two special static methods:

```csharp
public static void Configure()  { }  // runs first, before the world loads
public static void Initialize() { }  // runs after the world has loaded
```

This is how systems plug themselves in without you editing anything else. Almost every custom system uses `Initialize()` to:
- register [[Commands]]: `CommandSystem.Register( "Regen", AccessLevel.Administrator, ... )`
- hook events: `EventSink.WorldSave += ...` (see [[EventSink]])

## Everything in the world
- **[[Items]]** are anything you can pick up or that sits on the ground: swords, potions, stones, spawners.
- **[[Mobiles]]** are anything alive: players (`PlayerMobile`), monsters, animals and vendors (`BaseCreature`).
- Each has a unique `Serial` and is saved to disk on every world save. See [[Serialization & Saves]].

## How a player action flows (example: drinking a potion)
1. The client sends a double-click packet with the potion's serial.
2. The core finds the item and calls `item.OnDoubleClick( from )`.
3. `BasePotion.OnDoubleClick` checks range and the [[Potions|global cooldown]], then calls `Drink( from )`.
4. `BaseHealPotion.Drink` heals the player and calls `PlayDrinkEffect`, which plays the sound and animation and starts the cooldown.
5. Packets for the new hit points, the sound and the animation go back out to the client and to everyone nearby.

Almost every feature follows that pattern: **the client sends something, the server calls a virtual method, a script overrides it.**

## Where to look for things
| Want to change… | Look in |
|---|---|
| Swing speed, hit chance, damage | `Scripts/Misc/CombatConfig.cs` (or in game with `[combat`, see [[Combat Config]]) |
| Cast times, mana, fizzle, resist | `Scripts/Misc/SpellConfig.cs` ([[Spell Config]]) |
| Bandages | `Scripts/Misc/BandageConfig.cs` ([[Bandage Config]]) |
| Regeneration | `[regen` ([[Regen System]]) |
| One spell | `Scripts/Spells/<Circle>/<Spell>.cs` |
| One skill | `Scripts/Skills/` |
| A monster | `Scripts/Mobiles/Monsters/` |
| A potion | `Scripts/Items/Skill Items/Magical/Potions/` ([[Potions]]) |
| What a player can do on login / new characters | `Scripts/Misc/CharacterCreation.cs`, `Scripts/Mobiles/PlayerMobile.cs` |
| Era (T2A) | `Scripts/Misc/CurrentExpansion.cs` (`Expansion.None`) |

## Related
[[Gumps]] · [[Commands]] · [[Items]] · [[Mobiles]] · [[Timers]] · [[Targets]] · [[EventSink]] · [[Serialization & Saves]] · [[Packets & Networking]] · [[Hues, Sounds & Animations]]
