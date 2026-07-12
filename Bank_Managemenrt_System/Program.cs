using System;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            SQLitePCL.Batteries_V2.Init();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Session.AppStartedAt = DateTime.Now;

            Application.ApplicationExit += (s, e) => CloudDbSync.Stop();

            CloudDbSync.Start();
            Application.Run(new LoginForm());
        }
    }
}
