using System;
using System.IO;
using Server;

namespace Server.Misc
{
	/// <summary>
	/// Live-adjustable regeneration rates for hits, stamina and mana, saved to
	/// disk so they survive a restart. Edited in game with [regen.
	///
	/// Each value is a multiplier on the delay between ticks, so BELOW 1.0 is
	/// faster and above 1.0 is slower.
	/// </summary>
	public static class RegenSettings
	{
		/* The four scalars carry the [CombatSetting] attribute so the [combat gump's
		 * registry finds them by reflection and they can be typed in directly.
		 * The properties below stay as they were so [regen keeps working; they add
		 * the clamp and the push into the core that a typed value gets from
		 * CombatConfig.Save calling Apply.
		 */

		/// <summary>Stock delays, before scaling. These are RunUO's defaults.</summary>
		[CombatSetting( "Regen", "Hits base seconds", "Seconds between hit point ticks before scaling.", 0.5 )]
		public static double BaseHitsRate = 11.0;

		[CombatSetting( "Regen", "Stam base seconds", "Seconds between stamina ticks before scaling.", 0.5 )]
		public static double BaseStamRate = 7.0;

		public const double MinScalar = 0.10;
		public const double MaxScalar = 3.00;

		[CombatSetting( "Regen", "Hits scalar", "Multiplies the hit point delay. Below 1.0 is faster.", 0.05 )]
		public static double HitsRate = 1.00;

		[CombatSetting( "Regen", "Stam scalar", "Multiplies the stamina delay. Below 1.0 is faster.", 0.05 )]
		public static double StamRate = 1.00;

		[CombatSetting( "Regen", "Mana scalar", "Multiplies the mana delay. Below 1.0 is faster.", 0.05 )]
		public static double ManaRate = 0.80;

		/* Multiplier applied on top of the mana rate while actively meditating.
		 * Stock RunUO hardcodes 0.5, i.e. meditating is twice as fast as standing
		 * still. Lower makes meditation relatively better.
		 */
		[CombatSetting( "Regen", "Meditation scalar", "Multiplies the mana delay again while meditating.", 0.05 )]
		public static double MeditationRate = 0.50;

		public static double HitsScalar
		{
			get { return HitsRate; }
			set { HitsRate = Clamp( value ); Apply(); }
		}

		public static double StamScalar
		{
			get { return StamRate; }
			set { StamRate = Clamp( value ); Apply(); }
		}

		public static double ManaScalar
		{
			get { return ManaRate; }
			set { ManaRate = Clamp( value ); Apply(); }
		}

		public static double MeditationScalar
		{
			get { return MeditationRate; }
			set { MeditationRate = Clamp( value ); Apply(); }
		}

		public static double Clamp( double value )
		{
			if ( value < MinScalar )
				return MinScalar;

			if ( value > MaxScalar )
				return MaxScalar;

			return Math.Round( value, 2 );
		}

		/// <summary>Effective seconds between ticks, for display.</summary>
		public static double HitsSeconds{ get{ return BaseHitsRate * HitsRate; } }
		public static double StamSeconds{ get{ return BaseStamRate * StamRate; } }

		/// <summary>
		/// Push the values into the core.
		///
		/// Hits and stamina have no regen handler on a pre-AoS shard -- RegenRates
		/// only registers those under Core.AOS -- so they read the flat
		/// Mobile.Default*Rate values, which is what gets rewritten here. Mana
		/// always has a handler, and that reads ManaScalar directly each tick.
		/// </summary>
		public static void Apply()
		{
			// Clamped here as well as in the setters, so a value typed straight into
			// the combat gump cannot push regeneration somewhere absurd.
			HitsRate = Clamp( HitsRate );
			StamRate = Clamp( StamRate );
			ManaRate = Clamp( ManaRate );
			MeditationRate = Clamp( MeditationRate );

			if ( BaseHitsRate < 0.1 )
				BaseHitsRate = 0.1;

			if ( BaseStamRate < 0.1 )
				BaseStamRate = 0.1;

			Mobile.DefaultHitsRate = TimeSpan.FromSeconds( BaseHitsRate * HitsRate );
			Mobile.DefaultStamRate = TimeSpan.FromSeconds( BaseStamRate * StamRate );
		}

		public static void Initialize()
		{
			Load();
			Apply();

			// Written again on every world save, so a crash cannot lose changes.
			EventSink.WorldSave += delegate { Save(); };
		}

		private static string FilePath
		{
			get { return Path.Combine( Core.BaseDirectory, "Saves", "RegenRates.cfg" ); }
		}

		public static void Save()
		{
			try
			{
				string dir = Path.GetDirectoryName( FilePath );

				if ( dir != null && !Directory.Exists( dir ) )
					Directory.CreateDirectory( dir );

				using ( StreamWriter op = new StreamWriter( FilePath ) )
				{
					op.WriteLine( "# Regeneration scalars. Below 1.0 is faster." );
					op.WriteLine( "Hits={0}", HitsRate );
					op.WriteLine( "Stam={0}", StamRate );
					op.WriteLine( "Mana={0}", ManaRate );
					op.WriteLine( "Med={0}", MeditationRate );
				}
			}
			catch ( Exception e )
			{
				Console.WriteLine( "RegenSettings: failed to save ({0}).", e.Message );
			}
		}

		public static void Load()
		{
			try
			{
				if ( !File.Exists( FilePath ) )
					return;

				using ( StreamReader ip = new StreamReader( FilePath ) )
				{
					string line;

					while ( ( line = ip.ReadLine() ) != null )
					{
						line = line.Trim();

						if ( line.Length == 0 || line.StartsWith( "#" ) )
							continue;

						int eq = line.IndexOf( '=' );

						if ( eq <= 0 )
							continue;

						string key = line.Substring( 0, eq ).Trim();
						string val = line.Substring( eq + 1 ).Trim();

						double parsed;

						if ( !double.TryParse( val, out parsed ) )
							continue;

						parsed = Clamp( parsed );

						if ( Insensitive.Equals( key, "Hits" ) )
							HitsRate = parsed;
						else if ( Insensitive.Equals( key, "Stam" ) )
							StamRate = parsed;
						else if ( Insensitive.Equals( key, "Mana" ) )
							ManaRate = parsed;
						else if ( Insensitive.Equals( key, "Med" ) )
							MeditationRate = parsed;
					}
				}
			}
			catch ( Exception e )
			{
				Console.WriteLine( "RegenSettings: failed to load ({0}).", e.Message );
			}
		}
	}
}
