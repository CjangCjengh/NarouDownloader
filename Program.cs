using System;
using System.Net;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NarouDownloader
{
    internal static class Program
    {
        [DllImport("kernel32.dll")]
        static extern bool AllocConsole();

        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int pid);

        const int ATTACH_PARENT_PROCESS = -1;

        [STAThread]
        static void Main(string[] args)
        {
            // HTTPS対応 & 接続数を増やす(並列DL用)
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 64;
            ServicePointManager.Expect100Continue = false;

            if (args != null && args.Length > 0)
            {
                // 親コンソールがあればそこへ、なければ新規コンソールを割り当て
                if (!AttachConsole(ATTACH_PARENT_PROCESS))
                    AllocConsole();
                try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch { }
                Environment.Exit(Headless.Run(args) ? 0 : 1);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainWin());
        }
    }
}
