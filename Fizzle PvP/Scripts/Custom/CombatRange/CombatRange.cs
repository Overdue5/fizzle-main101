using System;
using Server;
using Server.Commands;

namespace Server.Custom.Combat
{
	/// <summary>
	/// How far away a spell can be aimed.
	///
	/// Stock RunUO gives every spell cursor a range of 12 tiles (10 under ML), and
	/// Target.Invoke refuses anything past it with "That is too far away." -- which
	/// is what stops a cast at 17 tiles even though the target is plainly on screen.
	///
	/// Attacking was never the problem: Mobile.CheckAttack allows anything within
	/// update range, which is 18 tiles.
	/// </summary>
	public static class CombatRange
	{
		/// <summary>
		/// Tiles a spell may be cast over. Every spell cursor in Scripts/Spells reads
		/// this, so changing it here changes all of them.
		///
		/// 18 is the ceiling worth using: past that the client has not been told the
		/// target exists, so it could not aim at it anyway.
		/// </summary>
		public static int SpellRange = 17;

		/// <summary>The point past which a mobile is not sent to the client at all.</summary>
		public const int UpdateRange = 18;

		public static void Initialize()
		{
			CommandSystem.Register( "SpellRange", AccessLevel.Administrator, new CommandEventHandler( SpellRange_OnCommand ) );
		}

		[Usage( "SpellRange [tiles]" )]
		[Description( "Shows or sets how many tiles away a spell can be cast." )]
		public static void SpellRange_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( e.Length == 1 )
			{
				int range = e.GetInt32( 0 );

				if ( range < 1 || range > UpdateRange )
				{
					from.SendMessage( "Pick something between 1 and {0}. Past {0} the client has never been told the target is there.", UpdateRange );
					return;
				}

				SpellRange = range;

				/* Cursors already on screen keep the range they were made with; the
				 * next cast picks this up.
				 */
				from.SendMessage( "Spells can now be cast up to {0} tiles away.", SpellRange );
				return;
			}

			from.SendMessage( "Spells can be cast up to {0} tiles away.", SpellRange );
		}
	}
}
