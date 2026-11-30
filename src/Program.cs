using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace QrScan
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveDependency;

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\QrScan_SingleInstance_7F3A", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "QR-сканер уже запущен.\n\nЕго иконка находится в области уведомлений рядом с часами.",
                        "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    MessageBox.Show("Непредвиденная ошибка: " + e.Exception.Message,
                        "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Error);
                };

                Application.Run(new TrayApp());
            }
        }

        /// <summary>Достаёт ZXing из ресурсов exe, чтобы приложению не нужен был DLL рядом.</summary>
        private static Assembly ResolveDependency(object sender, ResolveEventArgs args)
        {
            if (!args.Name.StartsWith("zxing", StringComparison.OrdinalIgnoreCase))
                return null;

            using (Stream stream = typeof(Program).Assembly.GetManifestResourceStream("zxing.dll"))
            {
                if (stream == null)
                    return null;

                byte[] data = new byte[stream.Length];
                int read = 0;
                while (read < data.Length)
                {
                    int chunk = stream.Read(data, read, data.Length - read);
                    if (chunk <= 0)
                        break;
                    read += chunk;
                }

                return Assembly.Load(data);
            }
        }
    }
}
