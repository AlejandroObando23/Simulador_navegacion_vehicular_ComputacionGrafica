using System;
using System.Windows.Forms;
using CircuitLab.UI;

namespace CircuitLab
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new MainForm())
            {
                if (args.Length > 0 && args[0] == "--smoke")
                {
                    var timer = new Timer { Interval = 600 };
                    timer.Tick += (s, e) => { timer.Stop(); form.SaveSmokeImages(args.Length > 1 ? args[1] : "artifacts"); form.Close(); timer.Dispose(); };
                    form.Shown += (s, e) => timer.Start(); Application.Run(form);
                }
                else Application.Run(form);
            }
        }
    }
}
