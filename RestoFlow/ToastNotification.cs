using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace RestoFlow
{
    public static class ToastNotification
    {
        private static Panel _activeToast;
        private static Timer _activeTimer;

        public static void Show(Control parentContext, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            Form hostForm = parentContext?.FindForm() ?? (Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null);
            if (hostForm == null || hostForm.IsDisposed) return;

            // Dismiss any existing toast so notifications never stack or overlap
            if (_activeTimer != null)
            {
                _activeTimer.Stop();
                _activeTimer.Dispose();
                _activeTimer = null;
            }
            if (_activeToast != null && !_activeToast.IsDisposed)
            {
                hostForm.Controls.Remove(_activeToast);
                _activeToast.Dispose();
                _activeToast = null;
            }

            int circleSize = 20;
            int leftPad = 14;
            int gapAfterIcon = 10;
            int rightPad = 18;
            int textStartX = leftPad + circleSize + gapAfterIcon;
            int maxToastWidth = Math.Min(460, Math.Max(260, hostForm.ClientSize.Width - 60));
            int maxTextWidth = maxToastWidth - textStartX - rightPad;

            Font textFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            SizeF measured;
            using (Bitmap tmpBmp = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(tmpBmp))
            {
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                measured = g.MeasureString(message, textFont, maxTextWidth);
            }

            int toastWidth = Math.Max(230, Math.Min(maxToastWidth, (int)Math.Ceiling(measured.Width) + textStartX + rightPad + 4));
            int toastHeight = Math.Max(46, (int)Math.Ceiling(measured.Height) + 22);

            Panel toast = new Panel
            {
                Height = toastHeight,
                Width = toastWidth,
                BackColor = Color.White
            };

            typeof(Control).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic,
                null, toast, new object[] { true });

            toast.Location = new Point(
                hostForm.ClientSize.Width - toast.Width - 28,
                hostForm.ClientSize.Height - toast.Height - 24
            );
            toast.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            toast.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                Rectangle rect = new Rectangle(0, 0, toast.Width - 1, toast.Height - 1);
                int r = 14;

                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddArc(rect.X, rect.Y, r, r, 180, 90);
                    path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                    path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                    path.CloseFigure();

                    toast.Region?.Dispose();
                    toast.Region = new Region(path);

                    using (Pen borderPen = new Pen(Color.FromArgb(228, 224, 220), 1.5f))
                        e.Graphics.DrawPath(borderPen, path);
                }

                // Dark circle check badge on the left
                int cy = (toast.Height - circleSize) / 2;
                using (SolidBrush darkBrush = new SolidBrush(Color.FromArgb(28, 25, 23)))
                    e.Graphics.FillEllipse(darkBrush, leftPad, cy, circleSize, circleSize);

                using (Pen checkPen = new Pen(Color.White, 2f))
                {
                    e.Graphics.DrawLine(checkPen, leftPad + 5, cy + 10, leftPad + 9, cy + 14);
                    e.Graphics.DrawLine(checkPen, leftPad + 9, cy + 14, leftPad + 15, cy + 6);
                }

                // Perfectly fitted & wrapped message text inside the white box
                using (SolidBrush txtBrush = new SolidBrush(Color.FromArgb(30, 28, 26)))
                using (StringFormat sf = new StringFormat
                {
                    Alignment = StringAlignment.Near,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisWord
                })
                {
                    RectangleF textRect = new RectangleF(
                        textStartX,
                        4,
                        toast.Width - textStartX - rightPad,
                        toast.Height - 8
                    );
                    e.Graphics.DrawString(message, textFont, txtBrush, textRect, sf);
                }
            };

            _activeToast = toast;
            hostForm.Controls.Add(toast);
            toast.BringToFront();

            _activeTimer = new Timer { Interval = 3000 };
            _activeTimer.Tick += (s, e) =>
            {
                _activeTimer?.Stop();
                _activeTimer?.Dispose();
                _activeTimer = null;
                textFont.Dispose();
                if (!toast.IsDisposed)
                {
                    hostForm.Controls.Remove(toast);
                    toast.Dispose();
                }
                if (_activeToast == toast) _activeToast = null;
            };
            _activeTimer.Start();
        }
    }
}
