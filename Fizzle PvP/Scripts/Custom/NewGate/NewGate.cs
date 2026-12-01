using System;
using Server;

namespace Server.Items
{
	/* Fizzle: an animated gate. Cycles through art 0x4BCB-0x4BD8 on a timer.
	 *
	 * It is a Moongate underneath, so setting Target and TargetMap makes it a
	 * working gate; left at Point3D.Zero it is decoration ("does not seem to go
	 * anywhere"). Frame speed is FrameDelay, in milliseconds, settable with [props.
	 */
	public class NewGate : Moongate
	{
		public static readonly int[] Frames = new int[]
		{
			0x4BCB, 0x4BCC, 0x4BCD, 0x4BCE, 0x4BCF, 0x4BD0, 0x4BD1,
			0x4BD2, 0x4BD3, 0x4BD4, 0x4BD5, 0x4BD6, 0x4BD7, 0x4BD8
		};

		private int m_Frame;
		private int m_FrameDelay = 150;
		private Timer m_Timer;

		[CommandProperty( AccessLevel.GameMaster )]
		public int FrameDelay
		{
			get { return m_FrameDelay; }
			set { m_FrameDelay = Math.Max( 50, value ); StartAnimation(); }
		}

		[Constructable]
		public NewGate() : this( Point3D.Zero, null )
		{
		}

		[Constructable]
		public NewGate( Point3D target, Map targetMap ) : base( target, targetMap )
		{
			ItemID = Frames[0];
			Name = "NewGate";
			Dispellable = false;
			StartAnimation();
		}

		public NewGate( Serial serial ) : base( serial )
		{
		}

		private void StartAnimation()
		{
			if ( m_Timer != null )
				m_Timer.Stop();

			TimeSpan delay = TimeSpan.FromMilliseconds( m_FrameDelay );
			m_Timer = Timer.DelayCall( delay, delay, new TimerCallback( NextFrame ) );
		}

		private void NextFrame()
		{
			if ( Deleted )
			{
				if ( m_Timer != null )
					m_Timer.Stop();

				return;
			}

			if ( Map == null || Map == Map.Internal )
				return;

			m_Frame = ( m_Frame + 1 ) % Frames.Length;
			ItemID = Frames[m_Frame];
		}

		public override void OnAfterDelete()
		{
			base.OnAfterDelete();

			if ( m_Timer != null )
			{
				m_Timer.Stop();
				m_Timer = null;
			}
		}

		public override void Serialize( GenericWriter writer )
		{
			base.Serialize( writer );

			writer.Write( (int) 0 ); // version

			writer.Write( m_FrameDelay );
		}

		public override void Deserialize( GenericReader reader )
		{
			base.Deserialize( reader );

			int version = reader.ReadInt();

			m_FrameDelay = Math.Max( 50, reader.ReadInt() );

			m_Frame = 0;
			ItemID = Frames[0];
			StartAnimation();
		}
	}
}
