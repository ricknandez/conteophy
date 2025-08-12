using System;
using System.Windows.Forms;

namespace ConteoPhysic
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var login = new FormLogin())
            {
                var result = login.ShowDialog();
                if (result == DialogResult.OK)
                {
                    Application.Run(new FormMain());
                }
                // si fue Cancel/Close, simplemente termina
            }
        }
    }
}
