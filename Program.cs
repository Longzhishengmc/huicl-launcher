using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MCLauncher
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--headless")
            {
                Environment.Exit(Headless(args));
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm());
        }

        // --headless <version> [--dir <path>] [--java <path>] [--name <name>] [--mem <MB>] [--log <file>] [--wait <seconds>]
        private static int Headless(string[] args)
        {
            if (args.Length < 2) return 2;
            string version = args[1];
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
            string java = "";
            string name = "Player";
            int mem = 2048;
            string logPath = Path.Combine(Path.GetTempPath(), "mcl-headless.log");
            int waitSeconds = 0;

            for (int i = 2; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--dir": if (i + 1 < args.Length) dir = args[++i]; break;
                    case "--java": if (i + 1 < args.Length) java = args[++i]; break;
                    case "--name": if (i + 1 < args.Length) name = args[++i]; break;
                    case "--mem": if (i + 1 < args.Length) int.TryParse(args[++i], out mem); break;
                    case "--log": if (i + 1 < args.Length) logPath = args[++i]; break;
                    case "--wait": if (i + 1 < args.Length) int.TryParse(args[++i], out waitSeconds); break;
                }
            }

            try
            {
                string ld = Path.GetDirectoryName(logPath);
                if (!string.IsNullOrEmpty(ld)) Directory.CreateDirectory(ld);
                File.WriteAllText(logPath, "");
            }
            catch { }

            Action<string> log = delegate(string s)
            {
                try { File.AppendAllText(logPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + "\r\n"); } catch { }
            };

            log("headless start version=" + version + " dir=" + dir);
            var progress = new ProgressInfo();
            var installer = new Installer(
                new LaunchOptions { GameDir = dir, VersionId = version, Username = name, MemoryMb = mem, JavaPath = java },
                progress, log);

            try
            {
                Process proc = installer.RunAsync().GetAwaiter().GetResult();
                log("LAUNCHED pid=" + proc.Id);

                if (waitSeconds > 0)
                {
                    DateTime end = DateTime.Now.AddSeconds(waitSeconds);
                    while (DateTime.Now < end && !proc.HasExited) Thread.Sleep(500);

                    if (proc.HasExited)
                    {
                        log("EXITED code=" + proc.ExitCode);
                        return 3;
                    }
                    log("STILL RUNNING after " + waitSeconds + "s");
                }
                return 0;
            }
            catch (Exception ex)
            {
                log("FAILED: " + ex);
                return 1;
            }
        }
    }
}
