using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RestoFlow
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.AddMessageFilter(new GlobalHandCursor());
            ModalBackdropHelper.EnableGlobalModalBackdrop();
            ThemeHelper.InstallGlobalNumericFix();

            Application.Run(new LoginPage());
           

        }
    }
}
