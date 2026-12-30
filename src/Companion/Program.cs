using System;
using System.Threading;
using System.Windows;

internal static class Program
{
	[STAThread]
	private static int Main()
	{
		bool createdNew;
		using (new Mutex(initiallyOwned: true, "Local\\Shuangling.TypingCompanion.v2", out createdNew))
		{
			if (!createdNew)
			{
				Pulse.ShowInstance();
				return 0;
			}
			try
			{
				Application application = new Application();
				application.ShutdownMode = ShutdownMode.OnMainWindowClose;
				Application application2 = application;
				return application2.Run(new Pet());
			}
			catch (Exception ex)
			{
				MessageBox.Show("霜铃无法继续运行。\n" + ex.GetBaseException().Message, "霜铃", MessageBoxButton.OK, MessageBoxImage.Exclamation);
				return 1;
			}
		}
	}
}
