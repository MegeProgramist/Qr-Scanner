using System;
using System.Drawing;
using System.Windows.Forms;

namespace QrScan
{
    /// <summary>
    /// Полноэкранный слой как в «Ножницах»: экран затемнён, выделенная область
    /// показывается в оригинальной яркости. Esc или правая кнопка — отмена.
    /// </summary>
    internal sealed class OverlayForm : Form
    {
        private readonly Bitmap screen;
        private readonly Rectangle screenBounds;
        private readonly Font hintFont = new Font("Segoe UI", 11f);
        private readonly Font badgeFont = new Font("Segoe UI", 9f, FontStyle.Bold);

        private Point dragStart;
        private Rectangle selectionRect;
        private bool dragging;
        private bool hasSelection;

        public Rectangle Selection { get; private set; }

        public OverlayForm(Bitmap screen, Rectangle screenBounds)
        {
            this.screen = screen;
            this.screenBounds = screenBounds;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screenBounds;
            TopMost = true;
            ShowInTaskbar = false;
            KeyPreview = true;
            Cursor = Cursors.Cross;
            BackColor = Color.Black;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.UserPaint, true);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            BringToFront();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            // Снимок экрана 1:1, затем затемнение.
            g.DrawImageUnscaled(screen, 0, 0);
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                g.FillRectangle(dim, ClientRectangle);

            if (hasSelection && selectionRect.Width > 0 && selectionRect.Height > 0)
            {
                // Возвращаем исходную яркость внутри выделения.
                g.DrawImage(screen, selectionRect, selectionRect, GraphicsUnit.Pixel);

                using (Pen border = new Pen(Color.FromArgb(0, 174, 255), 1))
                    g.DrawRectangle(border, selectionRect.X, selectionRect.Y,
                        selectionRect.Width, selectionRect.Height);

                using (Pen corner = new Pen(Color.FromArgb(0, 174, 255), 3))
                {
                    int len = Math.Min(20, Math.Min(selectionRect.Width, selectionRect.Height) / 3);
                    int l = selectionRect.Left;
                    int t = selectionRect.Top;
                    int r = selectionRect.Right;
                    int b = selectionRect.Bottom;

                    g.DrawLine(corner, l, t, l + len, t);
                    g.DrawLine(corner, l, t, l, t + len);
                    g.DrawLine(corner, r, t, r - len, t);
                    g.DrawLine(corner, r, t, r, t + len);
                    g.DrawLine(corner, l, b, l + len, b);
                    g.DrawLine(corner, l, b, l, b - len);
                    g.DrawLine(corner, r, b, r - len, b);
                    g.DrawLine(corner, r, b, r, b - len);
                }

                string sizeText = selectionRect.Width + " × " + selectionRect.Height;
                Size textSize = TextRenderer.MeasureText(sizeText, badgeFont);
                int badgeY = selectionRect.Top >= textSize.Height + 16
                    ? selectionRect.Top - textSize.Height - 12
                    : selectionRect.Top + 6;
                DrawBadge(g, sizeText,
                    new Rectangle(selectionRect.Left, badgeY, textSize.Width + 14, textSize.Height + 6),
                    badgeFont);
            }
            else
            {
                string hint = "Выделите мышью область с QR-кодом     ·     Esc — отмена";
                Size textSize = TextRenderer.MeasureText(hint, hintFont);
                int x = (ClientSize.Width - textSize.Width - 28) / 2;
                DrawBadge(g, hint, new Rectangle(x, 40, textSize.Width + 28, textSize.Height + 12), hintFont);
            }
        }

        private static void DrawBadge(Graphics g, string text, Rectangle rect, Font font)
        {
            using (SolidBrush back = new SolidBrush(Color.FromArgb(210, 18, 18, 18)))
                g.FillRectangle(back, rect);
            TextRenderer.DrawText(g, text, font, rect, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button == MouseButtons.Right)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            if (e.Button != MouseButtons.Left)
                return;

            dragging = true;
            hasSelection = true;
            dragStart = e.Location;
            selectionRect = new Rectangle(e.Location, Size.Empty);
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (!dragging)
                return;

            selectionRect = Normalize(dragStart, e.Location);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (!dragging || e.Button != MouseButtons.Left)
                return;

            dragging = false;
            Rectangle rect = Normalize(dragStart, e.Location);

            if (rect.Width < 10 || rect.Height < 10)
            {
                hasSelection = false;
                selectionRect = Rectangle.Empty;
                Invalidate();
                return;
            }

            Selection = new Rectangle(
                rect.X + screenBounds.X,
                rect.Y + screenBounds.Y,
                rect.Width,
                rect.Height);

            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        private static Rectangle Normalize(Point a, Point b)
        {
            int x = Math.Min(a.X, b.X);
            int y = Math.Min(a.Y, b.Y);
            int w = Math.Abs(a.X - b.X);
            int h = Math.Abs(a.Y - b.Y);
            return new Rectangle(x, y, w, h);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                hintFont.Dispose();
                badgeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
