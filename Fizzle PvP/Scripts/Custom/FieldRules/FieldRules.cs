using System;
using System.Collections.Generic;
using Server;

namespace Server.Spells
{
	/// <summary>
	/// Fizzle: marks one tile of a field spell (Fire, Poison, Paralyze, Energy Field, Wall of Stone).
	/// </summary>
	public interface IFieldTile
	{
	}

	/// <summary>
	/// Fizzle field rules.
	///  - Durations: Wall of Stone 45 s, Fire / Poison / Paralyze / Energy Field 30 s.
	///  - Length: every field is FieldLength (4) tiles long in total and all tiles
	///    appear at once. No per-tile line-of-sight check; a field only stops
	///    early where solid terrain or a building wall blocks the tile.
	///  - Whoever's field is on top wins: a new field tile is placed over any existing
	///    field tile and removes it, so only the top one acts.
	///  - The caster, their guild / allies and party are never affected by their own
	///    Fire, Poison or Paralyze Field (SpellHelper.ValidIndirectTarget + caster check).
	/// </summary>
	public static class FieldRules
	{
		/// <summary>
		/// Fizzle: the five field spells (Wall of Stone, Fire, Poison, Paralyze
		/// and Energy Field) can be cast in guarded towns. False restores the
		/// stock "You cannot cast this in town!".
		/// </summary>
		public static bool AllowInTown = true;

		/// <summary>
		/// The five field spells. Their SpellInfo still says "not in town", which
		/// GuardedRegion.OnBeginSpellCast checks before the target cursor, so the
		/// region asks this too.
		/// </summary>
		public static bool IsTownFieldSpell( ISpell spell )
		{
			return AllowInTown && ( spell is Server.Spells.Third.WallOfStoneSpell
				|| spell is Server.Spells.Fourth.FireFieldSpell
				|| spell is Server.Spells.Fifth.PoisonFieldSpell
				|| spell is Server.Spells.Sixth.ParalyzeFieldSpell
				|| spell is Server.Spells.Seventh.EnergyFieldSpell );
		}

		[Server.Misc.CombatSetting( "Sphere", "Town field crime", "In a guarded town, a field or wall cast on a blue, or a blue stepping on your field, makes you criminal." )]
		public static bool TownFieldCrime = true;

		/// <summary>
		/// Fizzle: the caster turns criminal when their field touches an innocent
		/// (blue to them) standing in a guarded town. Allies, guild enemies, greys,
		/// reds, party members and the caster themselves never count.
		/// </summary>
		public static void CheckVictim( Mobile caster, Mobile victim )
		{
			if ( !TownFieldCrime || caster == null || victim == null || caster == victim )
				return;

			if ( caster.Deleted || victim.Deleted || !victim.Alive || caster.AccessLevel > AccessLevel.Player || victim.AccessLevel > AccessLevel.Player )
				return;

			if ( caster.Criminal )
				return; // already grey: nothing to add

			Server.Regions.GuardedRegion town = (Server.Regions.GuardedRegion) victim.Region.GetRegion( typeof( Server.Regions.GuardedRegion ) );

			if ( town == null || town.IsDisabled() )
				return;

			Server.Engines.PartySystem.Party party = Server.Engines.PartySystem.Party.Get( caster );

			if ( party != null && party.Contains( victim ) )
				return;

			if ( Notoriety.Compute( caster, victim ) != Notoriety.Innocent )
				return;

			caster.CriminalAction( true );
		}

		[Server.Misc.CombatSetting( "Sphere", "Field in town is criminal", "Casting Wall of Stone or a Fire, Poison, Paralyze or Energy Field that lands in a guarded town makes you criminal, even from outside." )]
		public static bool FieldInTownIsCriminal = true;

		/// <summary>Called for every field tile as it is laid.</summary>
		public static void CheckPlacedOn( Point3D loc, Map map, Mobile caster, int height )
		{
			if ( map == null || map == Map.Internal || caster == null )
				return;

			// Fizzle: any tile of the field inside a guarded town -> the caster is criminal, wherever they stand.
			if ( FieldInTownIsCriminal && !caster.Criminal && caster.AccessLevel == AccessLevel.Player )
			{
				Server.Regions.GuardedRegion town = (Server.Regions.GuardedRegion) Region.Find( loc, map ).GetRegion( typeof( Server.Regions.GuardedRegion ) );

				if ( town != null && !town.IsDisabled() )
					caster.CriminalAction( true );
			}

			if ( !TownFieldCrime )
				return;

			List<Mobile> found = new List<Mobile>();
			IPooledEnumerable eable = map.GetMobilesInRange( loc, 0 );

			foreach ( Mobile m in eable )
			{
				if ( m.X == loc.X && m.Y == loc.Y && m.Z + 16 > loc.Z && loc.Z + height > m.Z )
					found.Add( m );
			}

			eable.Free();

			for ( int i = 0; i < found.Count; ++i )
				CheckVictim( caster, found[i] );
		}

		/// <summary>Town check for the field spells: passes when AllowInTown is on.</summary>
		public static bool CheckTown( IPoint3D p, Mobile caster )
		{
			return AllowInTown || SpellHelper.CheckTown( p, caster );
		}

		public static TimeSpan WallOfStoneDuration = TimeSpan.FromSeconds( 45.0 );
		public static TimeSpan FieldDuration = TimeSpan.FromSeconds( 30.0 );

		/// <summary>Total tiles in every field, including the one you target (all five field spells).</summary>
		public static int FieldLength = 4;

		/// <summary>How far up or down (Z) a tile may shift to follow the ground.</summary>
		public static int ZSearch = 10;

		/// <summary>
		/// While true, existing field tiles do not block placement (their BlocksFit
		/// returns false), so a new field can be laid on top of an old one.
		/// </summary>
		public static bool IgnoreFieldFit;

		/// <summary>
		/// The tiles a field occupies: FieldLength tiles in a line through the target.
		/// Each direction follows the ground and stops at the first tile that solid
		/// terrain blocks. With mobsBlock (Wall of Stone), tiles with someone standing
		/// on them are skipped but the wall carries on past them.
		/// </summary>
		public static List<Point3D> GetLine( Point3D center, bool eastToWest, Map map, int height, bool mobsBlock )
		{
			List<Point3D> tiles = new List<Point3D>();

			if ( map == null || map == Map.Internal )
				return tiles;

			Point3D c;
			int centerZ = center.Z;

			if ( Fit( center.X, center.Y, center.Z, map, height, out c ) )
			{
				centerZ = c.Z;

				if ( !mobsBlock || !HasMobile( c, map, height ) )
					tiles.Add( c );
			}

			// 4 tiles: the target tile, 1 on the west/north side, 2 on the east/south side.
			int before = ( FieldLength - 1 ) / 2;
			int after = FieldLength - 1 - before;

			for ( int dir = -1; dir <= 1; dir += 2 )
			{
				int z = centerZ;
				int reach = ( dir < 0 ) ? before : after;

				for ( int i = 1; i <= reach; ++i )
				{
					int x = eastToWest ? center.X + i * dir : center.X;
					int y = eastToWest ? center.Y : center.Y + i * dir;

					Point3D loc;

					if ( !Fit( x, y, z, map, height, out loc ) )
						break; // wall or cliff: the field stops here

					z = loc.Z;

					if ( mobsBlock && HasMobile( loc, map, height ) )
						continue; // someone standing here: skip the tile, keep going

					tiles.Add( loc );
				}
			}

			return tiles;
		}

		/// <summary>Nearest Z (searching up and down) where a field tile fits, ignoring other field tiles and mobiles.</summary>
		private static bool Fit( int x, int y, int z, Map map, int height, out Point3D result )
		{
			IgnoreFieldFit = true;

			try
			{
				for ( int offset = 0; offset <= ZSearch; ++offset )
				{
					if ( map.CanFit( x, y, z - offset, height, true, false, true ) )
					{
						result = new Point3D( x, y, z - offset );
						return true;
					}

					if ( offset > 0 && map.CanFit( x, y, z + offset, height, true, false, true ) )
					{
						result = new Point3D( x, y, z + offset );
						return true;
					}
				}
			}
			finally
			{
				IgnoreFieldFit = false;
			}

			result = Point3D.Zero;
			return false;
		}

		private static bool HasMobile( Point3D loc, Map map, int height )
		{
			IgnoreFieldFit = true;

			try { return !map.CanFit( loc.X, loc.Y, loc.Z, height, true, true, true ); }
			finally { IgnoreFieldFit = false; }
		}

		/// <summary>Remove older field tiles under this one: the top field wins.</summary>
		public static void ReplaceUnder( Item field )
		{
			if ( field == null || field.Deleted )
				return;

			Map map = field.Map;

			if ( map == null || map == Map.Internal )
				return;

			List<Item> old = new List<Item>();

			IPooledEnumerable eable = map.GetItemsInRange( field.Location, 0 );

			foreach ( Item item in eable )
			{
				if ( item != field && !item.Deleted && item is IFieldTile
					&& item.X == field.X && item.Y == field.Y && Math.Abs( item.Z - field.Z ) <= ZSearch )
					old.Add( item );
			}

			eable.Free();

			foreach ( Item item in old )
				item.Delete();
		}
	}
}
