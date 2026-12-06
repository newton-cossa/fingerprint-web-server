using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BioWebServer
{
    static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);
        private const int ATTACH_PARENT_PROCESS = -1;

        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            L.Init();

            // Installer commands run before the single-instance check, so they also work while the
            // server is running (upgrade / uninstall). Exit code 0 = success, 1 = failure.
            if (args.Any(a => a.Equals("/generatecert", StringComparison.OrdinalIgnoreCase) || a.Equals("-generatecert", StringComparison.OrdinalIgnoreCase)))
            {
                AttachConsole(ATTACH_PARENT_PROCESS); // show output when started from a console
                try
                {
                    Console.WriteLine("Generating TLS certificate...");
                    using (var cert = CertificateManager.EnsureCertificate())
                    {
                        Console.WriteLine("Certificate ready. Thumbprint: " + cert.Thumbprint + ", valid until: " + cert.NotAfter);
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error: " + ex.Message);
                    return 1;
                }
            }
            if (args.Any(a => a.Equals("/removecert", StringComparison.OrdinalIgnoreCase) || a.Equals("-removecert", StringComparison.OrdinalIgnoreCase)))
            {
                AttachConsole(ATTACH_PARENT_PROCESS);
                Console.WriteLine("Removing TLS certificate...");
                CertificateManager.RemoveCertificate();
                return 0;
            }

            bool createNew;
            using (System.Threading.Mutex mutex = new System.Threading.Mutex(true, Application.ProductName, out createNew))
            {
                // Started by the Restart button: wait for the previous instance to exit (it frees the
                // ports and the reader before releasing the mutex).
                if (!createNew && args.Any(a => a.Equals("/restart", StringComparison.OrdinalIgnoreCase)))
                {
                    try { createNew = mutex.WaitOne(TimeSpan.FromSeconds(20)); }
                    catch (System.Threading.AbandonedMutexException) { createNew = true; }
                }
                if (createNew)
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new Form1());
                }
            }
            return 0;
        }
    }
}
