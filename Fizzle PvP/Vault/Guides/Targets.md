# Targets

#guide

A **target** is the targeting cursor. Spells, `[tele`, shrink potions, `[los add` and bandages all use one.

```csharp
using Server.Targeting;

public class HealTarget : Target
{
    // range, allowGround, flags
    public HealTarget() : base( 12, false, TargetFlags.Beneficial ) { }

    protected override void OnTarget( Mobile from, object targeted )
    {
        Mobile m = targeted as Mobile;

        if ( m == null ) { from.SendMessage( "Target a creature." ); return; }
        if ( !from.CanSee( m ) || !from.InLOS( m ) ) { from.SendLocalizedMessage( 500237 ); return; } // Target can not be seen.

        m.Heal( 20 );
    }

    protected override void OnTargetCancel( Mobile from, TargetCancelType cancelType )
    {
        from.SendMessage( "Cancelled." );
    }
}

// show it
from.SendMessage( "Who do you want to heal?" );
from.Target = new HealTarget();
```

- `targeted` can be a `Mobile`, an `Item`, a `StaticTarget`, or a `LandTarget`. Use `IPoint3D` for "anywhere".
- `allowGround = true` lets them click the floor (teleport, field spells).
- `TargetFlags.Harmful` / `Beneficial` make the server apply criminal and aggression rules.
- Range, line of sight and [[LOS System|LOS blockers]] are checked before `OnTarget` runs.

## This shard's tweaks
- **[[Target Assist]]** lets assistant macros target with no delay step.
- **[[Spell Range]]** sets spell cursor range to **17 tiles** (stock 12).
- **[[Admin Tools#Multi Teleport|MTele]]** re-opens its cursor after every click.
