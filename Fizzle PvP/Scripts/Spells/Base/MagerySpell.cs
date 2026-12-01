using System;
using Server;
using Server.Items;

namespace Server.Spells
{
	public abstract class MagerySpell : Spell
	{
		public MagerySpell( Mobile caster, Item scroll, SpellInfo info )
			: base( caster, scroll, info )
		{
		}

		public abstract SpellCircle Circle { get; }

		/* Sphere-style casting lets you keep walking the whole time -- both while
		 * the target cursor is up and during the cast delay itself. Stock RunUO
		 * roots the caster for the delay via Spell.OnCasterMoving.
		 *
		 * This also lets a weapon keep swinging mid-cast: BaseWeapon and BaseRanged
		 * gate their swing on (!sp.IsCasting || !sp.BlocksMovement).
		 */
		public override bool BlocksMovement
		{
			get { return !Spell.SphereStyleCasting; }
		}

		public override bool ConsumeReagents()
		{
			if( base.ConsumeReagents() )
				return true;

			if( ArcaneGem.ConsumeCharges( Caster, (Core.SE ? 1 : 1 + (int)Circle) ) )
				return true;

			return false;
		}

		private const double ChanceOffset = 20.0, ChanceLength = 100.0 / 7.0;

		/// <summary>This spell's row in Data/SpellConfig.xml, or null if it has none.</summary>
		public Server.Misc.SpellSetting Settings
		{
			get { return Server.Misc.SpellConfig.Get( this ); }
		}

		/// <summary>
		/// The damage this spell's configured record works out to, or -1 when no
		/// record carries damage -- in which case the spell keeps the formula
		/// written into its own script. Only call this where the damage is wanted:
		/// reading the target's resist runs a passive gain check on them.
		/// </summary>
		public double GetConfiguredDamage( Mobile target )
		{
			// Imagine Nation formulas come first when they're switched on.
			if ( Server.Misc.InxSpellTable.Enabled )
			{
				if ( Server.Misc.InxSpellTable.HandledInScript( this ) )
					return -1.0;

				double inx = Server.Misc.InxSpellTable.GetDamage( this, target );

				if ( inx >= 0.0 )
					return inx;
			}

			Server.Misc.SpellSetting setting = Settings;

			if ( !Server.Misc.SpellConfig.Enabled || setting == null || !setting.HasDamage )
				return -1.0;

			return Server.Misc.SpellConfig.ComputeDamage(
				setting,
				false, // Fizzle: a scroll hits exactly like the book
				GetDamageSkill( Caster ),
				GetResistSkill( target ),
				target );
		}

		/// <summary>
		/// Sphere has no fizzle roll: meet the skill requirement and the spell goes
		/// off. What is left is what Sphere also has -- losing the target, losing
		/// sight of it, or being interrupted.
		/// </summary>
		public override bool CheckFizzle()
		{
			if ( Server.Misc.SpellConfig.Enabled && Server.Misc.SpellConfig.NoSkillFizzle )
				return true;

			return base.CheckFizzle();
		}

		/// <summary>
		/// Refuse the cast outright when the caster has not got the magery for it,
		/// rather than taking the mana and the cast time for something that was
		/// never going to work.
		/// </summary>
		public override bool CheckCast()
		{
			if ( Server.Misc.SpellConfig.Enabled && Server.Misc.SpellConfig.EnforceSkillReq && Caster != null )
			{
				if ( Caster.AccessLevel < AccessLevel.GameMaster )
				{
					double required = Server.Misc.SpellConfig.GetSkillReq( Settings, (int)Circle );

					if ( Caster.Skills[CastSkill].Value < required )
					{
						Caster.SendMessage( "You need {0:F1} magery to cast that.", required );
						return false;
					}
				}
			}

			return base.CheckCast();
		}

		public override void GetCastSkills( out double min, out double max )
		{
			if ( Server.Misc.SpellConfig.Enabled )
			{
				Server.Misc.SpellConfig.GetCastSkills( (int)Circle, false, out min, out max ); // scroll = book
				return;
			}

			int circle = (int)Circle;

			double avg = ChanceLength * circle;

			min = avg - ChanceOffset;
			max = avg + ChanceOffset;
		}

		private static int[] m_ManaTable = new int[] { 4, 6, 9, 11, 14, 20, 40, 50 };

		public override int GetMana()
		{
			if( Scroll is BaseWand )
				return 0;

			if ( Server.Misc.SpellConfig.Enabled )
			{
				if ( Server.Misc.SpellConfig.StaffCastsFree && Caster != null && Caster.AccessLevel >= AccessLevel.GameMaster )
					return 0;

				return Server.Misc.SpellConfig.GetMana( Settings, (int)Circle, Scroll is SpellScroll );
			}

			return m_ManaTable[(int)Circle];
		}

		public override double GetResistSkill( Mobile m )
		{
			if ( Server.Misc.SpellConfig.Enabled )
			{
				// One passive gain check for every offensive spell, at a fixed cap,
				// rather than a cap that climbs with the circle.
				m.CheckSkill( SkillName.MagicResist, 0.0, Server.Misc.SpellConfig.ResistGainCap );

				return m.Skills[SkillName.MagicResist].Value;
			}

			int maxSkill = (1 + (int)Circle) * 10;
			maxSkill += (1 + ((int)Circle / 6)) * 25;

			if( m.Skills[SkillName.MagicResist].Value < maxSkill )
				m.CheckSkill( SkillName.MagicResist, 0.0, m.Skills[SkillName.MagicResist].Cap );

			return m.Skills[SkillName.MagicResist].Value;
		}

		public virtual bool CheckResisted( Mobile target )
		{
			double n = GetResistPercent( target );

			n /= 100.0;

			if( n <= 0.0 )
				return false;

			if( n >= 1.0 )
				return true;

			int maxSkill = (1 + (int)Circle) * 10;
			maxSkill += (1 + ((int)Circle / 6)) * 25;

			if( target.Skills[SkillName.MagicResist].Value < maxSkill )
				target.CheckSkill( SkillName.MagicResist, 0.0, target.Skills[SkillName.MagicResist].Cap );

			return (n >= Utility.RandomDouble());
		}

		public virtual double GetResistPercentForCircle( Mobile target, SpellCircle circle )
		{
			if ( Server.Misc.SpellConfig.Enabled )
			{
				return Server.Misc.SpellConfig.GetResistPercent(
					target.Skills[SkillName.MagicResist].Value,
					Caster.Skills[CastSkill].Value,
					(int)circle );
			}

			double firstPercent = target.Skills[SkillName.MagicResist].Value / 5.0;
			double secondPercent = target.Skills[SkillName.MagicResist].Value - (((Caster.Skills[CastSkill].Value - 20.0) / 5.0) + (1 + (int)circle) * 5.0);

			return (firstPercent > secondPercent ? firstPercent : secondPercent) / 2.0; // Seems should be about half of what stratics says.
		}

		public virtual double GetResistPercent( Mobile target )
		{
			return GetResistPercentForCircle( target, Circle );
		}

		public override TimeSpan GetCastDelay()
		{
			if ( Server.Misc.SpellConfig.Enabled )
			{
				if ( Server.Misc.SpellConfig.StaffCastsFree && Caster != null && Caster.AccessLevel >= AccessLevel.GameMaster )
					return TimeSpan.Zero;

				if ( Scroll is BaseWand )
					return TimeSpan.FromSeconds( Server.Misc.SpellConfig.WandCastDelay );

				bool pvpRegion = IsInFizzleRegion();

				return TimeSpan.FromSeconds( Server.Misc.SpellConfig.GetCastDelay( Settings, (int)Circle, false, pvpRegion ) ); // scroll = book
			}

			if( !Core.ML && Scroll is BaseWand )
				return TimeSpan.Zero;

			if( !Core.AOS )
				return TimeSpan.FromSeconds( 0.5 + (0.25 * (int)Circle) );

			return base.GetCastDelay();
		}

		/// <summary>
		/// Overdue5 slow casting inside regions flagged for it: a Region Controller
		/// (Custom/RegionInABox) with its FizzlePvP box ticked uses the PvP cast
		/// times from the Spells tab of [combat.
		/// </summary>
		public virtual bool IsInFizzleRegion()
		{
			if ( Caster == null || Caster.Region == null )
				return false;

			Server.Regions.CustomRegion region = Caster.Region.GetRegion( typeof( Server.Regions.CustomRegion ) ) as Server.Regions.CustomRegion;

			return ( region != null && region.Controller != null && region.Controller.FizzlePvP );
		}

		public override TimeSpan CastDelayBase
		{
			get
			{
				return TimeSpan.FromSeconds( (3 + (int)Circle) * CastDelaySecondsPerTick );
			}
		}
	}
}
