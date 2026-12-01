using System;
using Server;
using Server.Commands;
using Server.Mobiles;
using Server.Targeting;

namespace Server.Custom.Shrink
{
	/// <summary>
	/// [shrink -- staff shortcut. Target any creature and it goes into your pack as
	/// a statue, with none of the restrictions the potions carry: no ownership
	/// check, no lore, no karma, no colour or monster limits.
	/// </summary>
	public class ShrinkCommand
	{
		public static void Initialize()
		{
			CommandSystem.Register( "Shrink", AccessLevel.GameMaster, new CommandEventHandler( Shrink_OnCommand ) );
		}

		[Usage( "Shrink" )]
		[Description( "Targets a creature and packs it into your backpack as a statue." )]
		public static void Shrink_OnCommand( CommandEventArgs e )
		{
			e.Mobile.SendMessage( "Target the creature to shrink." );
			e.Mobile.Target = new ShrinkCommandTarget();
		}

		private class ShrinkCommandTarget : Target
		{
			public ShrinkCommandTarget() : base( 15, false, TargetFlags.None )
			{
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				BaseCreature bc = targeted as BaseCreature;

				if ( bc == null )
				{
					from.SendMessage( "You can only shrink a creature." );
					return;
				}

				if ( bc.Deleted )
					return;

				if ( bc.IsStabled )
				{
					from.SendMessage( "That creature is stabled." );
					return;
				}

				if ( bc.Map == null || bc.Map == Map.Internal )
				{
					from.SendMessage( "That creature is not here." );
					return;
				}

				// A ridden mount has to come out from under its rider first.
				BaseMount mount = bc as BaseMount;

				if ( mount != null && mount.Rider != null )
					mount.Rider = null;

				ShrunkPet statue = ShrinkHelper.Shrink( from, bc );

				if ( statue == null )
					return;

				ShrinkHelper.GiveTo( from, statue );

				from.SendMessage( "{0} is now in your pack.", statue.PetName );
			}
		}
	}
}
