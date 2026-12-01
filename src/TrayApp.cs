using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Media;
using System.Threading;
using System.Windows.Forms;

namespace QrScan
{
    internal sealed class TrayApp : ApplicationContext
    {
        private readonly AppSettings settings;
        private readonly NotifyIcon tray;
        private readonly HotkeyWindow hotkeyWindow;
        private readonly ToolStripMenuItem scanItem;
        private readonly Control uiDispatcher = new Control();

        private bool scanning;

        public TrayApp()
        {
            settings = AppSettings.Load();

            // Скрытое окно, чтобы возвращаться в поток интерфейса из фоновой проверки обновлений.
            uiDispatcher.CreateControl();

            hotkeyWindow = new HotkeyWindow();
            hotkeyWindow.HotkeyPressed += delegate { BeginScan(); };

            ContextMenuStrip menu = new ContextMenuStrip();

            scanItem = new ToolStripMenuItem("Сканировать", null, delegate { BeginScan(); });
            scanItem.Font = new Font(scanItem.Font, FontStyle.Bold);
            menu.Items.Add(scanItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Настройки…", null, delegate { ShowSettings(); }));
            menu.Items.Add(new ToolStripMenuItem("О программе", null, delegate { ShowAbout(); }));
            menu.Items.Add(new ToolStripMenuItem("Проверить обновления", null,
                delegate { CheckUpdates(true); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Выход", null, delegate { ExitApp(); }));

            tray = new NotifyIcon();
            tray.Icon = LoadAppIcon();
            tray.Text = "QR-сканер";
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { BeginScan(); };

            string error;
            if (!hotkeyWindow.Register(settings.Hotkey, out error))
            {
                tray.ShowBalloonTip(6000, "QR-сканер",
                    "Не удалось назначить " + settings.Hotkey + ". " + error
                    + " Откройте «Настройки» в меню иконки.",
                    ToolTipIcon.Warning);
            }

            UpdateLabels();

            if (!settings.FirstRunTipShown)
            {
                settings.FirstRunTipShown = true;
                settings.Save();
                tray.ShowBalloonTip(7000, "QR-сканер запущен",
                    "Нажмите " + settings.Hotkey + ", затем выделите мышью область с QR-кодом.",
                    ToolTipIcon.Info);
            }

            // Не мешаем запуску: проверяем обновления через несколько секунд.
            System.Windows.Forms.Timer updateTimer = new System.Windows.Forms.Timer();
            updateTimer.Interval = 5000;
            updateTimer.Tick += delegate
            {
                updateTimer.Stop();
                updateTimer.Dispose();
                CheckUpdates(false);
            };
            updateTimer.Start();
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null)
                    return icon;
            }
            catch
            {
            }
            return SystemIcons.Application;
        }

        private void UpdateLabels()
        {
            scanItem.ShortcutKeyDisplayString = settings.Hotkey;
            tray.Text = "QR-сканер — " + settings.Hotkey;
        }

        private void BeginScan()
        {
            if (scanning)
                return;

            scanning = true;
            bool again = false;
            try
            {
                again = ScanOnce();
            }
            finally
            {
                scanning = false;
            }

            if (again)
                BeginScan();
        }

        /// <summary>Возвращает true, если пользователь попросил сканировать ещё раз.</summary>
        private bool ScanOnce()
        {
            Rectangle bounds = SystemInformation.VirtualScreen;
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return false;

            using (Bitmap shot = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(shot))
                {
                    g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size,
                        CopyPixelOperation.SourceCopy);
                }

                Rectangle selection;
                using (OverlayForm overlay = new OverlayForm(shot, bounds))
                {
                    if (overlay.ShowDialog() != DialogResult.OK)
                        return false;
                    selection = overlay.Selection;
                }

                if (selection.Width < 8 || selection.Height < 8)
                    return false;

                using (Bitmap region = Crop(shot, bounds, selection))
                {
                    if (region == null)
                        return false;

                    List<string> texts = QrDecoder.Decode(region);
                    if (texts.Count == 0)
                    {
                        SystemSounds.Hand.Play();
                        MessageBox.Show(
                            "QR-код не найден в выделенной области.\n\n"
                            + "Попробуйте выделить код целиком, вместе с белыми полями по краям, "
                            + "и убедитесь, что он не размыт.",
                            "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return false;
                    }

                    return ShowResults(texts);
                }
            }
        }

        private static Bitmap Crop(Bitmap shot, Rectangle shotBounds, Rectangle selection)
        {
            Rectangle rect = Rectangle.Intersect(selection, shotBounds);
            if (rect.Width <= 0 || rect.Height <= 0)
                return null;

            Bitmap region = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(region))
            {
                g.DrawImage(shot,
                    new Rectangle(0, 0, rect.Width, rect.Height),
                    new Rectangle(rect.X - shotBounds.X, rect.Y - shotBounds.Y, rect.Width, rect.Height),
                    GraphicsUnit.Pixel);
            }
            return region;
        }

        private bool ShowResults(List<string> texts)
        {
            string payload;
            string typeLabel;
            bool canOpen;

            if (texts.Count == 1)
            {
                payload = texts[0];
                typeLabel = QrContent.Describe(payload, out canOpen);
            }
            else
            {
                payload = string.Join("\r\n\r\n— — —\r\n\r\n", texts.ToArray());
                typeLabel = "Найдено QR-кодов: " + texts.Count;
                canOpen = false;
            }

            bool copied = false;
            if (settings.AutoCopy)
            {
                try
                {
                    Clipboard.SetText(payload);
                    copied = true;
                }
                catch
                {
                }
            }

            using (ResultForm form = new ResultForm(payload, typeLabel, canOpen, copied))
            {
                form.ShowDialog();
                return form.ScanAgain;
            }
        }

        private void ShowSettings()
        {
            using (SettingsForm form = new SettingsForm(
                settings.Hotkey, settings.AutoCopy, Autostart.IsEnabled()))
            {
                if (form.ShowDialog() != DialogResult.OK)
                    return;

                string oldCombo = settings.Hotkey;
                if (!string.Equals(form.Hotkey, oldCombo, StringComparison.OrdinalIgnoreCase))
                {
                    string error;
                    if (!hotkeyWindow.Register(form.Hotkey, out error))
                    {
                        MessageBox.Show("Не удалось назначить " + form.Hotkey + ".\n" + error,
                            "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        string ignored;
                        hotkeyWindow.Register(oldCombo, out ignored);
                        return;
                    }

                    settings.Hotkey = form.Hotkey;
                }

                settings.AutoCopy = form.AutoCopy;
                settings.Save();
                UpdateLabels();

                string autostartError;
                if (!Autostart.SetEnabled(form.Autostart, out autostartError))
                {
                    MessageBox.Show(
                        "Не удалось изменить автозапуск.\n\n" + autostartError,
                        "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                tray.ShowBalloonTip(3000, "Настройки сохранены",
                    "Горячая клавиша: " + settings.Hotkey
                    + ". Автозапуск: " + (form.Autostart ? "включён" : "выключен") + ".",
                    ToolTipIcon.Info);
            }
        }

        private void ShowAbout()
        {
            MessageBox.Show(
                "QR-сканер " + UpdateChecker.CurrentVersion + "\n\n"
                + "Нажмите " + settings.Hotkey + " — экран затемнится, выделите мышью "
                + "область с QR-кодом. Esc отменяет выделение.\n\n"
                + "Настройки хранятся в:\n"
                + System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "QrScan\\settings.ini")
                + "\n\nДекодирование: ZXing.Net (Apache 2.0).",
                "О программе", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Проверяет обновления в фоне и показывает результат, если нужно.</summary>
        private void CheckUpdates(bool manual)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateInfo latest;
                string error;
                bool ok = UpdateChecker.TryGetLatest(out latest, out error);
                try
                {
                    uiDispatcher.BeginInvoke((MethodInvoker)delegate
                    {
                        ShowUpdateResult(ok, latest, error, manual);
                    });
                }
                catch
                {
                    // Программа уже закрывается — показывать нечего.
                }
            });
        }

        private void ShowUpdateResult(bool ok, UpdateInfo latest, string error, bool manual)
        {
            if (!ok)
            {
                if (manual)
                    MessageBox.Show("Не удалось проверить обновления.\n\n" + error,
                        "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string current = UpdateChecker.CurrentVersion;
            if (UpdateChecker.IsNewer(latest.Version, current))
            {
                string question = "Вышла новая версия " + latest.Version
                    + " (у вас " + current + ").\n\nОткрыть страницу загрузки?";
                if (MessageBox.Show(question, "Доступно обновление",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    OpenUrl(latest.Url);
                }
            }
            else if (manual)
            {
                MessageBox.Show("У вас последняя версия " + current + ".",
                    "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static void OpenUrl(string url)
        {
            try
            {
                Process.Start(url);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть ссылку.\n\n" + url + "\n\n" + ex.Message,
                    "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ExitApp()
        {
            tray.Visible = false;
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (hotkeyWindow != null)
                    hotkeyWindow.Dispose();
                if (tray != null)
                {
                    tray.Visible = false;
                    tray.Dispose();
                }
                if (uiDispatcher != null)
                    uiDispatcher.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
