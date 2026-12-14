using System;
using System.Reflection;
using Server.Items;
using Server.Network;
using Server.Targeting;
using Server.Mobiles;
using Server.Spells.Second;
using Server.Spells.Necromancy;
using Server.Spells.Ninjitsu;
using System.Collections.Generic;
using Server.Spells.Spellweaving;
using Server.Spells.Bushido;

namespace Server.Spells
{
	public abstract class Spell : ISpell
	{
		private Mobile m_Caster;
		private Item m_Scroll;
		private SpellInfo m_Info;
		private SpellState m_State;
		private DateTime m_StartCastTime;

		public SpellState State{ get{ return m_State; } set{ m_State = value; } }
		public Mobile Caster{ get{ return m_Caster; } }
		public SpellInfo Info{ get{ return m_Info; } }
		public string Name{ get{ return m_Info.Name; } }
		public string Mantra{ get{ return m_Info.Mantra; } }
		public Type[] Reagents{ get{ return m_Info.Reagents; } }
		public Item Scroll{ get{ return m_Scroll; } }
		public DateTime StartCastTime { get { return m_StartCastTime; } }

		/* Recovery lockout after a cast completes.
		 *
		 * This is what made a quick second cast feel interrupted: the moment a
		 * spell landed, GetCastRecovery() set Caster.NextSpellTime 0.75s into the
		 * future -- Core.AOS is false here, so the fixed NextSpellDelay applies
		 * rather than the fast-cast-recovery formula -- and the follow-up cast was
		 * refused until it expired. Zero lets spells be chained back to back.
		 */
		public static TimeSpan NextSpellDelay = TimeSpan.Zero;

		private static TimeSpan AnimateDelay = TimeSpan.FromSeconds( 1.5 );

		public virtual SkillName CastSkill{ get{ return SkillName.Magery; } }
		public virtual SkillName DamageSkill{ get{ return SkillName.EvalInt; } }

		public virtual bool RevealOnCast{ get{ return true; } }

		/// <summary>Fizzle: a fizzled spell reveals a hidden caster.</summary>
		public virtual bool RevealOnFizzle{ get{ return RevealOnCast; } }
		public virtual bool ClearHandsOnCast{ get{ return true; } }
		public virtual bool ShowHandMovement{ get{ return true; } }

		public virtual bool DelayedDamage{ get{ return false; } }

        public virtual bool DelayedDamageStacking { get { return true; } }
        //In reality, it's ANY delayed Damage spell Post-AoS that can't stack, but, only 
        //Expo & Magic Arrow have enough delay and a short enough cast time to bring up 
        //the possibility of stacking 'em.  Note that a MA & an Explosion will stack, but
		//of course, two MA's won't.

		private static Dictionary<Type, DelayedDamageContextWrapper> m_ContextTable = new Dictionary<Type, DelayedDamageContextWrapper>();

		private class DelayedDamageContextWrapper
		{
			private Dictionary<Mobile, Timer> m_Contexts = new Dictionary<Mobile, Timer>();

			public void Add( Mobile m, Timer t )
			{
				Timer oldTimer;
				if( m_Contexts.TryGetValue( m, out oldTimer ) )
				{
					oldTimer.Stop();
					m_Contexts.Remove( m );
				}

				m_Contexts.Add( m, t );
			}

			public void Remove( Mobile m )
			{
				m_Contexts.Remove( m );
			}
		}

		public void StartDelayedDamageContext( Mobile m, Timer t )
		{
			if( DelayedDamageStacking )
				return; //Sanity

			DelayedDamageContextWrapper contexts;

			if( !m_ContextTable.TryGetValue( GetType(), out contexts ) )
			{
				contexts = new DelayedDamageContextWrapper();
				m_ContextTable.Add( GetType(), contexts );
			}

			contexts.Add( m, t );
		}

		public void RemoveDelayedDamageContext( Mobile m )
		{
			DelayedDamageContextWrapper contexts;

			if( !m_ContextTable.TryGetValue( GetType(), out contexts ) )
				return;

			contexts.Remove( m );
		}

		public void HarmfulSpell( Mobile m )
		{
			if ( m is BaseCreature )
				((BaseCreature)m).OnHarmfulSpell( m_Caster );
		}

		public Spell( Mobile caster, Item scroll, SpellInfo info )
		{
			m_Caster = caster;
			m_Scroll = scroll;
			m_Info = info;
		}

		public virtual int GetNewAosDamage( int bonus, int dice, int sides, Mobile singleTarget )
		{
			if( singleTarget != null )
			{
				return GetNewAosDamage( bonus, dice, sides, (Caster.Player && singleTarget.Player), GetDamageScalar( singleTarget ) );
			}
			else
			{
				return GetNewAosDamage( bonus, dice, sides, false );
			}
		}

		public virtual int GetNewAosDamage( int bonus, int dice, int sides, bool playerVsPlayer )
		{
			return GetNewAosDamage( bonus, dice, sides, playerVsPlayer, 1.0 );
		}

		public virtual int GetNewAosDamage( int bonus, int dice, int sides, bool playerVsPlayer, double scalar )
		{
			int damage = Utility.Dice( dice, sides, bonus ) * 100;
			int damageBonus = 0;

			int inscribeSkill = GetInscribeFixed( m_Caster );
			int inscribeBonus = (inscribeSkill + (1000 * (inscribeSkill / 1000))) / 200;
			damageBonus += inscribeBonus;

			int intBonus = Caster.Int / 10;
			damageBonus += intBonus;

			int sdiBonus = AosAttributes.GetValue( m_Caster, AosAttribute.SpellDamage );
			// PvP spell damage increase cap of 15% from an item�s magic property
			if ( playerVsPlayer && sdiBonus > 15 )
				sdiBonus = 15;

			damageBonus += sdiBonus;

			TransformContext context = TransformationSpellHelper.GetContext( Caster );

			if( context != null && context.Spell is ReaperFormSpell )
				damageBonus += ((ReaperFormSpell)context.Spell).SpellDamageBonus;

			damage = AOS.Scale( damage, 100 + damageBonus );

			int evalSkill = GetDamageFixed( m_Caster );
			int evalScale = 30 + ((9 * evalSkill) / 100);

			damage = AOS.Scale( damage, evalScale );

			damage = AOS.Scale( damage, (int)(scalar*100) );

			return damage / 100;
		}

		public virtual bool IsCasting{ get{ return m_State == SpellState.Casting; } }

		public virtual void OnCasterHurt()
		{
			//Confirm: Monsters and pets cannot be disturbed.
			if ( !Caster.Player )
				return;

			if ( IsCasting )
			{
				object o = ProtectionSpell.Registry[m_Caster];
				bool disturb = true;

				if ( o != null && o is double )
				{
					if ( ((double)o) > Utility.RandomDouble()*100.0 )
						disturb = false;
				}

				if ( disturb )
					Disturb( DisturbType.Hurt, false, true );
			}
		}

		public virtual void OnCasterKilled()
		{
			Disturb( DisturbType.Kill );
		}

		public virtual void OnConnectionChanged()
		{
			FinishSequence();
		}

		public virtual bool OnCasterMoving( Direction d )
		{
			if ( IsCasting && BlocksMovement )
			{
				m_Caster.SendLocalizedMessage( 500111 ); // You are frozen and can not move.
				return false;
			}

			return true;
		}

		public virtual bool OnCasterEquiping( Item item )
		{
			if ( IsCasting )
				Disturb( DisturbType.EquipRequest );

			return true;
		}

		public virtual bool OnCasterUsingObject( object o )
		{
			if ( m_State == SpellState.Sequencing )
				Disturb( DisturbType.UseRequest );

			return true;
		}

		public virtual bool OnCastInTown( Region r )
		{
			return m_Info.AllowTown;
		}

		public virtual bool ConsumeReagents()
		{
			if ( m_Scroll != null || !m_Caster.Player )
				return true;

			if ( AosAttributes.GetValue( m_Caster, AosAttribute.LowerRegCost ) > Utility.Random( 100 ) )
				return true;

			if ( Engines.ConPVP.DuelContext.IsFreeConsume( m_Caster ) )
				return true;

			Container pack = m_Caster.Backpack;

			if ( pack == null )
				return false;

			if ( pack.ConsumeTotal( m_Info.Reagents, m_Info.Amounts ) == -1 )
				return true;

			return false;
		}

		public virtual double GetInscribeSkill( Mobile m )
		{
			// There is no chance to gain
			// m.CheckSkill( SkillName.Inscribe, 0.0, 120.0 );

			return m.Skills[SkillName.Inscribe].Value;
		}

		public virtual int GetInscribeFixed( Mobile m )
		{
			// There is no chance to gain
			// m.CheckSkill( SkillName.Inscribe, 0.0, 120.0 );

			return m.Skills[SkillName.Inscribe].Fixed;
		}

		public virtual int GetDamageFixed( Mobile m )
		{
			//m.CheckSkill( DamageSkill, 0.0, m.Skills[DamageSkill].Cap );

			return m.Skills[DamageSkill].Fixed;
		}

		public virtual double GetDamageSkill( Mobile m )
		{
			//m.CheckSkill( DamageSkill, 0.0, m.Skills[DamageSkill].Cap );

			return m.Skills[DamageSkill].Value;
		}

		public virtual double GetResistSkill( Mobile m )
		{
			return m.Skills[SkillName.MagicResist].Value;
		}

		public virtual double GetDamageScalar( Mobile target )
		{
			double scalar = 1.0;

			if( !Core.AOS )	//EvalInt stuff for AoS is handled elsewhere
			{
				double casterEI = m_Caster.Skills[DamageSkill].Value;
				double targetRS = target.Skills[SkillName.MagicResist].Value;

				/*
				if( Core.AOS )
					targetRS = 0;
				*/

				//m_Caster.CheckSkill( DamageSkill, 0.0, 120.0 );

				if( casterEI > targetRS )
					scalar = (1.0 + ((casterEI - targetRS) / 500.0));
				else
					scalar = (1.0 + ((casterEI - targetRS) / 200.0));

				// magery damage bonus, -25% at 0 skill, +0% at 100 skill, +5% at 120 skill
				scalar += (m_Caster.Skills[CastSkill].Value - 100.0) / 400.0;

				if( !target.Player && !target.Body.IsHuman /*&& !Core.AOS*/ )
					scalar *= 2.0; // Double magery damage to monsters/animals if not AOS
			}

			if ( target is BaseCreature )
				((BaseCreature)target).AlterDamageScalarFrom( m_Caster, ref scalar );

			if ( m_Caster is BaseCreature )
				((BaseCreature)m_Caster).AlterDamageScalarTo( target, ref scalar );

			if( Core.SE )
				scalar *= GetSlayerDamageScalar( target );

			target.Region.SpellDamageScalar( m_Caster, target, ref scalar );

			if( Evasion.CheckSpellEvasion( target ) )	//Only single target spells an be evaded
				scalar = 0;

			return scalar;
		}

		public virtual double GetSlayerDamageScalar( Mobile defender )
		{
			Spellbook atkBook = Spellbook.FindEquippedSpellbook( m_Caster );

			double scalar = 1.0;
			if( atkBook != null )
			{
				SlayerEntry atkSlayer = SlayerGroup.GetEntryByName( atkBook.Slayer );
				SlayerEntry atkSlayer2 = SlayerGroup.GetEntryByName( atkBook.Slayer2 );

				if( atkSlayer != null && atkSlayer.Slays( defender ) || atkSlayer2 != null && atkSlayer2.Slays( defender ) )
				{
					defender.FixedEffect( 0x37B9, 10, 5 );	//TODO: Confirm this displays on OSIs
					scalar = 2.0;
				}


				TransformContext context = TransformationSpellHelper.GetContext( defender );

				if( (atkBook.Slayer == SlayerName.Silver || atkBook.Slayer2 == SlayerName.Silver) && context != null && context.Type != typeof( HorrificBeastSpell ) )
					scalar +=.25; // Every necromancer transformation other than horrific beast take an additional 25% damage

				if( scalar != 1.0 )
					return scalar;
			}

			ISlayer defISlayer = Spellbook.FindEquippedSpellbook( defender );

			if( defISlayer == null )
				defISlayer = defender.Weapon as ISlayer;

			if( defISlayer != null )
			{
				SlayerEntry defSlayer = SlayerGroup.GetEntryByName( defISlayer.Slayer );
				SlayerEntry defSlayer2 = SlayerGroup.GetEntryByName( defISlayer.Slayer2 );

				if( defSlayer != null && defSlayer.Group.OppositionSuperSlays( m_Caster ) || defSlayer2 != null && defSlayer2.Group.OppositionSuperSlays( m_Caster ) )
					scalar = 2.0;
			}

			return scalar;
		}

		public virtual void DoFizzle()
		{
			// Fizzle: fizzling reveals you, before the fizzle puff so everyone sees it.
			if ( RevealOnFizzle && !( m_Scroll is BaseWand ) )
				m_Caster.RevealingAction();

			m_Caster.LocalOverheadMessage( MessageType.Regular, 0x3B2, 502632 ); // The spell fizzles.

			if ( m_Caster.Player )
			{
				if ( Core.AOS )
					m_Caster.FixedParticles( 0x3735, 1, 30, 9503, EffectLayer.Waist );
				else
					m_Caster.FixedEffect( 0x3735, 6, 30 );

				m_Caster.PlaySound( 0x5C );
			}
		}

		private CastTimer m_CastTimer;
		private AnimTimer m_AnimTimer;

		public void Disturb( DisturbType type )
		{
			Disturb( type, true, false );
		}

		/// <summary>
		/// Whether being hit, or otherwise interfered with, can ruin this spell.
		/// Almost nothing can: a caster works through a beating. Only the few
		/// spells that need real concentration -- the elemental summons, the
		/// daemon, and recall -- override this.
		/// </summary>
		public virtual bool BreaksOnDisturb{ get{ return false; } }

		public virtual bool CheckDisturb( DisturbType type, bool firstCircle, bool resistable )
		{
			if ( resistable && m_Scroll is BaseWand )
				return false;

			/* Starting another spell, toggling war mode and dying always stop
			 * the cast -- those are not interference, they are the caster's own
			 * doing or the end of them.
			 */
			if ( IsSelfInterrupt( type ) || type == DisturbType.Kill )
				return true;

			/* Being hurt ruins the cast: a magic arrow into someone halfway
			 * through a flamestrike takes the flamestrike with it, and so does a
			 * poison tick, a sword, or anything else that draws blood. Damage
			 * reaches here through Mobile.Damage -> Spell.OnCasterHurt, so every
			 * source is covered by the one switch.
			 */
			if ( type == DisturbType.Hurt && Server.Misc.CombatConfig.DisturbOnDamage )
				return true;

			return BreaksOnDisturb;
		}

		/// <summary>
		/// Interruptions the caster caused themselves -- starting another spell,
		/// or toggling war mode. These behave differently from being hit: the old
		/// spell simply fizzles, with no "concentration is disturbed" message and
		/// no recovery penalty, so another cast can be started straight away.
		/// </summary>
		public static bool IsSelfInterrupt( DisturbType type )
		{
			return ( type == DisturbType.NewCast || type == DisturbType.Warmode );
		}

		public void Disturb( DisturbType type, bool firstCircle, bool resistable )
		{
			if ( !CheckDisturb( type, firstCircle, resistable ) )
				return;

			bool selfInterrupt = IsSelfInterrupt( type );

			if ( m_State == SpellState.Casting )
			{
				if( !firstCircle && !Core.AOS && this is MagerySpell && ((MagerySpell)this).Circle == SpellCircle.First )
					return;

				m_State = SpellState.None;
				m_Caster.Spell = null;

				/* Everything reads as a plain fizzle now -- the old "Your
				 * concentration is disturbed, thus ruining thy spell." line is
				 * gone. OnDisturb still runs for subclasses that clean up after
				 * themselves, but it is told not to print anything.
				 */
				DoFizzle();

				if ( !selfInterrupt )
					OnDisturb( type, false );

				if ( m_CastTimer != null )
					m_CastTimer.Stop();

				if ( m_AnimTimer != null )
					m_AnimTimer.Stop();

				if ( Core.AOS && m_Caster.Player && type == DisturbType.Hurt )
					DoHurtFizzle();

				// No disturb recovery when you interrupted yourself, so the next
				// cast is not blocked by "You have not yet recovered...".
				if ( !selfInterrupt )
					m_Caster.NextSpellTime = DateTime.Now + GetDisturbRecovery();
			}
			else if ( m_State == SpellState.Sequencing )
			{
				if( !firstCircle && !Core.AOS && this is MagerySpell && ((MagerySpell)this).Circle == SpellCircle.First )
					return;

				m_State = SpellState.None;
				m_Caster.Spell = null;

				DoFizzle();

				if ( !selfInterrupt )
					OnDisturb( type, false );

				Targeting.Target.Cancel( m_Caster );

				if ( Core.AOS && m_Caster.Player && type == DisturbType.Hurt )
					DoHurtFizzle();
			}
		}

		public virtual void DoHurtFizzle()
		{
			m_Caster.FixedEffect( 0x3735, 6, 30 );
			m_Caster.PlaySound( 0x5C );
		}

		public virtual void OnDisturb( DisturbType type, bool message )
		{
			/* The "Your concentration is disturbed, thus ruining thy spell."
			 * line used to be sent from here. A broken cast now reads as an
			 * ordinary fizzle instead, so nothing is printed.
			 */
		}

		public virtual bool CheckCast()
		{
			return true;
		}

		/// <summary>NPCs speak their mantras overhead too, not just players.</summary>
		public static bool ShowNpcMantras = true;

		public virtual void SayMantra()
		{
			if ( m_Scroll is BaseWand )
				return;

			if ( m_Info.Mantra == null || m_Info.Mantra.Length == 0 )
				return;

			/* Stock only says the mantra when the caster is a player, so you get
			 * no warning at all that a monster is casting at you.
			 */
			if ( !m_Caster.Player && !ShowNpcMantras )
				return;

			m_Caster.PublicOverheadMessage( MessageType.Spell, m_Caster.SpeechHue, true, m_Info.Mantra, false );

			// Fizzle: an invisible caster's words still reach everyone nearby.
			if ( InvisEffects.IsInvisible( m_Caster ) )
				InvisEffects.SendToUnseen( m_Caster, MessageType.Spell, m_Caster.SpeechHue, true, m_Info.Mantra, 18 );
		}

		public virtual bool BlockedByHorrificBeast{ get{ return true; } }
		public virtual bool BlockedByAnimalForm{ get{ return true; } }
		public virtual bool BlocksMovement{ get{ return true; } }

		#region Sphere-style target-first casting

		/* Sphere 51a ordering, instead of stock UO ordering.
		 *
		 *   stock:  double click -> cast delay (rooted) -> target cursor -> effect
		 *   sphere: double click -> target cursor immediately (free to move)
		 *           -> pick target -> cast delay -> effect
		 *
		 * Only magery spells that actually have a targeting phase take this path.
		 * Self-cast spells (Reactive Armor, Agility on self, etc.) have no cursor
		 * to show, so they keep the stock flow -- otherwise they would fire the
		 * instant you double clicked them, with no cast time at all.
		 *
		 * A spell is treated as targeted if its class declares a nested
		 * InternalTarget, which is the convention every targeted spell in this
		 * codebase follows. The lookup is reflective, so it is cached per type.
		 */
		public static bool SphereStyleCasting = true;

		/* Animation played while casting on horseback.
		 *
		 * The on-foot casting actions from SpellInfo do not exist in the mounted
		 * animation set, which is why stock RunUO skips the animation entirely
		 * when mounted. 26 is the mounted one-handed attack, matching what
		 * BaseWeapon.PlaySwingAnimation uses for Slash1H on a mount. Other valid
		 * mounted actions in that same set: 27 bow, 28 crossbow, 29 two-handed.
		 */
		public static int MountedCastAnimation = 26;

		private static readonly Dictionary<Type, bool> m_TargetPhaseCache = new Dictionary<Type, bool>();

		public static bool HasTargetPhase( Type type )
		{
			bool result;

			lock ( m_TargetPhaseCache )
			{
				if ( m_TargetPhaseCache.TryGetValue( type, out result ) )
					return result;
			}

			result = false;

			for ( Type cur = type; cur != null && cur != typeof( Spell ); cur = cur.BaseType )
			{
				if ( cur.GetNestedType( "InternalTarget", BindingFlags.Public | BindingFlags.NonPublic ) != null )
				{
					result = true;
					break;
				}
			}

			lock ( m_TargetPhaseCache )
			{
				m_TargetPhaseCache[type] = result;
			}

			return result;
		}

		public virtual bool UsesTargetFirstCasting
		{
			get
			{
				return SphereStyleCasting
					&& this is MagerySpell
					&& !( m_Scroll is BaseWand )
					&& HasTargetPhase( GetType() );
			}
		}

		#endregion

		public virtual bool CheckNextSpellTime{ get{ return !(m_Scroll is BaseWand); } }

		/// <summary>
		/// True when the caster cannot pay for this spell right now.
		/// </summary>
		public bool InsufficientMana
		{
			get { return ( m_Caster != null && m_Caster.Mana < ScaleMana( GetMana() ) ); }
		}

		/// <summary>
		/// "Insufficient mana for this spell." -- the single place that refusal is
		/// announced, so every path says the same thing.
		/// </summary>
		public void SayInsufficientMana()
		{
			m_Caster.LocalOverheadMessage( MessageType.Regular, 0x22, 502625 ); // Insufficient mana for this spell.
		}

		public bool Cast()
		{
			m_StartCastTime = DateTime.Now;

			/* Nothing at all happens without the mana to pay for it.
			 *
			 * This sits ahead of every other test on purpose. Refusing further
			 * down still let the Disturb below fizzle whatever was already being
			 * cast, and on a target-first spell the cursor had to be raised and
			 * thrown away again. Checking first means an unaffordable spell is a
			 * no-op: no cursor, no interruption, just the message.
			 */
			if ( InsufficientMana )
			{
				SayInsufficientMana();
				return false;
			}

			/* Starting a new spell interrupts whatever you were already doing.
			 *
			 * For a target-first spell this deliberately does NOT happen here.
			 * Bringing up a target cursor is not yet a commitment -- the previous
			 * spell keeps casting, and only gets fizzled once a target is actually
			 * picked and the new cast really begins. See BeginTargetFirstCast.
			 *
			 * Self-cast spells have no cursor stage, so for those the new cast
			 * starts immediately and the old one has to give way right now.
			 */
			if ( !UsesTargetFirstCasting && m_Caster.Spell is Spell && ((Spell)m_Caster.Spell).State != SpellState.None )
				((Spell)m_Caster.Spell).Disturb( DisturbType.NewCast, true, false );

			// Note: the old "You are already casting a spell" and wand-equivalent
			// rejections used to sit here. The Disturb above has already fizzled
			// the previous spell, so there is nothing left to refuse.
			if ( !m_Caster.CheckAlive() )
			{
				return false;
			}
			else if ( BlockedByHorrificBeast && TransformationSpellHelper.UnderTransformation( m_Caster, typeof( HorrificBeastSpell ) ) || ( BlockedByAnimalForm && AnimalForm.UnderTransformation( m_Caster ) ))
			{
				m_Caster.SendLocalizedMessage( 1061091 ); // You cannot cast that spell in this form.
			}
			// Fizzle: paralyzed players can cast (it does not free them); only Frozen blocks.
			else if ( !(m_Scroll is BaseWand) && m_Caster.Frozen )
			{
				m_Caster.SendLocalizedMessage( 502643 ); // You can not cast a spell while frozen.
			}
			/* Target-first spells skip the recovery test here: raising a cursor is
			 * not casting. The check moved to BeginTargetFirstCast, where a target
			 * has actually been picked -- otherwise casting again straight after a
			 * spell lands would refuse before the cursor even appeared.
			 */
			else if ( !UsesTargetFirstCasting && CheckNextSpellTime && DateTime.Now < m_Caster.NextSpellTime )
			{
				m_Caster.SendLocalizedMessage( 502644 ); // You have not yet recovered from casting a spell.
			}
			else if ( m_Caster is PlayerMobile && ( (PlayerMobile) m_Caster ).PeacedUntil > DateTime.Now )
			{
				m_Caster.SendLocalizedMessage( 1072060 ); // You cannot cast a spell while calmed.
			}
			#region Dueling
			else if ( m_Caster is PlayerMobile && ((PlayerMobile)m_Caster).DuelContext != null && !((PlayerMobile)m_Caster).DuelContext.AllowSpellCast( m_Caster, this ) )
			{
			}
			#endregion
			else if ( m_Caster.Mana >= ScaleMana( GetMana() ) )
			{
				// A target-first spell may raise its cursor while another spell is
				// still casting, so it is not blocked by Caster.Spell being set.
				if ( ( m_Caster.Spell == null || UsesTargetFirstCasting ) && m_Caster.CheckSpellCast( this ) && CheckCast() && m_Caster.Region.OnBeginSpellCast( m_Caster, this ) )
				{
					if ( UsesTargetFirstCasting )
					{
						/* Show the cursor now and do nothing else. No mantra, no
						 * hand animation, no cast timer -- none of that starts
						 * until a target is actually picked. State is Sequencing
						 * so that CheckSequence() passes when the effect finally
						 * runs after the delay.
						 *
						 * Caster.Spell is deliberately NOT claimed here. It stays
						 * with whatever is actually casting, so an in-progress
						 * spell keeps running while this cursor is up. Ownership
						 * transfers in BeginTargetFirstCast once a target is picked.
						 */
						m_State = SpellState.Sequencing;

						/* Replacing another target-first cursor quietly drops that
						 * spell. No fizzle -- it never started casting.
						 */
						TargetFirstTarget pending = m_Caster.Target as TargetFirstTarget;

						if ( pending != null && pending.Spell != null && pending.Spell != this )
							pending.Spell.FinishSequence();

						// Fizzle: no reveal here. A hidden caster stays hidden until
						// the spell goes off -- see CheckSequence.

						OnCast();

						Target inner = m_Caster.Target;

						if ( inner == null )
						{
							// Detected as targeted but put up no cursor.
							FinishSequence();
							return true;
						}

						/* Swap in the proxy without cancelling the spell's own
						 * target. Mobile.Target only calls Cancel when the old and
						 * new values are both non-null, so clearing it first is
						 * what keeps InternalTarget.OnTargetFinish -- and with it
						 * FinishSequence -- from firing early.
						 */
						TargetFirstTarget proxy = new TargetFirstTarget( this, inner );

						/* OnCast above already put a cursor on the client's screen --
						 * the spell's own. Sending a second one for the proxy is what
						 * breaks assistant macros: Orion, Razor and ClassicUO answer
						 * the cursor the moment it arrives, so they reply to the
						 * first with its id, TargetResponse rejects the reply as a
						 * forgery because the proxy has since taken over, and the
						 * cursor is left hanging. Instead the proxy adopts the id the
						 * client was given and the second cursor is never sent, so
						 * there is exactly one cursor and one id in play.
						 */
						proxy.AssumeTargetID( inner );

						m_Caster.Target = null;

						m_Caster.TargetLocked = true;
						m_Caster.Target = proxy;
						m_Caster.TargetLocked = false;

						if ( m_Caster.Player && m_Caster.Target != null )
							m_Caster.Target.BeginTimeout( m_Caster, TimeSpan.FromSeconds( 30.0 ) );

						return true;
					}

					m_State = SpellState.Casting;
					m_Caster.Spell = this;

					// Fizzle: starting a cast no longer reveals you. You are
					// revealed when the spell goes off (CheckSequence).

					SayMantra();

					TimeSpan castDelay = this.GetCastDelay();

					if ( ShowHandMovement && ( m_Caster.Body.IsHuman || ( m_Caster.Player && m_Caster.Body.IsMonster ) ) )
					{
						// Always play at least one pass, so even the fastest cast shows
						// the caster working their hands rather than nothing at all.
						int count = Math.Max( 1, (int)Math.Ceiling( castDelay.TotalSeconds / AnimateDelay.TotalSeconds ) );

						m_AnimTimer = new AnimTimer( this, count );
						m_AnimTimer.Start();

						if ( m_Info.LeftHandEffect > 0 )
							Caster.FixedParticles( 0, 10, 5, m_Info.LeftHandEffect, EffectLayer.LeftHand );

						if ( m_Info.RightHandEffect > 0 )
							Caster.FixedParticles( 0, 10, 5, m_Info.RightHandEffect, EffectLayer.RightHand );
					}

					if ( ClearHandsOnCast )
						m_Caster.ClearHands();

					if ( Core.ML )
						WeaponAbility.ClearCurrentAbility( m_Caster );

					m_CastTimer = new CastTimer( this, castDelay );
					//m_CastTimer.Start();

					OnBeginCast();

					if ( castDelay > TimeSpan.Zero ) {
						m_CastTimer.Start();
					} else {
						m_CastTimer.Tick();
					}

					return true;
				}
				else
				{
					return false;
				}
			}
			else
			{
				m_Caster.LocalOverheadMessage( MessageType.Regular, 0x22, 502625 ); // Insufficient mana
			}

			return false;
		}

		public abstract void OnCast();

		public virtual void OnBeginCast()
		{
		}

		public virtual void GetCastSkills( out double min, out double max )
		{
			min = max = 0;	//Intended but not required for overriding.
		}

		/* At this much skill in the casting skill, spells never fizzle.
		 *
		 * Stock rolls Caster.CheckSkill( CastSkill, minSkill, maxSkill ) every
		 * cast, and for a MagerySpell maxSkill runs past 100 on the higher
		 * circles -- circle 8 works out above 120. So even a GM mage keeps a real
		 * failure chance on the spells that matter most. Set below 0 to disable
		 * and restore the stock roll at every skill level.
		 */
		public static double NeverFizzleAtSkill = 100.0;

		/// <summary>
		/// Fizzle: false = a spell that fizzles because its target went out of range,
		/// out of sight or died during the cast costs no mana. (A failed skill roll
		/// never costs mana either.) True restores the old mana loss.
		/// </summary>
		public static bool LostTargetCostsMana = false;

		public virtual bool CheckFizzle()
		{
			if ( m_Scroll is BaseWand )
				return true;

			double minSkill, maxSkill;

			GetCastSkills( out minSkill, out maxSkill );

			if ( DamageSkill != CastSkill )
				Caster.CheckSkill( DamageSkill, 0.0, Caster.Skills[ DamageSkill ].Cap );

			if ( NeverFizzleAtSkill >= 0.0 && Caster.Skills[ CastSkill ].Value >= NeverFizzleAtSkill )
			{
				/* Still run the skill check so gain and the usual side effects
				 * happen, but ignore the result -- at cap the spell always goes off.
				 */
				Caster.CheckSkill( CastSkill, minSkill, maxSkill );
				return true;
			}

			return Caster.CheckSkill( CastSkill, minSkill, maxSkill );
		}

		public abstract int GetMana();

		public virtual int ScaleMana( int mana )
		{
			double scalar = 1.0;

			if ( !Necromancy.MindRotSpell.GetMindRotScalar( Caster, ref scalar ) )
				scalar = 1.0;

			// Lower Mana Cost = 40%
			int lmc = AosAttributes.GetValue( m_Caster, AosAttribute.LowerManaCost );
			if ( lmc > 40 )
				lmc = 40;

			scalar -= (double)lmc / 100;

			return (int)(mana * scalar);
		}

		public virtual TimeSpan GetDisturbRecovery()
		{
			if ( Core.AOS )
				return TimeSpan.Zero;

			double delay = 1.0 - Math.Sqrt( (DateTime.Now - m_StartCastTime).TotalSeconds / GetCastDelay().TotalSeconds );

			if ( delay < 0.2 )
				delay = 0.2;

			return TimeSpan.FromSeconds( delay );
		}

		public virtual int CastRecoveryBase{ get{ return 6; } }
		public virtual int CastRecoveryFastScalar{ get{ return 1; } }
		public virtual int CastRecoveryPerSecond{ get{ return 4; } }
		public virtual int CastRecoveryMinimum{ get{ return 0; } }

		public virtual TimeSpan GetCastRecovery()
		{
			if ( !Core.AOS )
				return NextSpellDelay;

			int fcr = AosAttributes.GetValue( m_Caster, AosAttribute.CastRecovery );

			fcr -= ThunderstormSpell.GetCastRecoveryMalus( m_Caster );

			int fcrDelay = -(CastRecoveryFastScalar * fcr);

			int delay = CastRecoveryBase + fcrDelay;

			if ( delay < CastRecoveryMinimum )
				delay = CastRecoveryMinimum;

			return TimeSpan.FromSeconds( (double)delay / CastRecoveryPerSecond );
		}

		public abstract TimeSpan CastDelayBase { get; }

		public virtual double CastDelayFastScalar { get { return 1; } }
		public virtual double CastDelaySecondsPerTick { get { return 0.25; } }
		public virtual TimeSpan CastDelayMinimum { get { return TimeSpan.FromSeconds( 0.25 ); } }

		//public virtual int CastDelayBase{ get{ return 3; } }
		//public virtual int CastDelayFastScalar{ get{ return 1; } }
		//public virtual int CastDelayPerSecond{ get{ return 4; } }
		//public virtual int CastDelayMinimum{ get{ return 1; } }

		public virtual TimeSpan GetCastDelay()
		{
			if ( m_Scroll is BaseWand )
				return Core.ML ? CastDelayBase : TimeSpan.Zero; // TODO: Should FC apply to wands?

			// Faster casting cap of 2 (if not using the protection spell) 
			// Faster casting cap of 0 (if using the protection spell) 
			// Paladin spells are subject to a faster casting cap of 4 
			// Paladins with magery of 70.0 or above are subject to a faster casting cap of 2 
			int fcMax = 4;

			if ( CastSkill == SkillName.Magery || CastSkill == SkillName.Necromancy || ( CastSkill == SkillName.Chivalry && m_Caster.Skills[SkillName.Magery].Value >= 70.0 ) )
				fcMax = 2;

			int fc = AosAttributes.GetValue( m_Caster, AosAttribute.CastSpeed );

			if ( fc > fcMax )
				fc = fcMax;

			if ( ProtectionSpell.Registry.Contains( m_Caster ) )
				fc -= 2;

			if( EssenceOfWindSpell.IsDebuffed( m_Caster ) )
				fc -= EssenceOfWindSpell.GetFCMalus( m_Caster );

			TimeSpan baseDelay = CastDelayBase;

			TimeSpan fcDelay = TimeSpan.FromSeconds( -(CastDelayFastScalar * fc * CastDelaySecondsPerTick) );

			//int delay = CastDelayBase + circleDelay + fcDelay;
			TimeSpan delay = baseDelay + fcDelay;

			if ( delay < CastDelayMinimum )
				delay = CastDelayMinimum;

			//return TimeSpan.FromSeconds( (double)delay / CastDelayPerSecond );
			return delay;
		}

		public virtual void FinishSequence()
		{
			m_State = SpellState.None;

			if ( m_Caster.Spell == this )
				m_Caster.Spell = null;
		}

		public virtual int ComputeKarmaAward()
		{
			return 0;
		}

		public virtual bool CheckSequence()
		{
			int mana = ScaleMana( GetMana() );

			if ( m_Caster.Deleted || !m_Caster.Alive || m_Caster.Spell != this || m_State != SpellState.Sequencing )
			{
				DoFizzle();
			}
			else if ( m_Scroll != null && !(m_Scroll is Runebook) && (m_Scroll.Amount <= 0 || m_Scroll.Deleted || m_Scroll.RootParent != m_Caster || (m_Scroll is BaseWand && (((BaseWand)m_Scroll).Charges <= 0 || m_Scroll.Parent != m_Caster))) )
			{
				DoFizzle();
			}
			else if ( !ConsumeReagents() )
			{
				m_Caster.LocalOverheadMessage( MessageType.Regular, 0x22, 502630 ); // More reagents are needed for this spell.
			}
			else if ( m_Caster.Mana < mana )
			{
				m_Caster.LocalOverheadMessage( MessageType.Regular, 0x22, 502625 ); // Insufficient mana for this spell.
			}
			else if ( Core.AOS && m_Caster.Frozen )
			{
				m_Caster.SendLocalizedMessage( 502646 ); // You cannot cast a spell while frozen.
				DoFizzle();
			}
			else if ( m_Caster is PlayerMobile && ((PlayerMobile) m_Caster).PeacedUntil > DateTime.Now )
			{
				m_Caster.SendLocalizedMessage( 1072060 ); // You cannot cast a spell while calmed.
				DoFizzle();
			}
			else if ( CheckFizzle() )
			{
				m_Caster.Mana -= mana;

				// Fizzle: the reveal happens here, as the spell hits, rather
				// than when the cast begins.
				if ( RevealOnCast )
					m_Caster.RevealingAction();

				if ( m_Scroll is SpellScroll )
					m_Scroll.Consume();
				else if ( m_Scroll is BaseWand )
				{
					((BaseWand)m_Scroll).ConsumeCharge( m_Caster );
					m_Caster.RevealingAction();
				}

				/* Hands are emptied once, when the cast begins -- see Cast() and
				 * StartTargetFirstCast. Clearing them again here disarmed the
				 * caster a second time as the spell went off, so anything picked
				 * back up during the cast was dropped for no reason. Starting a
				 * cast costs you your hands; finishing one should not.
				 */

				int karma = ComputeKarmaAward();

				if ( karma != 0 )
					Misc.Titles.AwardKarma( Caster, karma, true );

				if( TransformationSpellHelper.UnderTransformation( m_Caster, typeof( VampiricEmbraceSpell ) ) )
				{
					bool garlic = false;

					for ( int i = 0; !garlic && i < m_Info.Reagents.Length; ++i )
						garlic = ( m_Info.Reagents[i] == Reagent.Garlic );

					if ( garlic )
					{
						m_Caster.SendLocalizedMessage( 1061651 ); // The garlic burns you!
						AOS.Damage( m_Caster, Utility.RandomMinMax( 17, 23 ), 100, 0, 0, 0, 0 );
					}
				}

				return true;
			}
			else
			{
				DoFizzle();
			}

			return false;
		}

		public bool CheckBSequence( Mobile target )
		{
			return CheckBSequence( target, false );
		}

		public bool CheckBSequence( Mobile target, bool allowDead )
		{
			if ( !target.Alive && !allowDead )
			{
				m_Caster.SendLocalizedMessage( 501857 ); // This spell won't work on that!
				return false;
			}
			else if ( Caster.CanBeBeneficial( target, true, allowDead ) && CheckSequence() )
			{
				Caster.DoBeneficial( target );
				return true;
			}
			else
			{
				return false;
			}
		}

		public bool CheckHSequence( Mobile target )
		{
			if ( !target.Alive )
			{
				m_Caster.SendLocalizedMessage( 501857 ); // This spell won't work on that!
				return false;
			}
			else if ( Caster.CanBeHarmful( target ) && CheckSequence() )
			{
				Caster.DoHarmful( target );
				return true;
			}
			else
			{
				return false;
			}
		}

		#region Sphere-style target-first casting: deferred cast

		/// <summary>
		/// Longest wait that will be absorbed rather than refused when a target is
		/// picked while still recovering from the previous cast.
		/// </summary>
		public static TimeSpan MaxQueuedRecovery = TimeSpan.FromSeconds( 3.0 );

		/// <summary>
		/// Target chosen. Starts the cast, holding it briefly if the previous
		/// spell's recovery has not finished yet.
		/// </summary>
		private void BeginTargetFirstCast( Target inner, object targeted )
		{
			if ( m_State != SpellState.Sequencing )
			{
				// Never leave the spell half-alive if something already ended it.
				FinishSequence();
				return;
			}

			/* Cast recovery is applied here rather than when the cursor went up.
			 *
			 * Recovery from the previous spell is set the instant its cast delay
			 * ends, so targeting quickly after a spell lands would otherwise land
			 * inside the recovery window. Refusing at that point silently threw
			 * the cursor away and nothing happened -- the spell simply vanished.
			 * Instead the cast is held until recovery expires and then starts on
			 * its own, so rapid casting works the way it looks like it should.
			 */
			if ( CheckNextSpellTime && DateTime.Now < m_Caster.NextSpellTime )
			{
				TimeSpan wait = m_Caster.NextSpellTime - DateTime.Now;

				if ( wait > MaxQueuedRecovery )
				{
					m_Caster.SendLocalizedMessage( 502644 ); // You have not yet recovered from casting a spell.
					FinishSequence();
					return;
				}

				Timer.DelayCall( wait, delegate
				{
					// Bail out if anything ended this spell while it was waiting.
					if ( m_State == SpellState.Sequencing )
						StartTargetFirstCast( inner, targeted );
				} );

				return;
			}

			StartTargetFirstCast( inner, targeted );
		}

		private void StartTargetFirstCast( Target inner, object targeted )
		{
			/* Mana is re-tested here as well as when the cursor went up. Time
			 * passes between the two -- another spell may have drained the pool
			 * meanwhile -- and this is the point the cast is actually paid for.
			 * Refusing now costs nothing; letting it run would burn the cast
			 * delay only to fizzle at the end.
			 */
			if ( InsufficientMana )
			{
				SayInsufficientMana();
				FinishSequence();
				return;
			}

			/* The commitment point. Up to here the cursor was just sitting there
			 * and any spell already in progress was left alone; now that a target
			 * has been chosen the new cast really starts, so the old one fizzles
			 * and this spell takes over Caster.Spell.
			 */
			Spell current = m_Caster.Spell as Spell;

			if ( current != null && current != this && current.State != SpellState.None )
				current.Disturb( DisturbType.NewCast, true, false );

			m_Caster.Spell = this;

			m_State = SpellState.Casting;
			m_StartCastTime = DateTime.Now;

			SayMantra();

			TimeSpan castDelay = this.GetCastDelay();

			if ( ShowHandMovement && ( m_Caster.Body.IsHuman || ( m_Caster.Player && m_Caster.Body.IsMonster ) ) )
			{
				// Always play at least one pass, so even the fastest cast shows
				// the caster working their hands rather than nothing at all.
				int count = Math.Max( 1, (int)Math.Ceiling( castDelay.TotalSeconds / AnimateDelay.TotalSeconds ) );

				m_AnimTimer = new AnimTimer( this, count );
				m_AnimTimer.Start();

				if ( m_Info.LeftHandEffect > 0 )
					Caster.FixedParticles( 0, 10, 5, m_Info.LeftHandEffect, EffectLayer.LeftHand );

				if ( m_Info.RightHandEffect > 0 )
					Caster.FixedParticles( 0, 10, 5, m_Info.RightHandEffect, EffectLayer.RightHand );
			}

			if ( ClearHandsOnCast )
				m_Caster.ClearHands();

			m_CastTimer = new CastTimer( this, castDelay, inner, targeted );

			/* Duck behind a sight blocker after the mantra has started and the
			 * cast dies there and then, rather than running to the end and failing.
			 * See Scripts/Custom/LOSSystem.
			 */
			Server.Custom.LOS.LOSCastWatcher.Watch( this, targeted );

			OnBeginCast();

			if ( castDelay > TimeSpan.Zero )
				m_CastTimer.Start();
			else
				m_CastTimer.Tick();
		}

		/// <summary>
		/// Cast delay elapsed -- re-check the target, then hand off to the spell's own target handler.
		/// </summary>
		private void CompleteTargetFirstCast( Target inner, object targeted )
		{
			/* Hold on to any cursor already waiting for a newer spell.
			 *
			 * Target.Invoke starts by calling from.ClearTarget(), which wipes
			 * whatever cursor is currently up -- and by the time this cast
			 * finishes, the player may well have double clicked the next spell
			 * and be holding its cursor. Invoking the finished spell's own target
			 * would silently delete it, so the next click lands on nothing and
			 * the spell never starts. Save it here and put it back below.
			 */
			TargetFirstTarget pending = m_Caster.Target as TargetFirstTarget;

			if ( pending != null && pending.Spell == this )
				pending = null;

			if ( TargetStillValid( inner, targeted ) )
			{
				inner.Invoke( m_Caster, targeted );

				RestorePendingCursor( pending );
				return;
			}

			/* The target moved out of range, broke line of sight, changed facet or
			 * died while the spell was going off. Fizzle: the spell fizzles but no
			 * mana is spent (LostTargetCostsMana restores the old mana loss).
			 */
			if ( LostTargetCostsMana )
			{
				int mana = ScaleMana( GetMana() );

				if ( m_Caster.Mana >= mana )
					m_Caster.Mana -= mana;
				else
					m_Caster.Mana = 0;
			}

			DoFizzle();
			FinishSequence();

			RestorePendingCursor( pending );
		}

		/// <summary>
		/// Puts back a target cursor belonging to another spell if finishing this
		/// one cleared it. Re-assigning resends the cursor to the client.
		/// </summary>
		private void RestorePendingCursor( TargetFirstTarget pending )
		{
			if ( pending == null || pending.Spell == null )
				return;

			// Only if it really was lost, and the spell is still waiting on it.
			if ( m_Caster.Target != null || pending.Spell.State != SpellState.Sequencing )
				return;

			m_Caster.Target = pending;

			if ( m_Caster.Player )
				pending.BeginTimeout( m_Caster, TimeSpan.FromSeconds( 30.0 ) );
		}

		/// <summary>
		/// Sanity check run the moment a target is picked, before any of the cast
		/// is committed. A spell's own InternalTarget silently ignores anything it
		/// cannot use -- a tile, a random item -- so without this the player would
		/// pay the full cast (mantra, delay, fizzling whatever was already casting)
		/// and get nothing back for it.
		/// </summary>
		public virtual bool IsAcceptableTarget( Target inner, object targeted )
		{
			// A ground click on a cursor that never allowed ground.
			if ( ( targeted is LandTarget || targeted is StaticTarget ) && !inner.AllowGround )
				return false;

			// Harmful and beneficial spells only ever act on mobiles.
			if ( ( inner.Flags == TargetFlags.Harmful || inner.Flags == TargetFlags.Beneficial ) && !( targeted is Mobile ) )
				return false;

			return true;
		}

		private bool TargetStillValid( Target inner, object targeted )
		{
			if ( m_Caster.Deleted || !m_Caster.Alive )
				return false;

			Point3D loc;
			Map map;

			if ( targeted is LandTarget )
			{
				loc = ((LandTarget)targeted).Location;
				map = m_Caster.Map;
			}
			else if ( targeted is StaticTarget )
			{
				loc = ((StaticTarget)targeted).Location;
				map = m_Caster.Map;
			}
			else if ( targeted is Mobile )
			{
				Mobile m = (Mobile)targeted;

				if ( m.Deleted || !m.CanTarget )
					return false;

				loc = m.Location;
				map = m.Map;
			}
			else if ( targeted is Item )
			{
				Item item = (Item)targeted;

				if ( item.Deleted || !item.CanTarget )
					return false;

				loc = item.GetWorldLocation();
				map = item.Map;
			}
			else
			{
				return false;
			}

			if ( map == null || map != m_Caster.Map )
				return false;

			if ( inner.Range != -1 && !m_Caster.InRange( loc, inner.Range ) )
				return false;

			if ( !m_Caster.CanSee( targeted ) )
				return false;

			if ( inner.CheckLOS && !m_Caster.InLOS( targeted ) )
			{
				/* Judged here, at the end of the cast, and nowhere else: ducking
				 * behind a wall or a sight blocker mid-cast is fine as long as you
				 * are back in the open before the timer runs out. Say why, so the
				 * fizzle that follows does not look random.
				 */
				m_Caster.SendLocalizedMessage( 500237 ); // Target can not be seen.
				return false;
			}

			return true;
		}

		/// <summary>
		/// Stands in for the spell's own InternalTarget so the cast can be deferred
		/// until after a target is picked. Forwards to the real target afterwards.
		/// </summary>
		private class TargetFirstTarget : Target
		{
			private Spell m_Spell;
			private Target m_Inner;
			private bool m_Started;

			/// <summary>Which spell is waiting on this cursor.</summary>
			public Spell Spell{ get{ return m_Spell; } }

			public TargetFirstTarget( Spell spell, Target inner )
				: base( inner.Range, inner.AllowGround, inner.Flags )
			{
				m_Spell = spell;
				m_Inner = inner;

				CheckLOS = inner.CheckLOS;
			}

			protected override void OnTarget( Mobile from, object targeted )
			{
				m_Started = true;

				/* Nothing has been spent yet at this point -- no mantra, no cast
				 * timer, and the previously casting spell is still running. Drop
				 * the cursor quietly instead of burning a full cast on something
				 * the spell could never affect.
				 */
				if ( !m_Spell.IsAcceptableTarget( m_Inner, targeted ) )
				{
					from.SendLocalizedMessage( 501857 ); // This spell won't work on that!
					m_Spell.FinishSequence();
					return;
				}

				m_Spell.BeginTargetFirstCast( m_Inner, targeted );
			}

			protected override void OnTargetFinish( Mobile from )
			{
				/* Runs on every exit path, including the ones that never reach
				 * OnTarget -- cancelled with ESC, out of range, cannot see it.
				 * Without this the spell would sit in Sequencing forever and
				 * Caster.Spell would never clear, locking the player out of
				 * casting anything else.
				 */
				if ( !m_Started )
					m_Spell.FinishSequence();
			}
		}

		#endregion

		private class AnimTimer : Timer
		{
			private Spell m_Spell;

			public AnimTimer( Spell spell, int count ) : base( TimeSpan.Zero, AnimateDelay, count )
			{
				m_Spell = spell;

				Priority = TimerPriority.FiftyMS;
			}

			protected override void OnTick()
			{
				if ( m_Spell.State != SpellState.Casting || m_Spell.m_Caster.Spell != m_Spell )
				{
					Stop();
					return;
				}

				if ( m_Spell.m_Info.Action >= 0 )
				{
					if ( m_Spell.Caster.Mounted )
					{
						/* Stock RunUO plays no animation at all while mounted,
						 * because the on-foot casting actions do not exist in the
						 * mounted animation set -- the client would draw garbage.
						 * Use a real mounted action instead, so casting is still
						 * visible from horseback.
						 */
						m_Spell.Caster.Animate( MountedCastAnimation, 7, 1, true, false, 0 );
					}
					else if ( m_Spell.Caster.Body.IsHuman )
					{
						m_Spell.Caster.Animate( m_Spell.m_Info.Action, 7, 1, true, false, 0 );
					}
					else if ( m_Spell.Caster.Player && m_Spell.Caster.Body.IsMonster )
					{
						m_Spell.Caster.Animate( 12, 7, 1, true, false, 0 );
					}
				}

				if ( !Running )
					m_Spell.m_AnimTimer = null;
			}
		}

		private class CastTimer : Timer
		{
			private Spell m_Spell;

			// Set only for Sphere-style casts, where the target was already picked.
			private Target m_PendingTarget;
			private object m_PendingObject;

			public CastTimer( Spell spell, TimeSpan castDelay ) : this( spell, castDelay, null, null )
			{
			}

			public CastTimer( Spell spell, TimeSpan castDelay, Target pendingTarget, object pendingObject ) : base( castDelay )
			{
				m_Spell = spell;
				m_PendingTarget = pendingTarget;
				m_PendingObject = pendingObject;

				Priority = TimerPriority.TwentyFiveMS;
			}

			protected override void OnTick()
			{
				if ( m_Spell == null || m_Spell.m_Caster == null )
				{
					return;
				}
				else if ( m_Spell.m_State == SpellState.Casting && m_Spell.m_Caster.Spell == m_Spell )
				{
					m_Spell.m_State = SpellState.Sequencing;
					m_Spell.m_CastTimer = null;
					m_Spell.m_Caster.OnSpellCast( m_Spell );
					if ( m_Spell.m_Caster.Region != null )
						m_Spell.m_Caster.Region.OnSpellCast( m_Spell.m_Caster, m_Spell );
					m_Spell.m_Caster.NextSpellTime = DateTime.Now + m_Spell.GetCastRecovery();// Spell.NextSpellDelay;

					if ( m_PendingTarget != null )
					{
						// Sphere-style: target was chosen before the cast began.
						m_Spell.CompleteTargetFirstCast( m_PendingTarget, m_PendingObject );
						m_Spell.m_CastTimer = null;
						return;
					}

					Target originalTarget = m_Spell.m_Caster.Target;

					m_Spell.OnCast();

					if ( m_Spell.m_Caster.Player && m_Spell.m_Caster.Target != originalTarget && m_Spell.Caster.Target != null )
						m_Spell.m_Caster.Target.BeginTimeout( m_Spell.m_Caster, TimeSpan.FromSeconds( 30.0 ) );

					m_Spell.m_CastTimer = null;
				}
			}

			public void Tick() {
				OnTick();
			}
		}
	}
}