using System;
using System.Windows.Forms;

namespace SocietiesManagementSystem
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            // Standard WinForms startup configuration before opening the main form.
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
