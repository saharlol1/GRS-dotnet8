using System;
using CRS.Core;
using CRS.Core.Network;
using CRS.Core.Threading;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;

namespace CRS
{
	// Token: 0x02000004 RID: 4
	internal class Program
	{
		private static readonly ManualResetEventSlim ShutdownRequested = new ManualResetEventSlim(false);
		private static int _isShuttingDown;

		public static void Main()
		{
			Console.CancelKeyPress += delegate(object sender, ConsoleCancelEventArgs args)
			{
				args.Cancel = true;
				RequestShutdown("console interrupt");
			};

			using (PosixSignalRegistration.Create(PosixSignal.SIGINT, delegate(PosixSignalContext context)
			{
				context.Cancel = true;
				RequestShutdown("SIGINT");
			}))
			using (PosixSignalRegistration.Create(PosixSignal.SIGTERM, delegate(PosixSignalContext context)
			{
				context.Cancel = true;
				RequestShutdown("SIGTERM");
			}))
			{
			new ConsoleThread();
			ShutdownRequested.Wait();
			}
		}

		private static void RequestShutdown(string source)
		{
			if (Interlocked.Exchange(ref _isShuttingDown, 1) != 0)
			{
				return;
			}

			Console.WriteLine("\n[GRS]    Shutdown requested by " + source + ".");
			try
			{
				Gateway.Stop();

				foreach (PacketProcessing.Device client in ResourcesManager.GetConnectedClients())
				{
					try
					{
						client.Socket.Shutdown(SocketShutdown.Both);
					}
					catch (SocketException)
					{
					}
					catch (ObjectDisposedException)
					{
					}
					finally
					{
						client.Socket.Close();
						ResourcesManager.DropClient(client.GetSocketHandle());
					}
				}
			}
			finally
			{
				ShutdownRequested.Set();
			}
		}
	}
}
