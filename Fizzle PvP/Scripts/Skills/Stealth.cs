using System;
using Server.Items;
using Server.Mobiles;

namespace Server.SkillHandlers
{
	public class Stealth
	{
		public static void Initialize()
		{
			SkillInfo.Table[(int)SkillName.Stealth].Callback = new SkillUseCallback( OnUse );
		}

		public static double HidingRequirement { get { return ( Core.ML ? 30.0 : ( Core.SE ? 50.0 : 80.0 ) ); } }

		public static int[,] ArmorTable { get { return m_ArmorTable; } }
		private static int[,] m_ArmorTable = new int[,]
			{
							//	Gorget	Gloves	Helmet	Arms	Legs	Chest	Shield
				/* Cloth	*/	{ 0,	0,		0,		0,		0,		0,		0 },
				/* Leather	*/	{ 0,	0,		0,		0,		0,		0,		0 },
				/* Studded	*/	{ 2,	2,		0,		4,		6,		10,		0 },
				/* Bone		*/ 	{ 0,	5,		10,		10,		15,		25,		0 },
				/* Spined	*/	{ 0,	0,		0,		0,		0,		0,		0 },
				/* Horned	*/	{ 0,	0,		0,		0,		0,		0,		0 },
				/* Barbed	*/	{ 0,	0,		0,		0,		0,		0,		0 },
				/* Ring		*/	{ 0,	5,		0,		10,		15,		25,		0 },
				/* Chain	*/	{ 0,	0,		10,		0,		15,		25,		0 },
				/* Plate	*/	{ 5,	5,		10,		10,		15,		25,		0 },
				/* Dragon	*/	{ 0,	5,		10,		10,		15,		25,		0 }
			};

		public static int GetArmorRating( Mobile m )
		{
			if( !Core.AOS )
				return (int)m.ArmorRating;

			int ar = 0;

			for( int i = 0; i < m.Items.Count; i++ )
			{
				BaseArmor armor = m.Items[i] as BaseArmor;

				if( armor == null )
					continue;

				int materialType = (int)armor.MaterialType;
				int bodyPosition = (int)armor.BodyPosition;

				if( materialType >= m_ArmorTable.GetLength( 0 ) || bodyPosition >= m_ArmorTable.GetLength( 1 ) )
					continue;

				if( armor.ArmorAttributes.MageArmor == 0 )
					ar += m_ArmorTable[materialType, bodyPosition];
			}

			return ar;
		}

		/// <summary>Fizzle: how long after clicking Stealth the attempt happens.</summary>
		public static readonly TimeSpan StealthDelay = TimeSpan.FromSeconds( 2.0 );

		/// <summary>Fizzle: a successful Stealth gives a random number of quiet steps in this range.</summary>
		public const int MinSteps = 8;
		public const int MaxSteps = 15;

		/// <summary>
		/// Fizzle: clicking Stealth starts a 2 second timer; the attempt happens
		/// when it runs out. The 10 second skill timer still starts from the click.
		/// </summary>
		public static TimeSpan OnUse( Mobile m )
		{
			// Fizzle: no Stealth in combat (same rule as Hiding).
			if ( Hiding.InCombat( m ) )
			{
				Hiding.SendInCombat( m );
				return TimeSpan.FromSeconds( 1.0 );
			}

			Timer.DelayCall( StealthDelay, delegate { Attempt( m ); } );

			return TimeSpan.FromSeconds( 10.0 );
		}

		private static TimeSpan Attempt( Mobile m )
		{
			if ( m == null || m.Deleted || !m.Alive || m.Map == null || m.Map == Map.Internal )
				return TimeSpan.Zero;

			if ( Hiding.InCombat( m ) )
			{
				Hiding.SendInCombat( m );
				return TimeSpan.FromSeconds( 1.0 );
			}

			/* Fizzle: you don't have to use Hiding first. A successful Stealth
			 * check hides you and lets you move quietly in one go. (Clicking
			 * Stealth while already hidden reveals you first -- see
			 * PlayerMobile.AllowSkillUse -- so every use is a fresh roll.)
			 */
			if ( m.Skills[SkillName.Hiding].Base < HidingRequirement )
			{
				m.SendLocalizedMessage( 502726 ); // You are not hidden well enough.  Become better at hiding.
				m.RevealingAction();
			}
			else if( !m.CanBeginAction( typeof( Stealth ) ) )
			{
				m.SendLocalizedMessage( 1063086 ); // You cannot use this skill right now.
				m.RevealingAction();
			}
			else
			{
				/* Fizzle: armour doesn't matter. Stock refused Stealth at 26+ AR and
				 * made the roll harder for every point of armour; neither applies.
				 */
				if( m.CheckSkill( SkillName.Stealth, -20.0, (Core.AOS ? 60.0 : 80.0) ) )
				{
					// Fizzle: 8 to 15 quiet steps, at random.
					int steps = Utility.RandomMinMax( MinSteps, MaxSteps );

					// Hide first: setting Hidden resets AllowedStealthSteps to 0.
					m.Hidden = true;
					m.Warmode = false;
					m.Combatant = null;

					m.AllowedStealthSteps = steps;

					PlayerMobile pm = m as PlayerMobile; // IsStealthing should be moved to Server.Mobiles

					if( pm != null )
						pm.IsStealthing = true;

					m.SendLocalizedMessage( 502730 ); // You begin to move quietly.

					return TimeSpan.FromSeconds( 10.0 );
				}
				else
				{
					m.SendLocalizedMessage( 502731 ); // You fail in your attempt to move unnoticed.
					m.RevealingAction();
				}
			}

			return TimeSpan.FromSeconds( 10.0 );
		}
	}
}