using Server.Network;

namespace Server
{
	public class CurrentExpansion
	{
		private static readonly Expansion Expansion = Expansion.None;

		/* The 0xB9 SupportedFeatures and 0xA9 character-list flags tell the CLIENT
		 * which parts of its own UI to switch on. They are separate from
		 * Core.Expansion, which drives gameplay rules.
		 *
		 * This was briefly set to true while chasing a paperdoll bug. That turned
		 * out to be a malformed 0x78 packet (see MobileIncoming.Create), not a
		 * flags problem, so we are back to advertising honest pre-T2A capabilities.
		 *
		 * Keeping it false is what a pre-AOS shard wants: sending FeatureFlags.AOS
		 * puts a modern client into tooltip mode, where a single click no longer
		 * asks the server for an item's name and instead waits for an object
		 * property list that a pre-AOS server never sends -- so clicking an item
		 * silently does nothing. With the flag off the client falls back to the
		 * old behaviour and single click shows the name overhead, which is what
		 * LookReq / OnSingleClick already implement server-side.
		 *
		 * Facet availability is NOT affected by these flags -- that comes from
		 * ExpansionInfo.CurrentExpansion.ClientFlags, which is Felucca only.
		 */
		private const bool AdvertiseModernClientFeatures = false;

		public static void Configure()
		{
			Core.Expansion = Expansion;

			if ( AdvertiseModernClientFeatures )
			{
				SupportedFeatures.Value = FeatureFlags.ExpansionHS;
				CharacterList.AdditionalFlags = CharacterListFlags.ExpansionHS;
			}

			// Imagine Nation style: AOS-era behaviour is force-disabled rather than
			// derived from Core.AOS, so nothing post-classic can leak back in.
			//bool Enabled = Core.AOS;
			bool Enabled = false;

			Mobile.InsuranceEnabled = Enabled;
			ObjectPropertyList.Enabled = Enabled;
			Mobile.VisibleDamageType = Enabled ? VisibleDamageType.Related : VisibleDamageType.None;
			Mobile.GuildClickMessage = !Enabled;
			Mobile.AsciiClickMessage = !Enabled;

			// Fizzle: clicking yourself while hidden still shows your name, not just
			// the veteran tag. Stock RunUO hides the name in that case.
			Mobile.DisableHiddenSelfClick = false;

			if ( Enabled )
			{
				AOS.DisableStatInfluences();

				if ( ObjectPropertyList.Enabled )
					PacketHandlers.SingleClickProps = true; // single click for everything is overriden to check object property list
			}
		}
	}
}
