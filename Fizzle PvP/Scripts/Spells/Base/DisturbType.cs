using System;
using Server;

namespace Server.Spells
{
	public enum DisturbType
	{
		Unspecified,
		EquipRequest,
		UseRequest,
		Hurt,
		Kill,
		NewCast,

		/// <summary>Caster toggled war/peace mode while casting.</summary>
		Warmode
	}
}