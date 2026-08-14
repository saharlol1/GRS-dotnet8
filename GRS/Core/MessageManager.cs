using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using CRS.Logic;
using CRS.PacketProcessing;

namespace CRS.Core
{
	// Token: 0x020000DE RID: 222
	internal class MessageManager
	{
		// Token: 0x06000590 RID: 1424 RVA: 0x0001FC2C File Offset: 0x0001DE2C
		public MessageManager()
		{
			MessageManager.m_vPackets = new BlockingCollection<Message>();
			this._packetProcessingTask = Task.Factory.StartNew(this.PacketProcessing, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
			Console.WriteLine("[GRS]    Message Manager started");
		}

		// Token: 0x06000591 RID: 1425 RVA: 0x0001FC5C File Offset: 0x0001DE5C
		public static void ProcessPacket(Message p)
		{
			MessageManager.m_vPackets.Add(p);
		}

		// Token: 0x06000592 RID: 1426 RVA: 0x0001FC6C File Offset: 0x0001DE6C
		private void PacketProcessing()
		{
			foreach (Message message in MessageManager.m_vPackets.GetConsumingEnumerable())
			{
				ThreadPool.QueueUserWorkItem(delegate(object state)
				{
					Message message2 = (Message)state;
					Level level = message2.Client.GetLevel();
					try
					{
						message2.Decode();
						message2.Process(level);
					}
					catch (Exception)
					{
						Console.ForegroundColor = ConsoleColor.Red;
						Console.WriteLine("[GRS]    Exception occured during decoding/processing message " + message2.GetType().Name);
						Console.ResetColor();
					}
				}, message);
			}
		}

		// Token: 0x040003C9 RID: 969
		private static BlockingCollection<Message> m_vPackets;

		private readonly Task _packetProcessingTask;
	}
}
