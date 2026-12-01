using System;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Items
{
	/// <summary>
	/// Kits a character out for duelling in one click: capped stats and skills,
	/// a blackrock bardiche, a full suit of blackrock plate, a filled spellbook,
	/// a hundred of every reagent and a horse.
	///
	/// Meant for a test or tournament shard. Add one with:  [add pvpstone
	/// </summary>
	public class PvPStone : Item
	{
		public override string DefaultName
		{
			get { return "a PvP stone"; }
		}

		/// <summary>Value every stat and every skill is set to.</summary>
		public static int StatValue = 100;
		public static double SkillValue = 100.0;

		/// <summary>How many of each reagent the bag holds.</summary>
		public static int ReagentAmount = 100;

		[Constructable]
		public PvPStone() : base( 0xED4 )
		{
			Movable = false;
			Hue = 1175;			// blackrock, to match what it hands out
		}

		public PvPStone( Serial serial ) : base( serial )
		{
		}

		public override void OnDoubleClick( Mobile from )
		{
			if ( from == null || from.Backpack == null )
				return;

			if ( !from.InRange( GetWorldLocation(), 2 ) )
			{
				from.SendMessage( "You are too far away to use that." );
				return;
			}

			GiveStats( from );
			GiveSkills( from );
			GiveGear( from );
			GiveHorse( from );

			from.SendMessage( 0x35, "You have been outfitted for battle." );
			Effects.PlaySound( from.Location, from.Map, 0x1F7 );
		}

		#region Stats and skills

		private static void GiveStats( Mobile from )
		{
			// The cap has to move first, or the assignments below are clipped.
			int total = StatValue * 3;

			if ( from.StatCap < total )
				from.StatCap = total;

			from.RawStr = StatValue;
			from.RawDex = StatValue;
			from.RawInt = StatValue;

			from.Hits = from.HitsMax;
			from.Stam = from.StamMax;
			from.Mana = from.ManaMax;
		}

		private static void GiveSkills( Mobile from )
		{
			Skills skills = from.Skills;

			if ( skills == null )
				return;

			/* Individual skills are capped at 100 by default but the total is
			 * capped far below "everything at 100", so the pool has to be opened
			 * up before anything will stick.
			 */
			int required = (int)( SkillValue * 10 ) * skills.Length;

			if ( skills.Cap < required )
				skills.Cap = required;

			for ( int i = 0; i < skills.Length; ++i )
			{
				Skill skill = skills[i];

				if ( skill == null )
					continue;

				if ( skill.Cap < SkillValue )
					skill.Cap = SkillValue;

				skill.Base = SkillValue;
			}
		}

		#endregion

		#region Gear

		private static void GiveGear( Mobile from )
		{
			// Weapon
			Give( from, Blackrock( new Bardiche() ) );

			// Full suit of plate
			Give( from, Blackrock( new PlateChest() ) );
			Give( from, Blackrock( new PlateLegs() ) );
			Give( from, Blackrock( new PlateArms() ) );
			Give( from, Blackrock( new PlateGloves() ) );
			Give( from, Blackrock( new PlateGorget() ) );
			Give( from, Blackrock( new PlateHelm() ) );

			// Spellbook and reagents
			Give( from, new FullSpellbook() );
			Give( from, new BagOfReagents( ReagentAmount ) );
		}

		/// <summary>Stamps a piece as blackrock and takes the hue that comes with it.</summary>
		private static Item Blackrock( Item item )
		{
			BaseArmor armor = item as BaseArmor;

			if ( armor != null )
			{
				armor.Resource = CraftResource.Blackrock;
				return armor;
			}

			BaseWeapon weapon = item as BaseWeapon;

			if ( weapon != null )
				weapon.Resource = CraftResource.Blackrock;

			return item;
		}

		/// <summary>
		/// Worn if there is a free layer for it, otherwise dropped in the pack.
		/// Nothing already equipped is disturbed.
		/// </summary>
		private static void Give( Mobile from, Item item )
		{
			if ( item == null )
				return;

			if ( item.Layer != Layer.Invalid && from.FindItemOnLayer( item.Layer ) == null )
			{
				if ( from.EquipItem( item ) )
					return;
			}

			if ( !from.AddToBackpack( item ) )
				item.Delete();
		}

		#endregion

		#region Horse

		private static void GiveHorse( Mobile from )
		{
			if ( from.Map == null || from.Map == Map.Internal )
				return;

			BaseCreature horse = new Horse();

			horse.Tamable = true;
			horse.MinTameSkill = 0.0;
			horse.Owners.Add( from );

			if ( !horse.SetControlMaster( from ) )
			{
				horse.Delete();
				return;
			}

			horse.ControlOrder = OrderType.Follow;
			horse.ControlTarget = from;

			horse.MoveToWorld( from.Location, from.Map );
		}

		#endregion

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
