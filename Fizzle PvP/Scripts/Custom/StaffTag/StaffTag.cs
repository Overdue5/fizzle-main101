using System;
using Server;
using Server.Network;

namespace Server.Misc
{
	/// <summary>
	/// Fizzle: staff get their level, e.g. [Owner], shown directly above their
	/// name when single-clicked. Staff show this instead of the playtime rank.
	/// </summary>
	public static class StaffTag
	{
		/// <summary>Tag hue (1153 = pure white, same as staff names).</summary>
		public static int Hue = 1153;

		/// <summary>The tag text for an access level, or null for players.</summary>
		public static string GetTag( AccessLevel level )
		{
			switch ( level )
			{
				case AccessLevel.Counselor:     return "Counselor";
				case AccessLevel.GameMaster:    return "Game Master";
				case AccessLevel.Seer:          return "Seer";
				case AccessLevel.Administrator: return "Admin";
				case AccessLevel.Developer:     return "Developer";
				case AccessLevel.Owner:         return "Owner";
				default:                        return null;
			}
		}

		/// <summary>Sends "[Level]" over m's head to from. Returns false for players.</summary>
		public static bool SendOverheadTag( Mobile m, Mobile from )
		{
			if ( m == null || from == null )
				return false;

			string tag = GetTag( m.AccessLevel );

			if ( tag == null )
				return false;

			if ( from.NetState != null )
				m.PrivateOverheadMessage( MessageType.Label, Hue, true, String.Format( "[{0}]", tag ), from.NetState );

			return true;
		}
	}
}
