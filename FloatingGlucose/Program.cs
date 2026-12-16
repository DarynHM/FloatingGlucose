using FloatingGlucose.Classes;
using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace FloatingGlucose
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        private static void Main()
        {
            // Only one copy per Windows session: a second launch (for example from both the
            // installer's Startup shortcut and the Start with Windows setting) exits quietly.
            using (var instance = new Mutex(true, @"Local\FloatingGlucose.SingleInstance", out var isFirstInstance))
            {
                if (!isFirstInstance)
                {
                    return;
                }
                Run();
            }
        }

        private static void Run()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            //Application.Run(new FormGlucoseSettings());
            //Application.Run(new FormAudioTester());
            //Application.Run(new AutoPositionedForm());
            //return;
            try
            {
                Application.Run(new FloatingGlucose());
                var manager = SoundAlarm.Instance;
                manager.StopAlarm();
            }
            catch (ObjectDisposedException)
            {
                // this happens when application.exit() is called when the form has a modal dialog open
                // ignore for now
            }
        }
    }
}