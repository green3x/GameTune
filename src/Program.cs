using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("GameTune")]
[assembly: AssemblyDescription("GameTune — настройка изображения для игр")]
[assembly: AssemblyProduct("GameTune")]
[assembly: AssemblyCompany("GameTune")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace GameTune
{
    internal static class Program
    {
        private const string MutexName = "Local\\GameTune_SingleInstance_v1";
        private const string ShowEventName = "Local\\GameTune_ShowMain_v1";

        [STAThread]
        private static void Main(string[] args)
        {
            bool startMinimized = false;
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase)) startMinimized = true;

            bool createdNew;
            using (Mutex instanceMutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle showEvent = EventWaitHandle.OpenExisting(ShowEventName)) showEvent.Set();
                    }
                    catch { }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    SettingsStore.Log("Ошибка UI: " + e.Exception);
                    try
                    {
                        MessageBox.Show("Произошла ошибка: " + e.Exception.Message, "GameTune", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch { }
                };

                using (EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                using (AppController controller = new AppController())
                {
                    using (MainForm main = new MainForm(controller))
                    {
                        Thread listener = new Thread(delegate()
                        {
                            while (true)
                            {
                                try
                                {
                                    showEvent.WaitOne();
                                    if (main.IsDisposed) break;
                                    main.BeginInvoke(new MethodInvoker(delegate
                                    {
                                        if (!main.IsDisposed) main.ShowMainWindow();
                                    }));
                                }
                                catch
                                {
                                    break;
                                }
                            }
                        });
                        listener.IsBackground = true;
                        listener.Start();

                        controller.Start();
                        if (startMinimized)
                        {
                            main.StartHiddenInTray();
                            Application.Run(new TrayContext());
                        }
                        else
                        {
                            Application.Run(main);
                        }
                    }
                }
            }
        }

        private sealed class TrayContext : ApplicationContext
        {
        }
    }
}
