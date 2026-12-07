// =====================================================================
//  [stone  - GM command. Target a player, NPC or monster to turn them to
//            stone: body, hair, beard and everything they wear turns hue
//            1154 (items in the backpack keep their colour). A stoned
//            mobile cannot move, turn, fight, cast, use skills, use or lift
//            items, or change equipment. They can still talk.
//            Target them again (or use [unstone) to restore them exactly.
//  Stoning survives server restarts.
// =====================================================================
using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Targeting;

namespace Server.Custom
{
    public static class StoneSystem
    {
        public static int StoneHue = 1154;

        private class StoneState
        {
            public int BodyHue, HairHue, FacialHairHue;
            public Dictionary<Item, int> ItemHues = new Dictionary<Item, int>();

            public bool IsCreature;
            public FightMode FightMode;
            public bool CantWalk;

            // Fizzle: stoned by something with its own end (the stuck menu countdown),
            // not by a GM. If the server restarts mid-way it is restored on load.
            public bool Temporary;
        }

        private static Dictionary<Mobile, StoneState> m_Stoned = new Dictionary<Mobile, StoneState>();
        private static string SavePath = Core.SavePath( "Stone", "Stoned.bin" );

        public static bool IsStoned( Mobile m )
        {
            return m != null && m_Stoned.ContainsKey( m );
        }

        public static void Configure()
        {
            EventSink.WorldSave += new WorldSaveEventHandler( OnSave );
        }

        public static void Initialize()
        {
            CommandSystem.Register( "Stone", AccessLevel.GameMaster, new CommandEventHandler( Stone_OnCommand ) );
            CommandSystem.Register( "Unstone", AccessLevel.GameMaster, new CommandEventHandler( Unstone_OnCommand ) );

            Load();

            // Keep them frozen even if a spell or timer thaws them, and release the dead.
            Timer.DelayCall( TimeSpan.FromSeconds( 1.0 ), TimeSpan.FromSeconds( 1.0 ), new TimerCallback( Tick ) );
        }

        // ------------------------------------------------------------------
        [Usage( "Stone" )]
        [Description( "Turns the targeted mobile to stone, or restores it if it already is." )]
        private static void Stone_OnCommand( CommandEventArgs e )
        {
            e.Mobile.SendMessage( "Who do you wish to turn to stone? (Target a stoned mobile to restore it.)" );
            e.Mobile.Target = new StoneTarget( false );
        }

        [Usage( "Unstone" )]
        [Description( "Restores a stoned mobile." )]
        private static void Unstone_OnCommand( CommandEventArgs e )
        {
            e.Mobile.SendMessage( "Who do you wish to restore?" );
            e.Mobile.Target = new StoneTarget( true );
        }

        private class StoneTarget : Target
        {
            private bool m_UnstoneOnly;

            public StoneTarget( bool unstoneOnly ) : base( -1, false, TargetFlags.None )
            {
                m_UnstoneOnly = unstoneOnly;
            }

            protected override void OnTarget( Mobile from, object targeted )
            {
                Mobile m = targeted as Mobile;

                if ( m == null )
                {
                    from.SendMessage( "That is not a living thing." );
                    return;
                }

                if ( IsStoned( m ) )
                {
                    Unstone( m );
                    from.SendMessage( "{0} is restored.", m.Name );
                }
                else if ( m_UnstoneOnly )
                {
                    from.SendMessage( "{0} is not stoned.", m.Name );
                }
                else if ( m.AccessLevel > from.AccessLevel )
                {
                    from.SendMessage( "You cannot stone them." );
                }
                else
                {
                    Stone( m );
                    from.SendMessage( "{0} is turned to stone.", m.Name );
                }
            }
        }

        // ------------------------------------------------------------------
        public static void Stone( Mobile m )
        {
            Stone( m, false, true );
        }

        /// <summary>
        /// temporary: the caller unstones them itself (stuck menu); restored on load if a
        /// restart cuts it short. effects: the sound and "turned to stone" message.
        /// Returns false if they were already stoned (and so are not the caller's to undo).
        /// </summary>
        public static bool Stone( Mobile m, bool temporary, bool effects )
        {
            if ( m == null || m.Deleted || IsStoned( m ) )
                return false;

            StoneState s = new StoneState();
            s.Temporary = temporary;

            s.BodyHue = m.Hue;
            s.HairHue = m.HairHue;
            s.FacialHairHue = m.FacialHairHue;

            m.Hue = StoneHue;
            m.HairHue = StoneHue;
            m.FacialHairHue = StoneHue;

            List<Item> worn = new List<Item>( m.Items );

            for ( int i = 0; i < worn.Count; ++i )
            {
                Item item = worn[i];

                if ( !ShouldColor( item ) )
                    continue;

                s.ItemHues[item] = item.Hue;
                item.Hue = StoneHue;
            }

            BaseCreature bc = m as BaseCreature;

            if ( bc != null )
            {
                s.IsCreature = true;
                s.FightMode = bc.FightMode;
                s.CantWalk = bc.CantWalk;

                bc.FightMode = FightMode.None;
                bc.CantWalk = true;
            }

            m_Stoned[m] = s;

            Freeze( m );

            if ( effects )
            {
                m.PlaySound( 0x1F6 ); // Wall of Stone spell sound
                m.SendMessage( "You have been turned to stone!" );
            }

            return true;
        }

        public static void Unstone( Mobile m )
        {
            Restore( m, true );
        }

        public static void Unstone( Mobile m, bool effects )
        {
            Restore( m, effects );
        }

        /// <summary>
        /// Fizzle: called by the corpse handler the moment a stoned mobile dies,
        /// before its corpse is made, so the corpse, hair and gear get their real
        /// colours back. (The 1 s tick was too late: NPCs are already deleted by
        /// then and the corpse was already grey.) Returns true if it was stoned.
        /// </summary>
        public static bool ReleaseOnDeath( Mobile m )
        {
            if ( !IsStoned( m ) )
                return false;

            Restore( m, false );
            return true;
        }

        private static void Restore( Mobile m, bool effects )
        {
            StoneState s;

            if ( m == null || !m_Stoned.TryGetValue( m, out s ) )
                return;

            m_Stoned.Remove( m );

            if ( m.Deleted )
                return;

            m.Hue = s.BodyHue;
            m.HairHue = s.HairHue;
            m.FacialHairHue = s.FacialHairHue;

            foreach ( KeyValuePair<Item, int> kvp in s.ItemHues )
            {
                if ( kvp.Key != null && !kvp.Key.Deleted )
                    kvp.Key.Hue = kvp.Value;
            }

            BaseCreature bc = m as BaseCreature;

            if ( bc != null && s.IsCreature )
            {
                bc.FightMode = s.FightMode;
                bc.CantWalk = s.CantWalk;
            }

            m.Frozen = false;

            if ( !effects )
                return;

            m.FixedParticles( 0x376A, 9, 32, 5030, EffectLayer.Waist );
            m.PlaySound( 0x1F7 );
            m.SendMessage( "The stone crumbles away and you can move again." );
        }

        // Everything worn except the backpack, bank box and vendor stock containers.
        private static bool ShouldColor( Item item )
        {
            if ( item == null || item.Deleted )
                return false;

            switch ( item.Layer )
            {
                case Layer.Backpack:
                case Layer.Bank:
                case Layer.ShopBuy:
                case Layer.ShopResale:
                case Layer.ShopSell:
                    return false;
            }

            return true;
        }

        private static void Freeze( Mobile m )
        {
            m.Frozen = true;
            m.Combatant = null;
            m.Warmode = false;
            Target.Cancel( m );
        }

        private static void Tick()
        {
            if ( m_Stoned.Count == 0 )
                return;

            List<Mobile> list = new List<Mobile>( m_Stoned.Keys );

            for ( int i = 0; i < list.Count; ++i )
            {
                Mobile m = list[i];

                if ( m.Deleted )
                {
                    m_Stoned.Remove( m );
                }
                else if ( !m.Alive )
                {
                    Unstone( m ); // death breaks the stone; gear goes back to its colours
                }
                else
                {
                    if ( !m.Frozen )
                        m.Frozen = true;

                    if ( m.Combatant != null )
                        m.Combatant = null;
                }
            }
        }

        // ------------------------------------------------------------------
        //  Save / load
        // ------------------------------------------------------------------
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

                    w.Write( (int)1 ); // version
                    w.Write( m_Stoned.Count );

                    foreach ( KeyValuePair<Mobile, StoneState> kvp in m_Stoned )
                    {
                        StoneState s = kvp.Value;

                        w.Write( kvp.Key.Serial.Value );
                        w.Write( s.BodyHue );
                        w.Write( s.HairHue );
                        w.Write( s.FacialHairHue );
                        w.Write( s.IsCreature );
                        w.Write( (int)s.FightMode );
                        w.Write( s.CantWalk );
                        w.Write( s.Temporary ); // version 1

                        w.Write( s.ItemHues.Count );

                        foreach ( KeyValuePair<Item, int> ih in s.ItemHues )
                        {
                            w.Write( ih.Key.Serial.Value );
                            w.Write( ih.Value );
                        }
                    }

                    w.Flush();
                }
            }
            catch ( Exception ex )
            {
                Console.WriteLine( "Stone: failed to save: {0}", ex.Message );
            }
        }

        private static void Load()
        {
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
                    {
                        Mobile m = World.FindMobile( (Serial)r.ReadInt32() );

                        StoneState s = new StoneState();
                        s.BodyHue = r.ReadInt32();
                        s.HairHue = r.ReadInt32();
                        s.FacialHairHue = r.ReadInt32();
                        s.IsCreature = r.ReadBoolean();
                        s.FightMode = (FightMode)r.ReadInt32();
                        s.CantWalk = r.ReadBoolean();

                        if ( version >= 1 )
                            s.Temporary = r.ReadBoolean();

                        int items = r.ReadInt32();

                        for ( int j = 0; j < items; ++j )
                        {
                            Item item = World.FindItem( (Serial)r.ReadInt32() );
                            int hue = r.ReadInt32();

                            if ( item != null )
                                s.ItemHues[item] = hue;
                        }

                        if ( m != null && !m.Deleted )
                        {
                            m_Stoned[m] = s;

                            // A stuck-menu countdown died with the restart: give the colours back.
                            if ( s.Temporary )
                                Restore( m, false );
                            else
                                Freeze( m );
                        }
                    }
                }
            }
            catch ( Exception ex )
            {
                Console.WriteLine( "Stone: failed to load: {0}", ex.Message );
            }
        }
    }
}
