# Mobiles

#guide

A **mobile** is anything alive: players, monsters, animals, vendors, the [[Admin Tools#Test Dummy|test dummy]].

```
Mobile                      (core: Server/Mobile.cs)
 ├─ PlayerMobile            (players: Scripts/Mobiles/PlayerMobile.cs)
 └─ BaseCreature            (everything with an AI: Scripts/Engines/AI/Creature/BaseCreature.cs)
     ├─ monsters, animals
     ├─ BaseMount (horses, your Earth/Frost steeds)
     └─ BaseVendor (shopkeepers)
```

## A simple monster
```csharp
using System;
using Server;
using Server.Items;

namespace Server.Mobiles
{
    [CorpseName( "a fizzle imp corpse" )]
    public class FizzleImp : BaseCreature
    {
        [Constructable]
        public FizzleImp() : base( AIType.AI_Mage, FightMode.Closest, 10, 1, 0.2, 0.4 )
        {
            Name = "a fizzle imp";
            Body = 74;           // imp body
            BaseSoundID = 422;
            Hue = 0x501;

            SetStr( 90, 110 );
            SetDex( 60, 80 );
            SetInt( 80, 100 );
            SetHits( 60, 80 );
            SetDamage( 6, 12 );

            SetSkill( SkillName.Magery, 70.0, 85.0 );
            SetSkill( SkillName.EvalInt, 60.0, 75.0 );
            SetSkill( SkillName.MagicResist, 50.0, 60.0 );
            SetSkill( SkillName.Tactics, 50.0, 60.0 );
            SetSkill( SkillName.Wrestling, 50.0, 60.0 );

            Fame = 2500;
            Karma = -2500;
            VirtualArmor = 30;
        }

        public override void GenerateLoot()
        {
            AddLoot( LootPack.Average );
        }

        public FizzleImp( Serial serial ) : base( serial ) { }

        public override void Serialize( GenericWriter writer ) { base.Serialize( writer ); writer.Write( (int) 0 ); }
        public override void Deserialize( GenericReader reader ) { base.Deserialize( reader ); int version = reader.ReadInt(); }
    }
}
```

`base( AIType, FightMode, rangePerception, rangeFight, activeSpeed, passiveSpeed )`:
- **AIType:** `AI_Melee`, `AI_Mage`, `AI_Archer`, `AI_Animal`, `AI_Vendor`, `AI_Healer`, `AI_Berserk`, `AI_Thief`
- **FightMode:** `Closest`, `Weakest`, `Strongest`, `Aggressor` (only fights back), `None`, `Evil`
- **Speeds:** seconds between AI thinks while fighting / idle. Lower is faster and nastier.

## Useful Mobile members
| Member | Use |
|---|---|
| `Hits / HitsMax`, `Stam / StamMax`, `Mana / ManaMax` | The three bars |
| `Str / Dex / Int`, `RawStr` | Stats |
| `Skills[SkillName.Magery].Base` | Skill values |
| `AccessLevel` | Staff level ([[Access Levels]]) |
| `Mounted`, `Mount`, `Body.IsHuman` | Used by the potion animation ([[Potions]]) |
| `Alive`, `Poisoned`, `Hidden`, `Frozen`, `Paralyzed` | State |
| `Backpack`, `BankBox`, `FindItemOnLayer( Layer.OneHanded )` | Containers and equipment |
| `NetState` | Their connection (null if logged out) |
| `Region` | Where they are (guarded town, dungeon) |

## Useful calls
```csharp
m.SendMessage( "Hello" );              // grey system text (journal)
m.SendMessage( 0x22, "Danger!" );      // coloured
m.SendLocalizedMessage( 500235 );      // client text by cliloc number
m.Say( "Hi" );                         // speech overhead, everyone sees
m.PublicOverheadMessage( Network.MessageType.Regular, 0x3B2, false, "*sips*" );
m.LocalOverheadMessage( Network.MessageType.Regular, 0x22, false, "Only I see this" );
m.PlaySound( 0x2D6 );                  // see [[Hues, Sounds & Animations]]
m.Animate( 34, 5, 1, true, false, 0 ); // action, frames, repeat, forward, repeat?, delay
m.FixedParticles( 0x376A, 9, 32, 5030, EffectLayer.Waist ); // sparkles
m.Heal( 20 ); m.Damage( 20, attacker );
m.MoveToWorld( new Point3D( 1496, 1628, 10 ), Map.Felucca );
m.Resurrect(); m.Kill();
```

## PlayerMobile
All the player-only state: guild, `GameTime` (the [[Veteran System]] uses it), skill locks, murder counts, duel state, `IgnoreMobiles`. Custom player data usually goes here, but adding a field means bumping its save version ([[Serialization & Saves]]). Many systems keep data in a separate static dictionary instead to avoid touching it. The [[Potions|potion cooldown]] does this.
