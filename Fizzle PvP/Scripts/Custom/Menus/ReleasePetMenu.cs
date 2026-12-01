using System;
using System.Collections.Generic;
using Server;
using Server.Menus.ItemLists;
using Server.Misc;
using Server.Mobiles;
using Server.Network;

namespace Server.Menus.ItemLists
{
	/// <summary>
	/// Old-style pre-AoS menu listing every pet and summon within earshot, so
	/// "all release" lets you pick which one to let go instead of releasing the
	/// whole lot at once.
	/// </summary>
	public class ReleasePetMenu : ItemListMenu
	{
		/// <summary>Not used any more: "all release" lists every pet you own, at any range.</summary>
		public static int Range = 12;

		private Mobile m_From;
		private List<BaseCreature> m_Pets;

		public ReleasePetMenu( Mobile from, List<BaseCreature> pets )
			: base( "Pick a creature to release", BuildEntries( pets ) )
		{
			m_From = from;
			m_Pets = pets;
		}

		private static ItemListEntry[] BuildEntries( List<BaseCreature> pets )
		{
			ItemListEntry[] entries = new ItemListEntry[pets.Count];

			for ( int i = 0; i < pets.Count; ++i )
			{
				BaseCreature bc = pets[i];

				string name = bc.Name;

				if ( name == null || name.Length == 0 )
					name = bc.GetType().Name;

				if ( bc.Summoned )
					name = String.Format( "{0} (summoned)", name );

				/* ShrinkTable maps a body to the shrunk-statue item id, which is
				 * exactly the little creature icon this menu wants.
				 */
				entries[i] = new ItemListEntry( name, Server.Custom.Shrink.ShrinkTable.Lookup( bc ), bc.Hue ); // Fizzle: same art as shrunk statues
			}

			return entries;
		}

		/// <summary>
		/// Every controlled creature that can hear the command, ordered by serial
		/// so the list is stable and so callers can agree on which one "goes first".
		/// </summary>
		public static List<BaseCreature> GetReleasable( Mobile from )
		{
			List<BaseCreature> list = new List<BaseCreature>();

			/* Fizzle: every pet and summon you own, wherever it is -- no range.
			 * Only creatures out in the world are listed; stabled, shrunk and the
			 * one you're riding sit on the internal map and are left out.
			 */
			PlayerMobile pm = from as PlayerMobile;

			if ( pm == null )
				return list;

			foreach ( Mobile m in pm.AllFollowers )
			{
				BaseCreature bc = m as BaseCreature;

				if ( bc == null || bc.Deleted || bc.Map == null || bc.Map == Map.Internal )
					continue;

				if ( !bc.Controlled || bc.ControlMaster != from )
					continue;

				if ( !list.Contains( bc ) )
					list.Add( bc );
			}

			list.Sort( delegate( BaseCreature a, BaseCreature b ) { return a.Serial.Value.CompareTo( b.Serial.Value ); } );

			return list;
		}

		private static Dictionary<Mobile, DateTime> m_LastOpened = new Dictionary<Mobile, DateTime>();

		/// <summary>
		/// Fizzle: "all release" is caught from the player's own speech, so the menu
		/// opens no matter how far away the pets are or whether any of them heard it.
		/// </summary>
		public static void Initialize()
		{
			EventSink.Speech += new SpeechEventHandler( OnSpeech );
		}

		private static void OnSpeech( SpeechEventArgs e )
		{
			Mobile from = e.Mobile;

			if ( from == null || !from.Player || !from.Alive || e.Speech == null )
				return;

			if ( Insensitive.StartsWith( e.Speech.Trim(), "all release" ) )
				TryOpen( from );
		}

		/// <summary>
		/// Fizzle: called by every pet that hears "all release". The first one opens
		/// the menu; the rest (same speech, within a second) do nothing. Stock-style
		/// code waited for the lowest-serial pet to hear it, and if that pet was out
		/// of its own hearing range, not commandable, etc. the menu never opened.
		/// </summary>
		public static void TryOpen( Mobile from )
		{
			if ( from == null || from.NetState == null )
				return;

			DateTime last;

			if ( m_LastOpened.TryGetValue( from, out last ) && DateTime.Now - last < TimeSpan.FromSeconds( 1.0 ) )
				return;

			List<BaseCreature> releasable = GetReleasable( from );

			if ( releasable.Count == 0 )
				return;

			m_LastOpened[from] = DateTime.Now;

			from.SendMenu( new ReleasePetMenu( from, releasable ) );
		}

		public override void OnResponse( NetState state, int index )
		{
			if ( m_From == null || m_Pets == null || index < 0 || index >= m_Pets.Count )
				return;

			BaseCreature bc = m_Pets[index];

			if ( bc == null || bc.Deleted )
				return;

			if ( bc.ControlMaster != m_From )
			{
				m_From.SendMessage( "That is no longer yours to release." );
				return;
			}

			/* Fizzle: release straight away, at any distance, with no control roll.
			 * Setting ControlOrder = Release only queued it for the pet's AI, which
			 * is asleep when no player is near the pet, so far-away pets were never
			 * released and the menu just closed. DoOrderRelease is the same code the
			 * AI would run: summons vanish, tamed creatures go back to the wild.
			 */
			string name = String.IsNullOrEmpty( bc.Name ) ? bc.GetType().Name : bc.Name;

			bc.ControlTarget = null;

			if ( bc.AIObject != null )
				bc.AIObject.DoOrderRelease();
			else
				bc.ControlOrder = OrderType.Release;

			m_From.SendMessage( "You release {0}.", name );
		}

		public override void OnCancel( NetState state )
		{
		}
	}
}
