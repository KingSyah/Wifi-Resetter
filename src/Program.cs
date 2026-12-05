using System;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("WiFi Reset")]
[assembly: AssemblyDescription("Reset jaringan WiFi/Ethernet Windows dengan satu klik")]
[assembly: AssemblyCompany("KingSyah")]
[assembly: AssemblyProduct("WiFi Reset")]
[assembly: AssemblyCopyright("Copyright (c) KingSyah")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyFileVersion("1.1.1.0")]

namespace KingSyah.WifiReset
{
    internal static class AppInfo
    {
        public const string Name = "WiFi Reset";
        public const string Version = "1.1.1";
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
