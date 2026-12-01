using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace QrScan
{
    internal sealed class SettingsForm : Form
    {
        private readonly TextBox hotkeyBox;
        private readonly CheckBox autoCopyBox;
        private readonly CheckBox autostartBox;

        public string Hotkey
        {
            get { return hotkeyBox.Text; }
        }

        public bool AutoCopy
        {
            get { return autoCopyBox.Checked; }
        }

        public bool Autostart
        {
            get { return autostartBox.Checked; }
        }

        public SettingsForm(string hotkey, bool autoCopy, bool autostart)
        {
            Text = "Настройки";
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(460, 245);
            TopMost = true;
            ShowInTaskbar = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            Label label = new Label();
            label.Text = "Горячая клавиша:";
            label.AutoSize = true;
            label.Location = new Point(18, 20);

            hotkeyBox = new TextBox();
            hotkeyBox.Location = new Point(18, 44);
            hotkeyBox.Width = 260;
            hotkeyBox.ReadOnly = true;
            hotkeyBox.Text = hotkey;
            hotkeyBox.ShortcutsEnabled = false;
            hotkeyBox.BackColor = Color.White;
            hotkeyBox.KeyDown += HotkeyBoxKeyDown;

            Label hint = new Label();
            hint.Text = "Щёлкните по полю и нажмите нужное сочетание клавиш.";
            hint.AutoSize = true;
            hint.ForeColor = Color.Gray;
            hint.Location = new Point(18, 72);

            autoCopyBox = new CheckBox();
            autoCopyBox.Text = "Автоматически копировать результат в буфер обмена";
            autoCopyBox.AutoSize = true;
            autoCopyBox.Checked = autoCopy;
            autoCopyBox.Location = new Point(18, 102);

            autostartBox = new CheckBox();
            autostartBox.Text = "Запускать при входе в Windows";
            autostartBox.AutoSize = true;
            autostartBox.Checked = autostart;
            autostartBox.Location = new Point(18, 128);

            Button ok = new Button();
            ok.Text = "Сохранить";
            ok.DialogResult = DialogResult.OK;
            ok.Size = new Size(96, 32);
            ok.Location = new Point(ClientSize.Width - 18 - 96 - 8 - 96, ClientSize.Height - 50);

            Button cancel = new Button();
            cancel.Text = "Отмена";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Size = new Size(96, 32);
            cancel.Location = new Point(ClientSize.Width - 18 - 96, ClientSize.Height - 50);

            AcceptButton = ok;
            CancelButton = cancel;

            Controls.Add(label);
            Controls.Add(hotkeyBox);
            Controls.Add(hint);
            Controls.Add(autoCopyBox);
            Controls.Add(autostartBox);
            Controls.Add(ok);
            Controls.Add(cancel);
        }

        private void HotkeyBoxKeyDown(object sender, KeyEventArgs e)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;

            Keys key = e.KeyCode;
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu
                || key == Keys.LWin || key == Keys.RWin)
                return;

            if (key == Keys.Escape && e.Modifiers == Keys.None)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            StringBuilder builder = new StringBuilder();
            if ((e.Modifiers & Keys.Control) != 0)
                builder.Append("Ctrl+");
            if ((e.Modifiers & Keys.Shift) != 0)
                builder.Append("Shift+");
            if ((e.Modifiers & Keys.Alt) != 0)
                builder.Append("Alt+");
            builder.Append(KeyName(key));

            hotkeyBox.Text = builder.ToString();
        }

        private static string KeyName(Keys key)
        {
            if (key >= Keys.D0 && key <= Keys.D9)
                return ((char)('0' + (key - Keys.D0))).ToString();
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                return "Num" + (key - Keys.NumPad0);
            return key.ToString();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK && !HotkeyWindow.IsValidCombo(hotkeyBox.Text))
            {
                MessageBox.Show(
                    "Комбинация должна содержать Ctrl, Alt или Shift (например, Ctrl+Shift+Q).\n"
                    + "Одиночные клавиши, кроме F1–F12, не подходят — они перехватят ввод везде.",
                    "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
                return;
            }

            base.OnFormClosing(e);
        }
    }
}
