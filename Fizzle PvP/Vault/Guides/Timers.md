# Timers

#guide

Anything that happens **later** or **repeatedly** uses a timer: cooldowns ending, poison ticks, the travel stone countdown, the save banner disappearing.

## One-shot: `Timer.DelayCall`
```csharp
// Say something in 3 seconds
Timer.DelayCall( TimeSpan.FromSeconds( 3.0 ), delegate { from.SendMessage( "Three seconds later!" ); } );

// With a parameter (the heal potion lock does it this way)
Timer.DelayCall( TimeSpan.FromSeconds( 10.0 ), new TimerStateCallback( ReleaseHealLock ), from );
```

## Repeating
```csharp
// Every 1 second, 5 times
Timer.DelayCall( TimeSpan.Zero, TimeSpan.FromSeconds( 1.0 ), 5, delegate { from.SendMessage( "tick" ); } );
```

## A timer class (for anything with state)
```csharp
public class CountdownTimer : Timer
{
    private Mobile m_From;
    private int m_Left;

    public CountdownTimer( Mobile from, int seconds ) : base( TimeSpan.FromSeconds( 1.0 ), TimeSpan.FromSeconds( 1.0 ) )
    {
        m_From = from;
        m_Left = seconds;
        Priority = TimerPriority.TwoFiftyMS;
    }

    protected override void OnTick()
    {
        if ( m_From.Deleted || !m_From.Alive ) { Stop(); return; }

        if ( --m_Left <= 0 )
        {
            m_From.SendMessage( "Go!" );
            Stop();
        }
        else
            m_From.SendMessage( m_Left.ToString() );
    }
}

// usage
new CountdownTimer( from, 5 ).Start();
```
The [[Stones#Travel Stone|travel stone]]'s `TravelTimer` is a real example: it ticks quickly, watches for hit point loss and movement, and cancels the trip.

## Cooldowns without a timer
Often you don't need a timer at all, just a timestamp. The [[Potions|potion cooldown]] stores "next allowed drink" per player and compares it with `DateTime.UtcNow`. That is cheaper and can't leak.

```csharp
if ( DateTime.UtcNow < next ) { from.SendMessage( "Not yet!" ); return; }
next = DateTime.UtcNow + TimeSpan.FromSeconds( 12.0 );
```

`BeginAction( typeof(X) )` / `EndAction( typeof(X) )` on a mobile is the stock "lock" pattern (heal potions use it).

## Tips
- Timers keep running after a mobile logs out or dies. Always check `Deleted` and `Alive` in `OnTick`.
- Timers aren't saved ([[Serialization & Saves]]).
- `[DumpTimers` (admin) lists running timers if you suspect a leak.
- `TimeSpan.Zero` delay means "next server slice". The save banner uses it to run just *after* the save finishes.
