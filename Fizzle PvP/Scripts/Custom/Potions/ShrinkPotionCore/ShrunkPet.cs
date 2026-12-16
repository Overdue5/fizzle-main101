using System;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Shrink
{
	/// <summary>
	/// A pet packed away into a statue. The creature itself still exists -- it is
	/// held on the internal map in the same frozen state a stabled pet is in -- and
	/// this item is the only way back to it. Deleting the statue deletes the pet
	/// with it, so nothing is ever left stranded.
	///
	/// It is ordinary loot: it drops on death and whoever ends up holding it can
	/// let the pet out as their own.
	/// </summary>
	public class ShrunkPet : Item
	{
		private BaseCreature m_Pet;
		private Mobile m_ShrunkBy;
		private string m_PetName;

		[CommandProperty( AccessLevel.GameMaster )]
		public BaseCreature Pet { get { return m_Pet; } }

		/// <summary>Who packed it away. Kept for staff to trace, it grants no rights.</summary>
		[CommandProperty( AccessLevel.GameMaster )]
		public Mobile ShrunkBy { get { return m_ShrunkBy; } }

		[CommandProperty( AccessLevel.GameMaster )]
		public string PetName { get { return m_PetName; } }

		public ShrunkPet( BaseCreature pet, Mobile from ) : base( ShrinkTable.Lookup( pet ) )
		{
			m_Pet = pet;
			m_ShrunkBy = from;
			m_PetName = DescribeName( pet );

			Hue = pet.Hue;
			Weight = ShrinkConfig.Weight;
			LootType = ShrinkConfig.Blessed ? LootType.Blessed : LootType.Regular;

			Name = String.Format( "a shrunken {0}", m_PetName );
		}

		private static string DescribeName( BaseCreature pet )
		{
			if ( pet == null )
				return "creature";

			if ( !String.IsNullOrEmpty( pet.Name ) )
				return pet.Name;

			return pet.GetType().Name.ToLower();
		}

		public ShrunkPet( Serial serial ) : base( serial )
		{
		}

		public override void GetProperties( ObjectPropertyList list )
		{
			base.GetProperties( list );

			if ( m_Pet == null || m_Pet.Deleted )
			{
				list.Add( 1060658, "Status\tempty" );
				return;
			}

			list.Add( 1060658, "Pet\t{0}", m_PetName );
			list.Add( 1060659, "Control slots\t{0}", m_Pet.ControlSlots );
		}

		public override void OnSingleClick( Mobile from )
		{
			base.OnSingleClick( from );

			if ( m_Pet == null || m_Pet.Deleted )
				LabelTo( from, "(empty)" );
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( !IsChildOf( from.Backpack ) )
			{
				from.SendLocalizedMessage( 1042001 ); // That must be in your pack for you to use it.
				return;
			}

			if ( m_Pet == null || m_Pet.Deleted )
			{
				from.SendMessage( "There is nothing left inside this." );
				Delete();
				return;
			}

			if ( !from.CheckAlive() )
				return;

			if ( ( from.Followers + m_Pet.ControlSlots ) > from.FollowersMax )
			{
				from.SendLocalizedMessage( 1049611 ); // You have too many followers to control that creature.
				return;
			}

			if ( from.Map == null || from.Map == Map.Internal )
				return;

			Release( from );
		}

		public void Release( Mobile from )
		{
			Release( from, false );
		}

		/// <summary>quiet: no "appears beside you" message (the 1v1 event remounts players silently).</summary>
		public void Release( Mobile from, bool quiet )
		{
			BaseCreature pet = m_Pet;

			if ( pet == null || pet.Deleted )
				return;

			pet.IsStabled = false;
			pet.StabledBy = null;

			pet.SetControlMaster( from );
			pet.ControlTarget = from;
			pet.ControlOrder = OrderType.Follow;

			pet.MoveToWorld( from.Location, from.Map );

			if ( Core.SE )
				pet.Loyalty = BaseCreature.MaxLoyalty;

			ShrinkHelper.PlayEffect( from.Location, from.Map, ShrinkConfig.ReleaseSound );

			/* And then the animal speaks up. GetIdleSound is the creature's own
			 * voice -- a neigh, a moo, a roar -- derived from its BaseSoundID, and
			 * it returns -1 for the silent ones, which PlaySound would happily try
			 * to send.
			 */
			if ( ShrinkConfig.PetSoundOnRelease )
			{
				int voice = pet.GetIdleSound();

				if ( voice > 0 )
					pet.PlaySound( voice );
			}

			if ( !quiet )
				from.SendMessage( "{0} appears beside you.", m_PetName );

			// The statue is spent: the pet is out, and the link goes with it.
			m_Pet = null;
			Delete();
		}

		public override void OnAfterDelete()
		{
			base.OnAfterDelete();

			/* The pet only exists because this item is holding it. If the item goes
			 * -- decayed, cleaned up, deleted by staff -- the creature would sit on
			 * the internal map forever with nothing pointing at it.
			 */
			if ( m_Pet != null && !m_Pet.Deleted )
				m_Pet.Delete();

			m_Pet = null;
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version

			writer.Write( (Mobile) m_Pet );
			writer.Write( (Mobile) m_ShrunkBy );
			writer.Write( (string) m_PetName );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_Pet = reader.ReadMobile() as BaseCreature;
			m_ShrunkBy = reader.ReadMobile();
			m_PetName = reader.ReadString();

			if ( m_PetName == null )
				m_PetName = "creature";

			// A save taken while the pet was out of its statue, or a pet deleted by
			// hand, leaves an empty shell. Say so rather than pretending.
			if ( m_Pet != null && m_Pet.Deleted )
				m_Pet = null;

			// Fizzle: statues made before the fix get the [add menu graphic too.
			int addArt = ShrinkTable.LookupByType( m_Pet );

			if ( addArt > 0 && ItemID != addArt )
				ItemID = addArt;
		}
	}
}
