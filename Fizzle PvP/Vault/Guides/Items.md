# Items

#guide

Everything you can pick up or that sits on the ground is an `Item`. Your custom stones, potions, orbs and statues are all items.

## The smallest useful item
```csharp
using System;
using Server;

namespace Server.Items
{
    public class FizzleCoin : Item
    {
        [Constructable]                       // lets [add FizzleCoin work
        public FizzleCoin() : base( 0xEED )   // item art (gold coin)
        {
            Name = "a Fizzle coin";
            Hue = 0x501;                       // gold
            Weight = 0.1;
            Stackable = true;
        }

        public FizzleCoin( Serial serial ) : base( serial ) { } // REQUIRED for loading saves

        public override void OnDoubleClick( Mobile from )
        {
            if ( !IsChildOf( from.Backpack ) )
            {
                from.SendLocalizedMessage( 1042001 ); // That must be in your pack for you to use it.
                return;
            }

            from.SendMessage( "The coin glints." );
        }

        public override void Serialize( GenericWriter writer )
        {
            base.Serialize( writer );
            writer.Write( (int) 0 ); // version
        }

        public override void Deserialize( GenericReader reader )
        {
            base.Deserialize( reader );
            int version = reader.ReadInt();
        }
    }
}
```

## The parts every item needs
1. **`[Constructable]` constructor:** what `[add` and loot use.
2. **`( Serial serial )` constructor:** used only when loading the world. Leave it empty. **Without it the server will refuse to load saves containing the item.**
3. **`Serialize` / `Deserialize`:** what gets written to and read from the save. See [[Serialization & Saves]].

## Useful things to override
| Override | Called when |
|---|---|
| `OnDoubleClick( Mobile from )` | Someone double-clicks it |
| `OnDoubleClickDead( Mobile from )` | A ghost double-clicks it (the [[Stones#Resurrection Stone]] overrides this, because ghosts never reach `OnDoubleClick`) |
| `OnSingleClick( Mobile from )` | Single-click label (see [[Display Tweaks]]) |
| `OnMoveOver( Mobile m )` | Someone walks onto it (traps, gates) |
| `OnDragDrop( Mobile from, Item dropped )` | Something is dropped on it |
| `OnEquip` / `OnRemoved` | Worn or taken off |
| `OnDelete()` | It is being deleted (the shrunk pet statue deletes its pet here) |
| `DisplayLootType`, `LabelNumber`, `Name` | How it is named |

## Useful properties
`Movable` (false = locked down), `Visible`, `Hue`, `Amount`, `Stackable`, `LootType` (`Blessed`, `Newbied`), `Weight`, `Layer` (for clothes/armour), `Map`, `Location`, `Parent`, `RootParent`.

## Common calls
```csharp
from.AddToBackpack( new FizzleCoin() );     // give an item (drops at feet if pack full)
item.MoveToWorld( from.Location, from.Map );// put it on the ground
item.Consume();                              // take one from a stack (deletes at 0)
item.Delete();                               // remove completely
from.Backpack.ConsumeTotal( typeof( Gold ), 100 ); // take 100 gold, false if they lack it
from.InRange( item.GetWorldLocation(), 2 );  // range check
```

## Adding one in game
`[add FizzleCoin`. The class name, any capitalisation. `[add FizzleCoin set Hue 1153` sets properties at the same time.
