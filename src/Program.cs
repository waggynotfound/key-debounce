using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Key Debounce")]
[assembly: AssemblyProduct("Key Debounce")]
[assembly: AssemblyDescription("An adjustable keyboard chatter filter for Windows")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace KeyDebounce
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool startInTray = Array.Exists(args, arg => String.Equals(arg, StartupRegistration.Switch, StringComparison.OrdinalIgnoreCase));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var reveal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\KeyDebounce.Reveal.52144B9B"))
            using (var mutex = new Mutex(false, @"Local\KeyDebounce.Instance.52144B9B"))
            {
                bool own;
                try { own = mutex.WaitOne(0); } catch (AbandonedMutexException) { own = true; }
                if (!own) { if (!startInTray) reveal.Set(); return; }
                try
                {
                    string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KeyDebounce", "window-ms.txt");
                    using (var filter = new FilterController(file))
                    using (var panel = new MainWindow(filter, new StartupRegistration(Application.ExecutablePath)))
                    using (var lifetime = new ApplicationContext())
                    using (var check = new System.Windows.Forms.Timer { Interval = 350 })
                    {
                        check.Tick += delegate { if (reveal.WaitOne(0)) panel.Reveal(); };
                        check.Start();
                        // Run(form) would show the form. Keep the message pump alive
                        // without displaying it at sign-in. Disposed also fires when
                        // the user chooses tray Exit before the window ever opens.
                        panel.Disposed += delegate { lifetime.ExitThread(); };
                        if (!startInTray || !filter.Available) panel.Show();
                        Application.Run(lifetime);
                    }
                }
                finally { mutex.ReleaseMutex(); }
            }
        }
    }
}
