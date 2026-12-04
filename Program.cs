using System;
using System.Threading;
using System.Windows.Forms;

namespace KeyChanger
{
    static class Program
    {
        private static Mutex appMutex = null;

        [STAThread]
        static void Main(string[] args)
        {
            const string appName = "KeyChangerPC_SingleInstance_Mutex";
            bool createdNew;

            appMutex = new Mutex(true, appName, out createdNew);

            if (!createdNew)
            {
                // App is already running in background/tray
                MessageBox.Show("Key Changer for PC is already running in the System Tray!", 
                    "Key Changer PC", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool startMinimized = false;
            if (args != null && args.Length > 0)
            {
                foreach (string arg in args)
                {
                    if (arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase) || 
                        arg.Equals("--autostart", StringComparison.OrdinalIgnoreCase))
                    {
                        startMinimized = true;
                        break;
                    }
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(startMinimized));

            GC.KeepAlive(appMutex);
        }
    }
}
