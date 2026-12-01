using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Items
{
	/// <summary>
	/// Fizzle: veteran coins. Same graphic as gold (0xEED), hue 1266. Earned
	/// from playtime (see VeteranCoins below) and paid straight into the bank.
	/// They are not gold: vendors and gold totals ignore them.
	/// </summary>
	public class VeteranCoin : Item
	{
		public const int CoinHue = 1266;

		public override double DefaultWeight
		{
			get { return ( Core.ML ? ( 0.02 / 3 ) : 0.02 ); }
		}

		[Constructable]
		public VeteranCoin() : this( 1 )
		{
		}

		[Constructable]
		public VeteranCoin( int amount ) : base( 0xEED )
		{
			Stackable = true;
			Amount = amount;
			Hue = CoinHue;
			Name = "veteran coins";
		}

		public VeteranCoin( Serial serial ) : base( serial )
		{
		}

		public override int GetDropSound()
		{
			if ( Amount <= 1 )
				return 0x2E4;
			else if ( Amount <= 5 )
				return 0x2E5;
			else
				return 0x2E6;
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

namespace Server.Custom.VeteranSystem
{
	/// <summary>
	/// Fizzle: pays veteran coins for playtime -- CoinsPerHour for every full
	/// hour of PlayerMobile.GameTime. Coins go into the bank box and join an
	/// existing stack of veteran coins wherever it is in the bank, in any bag.
	///
	/// Hours already paid are kept per character in
	/// Saves/VeteranSystem/CoinHours.bin. A character seen for the first time
	/// starts from their current playtime, so only hours played from now on pay.
	/// </summary>
	public static class VeteranCoins
	{
		public static bool Enabled = true;

		public static int CoinsPerHour = 10;

		/// <summary>Largest stack the server allows.</summary>
		public const int MaxStack = 60000;

		private static Dictionary<int, int> m_HoursPaid = new Dictionary<int, int>();

		private static string SavePath = Path.Combine( "Saves", Path.Combine( "VeteranSystem", "CoinHours.bin" ) );

		public static void Configure()
		{
			EventSink.WorldLoad += new WorldLoadEventHandler( OnLoad );
			EventSink.WorldSave += new WorldSaveEventHandler( OnSave );
		}

		private static int FullHours( PlayerMobile pm )
		{
			return (int) pm.GameTime.TotalHours;
		}

		/// <summary>
		/// Called every minute for each online player (VeteranSystem.CheckOnline)
		/// and on login. Pays any full hours not paid yet.
		/// </summary>
		public static void Check( PlayerMobile pm )
		{
			if ( !Enabled || pm == null || pm.Deleted )
				return;

			int hours = FullHours( pm );
			int paid;

			if ( !m_HoursPaid.TryGetValue( pm.Serial.Value, out paid ) )
			{
				m_HoursPaid[pm.Serial.Value] = hours; // start counting from now
				return;
			}

			if ( hours <= paid )
				return;

			int amount = ( hours - paid ) * CoinsPerHour;

			if ( Deposit( pm, amount ) )
			{
				m_HoursPaid[pm.Serial.Value] = hours;

				pm.SendMessage( VeteranCoin.CoinHue, "Thank you for your support! You have been rewarded {0} veteran coins, placed in your bank!", amount );
				pm.PlaySound( 0x2E6 ); // gold coin drop sound
			}
		}

		/// <summary>
		/// Puts coins in the bank. Tops up existing stacks first, in the bank or
		/// any container inside it, then starts new stacks in the bank itself.
		/// </summary>
		public static bool Deposit( Mobile m, int amount )
		{
			if ( m == null || amount <= 0 )
				return false;

			BankBox box = m.BankBox;

			if ( box == null )
				return false;

			List<VeteranCoin> stacks = box.FindItemsByType<VeteranCoin>( true );

			for ( int i = 0; i < stacks.Count && amount > 0; ++i )
			{
				VeteranCoin stack = stacks[i];

				if ( stack.Deleted || stack.Amount >= MaxStack )
					continue;

				int add = Math.Min( amount, MaxStack - stack.Amount );

				stack.Amount += add;
				amount -= add;
			}

			while ( amount > 0 )
			{
				int add = Math.Min( amount, MaxStack );

				box.DropItem( new VeteranCoin( add ) );
				amount -= add;
			}

			return true;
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

					List<KeyValuePair<int, int>> live = new List<KeyValuePair<int, int>>();

					foreach ( KeyValuePair<int, int> kvp in m_HoursPaid )
					{
						// Drop characters that no longer exist.
						if ( World.FindMobile( (Serial) kvp.Key ) is PlayerMobile )
							live.Add( kvp );
					}

					w.Write( (int) 0 ); // version
					w.Write( live.Count );

					foreach ( KeyValuePair<int, int> kvp in live )
					{
						w.Write( kvp.Key );
						w.Write( kvp.Value );
					}

					w.Flush();
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "VeteranCoins: failed to save: {0}", ex.Message );
			}
		}

		private static void OnLoad()
		{
			m_HoursPaid.Clear();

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
						int serial = r.ReadInt32();
						int hours = r.ReadInt32();

						m_HoursPaid[serial] = hours;
					}
				}
			}
			catch ( Exception ex )
			{
				Console.WriteLine( "VeteranCoins: failed to load: {0}", ex.Message );
			}
		}
	}
}
