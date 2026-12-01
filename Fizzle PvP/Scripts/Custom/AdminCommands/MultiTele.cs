using System;
using Server;
using Server.Commands;
using Server.Items;
using Server.Network;
using Server.Spells;
using Server.Targeting;

namespace Server.Custom.AdminCommands
{
	/// <summary>
	/// [MTele -- multi teleport.
	///
	/// Works like [tele, but the target cursor comes straight back after every
	/// jump, so you can keep clicking around the map. Target yourself to put the
	/// cursor away and stop. Pressing Escape does not stop it; the cursor just
	/// comes back.
	/// </summary>
	public static class MultiTele
	{
		public static void Initialize()
		{
			CommandSystem.Register( "MTele", AccessLevel.Counselor, new CommandEventHandler( MTele_OnCommand ) );
			CommandSystem.Register( "MultiTele", AccessLevel.Counselor, new CommandEventHandler( MTele_OnCommand ) );
		}

		[Usage( "MTele" )]
		[Aliases( "MultiTele" )]
		[Description( "Teleports you to each location you target, over and over. Target yourself to stop." )]
		private static void MTele_OnCommand( CommandEventArgs e )
		{
			Mobile from = e.Mobile;

			from.SendMessage( 0x35, "Multi teleport on. Target yourself to stop." );
			from.Target = new MultiTeleTarget();
		}

		private class MultiTeleTarget : Target
		{
			public MultiTeleTarget() : base( -1, true, TargetFlags.None )
			{
				CheckLOS = false;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				if ( targeted == from )
				{
					from.SendMessage( 0x35, "Multi teleport off." );
					return;
				}

				Teleport( from, targeted );

				Reopen( from );
			}

			protected override void OnTargetCancel( Mobile from, TargetCancelType cancelType )
			{
				// Escape just brings the cursor back -- only targeting yourself stops it.
				// If another command took over the cursor, or you logged out, let it go.
				if ( cancelType == TargetCancelType.Canceled )
					Reopen( from );
			}

			private static void Reopen( Mobile from )
			{
				if ( from == null || from.Deleted || from.NetState == null )
					return;

				// Next tick, so this target has fully finished before the new one is sent.
				Timer.DelayCall( TimeSpan.Zero, delegate
				{
					if ( !from.Deleted && from.NetState != null && from.Target == null )
						from.Target = new MultiTeleTarget();
				} );
			}

			private static void Teleport( Mobile from, object targeted )
			{
				IPoint3D p;

				Item item = targeted as Item;

				if ( item != null && item.Parent != null )
					p = item.GetWorldLocation(); // something inside a pack: go to where the pack is
				else
					p = targeted as IPoint3D;

				if ( p == null || from.Map == null || from.Map == Map.Internal )
					return;

				SpellHelper.GetSurfaceTop( ref p );

				Point3D fromLoc = from.Location;
				Point3D toLoc = new Point3D( p );

				from.Location = toLoc;
				from.ProcessDelta();

				if ( !from.Hidden )
				{
					Effects.SendLocationParticles( EffectItem.Create( fromLoc, from.Map, EffectItem.DefaultDuration ), 0x3728, 10, 10, 2023 );
					Effects.SendLocationParticles( EffectItem.Create( toLoc, from.Map, EffectItem.DefaultDuration ), 0x3728, 10, 10, 5023 );

					from.PlaySound( 0x1FE );
				}
			}
		}
	}
}
