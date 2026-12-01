using System;
using Server;

namespace Server.Items
{
	/// <summary>
	/// A regular magery spellbook that comes pre-filled with all 64 spells.
	///
	/// Add one in game with:  [add fullspellbook
	/// </summary>
	public class FullSpellbook : Spellbook
	{
		[Constructable]
		public FullSpellbook() : base( ulong.MaxValue )
		{
			/* Content is a 64-bit mask, one bit per spell, so ulong.MaxValue is
			 * every circle filled. Same approach CharacterCreation uses for the
			 * Test Center starting book.
			 */
			Name = "a full spellbook";
		}

		public FullSpellbook( Serial serial ) : base( serial )
		{
		}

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
