using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace QrScan
{
    internal sealed class ResultForm : Form
    {
        private readonly string payload;
        private readonly Label statusLabel;

        public bool ScanAgain { get; private set; }

        public ResultForm(string text, string typeLabel, bool canOpen, bool copied)
        {
            payload = text;

            Text = "QR-код распознан";
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 470);
            MinimumSize = new Size(700, 360);
            TopMost = true;
            KeyPreview = true;
            ShowInTaskbar = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            Label header = new Label();
            header.Text = typeLabel;
            header.Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12f, FontStyle.Bold);
            header.AutoSize = true;
            header.Location = new Point(18, 14);

            statusLabel = new Label();
            statusLabel.AutoSize = true;
            statusLabel.ForeColor = Color.FromArgb(0, 130, 60);
            statusLabel.Location = new Point(18, 44);
            statusLabel.Text = copied ? "Скопировано в буфер обмена" : "";

            TextBox box = new TextBox();
            box.Multiline = true;
            box.ReadOnly = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.WordWrap = true;
            box.Font = new Font("Consolas", 10.5f);
            box.BackColor = Color.White;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.Text = text;
            box.Location = new Point(18, 72);
            box.Size = new Size(ClientSize.Width - 36, ClientSize.Height - 72 - 66);
            box.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            box.Select(0, 0);

            Label hint = new Label();
            hint.Text = canOpen ? "Enter — открыть · Esc — закрыть" : "Esc — закрыть";
            hint.AutoSize = true;
            hint.ForeColor = Color.Gray;
            hint.Location = new Point(18, ClientSize.Height - 38);
            hint.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

            int right = ClientSize.Width - 18;
            int top = ClientSize.Height - 52;

            Button close = MakeButton("Закрыть", ref right, top, 96);
            close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            close.DialogResult = DialogResult.Cancel;
            CancelButton = close;

            Button copy = MakeButton("Копировать", ref right, top, 112);
            copy.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            copy.Click += delegate { CopyPayload(); };

            Button open = MakeButton("Открыть", ref right, top, 96);
            open.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            open.Visible = canOpen;
            open.Click += delegate { OpenPayload(); };
            if (canOpen)
                AcceptButton = open;

            Button again = MakeButton("Сканировать ещё", ref right, top, 132);
            again.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            again.Click += delegate
            {
                ScanAgain = true;
                Close();
            };

            Controls.Add(header);
            Controls.Add(statusLabel);
            Controls.Add(box);
            Controls.Add(hint);
            Controls.Add(close);
            Controls.Add(copy);
            Controls.Add(open);
            Controls.Add(again);
        }

        private static Button MakeButton(string text, ref int right, int top, int width)
        {
            right -= width;
            Button button = new Button();
            button.Text = text;
            button.Size = new Size(width, 34);
            button.Location = new Point(right, top);
            right -= 8;
            return button;
        }

        private void CopyPayload()
        {
            try
            {
                Clipboard.SetText(payload);
                statusLabel.Text = "Скопировано в буфер обмена";
                statusLabel.ForeColor = Color.FromArgb(0, 130, 60);
            }
            catch
            {
                statusLabel.Text = "Не удалось скопировать в буфер обмена";
                statusLabel.ForeColor = Color.Firebrick;
            }
        }

        private void OpenPayload()
        {
            try
            {
                Process.Start(new ProcessStartInfo(payload.Trim()) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть содержимое:\n" + ex.Message,
                    "QR-сканер", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
