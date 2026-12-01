using System;
using Server;
using Server.Accounting;
using Server.Commands;
using Server.Mobiles;

namespace Server.Commands
{
	/// <summary>
	/// [gm  --  toggle your own staff access off and back on.
	///
	/// Typing [gm as staff drops you to AccessLevel.Player so you can move around
	/// the shard as an ordinary character. Typing it again restores exactly the
	/// access level you had before.
	///
	/// The level you came from is written to a tag on your ACCOUNT, not on the
	/// character, so it lives in accounts.xml and survives logout, a world save
	/// and a full server restart.
	/// </summary>
	public class GMCommand
	{
		/// <summary>Account tag holding the access level to restore.</summary>
		private const string LevelTag = "GMCommand.StoredAccessLevel";

		/// <summary>Unhide when dropping to player, so staff do not walk around invisible.</summary>
		private static bool RevealOnDrop = true;

		public static void Initialize()
		{
			/* Registered at Player level on purpose.
			 *
			 * The command has to remain usable AFTER it has demoted you, and by
			 * then you are AccessLevel.Player -- registering it any higher would
			 * lock you out of your own way back. Authorisation is therefore done
			 * inside the handler instead of by the command system, and an
			 * ordinary player gets the same rejection they would see for any
			 * command they cannot use.
			 */
			CommandSystem.Register( "GM", AccessLevel.Player, new CommandEventHandler( GM_OnCommand ) );
			CommandSystem.Register( "GMCommand", AccessLevel.Player, new CommandEventHandler( GM_OnCommand ) );
		}

		[Usage( "GM" )]
		[Description( "Toggles your own staff access off and back on. While off you are an ordinary player; using it again restores the level you came from." )]
		public static void GM_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;
			Account acct = from.Account as Account;

			if ( acct == null )
			{
				from.SendMessage( 0x22, "You have no account attached, so staff access cannot be toggled." );
				return;
			}

			AccessLevel stored;
			bool hasStored = TryGetStoredLevel( acct, out stored );

			if ( from.AccessLevel > AccessLevel.Player )
				DropToPlayer( from, acct );
			else if ( hasStored )
				RestoreStaff( from, acct, stored );
			// Fizzle: players get no message at all
		}

		private static void DropToPlayer( Mobile from, Account acct )
		{
			AccessLevel previous = from.AccessLevel;

			acct.SetTag( LevelTag, previous.ToString() );

			from.AccessLevel = AccessLevel.Player;

			if ( RevealOnDrop && from.Hidden )
				from.Hidden = false;

			Refresh( from );

			CommandLogging.WriteLine( from, "{0} dropped staff access ({1} -> Player) via [gm", CommandLogging.Format( from ), previous );

			from.SendMessage( 0x40, "You are now an ordinary player. Use [gm again to return to {0}.", previous );
		}

		private static void RestoreStaff( Mobile from, Account acct, AccessLevel stored )
		{
			if ( stored <= AccessLevel.Player )
			{
				acct.RemoveTag( LevelTag ); // Fizzle: silent for players
				return;
			}

			from.AccessLevel = stored;

			acct.RemoveTag( LevelTag );

			Refresh( from );

			CommandLogging.WriteLine( from, "{0} restored staff access (Player -> {1}) via [gm", CommandLogging.Format( from ), stored );

			from.SendMessage( 0x40, "Your access level has been restored to {0}.", stored );
		}

		private static bool TryGetStoredLevel( Account acct, out AccessLevel level )
		{
			level = AccessLevel.Player;

			string tag = acct.GetTag( LevelTag );

			if ( tag == null || tag.Length == 0 )
				return false;

			try
			{
				level = (AccessLevel)Enum.Parse( typeof( AccessLevel ), tag, true );
			}
			catch
			{
				// Tag was hand-edited into something meaningless -- discard it.
				acct.RemoveTag( LevelTag );
				return false;
			}

			return true;
		}

		/// <summary>
		/// Push the change to the client: the name highlight and any access-gated
		/// properties are cached, so without this you keep your old staff colour
		/// until something else happens to refresh you.
		/// </summary>
		private static void Refresh( Mobile from )
		{
			from.Delta( MobileDelta.Noto );
			from.InvalidateProperties();
			from.SendEverything();
		}
	}
}
