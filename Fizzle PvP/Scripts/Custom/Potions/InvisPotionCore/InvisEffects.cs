using System;
using Server;
using Server.Network;
using Server.Mobiles;

namespace Server.Items
{
	/// <summary>
	/// Fizzle: the sparkles and sound for going invisible, shared by the
	/// Invisibility spell and both invisibility potions.
	///
	/// Once a mobile is hidden, other clients no longer know about it, so an
	/// effect attached to it (FixedParticles) and Mobile.PlaySound never reach
	/// them -- only the hidden player and staff saw anything. Here, anyone who
	/// can still see the mobile gets the sparkles on its body, and everyone
	/// else gets the same sparkles on the spot where it stands. The sound is
	/// played at that spot for everyone in range.
	///
	/// Call it after setting Hidden, so it also works on someone who is
	/// already hidden.
	/// </summary>
	public static class InvisEffects
	{
		public const int ItemID = 0x376A;
		public const int Speed = 10;
		public const int Duration = 15;
		public const int Effect = 5045;
		public const int Sound = 0x3C4;

		/// <summary>Height above the feet for the on-the-spot sparkles, roughly waist level.</summary>
		public const int SpotZOffset = 8;

		/// <summary>
		/// Marks a player as hidden by Invisibility (spell or potion) rather than
		/// by the Hiding skill. An invisible player can talk without being
		/// revealed. The mark clears itself the moment they are revealed
		/// (PlayerMobile.Hidden). Call after setting Hidden.
		/// </summary>
		public static void MarkInvisible( Mobile m )
		{
			PlayerMobile pm = m as PlayerMobile;

			if ( pm != null && pm.Hidden )
				pm.Invisible = true;
		}

		/// <summary>True if m is a player currently hidden by Invisibility.</summary>
		public static bool IsInvisible( Mobile m )
		{
			PlayerMobile pm = m as PlayerMobile;

			return ( pm != null && pm.Invisible && pm.Hidden && pm.AccessLevel == AccessLevel.Player );
		}

		/// <summary>
		/// Sends a line of speech (or spell words) from a hidden mobile to the
		/// players in range who can't see it. Players who can see it already got
		/// it the normal way. Their client no longer tracks the hidden mobile, so
		/// the line shows in their chat/journal under the speaker's name.
		/// </summary>
		public static void SendToUnseen( Mobile m, MessageType type, int hue, bool ascii, string text, int range )
		{
			if ( m == null || m.Deleted || text == null || text.Length == 0 )
				return;

			Map map = m.Map;

			if ( map == null || map == Map.Internal )
				return;

			Packet p = null;

			IPooledEnumerable eable = map.GetClientsInRange( m.Location, range );

			foreach ( NetState state in eable )
			{
				Mobile viewer = state.Mobile;

				if ( viewer == null || viewer == m || viewer.CanSee( m ) )
					continue;

				if ( viewer.Player && !viewer.InLOS( m ) )
					continue;

				if ( p == null )
				{
					if ( ascii )
						p = Packet.Acquire( new AsciiMessage( m.Serial, m.Body, type, hue, 3, m.Name, text ) );
					else
						p = Packet.Acquire( new UnicodeMessage( m.Serial, m.Body, type, hue, 3, m.Language, m.Name, text ) );
				}

				state.Send( p );
			}

			Packet.Release( p );

			eable.Free();
		}

		public static void Play( Mobile m )
		{
			if ( m == null || m.Deleted )
				return;

			Map map = m.Map;

			if ( map == null || map == Map.Internal )
				return;

			m.ProcessDelta();

			Effects.PlaySound( m.Location, map, Sound );

			EffectItem spot = EffectItem.Create( new Point3D( m.X, m.Y, m.Z + SpotZOffset ), map, EffectItem.DefaultDuration );

			Packet onBody = null, onBodyPlain = null, onSpot = null, onSpotPlain = null;

			IPooledEnumerable eable = map.GetClientsInRange( m.Location );

			foreach ( NetState state in eable )
			{
				Mobile viewer = state.Mobile;

				if ( viewer == null )
					continue;

				viewer.ProcessDelta();

				bool particles = Effects.SendParticlesTo( state );

				if ( viewer.CanSee( m ) )
				{
					if ( particles )
					{
						if ( onBody == null )
							onBody = Packet.Acquire( new TargetParticleEffect( m, ItemID, Speed, Duration, 0, 0, Effect, (int) EffectLayer.Waist, 0 ) );

						state.Send( onBody );
					}
					else
					{
						if ( onBodyPlain == null )
							onBodyPlain = Packet.Acquire( new TargetEffect( m, ItemID, Speed, Duration, 0, 0 ) );

						state.Send( onBodyPlain );
					}
				}
				else
				{
					if ( particles )
					{
						if ( onSpot == null )
							onSpot = Packet.Acquire( new LocationParticleEffect( spot, ItemID, Speed, Duration, 0, 0, Effect, 0 ) );

						state.Send( onSpot );
					}
					else
					{
						if ( onSpotPlain == null )
							onSpotPlain = Packet.Acquire( new LocationEffect( spot, ItemID, Speed, Duration, 0, 0 ) );

						state.Send( onSpotPlain );
					}
				}
			}

			Packet.Release( onBody );
			Packet.Release( onBodyPlain );
			Packet.Release( onSpot );
			Packet.Release( onSpotPlain );

			eable.Free();
		}
	}
}
