// =====================================================================
//  Lord Shield system
//  - Reaching Lord/Lady (10,000 fame) offers a free blessed Chaos or
//    Order shield (one per character).
//  - Wear the shield, double-click it and target a corpse to absorb
//    its soul. Levels 1 -> 5:
//      Chaos feeds on GOOD creatures (positive karma)
//      Order feeds on EVIL creatures (negative karma)
//  - Each level adds AR; level 5 can be worn while casting. Shields are unhued.
//  - [LordShield reopens the offer if it was closed.
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Mobiles;

namespace Server.Items
{
    public static class LordShieldSystem
    {
        // -----------------------------------------------------------------
        //  CONFIG
        // -----------------------------------------------------------------

        // Fame needed for the Lord/Lady title (matches Titles.cs).
        public static int LordFame = 10000;

        // Only creatures with at least this much fame can be absorbed ("high" monsters).
        public static int MinCreatureFame = 2500;

        // Souls gained per kill = creature fame / FamePerSoul (at least 1).
        // e.g. dragon 15,000 fame = 30 souls, lich 8,000 = 16 souls.
        public static int FamePerSoul = 500;

        // Total souls needed to REACH each level. Level 1 is where it starts.
        //                                   L1   L2    L3    L4     L5
        public static int[] LevelSouls = new int[] { 0, 1000, 2500, 5000, 10000 };

        // Armor rating at each level (stock chaos/order shield is 32).
        public static int[] LevelArmor = new int[] { 32, 35, 38, 41, 44 };

        // Level at which the shield stays on while casting.
        public static int CastLevel = 5;

        public static int MaxLevel { get { return LevelSouls.Length; } }

        // -----------------------------------------------------------------
        //  WHO HAS CLAIMED (saved to Saves/LordShield/Claimed.bin)
        // -----------------------------------------------------------------
        private static List<int> m_Claimed = new List<int>();
        private static string SavePath = Path.Combine( "Saves", Path.Combine( "LordShield", "Claimed.bin" ) );

        public static void Configure()
        {
            EventSink.WorldLoad += new WorldLoadEventHandler( OnLoad );
            EventSink.WorldSave += new WorldSaveEventHandler( OnSave );
        }

        public static void Initialize()
        {
            EventSink.Login += new LoginEventHandler( OnLogin );
            CommandSystem.Register( "LordShield", AccessLevel.Player, new CommandEventHandler( LordShield_OnCommand ) );
            CommandSystem.Register( "Absorb", AccessLevel.Player, new CommandEventHandler( Absorb_OnCommand ) );
        }

        public static bool HasClaimed( Mobile m )
        {
            return m != null && m_Claimed.Contains( m.Serial.Value );
        }

        public static void SetClaimed( Mobile m )
        {
            if ( m != null && !m_Claimed.Contains( m.Serial.Value ) )
                m_Claimed.Add( m.Serial.Value );
        }

        private static void OnSave( WorldSaveEventArgs e )
        {
            try
            {
                string dir = Path.GetDirectoryName( SavePath );

                if ( !Directory.Exists( dir ) )
                    Directory.CreateDirectory( dir );

                using ( FileStream fs = new FileStream( SavePath, FileMode.Create, FileAccess.Write ) )
                {
                    BinaryWriter w = new BinaryWriter( fs );

                    w.Write( (int)0 ); // version
                    w.Write( m_Claimed.Count );

                    for ( int i = 0; i < m_Claimed.Count; ++i )
                        w.Write( m_Claimed[i] );

                    w.Flush();
                }
            }
            catch ( Exception ex )
            {
                Console.WriteLine( "LordShield: failed to save claims: {0}", ex.Message );
            }
        }

        private static void OnLoad()
        {
            m_Claimed.Clear();

            if ( !File.Exists( SavePath ) )
                return;

            try
            {
                using ( FileStream fs = new FileStream( SavePath, FileMode.Open, FileAccess.Read ) )
                {
                    BinaryReader r = new BinaryReader( fs );

                    int version = r.ReadInt32();
                    int count = r.ReadInt32();

                    for ( int i = 0; i < count; ++i )
                        m_Claimed.Add( r.ReadInt32() );
                }
            }
            catch ( Exception ex )
            {
                Console.WriteLine( "LordShield: failed to load claims: {0}", ex.Message );
            }
        }

        // -----------------------------------------------------------------
        //  OFFERING THE SHIELD
        // -----------------------------------------------------------------

        // Called the moment fame changes (PlayerMobile.OnFameChange) and on login.
        public static void CheckLord( Mobile m )
        {
            if ( !( m is PlayerMobile ) || m.Deleted || m.NetState == null )
                return;

            if ( m.Fame < LordFame || HasClaimed( m ) )
                return;

            if ( m.HasGump( typeof( LordShieldChoiceGump ) ) || m.HasGump( typeof( LordShieldConfirmGump ) ) )
                return;

            m.SendGump( new LordShieldChoiceGump( m ) );
        }

        private static void OnLogin( LoginEventArgs e )
        {
            Mobile m = e.Mobile;

            if ( m != null )
                Timer.DelayCall( TimeSpan.FromSeconds( 3.0 ), new TimerStateCallback( DelayedCheck ), m );
        }

        private static void DelayedCheck( object state )
        {
            CheckLord( state as Mobile );
        }

        [Usage( "LordShield" )]
        [Description( "Reopens the Lord shield reward if you have earned it and not yet chosen." )]
        private static void LordShield_OnCommand( CommandEventArgs e )
        {
            Mobile m = e.Mobile;

            if ( HasClaimed( m ) )
                m.SendMessage( "You have already claimed your Lord's shield." );
            else if ( m.Fame < LordFame )
                m.SendMessage( "You must earn the title of {0} before you may claim a shield.", m.Female ? "Lady" : "Lord" );
            else
                CheckLord( m );
        }

        [Usage( "Absorb" )]
        [Description( "Absorb a corpse's soul into the Lord's shield you are wielding." )]
        private static void Absorb_OnCommand( CommandEventArgs e )
        {
            Mobile m = e.Mobile;
            Item held = m.FindItemOnLayer( Layer.TwoHanded );
            BaseLordShield shield = held as BaseLordShield;

            if ( shield == null )
            {
                if ( held == null )
                    m.SendMessage( "You are not wielding a shield. Equip your Lord's shield first." );
                else
                    m.SendMessage( "You are wielding a {0} ({1}), not a Lord's Chaos or Order shield.", held.Name != null ? held.Name : "plain item", held.GetType().Name );

                return;
            }

            if ( shield.Owner != null && shield.Owner != m && m.AccessLevel == AccessLevel.Player )
            {
                m.SendMessage( "This shield is bound to another." );
                return;
            }

            shield.BeginAbsorb( m );
        }

        public static void GiveShield( Mobile m, bool chaos )
        {
            if ( HasClaimed( m ) )
            {
                m.SendMessage( "You have already claimed your Lord's shield." );
                return;
            }

            BaseLordShield shield;

            if ( chaos )
                shield = new LordChaosShield( m );
            else
                shield = new LordOrderShield( m );

            SetClaimed( m );

            if ( !m.AddToBackpack( shield ) )
                m.BankBox.DropItem( shield );

            m.PlaySound( 0x1F7 );
            m.FixedParticles( 0x376A, 9, 32, 5030, chaos ? 33 : 1265, 0, EffectLayer.Waist );

            m.SendMessage( "You have pledged yourself to {0}. Wield the shield, double-click it and target the corpse of a slain {1} creature to absorb its soul.",
                chaos ? "Chaos" : "Order", chaos ? "good" : "evil" );
        }

        // -----------------------------------------------------------------
        //  SOUL ABSORPTION - wear the shield, double-click it, target a corpse.
        // -----------------------------------------------------------------

        // How close the corpse must be.
        public static int AbsorbRange = 3;

        // Corpses already drained (cleaned up as corpses decay).
        private static List<Corpse> m_Drained = new List<Corpse>();

        public static void TryAbsorb( Mobile from, BaseLordShield shield, object targeted )
        {
            if ( shield == null || shield.Deleted || shield.Parent != from )
            {
                from.SendMessage( "You must be wielding your shield to absorb a soul." );
                return;
            }

            Corpse corpse = targeted as Corpse;

            if ( corpse == null )
            {
                from.SendMessage( "Your shield can only draw a soul from a corpse." );
                return;
            }

            BaseCreature dead = corpse.Owner as BaseCreature;

            if ( dead == null )
            {
                from.SendMessage( "Your shield cannot feed on that." );
                return;
            }

            if ( !from.InRange( corpse.GetWorldLocation(), AbsorbRange ) || !from.InLOS( corpse ) )
            {
                from.SendMessage( "You are too far away from the corpse." );
                return;
            }

            CleanDrained();

            if ( m_Drained.Contains( corpse ) )
            {
                from.SendMessage( "That soul has already been taken." );
                return;
            }

            if ( !HasKillCredit( from, corpse ) )
            {
                from.SendMessage( "You did not take part in this kill. The soul is not yours to claim." );
                return;
            }

            if ( dead.Summoned || dead.Controlled )
            {
                from.SendMessage( "Summoned and tamed creatures have no soul worth taking." );
                return;
            }

            if ( dead.Fame < MinCreatureFame )
            {
                from.SendMessage( "That creature's soul is too weak to feed your shield." );
                return;
            }

            // Chaos feeds on good (positive karma), Order on evil (negative karma).
            if ( shield.IsChaos && dead.Karma <= 0 )
            {
                from.SendMessage( "Your Chaos shield rejects that soul. It hungers only for the souls of the good." );
                return;
            }

            if ( !shield.IsChaos && dead.Karma >= 0 )
            {
                from.SendMessage( "Your Order shield rejects that soul. It hungers only for the souls of the evil." );
                return;
            }

            if ( shield.Level >= MaxLevel )
            {
                from.SendMessage( "Your shield is already at its full strength." );
                return;
            }

            m_Drained.Add( corpse );

            // The soul drifts from the corpse into the shield.
            Effects.SendMovingEffect( corpse, from, 0x373A, 7, 10, false, false, shield.IsChaos ? 32 : 1265, 0 );
            Effects.SendLocationParticles( EffectItem.Create( corpse.Location, corpse.Map, EffectItem.DefaultDuration ), 0x3728, 10, 10, shield.IsChaos ? 32 : 1265, 0, 2023, 0 );
            from.PlaySound( 0x1FB );

            int souls = Math.Max( 1, dead.Fame / FamePerSoul );

            shield.AddSouls( from, souls, dead );

            ConsumeCorpse( corpse );
        }

        // The soulless body crumbles away. Anything still inside is left on the ground.
        private static void ConsumeCorpse( Corpse corpse )
        {
            if ( corpse == null || corpse.Deleted )
                return;

            Map map = corpse.Map;
            Point3D loc = corpse.GetWorldLocation();

            if ( map != null && map != Map.Internal )
            {
                List<Item> contents = new List<Item>( corpse.Items );

                for ( int i = 0; i < contents.Count; ++i )
                {
                    Item item = contents[i];

                    if ( item != null && !item.Deleted && item.Movable )
                        item.MoveToWorld( loc, map );
                }
            }

            corpse.Delete();
        }

        // The killer, anyone who fought it, or the master of the pet that killed it.
        private static bool HasKillCredit( Mobile from, Corpse corpse )
        {
            Mobile killer = corpse.Killer;

            if ( killer == from )
                return true;

            BaseCreature pet = killer as BaseCreature;

            if ( pet != null && ( pet.ControlMaster == from || pet.SummonMaster == from ) )
                return true;

            return corpse.Aggressors != null && corpse.Aggressors.Contains( from );
        }

        private static void CleanDrained()
        {
            for ( int i = m_Drained.Count - 1; i >= 0; --i )
            {
                if ( m_Drained[i] == null || m_Drained[i].Deleted )
                    m_Drained.RemoveAt( i );
            }
        }

        // The equipped shield first, otherwise one in the backpack.
        public static BaseLordShield FindShield( Mobile m )
        {
            BaseLordShield shield = m.FindItemOnLayer( Layer.TwoHanded ) as BaseLordShield;

            if ( shield != null && shield.Owner == m )
                return shield;

            Container pack = m.Backpack;

            if ( pack == null )
                return null;

            Item[] found = pack.FindItemsByType( typeof( BaseLordShield ) );

            for ( int i = 0; i < found.Length; ++i )
            {
                BaseLordShield s = (BaseLordShield)found[i];

                if ( s.Owner == m )
                    return s;
            }

            return null;
        }
    }
}
