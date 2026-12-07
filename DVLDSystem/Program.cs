using System;
using System.Windows.Forms;
using DVLDSystem.Global;

namespace DVLDSystem
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => UI.Error("Unexpected error:\n" + e.Exception.Message);

            while (true)
            {
                using (var login = new frmLogin())
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                }

                var main = new frmMain();
                Application.Run(main);
                clsGlobal.CurrentUser = null;
                if (!main.SignedOut) return;
            }
        }
    }
}
