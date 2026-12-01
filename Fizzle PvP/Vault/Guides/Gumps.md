# Gumps

#guide #gumps

A **gump** is any window the server opens on the player's screen: the [[Combat Config|combat config]], the travel stone picker, the veteran rank window, the save banner. The server describes the gump as a list of pieces (backgrounds, text, buttons), the client draws it, and when the player clicks a button the client sends back which button and what was typed.

> [!important] Gumps are stateless
> The client only reports **which button was pressed** plus any checkboxes and text. All the logic runs on the server in `OnResponse`. To "refresh" a gump you send a brand new one.

## The life of a gump
1. Code builds it: `new MyGump( player )`. The constructor adds the pieces.
2. Code sends it: `player.SendGump( new MyGump( player ) );`
3. The player clicks a reply button, or right-clicks to close it (button 0).
4. The server calls `OnResponse( NetState sender, RelayInfo info )` on that gump.
5. You read `info.ButtonID` and act. If you want the window to stay open, send it again.

## A complete example
Drop this into `Scripts/Custom/Examples/HelloGump.cs`, rebuild, then type `[hello` in game.

```csharp
using System;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Network;

namespace Server.Custom
{
    public class HelloGump : Gump
    {
        // Button IDs. 0 is reserved: it means "closed with right-click".
        private const int ButtonHeal  = 1;
        private const int ButtonName  = 2;
        private const int EntryName   = 0;   // text entry id
        private const int SwitchLoud  = 100; // checkbox id

        public static void Initialize()
        {
            CommandSystem.Register( "Hello", AccessLevel.Player, new CommandEventHandler( Hello_OnCommand ) );
        }

        private static void Hello_OnCommand( CommandEventArgs e )
        {
            e.Mobile.CloseGump( typeof( HelloGump ) ); // never stack two copies
            e.Mobile.SendGump( new HelloGump( e.Mobile ) );
        }

        public HelloGump( Mobile m ) : base( 100, 100 ) // x, y on screen
        {
            Closable = true;    // right-click closes it
            Dragable = true;    // can be moved
            Disposable = true;
            Resizable = false;

            AddPage( 0 );                               // page 0 is always visible
            AddBackground( 0, 0, 300, 200, 9270 );      // dark stone frame
            AddAlphaRegion( 10, 10, 280, 180 );         // see-through tint

            AddHtml( 0, 20, 300, 20, "<CENTER><BASEFONT COLOR=#FFD700>Hello!</BASEFONT></CENTER>", false, false );
            AddLabel( 30, 55, 0x3B2, "Hits: " + m.Hits + " / " + m.HitsMax );

            // A reply button: normal art, pressed art, our id
            AddButton( 30, 85, 4005, 4007, ButtonHeal, GumpButtonType.Reply, 0 );
            AddLabel( 65, 85, 0x481, "Heal me" );

            // A text box with a background behind it
            AddImageTiled( 30, 120, 160, 20, 2624 );
            AddTextEntry( 32, 120, 156, 20, 0x3B2, EntryName, m.Name );
            AddButton( 200, 120, 4005, 4007, ButtonName, GumpButtonType.Reply, 0 );

            // A checkbox
            AddCheck( 30, 150, 210, 211, false, SwitchLoud );
            AddLabel( 55, 150, 0x3B2, "Say it out loud" );
        }

        public override void OnResponse( NetState sender, RelayInfo info )
        {
            Mobile m = sender.Mobile;

            if ( m == null || info.ButtonID == 0 )
                return; // closed

            bool loud = info.IsSwitched( SwitchLoud );

            switch ( info.ButtonID )
            {
                case ButtonHeal:
                    m.Hits = m.HitsMax;
                    if ( loud ) m.Say( "I feel great!" );
                    break;

                case ButtonName:
                    TextRelay t = info.GetTextEntry( EntryName );
                    if ( t != null && t.Text.Trim().Length > 0 )
                        m.SendMessage( "You typed: " + t.Text.Trim() );
                    break;
            }

            m.SendGump( new HelloGump( m ) ); // re-open so it "updates"
        }
    }
}
```

## The pieces (Add… methods)
All coordinates are **pixels from the gump's top-left corner**.

| Method | What it draws | Notes |
|---|---|---|
| `AddPage( n )` | Starts page *n* | Page 0 shows on every page. Use 1, 2, 3… for tabs |
| `AddBackground( x, y, w, h, gumpID )` | A resizable framed panel | Common IDs: `9270` dark stone, `9200` grey, `5054` light, `3500` parchment, `2600` scroll, `9390` rolled scroll with rollers (travel stone) |
| `AddAlphaRegion( x, y, w, h )` | Semi-transparent dark tint | Put it over a background for the "glass" look |
| `AddImage( x, y, gumpID [, hue] )` | A single gump image | |
| `AddImageTiled( x, y, w, h, gumpID )` | Repeats an image to fill a box | Used for bars, separators and text box backing (`2624` is a dark fill) |
| `AddItem( x, y, itemID [, hue] )` | Draws item art (a sword, a robe) | Used by the [[Admin Tools#Rare Hues browser|hue browser]] |
| `AddLabel( x, y, hue, text )` | Plain text in a hue | Fast and simple. Has a dark outline |
| `AddLabelCropped( x, y, w, h, hue, text )` | Label that gets cut off | |
| `AddHtml( x, y, w, h, html, background, scrollbar )` | Text with basic HTML | `<CENTER>`, `<BR>`, `<B>`, `<BASEFONT COLOR=#RRGGBB>`. Can scroll |
| `AddHtmlLocalized( … number … )` | Client text by cliloc number | |
| `AddButton( x, y, normalID, pressedID, buttonID, type, param )` | A clickable button | `GumpButtonType.Reply` sends to the server; `GumpButtonType.Page` flips to page `param` with no server trip |
| `AddImageTiledButton( … )` | A button with item art on it | |
| `AddCheck( x, y, offID, onID, start, switchID )` | Checkbox | Read with `info.IsSwitched( id )` |
| `AddRadio( … )` + `AddGroup( n )` | Radio buttons, one per group | Same `IsSwitched` |
| `AddTextEntry( x, y, w, h, hue, entryID, text )` | A text box | Read with `info.GetTextEntry( id ).Text` |
| `AddTooltip( cliloc )` | Tooltip on the previous element | Not in T2A-era clients |

### Common button art
| IDs (normal / pressed) | Looks like |
|---|---|
| `4005 / 4007` | Right arrow (the classic "OK" button) |
| `4014 / 4016` | Left arrow (back) |
| `4017 / 4019` | X (cancel) |
| `247 / 248` | "OKAY" |
| `241 / 242` | "CANCEL" |
| `2117 / 2118` | Small round bullet |
| `210 / 211` | Checkbox off / on |
| `208 / 209` | Radio off / on |

Look up any gump art in **UOFiddler → Gumps** (by ID) and item art in **UOFiddler → Items**.

## Pages (tabs without a server round trip)
```csharp
AddPage( 0 );                // always visible: frame + tab buttons
AddBackground( 0, 0, 400, 300, 9270 );
AddButton( 20, 20, 4005, 4007, 0, GumpButtonType.Page, 1 ); // go to page 1
AddButton( 20, 45, 4005, 4007, 0, GumpButtonType.Page, 2 ); // go to page 2

AddPage( 1 );
AddLabel( 100, 20, 0x3B2, "This is page one" );

AddPage( 2 );
AddLabel( 100, 20, 0x3B2, "This is page two" );
```
Use pages for long lists (the travel stone shows ten destinations a page). Everything is sent at once, so keep it under a few hundred entries.

## Gump properties
| Property | Default | Meaning |
|---|---|---|
| `Closable` | true | Right-click closes it (sends button 0) |
| `Dragable` | true | Player can move it |
| `Resizable` | true | Has no real effect on most gumps; set false |
| `Disposable` | true | |

The [[Display Tweaks#Save Banner|save banner]] sets `Closable = false` and `Dragable = false` because it is a notice, not a window.

## Opening, closing and checking
```csharp
from.SendGump( new MyGump( from ) );       // open
from.CloseGump( typeof( MyGump ) );        // close any open copy
from.HasGump( typeof( MyGump ) );          // is one open?
```
Always `CloseGump` before `SendGump` if a command could open it twice. Otherwise copies stack up.

## Security: never trust the response
A cheating client can send **any** button ID and any text, even for buttons you never drew. In `OnResponse` always:
- re-check access level (`RegenGump` re-checks `AccessLevel.Administrator` even though the command already did)
- re-check range (`if ( !from.InRange( stone, 3 ) ) return;`)
- re-check gold, ownership and alive state. Things can change while the gump sits open. The [[Admin Tools#World Spawn Orb|world spawn orb]] re-checks on confirm because "the gump could have sat open across a demotion".
- clamp numbers parsed from text entries

## Hues in gumps
- `AddLabel` hues are UO hue numbers (e.g. `0x3B2` light grey, `0x481` pale blue, `0x35` yellow, `0x21` red, `0x3F` green). See [[Hues, Sounds & Animations]].
- `AddHtml` uses web colours: `<BASEFONT COLOR=#FFD700>gold</BASEFONT>`.
- `CraftRequirementsGump` uses HTML on purpose: the label font's black outline looks bad on light parchment.

## Gumps vs. Menus
Your shard also uses the **old pre-AoS menus** (`ItemListMenu`): the grey list with item pictures, used for crafting, polymorph, summon creature and "all release". Those are a different, simpler system. See [[Old-Style Menus]].

## Gumps in this shard (good code to copy from)
| Gump | File | Good example of |
|---|---|---|
| Veteran rank | `Custom/VeteranSystem/VeteranGump.cs` | Progress bar with `AddImageTiled`, HTML colour helpers |
| Regen tuning | `Custom/RegenGump/RegenGump.cs` | `- value +` rows, re-opening after every click |
| Combat config | `Gumps/CombatConfigGump.cs` | Big settings editor with categories, text entry, reload |
| Travel stone | `Custom/Stones/Travel/TravelStoneGump.cs` | Parchment scroll via `AddBackground(…, 9390)`, ink HTML, two-column picker, ten per page |
| Save banner | `Custom/SaveBanner/SaveBannerGump.cs` | Non-closable notice that removes itself with a timer |
| Hue browser | `Custom/HueBrowser/RareHuesGump.cs` | Item art buttons in a grid |
| Craft requirements | `Custom/Menus/CraftRequirementsGump.cs` | Nine-slice parchment that grows with content |
| LOS manager | `Custom/LOSSystem/LOSGump.cs` | Large list and editor gump |

## Tips
- Sketch the layout on paper with pixel sizes first. Most gumps are 300–500 px wide.
- Keep button IDs as named `const int`s like the example. Magic numbers get confusing fast.
- Encode row numbers into button IDs for lists: `buttonID = 100 + index`, then `int index = info.ButtonID - 100;`.
- Use `Timer.DelayCall` to auto-close a gump ([[Timers]]).
